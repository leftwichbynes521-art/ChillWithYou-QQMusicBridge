# Chill with You · QQ 音乐流式接入

把《Chill with You Lo-Fi Story》自带的音乐播放器接到你的 QQ 音乐账号：
**每日30首 / 猜你喜欢（私人电台）/ 我喜欢（云端双向同步）**，点开才实时流式播放 **最高 320k MP3**，
**零硬盘占用、不落盘、不改游戏本体、不污染原版存档**。

![游戏内效果](docs/screenshot.jpg)

> 非官方 Mod，与腾讯、Nestopi 均无关联。使用前请先看 [DISCLAIMER.md](DISCLAIMER.md)。

## 功能

- 左上角歌单下拉框新增 **「每日30首」** 与 **「猜你喜欢」** 两个独立分类，勾选状态持久化。
- **「收藏」分类双向同步** QQ 音乐云端「我喜欢」：游戏里点 `☆` / `★` 会实时加入或移出云端歌单。
- 播放列表右上角 **「刷新」** 按钮：不重启、不打断当前播放，随时换一批推荐或热重载 Cookie。
- 优先 **320k mp3（`M800`）**，无 HQ 权限或无 320k 母带时同请求自动回退 **128k mp3（`M500`）**。
- QQ 虚拟曲目独立于游戏「已导入 100 首」配额，卸载后原版存档保持干净。

## 安装（普通玩家）

1. 到 [Releases](../../releases) 下载最新 `ChillWithYou_QQMusicBridge_v*.zip`。
2. **关闭游戏**，解压后双击 `1_一键安装或更新Mod.bat`（会自动找 Steam 游戏目录）。
3. 浏览器打开 <https://y.qq.com> 登录，按 `F12` 在控制台执行 `copy(document.cookie)`。
4. 双击 `2_一键导入剪贴板Cookie.bat`，从 Steam 启动游戏。

详细图文见 [docs/玩家使用说明.md](docs/玩家使用说明.md)。

## 从源码编译

需要 Windows + .NET Framework 4.8 运行时；编译器用 Roslyn（仓库不含 `_tools/`，可自行到 NuGet 取
`Microsoft.Net.Compilers.Toolset` 解压出 `tasks\net472\csc.exe`）。

```powershell
$csc = "<Roslyn>\tasks\net472\csc.exe"
$g   = "<游戏目录>"                         # 含 Chill With You.exe
$m   = "$g\Chill With You_Data\Managed"
& $csc /nologo /target:library /platform:x64 /langversion:7.3 `
  /out:".\build\QqMusicBridge.dll" `
  /r:"$g\BepInEx\core\BepInEx.dll" /r:"$g\BepInEx\core\0Harmony.dll" `
  /r:"$m\UnityEngine.dll" /r:"$m\UnityEngine.CoreModule.dll" /r:"$m\UnityEngine.AudioModule.dll" `
  /r:"$m\UnityEngine.UI.dll" /r:"$m\UnityEngine.UIModule.dll" `
  /r:"$m\Unity.TextMeshPro.dll" /r:"$m\R3.dll" `
  /r:"$m\Assembly-CSharp.dll" /r:"$m\netstandard.dll" `
  /r:"$m\UniTask.dll" /r:"$m\ObservableCollections.dll" /r:"$m\Newtonsoft.Json.dll" `
  ".\src\Plugin.cs"
```

编译产物放 `build\QqMusicBridge.dll`，再运行 `install.ps1` 部署（脚本会在缺 BepInEx 时自动下载 5.4.23.6）。

## Cookie 更新

登录态过期时（日志出现 `[QQ] daily fetch failed` / `[QQ] no purl`）：

1. 浏览器登录 <https://y.qq.com>，`F12` 控制台执行 `copy(document.cookie)`；
2. 运行 `update-cookie.ps1`（读剪贴板写入 `<游戏目录>\BepInEx\config\qqmusic_cookie.txt`）；
3. 重启游戏，或直接点游戏内「刷新」。

> Cookie 只保存在你本机，**不要**把 `qqmusic_cookie.txt` 发给任何人，也不要提交进任何仓库。

## 已知限制

- 最高 **320k mp3**，不接 FLAC（游戏流式解码只认 mp3/ogg/wav；无损需整首落盘，违背零占用设计）。
- 依赖 QQ 音乐**非公开接口**，腾讯改动后可能失效；`BepInEx\LogOutput.log` 里 `[QQ]` 日志是排查入口。
- 数字专辑/无版权曲目取不到地址会自动跳过；账号需要有对应播放权限。
- 游戏窗口失焦时会暂停（Unity 默认行为），不是 Mod 的问题。

## 卸载

关闭游戏后双击 `3_一键卸载Mod.bat`；或手动删游戏目录下：
`winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`、`changelog.txt`、`BepInEx\`。

## 目录

| 路径 | 说明 |
| --- | --- |
| `src/Plugin.cs` | 插件源码（Harmony 注入 + 本地 HTTP 中转 + 歌单拉取） |
| `install.ps1` | 部署脚本（自动定位游戏、下载 BepInEx、复制插件、可选导入 Cookie） |
| `update-cookie.ps1` | 从剪贴板更新 Cookie |
| `docs/玩家使用说明.md` | 玩家向图文说明 |
| `docs/DEVELOPMENT.md` | 开发/调试笔记（编译、反编译、接口细节） |

## 许可

本仓库代码以 [MIT](LICENSE) 发布。BepInEx、Unity 及游戏相关资源版权归各自所有者；
发布包中的 BepInEx 二进制遵循其 LGPL 许可。