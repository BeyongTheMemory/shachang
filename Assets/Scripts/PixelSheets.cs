using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Shachang
{
    // Renderers request atlases when drawing. IO never changes the recorded actions.
    internal static class PixelSheets
    {
        sealed class Sheet
        {
            public Texture2D Texture;
#if SHACHANG_WECHAT && !UNITY_EDITOR
            public int LastFrame, Bytes, Attempts;
            public bool Bootstrap;
            public float RetryAt;
#endif
        }
        static readonly Dictionary<string,Sheet> sheets=new Dictionary<string,Sheet>();

        public static Texture2D Get(string name)
        {
            if(!sheets.TryGetValue(name,out var sheet)) {
                sheet=new Sheet();
#if SHACHANG_WECHAT && !UNITY_EDITOR
                var bytes=Resources.Load<TextAsset>("Jieting/Bootstrap/"+name);
                sheet.Texture=new Texture2D(2,2,TextureFormat.RGBA32,false){name=name};
                if(bytes) {
                    sheet.Bootstrap=true;
                    if(!Decode(sheet,bytes.bytes)) Debug.LogError("Invalid bootstrap atlas: "+name);
                    Resources.UnloadAsset(bytes);
                } else {
                    sheet.Texture.SetPixels32(new Color32[4]);
                    sheet.Texture.Apply();
                    // Promote the same bridge job if the player got here early.
                    if(fetching.Remove(name)) sheet.Attempts=1;
                    pending.Add(sheet);
                }
#else
                sheet.Texture=Resources.Load<Texture2D>("Jieting/Pixel/"+name);
#endif
                sheets.Add(name,sheet);
            }
#if SHACHANG_WECHAT && !UNITY_EDITOR
            sheet.LastFrame=Time.frameCount;
#endif
            return sheet.Texture;
        }

        public static void Release(string name)
        {
            if(!sheets.TryGetValue(name,out var sheet)) return;
#if SHACHANG_WECHAT && !UNITY_EDITOR
            if(sheet.Bytes==0) return;
            resident-=sheet.Bytes;
            Object.Destroy(sheet.Texture);
#else
            if(sheet.Texture) Resources.UnloadAsset(sheet.Texture);
#endif
            sheets.Remove(name);
        }

#if SHACHANG_WECHAT && !UNITY_EDITOR
        const int Budget=48*1024*1024, Parallel=3;
        static readonly List<Sheet> pending=new List<Sheet>();
        static readonly List<string> fetching=new List<string>(Parallel-1);
        static readonly Dictionary<string,byte[]> packed=new Dictionary<string,byte[]>();
        static string[] warm, later;
        static string retained;
        static int cursor;
        static int resident;
        static float since;
        public static bool Loading { get; private set; }
        public static bool Failed { get; private set; }
        public static bool ShowProgress => Loading && Time.realtimeSinceStartup-since>.15f;
        internal static bool WaitingForFrame {
            get {
                foreach(var sheet in pending)
                    if(sheet.LastFrame>=Time.frameCount-1) return true;
                return Loading;
            }
        }

        [DllImport("__Internal")] public static extern void ShachangFirstFrame();
        [DllImport("__Internal")] static extern void ShachangFetchSheet(string name,int bypassCache);
        [DllImport("__Internal")] static extern int ShachangSheetSize(string name);
        [DllImport("__Internal")] static extern void ShachangReadSheet(string name,[Out] byte[] data,int length);

        static bool Decode(Sheet sheet,byte[] bytes)
        {
            var texture=sheet.Texture;
            try {
                if(!texture.LoadImage(bytes,true)) return false;
            } catch(UnityException) { return false; }
            texture.filterMode=FilterMode.Point;
            texture.wrapMode=TextureWrapMode.Clamp;
            sheet.Bytes=texture.width*texture.height*4;
            resident+=sheet.Bytes;
            return true;
        }

        static byte[] Read(string name,int size)
        {
            var bytes=new byte[size];
            ShachangReadSheet(name,bytes,size);
            return bytes;
        }

        // Only the current guide step can enqueue work. Finish in-flight jobs on a
        // skip, but don't decode stale pages or let them block input / trigger Retry.
        static void Prefetch(int active,bool canDecode)
        {
            for(int i=fetching.Count-1;i>=0;i--) {
                string name=fetching[i];
                int size=ShachangSheetSize(name);
                if(size==0) continue;
                fetching.RemoveAt(i);
                active--;
                if(size>0) {
                    var bytes=Read(name,size);
                    if(warm!=null) packed[name]=bytes;
                }
            }
            if(warm==null || Loading) return;
            if(canDecode && packed.Count>0) {
                foreach(string name in warm) {
                    if(!packed.TryGetValue(name,out var bytes) || sheets.ContainsKey(name)) continue;
                    // Packed atlas PNGs have big-endian dimensions in the IHDR.
                    if(bytes.Length<24 || (bytes[16]|bytes[17]|bytes[20]|bytes[21])!=0) {
                        packed.Remove(name);
                        continue;
                    }
                    int w=(bytes[18]<<8)+bytes[19], h=(bytes[22]<<8)+bytes[23];
                    if(w==0 || h==0 || w>2048 || h>2048) { packed.Remove(name); continue; }
                    if(!MakeRoom(w*h*4)) continue;
                    packed.Remove(name);
                    var sheet=new Sheet { LastFrame=-10, Texture=new Texture2D(2,2,TextureFormat.RGBA32,false){name=name} };
                    if(Decode(sheet,bytes)) sheets.Add(name,sheet);
                    else Object.Destroy(sheet.Texture);
                    break;
                }
            }
            // One pass per step, including on failure or eviction. Reserve a slot
            // for an unpredicted screen and leave distant assets compressed.
            while(active<Parallel-1 && cursor<warm.Length+(later?.Length??0)) {
                string name=cursor<warm.Length ? warm[cursor] : later[cursor-warm.Length];
                cursor++;
                if(sheets.ContainsKey(name) || packed.ContainsKey(name) || fetching.Contains(name)) continue;
                ShachangFetchSheet(name,0);
                fetching.Add(name);
                active++;
            }
        }

        public static void Tick(string[] upcoming=null,string[] distant=null,string retain=null)
        {
            retained=retain;
            if(warm!=upcoming || later!=distant) {
                warm=upcoming;
                later=distant;
                cursor=0;
            }
            int active=fetching.Count;
            foreach(var sheet in pending)
                if(sheet.Attempts>0 && sheet.RetryAt==0) active++;
            bool waiting=false, decoded=false;
            Failed=false;
            float now=Time.realtimeSinceStartup;
            for(int i=0;i<pending.Count;i++) {
                var sheet=pending[i];
                bool visible=Time.frameCount-sheet.LastFrame<=2;
                if(sheet.RetryAt>now) {
                    waiting|=visible;
                    Failed|=visible && sheet.Attempts>=3;
                    continue;
                }
                if(sheet.RetryAt!=0 || sheet.Attempts==0) {
                    // Skip screens passed during a fast replay or while switching rooms.
                    if(!visible) continue;
                    if(packed.TryGetValue(sheet.Texture.name,out var ready)) {
                        if(decoded) { waiting=true; continue; }
                        packed.Remove(sheet.Texture.name);
                        decoded=true;
                        if(Decode(sheet,ready)) {
                            pending.RemoveAt(i--);
                            continue;
                        }
                        sheet.Attempts=1; // Bypass a corrupt cached PNG.
                        sheet.RetryAt=now+.01f;
                        waiting=true;
                        continue;
                    }
                    waiting=true;
                    if(active>=Parallel) continue;
                    ShachangFetchSheet(sheet.Texture.name,sheet.Attempts++);
                    sheet.RetryAt=0;
                    active++;
                    continue;
                }
                string name=sheet.Texture.name;
                int size=ShachangSheetSize(name);
                if(size==0 || decoded) { waiting|=visible; continue; }
                active--;
                if(size>0) {
                    var bytes=Read(name,size);
                    decoded=true; // Limit WebGL image decoding to one per frame.
                    if(Decode(sheet,bytes)) {
                        pending.RemoveAt(i--);
                        continue;
                    }
                }
                waiting|=visible;
                sheet.RetryAt=sheet.Attempts>=3 ? float.PositiveInfinity : now+.5f*sheet.Attempts;
                Debug.LogWarning("Atlas load failed: "+name);
            }
            if(waiting && !Loading) since=now;
            Loading=waiting;
            if(warm==null && packed.Count>0) packed.Clear();
            if(warm!=null || fetching.Count>0) Prefetch(active,!decoded);
            MakeRoom(0);
        }

        // Don't evict a coming animation just because the previous screen is
        // still in its three-frame grace period. Leave the PNG compressed instead.
        static bool MakeRoom(int extra)
        {
            int cutoff=Time.frameCount-(warm!=null && extra==0 ? 1 : 3);
            while(resident+extra>Budget) {
                string oldest=null;
                int frame=int.MaxValue;
                bool protectedPage=true;
                foreach(var entry in sheets) {
                    var sheet=entry.Value;
                    if(sheet.Bootstrap || sheet.Bytes==0 || sheet.LastFrame>=cutoff) continue;
                    bool keep=entry.Key==retained || (warm!=null && System.Array.IndexOf(warm,entry.Key)>=0);
                    if(keep && (extra>0 || !protectedPage)) continue;
                    if(keep==protectedPage && sheet.LastFrame>=frame) continue;
                    protectedPage=keep;
                    oldest=entry.Key;
                    frame=sheet.LastFrame;
                }
                if(oldest==null) return false;
                Release(oldest);
            }
            return true;
        }

        public static void Retry()
        {
            foreach(var sheet in pending)
                if(sheet.Attempts>=3 && sheet.RetryAt>0) {
                    sheet.RetryAt=0;
                    sheet.Attempts=0;
                }
            Failed=false;
        }
#endif
        public static void Clear()
        {
#if SHACHANG_WECHAT && !UNITY_EDITOR
            foreach(var sheet in sheets.Values) Object.Destroy(sheet.Texture);
            pending.Clear();
            fetching.Clear();
            packed.Clear();
            warm=later=null;
            retained=null;
            cursor=0;
            resident=0;
            Loading=Failed=false;
#endif
            sheets.Clear();
        }
    }
}
