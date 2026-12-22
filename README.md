# Chill with You · QQ 音乐流式接入 & 自由布局 Mod

把《Chill with You Lo-Fi Story》自带的音乐播放器接到你的 QQ 音乐账号：
**每日30首 / 猜你喜欢（私人电台）/ 我喜欢（云端双向同步）**，点开才实时流式播放 **最高 320k MP3**，
**零硬盘占用、不落盘、不改游戏本体、不污染原版存档**；同时支持 **音乐面板与主界面全部按钮自由拖拽排版** 及 **设置界面防遮挡**。

![游戏内效果](docs/screenshot.jpg)

> 非官方 Mod，与腾讯、Nestopi 均无关联。使用前请先看 [DISCLAIMER.md](DISCLAIMER.md)。

## 功能亮点

- **专属双推荐分类**：左上角歌单下拉框新增 **「每日30首」** 与 **「猜你喜欢」**（私人电台每次拉取 30 首不重复推荐）两个独立分类，勾选状态持久化。
- **云端「我喜欢」双向同步**：游戏「收藏」分类自动加载你 QQ 音乐账号的「我喜欢」歌单；在游戏列表里点 `☆` / `★` 会实时加入或移出云端「我喜欢」。
- **游戏内一键「刷新」按钮**：播放列表右上角（`×` 关闭按钮左侧）新增 **「刷新」** 按钮——不重启游戏、不打断当前播放，随时换一批新推荐或免重启热重载刚填好的 Cookie。
- **最高 320k 高音质纯流式**：有绿钻 HQ 权益自动拉取 **320k mp3（`M800`）**，无权限或无 320k 母带时同请求无缝回退 **128k mp3（`M500`）**；独立于游戏「已导入 100 首」本地配额。
- **主界面自由拖拽排版 & 设置防遮挡（`v1.1.1` 优化）**：
  - 首次启动保持游戏原版默认位置；**播放器控制栏、播放列表面板（拖顶部标题栏）与主界面全部功能按键** 均支持鼠标左键自由拖动到任意位置，自动记忆坐标（`BepInEx\config\qqmusic_layout.json`）。
  - 播放器拖到上半屏时音量条自动**向下展开**，拖回下半屏自动**还原向上展开**。
  - **设置 → 常规** 底部新增对称居中的 **「重置按钮位置」**（一键还原所有按键与播放器默认位置）与 **「锁定位置：关/开」**（锁定后禁止拖拽防误触）；单个元素也支持 **`Ctrl + 右键`** 复位。
  - 打开设置界面（`SettingUI`）时自动置顶层级，彻底避免被音乐进度条或其它 HUD 按钮遮挡。

## 快速安装 / 一键更新（普通玩家）

1. 到 [Releases](../../releases) 下载最新 `ChillWithYou_QQMusicBridge_v1.1.1.zip`。
2. 解压后直接双击 **`1_一键安装或更新Mod.bat`**：
   - **新玩家**：自动定位 Steam 游戏目录，装好 BepInEx 框架与本插件；
   - **老玩家更新**：自动识别已安装的旧版，**仅无损覆盖更新 `QqMusicBridge.dll`**，自动保留你原来的 QQ 音乐 Cookie 与全部个人配置（若游戏正开着，脚本会提示按 `Y` 自动关闭游戏再更新）。
3. *(仅首次安装需要)* 浏览器打开 <https://y.qq.com> **确认已登录**，按 `F12` 切到 **「控制台」(Console)**，点底部蓝色 `>` 光标处：
   - 若粘贴时出现黄色防粘贴提示，中文浏览器手敲 **`允许粘贴`** 回车（英文敲 `allow pasting` 回车）；
   - 输入 `copy(document.cookie)` 并回车，看到 **`undefined`** 即复制成功（**注意：此时不要截图或再复制别的内容，以免顶掉剪贴板**）。
4. *(仅首次安装需要)* 双击 `2_一键导入剪贴板Cookie.bat`，启动游戏即可畅听（如果游戏已开着，直接点播放列表右上角 **「刷新」** 免重启生效）。

更详细的避坑教程与排查指南见 [docs/玩家使用说明.md](docs/玩家使用说明.md)。

## 从源码编译

需要 Windows + .NET 6（或 .NET Framework 4.8）；编译器使用 Roslyn（仓库不含 `_tools/`，可自行到 NuGet 取 `Microsoft.Net.Compilers.Toolset`）。

```powershell
$csc = "<Roslyn>\tasks\netcore\bincore\csc.dll"
$g   = "<游戏目录>"                         # 含 Chill With You.exe
$m   = "$g\Chill With You_Data\Managed"
& dotnet $csc /noconfig /nostdlib /nologo /codepage:65001 /target:library /platform:x64 /langversion:7.3 `
  /out:".\build\QqMusicBridge.dll" `
  /r:"$m\mscorlib.dll" /r:"$m\System.dll" /r:"$m\System.Core.dll" /r:"$m\netstandard.dll" `
  /r:"$g\BepInEx\core\BepInEx.dll" /r:"$g\BepInEx\core\0Harmony.dll" `
  /r:"$m\UnityEngine.dll" /r:"$m\UnityEngine.CoreModule.dll" /r:"$m\UnityEngine.AudioModule.dll" `
  /r:"$m\UnityEngine.UI.dll" /r:"$m\UnityEngine.UIModule.dll" /r:"$m\UnityEngine.InputLegacyModule.dll" `
  /r:"$m\Unity.TextMeshPro.dll" /r:"$m\R3.dll" `
  /r:"$m\Assembly-CSharp.dll" /r:"$m\UniTask.dll" /r:"$m\ObservableCollections.dll" /r:"$m\Newtonsoft.Json.dll" `
  ".\src\Plugin.cs"
```

编译产物放 `build\QqMusicBridge.dll`，再运行 `install.ps1` 部署（脚本会在缺 BepInEx 时自动下载 5.4.23.6）。

## Cookie 更新

网页登录态隔一段时间会自然过期（表现为刷不出「猜你喜欢」或切歌跳过）：

1. 浏览器登录 <https://y.qq.com>，`F12` 控制台执行 `copy(document.cookie)`（不要截图顶掉剪贴板）；
2. 运行 `update-cookie.ps1` 或双击 `2_一键导入剪贴板Cookie.bat`；
3. 游戏内直接点右上角 **「刷新」** 按钮立即生效（无需重启游戏）。

> Cookie 只保存在你本机，**不要**把 `qqmusic_cookie.txt` 发给任何人，也不要提交进任何仓库。

## 已知限制

- 最高 **320k mp3**，不接 FLAC（游戏流式解码只认 mp3/ogg/wav；无损需整首落盘，违背零占用设计）。
- 依赖 QQ 音乐**非公开接口**，腾讯改动后可能失效；`BepInEx\LogOutput.log` 里 `[QQ]` 日志是排查入口。
- 数字专辑/无版权曲目取不到地址会自动跳过；账号需要有对应播放权限。
- 游戏窗口失焦时会暂停（Unity 默认行为），不是 Mod 的问题。

## 卸载

关闭游戏后双击 `3_一键卸载Mod.bat`（若装有其它 BepInEx Mod 会智能保留框架只删本插件）；或手动删游戏目录下：
`winhttp.dll`、`doorstop_config.ini`、`.doorstop_version`、`changelog.txt`、`BepInEx\`。

## 目录

| 路径 | 说明 |
| --- | --- |
| `src/Plugin.cs` | 插件源码（Harmony 注入 + 本地 HTTP 中转 + 歌单拉取 + 自由拖拽布局） |
| `install.ps1` | 部署脚本（自动定位游戏、下载 BepInEx、复制插件、可选导入 Cookie） |
| `update-cookie.ps1` | 从剪贴板更新 Cookie |
| `docs/玩家使用说明.md` | 玩家向手把手安装与避坑说明 |
| `docs/DEVELOPMENT.md` | 开发/调试笔记（编译、反编译、接口细节） |

## 许可

本仓库代码以 [MIT](LICENSE) 发布。BepInEx、Unity 及游戏相关资源版权归各自所有者；
发布包中的 BepInEx 二进制遵循其 LGPL 许可。
