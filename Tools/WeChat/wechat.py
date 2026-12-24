#!/usr/bin/env python3
"""Build in a disposable copy so the SDK cannot change the desktop game."""
import argparse
import fcntl
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from functools import partial
from urllib.parse import urlsplit
import zipfile

ROOT = Path(__file__).resolve().parents[2]
BUILDS = ROOT / 'Builds'
WORK = BUILDS / 'WeChatUnity'
OUTPUT = BUILDS / 'WeChat'
GAME = OUTPUT / 'minigame'
REMOTE = OUTPUT / 'remote'
LOCAL = 'http://127.0.0.1:8618'
SDK = BUILDS / 'WeChatSDK/minigame.202612170907.unitypackage'
SHA256 = '96264ec040a20196888a4545d5c3d9a9e26b63ebf619efab2f2b4275835d0c5a'
LOG = ROOT / 'Logs/WeChatBuild.log'
SHEETS = WORK / 'Sheets'
SHARE_IMAGES = ('share-friend.jpg', 'share-moments.jpg')
SHARE_DIR = ROOT / 'Tools/WeChat/share'
MAX_BOOT = 6 * 1024 * 1024
MAX_ENTRY = 8 * 1024 * 1024


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def write(path, obj):
    path.write_text(json.dumps(obj, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')


def install_sdk():
    SDK.parent.mkdir(parents=True, exist_ok=True)
    if not SDK.exists():
        url = 'https://res.wx.qq.com/wechatgame/product/wasm_plugin/' + SDK.name
        partial_download = SDK.with_suffix('.part')
        subprocess.run(['curl', '-fL', '--retry', '2', '-o', partial_download, url], check=True)
        partial_download.replace(SDK)
    if hashlib.sha256(SDK.read_bytes()).hexdigest() != SHA256:
        raise SystemExit(f'微信 SDK 校验失败，请检查 {SDK}')
    with zipfile.ZipFile(SDK) as archive:
        for name in archive.namelist():
            if not name.endswith('/pathname'):
                continue
            path = Path(archive.read(name).decode())
            if '..' in path.parts or path.parts[0] != 'Assets':
                raise ValueError(path)
            dest = WORK / path
            dest.parent.mkdir(parents=True, exist_ok=True)
            for suffix in ('', '.meta'):
                src = name[:-len('pathname')] + 'asset' + suffix
                if src in archive.NameToInfo:
                    Path(str(dest) + suffix).write_bytes(archive.read(src))
    sdk = WORK / 'Assets/WX-WASM-SDK-V3'
    (sdk / 'Editor/Brotli/macos/brotli').chmod(0o755)
    # Unity 6.7 removed GetInstanceID. The SDK callback still expects an int.
    runtime = sdk / 'Runtime/WXRuntimeExtDef.cs'
    runtime.write_text(runtime.read_text().replace('return unityObject.GetInstanceID();',
                                                   'return unityObject.GetEntityId().GetHashCode();'))
    # Emscripten requires stack checks for the SDK helpers and an explicit main
    # when overriding EXPORTED_FUNCTIONS. Otherwise the linker strips the player.
    converter = sdk / 'Editor/WXConvertCore.cs'
    converter.write_text(converter.read_text().replace(
        'PlayerSettings.WebGL.emscriptenArgs = string.Empty;',
        'PlayerSettings.WebGL.emscriptenArgs = " -s STACK_OVERFLOW_CHECK=1";'
    ).replace('EXPORTED_FUNCTIONS=_sbrk', 'EXPORTED_FUNCTIONS=_main,_sbrk'))


def pack_sheets():
    node = shutil.which('node') or '/Applications/ChatGPT.app/Contents/Resources/node'
    if SHEETS.is_dir():
        shutil.rmtree(SHEETS)
    subprocess.run([node, Path(__file__).with_name('pack_sheets.cjs'),
                    ROOT / 'Assets/Resources/Jieting/Pixel', SHEETS,
                    BUILDS / 'WeChatSheetCache'], check=True)
    shutil.copytree(SHEETS / 'Bootstrap', WORK / 'Assets/Resources/Jieting/Bootstrap')
    with (WORK / 'Assets/csc.rsp').open('a') as flags:
        flags.write('\n-define:SHACHANG_WECHAT\n')


def build():
    # Protect the copy and package phases as well as Unity's own locked phase.
    WORK.mkdir(parents=True, exist_ok=True)
    with (WORK / '.build.lock').open('a') as lock:
        try:
            fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
        except BlockingIOError:
            raise SystemExit('微信构建正在进行中')
        export()


def unity_editor():
    version = (ROOT / 'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split()[1]
    return Path('/Applications/Unity/Hub/Editor') / version


def export():
    editor = unity_editor()
    unity = editor / 'Unity.app/Contents/MacOS/Unity'
    if not unity.exists() or not (editor / 'PlaybackEngines/WebGLSupport').exists():
        raise SystemExit(f'请安装 Unity {editor.name} 和 WebGL Build Support')
    if (WORK / 'Temp/UnityLockfile').exists():
        raise SystemExit(f'构建副本仍在使用中，请检查 {WORK}')
    LOG.parent.mkdir(exist_ok=True)
    WORK.mkdir(parents=True, exist_ok=True)
    for folder in ('Assets', 'ProjectSettings', 'Packages', 'Export'):
        target = WORK / folder
        if target.exists():
            shutil.rmtree(target)
        if folder != 'Export':
            def exclude_atlases(directory, names):
                return ['Pixel', 'Pixel.meta'] if Path(directory) == ROOT / 'Assets/Resources/Jieting' else []
            shutil.copytree(ROOT / folder, target, ignore=exclude_atlases)
    pack_sheets()
    install_sdk()
    manifest = WORK / 'Packages/manifest.json'
    packages = read(manifest)
    modules = ('jsonserialize unitywebrequest assetbundle animation particlesystem physics '
               'unitywebrequestassetbundle unitywebrequesttexture unitywebrequestaudio')
    packages['dependencies'].update({'com.unity.modules.' + m: '1.0.0' for m in modules.split()})
    packages['dependencies']['com.unity.ugui'] = '2.7.0'
    write(manifest, packages)
    shutil.copy2(Path(__file__).with_name('WeChatBuild.cs'), WORK / 'Assets/Editor')
    print(f'Unity 构建日志 {LOG}', flush=True)
    subprocess.run([unity, '-batchmode', '-nographics', '-accept-apiupdate', '-quit',
                    '-projectPath', WORK, '-buildTarget', 'WebGL',
                    '-executeMethod', 'WeChatBuild.Build', '-logFile', LOG], check=True)
    package()


def adapt_wasm_loader(path):
    # Unity 6.7 emits async glue that this SDK misses. The mini game has
    # no browser fetch. WXGameKit supplies the compressed subpackage path.
    js = path.read_text(encoding='utf-8')
    original = js
    # Unity 6.7 keeps these views local, but the WeChat audio bridge reads
    # Module.HEAPU8 on sound load and Module.HEAPF32 on PCM playback.
    # Publish the fresh views on every memory growth, including startup.
    if 'window.WXWASMSDK._JS_Sound_Load' in js:
        for name, array in (('HEAPU8', 'Uint8Array'), ('HEAPF32', 'Float32Array')):
            view = f'{name}=new {array}(b)'
            if f'Module.{name}=' not in js and f'Module["{name}"]=' not in js:
                if js.count(view) != 1:
                    raise ValueError(f'无法定位微信音频内存视图 {name}')
                js = js.replace(view, f'Module.{name}=' + view)
        # The SDK's getWasmTableEntry fallback is absent from this player.
        callback = 'dynCall_vi=dynCalls["vi"]=wasmExports["dynCall_vi"]'
        if 'function getWasmTableEntry(' not in js and ';'+callback in js:
            js = js.replace(';'+callback, ';Module.dynCall_vi='+callback)
    # The Unity browser audio timer is unavailable in the mini game.
    js = js.replace('var _JS_Sound_Init=function(){',
                    'var _JS_Sound_Init=window.WXWASMSDK._JS_Sound_Init || function(){')
    web = 'await instantiateAsync(wasmBinary,wasmBinaryFile,info)'
    wx = 'await WXWebAssembly.instantiate(Module.wasmPath,info)'
    if web in js:
        if js.count(web) != 1:
            raise ValueError('微信 WASM 加载入口不唯一')
        js = js.replace(web, wx)

    # The SDK can finish compiling wasm before the first download has been
    # unpacked. Wait for the actual IL2CPP file, including on slow devices.
    start = 'function doRun() {WXGameKit.TimeLogger.timeStart("callMain耗时");'
    if start in js:
        if js.count(start) != 1:
            raise ValueError('微信 Unity 启动入口不唯一')
        js = js.replace(start, '''var dataWaitStart=Date.now();
function doRun() {
  if(ABORT)return;
  if(!FS.analyzePath("/Il2CppData/Metadata/global-metadata.dat").exists){
    if(Date.now()-dataWaitStart>=120000)abort("Unity data package did not mount");
    setTimeout(doRun,50);
    return;
  }
  console.log("Unity data mounted before startup",Date.now()-dataWaitStart);
  WXGameKit.TimeLogger.timeStart("callMain耗时");''')
    if js != original:
        path.write_text(js, encoding='utf-8')


def unity_node_modules():
    return unity_editor() / 'PlaybackEngines/WebGLSupport/BuildTools/Emscripten/emscripten/node_modules'


def transpile_framework(path):
    # This file bypasses DevTools Babel. Its upload parser rejects Unity's
    # optional chaining even when the same code runs in the simulator.
    tool = unity_node_modules() / 'esbuild/bin/esbuild'
    code = subprocess.check_output(
        [tool, '--target=es2015', '--minify-whitespace', '--tree-shaking=false', '--legal-comments=inline'],
        input=path.read_bytes())
    path.write_bytes(code)


def check_framework_syntax(path):
    node = shutil.which('node') or '/Applications/ChatGPT.app/Contents/Resources/node'
    check = "require(process.argv[1]).parse(require('fs').readFileSync(process.argv[2],'utf8'),{ecmaVersion:2015})"
    subprocess.run([node, '-e', check, unity_node_modules() / 'acorn', path], check=True)


def framework_path(game):
    script = (game / 'game.js').read_text()
    names = re.findall(r'import commFrameWork from "\./(framework(?:-[0-9a-f]{16})?)";', script)
    if len(names) != 1:
        raise ValueError('无法定位微信 Unity 启动模块')
    return game / (names[0] + '.js')


def framework_name(launch, source):
    key = hashlib.sha256(launch['code']['fileMD5'].encode() + source).hexdigest()[:16]
    return f'framework-{key}.js'


def version_framework(game):
    # DevTools may reuse a compiled framework.js after replacing the export
    # directory. Change the import path when either WASM or its JS glue changes.
    path = framework_path(game)
    launch = read(game / 'wx-game-kit/config.json')['launch']
    target = game / framework_name(launch, path.read_bytes())
    if target == path:
        return
    entry = game / 'game.js'
    script = entry.read_text()
    project = read(game / 'project.config.json')
    ignored = project['setting']['babelSetting']['ignore']
    ignored[ignored.index(path.name)] = target.name
    path.rename(target)
    write(game / 'project.config.json', project)
    entry.write_text(script.replace(f'"./{path.stem}"', f'"./{target.stem}"'))


def decompress_startup(blob):
    node = shutil.which('node') or '/Applications/ChatGPT.app/Contents/Resources/node'
    decode = "process.stdout.write(require('zlib').brotliDecompressSync(require('fs').readFileSync(process.argv[1])))"
    return subprocess.check_output([node, '-e', decode, blob])


def check_resources(game, remote):
    launch = read(game / 'wx-game-kit/config.json')['launch']
    wasm = game / 'wasmcode' / (launch['code']['fileMD5'] + '.wasm.br')
    if not wasm.is_file() or not wasm.stat().st_size:
        raise ValueError(f'微信代码分包缺少有效文件 {wasm.name}')
    extra = sorted(p.name for p in wasm.parent.glob('*.wasm.br') if p != wasm)
    if extra:
        raise ValueError(f'微信代码分包存在清单外的 WASM 文件 {extra}')
    data = launch['data']
    blob = game / 'data-package' / (data['fileMD5'] + '.data.bin')
    manifest = read(game / 'game.json')
    preload = [p['name'] for p in manifest['parallelPreloadSubpackages']]
    for name in ('wasmcode', 'data-package'):
        roots = [p['root'] for p in manifest['subpackages'] if p['name'] == name]
        if roots != [name + '/'] or preload.count(name) != 1:
            raise ValueError(f'微信分包声明或并行预加载配置错误 {name}')
    if (not data['loadFromSubpackage'] or data['subPrefix'] or not data['isCompressed']
            or list(game.rglob('*.data.bin')) != [blob] or any(remote.rglob('*.data.bin'))):
        raise ValueError('启动数据必须仅存在于微信 data-package 分包中')
    if blob.stat().st_size != data['optFileSize'] or data['optFileSize'] > MAX_BOOT or data['fileSize'] > MAX_ENTRY:
        raise ValueError('微信启动资源不匹配，或超过压缩 6 MiB / 解压 8 MiB 预算')
    # WXConvertCore names the bundle with the middle 16 digits of the uncompressed MD5.
    raw = decompress_startup(blob)
    if len(raw) != data['fileSize'] or hashlib.md5(raw).hexdigest()[8:24] != data['fileMD5']:
        raise ValueError('启动分包解压后长度或哈希与 Unity 导出不一致')
    index = read(game / 'sheets.json')
    framework = framework_path(game)
    source = framework.read_bytes()
    if framework.name != 'framework.js' and framework.name != framework_name(launch, source):
        raise ValueError('微信启动模块与 WASM 版本不一致')
    check_framework_syntax(framework)
    if not index or b'ShachangFetchSheet' not in source:
        raise ValueError('微信按需图集未接入')
    for name in SHARE_IMAGES:
        path = game / 'images' / name
        if (f'images/{name}'.encode() not in source or not path.is_file()
                or path.read_bytes() != (SHARE_DIR / name).read_bytes()):
            raise ValueError(f'微信分享图缺失或与源文件不一致 {name}')
    total = 0
    for name, entry in index.items():
        raw = (remote / 'StreamingAssets/Pixel' / entry['file']).read_bytes()
        digest = hashlib.sha256(raw).hexdigest()[:20]
        if len(raw) != entry['size'] or entry['file'] != f'{name}-{digest}.png':
            raise ValueError(f'图集文件与清单不一致 {name}')
        total += len(raw)
    print(f"启动分包 {data['optFileSize']} 字节，解压后 {data['fileSize']} 字节，按需图集 {len(index)} 张共 {total} 字节")


def pack_startup(blob, data, destination):
    # SDK versions bundle different Brotli encoders. Keep the smaller stream
    # only after verifying it decodes to exactly the same Unity resource bundle.
    target = destination / blob.name
    node = shutil.which('node') or '/Applications/ChatGPT.app/Contents/Resources/node'
    script = """
        const fs = require('fs'), z = require('zlib')
        const original = fs.readFileSync(process.argv[1])
        const raw = z.brotliDecompressSync(original)
        const packed = z.brotliCompressSync(raw, {params: {[z.constants.BROTLI_PARAM_QUALITY]: 11}})
        if (!z.brotliDecompressSync(packed).equals(raw)) throw Error('Brotli round trip failed')
        fs.writeFileSync(process.argv[2], packed.length < original.length ? packed : original)
    """
    subprocess.run([node, '-e', script, blob, target], check=True)
    data['optFileSize'] = target.stat().st_size


def package():
    export = WORK / 'Export'
    web = export / 'webgl'
    source = export / 'minigame'
    config = read(source / 'wx-game-kit/config.json')
    data = config['launch']['data']
    blob = source / 'data-package' / (data['fileMD5'] + '.data.bin')
    if (not data['loadFromSubpackage'] or not data['isCompressed'] or data['subPrefix']
            or not blob.is_file() or blob.stat().st_size != data['optFileSize']):
        raise ValueError('微信首包资源配置与导出文件不一致')
    if 'callMain(' not in (source / 'framework.js').read_text():
        raise ValueError('WebAssembly 缺少 Unity 启动入口')
    project = read(source / 'project.config.json')
    if project['appid'] != config['project']['app']['appID']:
        raise ValueError('小游戏 AppID 不一致')
    with tempfile.TemporaryDirectory(dir=BUILDS) as temp:
        stage = Path(temp)
        shutil.copytree(source, stage / 'minigame',
                        ignore=shutil.ignore_patterns('*.symbols.unityweb*'))
        adapt_wasm_loader(stage / 'minigame/framework.js')
        transpile_framework(stage / 'minigame/framework.js')
        entry = stage / 'minigame/game.js'
        launch = 'WXGameKit.loader.start()'
        script = entry.read_text()
        if script.count(launch) != 1:
            raise ValueError('无法确定微信启动计时位置')
        entry.write_text(script.replace(launch, 'GameGlobal.shachangLaunchTime = Date.now();\n    ' + launch))
        config['project']['app']['name'] = project['projectname']
        config['develop']['monitor'].update(showSuggestModal=False, enable=False, showResultAfterLaunch=False)
        if config['runtime']['bootConfig'].startswith('player-connection-ip='):
            config['runtime']['bootConfig'] = ''
        remote = stage / 'remote'
        remote.mkdir()
        pack_startup(blob, data, stage / 'minigame/data-package')
        write(stage / 'minigame/wx-game-kit/config.json', config)
        version_framework(stage / 'minigame')
        for folder in ('StreamingAssets', 'Assets'):
            if (web / folder).is_dir():
                shutil.copytree(web / folder, remote / folder)
        shutil.copyfile(SHEETS / 'sheets.json', stage / 'minigame/sheets.json')
        for name in SHARE_IMAGES:
            shutil.copyfile(SHARE_DIR / name, stage / 'minigame/images' / name)
        shutil.copytree(SHEETS / 'Pixel', remote / 'StreamingAssets/Pixel')
        check_resources(stage / 'minigame', remote)
        if OUTPUT.exists():
            previous = WORK / 'Previous'
            if previous.exists():
                shutil.rmtree(previous)
            OUTPUT.rename(previous)
        stage.rename(OUTPUT)
    set_cdn(LOCAL)
    print(f'微信项目 {GAME}\n待上传资源 {REMOTE}')


def set_cdn(url):
    url = url.rstrip('/')
    parts = urlsplit(url)
    if url != LOCAL and (parts.scheme != 'https' or not parts.hostname or '@' in parts.netloc
                         or parts.query or parts.fragment or any(c.isspace() for c in url)):
        raise SystemExit('请填写 HTTPS 资源根地址，例如 https://cdn.example.com/shachang')
    path = GAME / 'wx-game-kit/config.json'
    config = read(path)
    config['network'].update(dataFileCDN=url, streamingCDN=url)
    write(path, config)
    project = GAME / 'project.config.json'
    settings = read(project)
    settings['setting']['urlCheck'] = url != LOCAL
    write(project, settings)
    print(f'资源地址 {url}')


class ResourceHandler(SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header('Access-Control-Allow-Origin', '*')
        super().end_headers()


def serve():
    if not REMOTE.is_dir():
        raise SystemExit('请先构建微信小游戏')
    handler = partial(ResourceHandler, directory=str(REMOTE))
    with ThreadingHTTPServer(('127.0.0.1', urlsplit(LOCAL).port), handler) as server:
        print(f'{LOCAL} → {REMOTE}', flush=True)
        server.serve_forever()


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command', required=True)
    commands.add_parser('build')
    commands.add_parser('serve')
    commands.add_parser('check')
    commands.add_parser('cdn').add_argument('url', help='HTTPS 资源根地址，或 local 恢复本地调试')
    args = parser.parse_args()
    if args.command == 'build':
        build()
    elif args.command == 'check':
        check_resources(GAME, REMOTE)
    elif args.command == 'serve':
        serve()
    else:
        set_cdn(LOCAL if args.url == 'local' else args.url)
