# QQ Music Bridge 部署脚本（BepInEx 5 + 插件 + 可选 Cookie）
# 用法：
#   powershell -ExecutionPolicy Bypass -File install.ps1
#   powershell -ExecutionPolicy Bypass -File install.ps1 -GameDir "D:\SteamLibrary\steamapps\common\Chill with You Lo-Fi Story"
#   powershell -ExecutionPolicy Bypass -File install.ps1 -CookieFromClipboard
param(
    [string]$GameDir = '',
    [switch]$CookieFromClipboard
)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

function Find-GameDir {
    if ($GameDir) { return $GameDir }
    $cands = @()
    try {
        $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
        if ($steam) {
            $cands += (Join-Path ($steam -replace '/', '\') 'steamapps\common\Chill with You Lo-Fi Story')
        }
    } catch { }
    $cands += 'C:\Program Files (x86)\Steam\steamapps\common\Chill with You Lo-Fi Story'
    $cands += 'D:\SteamLibrary\steamapps\common\Chill with You Lo-Fi Story'
    $cands += 'E:\SteamLibrary\steamapps\common\Chill with You Lo-Fi Story'
    foreach ($c in $cands) {
        if (Test-Path (Join-Path $c 'Chill With You.exe')) { return (Resolve-Path $c).Path }
    }
    throw '没找到游戏目录，请用 -GameDir "<包含 Chill With You.exe 的目录>" 指定'
}

$game = Find-GameDir
if (-not (Test-Path (Join-Path $game 'Chill With You.exe'))) { throw "不是有效的游戏目录: $game" }
if (Get-Process 'Chill With You' -ErrorAction SilentlyContinue) { throw '游戏正在运行，请先关闭再部署' }
Write-Host "游戏目录: $game"

# 1) BepInEx
$bepDir = Join-Path $game 'BepInEx'
if (-not (Test-Path (Join-Path $bepDir 'core\BepInEx.dll'))) {
    $zip = Join-Path $here '_tools\BepInEx_win_x64_5.4.23.6.zip'
    if (-not (Test-Path $zip)) {
        $zip = Join-Path $env:TEMP 'BepInEx_win_x64_5.4.23.6.zip'
        if (-not (Test-Path $zip)) {
            Write-Host '下载 BepInEx 5.4.23.6 ...'
            $url = 'https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/BepInEx_win_x64_5.4.23.6.zip'
            if ($env:HTTP_PROXY) { Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing -Proxy $env:HTTP_PROXY }
            else { Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing }
        }
    }
    Write-Host '安装 BepInEx ...'
    Expand-Archive -Path $zip -DestinationPath $game -Force
} else {
    Write-Host 'BepInEx 已存在，跳过安装'
}

# 2) 插件
$dll = Join-Path $here 'build\QqMusicBridge.dll'
if (-not (Test-Path $dll)) {
    throw '找不到 build\QqMusicBridge.dll。请先按 README 从源码编译，或直接下载 Release 包（内含已编译插件与一键安装脚本）。'
}
$plugins = Join-Path $bepDir 'plugins'
New-Item -ItemType Directory -Force $plugins | Out-Null
Copy-Item $dll (Join-Path $plugins 'QqMusicBridge.dll') -Force
Write-Host "插件已部署: $(Join-Path $plugins 'QqMusicBridge.dll')"

# 3) Cookie
$cfg = Join-Path $bepDir 'config'
New-Item -ItemType Directory -Force $cfg | Out-Null
$cookieFile = Join-Path $cfg 'qqmusic_cookie.txt'
if ($CookieFromClipboard) {
    $raw = Get-Clipboard -Raw
    if ($raw) { $raw = $raw.Trim() }
    if (-not $raw -or $raw -notmatch 'uin=' -or $raw -notmatch 'qm_keyst=') {
        throw '剪贴板里没有有效的 QQ 音乐 Cookie（需同时包含 uin= 和 qm_keyst=）'
    }
    [IO.File]::WriteAllText($cookieFile, $raw, (New-Object System.Text.UTF8Encoding($false)))
    Write-Host 'Cookie 已从剪贴板写入'
} elseif (Test-Path $cookieFile) {
    Write-Host '已存在 Cookie 文件，保留不动'
} else {
    Write-Host '还没有 Cookie：按 README 在 y.qq.com 控制台执行 copy(document.cookie)，再运行 update-cookie.ps1'
}

Write-Host '完成。启动游戏后看 BepInEx\LogOutput.log 里的 [QQ] 日志。'