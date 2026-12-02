# QQ 闊充箰鎺ュ叆銆奀hill with You銆嬫挱鏀惧櫒

鎶婃父鎴忕殑鏈湴闊充箰鎾斁鍣ㄦ帴鍒?QQ 闊充箰銆屾瘡鏃?0棣栥€嶃€併€岀寽浣犲枩娆紙绉佷汉鐢靛彴锛夈€嶄笌銆屾垜鍠滄銆嶏細**鍚姩鑷姩鎷夊彇涓夊ぇ姝屽崟锛屽苟鏀寔娓告垙鍐呬竴閿儹鍒锋柊**锛?鐐瑰紑鎵嶉€氳繃鏈満 `127.0.0.1` 涓浆鍘?QQ 闊充箰 CDN 鎷?**320k mp3** 娴侊紝**涓嶄笅杞姐€佷笉钀藉湴銆佷笉姹℃煋娓告垙瀛樻。**銆?
## 鏁堟灉

- **鐙珛銆屾瘡鏃?0棣栥€嶄笌銆岀寽浣犲枩娆€嶅弻鍒嗙被**锛氬乏涓婅鏍囩涓嬫媺妗嗘湯灏炬柊澧炵嫭绔嬬殑 **銆屾瘡鏃?0棣栥€?* 涓?**銆岀寽浣犲枩娆€?*锛堟瘡娆℃媺鍙?30 棣栦笉閲嶅绉佷汉鐢靛彴鎺ㄨ崘锛変袱涓閫夋锛屽嬀閫夌姸鎬佹寔涔呭寲鍦?`BepInEx/config/qqmusic_ui.json`銆?- **娓告垙鍐呫€屽埛鏂般€嶆寜閽?*锛氭挱鏀惧垪琛ㄩ潰鏉垮彸涓婅锛坄脳` 鍏抽棴鎸夐挳宸︿晶锛夋柊澧炲師鐢熸牱寮忕殑 **銆屽埛鏂般€?* 鎸夐挳鈥斺€旀棤闇€閲嶅惎娓告垙銆佷笉涓柇褰撳墠姝ｅ湪鎾斁鐨勬瓕鏇诧紝鐐逛竴涓嬪嵆鍙珛鍒绘崲涓€鎵瑰叏鏂扮殑銆岀寽浣犲枩娆€嶏紝骞跺悓姝ユ渶鏂扮殑銆屾瘡鏃?0棣栥€嶄笌浜戠銆屾垜鍠滄銆嶃€?- **浜戠銆屾垜鍠滄銆嶅父椹汇€屾敹钘忋€嶅垎绫?& 鍙屽悜鍚屾**锛?  - 鍚姩鍙婂埛鏂版椂鑷姩鎷夊彇浣?QQ 闊充箰璐﹀彿閲岀殑銆屾垜鍠滄銆嶆瓕鍗曪紙`dirid=201`锛夛紝甯搁┗鎸傝浇鍒版父鎴忕殑 **銆屾敹钘忋€?* 鍒嗙被涓嬨€?  - 鍦ㄦ父鎴忓垪琛ㄩ噷缁欎换浣?QQ 姝屾洸鐐瑰彸渚?`鈽哷 / `鈽卄 鏄熸爣锛屽悗鍙颁細瀹炴椂鍚屾鍔犲叆鎴栫Щ鍑轰綘 QQ 闊充箰浜戠鐨勩€屾垜鍠滄銆嶆瓕鍗曘€?- 鐐规瓕绾?1~3 绉掑悗寮€濮嬫挱鏀撅紙瑕佸厛鍙栦竴娆℃挱鏀惧湴鍧€ + 绛?Unity 缂撳啿棣栨锛夛紝浼樺厛 **320k mp3锛坄M800`锛?*锛屾棤璧勬簮鎴栨棤鏉冮檺鑷姩鍥為€€ **128k mp3锛坄M500`锛?*銆?- 鑷姩涓嬩竴棣栥€侀殢鏈恒€佹敹钘忋€佹嫋鍔ㄨ繘搴﹂兘鐓у父銆?- 纭洏鍗犵敤锛?锛堥煶棰戣蛋鍐呭瓨娴侊級锛涘彧鍦?`BepInEx/config/` 瀛樹簡 `qqmusic_cookie.txt` 涓庡嚑鍗佸瓧鐨?`qqmusic_ui.json`銆?
## 鐩綍

| 鏂囦欢 | 璇存槑 |
| --- | --- |
| `src/Plugin.cs` | 鎻掍欢婧愮爜锛欻armony 娉ㄥ叆 + 鏈湴 HTTP 涓浆 + 姣忔棩鎺ㄨ崘鎷夊彇 |
| `build/QqMusicBridge.dll` | 缂栬瘧浜х墿锛岄儴缃插埌 `BepInEx/plugins/` |
| `install.ps1` | 涓€閿儴缃诧紙妫€鏌?瀹夎 BepInEx銆佸鍒舵彃浠躲€佸彲閫夊啓鍏?Cookie锛?|
| `update-cookie.ps1` | 浠庡壀璐存澘鏇存柊鐧诲綍 Cookie |
| `_tools/` | 缂栬瘧宸ュ叿閾撅紙BepInEx 5.4.23.6 瀹夎鍖呫€丷oslyn csc銆乮lspycmd锛?|

## 瀹夎

```powershell
# 1. 鍏虫帀娓告垙
# 2. 閮ㄧ讲锛圔epInEx 宸茶鍒欏彧鏇存柊鎻掍欢锛?powershell -ExecutionPolicy Bypass -File "<repo>\install.ps1"

# 3. 鍐?Cookie锛堣涓嬭妭锛?```

娓告垙鐩綍锛歚<游戏目录>`

## 鏇存柊 Cookie锛堢櫥褰曟€佸け鏁堟椂锛?
`BepInEx\LogOutput.log` 閲屽嚭鐜?`[QQ] daily fetch failed` / `[QQ] no purl` 灏辨槸 Cookie 杩囨湡鎴栨帀鐧诲綍浜嗐€?
1. 娴忚鍣ㄦ墦寮€ <https://y.qq.com> 骞剁‘璁ゅ凡鐧诲綍銆?2. `F12` 鈫掋€屾帶鍒跺彴銆嶁啋 绮樿创鎵ц锛?
   ```js
   copy(document.cookie)
   ```

   锛坄qm_keyst` 鎭板ソ涓嶆槸 HttpOnly锛屾墍浠ヨ繖琛岃兘鎷垮埌锛涙嬁涓嶅埌灏辫蛋銆屽簲鐢?鈫?Cookie銆嶆墜鍔ㄥ鍒躲€傦級
3. 杩愯锛?
   ```powershell
   powershell -ExecutionPolicy Bypass -File "<repo>\update-cookie.ps1"
   ```

   鑴氭湰浼氳鍓创鏉匡紝鍐欏叆 `BepInEx\config\qqmusic_cookie.txt`銆?4. 閲嶅惎娓告垙銆?
## 鍘熺悊锛堜负浠€涔堣兘涓嶆敼娓告垙鏈綋锛?
- 娓告垙鎶娿€屾湰鍦伴煶涔愩€嶅瓨鍦ㄥ瓨妗ｉ噷锛屾瘡棣栧彧鏈?`{FilePath, UUID}` 涓や釜瀛楁锛屾挱鏀炬椂鎸?`FilePath` 璧?  `UnityWebRequestMultimedia.GetAudioClip`锛?mp3/.ogg/.wav锛夋垨 Media Foundation锛?m4a锛夈€?- 鎻掍欢鎵╁睍鑷畾涔変綅鏍囧織 `DailyTag = (AudioTag)32` 涓庣嫭绔嬭矾寰勬ā寮?`VirtualPathType = (AudioMode)2`锛氭棦鍦?`MusicTagListUI.Setup` 涓厠闅嗚拷鍔犮€屾瘡鏃?0棣栥€嶉€夐」锛屽張璁?QQ 铏氭嫙鏇茬洰瀹屽叏鑴辩娓告垙銆屽凡瀵煎叆 100 棣栵紙`AudioMode.LocalPc`锛夈€嶉厤棰濈粺璁★紱钀界洏鍓嶈嚜鍔ㄥ墺绂昏嚜瀹氫箟浣嶆爣蹇楋紝淇濊瘉鍗歌浇鎻掍欢鍚庡師鐗堝瓨妗ｅ畬鍏ㄥ共鍑€銆?- 鍚姩鏃跺苟琛屾媺鍙栥€屾瘡鏃?0棣栥€嶄笌銆屾垜鍠滄銆嶏紙`CgiGetDiss`, `dirid=201`锛夛紝鎸?`songMid` 鍘婚噸鍚堝苟锛氫粖鏃ユ帹鑽愭寕 `DailyTag`锛屼簯绔枩娆㈡寕 `AudioTag.Favorite`锛堥噸鍚堟洸鐩悓鏃舵寕涓や釜鏍囧織锛夛紱鎷︽埅 `RegisterFavoriteMusic` / `UnregisterFavoriteMusic`锛屽 QQ 鏇茬洰寮傛璋冪敤 `PlaylistDetailWrite`锛坄AddSonglist` / `DelSonglist`锛夊弻鍚戝悓姝ヤ簯绔€屾垜鍠滄銆嶃€?- 娓告垙鏉ュ彇闊抽鏃讹紝鎻掍欢鍏堟鏌ユ洸鐩厓鏁版嵁 `file.size_320mp3 > 0`锛屽湪鍗曟 `CgiGetVkey` 璇锋眰涓悓鏃剁敵璇?**320k mp3锛坄M800`锛変笌 128k mp3锛坄M500`锛?*锛堜紭鍏堢敤 320k锛屾棤鏉冮檺鎴栨棤 320k 婧愭椂闆堕澶栧欢杩熷洖閫€ 128k锛夛紝鍐?`302` 鎶?Unity 閫佸幓 CDN锛?  闊抽鐢辨父鎴忚嚜宸辨祦寮忚В鐮侊紝鎵€浠ョ鐩樹笉钀藉湴銆?- 鎾斁璺緞鐨勮ˉ涓侊細鍒楄〃鐐规瓕璧?`PlayArugumentMusic`锛岃嚜鍔ㄤ笅涓€棣栬蛋 `GetNextGameAudio`锛?  鍓嶈€呭湪 `AudioClip == null` 鏃剁敱鎻掍欢寮傛鎷夋祦鍚庡啀鎾紝鍚庤€呭紩鎿庤嚜宸变細鎸?URL 鍔犺浇銆?
## 宸茬煡闄愬埗

- **鏈€楂樻敮鎸?320k mp3锛坄M800`锛夛紝涓嶆敮鎸?FLAC 鏃犳崯**锛?  - 褰撳墠璐﹀彿鍏锋湁璞崕缁块捇鏉冪泭锛坄svip=1`銆乣music_lev_hq=1`锛夛紝缃戦〉鍗忚锛坄ct=24`锛夊嵆鍙洿鎺ユ嬁鍒?`M800`锛堝疄娴?320kbps MP3 娴侊紝30/30 棣栧叏閫氾級锛屾棩蹇椾細鎵撳嵃 `[320k]`銆?  - 鑻ュ悗缁細鍛樺埌鏈熸垨闄嶄负鏃?HQ 鏉冮檺鐨勭瓑绾э紙`M800` 杩斿洖 `101404`/`104003`锛夛紝鎴栨瀬灏戞暟鏇茬洰鏈韩鏃?320k 姣嶅甫锛坄size_320mp3 == 0`锛夛紝鎻掍欢浼氬湪鍚屼竴娆¤姹傚唴鑷姩鍥為€€鍒?**128k mp3锛坄M500`锛?*锛屾棩蹇楁墦鍗?`[128k]`銆?  - **涓轰粈涔堜笉鎺?FLAC锛坄F000`锛?*锛氳櫧鐒跺綋鍓嶈处鍙蜂篃鑳界鍑?`F000` 鍦板潃锛屼絾娓告垙鐨?`UnityWebRequestMultimedia` 娴佸紡瑙ｇ爜鍙 `.mp3/.ogg/.wav`锛涙棤鎹熸牸寮忓繀椤诲厛鏁撮涓嬭浇鍒版湰鍦颁复鏃舵枃浠跺啀璋冨師鐢熻В鐮佸櫒锛屼細鐮村潖銆岀函娴佸紡銆侀浂纾佺洏钀藉湴銆嶇殑璁捐銆?- **璺ㄩ浂鐐规垨鎹㈠彛鍛崇洿鎺ョ偣銆屽埛鏂般€?*锛氱偣鎾斁鍒楄〃闈㈡澘鍙充笂瑙掔殑銆屽埛鏂般€嶆寜閽嵆鍙湪绾挎媺鍙栨柊涓€鎵广€岀寽浣犲枩娆€嶅強鏈€鏂般€屾瘡鏃?0棣栥€?銆屾垜鍠滄銆嶏紝鏃犻渶閲嶅惎娓告垙銆?- **Cookie 鏄庢枃瀛樺湪鏈満**锛歚BepInEx/config/qqmusic_cookie.txt`锛屼换浣曟湰鏈虹▼搴忛兘鑳借锛屽埆澶栦紶銆?  涓嶇敤浜嗗氨鍦?QQ 闊充箰閲岄€€鍑虹櫥褰曪紝杩欎覆浼氳嚜鍔ㄤ綔搴熴€?- 闈炲畼鏂规帴鍙ｏ紝鑵捐涓€鏀瑰氨寰楄窡鐫€淇紱`[QQ]` 寮€澶寸殑鏃ュ織灏辨槸鎺掓煡鍏ュ彛锛坄BepInEx/LogOutput.log`锛夈€?- 30 棣栭噷濡傛灉鏈?VIP 闄愬埗/涓嬫灦鐨勬瓕锛屽彇涓嶅埌鍦板潃浼氬洖 502锛屾父鎴忎細鑷繁璺宠繃銆?
## 鍗歌浇

鍒犳帀娓告垙鐩綍涓嬭繖鍑犻」鍗冲彲锛堟父鎴忔湰浣撴枃浠舵病鍔ㄨ繃锛夛細

```
winhttp.dll
doorstop_config.ini
.doorstop_version
changelog.txt
BepInEx\
```

## 閲嶆柊缂栬瘧

鎺ㄨ崘鐢?`.NET 6` 鐩存帴椹卞姩鍐呯疆鐨?Roslyn `csc.dll`锛堝吋瀹瑰悗鍙?闈炰氦浜掔粓绔紝涓嶄細鍍?`net472\csc.exe` 閭ｆ牱鍋跺彂 `0x8007045A` 鍒濆鍖栧け璐ワ級锛?
```powershell
$csc = "<repo>\_tools\roslyn_4.8.0\tasks\netcore\bincore\csc.dll"
$g   = "<游戏目录>"
$m   = "$g\Chill With You_Data\Managed"
& dotnet $csc /noconfig /nostdlib /nologo /codepage:65001 /target:library /platform:x64 /langversion:7.3 `
  /out:"<repo>\build\QqMusicBridge.dll" `
  /r:"$m\mscorlib.dll" /r:"$m\System.dll" /r:"$m\System.Core.dll" /r:"$m\netstandard.dll" `
  /r:"$g\BepInEx\core\BepInEx.dll" /r:"$g\BepInEx\core\0Harmony.dll" `
  /r:"$m\UnityEngine.dll" /r:"$m\UnityEngine.CoreModule.dll" /r:"$m\UnityEngine.AudioModule.dll" `
  /r:"$m\UnityEngine.UI.dll" /r:"$m\UnityEngine.UIModule.dll" `
  /r:"$m\Unity.TextMeshPro.dll" /r:"$m\R3.dll" `
  /r:"$m\Assembly-CSharp.dll" /r:"$m\UniTask.dll" /r:"$m\ObservableCollections.dll" /r:"$m\Newtonsoft.Json.dll" `
  "<repo>\src\Plugin.cs"
```

鍙嶇紪璇戞父鎴忕▼搴忛泦锛堟敼琛ヤ竵鏃剁湅婧愮爜鐢級锛?
```powershell
& dotnet "<repo>\_tools\ilspycmd_8.2.0.7535\tools\net6.0\any\ilspycmd.dll" `
  -o "<repo>\_decomp" `
  "<游戏目录>\Chill With You_Data\Managed\Assembly-CSharp.dll"
```