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

        public static void Tick()
        {
            int active=0;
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
                    var bytes=new byte[size];
                    ShachangReadSheet(name,bytes,size);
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
            while(resident>Budget) {
                string oldest=null;
                int frame=Time.frameCount-3;
                foreach(var entry in sheets) {
                    if(entry.Value.Bootstrap || entry.Value.Bytes==0 || entry.Value.LastFrame>=frame) continue;
                    oldest=entry.Key;
                    frame=entry.Value.LastFrame;
                }
                if(oldest==null) break;
                Release(oldest);
            }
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
            resident=0;
            Loading=Failed=false;
#endif
            sheets.Clear();
        }
    }
}
