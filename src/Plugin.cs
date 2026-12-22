using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Logging;
using Bulbul;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace QqMusicBridge
{
    public class Track
    {
        public string Id;
        public string SongMid;
        public long SongId;
        public int SongType;
        public string MediaMid;
        public bool Has320;
        public bool InDaily;
        public bool InGuess;
        public bool InCloudFav;
        public string Title;
        public string Artist;
        public string Ext;
        public string FilePath;
    }

    [BepInPlugin("qqmusic.bridge", "QQ Music Bridge", "1.1.1")]
    public class Plugin : BaseUnityPlugin
    {
        internal const AudioTag DailyTag = (AudioTag)32;
        internal const AudioTag GuessTag = (AudioTag)64;
        internal const AudioTag CustomTagMask = DailyTag | GuessTag;
        internal const AudioMode VirtualPathType = (AudioMode)2;
        internal const string DailyTagLabel = "每日30首";
        internal const string GuessTagLabel = "猜你喜欢";

        internal static ManualLogSource Log;
        internal static List<Track> Tracks = new List<Track>();
        internal static Dictionary<string, Track> TracksByUrl = new Dictionary<string, Track>();
        internal static Dictionary<string, Track> TracksByName = new Dictionary<string, Track>();
        internal static Dictionary<string, Track> TracksByMid = new Dictionary<string, Track>();
        internal static Dictionary<string, GameAudioInfo> Infos = new Dictionary<string, GameAudioInfo>();
        internal static string BaseUrl;
        internal static string CookiePath;
        internal static string UiStatePath;
        internal static string LayoutPath;
        internal static int Port = 19373;
        internal static Task FetchTask;
        internal static bool IsRefreshing;

        // Cached UI references for live refresh & native button styling
        internal static FacilityMusic ActiveFacilityMusic;
        internal static MusicPlayListView ActivePlayListView;
        internal static Sprite CachedPillSprite;
        internal static Sprite CachedPillHoverSprite;
        internal static Image.Type CachedPillImageType = Image.Type.Sliced;
        internal static TMP_FontAsset CachedFont;
        internal static Material CachedFontMat;

        private void Awake()
        {
            Log = Logger;
            Port = MiniHttp.Start(Port);
            BaseUrl = "http://127.0.0.1:" + Port + "/qq/";
            CookiePath = Path.Combine(Paths.ConfigPath, "qqmusic_cookie.txt");
            UiStatePath = Path.Combine(Paths.ConfigPath, "qqmusic_ui.json");
            LayoutPath = Path.Combine(Paths.ConfigPath, "qqmusic_layout.json");
            LayoutStore.Load(LayoutPath);
            QqApi.Init(CookiePath);
            FetchTask = Task.Run(delegate { FetchAll(); });
            HarmonyLib.Harmony harmony = new HarmonyLib.Harmony("qqmusic.bridge");
            harmony.PatchAll(typeof(PatchMusicServiceLoad));
            harmony.PatchAll(typeof(PatchPlayMusicInPlaylist));
            harmony.PatchAll(typeof(PatchPlayArugumentMusic));
            harmony.PatchAll(typeof(PatchGetAudioClipName));
            harmony.PatchAll(typeof(PatchGameAudioInfoGetAudioClip));
            harmony.PatchAll(typeof(PatchGameAudioInfoUnloadAudioClip));
            harmony.PatchAll(typeof(PatchGameAudioInfoReloadLocalAudio));
            harmony.PatchAll(typeof(PatchRegisterFavoriteMusic));
            harmony.PatchAll(typeof(PatchUnregisterFavoriteMusic));
            harmony.PatchAll(typeof(PatchMusicSettingSaveReady));
            harmony.PatchAll(typeof(PatchMusicTagListUISetup));
            harmony.PatchAll(typeof(PatchMusicTagListUISetTitle));
            harmony.PatchAll(typeof(PatchMusicPlayListViewSetup));
            harmony.PatchAll(typeof(PatchSettingUIActivate));
            Log.LogInfo("QQ Music Bridge 1.1.1 ready. port=" + Port + " login=" + QqApi.Ready);
        }

        private void FetchAll()
        {
            try
            {
                int dailyCount;
                int guessCount;
                int favCount;
                List<Track> list = QqApi.FetchMerged(out dailyCount, out guessCount, out favCount);
                if (list != null && list.Count > 0)
                {
                    ApplyFetchedTracks(list, null);
                    int hqCount = 0;
                    foreach (Track t in list) { if (t.Has320) hqCount++; }
                    Log.LogInfo("[QQ] tracks loaded: daily=" + dailyCount + " guess=" + guessCount + " cloudFav=" + favCount + " merged=" + list.Count + " (320k meta: " + hqCount + ")");
                    return;
                }
            }
            catch (Exception e)
            {
                Log.LogError("[QQ] fetch failed: " + e.Message);
            }
            LoadFallbackJson();
        }

        internal static void ApplyFetchedTracks(List<Track> list, Track keepPlayingTrack)
        {
            lock (Tracks)
            {
                Tracks.Clear();
                TracksByUrl.Clear();
                TracksByName.Clear();
                TracksByMid.Clear();
                foreach (Track t in list)
                {
                    if (string.IsNullOrEmpty(t.Id)) continue;
                    Tracks.Add(t);
                    TracksByMid[t.Id] = t;
                    TracksByName[t.Id + "." + t.Ext] = t;
                    TracksByUrl[BaseUrl + t.Id + "." + t.Ext] = t;
                }
                if (keepPlayingTrack != null && !string.IsNullOrEmpty(keepPlayingTrack.Id) && !TracksByMid.ContainsKey(keepPlayingTrack.Id))
                {
                    TracksByMid[keepPlayingTrack.Id] = keepPlayingTrack;
                    TracksByName[keepPlayingTrack.Id + "." + keepPlayingTrack.Ext] = keepPlayingTrack;
                    TracksByUrl[BaseUrl + keepPlayingTrack.Id + "." + keepPlayingTrack.Ext] = keepPlayingTrack;
                }
            }
        }

        private void LoadFallbackJson()
        {
            try
            {
                string path = Path.Combine(Paths.ConfigPath, "qqmusic_tracks.json");
                if (!File.Exists(path)) return;
                JArray arr = JArray.Parse(File.ReadAllText(path, Encoding.UTF8));
                List<Track> list = new List<Track>();
                foreach (JToken item in arr)
                {
                    Track t = new Track();
                    t.Id = (string)item["id"];
                    t.SongMid = t.Id;
                    t.Title = (string)item["title"];
                    t.Artist = (string)item["artist"];
                    t.FilePath = (string)item["file"];
                    t.InDaily = true;
                    t.Ext = "ogg";
                    if (!string.IsNullOrEmpty(t.Id)) list.Add(t);
                }
                ApplyFetchedTracks(list, null);
                Log.LogWarning("[QQ] fallback json tracks: " + list.Count);
            }
            catch (Exception e)
            {
                Log.LogError("[QQ] fallback json failed: " + e.Message);
            }
        }

        internal static void LoadUiState(out int customMask, out bool hasVanillaTags)
        {
            customMask = (int)(DailyTag | GuessTag);
            hasVanillaTags = true;
            try
            {
                if (!File.Exists(UiStatePath)) return;
                JObject obj = JObject.Parse(File.ReadAllText(UiStatePath, Encoding.UTF8));
                if (obj["customMask"] != null)
                {
                    customMask = (int)obj["customMask"];
                    hasVanillaTags = obj["hasVanillaTags"] == null || (bool)obj["hasVanillaTags"];
                }
                else
                {
                    bool dailyEnabled = obj["dailyEnabled"] == null || (bool)obj["dailyEnabled"];
                    bool onlyDaily = obj["onlyDaily"] != null && (bool)obj["onlyDaily"];
                    customMask = dailyEnabled ? (int)DailyTag : 0;
                    hasVanillaTags = !onlyDaily;
                }
            }
            catch { }
        }

        internal static void SaveUiState(int customMask, bool hasVanillaTags)
        {
            try
            {
                string json = "{\"customMask\":" + customMask + ",\"hasVanillaTags\":" + (hasVanillaTags ? "true" : "false") + "}";
                File.WriteAllText(UiStatePath, json, Encoding.UTF8);
            }
            catch { }
        }

        internal static GameAudioInfo GetInfo(Track t)
        {
            string uuid = "qqm-" + t.Id;
            AudioTag tag = (AudioTag)0;
            if (t.InDaily) tag = tag | DailyTag;
            if (t.InGuess) tag = tag | GuessTag;
            if (t.InCloudFav) tag = tag | AudioTag.Favorite;

            GameAudioInfo info;
            if (Infos.TryGetValue(uuid, out info) && info != null)
            {
                info.PathType = VirtualPathType;
                info.Tag = tag;
                info.Title = t.Title;
                info.Credit = t.Artist;
                return info;
            }
            info = new GameAudioInfo();
            info.IsUnlocked = true;
            info.PathType = VirtualPathType;
            info.AudioClip = null;
            info.Tag = tag;
            info.Title = t.Title;
            info.Credit = t.Artist;
            info.LocalPath = BaseUrl + t.Id + "." + t.Ext;
            info.UUID = uuid;
            Infos[uuid] = info;
            return info;
        }

        internal static void SyncTracksIntoService(MusicService svc)
        {
            if (svc == null) return;
            List<Track> tracks;
            lock (Tracks) tracks = new List<Track>(Tracks);

            MethodInfo addEntry = AccessTools.Method(typeof(MusicService), "AddMusicEntry");
            FieldInfo allField = AccessTools.Field(typeof(MusicService), "_allMusicList");
            FieldInfo shuffleField = AccessTools.Field(typeof(MusicService), "shuffleList");
            List<GameAudioInfo> allList = (List<GameAudioInfo>)allField.GetValue(svc);
            if (allList == null) return;

            GameAudioInfo playing = svc.PlayingMusic;
            List<GameAudioInfo> mine = new List<GameAudioInfo>();
            HashSet<GameAudioInfo> mineSet = new HashSet<GameAudioInfo>();

            // Collect existing virtual items in _allMusicList before replacing
            List<GameAudioInfo> oldVirtuals = new List<GameAudioInfo>();
            foreach (GameAudioInfo item in allList)
            {
                if (IsVirtual(item)) oldVirtuals.Add(item);
            }
            HashSet<GameAudioInfo> existingSet = new HashSet<GameAudioInfo>(oldVirtuals);

            foreach (Track t in tracks)
            {
                GameAudioInfo info = GetInfo(t);
                if (info == null) continue;
                if (!existingSet.Contains(info))
                {
                    addEntry.Invoke(svc, new object[] { info });
                }
                mine.Add(info);
                mineSet.Add(info);
            }

            // Remove stale virtual items (keep PlayingMusic alive if it was an old radio song)
            foreach (GameAudioInfo oldItem in oldVirtuals)
            {
                if (!mineSet.Contains(oldItem))
                {
                    if (oldItem == playing)
                    {
                        oldItem.Tag = (AudioTag)0;
                        mine.Add(oldItem);
                        mineSet.Add(oldItem);
                    }
                    else
                    {
                        allList.Remove(oldItem);
                        if (oldItem.UUID != null) Infos.Remove(oldItem.UUID);
                        try { oldItem.UnloadAudioClip(); } catch { }
                    }
                }
            }

            // Place active QQ tracks at the top in exact merged order
            allList.RemoveAll(delegate (GameAudioInfo x) { return x != null && mineSet.Contains(x); });
            allList.InsertRange(0, mine);

            List<GameAudioInfo> shuffleList = shuffleField != null ? (List<GameAudioInfo>)shuffleField.GetValue(svc) : null;
            if (shuffleList != null)
            {
                shuffleList.RemoveAll(delegate (GameAudioInfo x) { return x != null && (IsVirtual(x) || mineSet.Contains(x)); });
                if (svc.IsShuffle)
                {
                    List<GameAudioInfo> shuffledMine = new List<GameAudioInfo>(mine);
                    System.Random rng = new System.Random();
                    for (int i = shuffledMine.Count - 1; i > 0; i--)
                    {
                        int j = rng.Next(i + 1);
                        GameAudioInfo tmp = shuffledMine[i];
                        shuffledMine[i] = shuffledMine[j];
                        shuffledMine[j] = tmp;
                    }
                    shuffleList.InsertRange(0, shuffledMine);
                }
                else
                {
                    shuffleList.InsertRange(0, mine);
                }
            }

            MusicSettingV2 setting = SaveDataManager.Instance.MusicSetting;
            AudioTag activeTag = (setting != null && setting.CurrentAudioTag != null) ? setting.CurrentAudioTag.Value : (AudioTag.All | CustomTagMask);
            List<GameAudioInfo> source = (svc.IsShuffle && shuffleList != null) ? shuffleList : allList;

            IList<GameAudioInfo> playList = (IList<GameAudioInfo>)svc.CurrentPlayList;
            playList.Clear();
            foreach (GameAudioInfo item in source)
            {
                if (item != null && (activeTag & item.Tag) != 0)
                {
                    playList.Add(item);
                }
            }
            svc.SetIsAllExcludedMusicFromPlaylist();
            Log.LogInfo("[QQ] synced " + mine.Count + " entries, all=" + allList.Count + " cur=" + svc.CurrentPlayList.Count);
        }

        internal static async UniTaskVoid RefreshFromUiAsync(QqRefreshButton btn)
        {
            if (IsRefreshing) return;
            IsRefreshing = true;
            if (btn != null) btn.SetStatus("刷新中", false);

            try
            {
                if (ActiveFacilityMusic != null)
                {
                    FieldInfo seField = AccessTools.Field(typeof(FacilityMusic), "_systemSeService");
                    object seObj = seField != null ? seField.GetValue(ActiveFacilityMusic) : null;
                    if (seObj != null)
                    {
                        MethodInfo playClick = AccessTools.Method(seObj.GetType(), "PlayClick");
                        if (playClick != null) playClick.Invoke(seObj, null);
                    }
                }
            }
            catch { }

            try
            {
                MusicService svc = ActiveFacilityMusic != null ? ActiveFacilityMusic.MusicService : null;
                Track keepPlaying = (svc != null && IsVirtual(svc.PlayingMusic)) ? FindTrack(svc.PlayingMusic) : null;

                int dailyCount = 0;
                int guessCount = 0;
                int favCount = 0;
                List<Track> fetched = await Task.Run(delegate
                {
                    QqApi.Init(CookiePath);
                    return QqApi.FetchMerged(out dailyCount, out guessCount, out favCount);
                });

                await UniTask.SwitchToMainThread();

                if (!QqApi.Ready)
                {
                    Log.LogWarning("[QQ] manual refresh aborted: cookie not configured or invalid");
                    if (btn != null) btn.SetStatus("未填Cookie", false);
                }
                else if (fetched != null && fetched.Count > 0)
                {
                    ApplyFetchedTracks(fetched, keepPlaying);
                    if (svc != null)
                    {
                        SyncTracksIntoService(svc);
                    }
                    if (ActivePlayListView != null)
                    {
                        ActivePlayListView.ViewPlayList();
                    }
                    Log.LogInfo("[QQ] manual refresh complete: daily=" + dailyCount + " guess=" + guessCount + " cloudFav=" + favCount);
                    if (btn != null) btn.SetStatus("已刷新", false);
                }
                else
                {
                    Log.LogWarning("[QQ] manual refresh returned empty list");
                    if (btn != null) btn.SetStatus("失败", false);
                }
            }
            catch (Exception e)
            {
                await UniTask.SwitchToMainThread();
                Log.LogError("[QQ] manual refresh failed: " + e.Message);
                if (btn != null) btn.SetStatus("失败", false);
            }

            await UniTask.Delay(1200);
            if (btn != null) btn.SetStatus("刷新", true);
            IsRefreshing = false;
        }

        internal static bool IsVirtual(GameAudioInfo info)
        {
            return info != null && info.UUID != null && info.UUID.StartsWith("qqm-", StringComparison.Ordinal);
        }

        internal static Track FindTrack(GameAudioInfo info)
        {
            if (info == null || info.UUID == null || info.UUID.Length <= 4) return null;
            string id = info.UUID.Substring(4);
            lock (Tracks)
            {
                Track t;
                return TracksByMid.TryGetValue(id, out t) ? t : null;
            }
        }

        internal static bool TryGetTrackByName(string name, out Track t)
        {
            t = null;
            if (name == null) return false;
            lock (Tracks)
            {
                return TracksByName.TryGetValue(name, out t);
            }
        }

        internal static bool TryGetTrackByUrl(string url, out Track t)
        {
            t = null;
            if (url == null) return false;
            lock (Tracks)
            {
                return TracksByUrl.TryGetValue(url, out t);
            }
        }

        private static MethodInfo _loadLocalFileMethod;

        internal static async UniTask<AudioClip> LoadVirtualClipAsync(GameAudioInfo info, CancellationToken ct)
        {
            if (_loadLocalFileMethod == null)
            {
                _loadLocalFileMethod = AccessTools.Method(typeof(GameAudioInfo), "LoadLocalFile");
            }
            UniTask<AudioClip> task = (UniTask<AudioClip>)_loadLocalFileMethod.Invoke(info, new object[] { info.LocalPath, ct });
            AudioClip clip = await task;
            info.AudioClip = clip;
            Track t = FindTrack(info);
            if (t != null)
            {
                info.Title = t.Title;
                info.Credit = t.Artist;
                if (clip != null) clip.name = t.Title;
            }
            info.PrepareAudioClipForPlayback();
            return clip;
        }

        internal static async UniTaskVoid PlayVirtual(MusicService svc, GameAudioInfo info, MusicChangeKind changeKind)
        {
            try
            {
                Track t = FindTrack(info);
                Log.LogInfo("[QQ] loading " + (t != null ? t.Title : info.Title) + " <- " + info.LocalPath);
                AudioClip clip = await info.GetAudioClip(CancellationToken.None);
                if (clip == null)
                {
                    Log.LogError("[QQ] load failed: " + info.LocalPath);
                    return;
                }
                if (t != null)
                {
                    info.Title = t.Title;
                    info.Credit = t.Artist;
                }
                svc.PlayArugumentMusic(info, changeKind);
                Log.LogInfo("[QQ] playing " + info.Title + " length=" + clip.length.ToString("F1") + "s");
            }
            catch (Exception e)
            {
                Log.LogError("[QQ] PlayVirtual failed: " + e);
            }
        }
    }

    internal static class LayoutStore
    {
        private static string _path;
        private static readonly Dictionary<string, Vector2> _positions = new Dictionary<string, Vector2>();
        internal static bool Locked;

        internal static void Load(string path)
        {
            _path = path;
            _positions.Clear();
            Locked = false;
            try
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
                JObject obj = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
                if (obj["__locked"] != null && obj["__locked"].Type == JTokenType.Boolean)
                {
                    Locked = (bool)obj["__locked"];
                }
                foreach (JProperty prop in obj.Properties())
                {
                    if (prop.Name.StartsWith("__", StringComparison.Ordinal)) continue;
                    JToken v = prop.Value;
                    if (v != null && v.Type == JTokenType.Object && v["x"] != null && v["y"] != null)
                    {
                        _positions[prop.Name] = new Vector2((float)v["x"], (float)v["y"]);
                    }
                }
            }
            catch { }
        }

        internal static void SetLocked(bool locked)
        {
            Locked = locked;
            Save();
            Plugin.Log.LogInfo("[QQ] UI layout lock=" + Locked);
        }

        internal static bool TryGet(string key, out Vector2 pos)
        {
            return _positions.TryGetValue(key, out pos);
        }

        internal static void Set(string key, Vector2 pos)
        {
            if (string.IsNullOrEmpty(key)) return;
            _positions[key] = pos;
            Save();
        }

        internal static void Remove(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (_positions.Remove(key)) Save();
        }

        internal static void ClearAll()
        {
            _positions.Clear();
            Save();
        }

        private static void Save()
        {
            if (string.IsNullOrEmpty(_path)) return;
            try
            {
                JObject obj = new JObject();
                obj["__locked"] = Locked;
                foreach (KeyValuePair<string, Vector2> kv in _positions)
                {
                    JObject p = new JObject();
                    p["x"] = Math.Round(kv.Value.x, 1);
                    p["y"] = Math.Round(kv.Value.y, 1);
                    obj[kv.Key] = p;
                }
                File.WriteAllText(_path, obj.ToString(Newtonsoft.Json.Formatting.Indented), Encoding.UTF8);
            }
            catch { }
        }
    }

    internal class QqFreeDrag : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        internal static readonly List<QqFreeDrag> AllDrags = new List<QqFreeDrag>();

        internal string LayoutKey;
        internal RectTransform TargetRt;
        internal RectTransform CanvasRt;
        internal Canvas RootCanvas;
        internal Action<Vector2> OnMoved;

        private bool _dragging;
        private Vector2 _startMouseLocal;
        private Vector3 _startTargetLocal;
        private Vector2 _defaultAnchoredPos;
        private bool _hasDefault;

        private void OnDestroy()
        {
            AllDrags.Remove(this);
        }

        internal static int ResetAllPositions()
        {
            LayoutStore.ClearAll();
            HashSet<RectTransform> rebuiltParents = new HashSet<RectTransform>();
            int count = 0;

            for (int i = AllDrags.Count - 1; i >= 0; i--)
            {
                QqFreeDrag d = AllDrags[i];
                if (d == null || d.TargetRt == null || d.CanvasRt == null)
                {
                    AllDrags.RemoveAt(i);
                    continue;
                }
                if (d.TargetRt.parent != null)
                {
                    LayoutGroup lg = d.TargetRt.parent.GetComponent<LayoutGroup>();
                    RectTransform parentRt = d.TargetRt.parent as RectTransform;
                    if (lg != null && parentRt != null)
                    {
                        lg.enabled = true;
                        rebuiltParents.Add(parentRt);
                    }
                }
            }

            if (rebuiltParents.Count > 0)
            {
                Canvas.ForceUpdateCanvases();
                foreach (RectTransform prt in rebuiltParents)
                {
                    if (prt != null) LayoutRebuilder.ForceRebuildLayoutImmediate(prt);
                }
            }

            for (int i = 0; i < AllDrags.Count; i++)
            {
                QqFreeDrag d = AllDrags[i];
                if (d == null || d.TargetRt == null || d.CanvasRt == null) continue;

                LayoutGroup parentLg = d.TargetRt.parent != null ? d.TargetRt.parent.GetComponent<LayoutGroup>() : null;
                if (parentLg != null && parentLg.enabled)
                {
                    // LayoutGroup already restored exact default position
                    d._defaultAnchoredPos = d.TargetRt.anchoredPosition;
                    d._hasDefault = true;
                    Vector3 curLocal = d.CanvasRt.InverseTransformPoint(d.TargetRt.position);
                    if (d.OnMoved != null) d.OnMoved(new Vector2(curLocal.x, curLocal.y));
                    count++;
                }
                else if (d._hasDefault)
                {
                    d.TargetRt.anchoredPosition = d._defaultAnchoredPos;
                    Vector3 curLocal = d.CanvasRt.InverseTransformPoint(d.TargetRt.position);
                    if (d.OnMoved != null) d.OnMoved(new Vector2(curLocal.x, curLocal.y));
                    count++;
                }
            }

            Plugin.Log.LogInfo("[QQ] reset all UI positions: count=" + count);
            return count;
        }

        internal void CaptureDefaultAndRestore()
        {
            if (TargetRt == null || CanvasRt == null) return;
            if (!AllDrags.Contains(this)) AllDrags.Add(this);
            if (!_hasDefault)
            {
                if (TargetRt.parent != null)
                {
                    LayoutGroup lg = TargetRt.parent.GetComponent<LayoutGroup>();
                    RectTransform parentRt = TargetRt.parent as RectTransform;
                    if (lg != null && lg.enabled && parentRt != null)
                    {
                        Canvas.ForceUpdateCanvases();
                        LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
                    }
                }
                _defaultAnchoredPos = TargetRt.anchoredPosition;
                _hasDefault = true;
            }
            Vector2 saved;
            if (!string.IsNullOrEmpty(LayoutKey) && LayoutStore.TryGet(LayoutKey, out saved))
            {
                DetachParentLayoutIfNeeded();
                float z = CanvasRt.InverseTransformPoint(TargetRt.position).z;
                Vector3 clamped = ClampToCanvas(new Vector3(saved.x, saved.y, z));
                TargetRt.position = CanvasRt.TransformPoint(clamped);
                if (OnMoved != null) OnMoved(new Vector2(clamped.x, clamped.y));
            }
        }

        private Camera GetEventCam(PointerEventData eventData)
        {
            if (RootCanvas == null || RootCanvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
            return eventData != null && eventData.pressEventCamera != null ? eventData.pressEventCamera : RootCanvas.worldCamera;
        }

        private void DetachParentLayoutIfNeeded()
        {
            if (TargetRt == null || TargetRt.parent == null) return;
            LayoutGroup lg = TargetRt.parent.GetComponent<LayoutGroup>();
            if (lg != null && lg.enabled)
            {
                RectTransform parentRt = TargetRt.parent as RectTransform;
                if (parentRt != null)
                {
                    Canvas.ForceUpdateCanvases();
                    LayoutRebuilder.ForceRebuildLayoutImmediate(parentRt);
                }
                int cnt = TargetRt.parent.childCount;
                Vector3[] worldPositions = new Vector3[cnt];
                for (int i = 0; i < cnt; i++)
                {
                    worldPositions[i] = TargetRt.parent.GetChild(i).position;
                }
                lg.enabled = false;
                for (int i = 0; i < cnt; i++)
                {
                    TargetRt.parent.GetChild(i).position = worldPositions[i];
                }
            }
        }

        private Vector3 ClampToCanvas(Vector3 localPos)
        {
            if (CanvasRt == null) return localPos;
            Rect r = CanvasRt.rect;
            const float pad = 24f;
            localPos.x = Mathf.Clamp(localPos.x, r.xMin + pad, r.xMax - pad);
            localPos.y = Mathf.Clamp(localPos.y, r.yMin + pad, r.yMax - pad);
            return localPos;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _dragging = false;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (LayoutStore.Locked) return;
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (TargetRt == null || CanvasRt == null) return;

            GameObject pressed = eventData.pointerPressRaycast.gameObject;
            if (pressed == null) pressed = eventData.pointerCurrentRaycast.gameObject;
            if (pressed != null)
            {
                if (pressed.GetComponentInParent<Slider>() != null ||
                    pressed.GetComponentInParent<Scrollbar>() != null)
                {
                    return;
                }
            }

            _dragging = true;
            eventData.eligibleForClick = false;
            if (eventData.pointerPress != null)
            {
                GameObject prev = eventData.pointerPress;
                eventData.pointerPress = null;
                ExecuteEvents.Execute(prev, eventData, ExecuteEvents.pointerUpHandler);
            }

            DetachParentLayoutIfNeeded();
            Camera cam = GetEventCam(eventData);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRt, eventData.position, cam, out _startMouseLocal);
            _startTargetLocal = CanvasRt.InverseTransformPoint(TargetRt.position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging || TargetRt == null || CanvasRt == null) return;
            Camera cam = GetEventCam(eventData);
            Vector2 curMouseLocal;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRt, eventData.position, cam, out curMouseLocal)) return;

            Vector3 nextLocal = _startTargetLocal + new Vector3(curMouseLocal.x - _startMouseLocal.x, curMouseLocal.y - _startMouseLocal.y, 0f);
            nextLocal = ClampToCanvas(nextLocal);
            TargetRt.position = CanvasRt.TransformPoint(nextLocal);
            if (OnMoved != null) OnMoved(new Vector2(nextLocal.x, nextLocal.y));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_dragging) return;
            _dragging = false;
            if (TargetRt == null || CanvasRt == null) return;
            Vector3 finalLocal = ClampToCanvas(CanvasRt.InverseTransformPoint(TargetRt.position));
            TargetRt.position = CanvasRt.TransformPoint(finalLocal);
            if (!string.IsNullOrEmpty(LayoutKey))
            {
                LayoutStore.Set(LayoutKey, new Vector2(finalLocal.x, finalLocal.y));
            }
            if (OnMoved != null) OnMoved(new Vector2(finalLocal.x, finalLocal.y));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (LayoutStore.Locked) return;
            if (eventData.button == PointerEventData.InputButton.Right &&
                (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
            {
                if (_hasDefault && TargetRt != null && CanvasRt != null)
                {
                    TargetRt.anchoredPosition = _defaultAnchoredPos;
                    LayoutStore.Remove(LayoutKey);
                    Vector3 curLocal = CanvasRt.InverseTransformPoint(TargetRt.position);
                    if (OnMoved != null) OnMoved(new Vector2(curLocal.x, curLocal.y));
                    Plugin.Log.LogInfo("[QQ] reset UI position: " + LayoutKey);
                }
            }
        }
    }

    internal class TopPlayerBarKeeper : MonoBehaviour
    {
        internal RectTransform CanvasRt;
        internal RectTransform MusicBarRt;
        internal RectTransform OpenBtnRt;
        internal float OpenBtnRelY;
        internal float TopMargin = 64f;
        internal bool UserCustomPos;
        private float _lastCanvasH = -1f;
        private int _lastScreenH = -1;

        internal void ApplyNow()
        {
            if (UserCustomPos || CanvasRt == null || MusicBarRt == null) return;
            float ch = CanvasRt.rect.height;
            if (ch < 100f) return;
            _lastCanvasH = ch;
            _lastScreenH = Screen.height;

            float targetY = CanvasRt.rect.yMax - TopMargin;
            Vector3 barLocal = CanvasRt.InverseTransformPoint(MusicBarRt.position);
            barLocal.y = targetY;
            MusicBarRt.position = CanvasRt.TransformPoint(barLocal);

            if (OpenBtnRt != null && !OpenBtnRt.IsChildOf(MusicBarRt))
            {
                Vector3 btnLocal = CanvasRt.InverseTransformPoint(OpenBtnRt.position);
                btnLocal.y = targetY + OpenBtnRelY;
                OpenBtnRt.position = CanvasRt.TransformPoint(btnLocal);
            }
        }

        private void LateUpdate()
        {
            if (UserCustomPos || CanvasRt == null || MusicBarRt == null) return;
            if (Screen.height != _lastScreenH || Mathf.Abs(CanvasRt.rect.height - _lastCanvasH) > 0.5f)
            {
                ApplyNow();
            }
        }
    }

    internal class QqRefreshButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        internal Button ButtonComp;
        internal Image BgImage;
        internal TextMeshProUGUI Label;
        internal Sprite NormalSprite;
        internal Sprite HoverSprite;
        private bool _hover;

        private void Awake()
        {
            if (ButtonComp == null) ButtonComp = GetComponent<Button>();
            if (ButtonComp != null)
            {
                ButtonComp.onClick.AddListener(OnClicked);
            }
        }

        private void OnClicked()
        {
            Plugin.RefreshFromUiAsync(this).Forget();
        }

        internal void SetStatus(string text, bool interactable)
        {
            if (Label != null) Label.text = text;
            if (ButtonComp != null) ButtonComp.interactable = interactable;
            if (Label != null) Label.color = interactable ? new Color32(247, 247, 247, 255) : new Color32(180, 180, 180, 220);
            UpdateSprite();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hover = true;
            UpdateSprite();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hover = false;
            UpdateSprite();
        }

        private void UpdateSprite()
        {
            if (BgImage == null) return;
            bool canHover = ButtonComp == null || ButtonComp.interactable;
            if (_hover && canHover && HoverSprite != null)
            {
                BgImage.sprite = HoverSprite;
            }
            else if (NormalSprite != null)
            {
                BgImage.sprite = NormalSprite;
            }
        }
    }

    internal static class QqApi
    {
        private static string _cookie;
        private static string _uin;
        private static string _euin = "";
        private static string _key;

        private class UrlEntry
        {
            public string Url;
            public string Quality;
            public DateTime ExpireAt;
        }

        private static readonly Dictionary<string, UrlEntry> _urlCache = new Dictionary<string, UrlEntry>();
        private static readonly object _cacheLock = new object();

        internal static bool Ready
        {
            get { return !string.IsNullOrEmpty(_uin) && !string.IsNullOrEmpty(_key); }
        }

        internal static void Init(string cookiePath)
        {
            try
            {
                if (!File.Exists(cookiePath))
                {
                    try
                    {
                        string dir = Path.GetDirectoryName(cookiePath);
                        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                        File.WriteAllText(cookiePath, "", Encoding.UTF8);
                    }
                    catch { }
                    Plugin.Log.LogWarning("[QQ] created empty cookie file, please fill in: " + cookiePath);
                    return;
                }
                string raw = File.ReadAllText(cookiePath, Encoding.UTF8).Trim();
                if (string.IsNullOrEmpty(raw))
                {
                    _cookie = "";
                    _uin = "";
                    _euin = "";
                    _key = "";
                    Plugin.Log.LogWarning("[QQ] cookie file is empty: " + cookiePath);
                    return;
                }
                if (raw != _cookie)
                {
                    lock (_cacheLock) _urlCache.Clear();
                }
                _cookie = raw;
                _uin = "";
                _euin = "";
                _key = "";
                foreach (string part in _cookie.Split(';'))
                {
                    string kv = part.Trim();
                    int i = kv.IndexOf('=');
                    if (i <= 0) continue;
                    string k = kv.Substring(0, i).Trim();
                    string v = kv.Substring(i + 1).Trim();
                    if (k == "uin") _uin = v.TrimStart('o', '0');
                    else if (k == "euin") _euin = v;
                    else if (k == "qm_keyst") _key = v;
                    else if (k == "qqmusic_key" && string.IsNullOrEmpty(_key)) _key = v;
                }
                Plugin.Log.LogInfo("[QQ] login: uin=" + _uin + " keylen=" + (_key == null ? 0 : _key.Length));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] cookie parse failed: " + e);
            }
        }

        private static string Comm()
        {
            return "{\"uin\":\"" + _uin + "\",\"format\":\"json\",\"ct\":24,\"cv\":0,\"authst\":\"" + _key + "\",\"tmeLoginType\":2,\"platform\":\"yqq.json\"}";
        }

        private static string AndroidComm()
        {
            return "{\"ct\":\"11\",\"cv\":\"20090008\",\"v\":\"20090008\",\"chid\":\"10003505\",\"qq\":\"" + _uin + "\",\"authst\":\"" + _key + "\",\"tmeAppID\":\"qqmusic\",\"tmeLoginType\":\"2\"}";
        }

        private static string Request(string body)
        {
            string url = "https://u.y.qq.com/cgi-bin/musicu.fcg?data=" + Uri.EscapeDataString(body);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Headers.Add("Cookie", _cookie);
            req.Referer = "https://y.qq.com/";
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36";
            req.Timeout = 15000;
            req.ReadWriteTimeout = 15000;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        private static string PostJson(string body, string userAgent)
        {
            byte[] payload = Encoding.UTF8.GetBytes(body);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://u.y.qq.com/cgi-bin/musicu.fcg");
            req.Method = "POST";
            req.ContentType = "application/json";
            req.ContentLength = payload.Length;
            req.Headers.Add("Cookie", _cookie);
            req.Referer = "https://y.qq.com/";
            req.UserAgent = userAgent;
            req.Timeout = 15000;
            req.ReadWriteTimeout = 15000;
            using (Stream reqStream = req.GetRequestStream())
            {
                reqStream.Write(payload, 0, payload.Length);
            }
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        private static Track ParseSongToken(JToken s)
        {
            if (s == null) return null;
            Track t = new Track();
            t.Id = (string)s["mid"];
            t.SongMid = t.Id;
            JToken idTok = s["id"];
            t.SongId = (idTok != null && idTok.Type == JTokenType.Integer) ? (long)idTok : 0L;
            JToken typeTok = s["type"];
            t.SongType = (typeTok != null && typeTok.Type == JTokenType.Integer) ? (int)typeTok : 0;
            t.MediaMid = (string)s.SelectToken("file.media_mid");
            if (string.IsNullOrEmpty(t.MediaMid)) t.MediaMid = t.SongMid;
            JToken sz320 = s.SelectToken("file.size_320mp3");
            t.Has320 = sz320 != null && sz320.Type == JTokenType.Integer && (long)sz320 > 0;
            t.Title = (string)s["name"];
            JToken singers = s["singer"];
            string artist = "";
            if (singers != null)
            {
                foreach (JToken sg in singers)
                {
                    string nm = (string)sg["name"];
                    if (!string.IsNullOrEmpty(nm))
                    {
                        if (artist.Length > 0) artist += " / ";
                        artist += nm;
                    }
                }
            }
            t.Artist = artist;
            t.Ext = "mp3";
            if (string.IsNullOrEmpty(t.Id) || string.IsNullOrEmpty(t.MediaMid)) return null;
            return t;
        }

        internal static List<Track> FetchDaily()
        {
            List<Track> list = new List<Track>();
            if (!Ready) return list;
            try
            {
                string comm = Comm();
                string feedBody = "{\"comm\":" + comm + ",\"req\":{\"module\":\"music.recommend.RecommendFeed\",\"method\":\"get_recommend_feed\",\"param\":{\"direction\":0,\"page\":1,\"s_num\":0,\"v_cache\":[]}}}";
                JObject feed = JObject.Parse(Request(feedBody));
                string disstid = null;
                JToken cards = feed.SelectToken("req.data.v_shelf[0].v_niche[0].v_card");
                if (cards != null)
                {
                    foreach (JToken card in cards)
                    {
                        string title = (string)card["title"];
                        if (title == "每日30首") { disstid = (string)card["id"]; break; }
                    }
                    if (disstid == null && cards.First != null)
                    {
                        disstid = (string)cards.First["id"];
                    }
                }
                if (string.IsNullOrEmpty(disstid))
                {
                    Plugin.Log.LogError("[QQ] daily card not found");
                    return list;
                }
                Plugin.Log.LogInfo("[QQ] daily card id=" + disstid);

                string dissBody = "{\"comm\":" + comm + ",\"req\":{\"module\":\"music.srfDissInfo.aiDissInfo\",\"method\":\"uniform_get_Dissinfo\",\"param\":{\"disstid\":" + disstid + ",\"enc_host_uin\":\"\",\"tag\":1,\"song_begin\":0,\"song_num\":30,\"userinfo\":1,\"dirid\":0,\"onlysonglist\":0,\"diss_cover\":1}}}";
                JObject diss = JObject.Parse(Request(dissBody));
                JToken songs = diss.SelectToken("req.data.songlist");
                if (songs != null)
                {
                    foreach (JToken s in songs)
                    {
                        Track t = ParseSongToken(s);
                        if (t != null) list.Add(t);
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] daily fetch failed: " + e.Message);
            }
            return list;
        }

        internal static List<Track> FetchGuessRadio()
        {
            List<Track> list = new List<Track>();
            if (!Ready) return list;
            try
            {
                string acomm = AndroidComm();
                string body = "{\"comm\":" + acomm + ",\"req_0\":{\"module\":\"music.radioProxy.MbTrackRadioSvr\",\"method\":\"get_radio_track\",\"param\":{\"id\":99,\"num\":10,\"from\":0,\"scene\":0,\"song_ids\":[]}}}";
                HashSet<string> seen = new HashSet<string>();
                for (int round = 0; round < 6; round++)
                {
                    JObject resp = JObject.Parse(PostJson(body, "QQMusic 20090008(android 13)"));
                    JToken tracks = resp.SelectToken("req_0.data.tracks");
                    if (tracks == null) break;
                    foreach (JToken s in tracks)
                    {
                        Track t = ParseSongToken(s);
                        if (t != null && !seen.Contains(t.Id))
                        {
                            seen.Add(t.Id);
                            list.Add(t);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] guess radio fetch failed: " + e.Message);
            }
            return list;
        }

        internal static List<Track> FetchCloudFavorites()
        {
            List<Track> list = new List<Track>();
            if (!Ready) return list;
            try
            {
                string comm = Comm();
                int begin = 0;
                const int pageSize = 300;
                while (begin < 2100)
                {
                    string body = "{\"comm\":" + comm + ",\"req_0\":{\"module\":\"music.srfDissInfo.DissInfo\",\"method\":\"CgiGetDiss\",\"param\":{\"disstid\":0,\"dirid\":201,\"tag\":1,\"song_begin\":" + begin + ",\"song_num\":" + pageSize + ",\"userinfo\":1,\"orderlist\":1,\"enc_host_uin\":\"" + (_euin ?? "") + "\"}}}";
                    JObject resp = JObject.Parse(PostJson(body, "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"));
                    JToken songs = resp.SelectToken("req_0.data.songlist");
                    int count = 0;
                    if (songs != null)
                    {
                        foreach (JToken s in songs)
                        {
                            Track t = ParseSongToken(s);
                            if (t != null)
                            {
                                list.Add(t);
                                count++;
                            }
                        }
                    }
                    JToken hasMoreTok = resp.SelectToken("req_0.data.hasmore");
                    int hasMore = (hasMoreTok != null && hasMoreTok.Type == JTokenType.Integer) ? (int)hasMoreTok : 0;
                    if (hasMore == 0 || count <= 0) break;
                    begin += count;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] cloud favorites fetch failed: " + e.Message);
            }
            return list;
        }

        internal static List<Track> FetchMerged(out int dailyCount, out int guessCount, out int favCount)
        {
            dailyCount = 0;
            guessCount = 0;
            favCount = 0;
            if (!Ready) return null;

            List<Track> daily = FetchDaily();
            List<Track> guess = FetchGuessRadio();
            List<Track> favs = FetchCloudFavorites();

            dailyCount = daily != null ? daily.Count : 0;
            guessCount = guess != null ? guess.Count : 0;
            favCount = favs != null ? favs.Count : 0;

            List<Track> merged = new List<Track>();
            Dictionary<string, Track> byMid = new Dictionary<string, Track>();

            if (daily != null)
            {
                foreach (Track d in daily)
                {
                    if (string.IsNullOrEmpty(d.Id)) continue;
                    Track ex;
                    if (!byMid.TryGetValue(d.Id, out ex))
                    {
                        d.InDaily = true;
                        byMid[d.Id] = d;
                        merged.Add(d);
                    }
                    else
                    {
                        ex.InDaily = true;
                    }
                }
            }
            if (guess != null)
            {
                foreach (Track g in guess)
                {
                    if (string.IsNullOrEmpty(g.Id)) continue;
                    Track ex;
                    if (!byMid.TryGetValue(g.Id, out ex))
                    {
                        g.InGuess = true;
                        byMid[g.Id] = g;
                        merged.Add(g);
                    }
                    else
                    {
                        ex.InGuess = true;
                    }
                }
            }
            if (favs != null)
            {
                foreach (Track f in favs)
                {
                    if (string.IsNullOrEmpty(f.Id)) continue;
                    Track ex;
                    if (!byMid.TryGetValue(f.Id, out ex))
                    {
                        f.InCloudFav = true;
                        byMid[f.Id] = f;
                        merged.Add(f);
                    }
                    else
                    {
                        ex.InCloudFav = true;
                    }
                }
            }
            return merged;
        }

        private static int ToWriteSongType(int songType)
        {
            if (songType == 0 || songType == 1) return 0;
            if (songType == 5 || songType == 111 || songType == 112 || songType == 113) return songType;
            return 1;
        }

        internal static void SetCloudLike(long songId, int songType, bool like, string title)
        {
            if (!Ready || songId <= 0) return;
            try
            {
                int wtype = ToWriteSongType(songType);
                string method = like ? "AddSonglist" : "DelSonglist";
                string body = "{\"comm\":" + AndroidComm() + ",\"req_0\":{\"module\":\"music.musicasset.PlaylistDetailWrite\",\"method\":\"" + method + "\",\"param\":{\"dirId\":201,\"tid\":0,\"bFmtUtf8\":true,\"v_songInfo\":[{\"songId\":" + songId + ",\"songType\":" + wtype + "}]}}}";
                JObject resp = JObject.Parse(PostJson(body, "QQMusic 20090008(android 13)"));
                int code = (int)(resp.SelectToken("req_0.code") ?? -1);
                int ret = (int)(resp.SelectToken("req_0.data.retCode") ?? -1);
                Plugin.Log.LogInfo("[QQ] cloud " + (like ? "like " : "unlike ") + title + " (id=" + songId + ") -> code=" + code + " ret=" + ret);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] cloud " + (like ? "like " : "unlike ") + title + " failed: " + e.Message);
            }
        }

        internal static string Resolve(string songMid, string mediaMid, bool prefer320, out string quality)
        {
            quality = "";
            string cacheKey = songMid;
            lock (_cacheLock)
            {
                UrlEntry entry;
                if (_urlCache.TryGetValue(cacheKey, out entry) && DateTime.Now < entry.ExpireAt)
                {
                    quality = entry.Quality;
                    return entry.Url;
                }
            }
            try
            {
                string body;
                if (prefer320)
                {
                    body = "{\"comm\":" + Comm() + ",\"req_0\":{\"module\":\"vkey.GetVkeyServer\",\"method\":\"CgiGetVkey\",\"param\":{\"guid\":\"10000\",\"songmid\":[\"" + songMid + "\",\"" + songMid + "\"],\"songtype\":[0,0],\"filename\":[\"M800" + mediaMid + ".mp3\",\"M500" + mediaMid + ".mp3\"],\"uin\":\"" + _uin + "\",\"loginflag\":1,\"platform\":\"20\"}}}";
                }
                else
                {
                    body = "{\"comm\":" + Comm() + ",\"req_0\":{\"module\":\"vkey.GetVkeyServer\",\"method\":\"CgiGetVkey\",\"param\":{\"guid\":\"10000\",\"songmid\":[\"" + songMid + "\"],\"songtype\":[0],\"filename\":[\"M500" + mediaMid + ".mp3\"],\"uin\":\"" + _uin + "\",\"loginflag\":1,\"platform\":\"20\"}}}";
                }
                JObject resp = JObject.Parse(Request(body));
                string sip = (string)resp.SelectToken("req_0.data.sip[0]");
                string purl = null;
                if (prefer320)
                {
                    string p800 = (string)resp.SelectToken("req_0.data.midurlinfo[0].purl");
                    if (!string.IsNullOrEmpty(p800))
                    {
                        purl = p800;
                        quality = "320k";
                    }
                    else
                    {
                        string p500 = (string)resp.SelectToken("req_0.data.midurlinfo[1].purl");
                        if (!string.IsNullOrEmpty(p500))
                        {
                            purl = p500;
                            quality = "128k";
                            Plugin.Log.LogInfo("[QQ] fallback 128k for " + songMid + " (m800 result=" + (string)resp.SelectToken("req_0.data.midurlinfo[0].result") + ")");
                        }
                    }
                }
                else
                {
                    string p500 = (string)resp.SelectToken("req_0.data.midurlinfo[0].purl");
                    if (!string.IsNullOrEmpty(p500))
                    {
                        purl = p500;
                        quality = "128k";
                    }
                }
                if (string.IsNullOrEmpty(sip) || string.IsNullOrEmpty(purl))
                {
                    Plugin.Log.LogWarning("[QQ] no purl for " + songMid + " result=" + (string)resp.SelectToken("req_0.data.midurlinfo[0].result"));
                    return null;
                }
                string url = sip + purl;
                lock (_cacheLock)
                {
                    UrlEntry e = new UrlEntry();
                    e.Url = url;
                    e.Quality = quality;
                    e.ExpireAt = DateTime.Now.AddMinutes(30);
                    _urlCache[cacheKey] = e;
                }
                return url;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[QQ] vkey failed " + songMid + ": " + ex.Message);
                return null;
            }
        }
    }

    [HarmonyPatch(typeof(MusicService), "Load")]
    internal static class PatchMusicServiceLoad
    {
        private static void Postfix(MusicService __instance)
        {
            try
            {
                if (Plugin.FetchTask != null && !Plugin.FetchTask.IsCompleted)
                {
                    Plugin.Log.LogInfo("[QQ] waiting for QQ playlists...");
                    Plugin.FetchTask.Wait(15000);
                }

                MusicSettingV2 setting = SaveDataManager.Instance.MusicSetting;
                if (setting != null && setting.FavoriteAudioUUIDs != null)
                {
                    setting.FavoriteAudioUUIDs.RemoveAll(delegate (string u) { return u != null && u.StartsWith("qqm-", StringComparison.Ordinal); });
                }

                int customMask;
                bool hasVanillaTags;
                Plugin.LoadUiState(out customMask, out hasVanillaTags);

                // Restore custom tag selection state
                if (setting != null && setting.CurrentAudioTag != null)
                {
                    AudioTag cTag = (AudioTag)customMask & Plugin.CustomTagMask;
                    if (!hasVanillaTags && cTag != (AudioTag)0)
                    {
                        setting.CurrentAudioTag.Value = cTag;
                    }
                    else
                    {
                        setting.CurrentAudioTag.Value = setting.CurrentAudioTag.Value | cTag;
                    }
                }

                Plugin.SyncTracksIntoService(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] inject failed: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(MusicService), "RegisterFavoriteMusic")]
    internal static class PatchRegisterFavoriteMusic
    {
        private static bool Prefix(MusicService __instance, GameAudioInfo gameAudioInfo, ref bool __result)
        {
            if (!Plugin.IsVirtual(gameAudioInfo)) return true;
            try
            {
                if ((gameAudioInfo.Tag & AudioTag.Favorite) != 0)
                {
                    __result = false;
                    return false;
                }
                gameAudioInfo.Tag = gameAudioInfo.Tag | AudioTag.Favorite;
                Track t = Plugin.FindTrack(gameAudioInfo);
                if (t != null)
                {
                    t.InCloudFav = true;
                    if (t.SongId > 0)
                    {
                        long sid = t.SongId;
                        int stype = t.SongType;
                        string title = t.Title;
                        Task.Run(delegate { QqApi.SetCloudLike(sid, stype, true, title); });
                    }
                }
                AudioTag curTag = SaveDataManager.Instance.MusicSetting.CurrentAudioTag.Value;
                if ((curTag & AudioTag.Favorite) != 0)
                {
                    IList<GameAudioInfo> playList = (IList<GameAudioInfo>)__instance.CurrentPlayList;
                    if (!playList.Contains(gameAudioInfo))
                    {
                        playList.Insert(0, gameAudioInfo);
                    }
                }
                __result = true;
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] RegisterFavorite patch failed: " + e);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(MusicService), "UnregisterFavoriteMusic")]
    internal static class PatchUnregisterFavoriteMusic
    {
        private static bool Prefix(MusicService __instance, GameAudioInfo gameAudioInfo, ref bool __result)
        {
            if (!Plugin.IsVirtual(gameAudioInfo)) return true;
            try
            {
                if ((gameAudioInfo.Tag & AudioTag.Favorite) == 0)
                {
                    __result = false;
                    return false;
                }
                gameAudioInfo.Tag = gameAudioInfo.Tag & ~AudioTag.Favorite;
                Track t = Plugin.FindTrack(gameAudioInfo);
                if (t != null)
                {
                    t.InCloudFav = false;
                    if (t.SongId > 0)
                    {
                        long sid = t.SongId;
                        int stype = t.SongType;
                        string title = t.Title;
                        Task.Run(delegate { QqApi.SetCloudLike(sid, stype, false, title); });
                    }
                }
                AudioTag curTag = SaveDataManager.Instance.MusicSetting.CurrentAudioTag.Value;
                if ((curTag & gameAudioInfo.Tag) == 0)
                {
                    IList<GameAudioInfo> playList = (IList<GameAudioInfo>)__instance.CurrentPlayList;
                    playList.Remove(gameAudioInfo);
                    FieldInfo shuffleField = AccessTools.Field(typeof(MusicService), "shuffleList");
                    if (shuffleField != null)
                    {
                        List<GameAudioInfo> shuffleList = (List<GameAudioInfo>)shuffleField.GetValue(__instance);
                        if (shuffleList != null) shuffleList.Remove(gameAudioInfo);
                    }
                    __instance.SetIsAllExcludedMusicFromPlaylist();
                }
                SaveDataManager.Instance.MusicSetting.FavoriteAudioUUIDs.Remove(gameAudioInfo.UUID);
                __result = true;
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] UnregisterFavorite patch failed: " + e);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(MusicSettingV2), "SaveReady")]
    internal static class PatchMusicSettingSaveReady
    {
        private static void Postfix(MusicSettingV2 __instance)
        {
            try
            {
                AudioTag cur = __instance.CurrentAudioTag.Value;
                int customMask = (int)(cur & Plugin.CustomTagMask);
                AudioTag vanillaPart = cur & ~Plugin.CustomTagMask;
                bool hasVanilla = vanillaPart != (AudioTag)0;
                Plugin.SaveUiState(customMask, hasVanilla);

                // Keep vanilla save enum clean of custom flags 0x20/0x40
                AudioTag safeSave = hasVanilla ? vanillaPart : AudioTag.Original;
                FieldInfo saveField = AccessTools.Field(typeof(MusicSettingV2), "_audioTagForSave");
                if (saveField != null)
                {
                    saveField.SetValue(__instance, safeSave);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[QQ] SaveReady patch: " + e.Message);
            }
        }
    }

    [HarmonyPatch(typeof(MusicTagListUI), "Setup")]
    internal static class PatchMusicTagListUISetup
    {
        private static MusicTagListButton CloneTagButton(MusicTagListButton template, LayoutGroup lg, float dy, AudioTag tag, string label, string goName)
        {
            RectTransform templateRt = template.GetComponent<RectTransform>();
            GameObject cloneGo = UnityEngine.Object.Instantiate(template.gameObject, template.transform.parent, false);
            cloneGo.name = goName;
            RectTransform cloneRt = cloneGo.GetComponent<RectTransform>();
            cloneRt.SetAsLastSibling();

            if (lg == null)
            {
                cloneRt.anchoredPosition = new Vector2(templateRt.anchoredPosition.x, templateRt.anchoredPosition.y + dy);
            }

            MusicTagListButton cloneBtn = cloneGo.GetComponent<MusicTagListButton>();
            FieldInfo tagBacking = AccessTools.Field(typeof(MusicTagListButton), "<Tag>k__BackingField");
            if (tagBacking != null) tagBacking.SetValue(cloneBtn, tag);
            FieldInfo subjField = AccessTools.Field(typeof(MusicTagListButton), "_subject");
            if (subjField != null) subjField.SetValue(cloneBtn, null);

            TextLocalizationBehaviour loc = cloneGo.GetComponentInChildren<TextLocalizationBehaviour>(true);
            if (loc != null)
            {
                FieldInfo autoBindField = AccessTools.Field(typeof(TextLocalizationBehaviour), "autoBind");
                if (autoBindField != null) autoBindField.SetValue(loc, false);
                string captured = label;
                loc.Set("ui_music_tag_local", delegate (string _) { return captured; });
            }
            TMP_Text tmp = cloneGo.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null) tmp.text = label;
            return cloneBtn;
        }

        private static void Prefix(MusicTagListUI __instance)
        {
            try
            {
                FieldInfo buttonsField = AccessTools.Field(typeof(MusicTagListUI), "buttons");
                FieldInfo pulldownField = AccessTools.Field(typeof(MusicTagListUI), "_pulldown");
                if (buttonsField == null) return;

                MusicTagListButton[] btns = (MusicTagListButton[])buttonsField.GetValue(__instance);
                if (btns == null || btns.Length < 2) return;

                bool hasDaily = false;
                bool hasGuess = false;
                for (int i = 0; i < btns.Length; i++)
                {
                    if (btns[i] != null && btns[i].Tag == Plugin.DailyTag) hasDaily = true;
                    if (btns[i] != null && btns[i].Tag == Plugin.GuessTag) hasGuess = true;
                }
                if (hasDaily && hasGuess) return;

                List<MusicTagListButton> sorted = new List<MusicTagListButton>(btns);
                sorted.Sort(delegate (MusicTagListButton a, MusicTagListButton b)
                {
                    float ay = a.GetComponent<RectTransform>().anchoredPosition.y;
                    float by = b.GetComponent<RectTransform>().anchoredPosition.y;
                    return by.CompareTo(ay);
                });
                MusicTagListButton bottomBtn = sorted[sorted.Count - 1];
                MusicTagListButton secondBottomBtn = sorted[sorted.Count - 2];

                // Cache native pill sprites & Chinese TMP font for the Refresh button
                try
                {
                    FieldInfo backImgField = AccessTools.Field(typeof(MusicTagListButton), "backImage");
                    FieldInfo backSprField = AccessTools.Field(typeof(MusicTagListButton), "backSprite");
                    FieldInfo hoverSprField = AccessTools.Field(typeof(MusicTagListButton), "mouseoverBackSprite");
                    Image backImg = backImgField != null ? (Image)backImgField.GetValue(bottomBtn) : null;
                    if (backImg != null) Plugin.CachedPillImageType = backImg.type;
                    if (backSprField != null) Plugin.CachedPillSprite = (Sprite)backSprField.GetValue(bottomBtn);
                    if (hoverSprField != null) Plugin.CachedPillHoverSprite = (Sprite)hoverSprField.GetValue(bottomBtn);
                    TMP_Text refTmp = bottomBtn.GetComponentInChildren<TMP_Text>(true);
                    if (refTmp != null)
                    {
                        Plugin.CachedFont = refTmp.font;
                        Plugin.CachedFontMat = refTmp.fontSharedMaterial;
                    }
                }
                catch { }

                RectTransform bottomRt = bottomBtn.GetComponent<RectTransform>();
                RectTransform secondRt = secondBottomBtn.GetComponent<RectTransform>();
                Transform parent = bottomBtn.transform.parent;
                LayoutGroup lg = parent != null ? parent.GetComponent<LayoutGroup>() : null;

                float dy = bottomRt.anchoredPosition.y - secondRt.anchoredPosition.y;
                if (Mathf.Abs(dy) < 1f) dy = -(bottomRt.sizeDelta.y + 6f);
                float stepY = 45f;
                if (lg == null)
                {
                    stepY = Mathf.Abs(dy);
                }
                else
                {
                    VerticalLayoutGroup vlg = lg as VerticalLayoutGroup;
                    float h = bottomRt.rect.height > 1f ? bottomRt.rect.height : bottomRt.sizeDelta.y;
                    if (h < 1f) h = 34f;
                    stepY = h + (vlg != null ? vlg.spacing : 6f);
                }

                List<MusicTagListButton> listBtns = new List<MusicTagListButton>(btns);
                int addedCount = 0;
                MusicTagListButton curBottom = bottomBtn;

                if (!hasDaily)
                {
                    curBottom = CloneTagButton(curBottom, lg, dy, Plugin.DailyTag, Plugin.DailyTagLabel, "MusicTagListButton_QQDaily30");
                    listBtns.Add(curBottom);
                    addedCount++;
                }
                if (!hasGuess)
                {
                    curBottom = CloneTagButton(curBottom, lg, dy, Plugin.GuessTag, Plugin.GuessTagLabel, "MusicTagListButton_QQGuess");
                    listBtns.Add(curBottom);
                    addedCount++;
                }

                PulldownListUI pulldown = pulldownField != null ? (PulldownListUI)pulldownField.GetValue(__instance) : null;
                if (pulldown != null && addedCount > 0)
                {
                    FieldInfo openHeightField = AccessTools.Field(typeof(PulldownListUI), "_openPullDownSizeDeltaY");
                    if (openHeightField != null)
                    {
                        float oldH = (float)openHeightField.GetValue(pulldown);
                        float newH = oldH + stepY * addedCount;
                        openHeightField.SetValue(pulldown, newH);
                        Plugin.Log.LogInfo("[QQ] tag ui added " + addedCount + " tags: stepY=" + stepY.ToString("F1") + " openH=" + oldH.ToString("F1") + "->" + newH.ToString("F1"));
                    }
                }

                buttonsField.SetValue(__instance, listBtns.ToArray());
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] MusicTagListUI.Setup patch failed: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(MusicTagListUI), "SetTitle")]
    internal static class PatchMusicTagListUISetTitle
    {
        private static bool Prefix(MusicTagListUI __instance, AudioTag? setTag)
        {
            try
            {
                FieldInfo pulldownField = AccessTools.Field(typeof(MusicTagListUI), "_pulldown");
                PulldownListUI pulldown = pulldownField != null ? (PulldownListUI)pulldownField.GetValue(__instance) : null;
                if (pulldown == null) return true;

                AudioTag currentTag = setTag.HasValue ? setTag.Value : SaveDataManager.Instance.MusicSetting.CurrentAudioTag.Value;
                bool hasFav = (currentTag & AudioTag.Favorite) != 0;
                const AudioTag allNonFav = AudioTag.Original | AudioTag.Special | AudioTag.Other | AudioTag.Local | Plugin.DailyTag | Plugin.GuessTag;
                AudioTag withoutFav = currentTag & ~AudioTag.Favorite;

                string text;
                if (currentTag == AudioTag.Favorite)
                {
                    text = __instance.GetLocalizeText("ui_music_tag_favorite");
                }
                else if ((withoutFav & allNonFav) == allNonFav)
                {
                    text = __instance.GetLocalizeText("ui_music_tag_all");
                }
                else
                {
                    List<string> names = new List<string>();
                    if ((currentTag & AudioTag.Original) != 0) names.Add(__instance.GetLocalizeText("ui_music_tag_original"));
                    if ((currentTag & AudioTag.Special) != 0) names.Add(__instance.GetLocalizeText("ui_music_tag_special"));
                    if ((currentTag & AudioTag.Other) != 0) names.Add(__instance.GetLocalizeText("ui_music_tag_other"));
                    if ((currentTag & AudioTag.Local) != 0) names.Add(__instance.GetLocalizeText("ui_music_tag_local"));
                    if ((currentTag & Plugin.DailyTag) != 0) names.Add(Plugin.DailyTagLabel);
                    if ((currentTag & Plugin.GuessTag) != 0) names.Add(Plugin.GuessTagLabel);
                    if (hasFav) names.Add(__instance.GetLocalizeText("ui_music_tag_favorite"));

                    if (names.Count == 0)
                    {
                        text = __instance.GetLocalizeText("ui_music_tag_select_tag");
                    }
                    else
                    {
                        text = string.Join(" & ", names.ToArray());
                    }
                }

                pulldown.ChangeSelectContentText(text);
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] SetTitle patch failed: " + e);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(MusicPlayListView), "Setup")]
    internal static class PatchMusicPlayListViewSetup
    {
        private static void Postfix(MusicPlayListView __instance, FacilityMusic facilityMusic)
        {
            try
            {
                Plugin.ActivePlayListView = __instance;
                Plugin.ActiveFacilityMusic = facilityMusic;

                MusicUI musicUi = __instance.GetComponentInParent<MusicUI>();
                if (musicUi == null) musicUi = UnityEngine.Object.FindObjectOfType<MusicUI>();
                if (musicUi == null) return;

                MoveMusicPlayerToTop(musicUi);

                FieldInfo closeBtnField = AccessTools.Field(typeof(MusicUI), "_listCloseButton");
                Button closeBtn = closeBtnField != null ? (Button)closeBtnField.GetValue(musicUi) : null;
                if (closeBtn == null || closeBtn.transform.parent == null) return;

                Transform headerParent = closeBtn.transform.parent;
                if (headerParent.Find("QQRefreshPlaylistButton") != null) return;

                RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
                float closeW = closeRt.rect.width > 1f ? closeRt.rect.width : closeRt.sizeDelta.x;
                float closeH = closeRt.rect.height > 1f ? closeRt.rect.height : closeRt.sizeDelta.y;
                if (closeW < 1f) closeW = 28f;
                if (closeH < 1f) closeH = 28f;

                const float btnW = 72f;
                const float btnH = 26f;

                GameObject btnGo = new GameObject("QQRefreshPlaylistButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
                btnGo.transform.SetParent(headerParent, false);
                RectTransform btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = closeRt.anchorMin;
                btnRt.anchorMax = closeRt.anchorMax;
                btnRt.pivot = new Vector2(0.5f, 0.5f);
                btnRt.sizeDelta = new Vector2(btnW, btnH);

                // Compute exact center of closeBtn in parent local space, place refresh button 10px to its left
                Vector3 closeCenter = closeRt.localPosition + new Vector3((0.5f - closeRt.pivot.x) * closeW, (0.5f - closeRt.pivot.y) * closeH, 0f);
                btnRt.localPosition = closeCenter + new Vector3(-(closeW * 0.5f + 10f + btnW * 0.5f), 0f, 0f);

                Image bg = btnGo.GetComponent<Image>();
                if (Plugin.CachedPillSprite != null)
                {
                    bg.sprite = Plugin.CachedPillSprite;
                    bg.type = Plugin.CachedPillImageType;
                    bg.color = Color.white;
                }
                else
                {
                    bg.color = new Color32(42, 38, 64, 220);
                }

                Button btn = btnGo.GetComponent<Button>();
                btn.targetGraphic = bg;
                btn.transition = Selectable.Transition.None;

                GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                txtGo.transform.SetParent(btnGo.transform, false);
                RectTransform txtRt = txtGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;

                TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
                if (Plugin.CachedFont != null)
                {
                    tmp.font = Plugin.CachedFont;
                    if (Plugin.CachedFontMat != null) tmp.fontSharedMaterial = Plugin.CachedFontMat;
                }
                else
                {
                    TMP_Text headerTmp = headerParent.GetComponentInChildren<TMP_Text>(true);
                    if (headerTmp != null)
                    {
                        tmp.font = headerTmp.font;
                        tmp.fontSharedMaterial = headerTmp.fontSharedMaterial;
                    }
                }
                tmp.text = "刷新";
                tmp.fontSize = 14f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.enableWordWrapping = false;
                tmp.raycastTarget = false;
                tmp.color = new Color32(247, 247, 247, 255);

                QqRefreshButton helper = btnGo.AddComponent<QqRefreshButton>();
                helper.ButtonComp = btn;
                helper.BgImage = bg;
                helper.Label = tmp;
                helper.NormalSprite = Plugin.CachedPillSprite;
                helper.HoverSprite = Plugin.CachedPillHoverSprite;

                Plugin.Log.LogInfo("[QQ] added refresh button next to close button at localPos=" + btnRt.localPosition);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] refresh button setup failed: " + e);
            }
        }

        private class VolumeSliderOrigState : MonoBehaviour
        {
            internal bool Captured;
            internal Vector2 SliderAnchorMin;
            internal Vector2 SliderAnchorMax;
            internal Vector2 SliderPivot;
            internal Vector2 SliderAnchoredPos;
            internal Vector3 SliderLocalPos;
            internal float SliderOrigHeight;

            internal bool HasPad;
            internal Vector2 PadAnchorMin;
            internal Vector2 PadAnchorMax;
            internal Vector2 PadPivot;
            internal Vector2 PadAnchoredPos;
            internal Vector2 PadSizeDelta;
            internal Vector3 PadLocalPos;
            internal float PadOrigWidth;
        }

        private static void UpdateVolumeSliderDirection(MusicUI musicUi, bool openDownward)
        {
            try
            {
                FieldInfo volField = AccessTools.Field(typeof(MusicUI), "volumeUI");
                MusicVolumeUI volUi = volField != null ? (MusicVolumeUI)volField.GetValue(musicUi) : null;
                if (volUi == null) return;
                FieldInfo sliderField = AccessTools.Field(typeof(MusicVolumeUI), "slider");
                FieldInfo padField = AccessTools.Field(typeof(MusicVolumeUI), "sliderPadding");
                FieldInfo iconField = AccessTools.Field(typeof(MusicVolumeUI), "volumeIconImage");
                FieldInfo heightField = AccessTools.Field(typeof(MusicVolumeUI), "sliderHeight");
                Slider volSlider = sliderField != null ? (Slider)sliderField.GetValue(volUi) : null;
                RectTransform padRt = padField != null ? (RectTransform)padField.GetValue(volUi) : null;
                Image iconImg = iconField != null ? (Image)iconField.GetValue(volUi) : null;
                if (volSlider == null) return;
                RectTransform sRt = volSlider.transform as RectTransform;
                if (sRt == null) return;

                VolumeSliderOrigState st = volUi.GetComponent<VolumeSliderOrigState>();
                if (st == null) st = volUi.gameObject.AddComponent<VolumeSliderOrigState>();
                if (!st.Captured)
                {
                    st.SliderAnchorMin = sRt.anchorMin;
                    st.SliderAnchorMax = sRt.anchorMax;
                    st.SliderPivot = sRt.pivot;
                    st.SliderAnchoredPos = sRt.anchoredPosition;
                    st.SliderLocalPos = sRt.localPosition;
                    float h = heightField != null ? (float)heightField.GetValue(volUi) : 0f;
                    st.SliderOrigHeight = h > 10f ? h : Mathf.Max(sRt.sizeDelta.y, sRt.rect.height, 100f);

                    if (padRt != null)
                    {
                        st.HasPad = true;
                        st.PadAnchorMin = padRt.anchorMin;
                        st.PadAnchorMax = padRt.anchorMax;
                        st.PadPivot = padRt.pivot;
                        st.PadAnchoredPos = padRt.anchoredPosition;
                        st.PadSizeDelta = padRt.sizeDelta;
                        st.PadLocalPos = padRt.localPosition;
                        st.PadOrigWidth = Mathf.Max(padRt.rect.width, 56f);
                    }
                    st.Captured = true;
                    Plugin.Log.LogInfo("[QQ] volumeSlider orig: sAnchor=" + st.SliderAnchorMin + "/" + st.SliderAnchorMax
                        + " sPivot=" + st.SliderPivot + " sPos=" + st.SliderAnchoredPos + " sH=" + st.SliderOrigHeight
                        + (st.HasPad ? (" padAnchor=" + st.PadAnchorMin + "/" + st.PadAnchorMax + " padPos=" + st.PadAnchoredPos + " padSize=" + st.PadSizeDelta) : " noPad"));
                }

                if (!openDownward)
                {
                    // Restore exact vanilla prefab layout for bottom placement
                    sRt.anchorMin = st.SliderAnchorMin;
                    sRt.anchorMax = st.SliderAnchorMax;
                    sRt.pivot = st.SliderPivot;
                    sRt.anchoredPosition = st.SliderAnchoredPos;
                    if (st.HasPad && padRt != null)
                    {
                        padRt.anchorMin = st.PadAnchorMin;
                        padRt.anchorMax = st.PadAnchorMax;
                        padRt.pivot = st.PadPivot;
                        padRt.anchoredPosition = st.PadAnchoredPos;
                        padRt.sizeDelta = st.PadSizeDelta;
                    }
                    return;
                }

                // Flip downward cleanly relative to the volume icon so sliderPadding covers both icon & expanded slider
                RectTransform iconRt = iconImg != null ? iconImg.rectTransform : (volUi.transform as RectTransform);
                float sliderH = heightField != null ? (float)heightField.GetValue(volUi) : 0f;
                if (sliderH < 10f) sliderH = st.SliderOrigHeight;

                sRt.anchorMin = st.SliderAnchorMin;
                sRt.anchorMax = st.SliderAnchorMax;
                sRt.pivot = new Vector2(st.SliderPivot.x, 1f);
                if (iconRt != null && sRt.parent != null)
                {
                    Bounds iconInSliderParent = RectTransformUtility.CalculateRelativeRectTransformBounds(sRt.parent, iconRt);
                    sRt.localPosition = new Vector3(st.SliderLocalPos.x, iconInSliderParent.min.y - 6f, st.SliderLocalPos.z);
                }
                else
                {
                    sRt.localPosition = new Vector3(st.SliderLocalPos.x, st.SliderLocalPos.y - 54f, st.SliderLocalPos.z);
                }

                if (st.HasPad && padRt != null && padRt.parent != null)
                {
                    if (padRt.parent == sRt)
                    {
                        // sliderPadding stretches with slider; shift upward so it covers the speaker icon above the downward slider
                        padRt.anchorMin = st.PadAnchorMin;
                        padRt.anchorMax = st.PadAnchorMax;
                        padRt.pivot = st.PadPivot;
                        padRt.anchoredPosition = new Vector2(st.PadAnchoredPos.x, Mathf.Abs(st.PadAnchoredPos.y) + 22f);
                        padRt.sizeDelta = new Vector2(Mathf.Max(st.PadSizeDelta.x, 100f), Mathf.Max(st.PadSizeDelta.y, 110f));
                    }
                    else
                    {
                        Bounds iconInPadParent = iconRt != null
                            ? RectTransformUtility.CalculateRelativeRectTransformBounds(padRt.parent, iconRt)
                            : new Bounds(st.PadLocalPos, new Vector3(40f, 40f, 0f));

                        float padTop = iconInPadParent.max.y + 14f;
                        float padBottom = iconInPadParent.min.y - 6f - sliderH - 22f;
                        float padW = Mathf.Max(st.PadOrigWidth, iconInPadParent.size.x + 28f, 64f);
                        float padH = Mathf.Max(padTop - padBottom, sliderH + 64f);
                        float padCenterX = iconInPadParent.center.x;
                        float padCenterY = (padTop + padBottom) * 0.5f;

                        padRt.anchorMin = new Vector2(0.5f, 0.5f);
                        padRt.anchorMax = new Vector2(0.5f, 0.5f);
                        padRt.pivot = new Vector2(0.5f, 0.5f);
                        padRt.sizeDelta = new Vector2(padW, padH);
                        padRt.localPosition = new Vector3(padCenterX, padCenterY, st.PadLocalPos.z);
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[QQ] UpdateVolumeSliderDirection failed: " + e.Message);
            }
        }

        private static void AttachDrag(GameObject handleGo, RectTransform targetRt, Canvas rootCanvas, RectTransform canvasRt, string key, Action<Vector2> onMoved)
        {
            if (handleGo == null || targetRt == null || canvasRt == null) return;
            if (handleGo.GetComponent<QqFreeDrag>() != null) return;
            QqFreeDrag drag = handleGo.AddComponent<QqFreeDrag>();
            drag.LayoutKey = key;
            drag.TargetRt = targetRt;
            drag.CanvasRt = canvasRt;
            drag.RootCanvas = rootCanvas;
            drag.OnMoved = onMoved;
            drag.CaptureDefaultAndRestore();
        }

        private static void MoveMusicPlayerToTop(MusicUI musicUi)
        {
            try
            {
                if (musicUi == null || musicUi.GetComponent<TopPlayerBarKeeper>() != null) return;

                Canvas cv = musicUi.GetComponentInParent<Canvas>();
                if (cv == null) return;
                Canvas rootCanvas = cv.rootCanvas;
                RectTransform canvasRt = rootCanvas.GetComponent<RectTransform>();
                RectTransform musicBarRt = musicUi.transform as RectTransform;
                if (canvasRt == null || musicBarRt == null) return;

                RectTransform openBtnRt = null;
                float openBtnRelY = 0f;
                FieldInfo openField = AccessTools.Field(typeof(MusicUI), "_facilityOpenButton");
                MonoBehaviour openComp = openField != null ? openField.GetValue(musicUi) as MonoBehaviour : null;
                if (openComp != null)
                {
                    openBtnRt = openComp.transform as RectTransform;
                    if (openBtnRt != null && !openBtnRt.IsChildOf(musicBarRt))
                    {
                        Vector3 barLocal = canvasRt.InverseTransformPoint(musicBarRt.position);
                        Vector3 btnLocal = canvasRt.InverseTransformPoint(openBtnRt.position);
                        openBtnRelY = btnLocal.y - barLocal.y;
                    }
                }

                // Keep game's default bottom placement on first launch; only move when user drags
                TopPlayerBarKeeper keeper = musicUi.gameObject.AddComponent<TopPlayerBarKeeper>();
                keeper.CanvasRt = canvasRt;
                keeper.MusicBarRt = musicBarRt;
                keeper.OpenBtnRt = openBtnRt;
                keeper.OpenBtnRelY = openBtnRelY;
                keeper.TopMargin = 64f;
                keeper.UserCustomPos = true;

                // 1) Make MusicPlayerBar freely draggable (transparent grab area behind controls so sliders/buttons work normally)
                if (musicUi.transform.Find("QQDragBg") == null)
                {
                    GameObject grabBg = new GameObject("QQDragBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    grabBg.transform.SetParent(musicUi.transform, false);
                    grabBg.transform.SetAsFirstSibling();
                    RectTransform gRt = grabBg.GetComponent<RectTransform>();
                    gRt.anchorMin = Vector2.zero;
                    gRt.anchorMax = Vector2.one;
                    gRt.offsetMin = new Vector2(-12f, -8f);
                    gRt.offsetMax = new Vector2(12f, 8f);
                    Image img = grabBg.GetComponent<Image>();
                    img.color = new Color(0f, 0f, 0f, 0f);
                    img.raycastTarget = true;
                }
                AttachDrag(musicUi.gameObject, musicBarRt, rootCanvas, canvasRt, "MusicPlayerBar", delegate (Vector2 pos)
                {
                    UpdateVolumeSliderDirection(musicUi, pos.y > 0f);
                });

                // 2) Make Music Playlist Window freely draggable via its top header bar
                FieldInfo plObjField = AccessTools.Field(typeof(MusicUI), "_playlistParentObject");
                GameObject plObj = plObjField != null ? (GameObject)plObjField.GetValue(musicUi) : null;
                if (plObj != null)
                {
                    RectTransform plRt = plObj.GetComponent<RectTransform>();
                    if (plRt != null && plObj.transform.Find("QQPlaylistDragHandle") == null)
                    {
                        GameObject dragHdr = new GameObject("QQPlaylistDragHandle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                        dragHdr.transform.SetParent(plObj.transform, false);
                        dragHdr.transform.SetAsFirstSibling();
                        RectTransform hRt = dragHdr.GetComponent<RectTransform>();
                        hRt.anchorMin = new Vector2(0f, 1f);
                        hRt.anchorMax = new Vector2(1f, 1f);
                        hRt.pivot = new Vector2(0.5f, 1f);
                        hRt.anchoredPosition = Vector2.zero;
                        hRt.sizeDelta = new Vector2(0f, 56f);
                        Image hImg = dragHdr.GetComponent<Image>();
                        hImg.color = new Color(0f, 0f, 0f, 0f);
                        hImg.raycastTarget = true;

                        FieldInfo toPosField = AccessTools.Field(typeof(MusicUI), "_toPosY");
                        FieldInfo fromPosField = AccessTools.Field(typeof(MusicUI), "_fromPosY");
                        AttachDrag(dragHdr, plRt, rootCanvas, canvasRt, "MusicPlaylistPanel", delegate (Vector2 _)
                        {
                            float curY = plRt.anchoredPosition.y;
                            if (toPosField != null) toPosField.SetValue(musicUi, curY);
                            if (fromPosField != null) fromPosField.SetValue(musicUi, curY - 8f);
                        });
                    }
                }

                // 3) Make main HUD buttons freely draggable (all buttons in MostFrontArea + all _facilityOpenButton icons)
                int draggedButtons = 0;
                HashSet<Transform> handled = new HashSet<Transform>();
                Dictionary<string, int> keyCounts = new Dictionary<string, int>();

                Action<Transform> registerHudBtn = delegate (Transform tr)
                {
                    if (tr == null || handled.Contains(tr)) return;
                    if (tr.IsChildOf(musicUi.transform)) return;
                    if (tr.GetComponentInParent<ScrollRect>() != null) return;
                    RectTransform rt = tr as RectTransform;
                    if (rt == null) return;
                    handled.Add(tr);

                    string baseKey = "HUD_" + (tr.parent != null ? tr.parent.name + "_" : "") + tr.name;
                    int idx;
                    keyCounts.TryGetValue(baseKey, out idx);
                    keyCounts[baseKey] = idx + 1;
                    string key = idx == 0 ? baseKey : (baseKey + "_" + idx);

                    AttachDrag(tr.gameObject, rt, rootCanvas, canvasRt, key, null);
                    draggedButtons++;
                };

                // All buttons inside MostFrontArea (bottom & right HUD bars)
                Transform mostFront = musicUi.transform.parent;
                if (mostFront != null)
                {
                    Button[] frontBtns = mostFront.GetComponentsInChildren<Button>(true);
                    foreach (Button b in frontBtns)
                    {
                        if (b == null) continue;
                        // Prefer InteractableUI root if button is nested inside one
                        InteractableUI iu = b.GetComponentInParent<InteractableUI>();
                        Transform target = (iu != null && !iu.transform.IsChildOf(musicUi.transform)) ? iu.transform : b.transform;
                        registerHudBtn(target);
                    }
                }

                // Also scan all _facilityOpenButton fields across scene UI controllers
                MonoBehaviour[] allMbs = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true);
                foreach (MonoBehaviour mb in allMbs)
                {
                    if (mb == null) continue;
                    FieldInfo f = mb.GetType().GetField("_facilityOpenButton", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                    if (f == null) continue;
                    Component comp = f.GetValue(mb) as Component;
                    if (comp != null) registerHudBtn(comp.transform);
                }

                Plugin.Log.LogInfo("[QQ] free-drag ready: playerBar + playlistPanel + " + draggedButtons + " HUD buttons (Ctrl+RightClick to reset)");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] move/drag UI setup failed: " + e);
            }
        }
    }

    internal class QqResetLayoutButtonFeedback : MonoBehaviour
    {
        internal TMP_Text Label;
        private float _restoreAt = -1f;

        internal void FlashReset()
        {
            if (Label != null) Label.text = "已重置";
            _restoreAt = Time.unscaledTime + 1.5f;
        }

        private void Update()
        {
            if (_restoreAt > 0f && Time.unscaledTime >= _restoreAt)
            {
                _restoreAt = -1f;
                if (Label != null) Label.text = "重置按钮位置";
            }
        }
    }

    [HarmonyPatch(typeof(SettingUI), "Activate")]
    internal static class PatchSettingUIActivate
    {
        private static void Postfix(SettingUI __instance)
        {
            try
            {
                if (__instance == null) return;
                Canvas cv = __instance.gameObject.GetComponent<Canvas>();
                if (cv == null) cv = __instance.gameObject.AddComponent<Canvas>();
                cv.overrideSorting = true;
                cv.sortingOrder = 25;
                if (__instance.gameObject.GetComponent<GraphicRaycaster>() == null)
                {
                    __instance.gameObject.AddComponent<GraphicRaycaster>();
                }
                EnsureResetLayoutButton(__instance);
                Plugin.Log.LogInfo("[QQ] SettingUI elevated to sortingOrder=25 (above MostFrontArea)");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] SettingUI elevate failed: " + e);
            }
        }

        private static GameObject CloneGeneralActionButton(SettingInitButton origInit, Transform parent, string goName, float sideDir, out TMP_Text label)
        {
            label = null;
            GameObject cloneGo = UnityEngine.Object.Instantiate(origInit.gameObject, parent, false);
            cloneGo.name = goName;

            MonoBehaviour[] comps = cloneGo.GetComponentsInChildren<MonoBehaviour>(true);
            foreach (MonoBehaviour mb in comps)
            {
                if (mb == null) continue;
                string tn = mb.GetType().Name;
                if (tn.IndexOf("Localiz", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    tn.IndexOf("Language", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    UnityEngine.Object.DestroyImmediate(mb);
                }
            }

            SettingInitButton cloneInit = cloneGo.GetComponent<SettingInitButton>();
            if (cloneInit != null)
            {
                cloneInit.Setup();
                cloneInit.Activate();
            }

            RectTransform origRt = origInit.transform as RectTransform;
            RectTransform cloneRt = cloneGo.transform as RectTransform;
            if (origRt != null && cloneRt != null && parent.GetComponent<LayoutGroup>() == null)
            {
                float origW = Mathf.Max(origRt.rect.width, origRt.sizeDelta.x, 120f);
                float cloneW = origW;
                cloneRt.sizeDelta = new Vector2(cloneW, origRt.sizeDelta.y);
                float gap = 18f;
                float shift = (origW * 0.5f) + (cloneW * 0.5f) + gap;
                cloneRt.anchoredPosition = new Vector2(origRt.anchoredPosition.x + sideDir * shift, origRt.anchoredPosition.y);
            }

            label = cloneGo.GetComponentInChildren<TMP_Text>(true);
            if (label != null)
            {
                label.enableWordWrapping = false;
            }
            return cloneGo;
        }

        private static void UpdateLockLabel(TMP_Text lockLabel)
        {
            if (lockLabel == null) return;
            lockLabel.text = LayoutStore.Locked ? "锁定位置：开" : "锁定位置：关";
            lockLabel.color = LayoutStore.Locked ? new Color32(255, 224, 130, 255) : new Color32(255, 255, 255, 255);
        }

        private static void EnsureResetLayoutButton(SettingUI ui)
        {
            try
            {
                FieldInfo initBtnField = AccessTools.Field(typeof(SettingUI), "_generalInitButton");
                SettingInitButton origInit = initBtnField != null ? initBtnField.GetValue(ui) as SettingInitButton : null;
                if (origInit == null || origInit.transform.parent == null) return;

                Transform parent = origInit.transform.parent;
                FieldInfo seField = AccessTools.Field(typeof(SettingUI), "_systemSeService");
                object seObj = seField != null ? seField.GetValue(ui) : null;
                MethodInfo playCancel = seObj != null ? AccessTools.Method(seObj.GetType(), "PlayCancel") : null;

                if (parent.Find("QQResetLayoutButton") == null)
                {
                    TMP_Text resetLabel;
                    GameObject resetGo = CloneGeneralActionButton(origInit, parent, "QQResetLayoutButton", -1f, out resetLabel);
                    if (resetLabel != null) resetLabel.text = "重置按钮位置";

                    QqResetLayoutButtonFeedback fb = resetGo.AddComponent<QqResetLayoutButtonFeedback>();
                    fb.Label = resetLabel;

                    Button btn = resetGo.GetComponentInChildren<Button>(true);
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        btn.interactable = true;
                        btn.onClick.AddListener(delegate
                        {
                            try
                            {
                                QqFreeDrag.ResetAllPositions();
                                fb.FlashReset();
                                if (seObj != null && playCancel != null) playCancel.Invoke(seObj, null);
                            }
                            catch (Exception ex)
                            {
                                Plugin.Log.LogError("[QQ] reset layout button click failed: " + ex);
                            }
                        });
                    }
                }

                Transform existingLock = parent.Find("QQLockLayoutButton");
                if (existingLock == null)
                {
                    TMP_Text lockLabel;
                    GameObject lockGo = CloneGeneralActionButton(origInit, parent, "QQLockLayoutButton", 1f, out lockLabel);
                    UpdateLockLabel(lockLabel);

                    Button lockBtn = lockGo.GetComponentInChildren<Button>(true);
                    if (lockBtn != null)
                    {
                        lockBtn.onClick.RemoveAllListeners();
                        lockBtn.interactable = true;
                        lockBtn.onClick.AddListener(delegate
                        {
                            try
                            {
                                LayoutStore.SetLocked(!LayoutStore.Locked);
                                UpdateLockLabel(lockLabel);
                                if (seObj != null && playCancel != null) playCancel.Invoke(seObj, null);
                            }
                            catch (Exception ex)
                            {
                                Plugin.Log.LogError("[QQ] lock layout button click failed: " + ex);
                            }
                        });
                    }
                    Plugin.Log.LogInfo("[QQ] added '重置按钮位置' & '锁定位置' buttons in SettingUI General tab");
                }
                else
                {
                    TMP_Text lockLabel = existingLock.GetComponentInChildren<TMP_Text>(true);
                    UpdateLockLabel(lockLabel);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] EnsureResetLayoutButton failed: " + e);
            }
        }
    }

    [HarmonyPatch(typeof(MusicService), "PlayMusicInPlaylist")]
    internal static class PatchPlayMusicInPlaylist
    {
        private static bool Prefix(MusicService __instance, int index)
        {
            try
            {
                IList<GameAudioInfo> list = (IList<GameAudioInfo>)__instance.CurrentPlayList;
                if (list == null || index < 0 || index >= list.Count) return true;
                GameAudioInfo info = list[index];
                if (!Plugin.IsVirtual(info)) return true;
                if (info.AudioClip != null) return true;
                Plugin.PlayVirtual(__instance, info, MusicChangeKind.Manual).Forget();
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] play patch: " + e);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(MusicService), "PlayArugumentMusic")]
    internal static class PatchPlayArugumentMusic
    {
        private static bool Prefix(MusicService __instance, GameAudioInfo audioInfo, MusicChangeKind changeKind)
        {
            try
            {
                if (audioInfo == null || !Plugin.IsVirtual(audioInfo)) return true;
                if (audioInfo.AudioClip != null) return true;
                Plugin.PlayVirtual(__instance, audioInfo, changeKind).Forget();
                return false;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("[QQ] argument play patch: " + e);
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(GameAudioInfo), "GetAudioClip")]
    internal static class PatchGameAudioInfoGetAudioClip
    {
        private static bool Prefix(GameAudioInfo __instance, CancellationToken ct, ref UniTask<AudioClip> __result)
        {
            if (!Plugin.IsVirtual(__instance)) return true;
            if (__instance.AudioClip != null)
            {
                __instance.PrepareAudioClipForPlayback();
                __result = UniTask.FromResult(__instance.AudioClip);
                return false;
            }
            __result = Plugin.LoadVirtualClipAsync(__instance, ct);
            return false;
        }
    }

    [HarmonyPatch(typeof(GameAudioInfo), "UnloadAudioClip")]
    internal static class PatchGameAudioInfoUnloadAudioClip
    {
        private static bool Prefix(GameAudioInfo __instance)
        {
            if (!Plugin.IsVirtual(__instance)) return true;
            if (__instance.AudioClip != null)
            {
                UnityEngine.Object.Destroy(__instance.AudioClip);
                __instance.AudioClip = null;
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(GameAudioInfo), "ReloadLocalAudio")]
    internal static class PatchGameAudioInfoReloadLocalAudio
    {
        private static bool Prefix(GameAudioInfo __instance, CancellationToken ct, ref UniTask __result)
        {
            if (!Plugin.IsVirtual(__instance)) return true;
            __instance.UnloadAudioClip();
            __result = Plugin.LoadVirtualClipAsync(__instance, ct).AsUniTask();
            return false;
        }
    }

    [HarmonyPatch(typeof(GameAudioInfo), "GetAudioClipName")]
    internal static class PatchGetAudioClipName
    {
        private static bool Prefix(string path, ref string __result)
        {
            Track t;
            if (Plugin.TryGetTrackByUrl(path, out t) && t != null)
            {
                __result = t.Title;
                return false;
            }
            return true;
        }
    }

    internal static class MiniHttp
    {
        private static TcpListener _listener;

        internal static int Start(int preferredPort)
        {
            try
            {
                _listener = new TcpListener(IPAddress.Loopback, preferredPort);
                _listener.Start();
            }
            catch
            {
                try
                {
                    _listener = new TcpListener(IPAddress.Loopback, 0);
                    _listener.Start();
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError("[QQ] http server start failed: " + e);
                    return preferredPort;
                }
            }
            int actualPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
            Task.Run(new Func<Task>(Loop));
            Plugin.Log.LogInfo("[QQ] http server on 127.0.0.1:" + actualPort);
            return actualPort;
        }

        private static async Task Loop()
        {
            while (true)
            {
                TcpClient client;
                try { client = await _listener.AcceptTcpClientAsync(); }
                catch { break; }
                TcpClient captured = client;
                Task.Run(delegate { Handle(captured); });
            }
        }

        private static void Handle(TcpClient client)
        {
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                {
                    string headerText = ReadHeaderBlock(stream);
                    if (headerText == null) return;
                    string[] lines = headerText.Split(new string[] { "\r\n" }, StringSplitOptions.None);
                    if (lines.Length == 0) return;
                    string[] first = lines[0].Split(' ');
                    if (first.Length < 2) return;
                    string rawPath = first[1];
                    int q = rawPath.IndexOf('?');
                    string path = q >= 0 ? rawPath.Substring(0, q) : rawPath;
                    Dictionary<string, string> headers = new Dictionary<string, string>();
                    for (int i = 1; i < lines.Length; i++)
                    {
                        int c = lines[i].IndexOf(':');
                        if (c > 0) headers[lines[i].Substring(0, c).Trim().ToLowerInvariant()] = lines[i].Substring(c + 1).Trim();
                    }
                    if (!path.StartsWith("/qq/", StringComparison.Ordinal))
                    {
                        WriteSimple(stream, "404 Not Found", "not found");
                        return;
                    }
                    string name = path.Substring(4);
                    Track track;
                    if (!Plugin.TryGetTrackByName(name, out track) || track == null)
                    {
                        WriteSimple(stream, "404 Not Found", "unknown track " + name);
                        return;
                    }
                    if (!string.IsNullOrEmpty(track.FilePath))
                    {
                        ServeFile(stream, track.FilePath, track.Ext, headers);
                        return;
                    }
                    string quality;
                    string url = QqApi.Resolve(track.SongMid, track.MediaMid, track.Has320, out quality);
                    if (string.IsNullOrEmpty(url))
                    {
                        WriteSimple(stream, "502 Bad Gateway", "no url");
                        return;
                    }
                    Plugin.Log.LogInfo("[QQ] stream " + track.Title + " [" + quality + "] -> redirect");
                    byte[] head = Encoding.ASCII.GetBytes("HTTP/1.1 302 Found\r\nLocation: " + url + "\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
                    stream.Write(head, 0, head.Length);
                }
            }
            catch (Exception e)
            {
                try { Plugin.Log.LogWarning("[QQ] http handle: " + e.Message); } catch { }
            }
        }

        private static string ReadHeaderBlock(NetworkStream stream)
        {
            byte[] buf = new byte[8192];
            MemoryStream ms = new MemoryStream();
            int total = 0;
            while (total < 32768)
            {
                int n = stream.Read(buf, 0, buf.Length);
                if (n <= 0) break;
                ms.Write(buf, 0, n);
                total += n;
                byte[] data = ms.ToArray();
                if (data.Length >= 4 && data[data.Length - 4] == 13 && data[data.Length - 3] == 10 && data[data.Length - 2] == 13 && data[data.Length - 1] == 10)
                {
                    return Encoding.ASCII.GetString(data, 0, data.Length - 4);
                }
            }
            return null;
        }

        private static void WriteSimple(NetworkStream stream, string status, string body)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
            string head = "HTTP/1.1 " + status + "\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: " + bodyBytes.Length + "\r\nConnection: close\r\n\r\n";
            byte[] headBytes = Encoding.ASCII.GetBytes(head);
            stream.Write(headBytes, 0, headBytes.Length);
            stream.Write(bodyBytes, 0, bodyBytes.Length);
        }

        private static void ServeFile(NetworkStream stream, string file, string ext, Dictionary<string, string> headers)
        {
            using (FileStream fs = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long total = fs.Length;
                long start = 0;
                long end = total - 1;
                bool partial = false;
                string rangeHeader;
                if (headers.TryGetValue("range", out rangeHeader) && rangeHeader != null && rangeHeader.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
                {
                    string spec = rangeHeader.Substring(6);
                    int dash = spec.IndexOf('-');
                    if (dash > 0)
                    {
                        long s;
                        if (long.TryParse(spec.Substring(0, dash), out s)) start = s;
                        string e = spec.Substring(dash + 1);
                        long ee;
                        if (!string.IsNullOrEmpty(e) && long.TryParse(e, out ee)) end = ee;
                        partial = true;
                    }
                    if (start < 0) start = 0;
                    if (end >= total) end = total - 1;
                    if (start > end) { WriteSimple(stream, "416 Range Not Satisfiable", "range"); return; }
                }
                long len = end - start + 1;
                StringBuilder sb = new StringBuilder();
                sb.Append(partial ? "HTTP/1.1 206 Partial Content\r\n" : "HTTP/1.1 200 OK\r\n");
                sb.Append("Content-Type: " + Mime(ext) + "\r\n");
                sb.Append("Accept-Ranges: bytes\r\n");
                sb.Append("Content-Length: " + len + "\r\n");
                if (partial) sb.Append("Content-Range: bytes " + start + "-" + end + "/" + total + "\r\n");
                sb.Append("Connection: close\r\n\r\n");
                byte[] head = Encoding.ASCII.GetBytes(sb.ToString());
                stream.Write(head, 0, head.Length);
                fs.Seek(start, SeekOrigin.Begin);
                byte[] buffer = new byte[65536];
                long remaining = len;
                while (remaining > 0)
                {
                    int n = fs.Read(buffer, 0, (int)Math.Min((long)buffer.Length, remaining));
                    if (n <= 0) break;
                    stream.Write(buffer, 0, n);
                    remaining -= n;
                }
            }
        }

        private static string Mime(string ext)
        {
            if (string.Equals(ext, "mp3", StringComparison.OrdinalIgnoreCase)) return "audio/mpeg";
            if (string.Equals(ext, "ogg", StringComparison.OrdinalIgnoreCase)) return "audio/ogg";
            if (string.Equals(ext, "wav", StringComparison.OrdinalIgnoreCase)) return "audio/wav";
            if (string.Equals(ext, "m4a", StringComparison.OrdinalIgnoreCase)) return "audio/mp4";
            return "application/octet-stream";
        }
    }
}
