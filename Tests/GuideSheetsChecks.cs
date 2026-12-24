// Run with bash Tests/GuideSheetsChecks.sh. Model 60 fps and fixed-latency IO.
// Rendering is represented by atlas requests, not GPU work or device timings.
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Shachang;
using static Bridge;
namespace UnityEngine {
    public static class Time { public static int frameCount; public static float realtimeSinceStartup=>frameCount/60f; }
    public struct Color32 {}
    public enum TextureFormat {RGBA32}
    public enum FilterMode {Point}
    public enum TextureWrapMode {Clamp}
    public class UnityException : Exception {}
    public class Object { public static void Destroy(Texture2D t) {mem-=t.bytes;} }
    public class TextAsset {public byte[] bytes;public static implicit operator bool(TextAsset t)=>t!=null;}
    public static class Resources {
        public static void UnloadAsset(TextAsset a){}
        public static TextAsset Load<T>(string path) {
            var file="Builds/WeChatUnity/Assets/Resources/"+path+".bytes";
            return File.Exists(file)?new TextAsset{bytes=File.ReadAllBytes(file)}:null;
        }
    }
    public static class Debug {public static void LogError(string m){throw new Exception(m);} public static void LogWarning(string m){}}
    public class Texture2D {
        public int width,height,bytes;public string name;public FilterMode filterMode;public TextureWrapMode wrapMode;
        public Texture2D(int w,int h,TextureFormat f,bool mip){width=w;height=h;}
        public void SetPixels32(Color32[] c){}
        public void Apply(){}
        public bool LoadImage(byte[] b,bool flag) {
            if(b.Length<24 || b[0]!=137) return false;
            width=b[18]*256+b[19];height=b[22]*256+b[23];
            bytes=width*height*4;mem+=bytes;
            if(!name.StartsWith("Opening") && name!="ChibiCards") Assert(lastDecode!=Time.frameCount,"extra decode "+name);
            lastDecode=Time.frameCount;
            return true;
        }
    }
}
static class Bridge {
    public static int mem,lastDecode=-1,delay=20,starts,failed,maxJobs;
    public static Dictionary<string,int> jobs=new Dictionary<string,int>();
    public static HashSet<string> cache=new HashSet<string>();
    public static Dictionary<string,byte[]> data=new Dictionary<string,byte[]>();
    public static void Assert(bool ok,string msg){if(!ok)throw new Exception(msg+" at "+Time.frameCount);}
    public static void ShachangFetchSheet(string name,int bypass) {
        if(!data.ContainsKey(name)) data.Add(name,File.ReadAllBytes(Directory.GetFiles("Builds/WeChat/remote/StreamingAssets/Pixel",name+"-*.png")[0]));
        jobs.Add(name,Time.frameCount+(cache.Contains(name)&&bypass==0?2:delay));
        starts++;maxJobs=Math.Max(maxJobs,jobs.Count);
        Assert(jobs.Count<=3,"over concurrency");
    }
    public static int ShachangSheetSize(string name) {
        if(jobs[name]>Time.frameCount) return 0;
        if(failed>0) { failed--;jobs.Remove(name);return -1; }
        return data[name].Length;
    }
    public static void ShachangReadSheet(string name,byte[] b,int n) {
        data[name].CopyTo(b,0);cache.Add(name);jobs.Remove(name);
    }
    public static void Main(){new Jieting().Run();}
}
namespace Shachang {
partial class Jieting {
    bool openingDusk,reportedFrame,Guiding,Busy;
    bool PreviewClock=>false;
    bool InReview=>false;
    bool FirstReward=>game!=null && game.State==Phase.Held && campaign.Row==1;
    Campaign campaign;
    Battle game;
    int stalls,spinners,peak;
    const string map="QMap Marks Dialogs RouteClouds",field="QFields Chibi Items Marks Dialogs ",hit=" QMotion BattleFx EnemyHits";
    void Frames(int n,string names="") {
        int blocked=0;
        var requested=names.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
        for(int j=0;j<n;j++) {
            Time.frameCount++;TickGuideSheets();
            foreach(var name in requested)PixelSheets.Get(name);
            if(PixelSheets.Loading){blocked++;j--;}
            if(PixelSheets.ShowProgress)spinners++;
            Assert(!PixelSheets.Failed && blocked<500,"failed "+names);
            peak=Math.Max(peak,mem);
        }
        if(blocked>0)Console.WriteLine("blocked frames "+blocked+" "+names);
        stalls+=blocked;
    }
    void Reset(){
        PixelSheets.Clear();Assert(mem==0,"clear");jobs.Clear();cache.Clear();failed=starts=stalls=spinners=peak=maxJobs=0;
        openingDusk=Guiding=Busy=reportedFrame=false;game=null;campaign=new Campaign(int.Parse(File.ReadAllText("Assets/Resources/Jieting/OpeningWorlds.txt")));
    }
    void Route(bool portal,int speed,bool fast=false){
        Reset();delay=speed;
        openingDusk=true;PixelSheets.Get("OpeningDusk");PixelSheets.Get("OpeningWindow");
        Frames(1);Assert(starts==0,"startup");
        reportedFrame=true;Frames(fast?40:100);Assert(!PixelSheets.WaitingForFrame && (fast || starts==6),"opening");
        openingDusk=false;Guiding=true;PixelSheets.Release("OpeningDusk");PixelSheets.Release("OpeningWindow");
        if(portal)Frames(170,"Chibi QFields");
        Frames(fast?40:200,map);
        int mapSpinners=spinners;
        Frames(fast?20:130,map+" QStories");
        Assert(campaign.Enter(2),"enter");game=campaign.Fight;PixelSheets.Get("EnemyHits");
        Frames(200,field+"QCommand ChibiCards");
        Assert(game.Play(game.Hand.IndexOf(Card.Retreat)),"retreat");
        Frames(52,field+"QMotion QCommand");Frames(80,field+"QCommand");
        Assert(game.Play(game.Hand.IndexOf(Card.Charge),game.Center) && FirstReward,"first win");
        Busy=true;Frames(35,field+"QMotion QCommand");
        Frames(25,field+"QCommand"+hit);Frames(30,field+"QCommand QMotion");
        Busy=false;Frames(170,field+"QCommand QLandscapes QCardsA QCardsB CavalrySupport");
        Assert(campaign.CardRewards[3]==Card.CavalryCover && campaign.Continue(4),"claim");game=null;Frames(fast?20:115,map);
        Assert(campaign.Enter(2),"wolves");game=campaign.Fight;PixelSheets.Get("EnemyHits");
        Frames(200,field+"QWild QCardsA");Frames(100,field+"QWild QMotion");
        foreach(var card in new[]{Card.Guard,Card.Retreat,Card.Cavalry})
            Assert(game.Play(game.Hand.IndexOf(card)),"play "+card);
        game.EndRound();
        Frames(140,field+"Squad QWild CavalrySupport"+hit);
        Assert(game.Hand.Contains(Card.CavalryCover) && game.Play(game.Hand.IndexOf(Card.Strike),game.Center) &&
            game.Play(game.Hand.IndexOf(Card.Charge),game.Enemies[(int)Slot.Right]) &&
            game.State==Phase.Held,"second win");
        Busy=true;Frames(60,field+"QWild Squad"+hit);
        Busy=false;Frames(130,field+"QWild Squad QLandscapes CavalryCards3 QCardsB QCardsA");
        Assert(campaign.Continue(),"second reward");game=null;Frames(95,map);
        Assert(campaign.Enter(2) && campaign.AwaitingCamp,"camp");Frames(100,"QStories Marks Dialogs");
        Assert(campaign.LeaveCamp() && campaign.Continue(),"leave camp");Frames(90,map);
        Assert(campaign.Enter(2) && campaign.Shopping,"shop");Frames(80,"Quartermaster Marks Dialogs");
        Frames(70,"Quartermaster Marks Dialogs Items OpeningTreasures CavalrySchools RiderSupport QCardsA ChibiCards");
        Assert(campaign.Continue(),"leave shop");Frames(90,map);Guiding=false;Frames(90,map);
        Console.WriteLine("portal="+portal+" fast="+fast+" response="+speed+" frames, waits="+stalls+" frames, spinner frames="+spinners+", peak MiB="+peak/1048576f+", starts="+starts+", cold="+cache.Count);
        Assert((fast ? spinners==mapSpinners && stalls<=speed+2 : stalls==0) && jobs.Count==0 && peak<=48*1048576,"tutorial wait or budget");
    }
    public void Run(){
        Route(true,20);Route(false,20);Route(true,40);Route(false,20,true);
        Reset();delay=15;openingDusk=reportedFrame=true;Frames(1);Assert(jobs.Count==2,"warm slots");
        PixelSheets.Get("QFields");PixelSheets.Get("QWild");Frames(30,"QFields QWild");
        Assert(maxJobs==3 && !PixelSheets.Loading,"promotion");
        Reset();openingDusk=reportedFrame=true;failed=10;Frames(120);
        Assert(starts==6 && !PixelSheets.WaitingForFrame && !PixelSheets.Failed,"silent failure");
        openingDusk=false;
        for(int i=0;i<200;i++){Time.frameCount++;PixelSheets.Get("QFields");TickGuideSheets();}
        Assert(PixelSheets.Failed && starts==9,"foreground retry");
        failed=0;PixelSheets.Retry();Frames(30,"QFields");Assert(!PixelSheets.Loading,"tap retry");
        Reset();openingDusk=reportedFrame=true;Frames(1);openingDusk=false;Frames(100);
        Assert(starts==2 && jobs.Count==0 && mem==0,"skip");
        Console.WriteLine("PASS guide loading, concurrency, input, failures, retry, skip, clear");
    }
}
}
