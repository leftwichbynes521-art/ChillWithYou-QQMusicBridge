# 从剪贴板更新 QQ 音乐登录 Cookie
# 用法：先在浏览器 y.qq.com 控制台执行 copy(document.cookie)，再运行本脚本
param(
    [string]$GameDir = 'E:\SteamLibrary\steamapps\common\Chill with You Lo-Fi Story'
)

$ErrorActionPreference = 'Stop'

$cookie = Get-Clipboard -Raw
if (-not $cookie) { throw '剪贴板为空' }
$cookie = $cookie.Trim()
if ($cookie -notmatch 'uin=' -or $cookie -notmatch 'qm_keyst=') {
    throw '剪贴板内容不像 QQ 音乐 Cookie（需同时包含 uin= 和 qm_keyst=）'
}

$cfg = Join-Path $GameDir 'BepInEx\config'
New-Item -ItemType Directory -Force $cfg | Out-Null
$file = Join-Path $cfg 'qqmusic_cookie.txt'
[IO.File]::WriteAllText($file, $cookie, (New-Object System.Text.UTF8Encoding($false)))

$uin = [regex]::Match($cookie, 'uin=([^;]+)').Groups[1].Value
Write-Host "已写入 $file"
Write-Host "账号 uin=$uin，重启游戏生效。"