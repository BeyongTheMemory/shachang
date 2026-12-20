# 无限沙场微信小游戏

微信 AppID 为 `wxdb92a67d61e1da55`，屏幕方向为竖屏。以下命令在项目根目录运行。

## 本地试玩

更新游戏后请先[重新导出](#更新游戏后重新导出)，再按 [SOP 的微信小游戏验收步骤](../../SOP.md#微信小游戏导出与验收)在开发者工具里实测。已有导出包时，本地试玩脚本直接打开旧包。

首次使用此 AppID 需要授权微信的 WXGameKit 启动插件（`wxe5a48f1ed5f544b7`）。如果模拟器黑屏且控制台显示「插件未授权使用」，请点击该报错旁的「添加插件」，用有权限的微信账号完成授权后重新编译。此时游戏还没开始下载首包，切换 CDN 无法解决授权问题。

双击 `Tools/WeChat/本地试玩.command`，它会把当前导出包切回本地资源地址，在需要时启动资源服务并打开微信开发者工具。首次没有构建产物时会先构建。若项目已经打开，请点「编译」刷新。

也可以运行 `python3 Tools/WeChat/wechat.py serve`，然后在开发者工具里导入 `Builds/WeChat/minigame`。默认地址 `http://127.0.0.1:8618` 仅供这台 Mac 的模拟器使用。调试时保持服务运行，按 Ctrl+C 停止。手机无法通过这个地址访问 Mac。

### 模拟器长时间停在资源加载页

先核对标准包的请求和模拟器日志。若大包下载成功后仍停在解压或挂载阶段，可双击 [分块试玩.command](分块试玩.command)。它读取最近一次本地导出，保留原 WASM，用 Node.js 解压 Unity 资源，将最大的 `data.unity3d` 按 4 MiB 分块传输，在内存中按顺序复原后再启动游戏。其余资源仍由微信 SDK 挂载。音频使用微信 SDK 的初始化函数。需要 Python 3 和 Node.js。

脚本只写入 `Builds/WeChatSplit`，本地服务监听 `127.0.0.1:8638`。保持窗口打开，结束时按 Ctrl+C。请勿上传该副本。记录验收结果时区分标准包与分块副本。

在项目根目录运行 `bash Tools/WeChat/分块试玩.command --checkpoints Tests/Consequences.txt` 可自动回放因果事件。控制台显示 `Checked 12 road event pages` 表示全部检查点已加载。回放使用预览时钟，正常操作试玩时请不带参数重新启动，项目已打开时点「编译」。

## 上传资源并切换到云端

1. 只将 `Builds/WeChat/remote/` **里面的内容**原样上传，保留文件名和目录层级。例如上传到 `https://cdn.example.com/shachang/` 时，资源包路径应为 `https://cdn.example.com/shachang/<哈希>.data.bin`，同级放 `StreamingAssets/`。不要给二进制文件额外设置 `Content-Encoding: br`，微信加载器会处理包内压缩。更新时保留旧版本仍在使用的文件。
2. 在微信公众平台为该小游戏配置资源域名，包含 request 和 downloadFile 合法域名。确认 HTTPS 下能直接下载文件。
3. 替换示例地址，运行 `python3 Tools/WeChat/wechat.py cdn https://cdn.example.com/shachang`。此命令只修改本地小游戏的 `wx-game-kit/config.json` 和项目域名校验选项，不上传文件。无需重新构建 Unity。
4. 在开发者工具里重新编译 `Builds/WeChat/minigame`，确认网络请求使用云端地址，再做真机预览。发布前检查开发者工具本地设置中已启用域名校验。恢复本地地址可运行 `python3 Tools/WeChat/wechat.py cdn local`。

## 更新游戏后重新导出

使用 macOS、Python 3.9+、Node.js 24、Unity 6000.7.0f1 和 WebGL Build Support。首次运行 `npm install --prefix Tools/WeChat` 安装 sharp。运行 `python3 Tools/WeChat/wechat.py build` 导出，首次下载微信 SDK 0.1.35 并校验 SHA-256。构建副本位于 `Builds/WeChatUnity`，其中的文件会被重新生成，请在原项目中修改游戏。日志见 `Logs/WeChatBuild.log`。

每次导出都会更新 `Builds/WeChat` 并恢复本地调试地址。首包包含字体、剧情、开场、菜单和默认头像所需图片。选将、行军、战斗等图集按需从 `network.streamingCDN` 下的 `StreamingAssets/Pixel/` 读取。开发机的压缩缓存放在 `Builds/WeChatSheetCache`。运行 `python3 Tools/WeChat/wechat.py check` 校验首包和图集清单。切到云端前请上传完整的远程目录，再运行上述 cdn 命令。详见 [SOP 中的资源验收](../../SOP.md#微信资源压缩与按需加载)。
