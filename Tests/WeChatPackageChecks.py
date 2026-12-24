"""Run after wechat.py build. All mutation tests use temporary copies."""
from pathlib import Path
import shutil
import sys
import tempfile
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'Tools/WeChat'))
import local_split
import wechat


def check():
    wechat.check_resources(wechat.GAME, wechat.REMOTE)
    with tempfile.TemporaryDirectory() as directory:
        root = Path(directory)
        game = root / 'minigame'
        shutil.copytree(wechat.GAME, game)
        remote = root / 'remote'
        remote.mkdir()
        blob = next(game.glob('data-package/*.data.bin'))

        def reject(message):
            try:
                wechat.check_resources(game, remote)
            except ValueError as exc:
                assert message in str(exc), exc
            else:
                raise AssertionError(f'Expected failure: {message}')

        manifest = game / 'game.json'
        original = wechat.read(manifest)
        wechat.write(manifest, dict(original, parallelPreloadSubpackages=[{'name': 'wasmcode'}]))
        reject('并行预加载')
        wechat.write(manifest, original)
        for name in wechat.SHARE_IMAGES:
            image = game / 'images' / name
            image.write_bytes(b'bad')
            reject('微信分享图')
            shutil.copyfile(wechat.GAME / 'images' / name, image)
        misplaced = remote / blob.name
        blob.rename(misplaced)
        reject('data-package')
        misplaced.rename(blob)
        config = game / 'wx-game-kit/config.json'
        settings = wechat.read(config)
        data = settings['launch']['data']
        data['loadFromSubpackage'] = False
        wechat.write(config, settings)
        reject('data-package')
        data['loadFromSubpackage'] = True
        data['fileSize'] -= 1
        wechat.write(config, settings)
        reject('解压后长度')

        with patch.object(local_split, 'BUILDS', root):
            split = local_split.prepare(wechat.OUTPUT, 'http://127.0.0.1:8638')
        settings = wechat.read(split / 'wx-game-kit/config.json')['launch']['data']
        assert not settings['loadFromSubpackage'] and not settings['isCompressed']
        assert not (split / 'data-package').exists()
        for name in wechat.SHARE_IMAGES:
            assert (split / 'images' / name).read_bytes() == (wechat.SHARE_DIR / name).read_bytes()
        assert 'data-package' not in (split / 'game.json').read_text()
        local = split.parent / 'remote'
        small = local / (settings['fileMD5'] + '.data.bin')
        expected = dict(local_split.entries(wechat.decompress_startup(blob)))
        parts = sorted(local.glob(data['fileMD5'] + '-*.bin'))
        assert b''.join(p.read_bytes() for p in parts) == expected.pop(b'data.unity3d')
        assert dict(local_split.entries(small.read_bytes())) == expected
    print('PASS startup subpackage, parallel preload, CDN fallback guards and diagnostic split')


if __name__ == '__main__':
    check()
