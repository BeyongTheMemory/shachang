"""Local DevTools fallback. Keep the SDK package small and stream the same asset file."""
import argparse
import hashlib
from functools import partial
from http.server import ThreadingHTTPServer
import json
from pathlib import Path
import re
import shutil
import struct
import subprocess

from wechat import BUILDS, OUTPUT, ResourceHandler, decompress_startup, framework_path, read, version_framework, write

CHUNK = 4 * 1024 * 1024
MAGIC = b'UnityWebData1.0\0'
CLI = '/Applications/wechatwebdevtools.app/Contents/MacOS/cli'


def entries(raw):
    if not raw.startswith(MAGIC):
        raise ValueError('无法识别 Unity 数据包')
    end, = struct.unpack_from('<I', raw, 16)
    offset = 20
    while offset < end:
        start, size, length = struct.unpack_from('<III', raw, offset)
        offset += 12
        if offset + length > end or start < end or start + size > len(raw):
            raise ValueError('Unity 文件索引错误')
        yield raw[offset:offset+length], memoryview(raw)[start:start+size]
        offset += length


def pack(files):
    pos = 20 + sum(12 + len(name) for name, _ in files)
    output = bytearray(MAGIC + struct.pack('<I', pos))
    for name, data in files:
        output.extend(struct.pack('<III', pos, len(data), len(name)) + name)
        pos += len(data)
    for _, data in files:
        output.extend(data)
    return output


# Emscripten must see the exact data.unity3d file before it calls the Unity entry point.
LOAD = """
var localAssetsReady=false;
(async function() {
    const bytes=new Uint8Array(ASSET_LENGTH);
    for(let offset=0;offset<bytes.length;offset+=CHUNK_SIZE) {
        const part=await new Promise((resolve,reject)=>wx.request({
            url:ASSET_BASE+(offset/CHUNK_SIZE)+".bin", responseType:"arraybuffer",
            success:r=>r.statusCode===200?resolve(new Uint8Array(r.data)):reject(r.statusCode),
            fail:reject
        }));
        if(part.length!==Math.min(CHUNK_SIZE,bytes.length-offset))throw Error("Incomplete local asset");
        bytes.set(part,offset);
    }
    FS.createDataFile("/","data.unity3d",bytes,true,true,true);
    localAssetsReady=true;
    console.log("Local assets mounted",bytes.length);
})().catch(e=>abort("Local asset load failed: "+String(e)));
"""


def prepare(export, address, checkpoints=None):
    source = export / 'minigame'
    config = read(source / 'wx-game-kit/config.json')
    data = config['launch']['data']
    key = data['fileMD5']
    folder = source / 'data-package' if data['loadFromSubpackage'] else export / 'remote'
    blob = folder / (key + '.data.bin')
    raw = decompress_startup(blob) if data['isCompressed'] else blob.read_bytes()
    if len(raw) != data['fileSize']:
        raise ValueError('资源长度与导出配置不符')
    files = dict(entries(raw))
    assets = files.pop(b'data.unity3d')
    small = pack(list(files.items()))
    digest = hashlib.md5(small).hexdigest()[:16]
    remote = BUILDS / 'WeChatSplit' / 'remote'
    remote.mkdir(exist_ok=True, parents=True)
    (remote / (digest + '.data.bin')).write_bytes(small)
    for offset in range(0, len(assets), CHUNK):
        (remote / f'{key}-{offset//CHUNK}.bin').write_bytes(assets[offset:offset+CHUNK])
    for folder in ('StreamingAssets', 'Assets'):
        if (export / 'remote' / folder).is_dir():
            shutil.copytree(export / 'remote' / folder, remote / folder, dirs_exist_ok=True)
    dest = remote.parent / 'minigame'
    previous = framework_path(dest) if (dest / 'game.js').is_file() else None
    shutil.copytree(source, dest, dirs_exist_ok=True,
                    ignore=shutil.ignore_patterns('project.private.config.json', 'data-package'))
    # Only the diagnostic copy streams a reduced data file from the local server.
    manifest = read(dest / 'game.json')
    for field in ('subpackages', 'parallelPreloadSubpackages'):
        manifest[field] = [p for p in manifest[field] if p['name'] != 'data-package']
    write(dest / 'game.json', manifest)
    project = read(dest / 'project.config.json')
    project['projectname'] = '无限沙场本地分块试玩'
    project['setting']['urlCheck'] = False
    write(dest / 'project.config.json', project)
    data.update(fileMD5=digest, fileSize=len(small), optFileSize=len(small), isCompressed=False,
                loadFromSubpackage=False, subPrefix='')
    config['network'].update(dataFileCDN=address, streamingCDN=address)
    write(dest / 'wx-game-kit/config.json', config)
    path = framework_path(dest)
    js = path.read_text()
    start = 'var dataWaitStart=Date.now()'
    ready = 'if(!FS.analyzePath("/Il2CppData/Metadata/global-metadata.dat").exists)'
    if js.count(start) != 1 or js.count(ready) != 1:
        raise ValueError('无法定位本地资源加载入口')
    loader = LOAD.replace('ASSET_LENGTH', str(len(assets))).replace('CHUNK_SIZE', str(CHUNK))
    loader = loader.replace('ASSET_BASE', json.dumps(address + '/' + key + '-'))
    js = js.replace(start, loader + start).replace(ready, ready.replace('if(', 'if(!localAssetsReady||'))
    # The generated browser audio timer calls Module.setInterval, absent in DevTools.
    js = js.replace('var _JS_Sound_Init=function(){',
                    'var _JS_Sound_Init=window.WXWASMSDK._JS_Sound_Init || function(){')
    if checkpoints:
        codes = [s.strip() for s in checkpoints.read_text().splitlines() if s.strip()]
        args = ['-jietingPreview', '-checkConsequences', ','.join(codes)]
        # esbuild may rename the inner Unity Module to avoid shadowing the SDK wrapper.
        modules = re.findall(r'arguments_=(Module\d*)\["arguments"\];', js)
        if len(modules) != 1 or not codes:
            raise ValueError('无法传入回放')
        target = modules[0] + '["arguments"]'
        anchor = f'if({target})arguments_={target};'
        if js.count(anchor) != 1:
            raise ValueError('无法定位 Unity 回放参数入口')
        js = js.replace(anchor, target + '=' + json.dumps(args) + ';' + anchor)
    path.write_text(js)
    version_framework(dest)
    if previous and previous != framework_path(dest):
        previous.unlink(missing_ok=True)
    print(f'本地副本 {dest}，原资源 {key}，代码 {config["launch"]["code"]["fileMD5"]}', flush=True)
    return dest


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--checkpoints', type=Path, help='逐行载入事件回放，默认进入正常游戏')
    args = parser.parse_args()
    local = BUILDS / 'WeChatSplit' / 'remote'
    handler = partial(ResourceHandler, directory=str(local))
    with ThreadingHTTPServer(('127.0.0.1', 8638), handler) as server:
        if not (OUTPUT / 'minigame/project.config.json').exists():
            raise SystemExit('请先运行 python3 Tools/WeChat/wechat.py build')
        game = prepare(OUTPUT, 'http://127.0.0.1:8638', args.checkpoints)
        subprocess.run([CLI, 'open', '--project', str(game)], check=True)
        print('请保持本窗口打开。按 Ctrl+C 停止本地分块服务。', flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            pass
