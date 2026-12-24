using System.Collections;
using System.IO;
using UnityEngine;

namespace Shachang
{
    public sealed class PreviewCapture : MonoBehaviour
    {
        // Frame-specific single-battle captures use the damage and timing of the original recordings.
        const string CaptureRules="SC50S";

        [RuntimeInitializeOnLoadMethod]
        static void CaptureIfRequested()
        {
            var args = System.Environment.GetCommandLineArgs();
            if(System.Array.IndexOf(args,"-finalBoss")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),FinalGate());
                return;
            }
            if(System.Array.IndexOf(args,"-bitiguan")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),BitiRun());
                return;
            }
            if(System.Array.IndexOf(args,"-tongguan")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),TongguanRun());
                return;
            }
            if(System.Array.IndexOf(args,"-tumu")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),TumuRun());
                return;
            }
            if(System.Array.IndexOf(args,"-mobei")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),CurrentMobeiRun());
                return;
            }
            if(System.Array.IndexOf(args,"-yian")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),YianRun());
                return;
            }
            if(System.Array.IndexOf(args,"-xiangfan")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),BeforeDecision(FloodRun(),1));
                return;
            }
            if(System.Array.IndexOf(args,"-flood")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),FloodRun());
                return;
            }
            if(System.Array.IndexOf(args,"-paperStrategy")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),PaperStrategyRun());
                return;
            }
            if(System.Array.IndexOf(args,"-stronghold")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),StrongholdRun());
                return;
            }
            int story=System.Array.IndexOf(args,"-history");
            if(story>=0 && story+1<args.Length) {
                string target=args[story+1];
                if(target=="chapter" && story+2<args.Length) {
                    var view=FindAnyObjectByType<Jieting>();
                    JumpToStory(view,args[story+2]);
                    Check(view.StoryPending,"Start at a chapter scroll");
                    return;
                }
                if(target=="changping") {
                    var view=FindAnyObjectByType<Jieting>();
                    string opening=Campaign.Version+"-"+Jieting.FirstWorld()+"-Q1X";
                    JumpToStory(view,story+2<args.Length && args[story+2].StartsWith("SC") ? args[story+2] : opening);
                    Check(view.Run.Changping,"Changping chapter");
                    return;
                }
                if(target=="yiling" && story+2<args.Length) {
                    var view=FindAnyObjectByType<Jieting>();
                    JumpToStory(view,args[story+2]);
                    Check(view.Run.Yiling,"Yiling chapter");
                    return;
                }
                if(target=="yongwang" && story+2<args.Length) {
                    var view=FindAnyObjectByType<Jieting>();
                    JumpToStory(view,args[story+2]);
                    Check(view.Run.Yongwang,"Yongwang chapter");
                    return;
                }
                if(target=="wujiang" && story+2<args.Length) {
                    var view=FindAnyObjectByType<Jieting>();
                    JumpToStory(view,args[story+2]);
                    Check(view.Run.Wujiang,"Wujiang chapter");
                    Debug.Log("PASS Wujiang replay "+view.Run.RiverOrder+" round "+view.Run.Fight?.Round);
                    return;
                }
                string run=StoryRun(target=="summit");
                int choice=target=="council"?2:target=="edict"?4:3;
                JumpToStory(FindAnyObjectByType<Jieting>(),BeforeDecision(run,choice));
                if(System.Array.IndexOf(args,"-jietingPreview")<0) return;
            }
            if(System.Array.IndexOf(args,"-chibiFort")>=0) {
                JumpToStory(FindAnyObjectByType<Jieting>(),ChangpingProposal+"H2XC0XR0X");
                return;
            }
            if(System.Array.IndexOf(args,"-pixelFort")>=0) {
                OpenFort(FindAnyObjectByType<Jieting>());
                return;
            }
            if (System.Array.IndexOf(args, "-jietingPreview") >= 0)
                new GameObject("Preview").AddComponent<PreviewCapture>();
        }

        // Same SC13 route up to Fan Ju's proposal. Only the final decision differs.
        const string ChangpingProposal="SC13-5728-R0XP1XP00P0XE0XP4XP12C0XR0XC0XR0XC0XR0XC0XR0XC0XR0XC0XR0XP1XP2XP03E0XP3XP2"+
                "XP03C0XR0XP1XP00P0XE0XP0XP11C0XR0XP1XP00P0XE0XP3XP00P0XE0XP1XP21P1XE0XP3XP31C0XR0XC0"+
                "XR0XC0XR0XC0XR0XC0XR0XC0XR0XC0XR0X";

        // A recorded route, so the shortcut and the capture exercise real combat.
        static void OpenFort(Jieting view,bool axeDemo=false)
        {
            // SC8 swings in round one. Current rules wait until the general is hit.
            string route=axeDemo ?
                "SC8-409-R0XP1XP2XP03E0XP3XP3XP03E0XP1XP2XP13C0XR0XC0XR0XC0XR0XC0XR0XP1XP2XP03E0XP1XP0XP13C0"+
                "XR0XC0XR0XC0XR0XC0XR0XP1XP2XP03E0XP1XP0XP23C0XR0XP1XP2XP03E0XP2XP2XP13E0XP1XP2XP13C0XR0XC0X"+
                "R0XP1XP2XP03E0XP2XP3XP23E0XP3XP3XP03C0XR0XC0XR0XP1XP2XP03E0XP4XP2XP13C0XR0XC0XR0XH2XC0XR0X" :
                "SC21-562-R0XP1XP00P0XE0XP3XP31C0XR0XC0XR0XC0XR0XC0XR0XC0XR0XP1XP00P0XE0XP4XP01P2XE0XP0XP32C"+
                "0XR0XC0XR0XC0XR0XP1XP00P0XE0XP1XP21P0XE0XP1XP02C0XR0XP00P2XP1XE0XP11P02C0XR0XC0XR0XC0XR0XC0"+
                "XR0XP1XP2XP03E0XP2XP13P1XE0XP2XP3XE0XP3XP0XP2XE0XC0XR0XC0XR0XH2XC0XR0X";
            Check(view.LoadCode(route),"Load fort");
            for(int i=0;i<3000 && view.Replaying;i++) view.Advance(.5f);
            Check(!view.Replaying && view.Field.HasLianPo,"Reach fort");
        }

        IEnumerator CaptureMotion(Jieting view)
        {
            view.PreviewClock=true;
            OpenFort(view,true);
            yield return new WaitForSecondsRealtime(1.55f);
            var field=view.Field;
            var g=view.Game;
            int previous=g.Center.Health;
            int poses=0;
            for(int frame=0;frame<176;frame++) {
                if(frame==24) view.Issue(g.Hand.IndexOf(Card.Guard));
                if(frame==40) {
                    view.Issue(g.Hand.IndexOf(Card.Strike));
                    view.Target(g.Center);
                }
                if(frame==92) view.EndTurn();
                view.Advance(1f/24);
                poses|=1<<field.HeroPose;
                if(frame==58) Check(g.Center.Health==previous && field.HeroPose==8,"Wind-up before contact");
                if(frame==59) Check(g.Center.Health<previous && field.HeroPose==9,"Thrust at contact");
                yield return new WaitForEndOfFrame();
                Save("FortMotion"+frame.ToString("D3"));
            }
            Check(g.Round==2 && !field.Moving && field.AxePose==0,"All ranks returned");
            Check((poses&0xfffff)==0xfffff,"Rider attack, turn and return poses");
            OpenFort(view);
            Check(view.Game.Boss.Fortifying,"Current campaign starts with fortification");
            view.Issue(view.Game.Hand.IndexOf(Card.Retreat));
            for(int frame=0;frame<72;frame++) {
                if(frame==22) {
                    view.Issue(view.Game.Hand.IndexOf(Card.Charge));
                    view.Target(view.Game.Center);
                }
                view.Advance(1f/24);
                if(frame==41) Check(field.HeroPose==9 && field.Moving,"Current campaign charge lands");
                yield return new WaitForEndOfFrame();
                Save("ChargeMotion"+frame.ToString("D3"));
            }
            Debug.Log("PASS pixel fort motion, guard, strike, recoil, recovery");
        }

        internal static void Save(string name)
        {
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }

        internal static void Check(bool ok,string note)
        {
            if(!ok) { Application.Quit(1); throw new System.InvalidOperationException(note); }
        }

        // Truncate a legal campaign at its council, defense or recall order.
        static string BeforeDecision(string code,int number)
        {
            int pos=-1;
            for(int i=0;i<number;i++) {
                pos=code.IndexOf('H',pos+1);
                Check(pos>=0,"Missing historical choice");
            }
            return code.Substring(0,pos);
        }

        static string StoryRun(bool summit=false) =>
            Resources.Load<TextAsset>(summit?"Jieting/StorySummit":"Jieting/StoryCity").text.Trim();

        static void JumpToStory(Jieting view,string code)
        {
            bool previous=view.PreviewClock;
            view.PreviewClock=true;
            Check(view.LoadCode(code),"Validate story replay");
            for(int i=0;view.Replaying && i<20000;i++) view.Advance(.5f);
            view.PreviewClock=previous;
            Check(!view.Replaying && view.Run.ReplayCode==code,"Reach story checkpoint");
        }

        static string BitiRun() => Resources.Load<TextAsset>("Jieting/StoryBitiguan").text.Trim();

        IEnumerator CheckBitiguan(Jieting view)
        {
            string code=BitiRun();
            JumpToStory(view,code);
            Check(view.Run.Bitiguan && view.Run.AwaitingDecision,"Wangjing dispatch");
            yield return new WaitForEndOfFrame();
            Save("BitiOrder");
            for(int i=1;i<=3;i++) {
                JumpToStory(view,code+"H"+i+"XC0XR0X");
                yield return new WaitForEndOfFrame();
                Check(view.Game.Bitiguan && view.ShowsTerrain("Bitiguan") && view.Field.EnemiesOnGround &&
                    view.Game.Enemies[1].Attacking && !view.Game.Enemies[2].Attacking,"Left fires first for all orders");
                Save("BitiBattle"+i);
            }
            JumpToStory(view,code+"H2XC0XR0XE0X");
            Check(!view.Game.Enemies[1].Attacking && view.Game.Enemies[2].Attacking,"Right fires second");
            yield return new WaitForEndOfFrame();
            Save("BitiEven");
            JumpToStory(view,code+"H3XC0XR0XE0XE0X");
            Check(view.Game.Round==3 && view.Game.Center.Health==7,"Artillery volley");
            yield return new WaitForEndOfFrame();
            Save("BitiCannon");
            JumpToStory(view,code+"H2XC0XR0XP1XP2XP00E0XP0XP0XP20E0XP3XP3XE0XP0XP13P0XP03E0XP3XP0XP03E0XP3XP03P1XE0X");
            Check(view.Run.Complete && view.Game.LiSaved,"Li Yousheng returns");
            view.Advance(2);
            yield return new WaitForEndOfFrame();
            Save("BitiResult");
            Debug.Log("PASS Bitiguan three orders, gunners, cannon and Li Yousheng");
        }

        static string TongguanRun() => Resources.Load<TextAsset>("Jieting/StoryTongguan").text.Trim();

        IEnumerator CheckTongguan(Jieting view)
        {
            string code=TongguanRun();
            JumpToStory(view,code);
            Check(view.Run.Tongguan && view.Run.AwaitingDecision,"Tongguan orders");
            yield return new WaitForEndOfFrame();
            Save("TongguanOrder");
            JumpToStory(view,code+"H1XC0XR0X");
            Check(view.Game.Trenches==3 && view.Game.RiderCapacity==0,"Occupied trenches");
            yield return new WaitForEndOfFrame();
            Save("TongguanHold");
            JumpToStory(view,code+"H1XC0XR0XP3XP31E0XP2XP11P22E0XP12P1XP1XE0XP0XP0XP02E0XP00P30P0XE0XP4XP0XP0XE0X");
            Check(view.Game.State==Phase.Held && view.Game.Health==1 && view.Run.CardRewards.Count==4,"Hold six rounds");
            yield return new WaitForEndOfFrame();
            Save("TongguanHeld");
            JumpToStory(view,code+"H2XC0XR0X");
            Check(view.Game.Hand.Contains(Card.BridgeThree) && view.Game.Sortie,"Bridge opening");
            yield return new WaitForEndOfFrame();
            Save("TongguanSortie");
            JumpToStory(view,code+"H2XC0XR0XP0XE0XP1XP0XE0XP1XP3XE0X");
            Check(view.Game.Hand[3]==Card.Recall,"Draw recall");
            yield return new WaitForEndOfFrame();
            Save("TongguanRecall");
            view.Issue(3);
            Check(view.Game.Withdrew && view.Game.State==Phase.Held && view.Run.CardRewards.Count==0,"Retreat");
            view.Advance(2);
            yield return new WaitForEndOfFrame();
            Save("TongguanResult");
            Debug.Log("PASS Tongguan order, trenches, bridge, recall and retreat");
        }

        static string TumuRun() => Resources.Load<TextAsset>("Jieting/StoryTumu").text.Trim();

        IEnumerator CheckTumu(Jieting view)
        {
            string code=TumuRun();
            JumpToStory(view,code);
            Check(view.Run.Tumu && view.Run.AwaitingDecision,"Reach Tumu council");
            yield return new WaitForEndOfFrame();
            Save("TumuOrder");
            for(int i=1;i<=3;i++) {
                JumpToStory(view,code+"H"+i+"XC0XR0X");
                Check(view.Game.Tumu && view.Game.Boss.Health==65 && view.Game.AllyPresent,"Tumu ranks");
                yield return new WaitForEndOfFrame();
                Save("TumuBattle"+i);
            }
            // Synthetic dual deployment only in the preview. Reload the real swap below.
            var pair=view.Game;
            Check(pair.TryDeployAlly(BattleAlly.ZhangFu),"Deploy on both wings");
            pair.Riders.Add(new Rider { Life=pair.Scale, Elite=true });
            view.Advance(.01f);
            foreach(int height in FormationHeights) {
                view.Field.Resize(height);
                view.Advance(.01f);
                var left=view.Field.AllyFeet(BattleAlly.Emperor);
                var right=view.Field.AllyFeet(BattleAlly.ZhangFu);
                Check(left.x==123 && right.x==597 && left.y==right.y &&
                    Mathf.Abs(left.y-view.Field.PlayerFeet.y)<.01f &&
                    view.Field.SquadFeet(0).x==360 && view.Field.SquadFeet(0).y<left.y,
                    "Two allies beside player, only center in front "+height);
                CheckFormationSize(view,"two allies "+height);
            }
            view.Field.Resize(view.Arena.height);
            view.Advance(.01f);
            yield return new WaitForEndOfFrame();
            Save("TwoAllies");
            string relief=code+"H3XC0XR0XP3XA1XP00E0XP1XA2XP00E0XP1XA0XP13E0X";
            JumpToStory(view,relief);
            Check(view.Game.ZhangPresent && !view.Game.EmperorPresent,"Zhang takes the emperor's place");
            yield return new WaitForEndOfFrame();
            Save("TumuRelief");
            JumpToStory(view,relief+"P3XP23");
            Check(view.Run.Complete && view.Run.TumuRewards==15 && view.Run.DroppedTreasures.Count==0 &&
                view.CheckTumuJournal(),"Final unlock only and journal round trip");
            yield return new WaitForEndOfFrame();
            Save("TumuResult");
            view.PreviewClock=true;
            view.PreviewTumuHonors(true);
            yield return new WaitForEndOfFrame();
            Save("TumuHonors");
            view.PreviewTumuHonors(false);
            JumpToStory(view,"SC49-4-U15R0XP1XP2XP00E0XP1XP3XP20E0XP2XP3XP03E0XP4XP03P1XE0XP0XP33C0XR0XP1XP00P0XE0XP1XP20P0XE0XP0XP02P2XE0XP1XP02C0XR0XC0XR0XS0XC0XR0XP1XP1XP1XE0XP1XP2XP03E0XP0XP0XP03E0XP1XP3XP23E0XP0XP13E0XP1XE0XP0XP1XP2XE0XP1XP13E0XP1XE0XP0XP13E0XP0XP3XE0XP1XE0XP3XP23E0XP23C0XR0XP3XP30E0XP4XP21P1XE0XC0XR0XC0XR0XP3XP30E0XP1XP11P21C0XR0XC0XR0X");
            Check(view.Run.Stock[2].Equipment==Treasure.Artillery,"Unlocked artillery offered in later run");
            yield return new WaitForEndOfFrame();
            Save("TumuShop");
            view.Exchange(2);
            Check(view.Run.Owns(Treasure.Artillery),"Purchase the unlocked artillery");
            view.PreviewClock=false;
            Debug.Log("PASS Tumu story, three orders, perfect ending, journal and shop");
        }

        static string CurrentMobeiRun() => Resources.Load<TextAsset>("Jieting/StoryMobeiCurrent").text.Trim();
        static string MobeiRun() => Resources.Load<TextAsset>("Jieting/StoryMobei").text.Trim();

        IEnumerator CheckMobei(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,CurrentMobeiRun()+"H1XC0XR0X");
            Check(view.Game.Mobei && !view.Game.Enemies[1].Harassing,"Mobei trial uses current skirmishers");
            // Existing capture sequences below use recorded SC48 moves.
            string code=MobeiRun();
            JumpToStory(view,code);
            Check(view.Run.Mobei && view.Run.AwaitingDecision,"Reach Huo's council");
            yield return new WaitForEndOfFrame();
            Save("MobeiOrder");
            JumpToStory(view,code+"H3XC0XR0XE0XE0X");
            Check(view.Game.HuoPresent && view.Game.Escort && view.Game.Round==3,"Meet the escort");
            JumpToStory(view,code+"H2XC0XR0X");
            Check(view.Game.HuoPresent && view.Game.Boss.Health==80,"March with Huo");
            yield return new WaitForEndOfFrame();
            Save("MobeiBattle");
            view.EndTurn();
            for(int i=0;i<500 && (view.Game.Round==1 || view.Field.Moving);i++) view.Advance(.02f);
            Check(view.Game.HuoImpact>0 && !view.Field.Moving && view.EnemyHit(Slot.Boss).Waiting,"Huo waits for the boss to return");
            view.Advance(.24f);
            yield return new WaitForEndOfFrame();
            Save("MobeiCharge");
            view.Advance(.27f);
            Check(view.EnemyHit(Slot.Boss).Visible,"Huo hits the boss at spear contact");
            yield return new WaitForEndOfFrame();
            Save("MobeiStrike");
            JumpToStory(view,code+"H1XC0XR0XP1XP2XP00P0XP00E0XP1XP3XP03E0XP0XP03P1XE0XP0XP1XP13E0XP0XP13P2XE0X");
            Check(view.Game.SealedSummit && view.Run.Owns(Treasure.ChampionSeal),"Seal on round six");
            yield return new WaitForEndOfFrame();
            Save("MobeiSummit");
            view.summitDismissed=true;
            yield return new WaitForEndOfFrame();
            Save("MobeiReward");
            JumpToStory(view,code+"H1XC0XR0XP3XP30P2XP03E0XP4XP2XP03E0XP13P13P0XE0XP0XP1XP03E0XP0XP2XP1XE0XP03P03P13E0XP23");
            Check(view.Game.State==Phase.Held && !view.Game.HuoPresent && view.Run.CardRewards.Count==4,"Late victory");
            yield return new WaitForEndOfFrame();
            Save("MobeiLate");
            JumpToStory(view,code+"H3XC0XR0XP1XE0XP1XP2XE0XP0XE0XP0XP1XE0XP0XP2XE0XP1XE0XP1XE0XP0XP1XE0X");
            Check(view.Game.State==Phase.Escaped && view.Run.CardRewards.Count==0,"No rewards for escape");
            yield return new WaitForEndOfFrame();
            Save("MobeiEscape");
            view.ContinueRoute();
            Check(view.Run.Act==2,"Escape advances the campaign");
            view.PreviewClock=false;
            Debug.Log("PASS Mobei orders, escape meter, three endings and reward");
        }

        static string YianRun() => Resources.Load<TextAsset>("Jieting/StoryYian").text.Trim();

        IEnumerator CheckYian(Jieting view)
        {
            view.PreviewClock=true;
            string code=YianRun();
            JumpToStory(view,code);
            Check(view.Run.Yian && view.Run.AwaitingDecision && view.Run.Merit>=200,"Reach Huan's order");
            yield return new WaitForEndOfFrame();
            Save("YianOrder");
            JumpToStory(view,code+"H2XC0XR0X");
            var battle=view.Game;
            Check(battle.LiMu && battle.AllyPresent && battle.Riders.Count==2,"Deploy with Huan");
            yield return new WaitForEndOfFrame();
            Save("YianUnite");
            view.EndTurn();
            view.Advance(.27f);
            yield return new WaitForEndOfFrame();
            Save("YianCharge");
            view.Advance(.24f);
            Check(battle.Boss.Health==35,"Huan's strike reaches Li Mu");
            yield return new WaitForEndOfFrame();
            Save("YianStrike");
            JumpToStory(view,code+"H2XC0XR0X");
            battle=view.Game;
            view.Issue(battle.Hand.IndexOf(Card.Cavalry));
            Check(battle.Riders.Count==2 && battle.HuanLife==6,"Locked ally");
            JumpToStory(view,code+"H3XC0XR0XE0X");
            Check(view.Game.AmbushNow && view.Game.Hand.Contains(Card.Rescue),"Rescue card ready");
            yield return new WaitForEndOfFrame();
            Save("YianAmbush");
            JumpToStory(view,view.Run.ReplayCode+"E0X");
            Check(!view.Game.AllyPresent && view.Game.RiderCapacity==3,"Free slot after defeat");
            JumpToStory(view,code+"H1XC0XR0X");
            Check(view.Game.DefendingCamp && !view.Game.AllyPresent,"Camp before relief");
            const string relief="H1XC0XR0XP1XP1XE0XP0XP2XE0XP1XP3XP1XE0XP0XE0XP1XP2XP2XE0X";
            JumpToStory(view,code+relief);
            Check(view.Game.AmbushNext && view.Game.HuanLife==6,"Relief on round six");
            yield return new WaitForEndOfFrame();
            Save("YianRelief");
            JumpToStory(view,code+relief+"P0XP0XE0XP4XP0XE0XP0XP2XP0XE0X");
            Check(view.Game.State==Phase.Held && view.Run.Owns(Treasure.RavenWhistle),"Receive the whistle");
            yield return new WaitForEndOfFrame();
            Save("YianReward");
            view.PreviewClock=false;
            Debug.Log("PASS Yian orders, formation, ambush, relief, whistle and replay");
        }

        IEnumerator CheckHistory(Jieting view)
        {
            view.PreviewClock=true;
            string city=StoryRun(), summit=StoryRun(true);
            JumpToStory(view,BeforeDecision(city,2));
            Check(view.Run.Council && view.Run.AwaitingDecision,"Mandatory council");
            string before=view.Run.ReplayCode;
            Check(view.StoryPending,"Council waits on the route");
            TapMap(view,view.StoryPoint(0));
            Check(!view.ShowingMap && view.Run.AwaitingDecision,"Council opens on tap");
            var node=view.MapPoint(1,0);
            view.MapInput(EventType.MouseDown,node);
            view.MapInput(EventType.MouseUp,node);
            view.MapInput(EventType.ScrollWheel,node,-4);
            Check(view.Run.ReplayCode==before && node==view.MapPoint(1,0),"No map input through room page");
            yield return new WaitForEndOfFrame();
            Save("Council");
            JumpToStory(view,BeforeDecision(summit,2)+"H1X");
            Check(view.Run.Owns(Treasure.FeatherFan),"Fan awarded");
            yield return new WaitForEndOfFrame();
            Save("FeatherFan");
            string locked=BeforeDecision(summit,3);
            JumpToStory(view,locked);
            Check(!view.Run.Decide(2),"City locked");
            yield return new WaitForEndOfFrame();
            Save("DefenseLocked");
            JumpToStory(view,locked+"H1XC0XR0X");
            Check(view.ShowsTerrain("Summit") && view.Game.CutOff,"Summit terrain");
            yield return new WaitForEndOfFrame();
            Save("Summit");
            JumpToStory(view,summit);
            Check(view.Game.HeldSummit && view.Game.Round==8 && view.Run.CardRewards.Count==0,"Withdraw without rewards");
            yield return new WaitForEndOfFrame();
            Save("Withdraw");
            string defense=BeforeDecision(city,3);
            JumpToStory(view,defense);
            yield return new WaitForEndOfFrame();
            Save("DefenseChoice");
            JumpToStory(view,defense+"H2XC0XR0X");
            Check(view.ShowsTerrain("City") && view.Game.ZhangHe && !view.Game.CutOff,"City terrain");
            yield return new WaitForEndOfFrame();
            Save("City");
            string edict=BeforeDecision(city,4);
            JumpToStory(view,edict);
            yield return new WaitForEndOfFrame();
            Save("Edict");
            JumpToStory(view,edict+"H1XC0X");
            Check(view.Run.Recalled && view.Run.Complete && view.Game==null,"Recall without boss");
            yield return new WaitForEndOfFrame();
            Save("Recall");
            JumpToStory(view,edict+"H2X");
            yield return new WaitForEndOfFrame();
            Save("Resist");
            int firstRound=city.IndexOf("E0X",edict.Length,System.StringComparison.Ordinal);
            JumpToStory(view,city.Substring(0,firstRound+3));
            Check(view.ShowsTerrain("JinCamp") && view.Game.Hand.Contains(Card.Fury),"Jin camp and fury");
            yield return new WaitForEndOfFrame();
            Save("JinCamp");
            view.Issue(view.Game.Hand.IndexOf(Card.Fury));
            Check(view.Game.FuryStacks==1,"Fury card");
            yield return new WaitForEndOfFrame();
            Save("Fury");
            JumpToStory(view,city);
            Check(view.Run.Complete && !view.Game.Boss.Alive && view.Game.JinGeneral,"Defeat Jin general");
            Debug.Log($"PASS {Campaign.Version} council, fan, summit, city, recall, fury and Jin victory");
            view.PreviewClock=false;
        }

        static string FloodRun() => Resources.Load<TextAsset>("Jieting/StoryFlood").text.Trim();

        IEnumerator CheckFlood(Jieting view)
        {
            view.PreviewClock=true;
            string hand=FloodRun();
            for(int i=1;i<=3;i++) {
                JumpToStory(view,BeforeDecision(hand,i));
                Check(view.Run.Xiangfan && view.Run.AwaitingDecision && view.Run.Current==Room.Mystery,"Hidden order");
                yield return new WaitForEndOfFrame();
                Save("Xiangfan"+view.Run.Decision);
            }
            string reward=BeforeDecision(hand,4);
            reward=reward.Substring(0,reward.Length-3); // Before leaving Xiangfan for the council.
            string boss=reward.Substring(0,reward.LastIndexOf("R0X",System.StringComparison.Ordinal)+3);
            int next=reward.LastIndexOf("C0X",System.StringComparison.Ordinal);
            string firstWin=reward.Substring(0,next);
            // Keep only the garrison order correct. The first battle uses the same loadout and RNG.
            string single=firstWin.Replace("H1X","H2X");
            JumpToStory(view,single);
            Check(view.Game.Boss.Name=="吕蒙" && view.Game.State==Phase.Held && !view.Run.EarnsFlood &&
                view.Run.Deck.Count==10 && view.Run.CardRewards.Count==0,"Single victory without Flood");
            yield return new WaitForEndOfFrame();
            Save("XiangfanSingle");
            JumpToStory(view,boss);
            Check(view.Run.FightingXuHuang && view.Game.Boss.Name=="徐晃","Xu Huang first");
            yield return new WaitForEndOfFrame();
            Save("XuHuang");
            JumpToStory(view,firstWin);
            Check(view.Run.FightingXuHuang && view.Game.State==Phase.Held && view.Run.Deck.Count==10,"No early Flood");
            yield return new WaitForEndOfFrame();
            Save("XuHuangVictory");
            view.ContinueRoute();
            Check(view.Run.Xiangfan && view.Game.Boss.Name=="吕蒙" && view.ShowsTerrain("Xiangfan"),"Xiangfan riverbank");
            yield return new WaitForEndOfFrame();
            Save("Xiangfan");
            JumpToStory(view,reward);
            Check(view.Run.Deck.Count==11 && view.Run.Deck[10]==Card.Flood && view.Run.CardRewards.Count==0,"Guaranteed reward");
            yield return new WaitForEndOfFrame();
            Save("FloodReward");
            JumpToStory(view,hand);
            var game=view.Game;
            int hp=game.Boss.Health;
            Check(game.ZhangHe && game.BossProtected && game.Hand[3]==Card.Flood,"Draw Flood in Jieting");
            yield return new WaitForEndOfFrame();
            Save("FloodHand");
            // Capture the actual mesh, spirit shader, wave and exhaust flight together.
            for(int frame=0;frame<54;frame++) {
                if(frame==6) view.Issue(3);
                view.Advance(1f/24);
                if(frame==17) {
                    view.EndTurn();
                    Check(game.Pending==Card.Flood && view.Field.ShowingFlood && game.Boss.Health==hp,"Spirit before contact");
                }
                if(frame==28) Check(game.Boss.Health==hp-7 && game.Exhausted.Contains(Card.Flood) &&
                    view.FlyingToExhaust && !game.Center.Alive && !game.Enemies[1].Alive &&
                    !game.Enemies[2].Alive,"All four hit together and Flood exhausts");
                yield return new WaitForEndOfFrame();
                Save("FloodSpirit"+frame.ToString("D2"));
                if(frame==17) Save("FloodPortrait");
                if(frame==21) Save("FloodWave");
                if(frame==34) Save("FloodImpact");
            }
            Check(!view.Field.ShowingFlood && !view.Field.Falling && game.Boss.Health==hp-7,"Resolve exactly once");
            JumpToStory(view,hand+"P3X");
            Check(view.Game.Boss.Health==hp-7 && !view.Field.ShowingFlood,"Replay untargeted Flood");
            view.PreviewClock=false;
            Debug.Log("PASS Xiangfan orders, single victory, Xu Huang then Lu Meng, conditional reward, Guan Yu spirit, flood, exhaust and replay");
        }

        static string PaperStrategyRun() => Resources.Load<TextAsset>("Jieting/StoryPaperStrategy").text.Trim();

        IEnumerator CheckPaperStrategy(Jieting view)
        {
            view.PreviewClock=true;
            string hand=PaperStrategyRun();
            JumpToStory(view,hand.Substring(0,hand.LastIndexOf("C1X",System.StringComparison.Ordinal)));
            Check(view.Game.Boss.Name=="赵括" && view.Run.CardRewards[0]==Card.PaperStrategy,"Zhao Kuo reward");
            yield return new WaitForEndOfFrame();
            Save("PaperStrategyReward");
            JumpToStory(view,hand);
            var game=view.Game;
            Check(game.Hand[4]==Card.PaperStrategy && game.Incoming==2,"Draw Paper Strategy");
            yield return new WaitForEndOfFrame();
            Save("PaperStrategyHand");
            view.Issue(4);
            Check(game.Hand.Count==6 && game.Grain==2 && game.Morale==3 && game.Incoming==3 &&
                game.Status.ExposedRounds==1 && game.Exhausted.Contains(Card.PaperStrategy) &&
                view.FlyingToExhaust && !view.FlyingToDrawPile &&
                !view.Field.ShowingStronghold && !view.Field.Moving,"Immediate resolution without a sortie");
            yield return new WaitForEndOfFrame();
            Save("PaperStrategyPlayed");
            view.Issue(game.Hand.IndexOf(Card.Strike));
            Check(view.Targeting,"Can immediately issue the next order");
            JumpToStory(view,hand+"P4X");
            Check(view.Game.Morale==3 && view.Game.Incoming==3,"Replay the card");
            view.PreviewClock=false;
            Debug.Log("PASS Paper Strategy reward, draw, morale, exposure, immediate input and replay");
        }

        static string StrongholdRun() => Resources.Load<TextAsset>("Jieting/StoryStronghold").text.Trim();

        IEnumerator CheckStronghold(Jieting view)
        {
            view.PreviewClock=true;
            string hand=StrongholdRun();
            JumpToStory(view,hand.Substring(0,hand.LastIndexOf("C1X",System.StringComparison.Ordinal)));
            Check(view.Field.HasLianPo && view.Run.CardRewards[0]==Card.Stronghold,"Lian Po reward");
            yield return new WaitForEndOfFrame();
            Save("StrongholdReward");
            JumpToStory(view,hand);
            var game=view.Game;
            int index=game.Hand.IndexOf(Card.Stronghold);
            Check(index>=0 && game.Incoming==4,"Draw the reward in Jieting");
            for(int frame=0;frame<55;frame++) {
                if(frame==10) view.Issue(index);
                view.Advance(1f/24);
                if(frame==24) Check(view.Field.ShowingStronghold && game.Guard==5 &&
                    game.Center.Status.WeakenedRounds==1 && game.Incoming<4,"Spirit and defense");
                yield return new WaitForEndOfFrame();
                Save("Stronghold"+frame.ToString("D2"));
            }
            string played=view.Run.ReplayCode;
            Check(!view.Field.ShowingStronghold && game.Exhausted.Contains(Card.Stronghold),"Clear spirit");
            JumpToStory(view,played);
            Check(!view.Field.ShowingStronghold && view.Game.Guard==5,"Replay at coarse steps");
            view.PreviewClock=false;
            Debug.Log("PASS Stronghold reward, draw, guard, weakness, spirit and replay");
        }

        IEnumerator CheckHandFlight(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var g=view.Game;
            string opening=g.ReplayCode;
            int deck=g.Deck.Count;
            Check(view.Arriving(0) && view.Arriving(4),"Deal the opening hand");
            for(int i=0;i<14;i++) {
                view.Advance(.04f);
                if(i==6) Check(!view.Arriving(0) && view.Arriving(4),"Stagger the deal");
                yield return new WaitForEndOfFrame();
                Save("HandDeal"+i.ToString("D2"));
            }
            Check(!view.HandInMotion && g.ReplayCode==opening && deck==g.Deck.Count,"Deal is presentation only");
            view.Issue(g.Hand.IndexOf(Card.Guard));
            Check(view.HandInMotion && g.Discard.Count==1,"Guard enters discard once");
            for(int i=0;i<10;i++) {
                view.Advance(.04f);
                yield return new WaitForEndOfFrame();
                Save("HandDiscard"+i.ToString("D2"));
            }
            Check(!view.HandInMotion && g.Discard.Count==1,"Discard lands");
            view.EndTurn();
            for(int i=0;i<400 && g.Round==1;i++) view.Advance(.04f);
            Check(g.Round==2 && view.HandInMotion && view.Arriving(0),"Discard and redraw in one resolution");
            string turn=g.ReplayCode;
            for(int i=0;i<24;i++) {
                view.Advance(.04f);
                yield return new WaitForEndOfFrame();
                Save("HandTurn"+i.ToString("D2"));
            }
            Check(!view.HandInMotion && g.ReplayCode==turn && g.Discard.Count==5 &&
                g.Hand.Count==5 && g.Deck.Count==deck-5,"Round counts after landing");
            g.Hand[0]=Card.QuickStep;
            g.ChoiceCards(0);
            Check(!view.HandInMotion,"Simulated draws do not animate");
            g.Draw(1);
            Check(view.Arriving(5),"Mid-turn draw");
            g.DiscardAt(1);
            Check(view.Arriving(4) && !view.Arriving(5),"Reindex a pending draw");
            view.StartBattle(1824,CaptureRules);
            view.Advance(1);
            g.Draw(1);
            Check(!view.HandInMotion,"Old battle detached");
            var retained=view.Game;
            retained.AddKit(Kit.Retain);
            Check(retained.UseKit(retained.Bag.IndexOf(Kit.Retain)),"Retain the first five cards");
            retained.EndRound();
            Check(retained.Hand.Count==10 && !view.Arriving(0) && !view.Arriving(4) &&
                view.Arriving(5) && view.Arriving(9),"Only new cards fly in a retained hand");
            view.Advance(1);
            retained.Draw(1);
            Check(!view.HandInMotion,"No flight at the hand limit");
            view.PreviewClock=false;
            Debug.Log("PASS hand deal, single discard, turn redraw, preview, rapid discard and reset");
        }

        IEnumerator CheckCardFlight(Jieting view)
        {
            const string hand="SC33-6158-R0XP3XP30C0XR0XP1XP1XP1XE0XP4XP3XP0XE0XP0XP3XP2XE0XP3XP2XP0XE0XP2XP3XP1XE0XP33C0XR0XB8XC0XR0XE0X";
            view.PreviewClock=true;
            JumpToStory(view,hand);
            var g=view.Game;
            foreach(var next in new[]{Card.SecondDrum,Card.ThirdDrum}) {
                int count=g.Deck.Count;
                view.Issue(g.Hand.IndexOf(next==Card.SecondDrum ? Card.FirstDrum : Card.SecondDrum));
                Check(!view.Targeting && g.ReplayCode.EndsWith("X"),"Play the drum without selecting a target");
                if(next==Card.ThirdDrum)
                    foreach(var enemy in g.Enemies)
                        Check(!enemy.Alive || enemy.Morale==-2,"Second drum affects all living enemies");
                Check(view.FlyingToDrawPile && view.FlyingToExhaust && g.Deck.Count==count+1 &&
                    g.Deck[count]==next,"Generate one drum and exhaust the played card together");
                for(int frame=0;frame<25;frame++) {
                    view.Advance(.04f);
                    yield return new WaitForEndOfFrame();
                    Save(next+"Flight"+frame.ToString("D2"));
                }
                Check(!view.CardsInFlight && g.Deck.Count==count+1,"Landing does not add another copy");
                view.EndTurn();
                FinishMarch(view);
                view.Advance(1);
                Check(g.Hand[0]==next && !view.CardsInFlight,"Draw the generated drum");
            }
            int before=g.Deck.Count;
            view.Issue(0);
            Check(view.FlyingToExhaust && !view.FlyingToDrawPile && g.Exhausted.Contains(Card.ThirdDrum),
                "Third drum flies only to exhaust");
            for(int frame=0;frame<25;frame++) {
                view.Advance(.04f);
                yield return new WaitForEndOfFrame();
                Save("ExhaustFlight"+frame.ToString("D2"));
            }
            Check(!view.CardsInFlight && g.Deck.Count==before && g.Exhausted.Count==3,"Three drums exhaust exactly once");
            JumpToStory(view,view.Run.ReplayCode);
            Check(!view.CardsInFlight && view.Game.Exhausted.Contains(Card.ThirdDrum),"Replay through both flights");
            string second=hand+"P1XE0X";
            JumpToStory(view,second);
            view.HandlePointer(EventType.MouseDown,view.HandRect(0,view.HandTop).center);
            view.HandlePointer(EventType.MouseUp,view.Arena.center);
            Check(!view.Targeting && view.Run.ReplayCode==second+"P0X" &&
                !RunAction.TryRead(second+"P00",out _,out _),"Drag to battlefield without targeting");
            JumpToStory(view,second.Replace("SC33-","SC32-"));
            view.Issue(0);
            Check(view.Targeting,"Legacy second drum still selects an enemy");
            view.Target(view.Game.Boss);
            Check(view.Game.Boss.Morale==-2 && view.Game.Center.Morale==0 &&
                RunAction.TryRead(view.Run.ReplayCode,out _,out _),"Replay legacy single-target effect");
            const string ready="SC53-2-I8XR0XP4XP00P10E0XP02C3XR0XE0X";
            JumpToStory(view,ready);
            g=view.Game;
            Check(g.Hand[4]==Card.Dismantle && g.Discard.Count==5,"Dismantle in hand");
            yield return new WaitForEndOfFrame();
            Save("DismantleReady");
            view.HandlePointer(EventType.MouseDown,view.HandRect(4,view.HandTop).center);
            view.HandlePointer(EventType.MouseUp,view.Arena.center);
            view.Advance(.43f);
            Check(view.FlyingToExhaust && g.Exhausted.Count==3 && g.Grain==2 &&
                g.Discard.Count==3 && g.Discard[2]==Card.Dismantle,"Only the three discarded cards fly away");
            yield return new WaitForEndOfFrame();
            Save("DismantleFlight");
            view.Advance(1);
            Check(!view.CardsInFlight && view.Run.ReplayCode==ready+"P4X","Dismantle resolves once");
            JumpToStory(view,view.Run.ReplayCode);
            Check(string.Join(",",view.Game.Exhausted)==string.Join(",",g.Exhausted),"Replay the same three cards");
            Debug.Log("PASS Dismantle drag, exhaustion and replay");
            view.PreviewClock=false;
            Debug.Log("PASS army drums, tap, drag, flights, draw, exhaust and legacy replay");
        }

        static void TapMap(Jieting view,Vector2 point)
        {
            view.MapInput(EventType.MouseDown,point);
            view.MapInput(EventType.MouseUp,point);
        }

        IEnumerator CheckChapterStories(Jieting view,string fixtures)
        {
            view.PreviewClock=true;
            int starts=0,replies=0,results=0,losses=0;
            foreach(string line in File.ReadAllLines(fixtures)) {
                var pair=line.Split(' ');
                string tag=pair[0],code=pair[1];
                JumpToStory(view,code);
                var run=view.Run;
                Check(run.Chapters[run.Act-1].ToString()==tag.Split('_')[1],tag+" chapter");
                if(tag.StartsWith("start_")) {
                    starts++;
                    view.Advance(6);
                    Check(view.ShowingMap && view.StoryPending && !view.StoryPanel && run.Row==0,tag+" waits");
                    TapMap(view,view.MapPoint(1,0));
                    Check(view.StoryPending && run.ReplayCode==code,tag+" cannot bypass");
                    TapMap(view,view.StoryPoint(0));
                    Check(run.Council ? !view.ShowingMap : view.StoryPanel,tag+" tap");
                    yield return FinalFrame("Story-"+tag);
                    view.FinishRouteStory();
                    Check(!view.StoryPending && !view.StoryPanel && run.ReplayCode==code,tag+" read");
                    if(!run.Council) continue;
                } else if(tag.StartsWith("end_")) {
                    Check(run.ReadOutcome()?.ending==int.Parse(tag.Split('_')[2]),tag+" outcome");
                    Check(!view.StoryPanel && view.ChapterDefeat==null,tag+" no defeat");
                    if(tag.EndsWith("_fallen")) Check(run.ReadOutcome().survived==false,tag+" lost ally");
                    if(view.FinalRoomReport) {
                        view.Advance(1);
                        Check(view.FinalRoomReport && !view.FinalTransition,tag+" wait before final");
                    }
                    yield return FinalFrame("Story-"+tag);
                    results++;
                    // Let the same boss attack without playing cards. Some routes
                    // end in withdrawal or a successful defence instead of defeat.
                    int last=code.LastIndexOf('R');
                    JumpToStory(view,code.Substring(0,last+3));
                    for(int i=0;i<30 && view.Game.State==Phase.Command;i++) {
                        Check(!view.StoryPanel && view.ChapterDefeat==null,tag+" silent turn");
                        view.Game.EndRound();
                    }
                    if(view.Game.State==Phase.Overrun) {
                        Check(!string.IsNullOrEmpty(view.ChapterDefeat),tag+" defeat");
                        losses++;
                        yield return FinalFrame("Story-loss-"+tag);
                    }
                    continue;
                } else {
                    Check(run.AwaitingDecision,tag+" decision");
                    yield return FinalFrame("Story-"+tag);
                }
                for(int n=1;n<=4;n++) {
                    JumpToStory(view,code);
                    if(view.Run.Council) TapMap(view,view.StoryPoint(0));
                    if(!view.Run.Decide(n)) continue;
                    Check(view.Game==null && !view.Run.AwaitingDecision && !string.IsNullOrEmpty(view.OrderReply),tag+" reply");
                    yield return FinalFrame("Story-"+tag+"-"+n);
                    replies++;
                    view.ContinueRoute();
                    Check(!view.StoryPanel && (!view.StoryPending || view.Run.Act!=run.Act),tag+" no automatic story");
                }
            }
            Check(starts==12 && replies>=33 && results>=35 && losses>=33,"Chapter story coverage");
            Debug.Log($"PASS chapter stories: {starts} manual openings, {replies} replies, {results} endings, {losses} defeats");
            view.PreviewClock=false;
        }

        IEnumerator CheckMarchMap(Jieting view,string fixtures)
        {
            view.PreviewClock=true;
            foreach(string chapter in new[]{"Wujiang","Yongwang","Yiling"}) {
                string code=File.ReadAllLines(Path.Combine(fixtures,chapter+".txt"))[0].Split(' ')[1];
                // SC73-94 reaches Yongwang in act two, after 17 rooms.
                int preceding=chapter=="Yongwang" ? 17 : 0;
                var stops=chapter=="Wujiang"?new[]{0,4,10,14}:chapter=="Yongwang"?new[]{0,4,9}:new[]{0};
                foreach(int row in stops) {
                    int pos=-1;
                    for(int i=0;i<=preceding+row;i++) pos=code.IndexOf('R',pos+1);
                    string before=code.Substring(0,pos);
                    JumpToStory(view,before);
                    view.Advance(6);
                    Check(view.ShowingMap && view.StoryPending && !view.StoryPanel && view.Run.Row==row,"Wait for "+chapter+row);
                    int col=code[pos+1]-'0';
                    TapMap(view,view.MapPoint(row+1,col));
                    Check(view.Run.ReplayCode==before && !view.StoryPanel,"Cannot bypass story");
                    yield return new WaitForEndOfFrame();
                    Save("March"+chapter+row);
                    TapMap(view,view.StoryPoint(row));
                    Check(view.StoryPanel && view.Run.ReplayCode==before,"Story tap");
                    yield return new WaitForEndOfFrame();
                    Save("MarchPage"+chapter+row);
                    view.FinishRouteStory();
                    Check(!view.StoryPending && !view.StoryPanel && view.Run.ReplayCode==before,"Read without consuming a step");
                    yield return new WaitForEndOfFrame();
                    Save("MarchReady"+chapter+row);
                    TapMap(view,view.MapPoint(row+1,col));
                    Check(view.Run.Row==row+1 && view.Run.ReplayCode==code.Substring(0,pos+3),"Same route and replay");
                }
            }
            view.PreviewActIntros=true;
            view.StartCampaign(71,"SC72");
            view.Advance(6);
            Check(!view.ShowingActIntro && view.StoryPending && !view.StoryPanel,"No timed entry");
            view.PreviewActIntros=false;
            yield return CheckChangpingStory(view,fixtures);
            Debug.Log("PASS march map: nine manual story stops, routing and replay");
        }

        IEnumerator CheckChangpingStory(Jieting view,string fixtures)
        {
            view.PreviewActIntros=true;
            view.StartCampaign(Jieting.FirstWorld());
            string start=view.Run.ReplayCode;
            view.EndActIntro();
            view.PreviewActIntros=false;
            view.Advance(6);
            Check(view.Run.Changping && view.StoryPending && !view.StoryPanel,"Skip intro waits for Bai Qi");
            var first=view.MapPoint(1,2);
            TapMap(view,first);
            Check(view.StoryPending && view.Run.ReplayCode==start,"No bypassing the opening");
            yield return new WaitForEndOfFrame();
            Save("ChangpingScroll");
            view.PreviewFirstMarch();
            yield return new WaitForEndOfFrame();
            Save("ChangpingGuide");
            TapMap(view,view.StoryPoint(0));
            Check(view.StoryPanel,"Open Bai Qi on tap");
            yield return new WaitForEndOfFrame();
            Save("ChangpingIntro");
            view.FinishRouteStory();
            Check(!view.StoryPending && !view.StoryPanel && view.Run.ReplayCode==start,"Reading preserves seed and actions");
            yield return new WaitForEndOfFrame();
            Save("ChangpingGuideReady");
            TapMap(view,first);
            Check(view.Run.ReplayCode==start+"R2X" && view.Game.State==Phase.Command,"Route after briefing");
            for(int turn=0;turn<30 && view.Game.State==Phase.Command;turn++) {
                Check(!view.StoryPanel && view.ChangpingDefeat==null && view.ChangpingVictory==null,"No battle dialogue");
                view.Game.EndRound();
            }
            Check(view.ChangpingDefeat!=null && view.Game.State==Phase.Overrun,"Farewell on defeat");
            yield return new WaitForEndOfFrame();
            Save("ChangpingDefeat");

            var relics=File.ReadAllLines(Path.Combine(fixtures,"RelicsSC94.txt"));
            string cut=System.Array.Find(relics,s=>s.StartsWith("cut ")).Split(' ')[1];
            JumpToStory(view,cut);
            Check(view.Run.HasThirdOrder && view.Run.AwaitingDecision,"Three proposals");
            yield return new WaitForEndOfFrame();
            Save("ChangpingCouncil");
            for(int i=1;i<=3;i++) {
                JumpToStory(view,cut+"H"+i+"X");
                Check(!view.Run.AwaitingDecision && view.Game==null && view.Run.CutSupply==(i==3) &&
                    view.Run.StratagemAccepted==(i==1),"Council result in same room");
                yield return new WaitForEndOfFrame();
                Save("ChangpingOrder"+i);
                view.ContinueRoute();
                Check(view.ShowingMap && !view.StoryPending && !view.StoryPanel,"No automatic dialogue after order");
                TapMap(view,view.MapPoint(view.Run.Map.BossRow,0));
                Check(view.Game.State==Phase.Command && view.Game.Boss.Name==(i==1?"赵括":"廉颇") &&
                    view.ChangpingVictory==null && view.ChangpingDefeat==null,"Boss starts directly");
            }
            string camps=System.Array.Find(relics,s=>s.StartsWith("camps ")).Split(' ')[1];
            string Reward(string code) => code.Substring(0,code.LastIndexOf("C1X",System.StringComparison.Ordinal));
            foreach(string code in new[]{Reward(PaperStrategyRun()),Reward(StrongholdRun()),camps}) {
                JumpToStory(view,code);
                int end=view.Run.ReadOutcome().ending;
                Check(view.ChangpingVictory!=null && view.ChangpingDefeat==null &&
                    view.ChangpingVictory.Contains(end==0?"赵括":end==1?"廉颇":"三营"),"Victory matches chronicle");
                yield return new WaitForEndOfFrame();
                Save("ChangpingEnding"+end);
            }
            Debug.Log("PASS Changping opening, defeat, orders and three endings");
        }

        IEnumerator CheckActIntro(Jieting view)
        {
            view.PreviewClock=view.PreviewActIntros=true;
            view.StartCampaign(28,"SC46");
            Check(view.ShowingActIntro && view.Run.Xiangfan,"Xiangfan first act");
            string before=view.Run.ReplayCode;
            view.Advance(1);
            yield return new WaitForEndOfFrame();
            Save("IntroTitle");
            float boss=view.MapPoint(view.Run.Map.BossRow,0).y;
            view.Advance(1.5f);
            yield return new WaitForEndOfFrame();
            Save("IntroPan");
            Check(view.MapPoint(view.Run.Map.BossRow,0).y<boss,"Camera descends");
            view.Advance(1.15f);
            yield return new WaitForEndOfFrame();
            Save("IntroCamp");
            var p=view.MapPoint(1,0);
            view.MapInput(EventType.MouseDown,p);
            view.MapInput(EventType.MouseUp,p);
            Check(view.ShowingActIntro && view.Run.ReplayCode==before,"No input during pan");
            view.Advance(.4f);
            Check(!view.ShowingActIntro && view.MapPoint(1,0)==p,"Camp handoff");
            yield return new WaitForEndOfFrame();
            Save("IntroReady");

            string story=StoryRun();
            Check(view.LoadCode(story),"Load three-act replay");
            int seen=0;
            for(int i=0;i<20000 && view.Replaying;i++) {
                if(view.ShowingActIntro) {
                    Check(view.Run.Act==++seen && view.Run.Row==0,"One intro per act");
                    string code=view.Run.ReplayCode;
                    view.Advance(1);
                    yield return new WaitForEndOfFrame();
                    Save("IntroAct"+seen);
                    Check(view.Run.ReplayCode==code,"Playback waits for title");
                    view.EndActIntro();
                    if(view.Run.Jieting) Check(view.Run.AwaitingDecision,"Council still required");
                }
                view.Advance(.5f);
            }
            Check(seen==3 && !view.Replaying && view.Run.ReplayCode==story,"All acts and identical replay");
            view.PreviewActIntros=false;
            Debug.Log("PASS act intros, camp, council, skip and replay");
        }

        IEnumerator CheckCamp(Jieting view)
        {
            const string camp="SC44-55-R0XP01P2XP0XE0XP42P2XP0XE0XP2XP0XP1XE0XP42P1XP0XE0XP11P32C1XR0X";
            JumpToStory(view,camp);
            Check(view.Run.AwaitingCamp && view.Run.Health==15 && view.Run.Deck.Count==11,"Reach camp wounded");
            yield return new WaitForEndOfFrame();
            Save("CampChoices");
            view.CheckOptionsReturn("返回营地");
            view.OpenTraining();
            view.ConfirmTraining();
            view.SelectTrainingCard(10);
            Check(view.Run.ReplayCode==camp,"Preview without spending the visit");
            yield return new WaitForEndOfFrame();
            Save("CampTraining");
            view.CheckOptionsReturn("返回训练");
            view.ConfirmTraining();
            Check(view.Run.ReplayCode==camp+"T10" && view.Run.Deck.Count==10 && !view.Run.Rest(),"Remove a reward once");
            yield return new WaitForEndOfFrame();
            Save("CampRemoved");
            JumpToStory(view,camp+"T10C0XR0X");
            Check(view.Game.Health==15 && view.Game.Hand.Count+view.Game.Deck.Count==10,"Replay training");
            JumpToStory(view,camp+"S0X");
            yield return new WaitForEndOfFrame();
            Save("CampRest");
            view.ContinueRoute();
            view.EnterRoom(0);
            Check(view.Game.Health==19 && view.Run.Deck.Count==11,"Carry recovered health to next battle");
            Debug.Log("PASS camp choices, training, rest and replay");
        }

        IEnumerator CheckBowPower(Jieting view)
        {
            view.PreviewClock=true;
            const string wind="SC92-653-GAXR0XP01P10P10C1XR1XK0XP00P02P12C2XR1XP02P20E0XP00C2XR2X";
            JumpToStory(view,wind);
            Check(view.Game.Hand[0]==Card.StringWind,"StringWind hand");
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("StringWindHand");
            JumpToStory(view,wind+"P0XP1XP20");
            Check(view.Game.StringWindActive && view.Game.Distance==3 && view.Game.BowPower==0,"StringWind shot");
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("StringWindActive");
            JumpToStory(view,"SC56-6-GAXR0XP3XP00C2XR0XE0X");
            view.Issue(3);
            view.Advance(.36f);
            Check(view.Game.BowPower==3 && view.Field.HeroPose==1,"Nocked arrow");
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("PowerNock");
            JumpToStory(view,"SC56-169-GAXR0XP3XP03P13C4XR0XE0X");
            view.Issue(3);
            view.Advance(.36f);
            Check(view.Game.BowPower==6 && view.Field.HeroPose==2 && view.Game.ArrowDamage(Card.BowStrike)==90,"Moon bow");
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("PowerMoon");
            const string full="SC56-271-GAXR0XP00P12P0XE0XP02P12C3XR0XP00P10P0XE0XP4XP2XE0XP1XE0XP2XP13C0XR0XS0XC0XR0XP00C0XR0XC0XR0XB6XC0XR0XP00P12P0XE0XP4XP1XE0XP2XP02C0XR0XP03P13P0XE0XP03P23C2XR0XP00P11P0XE0XP4XP3XE0XP4X";
            JumpToStory(view,full);
            var g=view.Game;
            Enemy victim=g.FrontTarget;
            Check(g.BowPower==10 && g.AtFullTension && g.Hand[1]==Card.CloudPiercer &&
                g.PreviewAttack(Card.CloudPiercer,victim)==230,"Full cloud shot");
            view.Advance(.45f);
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("PowerFull");
            view.Issue(1);
            view.Target(victim);
            view.Advance(.39f);
            Check(view.Field.ChargedShot && g.BowPower==10,"Hold through windup");
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("PowerDraw");
            view.Advance(.32f);
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("PowerFlight");
            view.Advance(.17f);
            Check(g.BowPower==0 && !victim.Alive && g.Grain==0,"Power spent at contact");
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("PowerHit");
            FinishMarch(view);
            JumpToStory(view,full+"P11");
            Check(view.Game.BowPower==0 && !view.Game.Enemies[1].Alive,"Full shot replay");
            Debug.Log("PASS GAX bow power 3/6/10, CloudPiercer 230, contact and replay");
            if(Application.platform==RuntimePlatform.WebGLPlayer) {
                JumpToStory(view,full);
                view.Advance(.45f);
            }
        }

        IEnumerator CheckArcherFlow(Jieting view)
        {
            view.PreviewClock=true;
            const string path="SC53-6-G9XR0XP3XP00C1XR0XE0X";
            JumpToStory(view,path);
            view.Issue(3);
            Check(view.Inspecting && view.VisiblePile.Count==3 && view.Run.ReplayCode==path,"Scout reveals three");
            view.CloseDialog();
            Check(view.Inspecting,"Revealed cards cannot be cancelled");
            view.ToggleArcherChoice(0);
            view.ConfirmArcherChoice();
            Check(view.Inspecting,"Scout needs two choices");
            view.ToggleArcherChoice(2);
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("ArcherFlowPath");
            view.ConfirmArcherChoice();
            Check(!view.Inspecting && view.Run.ReplayCode==path+"V30005" && view.Game.Grain==2 &&
                view.Game.Hand.Count==6 && view.Game.Hand[5]==Card.Conceal,"Scout takes first and third");
            JumpToStory(view,path+"V30005");
            Check(!view.Inspecting && view.Game.Hand[5]==Card.Conceal,"Scout replay");

            const string move="SC53-118-G9XR0XP3XP03P13C1XR0XE0X";
            JumpToStory(view,move);
            view.Issue(2);
            view.ToggleArcherChoice(1);
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("ArcherFlowMove");
            view.ConfirmArcherChoice();
            Check(view.Game.Distance==1 && view.Game.Hand.Count==6 && view.Run.ReplayCode==move+"V20001","Advance and draw");
            JumpToStory(view,move+"V20000");
            Check(view.Game.Distance==5 && view.Game.Hand.Count==6,"Retreat and draw");
            JumpToStory(view,"SC53-24-G9XR0XP3XP00P10E0XP03P03P03E0XP1XP03P13E0XP13C1XR0XE0X");
            view.Issue(3);
            view.ToggleArcherChoice(0);
            view.ConfirmArcherChoice();
            Check(view.Game.Hand.Count==5 && view.Game.Exhausted.Contains(Card.LightPack),"Light pack discard and draw");
            JumpToStory(view,"SC53-0-G9XR0XP3XP00P10E0XP03P03P23E0XP1XP03P13E0XP3XP13C2XR0XE0X");
            view.Issue(0);
            Check(view.VisiblePile.Count==5,"Quick step includes drawn card");
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("ArcherFlowStep");
            view.ToggleArcherChoice(4);
            view.ConfirmArcherChoice();
            Check(view.Game.Hand.Count==4 && view.Game.Distance==5,"Discard new draw");
            JumpToStory(view,"SC53-164-G9XR0XP3XP03P13C4XR0XE0X");
            view.Issue(4);
            view.ToggleArcherChoice(0);
            view.ToggleArcherChoice(1);
            view.ToggleArcherChoice(3);
            yield return new WaitForEndOfFrame();
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("ArcherFlowHold");
            view.ConfirmArcherChoice();
            Check(view.Game.Distance==4 && view.Game.Hand.Count==4 && view.Run.ReplayCode.EndsWith("V40011"),"Exchange three");
            JumpToStory(view,"SC53-1-G9XR0XP3XP00P11C1XR0XE0XP4X");
            Check(view.Game.Hand.Count==5 && view.Game.Distance==3 && view.Game.Grain==2,"DoubleBack");
            JumpToStory(view,"SC53-14-G9XR0XP3XP00P11C2XR0XE0XP10");
            Check(view.Game.Hand.Count==5 && view.Game.Distance==3 && view.Game.Grain==2 && view.Game.Center.Health==1,"TrialShot");
            JumpToStory(view,"SC53-16-G9XR0XP3XP00P11E0XP4XP12C3XR0XE0XP4X");
            Check(view.Game.Hand.Count==5 && view.Game.Distance==3 && view.Game.Grain==3,"Bide");
            JumpToStory(view,"SC53-94-G9XR0XP3XP00P11C3XR0XE0XP1X");
            Check(view.Game.Hand.Count==5 && view.Game.Distance==4 && view.Game.Grain==3,"Tumble");
            JumpToStory(view,"SC53-108-G9XR0XP3XP00C4XR0XE0XP10P12P12P1X");
            Check(view.Game.Hand.Count==3 && view.Game.Distance==3 && view.Game.Grain==0,"Hare");
            JumpToStory(view,"SC53-135-G9XR0XP3XP00P10E0XP03P03P13E0XP0XP13P23E0XP03C3XR0XE0XP2X");
            Check(view.Game.Hand.Count==4 && view.Game.Distance==3 && view.Game.Grain==2 && view.Game.MeteorDrawsLeft==3,"Meteor");
            JumpToStory(view,"SC53-144-G9XR0XP3XP00P10E0XP4XP03P03E0XP23P23C1XR0XE0XP2X");
            Check(view.Game.Hand.Count==4 && view.Game.Distance==3 && view.Game.Grain==1 && view.Game.FlowActive,"Flow");
            JumpToStory(view,"SC53-159-G9XR0XP3XP00P11E0XP12P12P12C4XR0XE0XP1X");
            Check(view.Game.Hand.Count==4 && view.Game.Distance==3 && view.Game.Grain==1 && view.Game.PerfectAimActive,"PerfectAim");
            JumpToStory(view,"SC53-424-G9XR0XP3XP00P10E0XP4XP03P03E0XP03P03C4XR0XE0XP3X");
            Check(view.Game.Hand.Count==6 && view.Game.Distance==3 && view.Game.Grain==2,"FillQuiver");
            Debug.Log("PASS G9X 14 archer cards, five selections, both directions and replay");
            if(Application.platform==RuntimePlatform.WebGLPlayer) {
                JumpToStory(view,path);
                view.Issue(3);
                view.ToggleArcherChoice(0);
                view.ToggleArcherChoice(2);
            }
        }

        IEnumerator CheckArcherManeuvers(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,"SC53-939-G8XR0XP3XP00P12C1XR0XE0X");
            var g=view.Game;
            Check(g.Hand[4]==Card.Barrage && g.Distance==3 && g.Grain==3,"Barrage ready");
            yield return new WaitForEndOfFrame();
            Save("BarrageReady");
            view.Issue(4);
            Check(g.Pending==Card.Barrage && !view.Targeting && g.ArrowsLeft==3,"Barrage needs no target");
            view.Advance((Battlefield.Contact+.06f)/view.Field.ActionSpeed);
            Check(g.Distance==2 && g.ArrowsLeft==2 && view.Field.Moving,"First contact");
            view.Advance((Battlefield.BladeInterval-.20f)/view.Field.ActionSpeed);
            yield return new WaitForEndOfFrame();
            Save("BarrageFlight");
            FinishMarch(view);
            Check(!g.Pending.HasValue && g.Distance==0 && g.Grain==0 && g.Boss.Health==9 &&
                !g.Enemies[0].Alive && !g.Enemies[2].Alive && g.Enemies[1].Health==3,"Barrage switched targets");
            view.Advance(.7f);
            yield return new WaitForEndOfFrame();
            Save("BarrageHit");
            JumpToStory(view,"SC53-94-G8XR0XP3XP00P11C2XR0XE0X");
            g=view.Game;
            view.Issue(1);
            view.Issue(1);
            view.Target(g.FrontTarget);
            FinishMarch(view);
            Check(g.RoamDrawsLeft==2 && g.Hand.Count==4 && g.Distance==2,"Roam draws on spend");
            yield return new WaitForEndOfFrame();
            Save("ArcherRoam");
            JumpToStory(view,"SC53-92-G8XH2XC0XR0XP3XP00P10E0XP3XP03P03E0XP4XP03P23C1XR0XE0X");
            view.Issue(2);
            view.Advance(Battlefield.Contact-.12f);
            yield return new WaitForEndOfFrame();
            Save("ArcherHunt");
            FinishMarch(view);
            Check(view.Game.Distance==7,"Hunt gains two per kill");
            Debug.Log("PASS G8X barrage, roam, hunt");
        }

        IEnumerator CheckFieryAssault(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,"SC53-7-G7XR0XP3XP00P11E0XP12P12P12");
            Check(view.Run.CardRewards[1]==Card.FieryAssault,"Fiery Assault reward");
            yield return new WaitForEndOfFrame();
            Save("FieryAssaultReward");
            JumpToStory(view,"SC53-21-G7XR0XP3XP00P11C0XR0X");
            Check(view.Run.Shopping,"G7X quartermaster");
            yield return new WaitForEndOfFrame();
            Save("FieryAssaultShop");
            JumpToStory(view,"SC53-24-G7XR0XP3XP00P10E0XP03P03P03E0XP1XP03P13E0XP13C3XR0XE0X");
            var g=view.Game;
            Check(g.Hand[3]==Card.FieryAssault && g.Distance==3 && g.Grain==3,"Fiery Assault in hand");
            yield return new WaitForEndOfFrame();
            Save("FieryAssaultReady");
            view.Issue(3);
            view.Advance(1.5f);
            Check(g.FieryAssaultActive && g.Grain==1 && g.Exhausted.Contains(Card.FieryAssault),"Activate Fiery Assault");
            view.Issue(0);
            view.Target(g.FrontTarget);
            FinishMarch(view);
            Check(g.Distance==2 && g.FieryAssaultBonus==1 && g.PreviewAttack(Card.BowStrike,g.FrontTarget)==2,"Fire bonus after contact");
            yield return new WaitForEndOfFrame();
            Save("FieryAssaultHit");
            Debug.Log("PASS G7X Fiery Assault reward, shop, activation and damage");
        }

        // Inject all five cards together for the isolated effects preview.
        IEnumerator CheckArcherTian(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,"SC53-1227-G6XR0XP3XP00P11E0XP02P02P02C3XR0XP3XP03P13C4XR0XP3XP03P13E0XE0XK0XP23P13P03C2XR0XP3XP03P13E0XP13P13C1XR0XP3XP00P13E0XP30P1XP00E0XP23P03P03E0XP33C0XR0XS0XC0XR0XP00P10P1XP0XE0XP43P0XP13E0XP23C3XR0XK1XP03P13C0XR0XP03P13P1XP0XE0XE0XP03P13P0XE0XE0XP1XP33C0XR0XK1XP03P13P1XP0XE0XP4XP03P03E0XP4XP13C1XR0XS0XC0XR0XC0XR0XC0XR0XK1XP00C1XR0XS0XC0XR0XH2XC0XR0XP00P10P1XP0XE0X");
            var g=view.Game;
            g.Hand.Clear();
            g.Hand.AddRange(new[]{Card.FlyingGeneral,Card.MasterArcher,Card.LightningRide,Card.Unerring,Card.HalberdShot});
            Check(g.BossProtected && g.Distance==4 && g.Boss.Health==62,"Protected Tian preview target");
            yield return new WaitForEndOfFrame();
            Save("ArcherTianReady");
            view.Issue(4);
            Check(view.Targeting && g.PreviewAttack(Card.HalberdShot,g.Boss)==24,"Halberd targeting");
            yield return new WaitForEndOfFrame();
            Save("ArcherTianAim");
            view.Target(g.Boss);
            view.Advance(Battlefield.Contact-.12f);
            Check(g.Pending==Card.HalberdShot && g.Distance==4 && g.Grain==0,"Halberd in flight");
            yield return new WaitForEndOfFrame();
            Save("ArcherTianFlight");
            view.Advance(.30f);
            Check(g.Boss.Health==38 && g.Distance==0 && g.Exhausted.Contains(Card.HalberdShot) && g.Center.Alive,"Halberd impact");
            yield return new WaitForEndOfFrame();
            Save("ArcherTianHit");
            FinishMarch(view);

            JumpToStory(view,"SC53-1-G6XR0X");
            g=view.Game;
            g.Hand.Clear();
            for(int i=0;i<8;i++) {
                g.Hand.Add(Card.Supply);
                Check(g.Play(0),"Tian preview supply");
            }
            foreach(var buff in new[]{Card.FlyingGeneral,Card.MasterArcher,Card.LightningRide,Card.Unerring}) {
                g.Hand.Add(buff);
                view.Issue(0);
                view.Advance(1.5f);
                Check(g.Exhausted.Contains(buff),"Activate "+buff);
            }
            g.Hand.AddRange(new[]{Card.DoubleShot,Card.HighVolley,Card.LongShot,Card.Snipe,Card.HalberdShot});
            Check(g.KeepAttackDistance && g.MasterArcherActive && g.LightningRideActive && g.UnerringActive,"All Tian buffs");
            yield return new WaitForEndOfFrame();
            Save("ArcherTianActive");
            Debug.Log("PASS archer Tian effects and protected commander hit for 24");
        }

        IEnumerator CheckRangePlus(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,"SC53-623-G6XR0XP3XP00P11C0XR0XP3XP00P11C1XR0XP3XP00C1XR0XS0XC0XR0XS0XC0XR0XC0XR0XC0XR0XC0XR0XC0XR0XP4XP3XE0XP2XP4XP00P10E0XP03P23C1XR0XP3XP00P13E0XP4XP3XE0XP0XP03P03P13C4XR0XP3XP00P11E0XP4XP1XP2XE0XP4XP3XP02C0XR0XP4XP3XE0XP0XP2XP2XE0XP1XP1XP1XP03C4XR0XP4XP3XE0XP0XP23C1XR0XS0XC0XR0XH1XC0XR0XP3XP00P10E0XP3XP1XE0X");
            var g=view.Game;
            Check(g.Distance==3 && g.Boss.Health==38 && g.Hand[1]==Card.DoubleShot,"Close combo opening");
            yield return new WaitForEndOfFrame();
            Save("RangePlusReady");
            view.Issue(0);
            view.Target(g.Boss);
            FinishMarch(view);
            view.Issue(0);
            view.Target(g.Boss);
            view.Advance((Battlefield.Contact+.08f)/view.Field.ActionSpeed);
            Check(g.Pending==Card.DoubleShot && g.Boss.Health==33 && g.Distance==1,"First arrow");
            view.Advance((Battlefield.BladeInterval-.20f)/view.Field.ActionSpeed);
            yield return new WaitForEndOfFrame();
            Save("RangePlusArrow");
            FinishMarch(view);
            Check(g.Boss.Health==31 && g.Distance==0 && g.Grain==1 && g.Hand[2]==Card.LastShot,"Last shot unlocked");
            yield return new WaitForEndOfFrame();
            Save("RangePlusZero");
            view.Issue(2);
            view.Target(g.Boss);
            FinishMarch(view);
            Check(g.Boss.Health==24 && g.Distance==3 && g.Grain==0,"Three cards, fourteen damage");
            yield return new WaitForEndOfFrame();
            Save("RangePlusFinish");
            JumpToStory(view,"SC53-1003-G6XR0XP3XP00P11E0XP02P02P02C2XR0XC0XR0XP3XP00P12C1XR0XC0XR0XS0XC0XR0XP3XP00P13E0XP2XP3XE0X");
            g=view.Game;
            view.Issue(1);
            view.Advance(Battlefield.Contact-.16f);
            Check(g.Pending==Card.HighVolley && g.Distance==3,"High volley flight");
            yield return new WaitForEndOfFrame();
            Save("RangePlusVolley");
            FinishMarch(view);
            Check(g.Distance==0 && g.Boss.Health==4 && !g.Center.Alive,"Volley hits before reset");
            JumpToStory(view,"SC53-1191-G6XR0XP4XP3XE0XP10P10P13E0XP13P13P13E0XP13P13C3XR0XP3XP00C2XR0XC0XR0XC0XR0XP3XP00P13E0XP4XP10P03P13P0XE0XP03P03P03E0XP03P03C2XR0XP50P03P13E0XP40P03P23E0XP03P03P0XE0XP13P13P13E0XP43C1XR0X");
            Check(view.Game.Hand.Count==6 && view.Game.Treasures.Contains(Treasure.Quiver),"Opening quiver");
            view.SwitchTab(Jieting.Tab.Treasures);
            yield return new WaitForEndOfFrame();
            Save("RangePlusGear");
            JumpToStory(view,"SC53-305-G6XR0XP3XP00P11C3XR0X");
            Check(view.Run.Shopping && view.Run.Stock[0].Equipment==Treasure.Quiver,"Archer shop");
            yield return new WaitForEndOfFrame();
            Save("RangePlusShop");
            Debug.Log("PASS G6X double shot, last shot, volley, archer gear and shop");
        }

        IEnumerator CheckArcherTactics(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,"SC53-1-G5XR0XP3XP00P11C1XR0XP3XP00P13E0XP4XP03P03E0XP3XP13C4XR0XP3XP00P11E0XP4XP40P10E0XP00P32C0XR0XP3XP00P11C0XR0XP3XP00C1XR0XP3XP00P11C0XR0XP3XP00P12C2XR0XP3XP00P11E0X");
            var g=view.Game;
            Check(g.Distance==2 && g.Hand[2]==Card.ChaseWind && g.Blocked(4)!=null,"Start at close range");
            yield return new WaitForEndOfFrame();
            Save("ArcherTacticsReady");
            view.Issue(2);
            view.Issue(1);
            Check(g.Distance==4 && g.WindDrawsLeft==2 && g.Hand.Count==5 && g.Hand[4]==Card.PartingShot,
                "Quick Retreat draws a card plus Chase Wind");
            view.Advance(1f);
            yield return new WaitForEndOfFrame();
            Save("ArcherTacticsRetreat");
            view.Issue(4);
            var target=g.FrontTarget;
            view.Target(target);
            view.Advance(Battlefield.Contact-.08f);
            Check(g.Pending==Card.PartingShot && g.Distance==4 && g.Hand.Count==4 && view.Field.Shooting,"Wait for arrow");
            view.Advance(.27f);
            Check(g.Distance==5 && target.Health==1 && g.Grain==0 && g.WindDrawsLeft==1 && g.Hand.Count==5,"Second wind draw");
            yield return new WaitForEndOfFrame();
            Save("ArcherTacticsParting");
            FinishMarch(view);
            JumpToStory(view,"SC53-4-G5XR0XP3XP00P11C2XR0XP00E0X");
            g=view.Game;
            Check(g.Hand[0]==Card.CloseShot && g.PreviewAttack(Card.CloseShot,g.FrontTarget)==5,"Close range bonus");
            yield return new WaitForEndOfFrame();
            Save("ArcherTacticsClose");
            JumpToStory(view,"SC53-16-G5XR0XP3XP00P11E0XP4XP12C2XR0XE0X");
            g=view.Game;
            Check(g.Hand[4]==Card.LongShot && g.PreviewAttack(Card.LongShot,g.Center)==6,"Long shot preview");
            yield return new WaitForEndOfFrame();
            Save("ArcherTacticsLong");
            view.Issue(4);
            view.Target(g.Center);
            FinishMarch(view);
            Check(!g.Center.Alive && g.Distance==0 && g.Grain==1,"Spend three distance after impact");
            Debug.Log("PASS archer tactics, range, retreat, draw chain, close shot and long shot");
        }

        IEnumerator CheckSnipe(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,"SC53-78-G4XR0XP3XP00P12C1XR0XE0X");
            var g=view.Game;
            Check(g.Hand[2]==Card.Snipe && g.BossProtected && g.Distance==3 && g.Grain==3,"Snipe ready");
            yield return new WaitForEndOfFrame();
            Save("SnipeReady");
            view.Issue(2);
            Check(view.Targeting && g.PreviewAttack(Card.Snipe,g.Boss)==6,"Aim past the center");
            yield return new WaitForEndOfFrame();
            Save("SnipeAim");
            view.Target(g.Boss);
            view.Advance(Battlefield.Contact-.12f);
            Check(g.Pending==Card.Snipe && g.Boss.Health==12 && g.Grain==0 && g.Distance==3,"Snipe in flight");
            yield return new WaitForEndOfFrame();
            Save("SnipeFlight");
            view.Advance(.31f);
            Check(g.Center.Health==3 && g.Boss.Health==6 && g.Distance==4 && g.Discard.Contains(Card.Snipe),"Snipe impact");
            yield return new WaitForEndOfFrame();
            Save("SnipeHit");
            FinishMarch(view);
            Debug.Log("PASS Snipe selection, protected target, grain, impact and distance");
        }

        IEnumerator CheckMountedArchery(Jieting view)
        {
            view.PreviewClock=true;
            string victory=Resources.Load<TextAsset>("Jieting/StoryMountedArchery").text.Trim();
            JumpToStory(view,victory);
            Check(view.Run.EarnsMountedArchery && view.Run.CardRewards.Count==4,"Li Mu grants Mounted Archery separately");
            yield return new WaitForEndOfFrame();
            Save("MountedArcheryReward");
            JumpToStory(view,victory+"C4XR0XP4XP3XE0XP0XP23C0XR0XP3XP00P11C0XR0XP3XP03P13E0X");
            var g=view.Game;
            Check(g.Hand[2]==Card.MountedArchery && g.Distance==2 && !g.MountedArcheryActive,"Draw Mounted Archery");
            yield return new WaitForEndOfFrame();
            Save("MountedArcheryReady");
            view.Issue(2);
            Check(g.MountedArcheryActive && g.Grain==1 && g.Distance==2 && g.Exhausted.Contains(Card.MountedArchery),"Activate without changing current distance");
            view.Advance(1.6f);
            yield return new WaitForEndOfFrame();
            Save("MountedArcheryActive");
            view.EndTurn();
            FinishMarch(view);
            Check(g.Distance==3 && g.Round==3 && g.MountedArcheryActive,"Reset on next turn");
            yield return new WaitForEndOfFrame();
            Save("MountedArcheryReset");
            Debug.Log("PASS Mounted Archery reward, hand, activation and next turn");
        }

        IEnumerator CheckArcher(Jieting view)
        {
            view.PreviewClock=true;
            view.PreviewAllProfessions();
            view.StartCampaign(2,starters:StarterSet.Archer);
            Check(view.LoadCode("2"),"Choose archer");
            yield return new WaitForEndOfFrame();
            Save("ChooseArcher");
            view.ConfirmProfession();
            Check(view.Run.Archer && view.Run.Deck.Count==9,"Archer starters");
            view.EnterRoom(0);
            var g=view.Game;
            Check(g.Distance==3 && g.Hand.Count==5,"Opening distance");
            yield return new WaitForEndOfFrame();
            Save("ArcherOpening");
            view.Issue(g.Hand.IndexOf(Card.Precision));
            Check(g.PrecisionReady && g.Grain==1,"Precision ready");
            yield return new WaitForEndOfFrame();
            Save("ArcherPrecision");
            var target=g.FrontTarget;
            int hp=target.Health;
            view.Issue(g.Hand.IndexOf(Card.BowStrike));
            view.Target(target);
            view.Advance(.42f);
            yield return new WaitForEndOfFrame();
            Save("ArcherDraw");
            view.Advance(.25f);
            Check(g.PrecisionReady && g.Distance==3 && target.Health==hp,"Arrow in flight");
            yield return new WaitForEndOfFrame();
            Save("ArcherFlight");
            view.Advance(.20f);
            Check(target.Health==Mathf.Max(0,hp-45) && !g.PrecisionReady && g.Distance==2,"Arrow impact");
            yield return new WaitForEndOfFrame();
            Save("ArcherHit");
            FinishMarch(view);
            JumpToStory(view,"SC53-1-G1XR0X");
            view.Issue(3);
            Check(view.Game.Distance==4 && view.Game.Grain==2,"Conceal");
            yield return new WaitForEndOfFrame();
            Save("ArcherConceal");
            Debug.Log("PASS archer selection, precision, arrow flight, impact and conceal");
            JumpToStory(view,"SC53-52-G2XR0XP3XP00P10E0XP3XP03P03E0XP13P13C1XR0XE0X");
            g=view.Game;
            Check(g.Hand[2]==Card.ArrowRain && g.BossProtected && g.BonusActive(Card.ArrowRain),"Arrow rain ready");
            yield return new WaitForEndOfFrame();
            Save("ArrowRainReady");
            view.Issue(2);
            view.Advance(Battlefield.Contact-.08f);
            Check(g.Pending==Card.ArrowRain && g.Boss.Health==12 && g.Grain==1,"Volley in flight");
            yield return new WaitForEndOfFrame();
            Save("ArrowRainFlight");
            view.Advance(.19f);
            Check(!g.Center.Alive && !g.Enemies[1].Alive && !g.Enemies[2].Alive && g.Boss.Health==7 &&
                g.Distance==3 && g.Discard.Contains(Card.ArrowRain),"All four hit together");
            yield return new WaitForEndOfFrame();
            Save("ArrowRainHit");
            FinishMarch(view);
            Debug.Log("PASS arrow rain, four targets and protected commander");
        }

        IEnumerator CheckShield(Jieting view)
        {
            view.PreviewClock=true;
            view.PreviewAllProfessions();
            // This shuffle includes the three shield tactics and a first-turn wolf attack.
            view.StartCampaign(20,starters:StarterSet.Shield);
            Check(view.LoadCode("20"),"Choose shield profession");
            yield return new WaitForEndOfFrame();
            Save("ChooseShield");
            view.ConfirmProfession();
            Check(view.Run.Starters==StarterSet.Shield && view.Run.Deck.Count==10,"Shield starters");
            view.EnterRoom(0);
            var g=view.Game;
            yield return new WaitForEndOfFrame();
            Save("ShieldOpening");
            view.Issue(g.Hand.IndexOf(Card.ShieldSummon));
            view.Advance(.35f);
            yield return new WaitForEndOfFrame();
            Check(view.Field.ShieldBearersInPose(1)+view.Field.ShieldBearersInPose(2)==Battlefield.SquadSize,"Shield squad enters with tower shields");
            Save("ShieldEntry");
            view.Advance(1f);
            Check(view.Field.ShieldBearersInPose(0)==Battlefield.SquadSize,"Shield squad forms up");
            view.Issue(g.Hand.IndexOf(Card.ShieldWall));
            Check(g.FormationBonus==3 && g.ShieldGuardValue==60 && g.Riders[0].Shield,"Shield squad and formation");
            yield return new WaitForEndOfFrame();
            Save("ShieldWall");
            view.Issue(g.Hand.IndexOf(Card.ShieldGuard));
            Check(g.Guard==60 && g.Grain==0,"Shield guard");
            view.Advance(.25f);
            yield return new WaitForEndOfFrame();
            Save("ShieldGuard");
            view.EndTurn();
            view.Advance((Battlefield.Contact+.06f)/view.Field.ActionSpeed);
            Check(view.Field.ShieldBearersInPose(4)==Battlefield.SquadSize,"Brace against the first strike");
            yield return new WaitForEndOfFrame();
            Save("ShieldBrace");
            FinishMarch(view);
            Check(g.FormationBonus==0 && g.LastRiderDamage==0 && g.Guard==10 && g.ShieldOpeningGuard==10 &&
                g.Center.Health==30 && !g.OpeningTargets[0].HasValue && !view.Field.Riding,"Shield squad guards instead of attacking");
            view.Advance(.5f);
            yield return new WaitForEndOfFrame();
            Save("ShieldPassive");
            view.Advance(1f);
            yield return new WaitForEndOfFrame();
            Save("ShieldReturn");
            JumpToStory(view,"SC53-1-D1XR0X");
            g=view.Game;
            var target=g.FrontTarget;
            int hp=target.Health;
            view.Issue(0);
            view.Target(target);
            view.Advance(Battlefield.Contact+.04f);
            Check(target.Health==hp-1,"Shield single strike");
            yield return new WaitForEndOfFrame();
            Save("ShieldStrike");
            FinishMarch(view);
            // Each checkpoint earns the card after a real win and draws it in the next battle.
            string[] checkpoints={
                "SC53-16-D2XR0XP4XP00E0XP20P23P0XE0XP0XP23P0XE0XC3XR0XE0XP0X",
                "SC53-4-D2XR0XP4XP03E0XP23P33P0XE0XC1XR0XE0X",
                "SC53-51-D2XR0XP4XP00E0XP00P10P0XE0XP3XP32P1XE0XC2XR0XE0XE0XP4X",
                "SC53-24-D2XR0XP4XP00E0XP20P30P0XE0XP4XP21P0XE0XP02P12P0XE0XC4XR0XE0X",
                "SC53-2-D2XR0XP4XP00E0XP02P32P0XE0XC1XR0XE0X",
                "SC53-91-D2XR0XP4XP00E0XP00P20P0XE0XP3XP00P1XE0XP01P11P0XE0XP0XP10P1XE0XP10P32P0XE0XP2XP02P0XE0XC2XR0XE0XE0XP4X",
                "SC53-57-D5XR0XP4XP1XP00E0XP20P30C2XR0XP4XP3XP1XE0XP0X",
                "SC53-135-D5XR0XP4XP1XP00E0XP00P30C1XR0XP4XP3XP1XE0X",
                "SC53-794-D5XR0XP4XP1XP00E0XP10P30C4XR0XP4XP00E0X",
                "SC53-610-D5XR0XP4XP1XP00E0XP10P20C3XR0XP4XP1XP00E0XP0X",
                "SC53-336-D5XR0XP4XP1XP00E0XP30P30C1XR0XP4XP00E0X",
                "SC53-548-D5XR0XP4XP1XP00E0XP20P30C2XR0XP4XP1XP00E0XP30P0XP23E0XP1XP2XP03E0XP03E0XP4XP23P03E0XP13C0XR0XP4XP1XP00E0XP00"
            };
            for(int i=0;i<checkpoints.Length;i++) {
                JumpToStory(view,checkpoints[i]);
                view.Advance(1.5f);
                g=view.Game;
                var card=i<6 ? Card.ShieldBash+i : Card.HiddenBlade+(i-6);
                int index=g.Hand.IndexOf(card);
                Check(index>=0 && g.Blocked(index)==null,"Playable "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Ready");
                int previous=g.Grain, cost=g.Cost(card);
                view.Issue(index);
                if(Battle.NeedsTarget(card)) view.Target(g.FrontTarget);
                if(card==Card.ShieldAdvance) {
                    view.Advance(.43f);
                    yield return new WaitForEndOfFrame();
                    Save("ShieldAdvanceRun");
                    view.Advance(Battlefield.Contact+.04f-.43f);
                    Check(view.Field.ShieldBearersInPose(3)>=Battlefield.SquadSize,"Tower shield shove");
                } else view.Advance(Battle.IsAttack(card) ? Battlefield.Contact+.04f : .31f);
                Check(!g.Pending.HasValue && g.Grain==previous-cost && (Battle.Cards[(int)card].Exhaust ?
                    g.Exhausted.Contains(card) : g.Discard.Contains(card)),"Resolve "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Played");
                if(card==Card.ShieldAdvance) {
                    view.Advance(.58f);
                    yield return new WaitForEndOfFrame();
                    Save("ShieldAdvanceReturn");
                    FinishMarch(view);
                    Check(view.Field.ShieldBearersInPose(0)==g.ShieldCount*Battlefield.SquadSize,"Tower shields return to guard");
                }
                if(card==Card.Bulwark) {
                    view.Advance(1.5f);
                    view.EndTurn();
                    FinishMarch(view);
                    Check(g.ShieldCount==1 && g.Guard==3 && g.LastRiderDamage==0,"Bulwark guard");
                    view.Advance(.5f);
                    yield return new WaitForEndOfFrame();
                    Save("BulwarkGuard");
                }
            }
            JumpToStory(view,"SC53-280-D5XR0XP4XP1XP00E0XP10P30C3XR0XP4XP1XP03E0XP23P0XP23E0XP1XP1XP03E0XP03P13P13E0XP13P13P13");
            view.Advance(2f);
            Check(view.Run.EarnedBulwark && view.Run.CardRewards.Count==4,"First elite reward");
            yield return new WaitForEndOfFrame();
            Save("BulwarkReward");
            JumpToStory(view,"SC53-3-D2XR0XP4XP00E0XP30P33P0XE0XP4XP13P0XE0XC2XR0X");
            Check(view.Run.Shopping,"Shield stock");
            yield return new WaitForEndOfFrame();
            Save("ShieldShop");
            const string mountain="SC53-24-D3XR0XP4XP00E0XP20P30P0XE0XP4XP21P0XE0XP02P12P0XE0XC2XR0XE0X";
            JumpToStory(view,mountain);
            g=view.Game;
            Check(g.Hand[4]==Card.Immovable && g.Cost(Card.Immovable)==2,"Immovable in hand");
            yield return new WaitForEndOfFrame();
            Save("ImmovableReady");
            view.Issue(4);
            view.Advance(.31f);
            Check(g.ImmovableActive && g.Grain==1 && g.Exhausted.Contains(Card.Immovable),"Immovable active");
            yield return new WaitForEndOfFrame();
            Save("ImmovablePlayed");
            JumpToStory(view,mountain+"P4XP0XE0XP0XP0XP2XE0XP4XP2XP2X");
            Check(view.Game.Guard==20,"No limit before enemy actions");
            yield return new WaitForEndOfFrame();
            Save("ImmovableBefore");
            view.EndTurn();
            FinishMarch(view);
            view.Advance(1f);
            Check(view.Game.Round==5 && view.Game.Guard==10,"Carry at most ten guard");
            yield return new WaitForEndOfFrame();
            Save("ImmovableAfter");
            string[] counters={
                "SC53-898-D6XR0XP4XP1XP00E0XP00P30C4XR0XP4XP3XP1XE0XP0XP2XP00E0X",
                "SC53-2153-D6XR0XP4XP1XP00E0XP00P00C1XR0XP4XP1XP03E0XP0X",
                "SC53-2179-D6XR0XP4XP1XP00E0XP20P30C3XR0XP4XP1XP03E0XP0X"
            };
            for(int i=0;i<counters.Length;i++) {
                JumpToStory(view,counters[i]);
                view.Advance(1.5f);
                g=view.Game;
                var card=Card.Parry+i;
                int index=g.Hand.IndexOf(card);
                Check(index>=0 && g.Blocked(index)==null,"Ready "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Ready");
                view.Issue(index);
                view.Advance(.35f);
                Check(card==Card.PatientDefense ? g.Exhausted.Contains(card) : g.Discard.Contains(card),"Play "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Played");
                view.Advance(1.25f);
                view.EndTurn();
                view.Advance((Battlefield.Contact+.17f)/view.Field.ActionSpeed);
                Check(g.LastRetaliation==2-i && g.LastBlockMorale==(i==2?1:0),"Block "+card);
                if(i<2) Check(view.Field.ShieldBearersInPose(3)==Battlefield.SquadSize,"Shield push "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Block");
                FinishMarch(view);
                Check(g.State==Phase.Command && !g.RedirectActive && g.ParryStacks==0 && g.MoralePerBlock==(i==2?1:0),
                    "Counter duration "+card);
            }
            string[] maneuvers={
                "SC53-1692-D7XR0XP4XP1XP00E0XP00P30C3XR0XP4XP3XP1XE0X",
                "SC53-1104-D7XR0XP4XP1XP00E0XP10P10C1XR0XC0XR0XP4XP3XP1XE0XP0X",
                "SC53-537-D7XH2XC0XR0XP4XP1XP00E0XP20P20C1XR0XP4XP3XP1XE0X",
                "SC53-981-D7XR0XP4XP1XP00E0XP00P20C4XR0XP4XP1XP00E0X",
                "SC53-2241-D7XR0XP4XP1XP00E0XP10P20C1XR0XP4XP00E0XP3X",
                "SC53-296-D7XR0XP4XP1XP00E0XP00P10C2XR0XP4XP1XP00E0XP0XP1X"
            };
            for(int i=0;i<maneuvers.Length;i++) {
                JumpToStory(view,maneuvers[i]);
                view.Advance(1.5f);
                g=view.Game;
                var card=Card.ReadMoves+i;
                int index=g.Hand.IndexOf(card);
                Check(index>=0 && g.Blocked(index)==null,"Ready "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Ready");
                view.Issue(index);
                if(Battle.IsAreaAttack(card)) view.Advance((Battlefield.Contact+.12f)/view.Field.ActionSpeed);
                else view.Advance(card==Card.ShieldReinforcements ? 1.25f : .32f);
                Check(!g.Pending.HasValue && g.Discard.Contains(card),"Play "+card);
                if(card==Card.ShieldReinforcements) Check(g.ShieldCount==2 && g.Grain==1,"Both reinforcements arrived");
                if(card==Card.ShieldCrash) Check(g.LastRiderDamage==6 && g.Center.Health==0 &&
                    view.Field.ShieldBearersInPose(3)==Battlefield.SquadSize,"Shield crash impact");
                if(card==Card.ShedArmor) Check(g.Guard==1 && g.Grain==3,"Trade guard for grain");
                if(card==Card.BreakRanks) Check(g.Guard==0 && g.State==Phase.Held,"Break ranks clears both wings");
                yield return new WaitForEndOfFrame();
                Save(card+"Played");
                if(i>=2) continue;
                var attacker=g.NextAttacker;
                view.Advance(1.25f);
                view.EndTurn();
                FinishMarch(view);
                view.Advance(.6f);
                Check(g.State==Phase.Command && (i==0 ? g.Hand.Count==7 : attacker.Status.WeakenedRounds==1),
                    "Next round "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Next");
            }
            string[] resolveCards={
                "SC53-135-D8XR0XP4XP1XP00E0XP00P30C3XR0XP0XP3XP1XE0X",
                "SC53-57-D8XR0XP4XP1XP00E0XP20P30C2XR0XP0XP3XP2XE0X",
                "SC53-325-D8XR0XP4XP1XP00E0XP00P10C4XR0XP0XP3XP1XE0X",
                "SC53-296-D8XR0XP4XP1XP00E0XP00P10C3XR0XP0XP3XP2XE0X",
                "SC53-610-D8XR0XP4XP1XP00E0XP10P20C4XR0XP0XP3XP1XE0XP0XP10P20E0X",
                "SC53-1558-D8XR0XP4XP1XP00E0XP30P30C4XR0XP0XP3XP2XE0XP1XP1XP00E0X",
                "SC53-120-D8XR0XP4XP1XP00E0XP0XP10P10E0XP1XP22E0XP22P32C4XR0XP0XP3XP1XE0XP0XP0XP00P00E0XP2XP0XP20E0XP1XP1XP11E0XP3XP01P11E0XP3XP12E0XP1XE0XP2XP02P02C3XR0XP0XP3XP2XE0XP4X",
                "SC53-150-D8XR0XP4XP1XP00E0XP10P20C2XR0XP0XP3XP00E0X",
                "SC53-57-D8XR0XP4XP1XP00E0XP20P30C2XR0X",
                "SC53-412-D8XR0XP4XP1XP00E0XP2XP00P00E0XP2XP22E0XP02P32C3XR0XC0XR0XP4XP1XP03E0XP1XP0XE0XP2XP0XP13E0XP03P03E0XP0XP33E0XP03C2XR0XP0XP3XP1XE0XP4XP0XP0XP0XE0XP23P23E0XP4XP2XP13E0XP23P23C2XR0XC0XR0XP0XP3XP1XE0X"
            };
            for(int i=0;i<resolveCards.Length;i++) {
                JumpToStory(view,resolveCards[i]);
                view.Advance(1.5f);
                g=view.Game;
                var card=Card.BitterRuse+i;
                int index=g.Hand.IndexOf(card);
                Check(index>=0 && g.Blocked(index)==null,"Ready "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Ready");
                int grain=g.Grain, health=g.Health, cost=g.Cost(card);
                view.Issue(index);
                if(card==Card.DefyDeath) view.Target(g.FrontTarget);
                view.Advance(card==Card.DefyDeath ? (Battlefield.Contact+.12f)/view.Field.ActionSpeed : .34f);
                Check(!g.Pending.HasValue && g.Grain==grain-cost && g.Health==health-g.LifeCost(card) &&
                    (Battle.Cards[(int)card].Exhaust ? g.Exhausted.Contains(card) : g.Discard.Contains(card)),"Play "+card);
                yield return new WaitForEndOfFrame();
                Save(card+"Played");
            }
            JumpToStory(view,"SC53-596-D8XR0XP4XP1XP03E0XP23P33E0XP3XP0XP03E0XP03P33C1XR0XP0XP3XP1XE0XP3XP2XP00P00E0XP4XP0XP10E0XP1XP21E0XP1XP01P11C2XR0XP0XP3XP1XE0X");
            g=view.Game;
            view.Advance(1.5f);
            view.Issue(g.Hand.IndexOf(Card.BurnBlood));
            view.Advance(.5f);
            Check(g.Health==14 && g.Grain==3 && g.BloodFree && g.Cost(Card.IronWall)==0,"Free iron wall");
            yield return new WaitForEndOfFrame();
            Save("BurnBloodFree");
            view.Issue(g.Hand.IndexOf(Card.IronWall));
            Check(!g.BloodFree && g.Grain==3 && g.FormationBonus==1,"Free consumed once");
            JumpToStory(view,"SC53-884-D8XR0XP4XP1XP00E0XP30P30E0XP0XP20E0XP13P13E0XP0XP13E0XP13P33E0XP3XP03C4XR0XP0XP3XP2XE0XP1XP0XP0XP0XP0XE0X");
            view.Advance(1.5f);
            g=view.Game;
            view.Issue(g.Hand.IndexOf(Card.BurnBlood));
            view.Advance(.36f);
            Check(g.Health==1 && g.Revived && g.RevivalProtection && g.BloodFree,"Revive from life cost");
            yield return new WaitForEndOfFrame();
            Save("UnyieldingRevive");
            JumpToStory(view,"SC53-1487-D8XR0XP4XP1XP00E0XP10P30C2XR0XP0XP3XP2XE0XP2XP1XP2XP00E0XP0XP0XP0X");
            view.Advance(1.5f);
            g=view.Game;
            view.EndTurn();
            FinishMarch(view);
            Check(g.Revived && !g.RevivalProtection && !g.UnyieldingReady && g.Health==1 &&
                g.State==Phase.Command,"Survive rest of enemy phase");
            yield return new WaitForEndOfFrame();
            Save("UnyieldingNext");
            JumpToStory(view,"SC53-412-D8XR0XP4XP1XP00E0XP2XP00P00E0XP2XP22E0XP02P32C3XR0XC0XR0XP4XP1XP03E0XP1XP0XE0XP2XP0XP13E0XP03P03E0XP0XP33E0XP03C2XR0XP0XP3XP1XE0XP4XP0XP0XP0XE0XP23P23E0XP4XP2XP13E0XP23P23");
            view.Advance(1.5f);
            Check(view.Run.EarnedLastStand && view.Run.CardRewards.Count==4,"Second elite reward");
            yield return new WaitForEndOfFrame();
            Save("StandFirmReward");
            Debug.Log("PASS shield selection, starters, 32 tactics, elite rewards, perfect blocks, area attacks, free card and revival");
        }

        IEnumerator CheckInfantry(Jieting view)
        {
            view.PreviewClock=true;
            view.PreviewAllProfessions();
            view.StartCampaign(1,starters:StarterSet.Infantry);
            Check(view.LoadCode("1"),"Choose profession with a specified seed");
            yield return new WaitForEndOfFrame();
            Save("ChooseInfantry");
            view.ConfirmProfession();
            Check(view.Run.Infantry && view.Run.Seed==1,"Confirm infantry");
            yield return new WaitForEndOfFrame();
            Save("InfantryMap");
            if(view.Run.Council) { view.Run.Decide(2); view.ContinueRoute(); }
            view.EnterRoom(0);
            var g=view.Game;
            var enemy=g.FrontTarget;
            int hp=enemy.Health;
            yield return new WaitForEndOfFrame();
            Save("InfantryReady");
            Check(view.Run.Deck.Count==12 && g.Deck.Count==7 && g.Hand.Count==5,"Five-card infantry hand");
            CheckFormationSize(view,"Infantry opening");
            // SC70 consumes a different sequence on the map. Use the same recorded
            // opening as the Fervor rule check for the following card animation.
            JumpToStory(view,"SC53-1-IBXR0X");
            g=view.Game;
            Check(g.Hand.Contains(Card.InsightStrike) && g.Hand.Contains(Card.Fervor),"Fervor opening");
            view.Issue(g.Hand.IndexOf(Card.Fervor));
            Check(g.Morale==0 && g.NextMoraleBonus==2 && g.Grain==2 && g.Exhausted.Contains(Card.Fervor),"Fervor delayed");
            view.Advance(.29f);
            yield return new WaitForEndOfFrame();
            Save("FervorFlight");
            view.Advance(1.2f);
            yield return new WaitForEndOfFrame();
            Save("FervorQueued");
            view.EndTurn();
            FinishMarch(view);
            Check(g.Morale==2 && g.NextMoraleBonus==0 && g.Hand.Count==5,"Fervor applies next turn");
            yield return new WaitForEndOfFrame();
            Save("FervorActive");
            JumpToStory(view,"SC52-1-I6XR0X");
            g=view.Game;
            enemy=g.FrontTarget;
            hp=enemy.Health;
            view.Issue(3);
            view.Target(enemy);
            view.Advance(.59f);
            Check(g.Pending==Card.InsightStrike && enemy.Health==hp-1 && enemy.Status.ExposedRounds==0,
                "Insight waits for both contacts");
            yield return new WaitForEndOfFrame();
            Save("InsightFirst");
            view.Advance(.44f);
            Check(!g.Pending.HasValue && enemy.Health==hp-2 && g.Grain==1 && enemy.Status.ExposedRounds==2,
                "Two damage, then insight");
            FinishMarch(view);
            yield return new WaitForEndOfFrame();
            Save("InsightApplied");
            JumpToStory(view,g.ReplayCode);
            Check(view.Game.Center.Status.ExposedRounds==2 && view.Game.Center.Health==hp-2,"Replay insight");
            JumpToStory(view,"SC52-1-I6XR0X");
            g=view.Game;
            enemy=g.FrontTarget;
            view.Issue(0);
            view.Target(enemy);
            view.Advance(.59f);
            Check(g.Pending==Card.SwordStrike && enemy.Health==hp-1,"First sword contact");
            yield return new WaitForEndOfFrame();
            Save("InfantryFirst");
            view.Advance(.44f);
            Check(!g.Pending.HasValue && enemy.Health==hp-2 && g.Grain==2,"Second sword contact");
            yield return new WaitForEndOfFrame();
            Save("InfantrySecond");
            FinishMarch(view);
            view.Issue(g.Hand.IndexOf(Card.SwordGuard));
            Check(g.Guard==1 && g.Grain==1,"Sword guard");
            yield return new WaitForEndOfFrame();
            Save("InfantryGuard");
            string code=g.ReplayCode;
            Check(view.LoadCode(code),"Validate infantry replay");
            for(int i=0;i<30 && view.Replaying;i++) view.Advance(2);
            Check(!view.Replaying && view.Game.Infantry && view.Game.ReplayCode==code &&
                view.Game.Guard==1 && view.Game.Enemies[(int)enemy.Slot].Health==hp-2,"Both hits on a slow frame");
            JumpToStory(view,"SC52-2-I6XR0XP4XP30E0XP00P02");
            Check(view.Game.State==Phase.Held && view.Run.Infantry && view.Run.CardRewards.Count==4,"Infantry victory");
            yield return new WaitForEndOfFrame();
            Save("InfantryVictory");
            Debug.Log("PASS infantry selection, sword contacts, guard and replay "+code);
            yield return CheckForestStrike(view);
            yield return CheckLamplight(view);
            yield return CheckRelentless(view);
            yield return CheckSwordWave(view);
            yield return CheckBambooBreak(view);
            yield return CheckSwordSchools(view);
        }

        IEnumerator CheckCavalrySchools(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,"SC53-1-Q1XR0X");
            Check(view.Run.CavalryArts && view.Game.Hand.Count==5,"Cavalry starter replay");
            // Review all three pages alongside the original starter attack at hand size.
            Card[] artwork={Card.Strike,Card.Outflank,Card.Whip,Card.ReturnCharge,Card.SweepCharge};
            for(int i=0;i<artwork.Length;i++) view.Game.Hand[i]=artwork[i];
            yield return new WaitForEndOfFrame();
            Save("CavalryArt");
            Card[] sample={Card.WindRider,Card.SevenCharges,Card.Harass,Card.Outflank,Card.Decapitate};
            for(int i=0;i<sample.Length;i++) view.Game.Hand[i]=sample[i];
            yield return new WaitForEndOfFrame();
            Save("CavalryHand");
            for(int i=0;i<sample.Length;i++) {
                var point=view.HandRect(i,view.HandTop).center;
                view.HandlePointer(EventType.MouseDown,point);
                view.Advance(.5f);
                view.HandlePointer(EventType.MouseUp,point);
                Check(view.EnlargedCard==sample[i],"Cavalry details "+sample[i]);
                yield return new WaitForEndOfFrame();
                Save("Cavalry"+sample[i]);
                TapCardDetail(view,view.DetailCloseButton.center);
            }
            view.Game.Hand[0]=Card.IronTorrent;
            view.Issue(0);
            view.Target(view.Game.Center);
            view.Advance(.42f);
            yield return new WaitForEndOfFrame();
            Save("CavalryTorrent");
            for(int i=0;i<12;i++) view.Advance(.25f);
            Check(view.Game.CavalryCount==3 && !view.Game.Pending.HasValue,"Mounted reinforcements");
            JumpToStory(view,"SC53-7-Q1XR2XP3XP30");
            Check(view.Run.CardRewards.Count==4,"Cavalry rewards");
            for(int i=0;i<4;i++) if(view.Run.CardRewards[i]==Card.Outflank) view.PreviewReward(i);
            yield return new WaitForEndOfFrame();
            Save("CavalryReward");
            JumpToStory(view,"SC53-3-Q1XR0XP3XP30E0XP4XP21P1XE0XP4XP02P12C0XR0X");
            Check(view.Run.Shopping && view.Run.Stock[6].Tactic==Card.SweepCharge,"Cavalry shop");
            yield return new WaitForEndOfFrame();
            Save("CavalryShop");
            view.PreviewShopCard(6);
            yield return new WaitForEndOfFrame();
            Save("CavalryShopDetail");
            JumpToStory(view,"SC90-777-Q1XR0XP3XP00");
            Check(view.Run.CardRewards[1]==Card.ChargeRecruit && view.Run.CardRewards[3]==Card.FlankingRide,"SC90 cavalry rewards");
            yield return new WaitForEndOfFrame();
            Save("CavalryBridgeRewards");
            JumpToStory(view,"SC90-312-Q1XH2XC0XR0XP4XP3XP10E0XP00P3XP01E0XC1XR0XJ00C0XR0XP3XP30");
            Check(view.Game.Hand[1]==Card.ChargeRecruit && view.Game.CostAt(1)==0 && view.Game.BonusActive(Card.ChargeRecruit),"Free recruitment");
            yield return new WaitForEndOfFrame();
            Save("CavalryChargeRecruit");
            JumpToStory(view,"SC90-165-Q1XR0XP2XP00P00C4XR0XP0XP1X");
            Check(view.Game.Hand[1]==Card.FlankingRide && view.Game.FlankingGain==2,"One rider bonus");
            yield return new WaitForEndOfFrame();
            Save("CavalryFlankingRide");
            Debug.Log("PASS cavalry school cards and keywords");
        }

        IEnumerator CheckSwordSchools(Jieting view)
        {
#if UNITY_STANDALONE
            const string training="SC91-172-IBXR0XP4XP20P20C3XR0X";
            JumpToStory(view,training);
            Check(view.Game.Hand[3]==Card.SwordTraining,"Training hand");
            yield return new WaitForEndOfFrame();
            Save("SwordTrainingHand");
            JumpToStory(view,training+"P3XP3XP00E0XP32");
            Check(view.Game.SwordIntent==1 && view.Game.TrainingHits==1,"Training progress");
            yield return new WaitForEndOfFrame();
            Save("SwordTrainingActive");
            // Capture all three places that previously added a school label.
            const string reward="SC53-2-IBXR0XP4XP00P10E0XP02C3XR0XE0XP10P20P0XE0XP33P23E0XP03P13P13";
            JumpToStory(view,reward);
            Check(view.Run.CardRewards[0]==Card.TenBlades,"Starfall reward");
            yield return new WaitForEndOfFrame();
            Save("StarfallReward");
            JumpToStory(view,reward+"C1XR0XE0X");
            var point=view.HandRect(4,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,point);
            view.Advance(.5f);
            view.HandlePointer(EventType.MouseUp,point);
            Check(view.EnlargedCard==Card.TenBlades,"Starfall detail");
            yield return new WaitForEndOfFrame();
            Save("StarfallDetail");
            TapCardDetail(view,view.DetailCloseButton.center);
            view.Issue(4);
            view.Advance(1);
            Check(view.Game.TenBladesActive,"Starfall counter");
            yield return new WaitForEndOfFrame();
            Save("StarfallActive");
            JumpToStory(view,"SC53-3-IBXR0XP4XP00P10E0XP12C3XR0X");
            Check(view.Run.Stock[8].Tactic==Card.Wandering,"Wandering shop offer");
            view.PreviewShopCard(8);
            yield return new WaitForEndOfFrame();
            Save("WanderingShopDetail");
#endif
            JumpToStory(view,"SC53-53-IBXR0XP4XP00P10E0XP11P32C2XR0XE0X");
            view.Issue(2);
            yield return new WaitForEndOfFrame();
            Save("SwordFocus");
            view.ToggleArcherChoice(1);
            view.ConfirmArcherChoice();
            Check(view.Game.SwordIntent==2 && view.Game.Hand.Count==3,"Focus selects a discard");
            yield return new WaitForEndOfFrame();
            Save("SwordIntent");
            JumpToStory(view,view.Game.ReplayCode);
            Check(view.Game.SwordIntent==2,"Focus choice replay");

            JumpToStory(view,"SC53-49-IBXR0XP4XP00P10E0XP12C3XR0XE0X");
            view.Issue(0);
            Check(view.Game.Hand.Count==6,"Draw two sword cards");
            yield return new WaitForEndOfFrame();
            Save("SwordWind");

            JumpToStory(view,"SC53-14-IBXR0XP4XP30E0XP10P23P0XE0XP03C3XR0XE0XE0XP43P23E0XE0XP2XP03P13E0XE0XP03P13P0XE0XE0XP13P13C1XR0XE0X");
            var g=view.Game;
            view.Issue(0);
            view.Target(g.FrontTarget);
            FinishMarch(view);
            Check(g.Hand[4]==Card.TenSteps && g.CostAt(4)==0 && g.Grain==1,"Assassin free return");
            yield return new WaitForEndOfFrame();
            Save("SwordKill");

            JumpToStory(view,"SC53-85-IBXR0XP4XP30E0XP00P03P23C0XR0XP4XP00P10E0XP13P13P0XE0XP13P13C0XR0XP4XP30E0XP00P13P0XE0XP03C4XR0XE0X");
            g=view.Game;
            var first=g.FrontTarget;
            view.Issue(2);
            view.Target(first);
            FinishMarch(view);
            Check(!first.Alive && !g.Pending.HasValue,"Lotus moves after a kill");
            JumpToStory(view,g.ReplayCode);

            JumpToStory(view,"SC53-52-IBXR0XP4XP30E0XP00P13P0XE0XP13C2XR0XE0XE0XP43P03E0XE0XP1XP03P13E0XE0XP13P33E0XE0XP03C1XR0XE0X");
            g=view.Game;
            view.Issue(2);
            FinishMarch(view);
            Check(g.Grain==0 && g.Exhausted.Contains(Card.SwordStorm),"Sword Storm finishes all contacts");
            JumpToStory(view,g.ReplayCode);

            JumpToStory(view,"SC53-368-IBXR0XP4XP00P10E0XP12C0XR0XP4XP33E0XE0XP03P03P0XE0XE0XP23P23P0XE0XE0XP03P23E0XE0XP13C1XR0XE0X");
            g=view.Game;
            int health=g.Health;
            view.Issue(4);
            view.Advance(1);
            Check(g.EnemyActs && g.DodgeAll,"Dodge stance active");
            view.EndTurn();
            bool seen=false;
            for(int i=0;i<600 && g.Round==2;i++) {
                view.Advance(.04f);
                if(!seen && g.LastDodged && view.Field.ImpactAge>.1f) {
                    seen=true;
                    yield return new WaitForEndOfFrame();
                    Save("SwordDodge");
                }
            }
            Check(seen && g.Health==health && g.Grain==4 && !g.DodgeAll,"Evade the entire phase, receive grain");
            Debug.Log("PASS five sword schools, choice, recall, target switch, dodge and replays");
        }

        IEnumerator CheckBambooBreak(Jieting view)
        {
            const string ready="SC53-906-IAXR0XP4XP00P10E0XP01P02C1XR0XE0X";
            JumpToStory(view,ready);
            var g=view.Game;
            Check(g.Hand[3]==Card.BambooBreak && g.PreviewAttack(Card.BambooBreak,g.Boss)==3,"Bamboo Break opening");
            yield return new WaitForEndOfFrame();
            Save("BambooReady");
            view.Issue(2);
            view.Target(g.Boss);
            FinishMarch(view);
            Check(g.Boss.Health==12 && g.Hand[2]==Card.BambooBreak && g.BonusActive(Card.BambooBreak) &&
                g.PreviewAttack(Card.BambooBreak,g.Boss)==4,"One combo adds one blade");
            yield return new WaitForEndOfFrame();
            Save("BambooBoost");
            view.Issue(2);
            view.Target(g.Boss);
            for(int i=0;i<4;i++) {
                view.Advance((i==0 ? Battlefield.Contact+.03f : Battlefield.BladeInterval)/view.Field.ActionSpeed);
                Check(g.Boss.Health==11-i && g.PendingSwordHits==3-i,"Bamboo Break contact "+i);
            }
            Check(!g.Pending.HasValue && g.Grain==0 && g.Discard.Contains(Card.BambooBreak),"Bamboo Break paid and discarded once");
            yield return new WaitForEndOfFrame();
            Save("BambooLast");
            FinishMarch(view);
            JumpToStory(view,ready+"P23P23");
            Check(view.Game.Boss.Health==8 && view.Game.CombosThisTurn==2,"Bamboo Break replay");
            Debug.Log("PASS Bamboo Break preview, four contacts and replay");
        }

        IEnumerator CheckSwordWave(Jieting view)
        {
            const string ready="SC53-4450-I9XR0XP4XP30E0XP10P13P0XE0XP03C1XR0XE0X";
            JumpToStory(view,ready);
            var g=view.Game;
            Check(g.Hand[3]==Card.SwordWave && g.Cost(Card.SwordWave)==1 && g.Boss.Health==14,"Sword Wave ready");
            yield return new WaitForEndOfFrame();
            Save("SwordWaveReady");
            view.Issue(3);
            view.Target(g.Boss);
            view.Advance(.59f);
            Check(g.Boss.Health==12 && g.Grain==2 && g.Pending==Card.SwordWave,"Pay once and deal two");
            view.Advance(.44f);
            Check(g.Boss.Health==10 && !g.Pending.HasValue,"Second wave hits for two");
            FinishMarch(view);

            JumpToStory(view,ready+"P13P0XP2X");
            g=view.Game;
            Check(g.Grain==0 && g.Hand[1]==Card.SwordWave && g.Cost(Card.SwordWave)==0 &&
                g.Blocked(1)==null && g.BonusActive(Card.SwordWave),"Free after a combo, even after two guards");
            yield return new WaitForEndOfFrame();
            Save("SwordWaveFree");
            view.Issue(1);
            view.Target(g.Boss);
            view.Advance(.59f);
            Check(g.Boss.Health==10 && g.Pending==Card.SwordWave,"Free first contact");
            view.Advance(.44f);
            Check(g.Boss.Health==8 && g.Grain==0 && g.Discard.Contains(Card.SwordWave),"Free second contact");
            yield return new WaitForEndOfFrame();
            Save("SwordWaveHit");
            FinishMarch(view);
            JumpToStory(view,g.ReplayCode);
            Check(view.Game.Boss.Health==8 && view.Game.Grain==0,"Replay free wave");
            Debug.Log("PASS Sword Wave paid, free, hits and replay");
        }

        IEnumerator CheckRelentless(Jieting view)
        {
            const string ready="SC52-163-I8XR0XP4XP33E0XP13C2XR0XE0X";
            JumpToStory(view,ready);
            var g=view.Game;
            Check(g.Hand[0]==Card.Relentless && g.Boss.Health==6,"Relentless drawn");
            yield return new WaitForEndOfFrame();
            Save("ComboReady");
            view.Issue(0);
            view.Advance(1.2f);
            Check(g.Grain==2 && g.SwordHitCount==3 && g.Exhausted.Contains(Card.Relentless),"First combo boosted");
            yield return new WaitForEndOfFrame();
            Save("ComboActive");
            view.Issue(0);
            view.Target(g.Boss);
            view.Advance(.59f);
            Check(g.PendingSwordHits==2 && g.Boss.Health==5,"Boosted opening sword");
            view.Advance(.44f);
            Check(g.PendingSwordHits==1 && g.Boss.Health==4,"Second sword");
            view.Advance(.44f);
            Check(!g.Pending.HasValue && g.Boss.Health==3 && g.SwordHitCount==2,"Third sword");
            yield return new WaitForEndOfFrame();
            Save("ComboThird");
            FinishMarch(view);
            view.Issue(1);
            view.Target(g.Boss);
            view.Advance(3);
            Check(g.Boss.Health==1 && !g.Pending.HasValue,"Next attack hits twice");
            JumpToStory(view,ready+"P0XP03P13E0X");
            Check(view.Game.Boss.Health==1 && view.Game.SwordHitCount==3,"Replay and refresh");
            yield return new WaitForEndOfFrame();
            Save("ComboReset");
            Debug.Log("PASS Relentless combat, replay and turn reset");
        }

        IEnumerator CheckLamplight(Jieting view)
        {
            const string ready="SC52-32-I7XR0XP4XP00P10C4XR0XE0X";
            JumpToStory(view,ready);
            var g=view.Game;
            Check(g.Hand[3]==Card.Lamplight && g.Grain==3 && g.Discard.Count==5,"Lamplight drawn");
            yield return new WaitForEndOfFrame();
            Save("LampReady");
            var point=view.HandRect(3,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,point);
            view.Advance(.5f);
            view.HandlePointer(EventType.MouseUp,point);
            Check(view.EnlargedCard==Card.Lamplight,"Lamplight detail");
            yield return new WaitForEndOfFrame();
            Save("LampDetail");
            TapCardDetail(view,view.DetailCloseButton.center);
            view.Issue(3);
            Check(view.ChoosingDiscard && view.VisiblePile[3]==Card.InsightStrike,"Discard shown in reverse order");
            yield return new WaitForEndOfFrame();
            Save("LampChoice");
            view.CloseDialog();
            Check(!view.ChoosingDiscard && g.Grain==3 && g.Hand.Count==5 && view.Run.ReplayCode==ready,"Cancel without payment");
            view.Issue(3);
            view.RetrieveDiscard(3);
            Check(!view.Inspecting && g.Grain==2 && g.Hand[4]==Card.InsightStrike && g.Discard[4]==Card.Lamplight &&
                view.Run.ReplayCode==ready+"L30001","Move the selected card");
            yield return new WaitForEndOfFrame();
            Save("LampReturned");
            JumpToStory(view,ready+"L30001P40");
            Check(view.Game.Grain==0 && view.Game.Center.Status.ExposedRounds==2 &&
                !view.Inspecting,"Replay selection and immediate use");
            Debug.Log("PASS Lamplight cancel, retrieval and replay");
        }

        IEnumerator CheckForestStrike(Jieting view)
        {
            const string reward="SC52-9003-I6XR0XP4XP33E0XP03";
            const string ready=reward+"C1XR0XE0X";
            JumpToStory(view,reward);
            Check(view.Run.CardRewards[0]==Card.ForestStrike,"Forest reward");
            yield return new WaitForEndOfFrame();
            Save("ForestReward");
            JumpToStory(view,ready);
            var g=view.Game;
            Check(g.Hand[3]==Card.ForestStrike && g.Boss.Health==14 && g.Grain==3,"Forest attack ready");
            yield return new WaitForEndOfFrame();
            Save("ForestReady");
            var point=view.HandRect(3,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,point);
            view.Advance(.5f);
            view.HandlePointer(EventType.MouseUp,point);
            Check(view.EnlargedCard==Card.ForestStrike,"Forest detail");
            yield return new WaitForEndOfFrame();
            Save("ForestDetail");
            TapCardDetail(view,view.DetailCloseButton.center);
            view.Issue(3);
            view.Target(g.Boss);
            view.Advance(.59f);
            Check(g.Pending==Card.ForestStrike && g.Boss.Health==11 && !g.Discard.Contains(Card.FreeForestStrike),"First forest hit");
            view.Advance(.44f);
            Check(g.Boss.Health==8 && g.Grain==0 && g.Discard.Contains(Card.FreeForestStrike) && view.CardsInFlight,"Second forest hit generates a free copy");
            view.Advance(.28f);
            yield return new WaitForEndOfFrame();
            Save("ForestFlight");
            FinishMarch(view);
            view.Advance(1);
            view.OpenPile(Jieting.Inspection.Discard);
            Check(view.VisiblePile[0]==Card.FreeForestStrike && view.VisiblePile[1]==Card.ForestStrike,"Both cards in discard");
            yield return new WaitForEndOfFrame();
            Save("ForestDiscard");
            view.CloseInspection();
            JumpToStory(view,ready+"P33E0XE0XE0X");
            g=view.Game;
            Check(g.Hand[4]==Card.FreeForestStrike && g.Cost(g.Hand[4])==0,"Free after shuffle");
            yield return new WaitForEndOfFrame();
            Save("ForestFree");
            int grain=g.Grain;
            view.Issue(4);
            view.Target(g.Boss);
            FinishMarch(view);
            Check(g.Grain==grain && g.Discard.FindAll(c=>c==Card.FreeForestStrike).Count==2,"Free copy repeats");
            Debug.Log("PASS ForestStrike reward, detail, hits, flight, discard, shuffle and free repeat");
        }

        static string FinalGate()
        {
            string code=Resources.Load<TextAsset>("Jieting/StoryFinal").text.Trim();
            return code.Substring(0,code.Length-3);
        }

        IEnumerator FinalFrame(string name)
        {
            yield return new WaitForEndOfFrame();
#if SHACHANG_WECHAT && !UNITY_EDITOR
            while(PixelSheets.WaitingForFrame) {
                Check(!PixelSheets.Failed,"Final battle atlas load failed at "+name);
                yield return new WaitForEndOfFrame();
            }
            Debug.Log("Final checkpoint "+name);
            yield return new WaitForSecondsRealtime(1.5f);
#else
            Save(name);
#endif
        }

        IEnumerator CheckFinalBoss(Jieting view)
        {
            view.PreviewClock=true;
            JumpToStory(view,FinalGate());
            Check(view.Run.FinalReady,"Final gate after three chapters");
            if(view.FinalRoomReport) view.ConfirmFinalReport();
            view.Advance(.01f);
            Check(view.FinalTransition && view.Game.FinalBoss,"Enter portal");
            view.Advance(1.62f);
            yield return FinalFrame("FinalPortal");
            view.Advance(1.5f);
            var g=view.Game;
            Check(!view.FinalTransition && g.Health==g.HealthLimit && g.Incoming==100,"Full health and first strike");
            yield return FinalFrame("FinalHand");
            int strike=g.Hand.IndexOf(Card.Strike);
            Check(strike>=0,"Recorded opening strike");
            var source=view.HandRect(strike,view.HandTop).center;
            var target=view.EnemyHitArea(g.Boss).center+view.Arena.position;
            Check(view.HandlePointer(EventType.MouseDown,source),"Final drag start");
            view.PreviewClock=false;
            view.Advance(.55f);
            view.PreviewClock=true;
            Check(view.HandlePointer(EventType.MouseDrag,target),"Final drag across slow frame");
            Check(view.HandlePointer(EventType.MouseUp,target),"Final drop on boss");
            bool reacted=false;
            for(int i=0;i<60;i++) {
                view.Advance(.05f);
                if(reacted || !view.Field.InHitPose(Slot.Boss)) continue;
                Check(g.FinalDamage>0 && PixelSheets.Get("FinalHit"),"Final hit texture at contact");
                reacted=true;
                yield return FinalFrame("FinalHit");
            }
            Check(reacted && !view.Field.InHitPose(Slot.Boss) && g.Boss.Alive,"First hit scores and recovers");
            // Exercise the real contacts with a deterministic full formation.
            g.Riders.Clear();
            for(int i=0;i<3;i++) g.Riders.Add(new Rider { Life=10,Elite=i==0 });
            view.Field.ResetFormation(g);
            yield return FinalFrame("FinalFormation");
            Check(view.Field.VisibleAllies==19,"Commander and eighteen cavalry");
            g.Hand.Add(Card.Unyielding);
            Check(g.Play(g.Hand.Count-1),"Ready revival");
            for(int round=1;round<=9;round++) {
                Check(g.Round==round && g.State==Phase.Command,"Final round "+round);
                if(round>1 && round<8) g.Boss.Doubt=true;
                if(round==1) g.Riders[0].Life=150;
                if(round>=8) g.Boss.Doubt=true;
                view.EndTurn();
                if(round==1 || round>=8) {
                    Check(view.Field.Moving,"Cast started "+round);
                    view.Advance(.42f);
                    yield return FinalFrame("FinalWindup"+round);
                    view.Advance(.38f);
                    yield return FinalFrame("FinalContact"+round);
                }
                for(int i=0;i<110 && !view.FinalTransition;i++) view.Advance(.05f);
                if(round==8) Check(g.Revived && g.Health==1 && g.Round==9,"Survive seal exactly once");
            }
            Check(g.State==Phase.Overrun && view.FinalTransition && view.Run.Complete,"Terminal defeat");
            view.Advance(.4f);
            yield return FinalFrame("FinalScore");
            view.Advance(2.12f);
            yield return FinalFrame("FinalReturn");
            view.Advance(2);
            Check(view.AtMainMenu && view.Run==null,"Back to menu");
            yield return FinalFrame("FinalMenu");
            view.PreviewFinalBoard();
            yield return FinalFrame("FinalBoard");
            Debug.Log("PASS final boss: portal, targets, summons, scores, revival, ninth strike, reverse and menu");
        }

        IEnumerator Start()
        {
            Application.runInBackground=true;
            yield return new WaitForSecondsRealtime(3.5f);
            yield return new WaitForEndOfFrame();
            Save("Jieting");
            Debug.Log("Preview saved in "+Application.temporaryCachePath);
            var instance=FindAnyObjectByType<Jieting>();
            var args=System.Environment.GetCommandLineArgs();
            if(System.Array.IndexOf(args,"-checkEnemyHold")>=0) {
                instance.PreviewClock=true;
                JumpToStory(instance,"SC69-46-Q1XR0XP3XP10C0X");
                yield return new WaitForEndOfFrame();
                Save("ScoutSkirmishMap");
                instance.EnterRoom(0);
                yield return instance.CheckEnemyHold();
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkBenefits")>=0) {
                instance.PreviewClock=true;
                yield return instance.CheckBenefits();
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkStatusIcons")>=0) {
                instance.PreviewClock=true;
                JumpToStory(instance,"SC16-1-R0XP3XP30E0XP1XP11C0XR0X");
                yield return instance.CheckStatusIcons();
                JumpToStory(instance,YianRun()+"H3XC0XR0X");
                Check(instance.Game.AllyPresent && instance.Game.Status.ExposedRounds==2,"Exposed alongside Huan");
                instance.Game.ChangeMorale(1);
                instance.Game.ChangeFormationBonus(1);
                yield return new WaitForEndOfFrame();
                Save("StatusAlly");
                yield return CheckBear(instance);
                yield return CheckStatus(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkPlayerName")>=0) {
                yield return instance.CheckPlayerName();
                JumpToStory(instance,TongguanRun());
                yield return new WaitForEndOfFrame();
                Save("NameOrder");
                Debug.Log("PASS player name, four-character limit, dialogue and journal round trip");
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkHandFlight")>=0) {
                yield return CheckHandFlight(instance);
                Application.Quit();
                yield break;
            }
            int chapters=System.Array.IndexOf(args,"-checkChapterStories");
            if(chapters>=0) yield return CheckChapterStories(instance,args[chapters+1]);
            int march=System.Array.IndexOf(args,"-checkMarchMap");
            if(march>=0) yield return CheckMarchMap(instance,args[march+1]);
            int capacity=System.Array.IndexOf(args,"-checkCapacity");
            if(capacity>=0) {
                instance.PreviewClock=true;
                foreach(string line in File.ReadAllLines(args[capacity+1])) {
                    var pair=line.Split(' ');
                    JumpToStory(instance,pair[1]);
                    var run=instance.Run;
                    string prefix="SC95-"+pair[0];
                    Check(run.TreasureFull,prefix);
                    if(pair[0]=="map") {
                        instance.OpenRunDeck();
                        yield return new WaitForEndOfFrame();
                        Save(prefix+"-deck");
                        instance.mapTreasures=true;
                        yield return new WaitForEndOfFrame();
                        Save(prefix);
                        instance.mapTreasure=11;
                        yield return new WaitForEndOfFrame();
                        Save(prefix+"-locked");
                        instance.mapTreasure=9;
                        yield return new WaitForEndOfFrame();
                        Save(prefix+"-detail");
                        instance.confirmDiscard=true;
                        yield return new WaitForEndOfFrame();
                        Save(prefix+"-discard");
                        instance.CloseInspection();
                    } else if(pair[0]=="shop") {
                        instance.OpenShopPanel(false);
                        instance.shopSelection=0;
                        yield return new WaitForEndOfFrame();
                        Save(prefix);
                        instance.OpenShopPanel(true);
                        instance.inventoryPage=(run.InventoryCount-1)/Jieting.GoodsPerPage;
                        yield return new WaitForEndOfFrame();
                        Save(prefix+"-locked");
                    } else if(pair[0]=="oath") {
                        instance.visitSelection=0;
                        yield return new WaitForEndOfFrame();
                        Save(prefix);
                        instance.SubmitVisit(0);
                        Check(run.AwaitingVisit && instance.treasureStep==Jieting.TreasureStep.Pick,"choose before oath");
                        instance.replaceSlot=2;
                        instance.treasureStep=Jieting.TreasureStep.Compare;
                        yield return new WaitForEndOfFrame();
                        Save(prefix+"-confirm");
                        instance.ConfirmReplacement();
                        Check(run.Owns(Treasure.BurnBoats) && run.TreasureFull,"swap oath");
                    } else {
                        yield return new WaitForEndOfFrame();
                        Save(prefix);
                        Check(run.PendingTreasure.HasValue && !run.Continue(),"pending before draft");
                        if(pair[0]=="double") {
                            instance.treasureStep=Jieting.TreasureStep.Decline;
                            yield return new WaitForEndOfFrame();
                            Save(prefix+"-decline");
                            instance.treasureStep=Jieting.TreasureStep.Offer;
                            Check(run.ResolveTreasure(12) && run.PendingTreasure.HasValue,"second drop");
                            yield return new WaitForEndOfFrame();
                            Save(prefix+"-second");
                        }
                        if(pair[0]=="elite") {
                            instance.treasureStep=Jieting.TreasureStep.Pick;
                            instance.replaceSlot=7;
                            yield return new WaitForEndOfFrame();
                            Save(prefix+"-pick");
                            instance.treasureStep=Jieting.TreasureStep.Compare;
                            yield return new WaitForEndOfFrame();
                            Save(prefix+"-confirm");
                            instance.ConfirmReplacement();
                            Check(run.Owns(Treasure.Sunzi) && !run.Owns(Treasure.MilitiaRoll) && run.TreasureFull,"swap prize");
                            yield return new WaitForEndOfFrame();
                            Save(prefix+"-result");
                        }
                    }
                }
                Debug.Log("PASS SC95 treasure capacity");
                Application.Quit();
                yield break;
            }
            int relics=System.Array.IndexOf(args,"-checkRelics");
            if(relics>=0) {
                instance.PreviewClock=true;
                foreach(string line in File.ReadAllLines(args[relics+1])) {
                    var pair=line.Split(' ');
                    JumpToStory(instance,pair[1]);
                    var run=instance.Run;
                    Check(run.Relics && run.ReplayCode==pair[1],"SC94 "+pair[0]);
                    yield return new WaitForEndOfFrame();
                    Save("SC94-"+pair[0]);
                    if(pair[0]=="water" || pair[0]=="pincer" || pair[0]=="jade") {
                        var order=pair[0]=="water"?Card.WaterRelief:pair[0]=="pincer"?Card.Pincer:Card.ChangeOrder;
                        int index=instance.Game.Hand.IndexOf(order);
                        Check(index>=0,"SC94 opening hand "+order);
                        var point=instance.HandRect(index,instance.HandTop).center;
                        instance.HandlePointer(EventType.MouseDown,point);
                        instance.Advance(.5f);
                        instance.HandlePointer(EventType.MouseUp,point);
                        Check(instance.EnlargedCard==order,"SC94 detail "+order);
                        yield return new WaitForEndOfFrame();
                        Save("SC94-"+pair[0]+"-detail");
                        TapCardDetail(instance,instance.DetailCloseButton.center);
                    }
                }
                Debug.Log("PASS SC94 relic checkpoints");
                Application.Quit();
                yield break;
            }
            int balance=System.Array.IndexOf(args,"-checkBalance85");
            string balanceVersion=balance>=0?"SC85":"SC84";
            if(balance<0) balance=System.Array.IndexOf(args,"-checkBalance84");
            if(balance>=0) {
                instance.PreviewClock=true;
                foreach(string line in File.ReadAllLines(args[balance+1])) {
                    var pair=line.Split(' ');
                    JumpToStory(instance,pair[1]);
                    var g=instance.Game;
                    Check(g.RulesVersion==balanceVersion && g.State==Phase.Command,balanceVersion+" checkpoint "+pair[0]);
                    if(pair[0]=="Wall5") Check(g.Round==5 && g.ScheduledMorale(g.Boss,6)==1 &&
                        g.EncounterIntent(g.Center)=="下轮停补防","Wall forecast");
                    if(pair[0]=="Wall6") Check(g.Round==6 && g.Center.Guard==0 && g.Boss.Morale==1,"Wall breach");
                    if(pair[0]=="Ford2") Check(g.Enemies[1].Damage==20 && g.Enemies[2].Damage==20,"Ambush");
                    if(pair[0]=="Overseer2") Check(g.Round==2 && g.Boss.Damage==30,"Overseer");
                    if(pair[0]=="White2") Check(g.Round==3 && g.Boss.Damage==40,"Disguise");
                    yield return new WaitForEndOfFrame();
                    Save(balanceVersion+pair[0]);
                    if(g.Boss.ScorchedEarth && g.Round==5) {
                        Check(g.ScheduledMorale(g.Boss,6)==1 && g.Boss.Morale==0,"Lian Po forecast");
                        instance.OpenFort();
                        yield return new WaitForEndOfFrame();
                        Save("SC84FortDetail");
                        instance.CloseInspection();
                    }
                    if(pair[0]=="Straggler") {
                        Check(g.Hand.Contains(Card.Straggler),"Straggler hand");
                        int grain=g.Grain, morale=g.Morale;
                        instance.Issue(g.Hand.IndexOf(Card.Straggler));
                        Check(g.Grain==grain-2 && g.Morale==morale+1 && g.Exhausted.Contains(Card.Straggler),
                            "Straggler cost and removal");
                    }
                }
                Debug.Log("PASS "+balanceVersion+" balance previews");
                Application.Quit();
                yield break;
            }
            int rebels=System.Array.IndexOf(args,"-checkRebels");
            if(rebels>=0) {
                instance.PreviewClock=true;
                foreach(string line in File.ReadAllLines(args[rebels+1])) {
                    var pair=line.Split(' ');
                    JumpToStory(instance,pair[1]);
                    var g=instance.Game;
                    var field=instance.Field;
                    Check(g.Rebels && g.RebelLeader.ToString()==pair[0],"Rebel room "+pair[0]);
                    for(int turn=1;turn<=3;turn++) {
                        yield return new WaitForEndOfFrame();
                        Check(g.Round==turn && field.ChapterRanksVisible() && field.EnemiesOnGround &&
                            field.FormationMatchesTiers,"Rebel layout "+pair[0]+" "+turn);
                        Save("Rebel"+pair[0]+turn);
                        if(turn==3 && g.RebelLeader!=Rebel.Brute) break;
                        instance.EndTurn();
                        for(int tick=0;tick<200 && field.Moving;tick++) {
                            if(field.Attacker==(g.Leaderless ? Slot.Center : Slot.Boss) &&
                                field.ImpactAge<0 && field.ImpactAge>=-.08f) {
                                yield return new WaitForEndOfFrame();
                                Save("Rebel"+pair[0]+"Act"+turn);
                            }
                            if(field.Buffing && field.ImpactAge>=.08f && field.ImpactAge<.14f) {
                                yield return new WaitForEndOfFrame();
                                Save("RebelRally");
                            }
                            instance.Advance(.04f);
                        }
                        for(int tick=0;tick<40;tick++) instance.Advance(.04f);
                    }
                    Debug.Log("PASS rebel "+pair[0]+" "+g.ReplayCode.Length);
                }
                Debug.Log("PASS rebel formations and orders");
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkFinalBoss")>=0) {
                yield return CheckFinalBoss(instance);
                if(Application.platform!=RuntimePlatform.WebGLPlayer) Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkEnemyReactions")>=0) {
                yield return CheckEnemyReactions(instance);
                if(Application.platform!=RuntimePlatform.WebGLPlayer) Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkCommanderScale")>=0) {
                yield return CheckCommanderScale(instance);
                if(Application.platform!=RuntimePlatform.WebGLPlayer) Application.Quit();
                yield break;
            }
            int ferry=System.Array.IndexOf(args,"-checkYongwang");
            if(ferry>=0 && ferry+1<args.Length) {
                instance.PreviewClock=true;
                foreach(var entry in File.ReadAllLines(args[ferry+1])) {
                    if(string.IsNullOrWhiteSpace(entry)) continue;
                    var pair=entry.Split(' ');
                    if(pair[0]=="Slashed") {
                        JumpToStory(instance,pair[1].Substring(0,pair[1].Length-3));
                        var g=instance.Game;
                        int index=pair[1][pair[1].Length-2]-'0';
                        Check(g.Hand[index]==Card.Ferry && g.Boats==0,"First ferry");
                        instance.Issue(index);
                        for(int i=0;i<75;i++) {
                            instance.Advance(.03f);
                            if(i==10 || i==31) {
                                yield return new WaitForEndOfFrame();
                                Save("YongwangCut"+i);
                            }
                        }
                        Check(g.ReplayCode==pair[1] && g.Boats==1,"Ferry replay");
                    } else JumpToStory(instance,pair[1]);
                    Check(instance.Run.Yongwang,"Chapter "+pair[0]);
                    yield return new WaitForEndOfFrame();
                    Save("Yongwang"+pair[0]);
                    if(pair[0]=="Draw") {
                        instance.OpenHelp();
                        yield return new WaitForEndOfFrame();
                        Save("YongwangHelp");
                    }
                    if(pair[0]=="Boss") {
                        var g=instance.Game;
                        Check(g.Yongwang && instance.Field.ChapterRanksVisible(),"River formation");
                        foreach(var h in FormationHeights) {
                            instance.Field.Resize(h);
                            instance.Advance(.02f);
                            var ally=instance.Field.AllyFeet(BattleAlly.LiBai);
                            var hero=instance.Field.PlayerFeet;
                            Check(ally.x<hero.x && Mathf.Abs(ally.y-hero.y)<1,"Ally baseline");
                        }
                    }
                }
                Debug.Log("PASS Yongwang deployment, rescue, sword and endings");
                Application.Quit();
                yield break;
            }
            int chapterCards=System.Array.IndexOf(args,"-checkChapterCards");
            if(chapterCards>=0 && chapterCards+1<args.Length) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                var rows=web ? args[chapterCards+1].Split(',') : File.ReadAllLines(args[chapterCards+1]);
                foreach(string row in rows) {
                    var fields=row.Split(' ');
                    JumpToStory(instance,fields[1]);
                    var run=instance.Run;
                    Check(run.ChapterCard.HasValue && run.ChapterCard.Value.ToString()==fields[0] &&
                        run.CardRewards.Count==4 && run.CardRewards[0]==run.ChapterCard,"Fixed chapter draft "+fields[0]);
                    instance.ShowChapterDraft();
                    yield return FinalFrame("ChapterCard-"+fields[0]);
                    instance.ClaimReward();
                    Check(run.CardRewards.Count==0 && run.Deck[run.Deck.Count-1].ToString()==fields[0],"Claim "+fields[0]);
                }
                Debug.Log("PASS chapter drafts and claims "+rows.Length);
                if(!web) Application.Quit();
                else {
                    JumpToStory(instance,rows[rows.Length-1].Split(' ')[1]);
                    instance.ShowChapterDraft();
                }
                yield break;
            }
            int sevenIndex=System.Array.IndexOf(args,"-checkSevenCharges");
            if(sevenIndex>=0 && sevenIndex+1<args.Length) {
                instance.PreviewClock=true;
                string win=args[sevenIndex+1];
                JumpToStory(instance,win);
                Check(instance.Run.SevenChargesReward && instance.Run.CardRewards.Count==4 &&
                    instance.Run.CardRewards[0]==Card.SevenCharges,"Six banners fixed draft");
                yield return FinalFrame("SevenChargesEnding");
                instance.CheckSevenChargesJournal(win.Replace("SC78-","SC75-"));
                yield return FinalFrame("SevenChargesDraft");
                Debug.Log("PASS Seven Charges ending, draft and journal");
                if(Application.platform!=RuntimePlatform.WebGLPlayer) Application.Quit();
                yield break;
            }
            int yiling=System.Array.IndexOf(args,"-checkYiling");
            if(yiling>=0 && yiling+1<args.Length) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                var checkpoints=web ? args[yiling+1].Split(',') : File.ReadAllLines(args[yiling+1]);
                JumpToStory(instance,"SC75-4-Q1X");
                yield return FinalFrame("YilingMap");
                instance.EnterRoom(0);
                Check(instance.Game!=null && instance.Run.Yiling,"Yiling first room");
                yield return FinalFrame("YilingFirst");
                foreach(string entry in checkpoints) {
                    if(string.IsNullOrWhiteSpace(entry)) continue;
                    var pair=entry.Split(' ');
                    if(pair[0]=="Opened") {
                        // Seed 70 plays P10 against the shield, then P23 against Lu Xun.
                        string code=pair[1];
                        Check(code.EndsWith("P10P23"),"Center then general");
                        JumpToStory(instance,code.Substring(0,code.Length-6));
                        var g=instance.Game;
                        Check(!g.RoadOpen && g.Center.Health==20,"Before the breach");
                        yield return FinalFrame("YilingBefore");
                        instance.Issue(1);
                        instance.Target(g.Center);
                        for(int i=0;i<240 && !g.RoadOpen;i++) instance.Advance(.025f);
                        Check(g.RoadOpen && g.Hand.Count==3,"Breach preserves hand");
                        for(int i=0;i<48 && !instance.ReadyAfterBreach;i++) instance.Advance(.025f);
                        Check(instance.ReadyAfterBreach,"No escort cutscene blocks the next card");
                        yield return FinalFrame("YilingRoadOpen");
                        instance.Issue(2);
                        instance.Target(g.Boss);
                        for(int i=0;i<120;i++) instance.Advance(.025f);
                        Check(g.ReplayCode==code && !g.Hand.Exists(Battle.IsExit),"Continue with same hand");
                    } else JumpToStory(instance,pair[1]);
                    Check(instance.Run.Yiling,"Yiling checkpoint "+pair[0]);
                    yield return FinalFrame("Yiling"+pair[0]);
                    if(pair[0]=="Land" || pair[0]=="Boat") {
                        var g=instance.Game;
                        Check(Battle.IsExit(g.Hand[0]),"Priority withdrawal");
                        instance.Issue(0);
                        for(int i=0;i<90;i++) instance.Advance(.05f);
                        Check(g.Withdrew && g.State==Phase.Held && instance.Run.CardRewards.Count==0,"Successful withdrawal");
                        yield return FinalFrame("YilingExit"+pair[0]);
                    }
                }
                Debug.Log("PASS Yiling map, escort, withdrawal and endings");
                if(!web) Application.Quit();
                yield break;
            }
            int river=System.Array.IndexOf(args,"-checkWujiang");
            if(river>=0 && river+1<args.Length) {
                instance.PreviewClock=true;
                foreach(var entry in File.ReadAllLines(args[river+1])) {
                    if(string.IsNullOrWhiteSpace(entry)) continue;
                    var pair=entry.Split(' ');
                    if(pair[0]=="Charge") {
                        Check(pair[1].EndsWith("E0X"),"Charge follows end turn");
                        JumpToStory(instance,pair[1].Substring(0,pair[1].Length-3));
                        instance.EndTurn();
                        for(int i=0;i<480 && !instance.Game.XiangFell;i++) instance.Advance(.03f);
                        Check(instance.Game.XiangFell && instance.Game.ReplayCode==pair[1],"Scheduled charge");
                        for(int i=0;i<120;i++) {
                            instance.Advance(.03f);
                            if(i==22 || i==37) {
                                yield return new WaitForEndOfFrame();
                                Save("WuCharge"+i);
                            }
                        }
                    } else JumpToStory(instance,pair[1]);
                    Check(instance.Run.Wujiang,"Chapter "+pair[0]);
                    yield return new WaitForEndOfFrame();
                    Save("Wu"+pair[0]);
                    var f=instance.Game;
                    if(f==null || f.State!=Phase.Command) continue;
                    Check(instance.Field.ChapterRanksVisible(),"Han troops "+pair[0]);
                    foreach(int height in FormationHeights) {
                        instance.Field.Resize(height);
                        instance.Advance(.02f);
                        CheckFormationSize(instance,pair[0]+" "+height);
                        foreach(var a in f.Enemies) foreach(var b in f.Enemies)
                            if(a.Alive && b.Alive && a!=b)
                                Check(!instance.EnemyHitArea(a).Overlaps(instance.EnemyHitArea(b)),"Target overlap "+pair[0]);
                    }
                }
                Debug.Log("PASS Wujiang campaign, enemy ranks, six field heights and last charge");
                Application.Quit();
                yield break;
            }
            int armies=System.Array.IndexOf(args,"-checkChapterFights");
            if(armies>=0 && armies+1<args.Length) {
                instance.PreviewClock=true;
                int count=0;
                foreach(var entry in File.ReadAllLines(args[armies+1])) {
                    if(string.IsNullOrWhiteSpace(entry)) continue;
                    var pair=entry.Split(' ');
                    JumpToStory(instance,pair[1]);
                    var fight=instance.Game;
                    Check(fight!=null && fight.Special.ToString()==pair[0],"Encounter "+pair[0]);
                    yield return new WaitForEndOfFrame();
                    Check(instance.Field.ChapterRanksVisible(),"Chapter uniforms "+pair[0]);
                    foreach(var a in fight.Enemies) foreach(var b in fight.Enemies)
                        if(a.Alive && b.Alive && a!=b)
                            Check(!instance.EnemyHitArea(a).Overlaps(instance.EnemyHitArea(b)),"Overlapping targets "+pair[0]);
                    Save("Encounter-"+pair[0]);
                    // Exercise the art of every live rank without changing combat state.
                    var formation=instance.Field;
                    foreach(var enemy in fight.Enemies)
                        if(enemy.Alive) formation.LandHit(enemy,fight.Scale,0);
                    formation.StepReactions(.08f);
                    foreach(var enemy in fight.Enemies)
                        if(enemy.Alive) Check(formation.ShowsHitFrame(enemy.Slot),"Missing hit pose "+pair[0]+" "+enemy.Name);
                    Check(formation.ChapterRanksVisible() && formation.FormationMatchesTiers,"Hit formation "+pair[0]);
                    yield return new WaitForEndOfFrame();
                    Save("EncounterHit-"+pair[0]);
                    formation.StepReactions(.4f);
                    Check(formation.ChapterRanksVisible(),"Recovered uniforms "+pair[0]);
                    instance.EndTurn();
                    bool captured=false;
                    for(int i=0;i<320 && instance.Game==fight && fight.State==Phase.Command &&
                        (fight.Round==1 || instance.Field.Moving);i++) {
                        instance.Advance(.04f);
                        var field=instance.Field;
                        if(!field.Moving || !field.EnemyTurn || field.Stationary || field.ImpactAge<-.16f) continue;
                        Check(field.ChapterRanksVisible(),"Chapter attack "+pair[0]);
                        if(!captured) {
                            captured=true;
                            yield return new WaitForEndOfFrame();
                            Save("EncounterAttack-"+pair[0]);
                        }
                    }
                    if(instance.Game==fight && fight.State==Phase.Command) {
                        instance.Advance(.1f);
                        Check(instance.Field.ChapterRanksVisible(),"Chapter return "+pair[0]);
                    }
                    count++;
                }
                Debug.Log($"PASS {count} chapter fights");
                Application.Quit();
                yield break;
            }
            int choices=System.Array.IndexOf(args,"-checkRouteChoices");
            if(choices>=0 && choices+1<args.Length) {
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                string win=web ? args[choices+1] : File.ReadAllText(args[choices+1]).Trim();
                instance.PreviewClock=true;
                int decisions=0, acts=0;
                string firstFork=null;
                for(int i=win.IndexOf('R');i>=0;i=win.IndexOf('R',i+1)) {
                    string before=win.Substring(0,i);
                    Check(RunAction.TryRead(before,out _,out _,out _,out _,out var state) && state.OnMap,"Route checkpoint");
                    int row=state.Row+1;
                    if(row!=1 && (state.Act>1 || row<5 || row==8 || row>11)) continue;
                    JumpToStory(instance,before);
                    var r=instance.Run;
                    string hint=instance.DecisionHint();
                    if(row!=1 && hint==null) continue;
                    if(row==1) acts++;
                    else {
                        decisions|=row<8?1:2;
                        if(firstFork==null) firstFork=before;
                    }
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"RouteChoices {r.ActName} step {row} {r.Map.Entrance(0)} {r.Map.Entrance(1)} {r.Map.Entrance(2)} {hint}");
                    if(!web) Save($"RouteChoices-{r.Act}-{row}");
                    Check(r.ReplayCode==before,"Preview never rolls the route");
                }
                Check(acts==3 && decisions==3,"Three acts and both decision bands");
                JumpToStory(instance,win);
                Check(instance.Run.Complete,"Complete SC70 replay");
                JumpToStory(instance,firstFork);
                yield return new WaitForEndOfFrame();
                Debug.Log("PASS SC70 RouteChoices: three acts, two decisions and complete replay");
                if(!web) Application.Quit();
                yield break;
            }
            int review=System.Array.IndexOf(args,"-checkBattleReview");
            if(review>=0) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                string win=args[review+1];
                string opening=win.Substring(0,win.LastIndexOf('R')+3);
                Check(RunAction.TryRead(opening+"P2XP03",out _,out _,out _,out _,out var losing),"Review fixture");
                for(int i=0;i<30 && losing.Fight.State==Phase.Command;i++) losing.Fight.EndRound();
                string original=losing.ReplayCode;
                Check(losing.Fight.State==Phase.Overrun,"Lose battle");
                string token=BattleReview.Pack(original);
                JumpToStory(instance,original);
                instance.PreviewLiveDefeat();
                yield return new WaitForEndOfFrame();
                if(!web) Save("BattleReview-Local");
                int shares=0;
                bool Share(string title,string payload) { shares++; return payload==token; }
                Check(!instance.RetryDefeat((title,payload)=>false) && instance.Run.ReplayCode==original,"Share unavailable");
                string hand=null;
                for(int i=1;i<=3;i++) {
                    Check(instance.RetryDefeat(Share) && !instance.Replaying && instance.Run.ReplayCode==opening,"Retry opening "+i);
                    hand??=string.Join(",",instance.Game.Hand);
                    Check(hand==string.Join(",",instance.Game.Hand) && !instance.RetryDefeat(Share),"Same hand, no double share");
                    instance.PreviewRetryMoves(opening,original,false);
                    Check(instance.Game.State==Phase.Overrun && instance.Game.FatalDamage==40 && instance.Game.FatalLoss==30,"Retry loss");
                    yield return new WaitForEndOfFrame();
                    if(!web) Save("BattleReview-Remaining"+(3-i));
                }
                Check(!instance.RetryDefeat(Share) && shares==3,"No fourth share");
                JumpToStory(instance,original);
                instance.PreviewLiveDefeat();
                Check(instance.RetryDefeat(Share),"New run resets retry allowance");
                instance.PreviewRetryMoves(opening,win,false);
                yield return new WaitForEndOfFrame();
                if(!web) Save("BattleReview-Rewards");
                instance.ClaimReward();
                Check(instance.Run.OnMap && instance.PreviewRetriesUsed==1,"Resume same run after reward");
                Check(instance.LoadCode(token) && instance.Game.State==Phase.Overrun,"Friend report");
                Check(!instance.LoadCode(token+"!") && instance.Run.ReplayCode==original,"Invalid code ignored");
                yield return new WaitForEndOfFrame();
                if(!web) Save("BattleReview-Friend");
                instance.OpenRunDeck();
                Check(instance.VisiblePile.Count==instance.Run.Deck.Count,"Defeat deck");
                yield return new WaitForEndOfFrame();
                if(!web) Save("BattleReview-Deck");
                instance.CloseDialog();
                Check(instance.RetryDefeat(Share) && instance.Run.ReplayCode==opening &&
                    string.Join(",",instance.Game.Hand)==hand,"Friend retry from same hand");
                yield return new WaitForEndOfFrame();
                if(!web) Save("BattleReview-Retry");
                instance.PreviewRetryMoves(opening,win,true);
                yield return new WaitForEndOfFrame();
                if(!web) Save("BattleReview-Win");
                instance.BackToReport();
                Check(instance.Game.State==Phase.Overrun && instance.Run.ReplayCode==original,"Preserved defeat");
                Debug.Log($"PASS BattleReview act={instance.Run.Act} step={instance.Run.Step} token={token} lethal={instance.Game.FatalLoss} total={instance.Game.LifeLost}");
                if(!web) Application.Quit();
                yield break;
            }
            int tiers=System.Array.IndexOf(args,"-checkChapterTiers");
            if(tiers>=0 && tiers+1<args.Length) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                var lines=web ? args[tiers+1].Split(',') : File.ReadAllLines(args[tiers+1]);
                int count=0;
                foreach(string line in lines) {
                    if(string.IsNullOrWhiteSpace(line)) continue;
                    var pair=line.Split(' ');
                    var parts=pair[0].Split('-');
                    bool map=parts[0]=="map";
                    string code=pair[1];
                    JumpToStory(instance,map ? code.Substring(0,code.Length-3) : code);
                    var run=instance.Run;
                    if(map) {
                        int col=code[code.Length-2]-'0';
                        Check(run.OnMap && run.CanEnter(col) &&
                            run.PursuitAt(run.Row+1,col).ToString()==parts[1],pair[0]);
                    } else {
                        var fight=run.Fight;
                        Check(run.Act==int.Parse(parts[0]) && fight.Special.ToString()==parts[1] &&
                            run.CurrentSkirmishTier.ToString()==parts[2],pair[0]);
                        if(fight.ZhaoScouts) Check(fight.ScoutTeams==int.Parse(parts[3]),pair[0]);
                    }
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"ChapterTiers {pair[0]} step={run.Row} {run.Fight?.EncounterHint} {run.Fight?.Center.Intent}");
                    if(!web) Save("ChapterTiers-"+pair[0]);
                    count++;
                }
                Debug.Log($"PASS SC69 chapter tiers, {count} replays");
                if(!web) Application.Quit();
                yield break;
            }
            int scouts=System.Array.IndexOf(args,"-checkScoutLeak");
            if(scouts>=0 && scouts+1<args.Length) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                var lines=web ? args[scouts+1].Split(',') : File.ReadAllLines(args[scouts+1]);
                int count=0;
                foreach(string line in lines) {
                    if(string.IsNullOrWhiteSpace(line)) continue;
                    var pair=line.Split(' ');
                    string key=pair[0];
                    JumpToStory(instance,pair[1]);
                    var run=instance.Run;
                    var fight=run.Fight;
                    if(key.StartsWith("map"))
                        Check(run.OnMap && run.ScoutPenaltyBattles==key[3]-'0',key);
                    else if(key.StartsWith("next")) {
                        int n=key[4]-'0';
                        Check(fight.ScoutPenalty==(n>0) && fight.FormationBonus==(n>0?-1:0) &&
                            run.ScoutPenaltyBattles==System.Math.Max(0,n-1),key);
                    } else if(key.StartsWith("turn")) {
                        int turn=key[4]-'0';
                        Check(fight.ScoutPursuit && fight.Round==turn && fight.ScoutFlightPending==(turn==3),key);
                    } else {
                        int total=key[0]-'0',kills=key[2]-'0';
                        Check(fight.ScoutPursuit && fight.ScoutKills==kills && fight.ScoutEscapes==total-kills &&
                            run.ScoutPenaltyBattles==total-kills && run.Reward==(kills==total ? 15+5*total : kills*10) &&
                            run.CardRewards.Count==(kills==0 ? 0 : 4),key);
                        instance.Advance(1f);
                    }
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"ScoutLeak {key} penalty={run.ScoutPenaltyBattles} merit={run.Reward} cards={run.CardRewards.Count}");
                    if(!web) Save("ScoutLeak-"+key);
                    count++;
                }
                Debug.Log($"PASS SC68 scout pursuit, {count} replays");
                if(!web) Application.Quit();
                yield break;
            }
            int pacing=System.Array.IndexOf(args,"-checkEncounterPacing");
            if(pacing>=0 && pacing+1<args.Length) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                string[] cases=web ? args[pacing+1].Split(',') : File.ReadAllLines(args[pacing+1]);
                int count=0;
                foreach(string line in cases) {
                    if(string.IsNullOrWhiteSpace(line)) continue;
                    var pair=line.Split(' ');
                    JumpToStory(instance,pair[1]);
                    var run=instance.Run;
                    var fight=run.Fight;
                    string key=pair[0];
                    for(int row=1;run.Act==1 && row<=4;row++)
                        for(int col=0;col<run.Map.Width(row);col++)
                            Check(run.Map.At(row,col)!=Room.Elite,"Early elite");
                    if(key=="firstHint" || key=="laterHint")
                        Check(run.OnMap && run.ChartHint==null && run.MysteryHint!=null && run.MysteryHint.Contains(key=="firstHint"?"首次":"10%"),key);
                    else if(key=="story") Check(run.AwaitingDecision,key);
                    else if(key=="earlyMysterySkirmish") Check(run.Current==Room.Skirmish,key);
                    else if(key.StartsWith("firstMystery") || key=="earlyMysteryMystery") Check(run.AwaitingVisit,key);
                    else if(key.StartsWith("hidden") || key=="elite5") Check(run.Current==Room.Elite,key);
                    else {
                        Check(fight.StaggeredCharges && fight.Incoming==(key=="chargeRound3"?80:0),key);
                        Check(fight.Center.Intent.Contains(key=="chargeRound3"?"本轮冲锋":"2轮后冲锋"),key);
                    }
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"EncounterPacing {key} act={run.Act} row={run.Row} {run.Current} {run.MysteryHint} {fight?.Center.Intent}");
                    if(!web) Save("Pacing-"+key);
                    count++;
                }
                Debug.Log($"PASS SC65 encounter pacing, {count} replays");
                if(!web) Application.Quit();
                yield break;
            }
            int pools=System.Array.IndexOf(args,"-checkSkirmishPools");
            if(pools>=0 && pools+1<args.Length) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                string[] codes=web ? args[pools+1].Split(',') : File.ReadAllLines(args[pools+1]);
                int index=0;
                var seen=new System.Collections.Generic.HashSet<SkirmishTier>();
                foreach(var code in codes) {
                    if(string.IsNullOrWhiteSpace(code)) continue;
                    JumpToStory(instance,code.Trim());
                    var run=instance.Run;
                    var fight=instance.Game;
                    int n=run.SkirmishesThisAct;
                    var tier=run.CurrentSkirmishTier;
                    Check(run.Act==1 && n>0 && run.Current==Room.Skirmish && fight.State==Phase.Command &&
                        tier==(n<=2 ? SkirmishTier.Easy : n<=4 || run.Row<8 ? SkirmishTier.Standard : SkirmishTier.Advanced),
                        "First-act skirmish tier");
                    if(fight.Special==Encounter.None && !fight.TutorialWolf) seen.Add(tier);
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"SkirmishPool {++index} {run.ActName} row={run.Row} battle={n} {tier} {fight.Special} {fight.Center.Name} {fight.Boss.Name}");
                    if(!web) Save($"SkirmishPool-{index}-{tier}");
                }
                Check(seen.Count==3,"All three common pools");
                Debug.Log($"PASS SC62 skirmish pools, {index} replays");
                if(!web) Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkTutorialWolf")>=0) {
                instance.PreviewClock=true;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                const string opening="SC60-20-Q2XR0X";
                foreach(string suffix in new[]{"","P3XP30","P3XP30C1XR0X"}) {
                    JumpToStory(instance,opening+suffix);
                    var fight=instance.Game;
                    if(suffix=="") Check(fight.TutorialWolf && fight.Center.IsWolf && fight.Center.Health==30 &&
                        !fight.CanAmbush && !fight.Boss.Alive && fight.Incoming==10 &&
                        string.Join(",",fight.Hand)=="Strike,Guard,Cavalry,Retreat,Charge","Single tutorial wolf");
                    else if(instance.Run.Row==1) Check(fight.State==Phase.Held && instance.Run.Reward==20 &&
                        instance.Run.CardRewards.Count==4,"Tutorial skirmish rewards");
                    else Check(instance.Run.Row==2 && !fight.TutorialWolf,"Normal second fight");
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"TutorialWolf {opening+suffix} {fight.State} {fight.Center.Name} {fight.Center.Health}");
                    if(!web) Save("TutorialWolf-"+(suffix=="" ? "First" : instance.Run.Row==1 ? "Reward" : "Second"));
                }
                Debug.Log("PASS SC60 tutorial wolf, rewards and second battle");
                if(web) JumpToStory(instance,opening);
                else Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkOpenings")>=0) {
                instance.PreviewClock=true;
                instance.PreviewAllProfessions();
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                int world=Jieting.FirstWorld();
                // Profession selection defaults to the previous run, which may be an archer replay.
                instance.StartCampaign(world,starters:StarterSet.Cavalry);
                instance.ChooseProfession(world);
                instance.ConfirmProfession();
                TapMap(instance,instance.StoryPoint(0));
                Check(instance.StoryPanel,"Opening briefing before the first skirmish");
                instance.FinishRouteStory();
                TapMap(instance,instance.MapPoint(1,1));
                Check(instance.Run.ReplayCode==Campaign.Version+"-"+world+"-Q1XR1X" &&
                    instance.Run.Changping && instance.Run.Chapters[1]==Campaign.Chapter.Xiangfan &&
                    !instance.Game.TutorialWolf && instance.Game.Hand.Contains(Card.Retreat) &&
                    instance.Game.Hand.Contains(Card.Charge),"Opening world uses normal cavalry rules");
                yield return new WaitForEndOfFrame();
                Debug.Log($"Opening world {instance.Run.ReplayCode} {string.Join(",",instance.Game.Hand)}");
                if(!web) Save("Opening-FirstWorld");
                foreach(string code in new[]{"SC57-20-Q2XR0X","SC57-20-Q2XR0XP3XP30",
                    "SC57-1-Q1XR0X","SC57-1-GAXR0X","SC57-1-D8XR0X","SC57-1-IBXR0X",
                    "SC57-20-Q2XR0XP3XP30C1XR0X"}) {
                    JumpToStory(instance,code);
                    var fight=instance.Game;
                    if(instance.Run.TutorialOpening && fight.State==Phase.Command)
                        Check(string.Join(",",fight.Hand)=="Strike,Guard,Cavalry,Retreat,Charge","First battle only");
                    if(fight.State==Phase.Held) Check(instance.Run.CardRewards[0]==Card.Courier,"Courier reward");
                    if(instance.Run.Row==2) Check(fight.Hand[2]==Card.Courier,"New card drawn in second battle");
                    yield return new WaitForEndOfFrame();
                    Debug.Log($"Opening {code} {fight.State} {string.Join(",",fight.Hand)}");
                    if(!web) Save("Opening-"+code);
                }
                Debug.Log("PASS SC57 tutorial, reward, four professions and second battle");
                if(!web) Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(args,"-checkQuartermaster")>=0) {
                instance.PreviewClock=true;
                JumpToStory(instance,"SC55-154-Q1XR0XP1XP2XP03E0XP4XP0XP03E0XP0XP3XP03C0XR0XP3XP30E0XP43P1XP1XE0XP03P3XP1XE0XP2XP0XE0XP43C0XR0XP1XP1XP1XE0XP1XP1XP03E0XP2XP0XP03E0XP0XP03E0XC0XR0XP3XP30C0XR0X");
                var run=instance.Run;
                Check(run.Shopping && run.Merit==140 && run.Supplies.Count==3,"Quartermaster full bag");
                yield return new WaitForEndOfFrame();
                Save("SupplyOfficer");
                instance.CheckOptionsReturn("返回军需官");
                instance.OpenShopPanel(false);
                yield return new WaitForEndOfFrame();
                Save("SupplyExchange");
                instance.CheckItemHold(run.Stock[3]);
                Check(instance.AtShopHome && run.Supplies.Count==3 && run.Merit==140,"Inspect a full-bag offer without buying");
                instance.OpenShopPanel(false);
                instance.CheckOptionsReturn("返回军需官");
                Check(instance.AtShopHome,"Options replace exchange");
                instance.OpenShopPanel(true);
                yield return new WaitForEndOfFrame();
                Save("SupplyTurnIn");
                instance.CheckItemHold(run.CarriedOffer(3));
                Check(instance.AtShopHome && run.Owns(Treasure.HorseArmor) && run.Merit==140,"Inspect armor without selling");
                instance.OpenShopPanel(true);
                instance.CheckOptionsReturn("返回军需官");
                Check(instance.AtShopHome,"Options replace turn-in");
                instance.OpenShopPanel(true);
                string before=run.ReplayCode;
                instance.PreviewTurnIn(3);
                instance.CancelTrade();
                instance.SubmitTrade();
                Check(run.Merit==140 && run.Owns(Treasure.HorseArmor) && run.ReplayCode==before,"Cancel without spending");
                Check(instance.AtShopHome,"Cancel returns to the quartermaster");
                instance.OpenShopPanel(true);
                instance.PreviewTurnIn(2);
                yield return new WaitForEndOfFrame();
                Save("SupplyReview");
                instance.SubmitTrade();
                instance.SubmitTrade();
                Check(run.Merit==146 && run.Supplies.Count==2 && run.Owns(Treasure.HorseArmor) &&
                    run.ReplayCode==before+"Y02","Turn in just the smoke kit once");
                yield return new WaitForEndOfFrame();
                Save("SupplyPaid");
                Check(instance.AtShopHome,"Trade closes both the confirmation and the list");
                instance.OpenShopPanel(true);
                instance.PreviewTurnIn(2);
                yield return new WaitForEndOfFrame();
                Save("SupplyTreasure");
                instance.SubmitTrade();
                Check(run.Merit==170 && run.Supplies.Count==2 && !run.Owns(Treasure.HorseArmor) &&
                    run.ReplayCode==before+"Y02Y02","Turn in just the armor at its updated slot");
                instance.OpenShopPanel(false);
                instance.Exchange(3);
                string receipt=run.ReplayCode;
                JumpToStory(instance,receipt);
                Check(instance.Run.Merit==150 && instance.Run.Supplies.Count==3 &&
                    !instance.Run.Owns(Treasure.HorseArmor),"Exchange after turn-in and replay");
                Debug.Log("PASS quartermaster inventory, balance and replay");
                Application.Quit();
                yield break;
            }
            int roads=System.Array.IndexOf(args,"-checkRoadEvents");
            bool causal=System.Array.IndexOf(args,"-checkConsequences")>=0;
            if(causal) roads=System.Array.IndexOf(args,"-checkConsequences");
            if(roads>=0 && roads+1<args.Length) {
                instance.PreviewClock=true;
                int number=0;
                bool web=Application.platform==RuntimePlatform.WebGLPlayer;
                string[] codes=web ? args[roads+1].Split(',') : File.ReadAllLines(args[roads+1]);
                foreach(string line in codes) {
                    if(string.IsNullOrWhiteSpace(line)) continue;
                    JumpToStory(instance,line.Trim());
                    Check(instance.Run.Visit!=null || (causal && (instance.Run.OnMap || instance.Run.Fight!=null)),"Expected a road checkpoint");
                    yield return new WaitForEndOfFrame();
#if SHACHANG_WECHAT && !UNITY_EDITOR
                    // A valid replay can reach a room before its first textures arrive.
                    while(PixelSheets.WaitingForFrame) {
                        Check(!PixelSheets.Failed,"Failed to load atlases at checkpoint "+number);
                        yield return new WaitForEndOfFrame();
                    }
#endif
                    var run=instance.Run;
                    if(number==0 && run.Visit?.Kind==Campaign.RoadKind.Memorial) {
                        string city=StoryRun();
                        instance.CheckMemorialJournal(city,BeforeDecision(city,4)+"H1XC0X");
                    }
                    string page=run.Visit!=null ? run.Visit.Kind.ToString() : run.OnMap?"Map":"Fight";
                    if(!web) Save((causal?"Causal":"Road")+number.ToString("D2")+"-"+page);
                    if(causal && Campaign.HasAftermath(run.RulesVersion) && run.Fight?.State==Phase.Command) {
                        var fight=run.Fight;
                        for(int t=0;t<fight.Treasures.Count;t++) {
                            var item=fight.Treasures[t];
                            if(item<Treasure.LegacyOfXiang || item>Treasure.LastBanner) continue;
                            instance.SwitchTab(Jieting.Tab.Treasures);
                            instance.SelectTreasure(t);
                            Check(instance.Inspecting,"Open "+item);
                            yield return new WaitForEndOfFrame();
#if SHACHANG_WECHAT && !UNITY_EDITOR
                            while(PixelSheets.WaitingForFrame) {
                                Check(!PixelSheets.Failed,"Relic atlas "+item);
                                yield return new WaitForEndOfFrame();
                            }
#endif
                            if(!web) Save("Aftermath"+item);
                            Debug.Log("PASS relic detail "+item);
                            instance.CloseInspection();
                            instance.SwitchTab(Jieting.Tab.Action);
                        }
                        for(int i=0;i<fight.Hand.Count;i++) {
                            if(!fight.IsRetained(fight.Hand,i) && fight.Hand[i]!=Card.ConquerorSpirit) continue;
                            var point=instance.HandRect(i,instance.HandTop).center;
                            instance.HandlePointer(EventType.MouseDown,point);
                            instance.Advance(.5f);
                            Check(instance.EnlargedCard==fight.Hand[i],"Inspect event card");
                            yield return new WaitForEndOfFrame();
                            if(!web) Save("AftermathCard"+fight.Hand[i]);
                            Debug.Log("PASS event card detail "+fight.Hand[i]);
                            instance.HandlePointer(EventType.MouseUp,point);
                            TapCardDetail(instance,Vector2.one);
                        }
                    }
                    if(causal && run.InnateCount>0 && run.Fight?.State==Phase.Command && run.Fight.Round==1) {
                        var fight=run.Fight;
                        int index=-1;
                        for(int i=0;i<fight.Hand.Count;i++) if(fight.IsInnate(fight.Hand,i)) { index=i; break; }
                        Check(index>=0,"Guaranteed card missing");
                        var point=instance.HandRect(index,instance.HandTop).center;
                        instance.HandlePointer(EventType.MouseDown,point);
                        instance.Advance(.5f);
                        Check(instance.EnlargedCard==fight.Hand[index],"Inspect innate starter");
                        yield return new WaitForEndOfFrame();
                        if(!web) Save("InnateDetail");
                        Debug.Log("PASS innate opening and long press");
                        instance.HandlePointer(EventType.MouseUp,point);
                        TapCardDetail(instance,Vector2.one);
                    }
                    Debug.Log($"Road {number} {page} seed {run.Seed} options {run.Visit?.Options.Count} {run.EventText}");
                    number++;
                }
                Debug.Log($"Checked {number} road event pages");
                if(!web) Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkProfessions")>=0) {
                yield return instance.CheckProfessions();
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkBowPower")>=0) {
                yield return CheckBowPower(instance);
                if(Application.platform!=RuntimePlatform.WebGLPlayer) Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkArcherFlow")>=0) {
                yield return CheckArcherFlow(instance);
                if(Application.platform!=RuntimePlatform.WebGLPlayer) Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkArcherManeuvers")>=0) {
                yield return CheckArcherManeuvers(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkFieryAssault")>=0) {
                yield return CheckFieryAssault(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkArcherTian")>=0) {
                yield return CheckArcherTian(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkRangePlus")>=0) {
                yield return CheckRangePlus(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkArcherTactics")>=0) {
                yield return CheckArcherTactics(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkSnipe")>=0) {
                yield return CheckSnipe(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkMountedArchery")>=0) {
                yield return CheckMountedArchery(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkArcher")>=0) {
                yield return CheckArcher(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkShield")>=0) {
                yield return CheckShield(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkCavalry")>=0) {
                yield return CheckCavalrySchools(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkInfantry")>=0) {
                yield return CheckInfantry(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkBitiguan")>=0) {
                yield return CheckBitiguan(instance);
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkTongguan")>=0)
                yield return CheckTongguan(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkTumu")>=0)
                yield return CheckTumu(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkMobei")>=0)
                yield return CheckMobei(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkYian")>=0)
                yield return CheckYian(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkCamp")>=0)
                yield return CheckCamp(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkActIntro")>=0)
                yield return CheckActIntro(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDialogs")>=0)
                yield return CheckDialogs(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkCardFlight")>=0)
                yield return CheckCardFlight(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkFlood")>=0)
                yield return CheckFlood(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkPaperStrategy")>=0)
                yield return CheckPaperStrategy(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkStronghold")>=0)
                yield return CheckStronghold(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkHistory")>=0)
                yield return CheckHistory(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkPixelMotion")>=0)
                yield return CaptureMotion(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkRankPrices")>=0)
                yield return CheckRankPrices(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkTactics")>=0)
                yield return CheckTactics(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkNewTreasures")>=0)
                yield return CheckNewTreasures(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDrops")>=0)
                yield return CheckDrops(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkRewards")>=0)
                yield return CheckRewards(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkRouted")>=0)
                yield return CheckRouted(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkZhao")>=0)
                yield return CheckZhao(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkTiger")>=0)
                yield return CheckTiger(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkBear")>=0)
                yield return CheckBear(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkMarauders")>=0)
                yield return CheckMarauders(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkThief")>=0)
                yield return CheckThief(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkChangpingTerrain")>=0)
                yield return CheckChangpingTerrain(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkTerrain")>=0)
                yield return CheckTerrain(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkVictory")>=0)
                yield return CheckVictory(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkBandits")>=0)
                yield return CheckBandits(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkWolves")>=0)
                yield return CheckWolves(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkMap")>=0)
                yield return CheckMap(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkOrder")>=0)
                yield return CheckOrder(instance);
            instance.StartBattle(1824,CaptureRules);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkHealth")>=0)
                yield return CheckHealth(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkPiles")>=0)
                yield return CheckPiles(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkEnemyHealth")>=0)
                yield return CheckEnemyHealth(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkCardRanks")>=0)
                yield return CheckCardRanks(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkCardBonus")>=0)
                yield return CheckCardBonus(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkCavalrySupport")>=0)
                yield return CheckCavalrySupport(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkChargeSupport")>=0)
                yield return CheckChargeSupport(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDistanceTools")>=0)
                yield return CheckDistanceTools(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkRiderSupport")>=0)
                yield return CheckRiderSupport(instance);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDrag")>=0) {
                yield return CheckCardHold(instance);
                yield return CheckFieldDrag(instance);
                yield return CheckDrag(instance);
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-clipDrag")>=0)
                yield return DragClip(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkTreasures")>=0)
                yield return CheckTreasures(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkStatus")>=0)
                yield return CheckStatus(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkFlow")>=0)
                yield return CheckFlow(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkKit")>=0)
                yield return CheckKit(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDefenseMotion")>=0)
                yield return CheckDefenseMotion(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkSquads")>=0)
                yield return CheckSquads(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkGuard")>=0)
                yield return CheckGuard(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkSortie")>=0) {
                var view=FindAnyObjectByType<Jieting>();
                view.PreviewClock=true;
                var game=view.Game;
                int index=game.Hand.IndexOf(Card.Strike);
                foreach(var unit in game.Enemies) {
                    Rect hit=view.EnemyHitArea(unit);
                    var feet=view.Field.EnemyFeet(unit.Slot);
                    var panel=view.EnemyBarPosition(unit.Slot);
                    Check(hit.Contains(feet-Vector2.up*45) && hit.Contains(panel+Vector2.up*15) &&
                        hit.Contains(panel+Vector2.up*48) && panel.y>=2,
                        "Formation and intent must both accept taps");
                    foreach(var other in game.Enemies)
                        if(unit!=other) Check(!hit.Overlaps(view.EnemyHitArea(other)),"Overlapping enemy tap zones");
                }
                Check(game.Riders.Count==0 && view.Field.VisibleAllies==1,"Must start alone");
                var origin = view.Field.PlayerFeet;
                var left=game.Enemies[(int)Slot.Left];
                view.Issue(index);
                Check(view.Targeting && game.Pending==null && game.Grain==3 && game.Hand.Count==5,"Select before spending");
                yield return new WaitForEndOfFrame();
                Save("Targeting");
                view.Target(game.Boss);
                Check(view.Targeting && !view.Field.Moving && game.Hand.Count==5 && game.Grain==3,"Boss protected");
                view.Issue(index);
                Check(!view.Targeting && game.Grain==3 && game.Discard.Count==0,"Cancel without charge");
                view.Issue(index);
                view.Target(left);
                view.Issue(0);
                view.EndTurn();
                Check(game.Pending==Card.Strike && game.Grain==2 && game.Hand.Count==4,"Input lock");
                for(int i=1;i<=50;i++) {
                    view.Advance(1f/24);
                    yield return new WaitForEndOfFrame();
                    Check(view.Field.VisibleAllies==1,"Unexpected escort during attack");
                    Check(game.Round==1 && left.Health==left.MaxHealth-(i<20?0:2) && game.Boss.Health==40 && game.Center.Health==6,"Hit timing "+i);
                    if(i==20) Check(view.Field.PlayerFeet.y<origin.y-145 && view.Field.PlayerFeet.x<180,"Hero did not reach enemy");
                    Save("Sortie"+i.ToString("D2"));
                }
                Check(!view.Field.Moving && game.Pending==null,"Return");
                Check((view.Field.PlayerFeet-origin).sqrMagnitude<.001f,"Hero did not return");
                int damage=game.Incoming;
                view.EndTurn();
                view.Advance(.28f);
                yield return new WaitForEndOfFrame();
                Save("Counter");
                Check(view.Field.VisibleAllies==1,"Unexpected escort during enemy attack");
                Check(game.Round==1 && game.Health==game.HealthLimit,"Early enemy hit");
                AdvanceToBoss(view);
                view.Advance(Battlefield.Contact/view.Field.ActionSpeed);
                Check(game.Round==2 && game.Health==game.HealthLimit-damage,"Enemy damage");
                Check(game.State==Phase.Command,"Auto draw");
                view.Advance(1.2f);
                Check(!view.Field.Moving,"Enemy return");
                yield return new WaitForEndOfFrame();
                Save("RoundTwo");
                Check(game.Grain==Battle.MaxGrain && game.Hand.Count==5,"Reward and refill");
                if(!game.Hand.Contains(Card.Retreat)) game.Hand.Add(Card.Retreat);
                if(!game.Hand.Contains(Card.Cavalry)) game.Hand.Add(Card.Cavalry);
                view.Issue(game.Hand.IndexOf(Card.Retreat));
                view.Issue(game.Hand.IndexOf(Card.Cavalry));
                Check(game.Riders.Count==1 && game.Distance==1,"Summon");
                view.Advance(.61f);
                yield return new WaitForEndOfFrame();
                Save("Cavalry");
                Check(view.Field.VisibleAllies==1+Battlefield.SquadSize,"One full cavalry squad");
                game.AddKit(Kit.Rations);
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.Hand.Add(Card.Tiger);
                view.Issue(game.Hand.Count-1);
                Check(game.Riders[0].Elite && game.Riders[0].Life==3,"Tiger");
                view.Advance(.01f);
                yield return new WaitForEndOfFrame();
                Save("Tiger");
                Check(view.Field.VisibleAllies==1+Battlefield.SquadSize,"Upgrade must retain the whole squad");
                Check(view.Field.RidersFitFormation,"Elite riders fit below the plate at readable size");
                game.AddKit(Kit.Rations);
                game.AddKit(Kit.Rations);
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.Hand.Add(Card.MassCharge);
                int previous=game.Center.Health;
                view.Issue(game.Hand.Count-1);
                view.Target(game.Center);
                view.Advance(.7f);
                yield return new WaitForEndOfFrame();
                Save("Charge");
                Check(view.Field.VisibleAllies==1+Battlefield.SquadSize,"Whole squad must charge");
                Check(game.Center.Health==previous && game.Distance==1 && !view.FlyingToExhaust,"Early charge");
                view.Advance(.2f);
                Check(game.Center.Health==previous-5 && game.Distance==0 && game.LastRiderDamage==2 &&
                    view.FlyingToExhaust,"Charge damage and exhaustion at contact");
                view.Advance(1.2f);
                // Verify the army returns to a single hero after lethal damage.
                for(int turn=0;turn<2 && game.Riders.Count>0;turn++) {
                    view.EndTurn();
                    FinishMarch(view);
                    view.Advance(.7f);
                }
                Check(game.Riders.Count==0,"Rider should have taken lethal damage");
                Check(view.Field.VisibleAllies==1,"No ghost rider after removal");
                view.StartBattle(1824,CaptureRules);
                game=view.Game;
                game.ChangeMorale(4);
                view.Issue(game.Hand.IndexOf(Card.Strike));
                view.Target(game.Center);
                view.Advance(.9f);
                view.Advance(1.2f);
                Check(!game.Center.Alive && game.Boss.Health==40,"No spill through center");
                view.Issue(game.Hand.IndexOf(Card.Charge));
                view.Target(game.Center);
                Check(view.Targeting && game.Grain==2 && !view.Field.Moving,"Dead target rejected");
                view.CancelSelection();
                view.Issue(game.Hand.IndexOf(Card.Charge));
                yield return new WaitForEndOfFrame();
                Save("BossOpen");
                view.Target(game.Boss);
                view.Advance(.9f);
                Check(game.Boss.Health==36,"Boss unlocked");
                view.Advance(1.2f);
                view.StartBattle(1824,CaptureRules);
                game=view.Game;
                game.Hand.Add(Card.Scout);
                view.Issue(game.Hand.Count-1);
                yield return new WaitForEndOfFrame();
                Save("Scout");
                Debug.Log("PASS targeting, cancel, protected boss, flank hit and center break");
                Debug.Log("PASS solo start, summon, removal, sortie, hit, input lock, return, enemy turn, rewards and cavalry");
            }
            Application.Quit();
        }

        IEnumerator DragClip(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            Vector2 from=view.HandRect(0,view.HandTop).center;
            Vector2 to=view.TargetRect(view.Game.Center).center;
            for(int frame=0;frame<50;frame++) {
                if(frame==1) view.HandlePointer(EventType.MouseDown,from);
                if(frame>=2 && frame<=17) view.HandlePointer(EventType.MouseDrag,
                    Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,(frame-1)/16f)));
                if(frame==24) view.HandlePointer(EventType.MouseUp,to);
                if(frame>24) view.Advance(1f/24);
                yield return new WaitForEndOfFrame();
                Save("Aim"+frame.ToString("D2"));
            }
            view.StartBattle(1824,CaptureRules);
        }

        static void FinishMarch(Jieting view)
        {
            for(int i=0;i<4 && view.Field.Moving;i++) view.Advance(view.Field.ReturnIn+.001f);
            Check(!view.Field.Moving,"All attackers returned");
        }

        static void AdvanceToBoss(Jieting view)
        {
            var field=view.Field;
            for(int i=0;i<3 && field.Moving && field.Attacker!=Slot.Boss;i++)
                view.Advance(field.ReturnIn+.001f);
            Check(field.Moving && field.Attacker==Slot.Boss,"Commander takes the final sortie");
        }

        static void LoadPack(Jieting view,string code,int count,bool bandits=false)
        {
            Check(view.LoadCode(code),"Load encounter");
            for(int tick=0;tick<500 && view.Replaying;tick++) view.Advance(.43f);
            Check(!view.Replaying && (bandits ? view.Game.Bandits && view.Field.VisibleBandits==count :
                view.Game.WolfPack && view.Field.VisibleWolves==count),"Encounter formation "+code);
            Check(view.ShowsTerrain(bandits ? "BanditPass" : "WolfForest"),"Encounter terrain "+code);
            Check(view.Field.EnemiesOnGround,"Back rank above open ground: "+code);
            foreach(var a in view.Game.Enemies) foreach(var b in view.Game.Enemies)
                if(a.Alive && b.Alive && a!=b)
                    Check(!view.EnemyHitArea(a).Overlaps(view.EnemyHitArea(b)),"Encounter targets overlap");
        }

        IEnumerator CheckChangpingTerrain(Jieting view)
        {
            view.PreviewClock=true;
            foreach(bool accept in new[]{false,true}) {
                string code=ChangpingProposal+(accept?"H1X":"H2X")+"C0XR0X";
                string scene=accept?"ZhaoKuoSortie":"LianPoFort";
                Check(view.LoadCode(code),"Replay to "+scene);
                for(int i=0;i<2000 && view.Replaying;i++) view.Advance(.65f);
                Check(!view.Replaying && view.Run.ReplayCode==code && view.Run.Current==Room.Boss &&
                    view.Game.Boss.Name==(accept?"赵括":"廉颇") && view.ShowsTerrain(scene),
                    "Changping terrain matches the chosen commander");
                Check(view.Field.EnemiesOnGround,"Changping back rank on ground");
                yield return new WaitForSecondsRealtime(1.6f);
                yield return new WaitForEndOfFrame();
                Save(scene);
                view.EndTurn();
                AdvanceToBoss(view);
                Check(view.Field.Buffing==!accept,"First action matches commander");
                view.Advance((Battlefield.Contact+.08f)/view.Field.ActionSpeed);
                yield return new WaitForEndOfFrame();
                Save(scene+"Action");
                FinishMarch(view);
            }
            view.StartBattle(1824,CaptureRules);
            Check(view.ShowsTerrain("Field"),"Changping art stays in Changping");
            Debug.Log("PASS both Changping terrains, decision replays and first actions");
        }

        IEnumerator CheckTerrain(Jieting view)
        {
            view.PreviewClock=true;
            // Alternate encounters and include both mystery-room and direct battles.
            LoadPack(view,"SC13-2-R0X",3);
            yield return new WaitForSecondsRealtime(1.55f);
            yield return new WaitForEndOfFrame();
            Save("WolfForestSmall");
            LoadPack(view,"SC13-4-R0X",3,true);
            yield return new WaitForSecondsRealtime(1.55f);
            yield return new WaitForEndOfFrame();
            Save("BanditPassSmall");
            LoadPack(view,"SC13-82-R0XP3XP30E0XP0XP01C0XR0X",3);
            yield return new WaitForSecondsRealtime(1.55f);
            yield return new WaitForEndOfFrame();
            Save("WolfForestElite");
            view.EndTurn();
            AdvanceToBoss(view);
            view.Advance(Battlefield.Contact+.28f);
            yield return new WaitForEndOfFrame();
            Save("WolfForestCall");
            FinishMarch(view);
            LoadPack(view,"SC13-44-R0XP3XP33E0XP3XP13C0XR0X",3,true);
            yield return new WaitForSecondsRealtime(1.55f);
            yield return new WaitForEndOfFrame();
            Save("BanditPassElite");
            view.EndTurn();
            view.Advance(view.Field.ReturnIn+.001f);
            view.Advance((Battlefield.Contact+.02f)/view.Field.ActionSpeed);
            yield return new WaitForEndOfFrame();
            Save("BanditPassAttack");
            FinishMarch(view);
            view.StartBattle(1824,CaptureRules);
            Check(view.ShowsTerrain("Field"),"Return to regular terrain");
            Debug.Log("PASS forest and pass, skirmish, elite, mystery, replay and restored camp");
        }

        static void CheckRecruitOrder(Jieting view,string code,Card card,int damage,int hits)
        {
            JumpToStory(view,code);
            var g=view.Game;
            int hp=g.Center.Health;
            Check(g.Riders.Count==1 && g.Riders[0].JustSummoned && g.PreviewAttack(card,g.Center)==damage,
                "Preview fresh cavalry order: "+card);
            view.Issue(g.Hand.IndexOf(card));
            view.Target(g.Center);
            view.Advance(.65f);
            Check(view.Field.Moving && view.Field.SquadTravel(0)>.75f && g.Center.Health==hp,
                "Fresh squad rides out before contact: "+card);
            view.Advance(.25f);
            Check(g.Center.Health==hp-damage && g.RiderImpacts[(int)Slot.Center].Hits==hits,
                "Fresh squad hits at contact: "+card);
            FinishMarch(view);
            Check(view.Field.SquadTravel(0)==0,"Fresh squad returns");
        }

        IEnumerator CheckTactics(Jieting view)
        {
            view.PreviewClock=true;
            CheckRecruitOrder(view,"SC32-257-R0XP3XP30C3XR0XP3XP1XE0XP4X",Card.MassCharge,4,1);
            CheckRecruitOrder(view,"SC32-257-R0XP3XP30C3XR0XP1XE0XP4X",Card.MassCharge,0,0);
            CheckRecruitOrder(view,"SC32-1196-R0XP3XP30C2XR0XP3XP1XE0XP0X",Card.Elite,2,2);
            Debug.Log("PASS fresh cavalry charge, zero-distance ride and double strike");
            const string shop="SC24-6158-R0XP3XP30C0XR0XP1XP1XP1XE0XP4XP3XP0XE0XP0XP3XP2XE0XP3XP2XP0XE0XP2XP3XP1XE0XP33C0XR0X";
            Check(view.LoadCode(shop),"Load randomized shop");
            for(int i=0;i<1500 && view.Replaying;i++) view.Advance(.35f);
            var c=view.Run;
            Check(!view.Replaying && c.Shopping && c.Stock.Count==11 && c.Merit==70 &&
                c.Stock[9].Tactic==Card.Draw && c.Stock[4].Consumable==Kit.Feint,"Three treasures, three kits, five cards");
            yield return new WaitForEndOfFrame();
            Save("RandomShop");
            view.PreviewShopCard(9);
            yield return new WaitForEndOfFrame();
            Save("ShopCard");
            view.Exchange(9);
            view.Exchange(4);
            view.Exchange(5);
            Check(c.Merit==0 && c.Deck.Count==11 && c.Supplies.Count==3 && !c.Buy(9),"Purchase one card and two kits");
            view.ContinueRoute();
            view.EnterRoom(0);
            var g=view.Game;
            Check(g.Deck.Contains(Card.Draw) && g.BossProtected && !g.CanTarget(Card.Strike,g.Boss),"Protected before feint");
            view.SwitchTab(Jieting.Tab.Kits);
            view.ChooseKit(2);
            yield return new WaitForEndOfFrame();
            Save("BattleKits");
            view.CancelSelection();
            view.HandlePointer(EventType.MouseDown,view.KitSlot(1).center);
            view.HandlePointer(EventType.MouseUp,view.Arena.center);
            Check(g.BypassCenter && g.CanTarget(Card.Strike,g.Boss) && c.Supplies.Count==2,"Drag feint");
            view.Issue(0);
            view.Target(g.Boss);
            view.Advance(.53f);
            Check(view.Field.EnemyPosition(Slot.Center).x>480 && g.Boss.Health==12,"Center clears the lane");
            yield return new WaitForEndOfFrame();
            Save("FeintPass");
            view.Advance(.32f);
            Check(g.Center.Health==3 && g.Boss.Health==10,"Contact reaches the boss only");
            yield return new WaitForEndOfFrame();
            Save("FeintHit");
            FinishMarch(view);
            Check(Mathf.Abs(view.Field.EnemyPosition(Slot.Center).x-360)<1,"Center returns");
            view.EndTurn();
            FinishMarch(view);
            Check(g.BossProtected && !g.CanTarget(Card.Strike,g.Boss) && RunAction.TryRead(c.ReplayCode,out _,out _),
                "Feint expires after one turn and purchase replays");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS random shop, card purchase, new kits, feint sidestep and replay");
        }

        IEnumerator CheckNewTreasures(Jieting view)
        {
            view.PreviewClock=true;
            Check(view.LoadCode("SC23-7-R0XP3XP30E0XP0XP21E0XP0XP22C0XR0X"),"Open expanded shop");
            for(int i=0;i<500 && view.Replaying;i++) view.Advance(.35f);
            Check(!view.Replaying && view.Run.Shopping && view.Run.Equipment.Count==0,"All nine shop offers");
            yield return new WaitForEndOfFrame();
            Save("TreasureShop");
            const string opening="SC23-1014-R0XP1XP00P0XE0XP3XP11P0XE0XP0XP12C0XR0XC0XR0XP1XP1XP1XE0XP2XP3XP2XE0XP2XP2XP0XE0XP0XP0XP1XE0XP3XP2XP2XE0XP43C0XR0XP1XP1XP1XE0XP2XP3XP1XE0XP0XP3XP2XE0XC0XR0XP1XP00P0XE0XP0XP11C0XR0XB7XC0XR0X";
            Check(view.LoadCode(opening),"Replay to equipped battle");
            for(int i=0;i<1800 && view.Replaying;i++) view.Advance(.35f);
            var g=view.Game;
            Check(!view.Replaying && g.Hand.Count==7 && g.Grain==5 && g.Treasures.Count==3,"Seven cards and five grain");
            yield return new WaitForEndOfFrame();
            Save("TreasureOpening");
            view.SwitchTab(Jieting.Tab.Treasures);
            yield return new WaitForEndOfFrame();
            Save("NewTreasures");
            for(int i=0;i<3;i++) {
                view.SelectTreasure(i);
                Check(view.Inspecting && view.TreasureDescription==g.TreasureLabel(g.Treasures[i]),"New treasure details");
                yield return new WaitForEndOfFrame();
                Save("Treasure"+g.Treasures[i]);
                view.CloseInspection();
            }
            const string four=opening+"P1XP1XP1XP2X";
            Check(view.LoadCode(four),"Replay first four plays");
            for(int i=0;i<1800 && view.Replaying;i++) view.Advance(.35f);
            g=view.Game;
            Check(!view.Replaying && g.FifthCardFree && g.Grain==1 && g.Cost(Card.Charge)==0,"Free charge");
            yield return new WaitForEndOfFrame();
            Save("FreeFifth");
            view.Issue(1);
            view.Target(g.Center);
            Check(g.Pending==Card.Charge && !g.FifthCardFree && g.Grain==1 && g.Cost(Card.Charge)==2 &&
                g.ReplayCode==four+"P10" && RunAction.TryRead(g.ReplayCode,out _,out _),"Fifth attack costs zero once");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS extended shop, opening treasures, fifth card, selection and replay");
        }

        IEnumerator CheckDrops(Jieting view)
        {
            view.PreviewClock=true;
            const string win="SC22-3906-R0XP3XP30E0XP3XP02C0XR0XP1XP1XP1XE0XP1XP0XP2XE0XP1XP2XP2XE0XP3XP1XP1XE0XP0XP2XP2XE0XP33";
            Check(view.LoadCode(win),"Load double treasure victory");
            for(int tick=0;tick<1000 && view.Replaying;tick++) view.Advance(.35f);
            var run=view.Run;
            Check(!view.Replaying && run.ReplayCode==win && run.DroppedTreasures.Count==2 &&
                run.Owns(Treasure.Saddle) && run.Owns(Treasure.Bow) && run.DroppedKit==Kit.Rations &&
                !run.KitOverflow && run.Reward==50,"Independent double treasure and kit drops");
            yield return new WaitForEndOfFrame();
            Save("DropsElite");
            foreach(var item in run.DroppedTreasures) view.CheckItemHold(new Offer(item,0));
            view.CheckItemHold(new Offer(run.DroppedKit.Value,0));
            Check(run.ReplayCode==win && run.CardRewards.Count>0,"Reading drops keeps the reward choice open");
            view.ContinueRoute();
            view.EnterRoom(0);
            Check(run.Shopping && run.ShowOffer(0) && !run.ShowOffer(1) && !run.ShowOffer(2) &&
                run.Supplies.Count==1 && run.SupplyCapacity==3,"Quartermaster excludes owned equipment");
            yield return new WaitForEndOfFrame();
            Save("DropsShop");
            view.Exchange(0);
            Check(!run.ShowOffer(0) && run.Merit==20,"Last available treasure purchased");
            view.ContinueRoute();
            view.EnterRoom(0);
            var g=view.Game;
            Check(g.Distance==1 && g.Morale==1 && g.FormationBonus==2 && g.Bag.Count==1 &&
                g.Bag[0]==Kit.Rations && RunAction.TryRead(run.ReplayCode,out _,out _),"Carry drops and purchase");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS double treasure, independent kit, filtered stock, carry and replay");
        }

        IEnumerator CheckDialogs(Jieting view)
        {
            bool previous=view.PreviewClock;
            view.PreviewClock=true;
            view.StartCampaign(1234567890);
            view.CheckOptionsReturn("返回行军图");
            view.OpenRestart();
            yield return new WaitForEndOfFrame();
            Save("DialogRestart");
            string beforeReplay=view.Run.ReplayCode;
            bool wasOnMap=view.Run.OnMap;
            view.OpenReplayTools();
            yield return new WaitForEndOfFrame();
            Save("DialogReplay");
            view.CloseDialog();
            Check(view.Run.ReplayCode==beforeReplay && view.Run.OnMap==wasOnMap,"Replay panel is read only");
            view.StartBattle(1824,CaptureRules);
            string before=view.Game.ReplayCode;
            view.OpenOptions();
            yield return new WaitForEndOfFrame();
            Save("BattleOptions");
            view.CheckOptionsReturn();
            view.OpenHelp();
            view.EndTurn();
            yield return new WaitForEndOfFrame();
            Save("DialogHelp");
            view.CloseDialog();
            view.CheckHandCardReturn();
            Check(view.Game.ReplayCode==before && !view.Field.Moving,"No battle input through dialogs");
            for(int i=0;i<24 && view.Game.State==Phase.Command;i++) {
                view.EndTurn();
                FinishMarch(view);
            }
            view.Advance(4f);
            Check(view.Game.State==Phase.Overrun,"Defeat panel");
            yield return new WaitForEndOfFrame();
            Save("DialogDefeat");
            const string win="SC20-34-R0XP3XP30";
            JumpToStory(view,win);
            view.PreviewReward(1);
            yield return new WaitForEndOfFrame();
            Save("DialogReward");
            Check(view.Run.ReplayCode==win,"Reward preview is read only");
            view.ClaimReward();
            Check(view.Run.ReplayCode==win+"C2X","Claim selected reward directly");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=previous;
            Debug.Log("PASS dialogs, input lock, defeat, replay and reward selection");
        }

        IEnumerator CheckRewards(Jieting view)
        {
            view.PreviewClock=true;
            const string win="SC20-34-R0XP3XP30";
            Check(view.LoadCode(win),"Replay to reward panel");
            for(int i=0;i<200 && view.Replaying;i++) view.Advance(.25f);
            var c=view.Run;
            Check(!view.Replaying && c.CardRewards.Count==4 && c.CardRewards[1]==Card.Tiger &&
                c.ReplayCode==win && c.Reward==20 && c.Deck.Count==10,"Preview four rewards before claiming");
            view.PreviewReward(1);
            yield return new WaitForEndOfFrame();
            Save("CardRewards");
            view.OpenRunDeck();
            Check(view.Inspecting && view.VisiblePile.Count==10 && c.ReplayCode==win,"Deck preview is read-only");
            yield return new WaitForEndOfFrame();
            Save("RewardDeck");
            view.CloseInspection();
            view.ClaimReward();
            Check(c.Deck.Count==11 && c.Deck[10]==Card.Tiger && c.OnMap && c.Merit==20 &&
                c.ReplayCode==win+"C2X","Claim exactly the selected card");
            yield return new WaitForEndOfFrame();
            Save("RewardClaimed");
            view.OpenRunDeck();
            var node=view.MapPoint(c.Row+1,0);
            view.MapInput(EventType.ScrollWheel,node,-4);
            view.MapInput(EventType.MouseDown,node);
            view.MapInput(EventType.MouseUp,node);
            Check(view.Inspecting && view.VisiblePile.Count==11 && c.OnMap && c.ReplayCode==win+"C2X" &&
                view.MapPoint(c.Row+1,0)==node,"Map deck includes reward and blocks route input");
            yield return new WaitForEndOfFrame();
            Save("MapDeck");
            view.CloseInspection();
            view.EnterRoom(0);
            Check(view.Game.Deck.Contains(Card.Tiger) && view.Game.Hand.Count==5,"Reward joins shuffled deck");
            var next=c.ReplayCode;
            Check(view.LoadCode(next),"Load claim and next battle");
            for(int i=0;i<300 && view.Replaying;i++) view.Advance(.4f);
            Check(!view.Replaying && view.Run.Deck.Count==11 && view.Game.Deck.Contains(Card.Tiger) &&
                view.Run.ReplayCode==next,"Replay rebuilds reward");
            view.EndTurn();
            FinishMarch(view);
            view.Advance(1.3f);
            Check(view.Game.Hand.Contains(Card.Tiger),"New card can be drawn in the next battle");
            yield return new WaitForSecondsRealtime(2.4f);
            yield return new WaitForEndOfFrame();
            Save("RewardDrawn");
            Check(view.LoadCode("SC20-51-R0XP3XP30"),"Load alternate choices");
            for(int i=0;i<200 && view.Replaying;i++) view.Advance(.3f);
            view.PreviewReward(3);
            yield return new WaitForEndOfFrame();
            Save("RewardSkip");
            view.ContinueRoute();
            Check(view.Run.OnMap && view.Run.Deck.Count==10 && view.Run.Merit==20 &&
                view.Run.CardRewards.Count==0,"Skip keeps other rewards");
            const string lead="SC36-337-R0XP3XP30";
            JumpToStory(view,lead);
            view.PreviewReward(2);
            Check(view.Run.CardRewards[2]==Card.LeadCharge,"Lead Charge in regular rewards");
            yield return new WaitForEndOfFrame();
            Save("LeadChargeReward");
            JumpToStory(view,lead+"C3XR0XE0X");
            var battle=view.Game;
            Check(battle.Hand[4]==Card.LeadCharge,"Draw Lead Charge");
            yield return new WaitForEndOfFrame();
            Save("LeadChargeHand");
            int morale=battle.Morale, grain=battle.Grain;
            view.Issue(4);
            Check(!view.Targeting && battle.Morale==morale+2 && battle.Grain==grain-2 &&
                battle.Discard.Contains(Card.LeadCharge),"Lead Charge resolves without a target");
            yield return new WaitForEndOfFrame();
            Save("LeadChargePlayed");
            JumpToStory(view,lead+"C3XR0XE0XP4X");
            Check(view.Game.Morale==morale+2 && view.Game.Grain==grain-2,"Replay Lead Charge");
            const string raid="SC37-467-R0XP3XP30";
            JumpToStory(view,raid);
            view.PreviewReward(3);
            Check(view.Run.CardRewards[3]==Card.LongRaid,"Long Raid in regular rewards");
            yield return new WaitForEndOfFrame();
            Save("LongRaidReward");
            JumpToStory(view,raid+"C4XR0XE0XP3X");
            battle=view.Game;
            Check(battle.Hand[0]==Card.LongRaid && battle.Distance==1,"Raid after Retreat");
            yield return new WaitForEndOfFrame();
            Save("LongRaidHand");
            view.Issue(0);
            Check(!view.Targeting && battle.Distance==2 && battle.Grain==1 &&
                battle.Discard.Contains(Card.LongRaid),"Double distance without targeting");
            yield return new WaitForEndOfFrame();
            Save("LongRaidPlayed");
            JumpToStory(view,raid+"C4XR0XE0XP3XP0X");
            Check(view.Game.Distance==2 && view.Game.Grain==1,"Replay Long Raid");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS four cards, preview, run deck, take, draw, skip and replay");
        }

        IEnumerator CheckRouted(Jieting view)
        {
            view.PreviewClock=true;
            view.StartCampaign(35,"SC19");
            view.EnterRoom(0);
            var g=view.Game;
            var field=view.Field;
            var left=g.Enemies[(int)Slot.Left];
            Check(g.Routed && field.SingleUnits && left.SpreadingRumor && g.Center.Attacking &&
                !view.EnemyHitArea(left).Overlaps(view.EnemyHitArea(g.Center)),"Independent routed soldiers");
            yield return new WaitForEndOfFrame();
            Save("Routed");
            var home=field.EnemyPosition(Slot.Left);
            view.EndTurn();
            view.Advance(.36f);
            Check(field.Rumor && g.Morale==0 && g.Health==20,"No effect before shout");
            view.Advance(.1f);
            Check(g.Morale==-1 && g.Health==20 && g.Damage(2)==1 &&
                Vector2.Distance(home,field.EnemyPosition(Slot.Left))<6,"Rumor stationary, morale loss");
            yield return new WaitForEndOfFrame();
            Save("RoutedRumor");
            view.Advance(field.ReturnIn+.01f);
            view.Advance(.43f);
            Check(!field.Stationary && field.Attacker==Slot.Center && g.Health==19 &&
                field.EnemyPosition(Slot.Center).y>home.y+150,"Second soldier attacks");
            yield return new WaitForEndOfFrame();
            Save("RoutedAttack");
            FinishMarch(view);
            Check(g.Round==2 && g.Incoming==2 && g.Morale==-1,"Refresh both intents");
            Check(view.LoadCode(g.ReplayCode),"Load mixed intents replay");
            for(int i=0;i<200 && view.Replaying;i++) view.Advance(.31f);
            Check(!view.Replaying && view.Game.Health==19 && view.Game.Morale==-1 &&
                view.Game.Incoming==2,"Replay independent intents");
            view.StartCampaign(72,"SC19");
            view.EnterRoom(0);
            view.EndTurn();
            FinishMarch(view);
            Check(view.Game.Morale==-2 && view.Game.Health==20,"Two rumors stack");
            view.StartCampaign(52,"SC19");
            view.EnterRoom(0);
            g=view.Game;
            Check(g.Center.SpreadingRumor && g.NextAttacker==g.Center,"Solo routed soldier");
            yield return new WaitForEndOfFrame();
            Save("RoutedSolo");
            view.Issue(g.Hand.IndexOf(Card.Retreat));
            view.Issue(g.Hand.IndexOf(Card.Charge));
            view.Target(g.Center);
            view.Advance(.91f);
            Check(g.State==Phase.Held && view.Run.Reward==20 && g.Morale==0,"Kill prevents rumor");
            yield return new WaitForEndOfFrame();
            Save("RoutedDefeat");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS routed soldiers, rumor, attack, stacking, defeat, reward and replay");
        }

        IEnumerator CheckZhao(Jieting view)
        {
            view.PreviewClock=true;
            view.StartCampaign(8,"SC18");
            view.EnterRoom(0);
            var g=view.Game;
            var field=view.Field;
            Check(g.ZhaoScouts && g.FullRanks && g.Center.Preparing && g.Incoming==0,"Three scouts");
            yield return new WaitForEndOfFrame();
            Save("ZhaoScouts");
            view.EndTurn();
            FinishMarch(view);
            view.Advance(.1f);
            Check(g.Round==2 && g.Center.Guard==1 && g.Center.Fleeing && !g.EnemyActs,"Scout shields and flight");
            yield return new WaitForEndOfFrame();
            Save("ZhaoShields");
            view.EndTurn();
            view.Advance(.37f);
            Check(field.EnemiesOnGround,"Scouts retreat on the ground");
            Check(g.State==Phase.Escaped && field.Falling && view.Run.Reward==0 &&
                view.Run.ScoutPenaltyBattles==3,"Scouts report back");
            yield return new WaitForEndOfFrame();
            Save("ZhaoFlight");
            view.Advance(1);
            yield return new WaitForEndOfFrame();
            Save("ZhaoEscaped");
            string next=g.ReplayCode+"C0XR0X";
            view.ContinueRoute();
            yield return new WaitForEndOfFrame();
            Save("ZhaoPenalty");
            Check(view.LoadCode(next),"Load scout consequences");
            for(int tick=0;tick<200 && view.Replaying;tick++) view.Advance(.25f);
            Check(!view.Replaying && view.Game.FormationBonus==-1 && view.Run.ScoutPenaltyBattles==2,"Replay penalty");

            view.StartCampaign(6,"SC18");
            view.EnterRoom(0);
            g=view.Game;
            Check(g.ZhaoVanguard && g.FullRanks && g.Incoming==0,"Three mounted squads");
            float start=field.EnemyPosition(Slot.Center).y;
            yield return new WaitForEndOfFrame();
            Save("ZhaoVanguard");
            view.EndTurn();
            view.Advance(.54f);
            yield return new WaitForEndOfFrame();
            Save("ZhaoRetreat");
            FinishMarch(view);
            view.EndTurn();
            FinishMarch(view);
            view.Advance(.1f);
            Check(g.Round==3 && g.Incoming==24 && field.EnemyPosition(Slot.Center).y<start-45,
                "Four distance per squad");
            yield return new WaitForEndOfFrame();
            Save("ZhaoReady");
            Check(field.EnemiesOnGround,"Outer horses on ground at maximum distance");
            view.EndTurn();
            view.Advance(.43f);
            Check(field.Attacker==Slot.Left && g.Health==12 && field.EnemyPosition(Slot.Left).y>start,
                "Left squad charges first");
            yield return new WaitForEndOfFrame();
            Save("ZhaoCharge");
            FinishMarch(view);
            Check(g.State==Phase.Overrun && RunAction.TryRead(g.ReplayCode,out _,out _),"Three charges and replay");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS Zhao scouts, escape, three-battle penalty, cavalry retreat, charge and replay");
        }

        IEnumerator CheckTiger(Jieting view)
        {
            view.PreviewClock=true;
            const string route="SC17-8-R0XP00E0XP01E0XP22C0XR0X";
            Check(view.LoadCode(route),"Load tiger encounter");
            for(int tick=0;tick<600 && view.Replaying;tick++) view.Advance(.38f);
            var g=view.Game;
            Check(!view.Replaying && g.Boss.IsTiger && view.Field.Forest && view.Run.Current==Room.Elite &&
                g.CanTarget(Card.Strike,g.Boss) && g.Morale==0,"Single tiger in the forest");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return new WaitForEndOfFrame();
            Save("FierceTiger");
            view.EndTurn();
            view.Advance(.68f);
            Check(g.Health==20 && g.Deck.Count==5 && view.Field.Attacker==Slot.Boss,"No wounds before landing");
            yield return new WaitForEndOfFrame();
            Save("TigerLeap");
            view.Advance(.2f);
            Check(g.Health==18 && g.Hand[1]==Card.Wound && g.Hand[3]==Card.Wound &&
                g.Morale==-2 && g.Damage(2)==1 && g.Damage(9)==5,"Wound hand and reduced damage");
            yield return new WaitForEndOfFrame();
            Save("TigerBite");
            FinishMarch(view);
            yield return new WaitForSecondsRealtime(2.3f);
            yield return new WaitForEndOfFrame();
            Save("TigerWounds");
            view.Issue(1);
            view.HandlePointer(EventType.MouseDown,view.HandRect(3,view.HandTop).center);
            view.HandlePointer(EventType.MouseUp,view.Arena.center);
            Check(!view.Targeting && !view.Field.Moving && g.ReplayCode==route+"E0X" &&
                g.Hand.Count==5 && g.Grain==3,"Cannot play a wound by tapping or dragging");
            view.SwitchTab(Jieting.Tab.Kits);
            view.ChooseKit(0);
            view.Issue(1);
            Check(g.Morale==-1 && g.Hand.Count==7 && g.Hand[2]==Card.Wound,"Discard a wound to restore morale");
            view.Issue(0);
            view.Target(g.Boss);
            view.Advance(2.1f);
            Check(g.Boss.Health==13,"Reduced strike at negative morale");
            string code=g.ReplayCode;
            foreach(float dt in new[]{.08f,2.7f}) {
                Check(view.LoadCode(code),"Replay tiger battle");
                for(int tick=0;tick<700 && view.Replaying;tick++) view.Advance(dt);
                Check(!view.Replaying && view.Game.Boss.Health==13 && view.Game.Morale==-1 &&
                    view.Game.ReplayCode==code,"Deterministic tiger wounds and hit");
            }
            Debug.Log("PASS tiger encounter, contact, wound cards, morale, discard and replay");
        }

        IEnumerator CheckBear(Jieting view)
        {
            view.PreviewClock=true;
            const string route="SC16-1-R0XP3XP30E0XP1XP11C0XR0X";
            Check(view.LoadCode(route),"Load bear encounter");
            for(int tick=0;tick<500 && view.Replaying;tick++) view.Advance(.35f);
            var g=view.Game;
            var field=view.Field;
            Check(!view.Replaying && g.Boss.IsBear && field.Forest && !g.Center.Alive &&
                view.Run.Current==Room.Elite && g.CanTarget(Card.Strike,g.Boss),"Single bear");
            yield return new WaitForSecondsRealtime(1.6f);
            yield return new WaitForEndOfFrame();
            Save("GiantBear");
            view.EndTurn();
            view.Advance(.71f);
            Check(field.Attacker==Slot.Boss && g.Health==20 && !g.Stunned,"Wind-up before contact");
            yield return new WaitForEndOfFrame();
            Save("BearRise");
            view.Advance(.18f);
            Check(g.Health==18 && g.Stunned,"Stun on bear swipe");
            yield return new WaitForEndOfFrame();
            Save("BearSwipe");
            FinishMarch(view);
            view.Advance(20);
            Check(g.Round==2 && g.Stunned && g.Hand.Count==5 && g.ReplayCode==route+"E0X","No forced pass");
            yield return new WaitForSecondsRealtime(2.3f);
            yield return new WaitForEndOfFrame();
            Save("BearStun");
            for(int i=0;i<g.Hand.Count;i++) {
                view.Issue(i);
                view.HandlePointer(EventType.MouseDown,view.HandRect(i,view.HandTop).center);
                view.HandlePointer(EventType.MouseUp,view.TargetRect(g.Boss).center);
            }
            Check(!view.Targeting && !field.Moving && g.Hand.Count==5 && g.Grain==3 &&
                g.ReplayCode==route+"E0X","Stun locks taps and swipes");
            view.SwitchTab(Jieting.Tab.Kits);
            yield return new WaitForEndOfFrame();
            Save("BearKits");
            view.ChooseKit(0);
            Check(view.Discarding,"Stun allows a discard kit");
            view.Issue(0);
            Check(g.Hand.Count==7 && g.Stunned && g.Round==2 && g.Bag.Count==1,"Discard and draw during stun");
            for(int i=0;i<g.Hand.Count;i++) Check(g.Blocked(i)==Battle.StunNotice,"New cards still locked");
            view.EndTurn();
            FinishMarch(view);
            Check(!g.Stunned && g.Health==16 && g.Round==3 && g.Blocked(0)==null,"No repeated stun");
            string code=g.ReplayCode;
            foreach(float dt in new[]{.08f,2.7f}) {
                Check(view.LoadCode(code),"Replay kit while stunned");
                for(int tick=0;tick<600 && view.Replaying;tick++) view.Advance(dt);
                Check(!view.Replaying && view.Game.Health==16 && !view.Game.Stunned && view.Game.Round==3 &&
                    view.Game.ReplayCode==code,"Consistent recovery");
            }
            Debug.Log("PASS giant bear contact, card locks, kits, manual end, stun immunity and replay");
        }

        IEnumerator CheckMarauders(Jieting view)
        {
            view.PreviewClock=true;
            view.StartCampaign(2,"SC17");
            view.EnterRoom(0);
            var g=view.Game;
            var field=view.Field;
            var left=g.Enemies[(int)Slot.Left];
            var right=g.Enemies[(int)Slot.Right];
            var center=g.Center;
            Check(g.Marauders && g.Leaderless && g.FullRanks && g.Incoming==3 && field.SingleUnits,
                "Three marauders");
            yield return new WaitForEndOfFrame();
            Save("Marauders");
            view.Issue(g.Hand.IndexOf(Card.Strike));
            view.Target(center);
            view.Advance(.9f);
            view.Advance(1.3f);
            Check(!center.Alive && left.Summoning && right.Summoning,"Both initially call for help");
            yield return new WaitForEndOfFrame();
            Save("MarauderIntents");
            view.EndTurn();
            view.Advance(.6f);
            Check(field.Summoning && field.Attacker==Slot.Left && !center.Alive,"Left calls first");
            view.Advance(.42f);
            Check(g.Center!=center && g.Center.JustSummoned && !g.Center.Attacking && right.Attacking &&
                g.NextAttacker==right && g.Health==20,"Right changes action as reinforcement arrives");
            view.Advance(.54f);
            yield return new WaitForEndOfFrame();
            Save("MarauderCall");
            view.Advance(field.ReturnIn+.01f);
            Check(!field.Summoning && field.Attacker==Slot.Right,"Skip new center");
            view.Advance((Battlefield.Contact+.04f)/field.ActionSpeed);
            yield return new WaitForEndOfFrame();
            Save("MarauderThrust");
            FinishMarch(view);
            Check(g.Health==19 && g.Round==2 && g.Incoming==3 && g.Center.Attacking,"One strike then full ranks");
            string code=g.ReplayCode;
            foreach(float dt in new[]{.053f,2.35f}) {
                Check(view.LoadCode(code),"Marauder replay");
                for(int i=0;i<500 && view.Replaying;i++) view.Advance(dt);
                Check(!view.Replaying && view.Game.ReplayCode==code && view.Game.FullRanks &&
                    view.Game.Health==19 && view.Game.Round==2,"Summon is independent of frame rate");
                view.EndTurn();
                FinishMarch(view);
                Check(view.Game.Health==16,"New marauder acts next round");
            }
            Debug.Log("PASS marauder summon, skipped arrival, intent switch, full attacks and replay");
        }

        IEnumerator CheckThief(Jieting view)
        {
            view.PreviewClock=true;
            view.StartCampaign(1,"SC14");
            view.EnterRoom(0);
            var g=view.Game;
            var field=view.Field;
            Check(g.ThiefEncounter && g.Center.IsBarricade && field.SingleUnits &&
                !view.EnemyHitArea(g.Center).Overlaps(view.EnemyHitArea(g.Boss)),"Thief behind barricade");
            yield return new WaitForEndOfFrame();
            Save("Thief");
            Check(field.EnemiesOnGround,"Thief on pass floor");
            var post=field.EnemyPosition(Slot.Center);
            view.EndTurn();
            view.Advance(.39f);
            Check(field.Attacker==Slot.Boss && field.EnemyPosition(Slot.Center)==post &&
                field.EnemyPosition(Slot.Boss).x<post.x-95,"Thief runs around immobile spikes");
            yield return new WaitForEndOfFrame();
            Save("ThiefRun");
            view.Advance(.48f);
            Check(g.Health==19 && g.StolenCard==Card.Guard && g.Boss.EscapeRounds==3,"Steal at contact");
            yield return new WaitForEndOfFrame();
            Save("ThiefHit");
            FinishMarch(view);
            yield return new WaitForSecondsRealtime(2.2f);
            yield return new WaitForEndOfFrame();
            Save("ThiefLoot");
            for(int i=2;i>=0;i--) {
                Check(!g.EnemyActs && g.State==Phase.Command,"Three full turns");
                view.EndTurn();
                Check(g.Boss.EscapeRounds==i && !field.Moving && g.Health==19,"No further strikes");
            }
            Check(g.State==Phase.Escaped && field.Falling && view.Run.Reward==0 &&
                view.Run.Deck.Count==9,"Escape without victory");
            view.Advance(.43f);
            yield return new WaitForEndOfFrame();
            Save("ThiefFlee");
            Check(field.EnemiesOnGround,"Thief escapes below the cliffs");
            view.Advance(1);
            yield return new WaitForEndOfFrame();
            Save("ThiefEscaped");
            string next=g.ReplayCode+"C0XR0X";
            foreach(float dt in new[]{.07f,2.5f}) {
                Check(view.LoadCode(next),"Load getaway");
                for(int tick=0;tick<500 && view.Replaying;tick++) view.Advance(dt);
                Check(!view.Replaying && view.Run.Row==2 && view.Run.Merit==0 && view.Run.Deck.Count==9 &&
                    view.Game.Hand.Count+view.Game.Deck.Count==9 && !view.Game.Deck.Contains(Card.Guard),
                    "Permanent loss and route after escape");
            }
            Check(view.LoadCode("SC14-1-R0XE0XP0XP20E0XP3XP20E0XP2XP23"),"Load recovery");
            for(int tick=0;tick<500 && view.Replaying;tick++) view.Advance(.31f);
            Check(!view.Replaying && view.Game.State==Phase.Held && view.Run.Reward==20 &&
                view.Run.Deck.Count==10 && view.Game.StolenCard==Card.Guard,"Last turn recovery");
            yield return new WaitForEndOfFrame();
            Save("ThiefRecovered");
            Debug.Log("PASS thief contact, stationary obstacle, escape, recovery and persistent deck replays");
        }

        IEnumerator CheckVictory(Jieting view)
        {
            view.PreviewClock=true;
            view.StartCampaign(11,"SC17");
            view.EnterRoom(0);
            var g=view.Game;
            Check(g.Boss.Name=="斥候","Scout encounter");
            for(int i=0;i<10;i++) {
                view.EndTurn();
                FinishMarch(view);
                Check(g.State==Phase.Command && g.Round==i+2 && g.Boss.Alive &&
                    view.Run.Reward==0 && !view.Run.Continue(),"No passive clear");
            }
            Check(g.Treasures.Count==3 && view.LoadCode(g.ReplayCode),"Replay long encounter");
            for(int tick=0;tick<500 && view.Replaying;tick++) view.Advance(.43f);
            g=view.Game;
            Check(!view.Replaying && g.Round==11 && g.State==Phase.Command,"Replay remains in combat");
            yield return new WaitForSecondsRealtime(2.5f);
            yield return new WaitForEndOfFrame();
            Save("VictoryRound11");
            for(int i=0;i<6 && g.State==Phase.Command;i++) {
                int strike=g.Hand.IndexOf(Card.Strike);
                if(strike>=0) {
                    view.Issue(strike);
                    view.Target(g.Boss);
                    view.Advance(.9f);
                    view.Advance(1.2f);
                }
                if(g.State==Phase.Command) {
                    view.EndTurn();
                    FinishMarch(view);
                }
            }
            Check(g.State==Phase.Held && !g.Boss.Alive && view.Run.Reward==20,"Kill after extended battle");
            yield return new WaitForEndOfFrame();
            Save("VictoryKill");
            Debug.Log("PASS no survival victory, round 11 loot, replay and kill-only rewards");
        }

        IEnumerator CheckBandits(Jieting view)
        {
            view.PreviewClock=true;
            LoadPack(view,"SC13-4-R0X",3,true);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return new WaitForEndOfFrame();
            Save("BanditSmall");
            var field=view.Field;
            view.Issue(view.Game.Hand.IndexOf(Card.Cavalry));
            view.EndTurn();
            view.Advance((Battlefield.Contact+.02f)/field.ActionSpeed);
            Check(view.Game.Riders.Count==0 && view.Game.Health==20 && field.Attacker==Slot.Left,"First blade hits rider");
            view.Advance(Battlefield.BladeInterval/field.ActionSpeed);
            Check(view.Game.Health==19 && field.ReverseBlade,"Second blade reaches hero");
            FinishMarch(view);
            Check(view.Game.Health==15,"Slow frames resolve every strike");

            const string elite="SC13-70-R0XP3XP33E0XP1XP03C0XR0X";
            LoadPack(view,elite,3,true);
            var g=view.Game;
            yield return new WaitForSecondsRealtime(1.6f);
            yield return new WaitForEndOfFrame();
            Save("BanditElite");
            view.EndTurn();
            Check(field.Attacker==Slot.Boss && field.Buffing && g.Incoming==12,"Chief starts the turn");
            for(int i=0;i<=100;i++) {
                if(i>0) view.Advance(.05f);
                yield return new WaitForEndOfFrame();
                Save("BanditAction"+i.ToString("D3"));
                if(i==14) {
                    Check(g.Health==20 && g.Center.Morale==2 && g.Boss.Morale==2,"Buff before attacks");
                    Save("BanditRally");
                }
                if(i==40) Check(g.Health==17 && field.MultiStrike && !field.ReverseBlade,"First cut");
                if(i==49) Check(g.Health==14 && field.ReverseBlade,"Second cut");
            }
            Check(g.Health==8 && g.Round==2 && !field.Moving,"Four separate hits");
            LoadPack(view,g.ReplayCode,3,true);
            Check(view.Game.Health==8 && view.Game.Center.Morale==2 && view.Game.Incoming==20,"Replayed rally");
            LoadPack(view,"SC13-28-R0XP00E0XP41E0XP32C0XR0X",2,true);
            g=view.Game;
            view.Issue(g.Hand.IndexOf(Card.Strike));
            view.Target(g.Center);
            view.Advance(.9f);
            view.Advance(1.2f);
            Check(!g.Center.Alive && g.Boss.Attacking && !g.Boss.Inspiring,"Last follower defeated");
            view.EndTurn();
            view.Advance((Battlefield.Contact+.03f)/field.ActionSpeed);
            yield return new WaitForEndOfFrame();
            Save("BanditChief");
            Check(g.Health==19 && field.MultiStrike,"Chief first hit");
            FinishMarch(view);
            Check(g.Health==18 && g.Round==2,"Chief second hit");
            // A second round of unopposed rallies is lethal. Stop mid-combo.
            LoadPack(view,elite+"E0X",3,true);
            view.EndTurn();
            FinishMarch(view);
            Check(view.Game.State==Phase.Overrun && view.Game.Health==0,"Defeat locks further hits");
            Debug.Log("PASS rally, dual sabers, cavalry breakthrough, chief switch and replay");
        }

        IEnumerator CheckWolves(Jieting view)
        {
            view.PreviewClock=true;
            LoadPack(view,"SC11-12-R0X",2);
            LoadPack(view,"SC11-2-R0X",3);
            Check(view.Game.Leaderless,"No wolf king in a skirmish");
            yield return new WaitForSecondsRealtime(1.55f);
            yield return new WaitForEndOfFrame();
            Save("WolfSmall");
            const string elite="SC11-14-R0XP3XP30E0XP4XP31E0XP4XP22C0XR0X";
            LoadPack(view,elite,3);
            var g=view.Game;
            yield return new WaitForSecondsRealtime(1.55f);
            yield return new WaitForEndOfFrame();
            Save("WolfElite");
            view.EndTurn();
            for(int i=0;i<=98;i++) {
                if(i>0) view.Advance(1f/24);
                yield return new WaitForEndOfFrame();
                Save("WolfCall"+i.ToString("D2"));
                Check(view.Field.EnemiesOnGround,"Wolf reinforcement stays on grass");
                if(i==62) {
                    Check(view.Field.Summoning && g.Round==1 && g.Health==18,"Howl after attacks");
                    Save("WolfHowl");
                }
            }
            Check(!view.Field.Moving && g.Round==2 && g.Health==18 && g.Boss.Attacking &&
                view.Field.VisibleWolves==4 && g.Incoming==5,"Wolf joins without a free attack");
            Save("WolfReinforcement");
            view.EndTurn();
            AdvanceToBoss(view);
            Check(!view.Field.Summoning && g.Health==15,"New wolf attacks on second round");
            view.Advance(Battlefield.Contact+.03f);
            yield return new WaitForEndOfFrame();
            Save("WolfStrike");
            FinishMarch(view);
            Check(g.Health==13 && !g.SummonedSlot.HasValue,"King attacks instead of summoning twice");
            LoadPack(view,elite,3);
            g=view.Game;
            view.Issue(g.Hand.IndexOf(Card.Retreat));
            view.Issue(g.Hand.IndexOf(Card.Charge));
            view.Target(g.Center);
            view.Advance(.9f);
            view.Advance(1.2f);
            Check(!g.Center.Alive && view.Field.VisibleWolves==2,"Remove center wolf");
            view.EndTurn();
            FinishMarch(view);
            Check(g.SummonedSlot==Slot.Center && view.Field.VisibleWolves==3,"Reinforce a cleared center");
            LoadPack(view,g.ReplayCode,3);
            Check(view.Game.Center.Alive && view.Game.Round==2,"Replay wolf reinforcement");
            Debug.Log("PASS wolf packs, sequential bites, howl, reinforcement, king attack and replay");
        }

        IEnumerator CheckOrder(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(11,CaptureRules);
            var field=view.Field;
            var g=view.Game;
            var order=new[]{Slot.Left,Slot.Center,Slot.Right,Slot.Boss};
            int hits=0, hp=g.Health;
            view.EndTurn();
            for(int frame=0;frame<120 && field.Moving;frame++) {
                Slot slot=field.Attacker.Value;
                int before=g.Health;
                view.Advance(1f/24);
                if(before!=g.Health) {
                    Check(hits<4 && order[hits]==slot,"Left, center, right, boss contact order");
                    hits++;
                    Check(g.Round==(hits==4?2:1) && g.Health==hp-hits,"One damage per contact, one round");
                    Check(view.HeroHit.Trail==1,"Each hit starts a separate trail");
                    view.EndTurn();
                    Check(g.ReplayCode==CaptureRules+"-11-E0X","Orders locked between contacts");
                }
                foreach(var foe in g.Enemies) {
                    if(foe.Slot!=slot)
                        Check(Mathf.Abs(field.EnemyPosition(foe.Slot).y-field.EnemyFeet(foe.Slot).y)<.1f,
                            "Only one rank advances");
                    foreach(var other in g.Enemies) {
                        if(foe==other) continue;
                        Vector2 gap=view.EnemyBarPosition(foe.Slot)-view.EnemyBarPosition(other.Slot);
                        Check(Mathf.Abs(gap.x)>=182 || Mathf.Abs(gap.y)>=65,
                            $"Separate plates at frame {frame}: {foe.Slot}, {other.Slot}");
                    }
                }
                yield return new WaitForEndOfFrame();
                Save("Order"+frame.ToString("D3"));
            }
            Check(hits==4 && !field.Moving && g.Hand.Count==5,"Whole sequence and one fresh hand");
            view.StartBattle(11,CaptureRules);
            g=view.Game;
            g.Riders.Add(new Rider());
            view.EndTurn();
            float firstTarget=field.TargetY;
            view.Advance(.44f);
            Check(g.Riders.Count==0 && g.Health==hp,"First attacker defeats the rider");
            view.Advance(.56f);
            Check(field.Attacker==Slot.Center && field.TargetY>firstTarget,"Retarget hero after losing rider");
            FinishMarch(view);
            Check(g.Health==hp-3 && g.Round==2,"Remaining attackers hit hero");
            Debug.Log("PASS sequential sorties, separate plates, retarget, input lock and boss last");
        }

        IEnumerator CheckEnemyReactions(Jieting view)
        {
            view.PreviewClock=true;
            var field=view.Field;
            foreach(string scenario in new[]{"Block","Strike","Break","Boss","Fall"}) {
                view.StartBattle(1824,CaptureRules);
                var game=view.Game;
                var unit=game.Center;
                if(scenario=="Boss" || scenario=="Fall") {
                    game.Center.Health=1;
                    view.Issue(game.Hand.IndexOf(Card.Strike));
                    view.Target(game.Center);
                    view.Advance(Battlefield.Contact+.01f);
                    FinishMarch(view);
                    game.Hand.Add(Card.Strike);
                    unit=game.Boss;
                    game.ChangeMorale(scenario=="Fall"?40:2);
                }
                unit.Guard=scenario=="Block"?3:scenario=="Break"?2:0;
                int before=unit.Health;
                view.Issue(game.Hand.IndexOf(Card.Strike));
                view.Target(unit);
                for(int i=0;i<=48;i++) {
                    if(i>0) view.Advance(1f/24);
                    bool hit=field.ShowsHitFrame(unit.Slot);
                    if(i<20) Check(unit.Health==before && !hit,"No early recoil "+scenario);
                    if(i==20) Check(hit && !field.ShowsHitFrame(Slot.Left),"Only recipient changes sprite "+scenario);
                    if(i==23) {
                        float strength=field.ReactionStrength(unit.Slot);
                        Check(scenario=="Block"?strength<1:scenario=="Strike"?strength==1:strength>1,"Impact weight "+scenario);
                        Check(hit && field.FormationMatchesTiers,"Dedicated hit frame at contact "+scenario);
                        Check(unit.Alive==(scenario!="Fall"),"Correct defeat "+scenario);
                    }
                    if(i==47) Check(!hit && !field.Falling,"Settled "+scenario);
                    if(i==23 || scenario=="Boss" || scenario=="Break") {
                        yield return new WaitForEndOfFrame();
                        Save("Reaction"+scenario+i.ToString("D2"));
                    }
                }
            }
            JumpToStory(view,"SC53-52-G2XR0XP3XP00P10E0XP3XP03P03E0XP13P13C1XR0XE0X");
            view.Issue(2);
            view.Advance(Battlefield.Contact+.01f);
            foreach(var enemy in view.Game.Enemies)
                Check(field.ShowsHitFrame(enemy.Slot),"Simultaneous arrow rain "+enemy.Slot);
            view.Advance(.10f);
            yield return new WaitForEndOfFrame();
            Save("ReactionVolley");
            JumpToStory(view,BitiRun()+"H2XC0XR0X");
            var gunner=view.Game.Enemies[(int)Slot.Left];
            gunner.Health=1;
            gunner.Guard=0;
            view.Game.Hand[0]=Card.Strike;
            view.Issue(0);
            view.Target(gunner);
            view.Advance(Battlefield.Contact+.01f);
            view.Advance(.36f);
            Check(!gunner.Alive && field.ShowingDefeat(Slot.Left) && field.ShowsHitFrame(Slot.Left),"Gunners fall before removal");
            yield return new WaitForEndOfFrame();
            Save("ReactionGunners");
            Debug.Log("PASS enemy reactions, block, strike, break, general, defeat, volley and gunners");
        }

        IEnumerator CheckArmorBreak(Jieting view)
        {
            // Isolate the last attacker, both exact absorption and spill into HP.
            for(int loss=0;loss<=1;loss++) {
                view.StartBattle(1824,CaptureRules);
                var battle=view.Game;
                foreach(var foe in battle.Enemies) if(foe!=battle.Boss) foe.Doubt=true;
                battle.Boss.Morale+=2;
                battle.ChangeFormationBonus(battle.Boss.HitDamage-loss-1);
                view.Issue(battle.Hand.IndexOf(Card.Guard));
                view.EndTurn();
                AdvanceToBoss(view);
                view.Advance(.8f);
                Check(battle.Guard>0 && view.HeroHit.BreakProgress==1,"Armor holds until contact");
                if(loss==1) {
                    yield return new WaitForEndOfFrame();
                    Save("ArmorBefore");
                }
                for(int frame=0;frame<=16;frame++) {
                    view.Advance(1f/24);
                    if(frame==0) Check(battle.Guard==0 && view.HeroHit.BreakProgress==0 &&
                        view.HeroHit.Trail==loss,"Break on contact, trail only on HP loss");
                    if(frame==4) Check(view.HeroHit.BreakProgress>0 && view.HeroHit.BreakProgress<1 &&
                        view.HeroHit.Trail==loss,"Plate opens before the trail drains");
                    if(frame==10) Check(view.HeroHit.BreakProgress==1 && battle.Health==battle.HealthLimit-loss,
                        "Fragments clear without another hit");
                    if(loss==1) {
                        yield return new WaitForEndOfFrame();
                        Save("ArmorBreak"+frame.ToString("D2"));
                    }
                }
            }
            for(int guard=1;guard<=3;guard++) {
                view.StartBattle(1824,CaptureRules);
                var battle=view.Game;
                battle.Center.Guard=guard;
                view.Issue(battle.Hand.IndexOf(Card.Strike));
                view.Target(battle.Center);
                view.Advance(.84f);
                var hit=view.EnemyHit(Slot.Center);
                Check(hit.BreakProgress==(guard<=2?0:1) && hit.Trail==(guard==1?1:0),
                    "Enemy steel only breaks when depleted");
            }
            Debug.Log("PASS armor fracture, exact block, overflow, partial block and enemy armor");
        }

        IEnumerator CheckHealth(Jieting view)
        {
            view.PreviewClock=true;
            yield return CheckArmorBreak(view);
            view.StartBattle(1824,CaptureRules);
            var game=view.Game;
            Vector2 heroHome=view.HeroBarPosition;
            Vector2 centerHome=view.EnemyBarPosition(Slot.Center);
            Check(heroHome.y<view.Field.PlayerFeet.y-100,"Hero bar above commander");
            for(int side=0;side<2;side++) {
                bool counter=side==1;
                int damage=counter?game.Boss.Damage:2;
                if(counter) {
                    // Isolate the commander's damage trail from earlier contacts.
                    foreach(var foe in game.Enemies) if(foe!=game.Boss) foe.Doubt=true;
                    view.EndTurn();
                    AdvanceToBoss(view);
                    view.Advance(.001f);
                }
                else {
                    view.Issue(game.Hand.IndexOf(Card.Strike));
                    view.Target(game.Center);
                }
                for(int i=0;i<50;i++) {
                    if(i>0) view.Advance(1f/24);
                    var hit=counter?view.HeroHit:view.EnemyHit(Slot.Center);
                    foreach(var foe in game.Enemies) Check(view.ShowEnemy(foe),"Health on approach and return");
                    if(i==12 || i==20 || i==34) {
                        if(counter) {
                            Check(Mathf.Approximately(view.EnemyBarPosition(Slot.Center).y,centerHome.y),
                                "Center returns before commander advances");
                        } else {
                            Check(view.HeroBarPosition.y<heroHome.y-45,"Hero bar follows sortie");
                            if(i<20) Check(view.EnemyBarPosition(Slot.Center)==centerHome,"Defender stays in place");
                        }
                    }
                    if(i==49) Check(view.HeroBarPosition==heroHome && view.EnemyBarPosition(Slot.Center)==centerHome,"Bars return with units");
                    if(i<20) Check(!hit.Visible && hit.Trail==0,"No early hit");
                    if(i==20) Check(hit.Shake.sqrMagnitude>0 && hit.Trail==damage,"Shake and hold previous HP");
                    if(i==24) Check(hit.Trail==damage,"Hold damage trail");
                    if(i==30) Check(hit.Trail>0 && hit.Trail<damage && hit.Shake==Vector2.zero,"Drain after shake");
                    if(i>=36) Check(!hit.Visible && hit.Trail==0,"Trail settles");
                    yield return new WaitForEndOfFrame();
                    Save((counter?"CounterHP":"StrikeHP")+i.ToString("D2"));
                }
            }
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            game.Riders.Add(new Rider());
            game.Center.Health=1;
            game.ChangeFormationBonus(8);
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.EndTurn();
            AdvanceToBoss(view);
            view.Advance(.84f);
            Check(!view.HeroHit.Visible && game.Health==game.HealthLimit,"No damage effect when blocked");
            view.Advance(.9f);
            Check(view.EnemyHit(Slot.Center).Shown(game.Center.Health)==1 && view.ShowEnemy(game.Center),
                "Round logic must not reveal rider damage early");
            view.Advance(.3f);
            float mountedHome=view.RiderBarPosition(0).y;
            float squadHome=view.Field.SquadPosition(0).y;
            view.Advance(.40f);
            // Short screens put the squad nearer its target. The bar must travel
            // exactly as far as the squad regardless of the starting gap.
            float advance=squadHome-view.Field.SquadPosition(0).y;
            Check(advance>0 && view.Field.SquadTravel(0)>.8f &&
                Mathf.Abs(mountedHome-view.RiderBarPosition(0).y-advance)<.01f,"Rider bar follows opening strike");
            Check(view.EnemyHit(Slot.Center).Waiting && !view.Field.ShowingDefeat(Slot.Center),"Before rider contact");
            Check(!view.Field.ShowsHitFrame(Slot.Center),"No recoil while riders approach");
            yield return new WaitForEndOfFrame();
            Save("MountedBefore");
            view.Advance(.10f);
            Check(view.EnemyHit(Slot.Center).Trail==1 && view.Field.ShowingDefeat(Slot.Center),"Rider damage on contact");
            Check(view.Field.ShowsHitFrame(Slot.Center),"Recoil at rider contact");
            yield return new WaitForEndOfFrame();
            Save("MountedHit");
            view.Advance(.7f);
            Check(view.RiderBarPosition(0).y==mountedHome,"Rider bar returns to formation");
            Check(view.ShowEnemy(game.Center) && !view.EnemyHit(Slot.Center).Visible,"Empty bar during fall");
            view.Advance(.5f);
            Check(!view.ShowEnemy(game.Center),"Retire bar with defeated unit");
            // Seed 2 spends one guard, then removes a rider before the boss's final hit.
            // Seed 1824 now removes two at once, leaving no second slot to follow.
            view.StartBattle(2,CaptureRules);
            Check(!view.HeroHit.Visible && !view.EnemyHit(Slot.Center).Waiting,"Reset health effects");
            game=view.Game;
            for(int i=0;i<3;i++) game.Riders.Add(new Rider());
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.Advance(.6f);
            view.EndTurn();
            AdvanceToBoss(view);
            Check(game.Riders.Count==2,"Two squads face the final hit");
            view.Advance(.84f);
            Check(game.Riders.Count==1 && view.Field.Squads.Count==2 && view.Field.Squads[1]==game.Riders[0],
                "Hold the surviving wing under its own bar during damage");
            yield return new WaitForEndOfFrame();
            Save("RiderCounter");
            view.Advance(.72f);
            Check(view.Field.Squads.Count==1 && view.Field.Squads[0]==game.Riders[0],"Regroup with the survivor's bar");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS overhead health tracking, shake, hold, trail, counter, guard, cavalry timing and defeat");
        }

        static void TapCardDetail(Jieting view,Vector2 point)
        {
            Check(view.HandlePointer(EventType.MouseDown,point) && view.HandlePointer(EventType.MouseUp,point),
                "Card detail consumes the entire tap");
        }

        IEnumerator CheckEnemyHealth(Jieting view)
        {
            view.PreviewClock=true;
            const string start="SC54-0-Q1XR0X";
            JumpToStory(view,start);
            Check(view.Game.Health==100 && view.Game.Marauders && view.Game.Center.Health==30,"Full-strength marauder");
            yield return new WaitForEndOfFrame();
            Save("EnemyHealthStart");
            JumpToStory(view,start+"P00");
            Check(view.Game.Center.Health==10 && view.Game.Center.MaxHealth==30,"Opening Strike leaves 10 HP");
            yield return new WaitForEndOfFrame();
            Save("EnemyHealthStrike");
            JumpToStory(view,start+"P3XP30E0X");
            Check(view.Game.Round==2 && view.Game.Center.Health==30 && view.Game.Center.MaxHealth==30,
                "Reinforcement enters at full strength");
            yield return new WaitForEndOfFrame();
            Save("EnemyHealthSummon");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
        }

        IEnumerator CheckRiderSupport(Jieting view)
        {
            view.PreviewClock=true;
            const string recruit="SC43-1634-R0XP3XP30C2XR0XE0X";
            JumpToStory(view,recruit);
            var g=view.Game;
            Check(g.Hand[4]==Card.Recruit && g.BonusActive(Card.Recruit),"Recruit ready on empty field");
            yield return new WaitForEndOfFrame();
            Save("RecruitReady");
            view.Issue(4);
            view.Advance(1);
            Check(g.Hand.Count==6 && g.Riders.Count==1 && g.Grain==2,"Draw two and summon");
            JumpToStory(view,recruit+"P0X");
            g=view.Game;
            Check(!g.BonusActive(Card.Recruit),"Recruit with cavalry");
            view.Issue(3);
            Check(g.Hand.Count==5 && g.Riders.Count==1,"Only draw with existing cavalry");
            JumpToStory(view,"SC43-563-R0XP3XP30C2XR0XE0X");
            g=view.Game;
            Check(g.Hand[2]==Card.Forage && g.Blocked(2)!=null,"Forage needs cavalry");
            view.Issue(1);
            view.Advance(1);
            Check(g.Blocked(1)==null && g.BonusActive(Card.Forage),"Fresh cavalry enable forage");
            yield return new WaitForEndOfFrame();
            Save("ForageReady");
            view.Issue(1);
            Check(g.Grain==3 && g.ForagedThisTurn && !g.BonusActive(Card.Forage),"Once per turn");
            JumpToStory(view,"SC43-457-R0XP3XP30C2XR0XE0X");
            g=view.Game;
            Check(g.Hand[3]==Card.MountedGuard && g.MountedGuardValue==2,"Base guard");
            view.Issue(1);
            view.Advance(1);
            Check(g.BonusActive(Card.MountedGuard) && g.MountedGuardValue==3,"Cavalry boost guard");
            yield return new WaitForEndOfFrame();
            Save("MountedGuardReady");
            view.Issue(2);
            Check(g.Guard==3 && g.Grain==1,"Boosted guard matches preview");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS rider support, recruitment, forage and mounted guard");
        }

        IEnumerator CheckDistanceTools(Jieting view)
        {
            view.PreviewClock=true;
            const string win="SC42-533-R0XP3XP30";
            JumpToStory(view,win);
            Check(view.Run.CardRewards[0]==Card.SpurOn && view.Run.CardRewards[1]==Card.TravelLight,
                "Distance cards in rewards");
            yield return new WaitForEndOfFrame();
            Save("DistanceRewards");
            JumpToStory(view,win+"C2XR0XP3XE0X");
            var g=view.Game;
            Check(g.Hand[4]==Card.TravelLight && g.Distance==1 && g.Blocked(4)!=null,"Travel Light needs two");
            yield return new WaitForEndOfFrame();
            Save("DistanceBlocked");
            view.Issue(3);
            view.Advance(1);
            Check(g.Distance==2 && g.Blocked(3)==null,"Retreat enables Travel Light");
            view.Issue(3);
            Check(g.Distance==0 && g.Grain==4 && g.Discard.Contains(Card.TravelLight),"Spend two for grain");
            JumpToStory(view,win+"C1XR0XE0XP3X");
            g=view.Game;
            Check(g.Hand[3]==Card.SpurOn && g.Distance==1,"Draw card ready");
            view.Issue(3);
            Check(g.Distance==0 && g.Grain==2 && g.Hand.Count==5,"Spend one to draw two");
            JumpToStory(view,"SC42-25-R0XP3XP30C3XR0XP3XE0X");
            g=view.Game;
            Check(g.Hand[2]==Card.ReinIn && g.ReinGuard==3,"One distance guard preview");
            view.Issue(4);
            view.Advance(1);
            Check(g.ReinGuard==6,"Two distance guard preview");
            yield return new WaitForEndOfFrame();
            Save("DistanceGuard");
            view.Issue(2);
            Check(g.Distance==0 && g.Guard==6 && g.Grain==1,"Spend two to defend");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS distance costs, blocked cards, grain, draw and guard");
        }

        IEnumerator CheckChargeSupport(Jieting view)
        {
            view.PreviewClock=true;
            const string win="SC40-1074-R0XP3XP30";
            JumpToStory(view,win);
            Check(view.Run.CardRewards[0]==Card.Regroup && view.Run.CardRewards[1]==Card.ReformRanks &&
                view.Run.CardRewards[2]==Card.Plunder,"All three charge cards in rewards");
            yield return new WaitForEndOfFrame();
            Save("ChargeRewards");
            JumpToStory(view,win+"C3XR0XE0X");
            var g=view.Game;
            Check(g.Hand[3]==Card.Plunder && g.Blocked(3)!=null,"Plunder starts locked");
            view.Issue(2);
            view.Issue(1);
            view.Target(g.Center);
            FinishMarch(view);
            // The defeated center is still falling after the charging rider returns.
            for(int i=0;i<20 && view.Field.Falling;i++) view.Advance(.1f);
            Check(!view.Field.Falling && g.Grain==0 && g.Blocked(1)==null && g.BonusActive(Card.Plunder),"Plunder at zero grain");
            yield return new WaitForEndOfFrame();
            Save("ChargePlunder");
            view.Issue(1);
            Check(g.Grain==2 && g.Discard.Contains(Card.Plunder),"Recover two grain and discard");
            JumpToStory(view,"SC40-357-R0XP3XP30C3XR0XP3XE0XP20");
            g=view.Game;
            Check(g.Hand[2]==Card.ReformRanks && g.BonusActive(Card.ReformRanks),"Charge activates reform");
            yield return new WaitForEndOfFrame();
            Save("ChargeReform");
            view.Issue(2);
            Check(g.Guard==2 && g.Distance==1 && g.Grain==0 && g.GainedDistance,"Reform after charge");
            JumpToStory(view,"SC40-457-R0XP3XP30C4XR0XE0XP2X");
            g=view.Game;
            Check(g.Hand[2]==Card.Regroup && g.BonusActive(Card.Regroup),"Regroup finds Retreat");
            yield return new WaitForEndOfFrame();
            Save("ChargeRegroup");
            view.Issue(2);
            Check(g.Hand.Count==6 && g.Hand[3]==Card.Retreat && g.Discard.Contains(Card.Regroup),
                "Recover before drawing two");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS charge rewards, plunder from zero, reform and regroup");
        }

        IEnumerator CheckCavalrySupport(Jieting view)
        {
            view.PreviewClock=true;
            const string reward="SC39-5-R0XP3XP30";
            JumpToStory(view,reward);
            Check(view.Run.CardRewards[2]==Card.Courier && view.Run.CardRewards[3]==Card.CavalryCover,
                "Support cards in rewards");
            yield return new WaitForEndOfFrame();
            Save("SupportReward");
            JumpToStory(view,reward+"C4XR0XE0XP2X");
            var g=view.Game;
            Check(g.Hand[2]==Card.CavalryCover && g.CoverGuard==1,"Cover preview");
            view.Issue(2);
            Check(g.Distance==1 && g.Guard==1 && g.Grain==1,"Cover preserves distance");
            JumpToStory(view,reward+"C3XR0XE0X");
            g=view.Game;
            Check(g.CourierDraw==1 && !g.BonusActive(Card.Courier),"Courier without a rider");
            view.Issue(0);
            view.Advance(1);
            Check(g.Hand[2]==Card.Courier && g.CourierDraw==3,"New rider enables Courier");
            yield return new WaitForEndOfFrame();
            Save("SupportCourier");
            view.Issue(2);
            Check(g.Hand.Count==6 && g.Grain==1 && g.Discard.Contains(Card.Courier),"Courier draws three");
            JumpToStory(view,"SC39-567-R0XP3XP30C2XR0XE0X");
            g=view.Game;
            Check(g.RaidGrain==1 && g.Hand[4]==Card.GrainRaid,"Unboosted Grain Raid");
            view.Issue(1);
            view.Advance(1);
            Check(g.RaidGrain==2 && g.BonusActive(Card.GrainRaid),"Retreat enables Grain Raid");
            yield return new WaitForEndOfFrame();
            Save("SupportGrain");
            view.Issue(3);
            Check(g.Grain==4 && g.Exhausted.Contains(Card.GrainRaid),"Grain Raid exhausts once");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS cavalry support rewards, cover, fresh rider, draw and grain raid");
        }

        IEnumerator CheckRankPrices(Jieting view)
        {
            view.PreviewClock=true;
            const string win="SC46-3-R0XP3XP30";
            JumpToStory(view,win);
            Check(view.Run.CardRewards.Count==4 && view.Run.CardRewards[1]==Card.GrainRaid,"Ranked rewards");
            yield return new WaitForEndOfFrame();
            Save("RankRewards");
            JumpToStory(view,win+"C0XR0X");
            var run=view.Run;
            Check(run.Shopping && run.Merit==20 && run.Stock[6].Price==30 && run.Stock[7].Price==60 &&
                run.Stock[8].Price==15 && !run.Buy(7),"Three prices and insufficient merit");
            yield return new WaitForEndOfFrame();
            Save("RankShop");
            view.PreviewShopCard(7);
            yield return new WaitForEndOfFrame();
            Save("RankBlocked");
            string beforeBack=run.ReplayCode;
            view.BackFromShop();
            Check(view.AtExchangeList && run.ReplayCode==beforeBack && run.Merit==20,"Card details return to the same shelf without a purchase");
            view.PreviewShopCard(8);
            yield return new WaitForEndOfFrame();
            Save("RankAffordable");
            view.Exchange(8);
            Check(run.Merit==5 && run.Deck[13]==Card.Cavalry && !run.Buy(8),"Buy one copy at the listed price");
            yield return new WaitForEndOfFrame();
            Save("RankBought");
            JumpToStory(view,win+"C0XR0XB8X");
            Check(view.Run.Merit==5 && view.Run.Deck[13]==Card.Cavalry,"Replay purchase");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS ranked card rewards, shop prices, blocked purchase and replay");
        }

        IEnumerator CheckCardRanks(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var g=view.Game;
            g.Hand.Clear();
            g.Hand.AddRange(new[]{Card.Strike,Card.Thunder,Card.Counter,Card.Flood,Card.Retreat});
            yield return new WaitForEndOfFrame();
            Save("RanksFive");
            view.Issue(4);
            view.Advance(1);
            g.Hand.Add(Card.Guard);
            Check(g.BonusActive(Card.Counter),"Counter ready alongside four card frames");
            yield return new WaitForEndOfFrame();
            Save("RanksBonus");
            g.Hand.AddRange(new[]{Card.Plunder,Card.FirstDrum,Card.GrainRaid,Card.Charge,Card.Tiger});
            yield return new WaitForEndOfFrame();
            Save("RanksTen");
            var point=view.HandRect(3,view.HandTop).center;
            point.x=view.HandRect(3,view.HandTop).x+20;
            view.HandlePointer(EventType.MouseDown,point);
            view.Advance(.5f);
            view.HandlePointer(EventType.MouseUp,point);
            Check(view.EnlargedCard==Card.Flood,"Inspect Flood from compact hand");
            yield return new WaitForEndOfFrame();
            Save("RanksDetail");
            TapCardDetail(view,view.DetailCloseButton.center);
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS four card frames, bonus, stacked cards and detail");
        }

        IEnumerator CheckCardBonus(Jieting view)
        {
            view.PreviewClock=true;
            view.StartCampaign(2,starters:StarterSet.Cavalry);
            view.EnterRoom(0);
            view.Advance(1.2f);
            view.CheckHandLabels();
            yield return view.CheckHandValues();
            const string hand="SC37-259-R0XP3XP30C2XR0XE0X";
            JumpToStory(view,hand);
            var g=view.Game;
            Check(g.Hand[4]==Card.Counter && !g.BonusActive(Card.Counter),"Unboosted Counter");
            yield return new WaitForEndOfFrame();
            Save("BonusBefore");
            view.Issue(1);
            view.Advance(1);
            Check(g.Hand[3]==Card.Counter && g.BonusActive(Card.Counter) && g.CounterBase==3,"Retreat enables Counter");
            yield return new WaitForEndOfFrame();
            Save("BonusReady");
            Check(view.Run.ReplayCode==hand+"P1X","Highlight is read only");
            g.Hand.Insert(0,Card.Counter);
            g.Draw(5);
            yield return new WaitForEndOfFrame();
            Save("BonusOverlap");
            var point=view.HandRect(0,view.HandTop).center;
            point.x=view.HandRect(0,view.HandTop).x+20;
            view.HandlePointer(EventType.MouseDown,point);
            view.HandlePointer(EventType.MouseUp,point);
            view.Advance(.2f);
            Check(view.RaisedCard==0,"Select highlighted card");
            yield return new WaitForEndOfFrame();
            Save("BonusRaised");
            view.StartBattle(1824,CaptureRules);
            g=view.Game;
            g.Hand[0]=Card.Wind;
            g.Hand[1]=Card.Dust;
            g.Hand[2]=Card.LongRaid;
            view.Issue(0);
            yield return new WaitForEndOfFrame();
            Save("BonusWind");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS conditional hand bonuses, overlap, selection and replay");
        }

        IEnumerator CheckCardHold(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var game=view.Game;
            string code=game.ReplayCode;
            Vector2 guard=view.HandRect(game.Hand.IndexOf(Card.Guard),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,guard);
            view.Advance(.25f);
            Check(!view.EnlargedCard.HasValue,"Short press before preview");
            view.HandlePointer(EventType.MouseDrag,guard+Vector2.right*5);
            view.Advance(.2f);
            Check(view.EnlargedCard==Card.Guard,"Stationary hold tolerates small movement");
            view.HandlePointer(EventType.MouseUp,guard);
            view.Advance(1);
            yield return new WaitForEndOfFrame();
            Check(view.EnlargedCard==Card.Guard && game.Guard==0 && game.Grain==3,"Detail stays open after release");
            TapCardDetail(view,view.Arena.center);
            Check(view.EnlargedCard==Card.Guard,"Tapping artwork keeps details open");
            view.HandlePointer(EventType.MouseDown,guard);
            view.HandlePointer(EventType.MouseDrag,guard+Vector2.left*60);
            view.HandlePointer(EventType.MouseUp,guard);
            Check(view.EnlargedCard==Card.Guard,"Dragging outside is not a tap");
            TapCardDetail(view,guard);
            Check(!view.EnlargedCard.HasValue && view.RaisedCard<0 && game.ReplayCode==code,"Outside tap only closes details");
            view.HandlePointer(EventType.MouseDown,guard);
            view.HandlePointer(EventType.MouseDrag,view.Arena.center);
            view.Advance(.6f);
            Check(!view.EnlargedCard.HasValue,"Slow drag stays a drag");
            view.HandlePointer(EventType.MouseUp,guard);

            var strike=view.HandRect(0,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,strike);
            view.Advance(.5f);
            var target=view.TargetRect(game.Center).center;
            view.HandlePointer(EventType.MouseDrag,target);
            Check(view.EnlargedCard==Card.Strike,"Moving after hold keeps preview");
            view.HandlePointer(EventType.MouseUp,target);
            yield return new WaitForEndOfFrame();
            Check(view.EnlargedCard==Card.Strike,"Release over target keeps details open");
            TapCardDetail(view,view.DetailCloseButton.center);
            Check(!view.EnlargedCard.HasValue,"Close button dismisses details");
            Check(!view.Targeting && game.PendingTarget==null && game.ReplayCode==code,"Preview release over enemy never attacks");
            Check(view.RaisedCard<0,"Long press alone does not select");
            view.OpenPile(Jieting.Inspection.Draw);
            var firstInPile=view.VisiblePile[0];
            view.BeginCardHold(firstInPile,guard);
            view.HandlePointer(EventType.MouseDrag,guard+Vector2.up*45);
            view.Advance(.5f);
            Check(!view.EnlargedCard.HasValue,"Scrolling cancels hold");
            view.BeginCardHold(view.VisiblePile[0],guard);
            view.Advance(.5f);
            Check(view.EnlargedCard==firstInPile && !view.Inspecting,"Detail replaces pile");
            view.HandlePointer(EventType.MouseUp,guard);
            Check(view.EnlargedCard==firstInPile,"Pile detail stays open after release");
            TapCardDetail(view,Vector2.one);
            Check(!view.EnlargedCard.HasValue && !view.Inspecting && game.ReplayCode==code,"Outside tap returns to battle");

            game.Draw(2);
            for(int i=1;i<game.Hand.Count;i++)
                Check(view.HandRect(i,view.HandTop).y==view.HandRect(0,view.HandTop).y,"Overlapping cards share a baseline");
            yield return new WaitForEndOfFrame();
            Save("SevenCards");
            game.Draw(3);
            game.Hand[2]=Card.Stronghold;
            var strip=view.HandRect(2,view.HandTop);
            var point=new Vector2(strip.x+20,strip.center.y);
            view.HandlePointer(EventType.MouseDown,point);
            view.Advance(.5f);
            Check(view.EnlargedCard==Card.Stronghold,"Overlapping hand previews correct card");
            view.HandlePointer(EventType.MouseUp,point);
            yield return new WaitForEndOfFrame();
            Save("CardHold");
            TapCardDetail(view,view.DetailCloseButton.center);
            view.HandlePointer(EventType.MouseDown,point);
            view.HandlePointer(EventType.MouseUp,point);
            view.Advance(.2f);
            Check(view.RaisedCard==2,"Tap raises an overlapping card");
            for(int i=0;i<game.Hand.Count;i++) {
                var r=view.HandRect(i,view.HandTop);
                Check(view.HandHit(new Vector2(r.x+20,r.center.y),view.HandTop)==i,"Every card remains accessible");
            }
            yield return new WaitForEndOfFrame();
            Save("RaisedTenCards");
            view.SwitchTab(Jieting.Tab.Kits);
            Check(view.RaisedCard<0,"Tab switch clears selection");
            game.AddKit(Kit.BrickForJade);
            view.ChooseKit(0);
            game.Hand[2]=Card.Wound;
            point=view.DiscardSlot(2).center;
            view.HandlePointer(EventType.MouseDown,point);
            view.Advance(.5f);
            Check(view.EnlargedCard==Card.Wound,"Unplayable cards can be inspected");
            view.HandlePointer(EventType.MouseUp,point);
            TapCardDetail(view,point);
            Check(view.Discarding && game.Bag.Count==1 && game.Hand.Count==10 && game.ReplayCode==code,
                "Preview never discards or consumes a kit");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS long press, drag priority, target, pile, overlapping cards and kit preservation");
        }

        IEnumerator CheckFieldDrag(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var game=view.Game;
            Rect field=view.Arena;
            Vector2 guard=view.HandRect(game.Hand.IndexOf(Card.Guard),view.HandTop).center;
            Vector2 point=field.center+new Vector2(30,96);
            string code=game.ReplayCode;
            foreach(Vector2 outside in new[]{guard,new Vector2(300,field.yMax+5),new Vector2(260,field.yMin-1)}) {
                view.HandlePointer(EventType.MouseDown,guard);
                view.HandlePointer(EventType.MouseDrag,point);
                view.HandlePointer(EventType.MouseUp,outside);
                Check(game.Guard==0 && game.ReplayCode==code && game.Grain==3,"Cancel field drop");
            }
            view.HandlePointer(EventType.MouseDown,guard);
            view.HandlePointer(EventType.MouseDrag,point);
            Check(game.ReplayCode==code && !view.Targeting,"Preview without target");
            yield return new WaitForEndOfFrame();
            Save("DragGuard");
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Guard==1 && game.Grain==2 && game.Hand.Count==4,"Guard on blank ground");
            Vector2 retreat=view.HandRect(game.Hand.IndexOf(Card.Retreat),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,retreat);
            view.HandlePointer(EventType.MouseUp,view.TargetRect(game.Center).center);
            var control=new Battle(1824,CaptureRules);
            control.Play(control.Hand.IndexOf(Card.Guard));
            control.Play(control.Hand.IndexOf(Card.Retreat));
            Check(game.Distance==1 && game.Grain==1 && game.ReplayCode==control.ReplayCode,"Retreat ignores enemy under pointer");
            var cavalry=view.HandRect(game.Hand.IndexOf(Card.Cavalry),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,cavalry);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Grain==0 && game.Riders.Count==1,"Last grain summons cavalry");
            game.Hand.Add(Card.Cavalry);
            cavalry=view.HandRect(game.Hand.Count-1,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,cavalry);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Grain==0 && game.Riders.Count==1,"Unaffordable field drop");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            cavalry=view.HandRect(game.Hand.IndexOf(Card.Cavalry),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,cavalry);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Grain==2 && game.Riders.Count==1,"Summon by dropping on field");
            view.Advance(.61f);
            yield return new WaitForEndOfFrame();
            Save("CavalryOne");
            game.AddKit(Kit.BrickForJade);
            game.AddKit(Kit.Rations);
            view.SwitchTab(Jieting.Tab.Kits);
            var kit=view.KitSlot(1).center;
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseDrag,point);
            view.HandlePointer(EventType.MouseUp,kit);
            Check(game.Bag.Count==2 && game.Grain==2 && view.CurrentTab==Jieting.Tab.Kits,"Cancel untargeted kit");
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Bag.Count==1 && game.Grain==3 && view.CurrentTab==Jieting.Tab.Action,"Field drop kit");
            Check(view.LoadCode("SC1-1824-P2X"),"Load prior cavalry rules");
            view.Advance(.8f);
            Check(view.Game.Grain==1 && view.Game.ReplayCode=="SC1-1824-P2X","Legacy summon keeps original cost");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS field drops, return to hand, boundary, expense, replay, retreat, guard, summon, kit");
        }

        IEnumerator CheckDrag(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var game=view.Game;
            Check(view.CurrentTab==Jieting.Tab.Action,"Start with action tab");
            yield return new WaitForEndOfFrame();
            Save("ActionTab");
            Vector2 strike=view.HandRect(0,view.HandTop).center;
            Vector2 enemy=view.EnemyBarPosition(Slot.Center)+Vector2.up*(view.Arena.y+15);
            Vector2 boss=view.TargetRect(game.Boss).center;
            Vector2 miss=new Vector2(365,view.PanelTop-270);
            string code=game.ReplayCode;
            Check(view.HandlePointer(EventType.MouseDown,strike),"Hold attack");
            view.HandlePointer(EventType.MouseDrag,boss);
            Check(view.Targeting && game.ReplayCode==code && game.Grain==3,"Preview before spending");
            yield return new WaitForEndOfFrame();
            Save("DragProtected");
            view.HandlePointer(EventType.MouseUp,boss);
            Check(!view.Targeting && game.ReplayCode==code && game.Hand.Count==5,"Protected boss drop");
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseDrag,enemy);
            view.HandlePointer(EventType.MouseUp,miss);
            Check(!view.Targeting && game.ReplayCode==code,"Blank drop cancels previous hover");
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseDrag,enemy);
            yield return new WaitForEndOfFrame();
            Save("DragStrike");
            view.HandlePointer(EventType.MouseUp,enemy);
            Check(game.PendingTarget==game.Center && game.Grain==2 && game.Hand.Count==4,"Release to attack");
            Check(!view.HandlePointer(EventType.MouseUp,enemy),"Duplicate mouse up ignored");
            view.Advance(.9f);
            view.Advance(1.2f);
            var taps=new Battle(1824,CaptureRules);
            taps.Play(0,taps.Center);
            Check(game.Center.Health==4 && game.ReplayCode==taps.ReplayCode,"Drag records one attack");
            view.StartBattle(1824,CaptureRules);
            view.Game.AddKit(Kit.BrickForJade);
            game=view.Game;
            view.SwitchTab(Jieting.Tab.Kits);
            yield return new WaitForEndOfFrame();
            Save("KitsTab");
            Vector2 kit=view.KitSlot(0).center;
            view.HandlePointer(EventType.MouseDown,kit);
            view.Advance(.39f);
            Check(!view.Inspecting,"Short kit press");
            view.Advance(.02f);
            view.HandlePointer(EventType.MouseUp,miss);
            Check(view.Inspecting && !view.Discarding && game.Bag.Count==1 && game.ReplayCode==code,
                "Releasing a held kit does not use it or start a discard");
            yield return new WaitForEndOfFrame();
            Save("HeldKit");
            view.CloseInspection();
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseDrag,miss);
            view.Advance(.5f);
            Check(!view.Inspecting,"A slow kit drag cancels the hold");
            Check(view.Discarding && view.CurrentTab==Jieting.Tab.Kits,"Show choices within targeted kit");
            view.HandlePointer(EventType.MouseUp,miss);
            Check(!view.Discarding && view.CurrentTab==Jieting.Tab.Kits && game.ReplayCode==code,"Cancel kit drag");
            Vector2 discard=view.HandRect(2,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseDrag,discard);
            yield return new WaitForEndOfFrame();
            Save("DragKit");
            view.HandlePointer(EventType.MouseUp,discard);
            taps=new Battle(1824,CaptureRules);
            taps.AddKit(Kit.BrickForJade);
            taps.UseKit(0,2);
            Check(game.Grain==3 && game.Bag.Count==0 && game.Discard[0]==Card.Cavalry && game.Hand.Count==7 &&
                game.Riders.Count==0 && game.ReplayCode==taps.ReplayCode && view.CurrentTab==Jieting.Tab.Action,
                "Targeted kit discard and draw");
            yield return new WaitForEndOfFrame();
            Save("DragKitResult");
            view.StartBattle(1824,CaptureRules);
            view.Game.AddKit(Kit.BrickForJade);
            game=view.Game;
            game.Draw(5);
            var tenth=view.HandRect(9,view.HandTop).center;
            var last=game.Deck[game.Deck.Count-1];
            view.SwitchTab(Jieting.Tab.Kits);
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseUp,tenth);
            Check(game.ReplayCode.EndsWith("K09") && game.Hand.Count==10 && game.Hand[9]==last,"Fast drag to tenth card");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            game.Hand[0]=Card.Doubt;
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseUp,boss);
            Check(game.Boss.Doubt && game.Grain==1,"Non-attack card can target protected boss");
            var charge=view.HandRect(3,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,charge);
            view.HandlePointer(EventType.MouseUp,enemy);
            Check(!view.Targeting && !view.Field.Moving && game.Grain==1 && game.Hand.Count==4,"No overspending");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            for(int i=0;i<game.Hand.Count;i++) {
                var card=view.HandRect(i,view.HandTop).center;
                view.HandlePointer(EventType.MouseDown,card);
                view.HandlePointer(EventType.MouseUp,card);
                view.Advance(.2f);
                Check(view.RaisedCard==i && !view.Targeting && game.Grain==3 && game.Hand.Count==5 && game.ReplayCode==code,
                    "Tap raises only the chosen card without playing it");
                Check(view.HandHit(card+Vector2.down*145,view.HandTop)==i,"Raised edge accepts input");
                if(i==1) {
                    yield return new WaitForEndOfFrame();
                    Save("RaisedGuard");
                }
            }
            var lastCard=view.HandRect(4,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,lastCard);
            view.HandlePointer(EventType.MouseUp,lastCard);
            Check(view.RaisedCard<0,"Second tap lowers the card");
            var guard=view.HandRect(game.Hand.IndexOf(Card.Guard),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,guard);
            view.HandlePointer(EventType.MouseDrag,guard+Vector2.right*5);
            view.HandlePointer(EventType.MouseUp,guard+Vector2.right*5);
            Check(view.RaisedCard==1 && game.Guard==0 && game.ReplayCode==code,"Small movement selects without playing");
            view.Advance(.2f);
            view.HandlePointer(EventType.MouseDown,guard);
            view.Advance(.5f);
            Check(view.EnlargedCard==Card.Guard,"Hold selected card for details");
            view.HandlePointer(EventType.MouseUp,guard);
            TapCardDetail(view,Vector2.one);
            Check(view.RaisedCard==1 && game.ReplayCode==code,"Details preserve selection");
            view.HandlePointer(EventType.MouseDown,guard+Vector2.down*145);
            view.HandlePointer(EventType.MouseUp,view.Arena.center);
            Check(view.RaisedCard<0 && game.Guard==1 && game.Grain==2,"Drag raised card from its top edge");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseUp,strike);
            view.HandlePointer(EventType.MouseDown,enemy);
            view.HandlePointer(EventType.MouseUp,enemy);
            Check(view.RaisedCard<0 && game.ReplayCode==code && game.PendingTarget==null,"Enemy tap cannot play a raised card");
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseUp,strike);
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseUp,enemy);
            Check(view.RaisedCard<0 && game.PendingTarget==game.Center && game.Grain==2,"Drag selected attack onto enemy");
            view.StartBattle(1824,CaptureRules);
            view.Game.AddKit(Kit.BrickForJade);
            view.SwitchTab(Jieting.Tab.Kits);
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseUp,kit);
            view.HandlePointer(EventType.MouseDown,discard);
            view.HandlePointer(EventType.MouseUp,discard);
            Check(view.KitDiscard==2 && view.Game.ReplayCode==code,"Tap kit waits for confirmation");
            view.ConfirmKit();
            Check(view.Game.ReplayCode==taps.ReplayCode,"Confirm and drag record the same kit use");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS tap to raise, switch and lower, hold to inspect, drag-only play, protected boss, cost, ten cards and kits");
        }

        IEnumerator CheckPiles(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            view.Game.AddKit(Kit.BrickForJade);
            var game=view.Game;
            var deck=string.Join(",",game.Deck);
            var code=game.ReplayCode;
            yield return new WaitForEndOfFrame();
            Save("PileBar");
            view.OpenPile(Jieting.Inspection.Draw);
            var spares=new[]{Card.Strike,Card.Strike,Card.Strike,Card.Guard,Card.Guard,Card.Guard,Card.Cavalry,Card.Retreat};
            Check(view.Inspecting && view.VisiblePile.Count==spares.Length,"Eight remaining starter cards");
            for(int i=0;i<spares.Length;i++) Check(view.VisiblePile[i]==spares[i],"Ordered display hides draw order");
            yield return new WaitForEndOfFrame();
            Save("DrawPile");
            view.Issue(1);
            view.EndTurn();
            view.OpenPile(Jieting.Inspection.Discard);
            Check(view.VisiblePile.Count==0 && game.Round==1 && game.Hand.Count==5,"Empty discard and modal input lock");
            yield return new WaitForEndOfFrame();
            Save("EmptyDiscard");
            view.CloseInspection();
            Check(!view.Inspecting && game.ReplayCode==code && string.Join(",",game.Deck)==deck,"Inspect leaves deck and replay intact");
            view.ChooseKit(0);
            view.Issue(2);
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            Check(game.Deck.Count==5 && game.Discard.Count==3,"Live pile counts");
            yield return new WaitForEndOfFrame();
            Save("PileBar53");
            view.OpenPile(Jieting.Inspection.Discard);
            Check(view.VisiblePile.Count==3 && view.VisiblePile[0]==Card.Retreat &&
                view.VisiblePile[1]==Card.Guard && view.VisiblePile[2]==Card.Cavalry,"Recent discard first");
            yield return new WaitForEndOfFrame();
            Save("DiscardPile");
            view.OpenPile(Jieting.Inspection.Draw);
            Check(view.VisiblePile.Count==5,"Switch between piles");
            view.CloseInspection();
            var control=new Battle(1824,CaptureRules);
            control.AddKit(Kit.BrickForJade);
            control.UseKit(0,2);
            control.Play(control.Hand.IndexOf(Card.Guard));
            control.Play(control.Hand.IndexOf(Card.Retreat));
            game.EndRound();
            control.EndRound();
            Check(game.ReplayCode==control.ReplayCode && string.Join(",",game.Hand)==string.Join(",",control.Hand)
                && string.Join(",",game.Deck)==string.Join(",",control.Deck),"Inspection preserves next draw and shuffle");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            game.Deck.AddRange(game.Hand);
            game.Hand.Clear();
            view.OpenPile(Jieting.Inspection.Draw);
            Check(view.VisiblePile.Count==13 && view.VisiblePile[0]==view.VisiblePile[1],"Duplicate copies visible");
            yield return new WaitForEndOfFrame();
            Save("ThirteenInPile");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            game.Deck.Clear();
            game.Deck.AddRange(new[]{Card.Dust,Card.MassCharge,Card.FirstDrum,Card.SecondDrum,Card.ThirdDrum,Card.Qingye});
            view.OpenPile(Jieting.Inspection.Draw);
            yield return new WaitForEndOfFrame();
            Save("CardKeywords");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS draw/discard counts, cards, duplicates, empty state, input lock, replay and shuffle");
        }

        IEnumerator CheckTreasures(Jieting view)
        {
            view.PreviewClock=true;
            for(int i=0;i<12;i++) {
                Rect slot=Jieting.TreasureSlot(i,543);
                Check(slot.xMin>=10 && slot.xMax<=710 && slot.yMax<792,"Treasure bounds");
                Check(slot.y==Jieting.TreasureSlot(i<6?0:6,543).y,"Six slots per row");
                if(i>=6) Check(slot.x==Jieting.TreasureSlot(i-6,543).x,"Treasure columns align");
                for(int j=0;j<i;j++) Check(!slot.Overlaps(Jieting.TreasureSlot(j,543)),"Slot overlap");
            }
            view.StartBattle(1824,CaptureRules);
            view.SwitchTab(Jieting.Tab.Treasures);
            yield return new WaitForEndOfFrame();
            Save("TreasuresEmpty");
            view.SelectTreasure(11);
            Check(!view.Inspecting,"An empty treasure slot does nothing");
            view.StartBattle(1824,CaptureRules);
            var game=view.Game;
            foreach(Treasure item in System.Enum.GetValues(typeof(Treasure))) game.Acquire(item);
            view.SwitchTab(Jieting.Tab.Treasures);
            yield return new WaitForEndOfFrame();
            Save("Treasures");
            int count=game.Treasures.Count;
            view.CheckItemHold(new Offer(Treasure.HeartMirror,0));
            for(int i=0;i<game.Treasures.Count;i++) {
                view.SelectTreasure(i);
                Check(view.ShowingTreasure(game.Treasures[i]),"Treasure effect "+game.Treasures[i]);
                view.EndTurn();
                Check(game.Round==1,"Do not end turn under effect panel");
                yield return new WaitForEndOfFrame();
                Save("TreasureEffect"+i);
                view.CloseInspection();
                Check(view.CurrentTab==Jieting.Tab.Treasures,"Return to treasure tab");
            }
            yield return new WaitForEndOfFrame();
            Save("TreasureMirror");
            Check(game.Morale==2 && game.FormationBonus==2 && game.Treasures.Count==count && game.MirrorReady,
                "Viewing treasures does not change bonuses");
            Check(view.LoadCode("SC21-1-R0XE0XE0XE0XE0XE0XE0X"),"Saddle drop replay");
            for(int tick=0;tick<400 && view.Replaying;tick++) view.Advance(.35f);
            Check(!view.Replaying && view.Game.Round==7 && view.Game.Guard==0 &&
                view.Game.Distance==1 && view.Game.CounterBase==3,"Saddle grants distance on turn seven");
            view.SwitchTab(Jieting.Tab.Treasures);
            view.SelectTreasure(2);
            Check(view.Inspecting && view.TreasureDescription.Contains("距离 +1"),"New saddle label");
            yield return new WaitForEndOfFrame();
            Save("SaddleDistance");
            view.CloseInspection();
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS twelve treasure slots, two rows, empty grid, selection and saddle distance");
        }

        IEnumerator CheckStatus(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var game=view.Game;
            yield return new WaitForEndOfFrame();
            Save("StatusEmpty");
            view.Issue(game.Hand.IndexOf(Card.Guard));
            Check(game.Guard==1 && game.Morale==0 && game.FormationBonus==0 && game.Distance==0,
                "Guard alone has no status");
            yield return new WaitForEndOfFrame();
            Save("StatusGuard");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            game.Acquire(Treasure.Seal);
            yield return new WaitForEndOfFrame();
            Save("StatusFormation");
            game.Acquire(Treasure.Bow);
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            view.Issue(game.Hand.IndexOf(Card.Guard));
            Check(game.Guard==2 && game.Morale==1 && game.FormationBonus==1 && game.Distance==1,
                "Shield, morale, formation and distance");
            yield return new WaitForEndOfFrame();
            Save("StatusActive");
            view.StartBattle(1824,CaptureRules);
            view.Game.ChangeMorale(-2);
            view.Game.ChangeFormationBonus(-1);
            Check(view.Game.Damage(2)==0 && view.Game.Damage(9)==7 && view.Game.GuardValue==0,
                "Flat morale and formation penalties, clamped at zero");
            yield return new WaitForEndOfFrame();
            Save("StatusNegative");
            view.Game.ChangeMorale(2);
            view.Game.ChangeFormationBonus(1);
            yield return new WaitForEndOfFrame();
            Save("StatusCleared");
            JumpToStory(view,"SC27-36-R0XP3XP30E0XP1XP21");
            Check(view.Run.CardRewards[0]==Card.Weaken && view.Run.CardRewards[3]==Card.Expose,"Both status rewards");
            view.PreviewReward(3);
            yield return new WaitForEndOfFrame();
            Save("DebuffRewards");
            JumpToStory(view,"SC27-180-R0XP1XP00P0XE0XP2XP10P2XE0XP1XP01P2XE0XP1XP11C0XR0XP1XP1XP1XE0XP2XP2XP1XE0XP3XP3XP2XE0XP0XP2XP0XE0XP4XP0XP2XE0XP23C0XR0X");
            Check(view.Run.Stock[6].Tactic==Card.Weaken && view.Run.Stock[10].Tactic==Card.Expose,"Both status offers");
            yield return new WaitForEndOfFrame();
            Save("DebuffShop");
            view.Exchange(6);
            view.Exchange(10);
            Check(view.Run.Deck[10]==Card.Weaken && view.Run.Deck[11]==Card.Expose &&
                RunAction.TryRead(view.Run.ReplayCode,out _,out _),"Buy and replay both status cards");
            const string hand="SC27-2677-R0XP3XP30C2XR0XP3XP30E0XP0XP12C2XR0XE0X";
            JumpToStory(view,hand);
            game=view.Game;
            Check(game.Hand[1]==Card.Expose && game.Hand[2]==Card.Weaken && game.Center.Damage==1,"Draw both cards");
            yield return new WaitForEndOfFrame();
            Save("DebuffHand");
            view.Issue(1);
            view.Target(game.Center);
            view.Issue(1);
            view.Target(game.Center);
            Check(game.Grain==1 && game.Center.Damage==0 && game.PreviewAttack(Card.Strike,game.Center)==3,
                "Status cards update both damage previews");
            view.Issue(game.Hand.IndexOf(Card.Strike));
            yield return new WaitForEndOfFrame();
            Save("DebuffTarget");
            view.Target(game.Center);
            for(int i=0;i<20 && (game.Pending.HasValue || view.Field.Moving);i++) view.Advance(.25f);
            Check(!game.Center.Alive,"Exposed target takes three");
            JumpToStory(view,hand+"P10P10");
            Check(view.Game.Center.Status.ExposedRounds==2 && view.Game.Center.Status.WeakenedRounds==2,
                "Replayed both debuffs");
            Debug.Log("PASS SC27 status cards, rewards, shop, damage previews, hit and replay");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS guard independent of status, treasure effects, distance and negative modifiers");
        }

        IEnumerator CheckFlow(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(123456,CaptureRules);
            var game=view.Game;
            game.AddKit(Kit.BrickForJade);
            game.Draw(12);
            Check(game.Hand.Count==10,"Hand cap");
            for(int i=0;i<10;i++) {
                Rect card=view.HandRect(i,0);
                Check(card.x>=0 && card.xMax<=720 && view.HandHit(new Vector2(card.x+24,card.y+60),0)==i,
                    "Exposed card strip "+i);
            }
            yield return new WaitForEndOfFrame();
            Save("TenCards");
            view.ChooseKit(0);
            view.Issue(9);
            Check(game.Hand.Count==10 && !view.Discarding,"Discard the tenth card");

            foreach(Slot slot in new[] {Slot.Center,Slot.Left,Slot.Right,Slot.Boss}) {
                view.StartBattle(123456,CaptureRules);
                game=view.Game;
                if(slot==Slot.Boss) {
                    game.ChangeMorale(4);
                    view.Issue(game.Hand.IndexOf(Card.Strike));
                    view.Target(game.Center);
                    view.Advance(.9f);
                    view.Advance(1.2f);
                    game.Hand.Add(Card.Strike);
                }
                game.ChangeMorale(40);
                view.Issue(game.Hand.IndexOf(Card.Strike));
                view.Target(game.Enemies[(int)slot]);
                for(int frame=0;frame<=49;frame++) {
                    if(frame>0) view.Advance(1f/24);
                    if(frame==19) Check(game.Enemies[(int)slot].Alive,"No early defeat");
                    if(frame==20 || frame==36) Check(!game.Enemies[(int)slot].Alive &&
                        view.Field.ShowingDefeat(slot),"Show defeat after lethal attack");
                    if(frame==49) Check(!view.Field.Falling && !view.Field.Moving,"Defeat complete");
                    if(slot==Slot.Center || slot==Slot.Boss || frame==36) {
                        yield return new WaitForEndOfFrame();
                        Save("Fall"+slot+frame.ToString("D2"));
                    }
                }
            }

            view.StartBattle(123456,CaptureRules);
            game=view.Game;
            game.Riders.Add(new Rider());
            game.Center.Health=1;
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            game.ChangeFormationBonus(6);
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.EndTurn();
            FinishMarch(view);
            Check(view.Field.Riding && !view.Field.ShowingDefeat(Slot.Center),"Wait for cavalry contact");
            view.Advance(.55f);
            Check(view.Field.ShowingDefeat(Slot.Center),"Automatic attack defeat");
            view.Advance(1.1f);
            Check(!view.Field.Falling,"Auto attack finished");

            view.StartBattle(123456,"SC21S");
            game=view.Game;
            view.ChooseKit(0);
            view.Issue(1);
            view.Issue(game.Hand.IndexOf(Card.Strike));
            view.Target(game.Center);
            view.Advance(.9f);
            view.Advance(1.2f);
            view.EndTurn();
            FinishMarch(view);
            string transcript=game.ReplayCode;
            Check(!view.LoadCode("SC1-0-P03") && view.Game==game && game.ReplayCode==transcript,
                "Invalid code preserves current battle");
            Check(view.LoadCode(transcript),"Load replay");
            for(int i=0;i<600 && view.Replaying;i++) view.Advance(.033f);
            Check(!view.Replaying && view.Game.Health==game.Health && view.Game.Center.Health==game.Center.Health &&
                view.Game.ReplayCode==transcript && string.Join(",",view.Game.Hand)==string.Join(",",game.Hand),"Same run");
            Check(view.LoadCode("123456"),"Open profession selection");
            view.ConfirmProfession();
            Check(view.Run.OnMap && view.Run.Step==0 && !view.Replaying,"Seed without inputs");
            view.OpenRestart();
            yield return new WaitForEndOfFrame();
            Save("SeedPanel");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS hand hit areas, four enemy defeats, opening strike, auto draw, seed and replay");
        }

        static void TapLegend(Jieting view,Room room)
        {
            var point=view.LegendRect((int)room).center;
            view.MapInput(EventType.MouseDown,point);
            view.MapInput(EventType.MouseUp,point);
        }

        IEnumerator CheckMap(Jieting view)
        {
            view.PreviewClock=true;
            view.StartCampaign(1024,"SC10");
            var run=view.Run;
            Check(run.Map.Width(1)==3,"Three starting routes");
            for(int i=0;i<run.Map.Width(1);i++)
                Check(run.CanEnter(i) && run.Map.At(1,i)==Room.Skirmish,"Start with small encounters");
            yield return new WaitForEndOfFrame();
            Save("CampaignStart");
            Vector2 origin=view.MapPoint(1,0);
            view.MapInput(EventType.MouseDown,view.LegendRect(0).center);
            view.MapInput(EventType.MouseDrag,origin);
            view.MapInput(EventType.MouseUp,origin);
            Check(!view.HighlightedRoom.HasValue && view.MapPoint(1,0)==origin && run.Step==0,"Drag from legend ignored");
            view.MapInput(EventType.MouseDown,origin);
            // IMGUI coordinates increase down the screen.
            for(int frame=1;frame<=20;frame++) {
                Vector2 finger=origin+new Vector2(0,frame*8);
                view.MapInput(EventType.MouseDrag,finger);
                float expected=frame<=2?origin.y:finger.y;
                Check(Mathf.Approximately(view.MapPoint(1,0).y,expected),"Pan follows the pointer after drag threshold");
                yield return new WaitForEndOfFrame();
                Save("CampaignClouds"+frame.ToString("D2"));
            }
            view.MapInput(EventType.MouseDrag,origin+new Vector2(0,900));
            view.MapInput(EventType.MouseUp,origin+new Vector2(0,900));
            Check(run.Step==0,"Drag does not enter a room");
            view.StartCampaign(1024,"SC10");
            run=view.Run;
            Check(view.StoryPending,"Changping legacy map starts at briefing");
            TapMap(view,view.StoryPoint(0));
            view.FinishRouteStory();
            string decisionCode=null;
            bool small=false, elite=false, usedSupply=false;
            for(int n=0;n<49;n++) {
                if(view.StoryPending) {
                    TapMap(view,view.StoryPoint(run.Row));
                    view.FinishRouteStory();
                }
                int row=run.Row+1;
                int bossRow=run.Map.BossRow;
                Check(run.OnMap && row<=bossRow,"Correct act and row");
                int pick=0;
                while(pick<run.Map.Width(row) && !run.CanEnter(pick)) pick++;
                Check(run.CanEnter(pick),"Route must continue");
                for(int i=0;i<run.Map.Width(row);i++)
                    if(n>=10 && run.CanEnter(i) && run.Map.At(row,i)==(row==1?Room.Training:Room.Skirmish)) pick=i;
                var point=view.MapPoint(row,pick);
                view.MapInput(EventType.MouseDown,point);
                view.MapInput(EventType.Repaint,Vector2.zero);
                view.MapInput(EventType.MouseUp,point);
                Check(run.Row==row && !run.OnMap,"Tap enters exactly one room");
                Check(run.Step==(row==bossRow?15:Mathf.Min(row,14)),"Only regular rooms and boss count");
                Check(!view.Cleared(row,pick),"No check on entering a room");
                if(n==2) {
                    Check(run.Current==Room.Training && run.AttackBonus==1,"Training");
                    yield return new WaitForEndOfFrame();
                    Save("CampaignTraining");
                }
                if(n==9) {
                    Check(run.Shopping && run.Merit==190,"Reach quartermaster with battle rewards");
                    yield return new WaitForEndOfFrame();
                    Save("Quartermaster");
                    view.Exchange(0);
                    view.Exchange(2);
                    view.Exchange(3);
                    view.Exchange(5);
                    Check(run.Merit==0 && run.Supplies.Count==2 && run.Equipment.Count==2,"Spend exact amount");
                    Check(!view.LoadCode(run.ReplayCode+"B0X") && view.Run==run,"Reject duplicate purchase");
                    yield return new WaitForEndOfFrame();
                    Save("QuartermasterBought");
                }
                if(n==15) {
                    Check(run.AwaitingDecision && run.Equipment.Count==2 && !run.Continue(),"Mandatory Changping choice");
                    decisionCode=run.ReplayCode;
                    yield return new WaitForEndOfFrame();
                    Save("ChangpingDecision");
                    Check(run.Decide(1) && run.Equipment.Count==0 && run.Merit==0 && run.Supplies.Count==1,
                        "Stratagem paid once, kits preserved");
                    yield return new WaitForEndOfFrame();
                    Save("ChangpingResult");
                }
                var fight=view.Game;
                if(fight!=null) {
                    if(n==16) {
                        Check(view.ShowsTerrain("ZhaoKuoSortie") && fight.Boss.Name=="赵括" && !view.Field.HasLianPo && fight.Treasures.Count==0 && fight.Morale>0,"Zhao Kuo after barracks");
                        Check(view.Field.VisibleTowerGuards==0,"Zhao Kuo keeps his own troops");
                        yield return new WaitForEndOfFrame();
                        Save("ChangpingZhaoKuo");
                    }
                    if(!usedSupply && n>9) {
                        Check(fight.Guard==fight.GuardValue && fight.Treasures.Count==2,"Equipment since turn one");
                        view.SwitchTab(Jieting.Tab.Kits);
                        yield return new WaitForEndOfFrame();
                        Save("QuartermasterKits");
                        view.HandlePointer(EventType.MouseDown,view.KitSlot(0).center);
                        view.HandlePointer(EventType.MouseUp,view.Arena.center);
                        Check(fight.Grain==4 && run.Supplies.Count==1,"Consume one purchased kit");
                        usedSupply=true;
                    }
                    if((!small && run.Current==Room.Skirmish) || (!elite && run.Current==Room.Elite)) {
                        yield return new WaitForEndOfFrame();
                        Save(run.Current==Room.Skirmish?"CampaignSkirmish":"CampaignElite");
                        small|=run.Current==Room.Skirmish;
                        elite|=run.Current==Room.Elite;
                    }
                    for(int turn=0;turn<60 && fight.State==Phase.Command;turn++) {
                        foreach(var card in new[]{Card.Guard,Card.Retreat,Card.Strike,Card.Cavalry}) {
                            int index=fight.Hand.IndexOf(card);
                            if(index<0 || fight.Blocked(index)!=null) continue;
                            view.Issue(index);
                            if(view.Targeting) view.Target(fight.Center.Alive?fight.Center:fight.Boss);
                            for(int tick=0;tick<4;tick++) view.Advance(1.1f);
                        }
                        view.EndTurn();
                        for(int tick=0;tick<8;tick++) view.Advance(1.1f);
                    }
                    Check(fight.State==Phase.Held && !fight.Boss.Alive,"Defeat encounter leader");
                    if(n==0 || n==1) {
                        yield return new WaitForEndOfFrame();
                        Save(n==1?"MeritElite":"MeritSkirmish");
                    }
                }
                if(run.Complete) break;
                view.ContinueRoute();
                Check(!view.Cleared(0,0),"No check on camp");
                if(row<bossRow) {
                    for(int c=0;c<run.Map.Width(row);c++)
                        Check(view.Cleared(row,c)==(c==pick),"Only the completed room is checked");
                } else Check(!view.HighlightedRoom.HasValue,"New act resets legend");
                if(run.Act==1 && (row==5 || row==9 || row==16)) {
                    yield return new WaitForEndOfFrame();
                    Save(row==5?"CampaignRoute":row==9?"QuartermasterRoute":"CampaignBoss");
                }
                if(n==4) {
                    string before=run.ReplayCode;
                    TapLegend(view,Room.Quartermaster);
                    Check(view.HighlightedRoom==Room.Quartermaster,"Highlight quartermasters");
                    yield return new WaitForEndOfFrame();
                    Save("CampaignHighlight");
                    TapLegend(view,Room.Elite);
                    Check(view.HighlightedRoom==Room.Elite,"Switch highlighted room type");
                    TapLegend(view,Room.Elite);
                    Check(!view.HighlightedRoom.HasValue && run.OnMap && run.Step==row && run.ReplayCode==before,
                        "Legend toggles without moving or adding replay inputs");
                }
                if(n==13 || n==14) {
                    yield return new WaitForEndOfFrame();
                    Save(n==13?"ChangpingApproach":"ChangpingBarracks");
                }
                if(n==15) TapLegend(view,Room.Skirmish);
            }
            Check(run.Complete && small && elite && usedSupply,"Complete three acts");
            yield return new WaitForEndOfFrame();
            Save("CampaignVictory");
            string code=run.ReplayCode;
            Check(!view.LoadCode(code+"R0X") && view.Run==run,"Invalid replay preserves campaign");
            Check(view.LoadCode(code),"Replay whole campaign");
            for(int tick=0;tick<8000 && view.Replaying;tick++) view.Advance(.43f);
            Check(!view.Replaying && view.Run.ReplayCode==code && view.Run.Complete && view.Game.Health==run.Fight.Health &&
                view.Game.Boss.Power==run.Fight.Boss.Power && view.Run.Merit==run.Merit &&
                view.Run.Supplies.Count==1 && view.Run.Supplies[0]==Kit.Smoke && view.Run.Equipment.Count==0,
                "Replay through purchases and encounters");
            Check(view.LoadCode(decisionCode+"H2XC0XR0X"),"Replay alternative Changping choice");
            for(int tick=0;tick<8000 && view.Replaying;tick++) view.Advance(.43f);
            Check(!view.Replaying && view.ShowsTerrain("LianPoFort") &&
                view.Game.Boss.Name=="廉颇" && view.Game.Treasures.Count==2 &&
                view.Run.Merit>0 && view.Run.Supplies.Count==1,"Lian Po without paying");
            yield return CheckFortification(view);
            Check(view.LoadCode(decisionCode.Replace("SC10-","SC8-")+"H2XC0XR0X"),"Replay legacy Lian Po");
            for(int tick=0;tick<8000 && view.Replaying;tick++) view.Advance(.43f);
            Check(!view.Replaying && !view.Game.Boss.ScorchedEarth && view.Game.Boss.Attacking,"SC8 keeps original boss");
            yield return CheckLianPo(view);
            foreach(int seed in new[]{17,16,3}) {
                Room result=seed==17?Room.Skirmish:seed==16?Room.Elite:Room.Mystery;
                string transcript="SC10-"+seed+"-R0XP3XP33E0XP"+(seed==17?4:0)+"XP"+(seed==17?2:seed==16?0:1)+"3C0XR0X";
                Check(view.LoadCode(transcript),"Load mystery replay");
                for(int tick=0;tick<500 && view.Replaying;tick++) view.Advance(.43f);
                run=view.Run;
                Check(!view.Replaying && run.ReplayCode==transcript && run.Step==2 && run.Map.At(2,0)==Room.Mystery &&
                    run.Current==result && run.Merit==20,"Mystery replay resolved once");
                if(result==Room.Mystery) {
                    Check(view.Game==null && run.AttackBonus==0 && run.GuardBonus==0,"Neutral mystery");
                    yield return new WaitForEndOfFrame();
                    Save("MysteryEvent");
                    view.ContinueRoute();
                    Check(run.OnMap && run.Step==2 && view.Cleared(2,0),"Continue from mystery");
                } else Check(view.Game.Boss.Name==(result==Room.Skirmish?"斥候":"先锋"),"Mystery fight");
            }
            Debug.Log("PASS map taps, pan, check marks, legend, barracks, mystery outcomes, merit, shop, both Changping bosses and three-act replay");
        }

        IEnumerator CheckFortification(Jieting view)
        {
            var g=view.Game;
            string start=g.ReplayCode;
            File.WriteAllText(Path.Combine(Application.temporaryCachePath,"FortStart.txt"),start);
            var area=view.EnemyHitArea(g.Boss);
            Check(area.Contains(view.EnemyBarPosition(Slot.Boss)+Vector2.up*20) &&
                area.Contains(view.Field.EnemyFeet(Slot.Boss)-Vector2.up*54),"Health and body share the tap area");
            view.OpenFort();
            view.EndTurn();
            Check(view.Inspecting && !view.Field.Moving && g.ReplayCode==start,"Fort inspection pauses combat");
            yield return new WaitForEndOfFrame();
            Save("FortDetail");
            view.CloseInspection();
            view.EndTurn();
            view.Advance(.65f);
            Check(view.Field.AxePose==0 && !g.Boss.Attacking,"Seated while ordering defense");
            for(int i=0;i<4;i++) view.Advance(1.1f);
            Check(g.Round==2 && g.Boss.Morale==20 && g.Center.Guard==5 && g.Boss.Guard==5 &&
                !g.Hand.Contains(Card.Qingye),"Defend formation");
            yield return new WaitForEndOfFrame();
            Save("FortDefense");

            Check(view.LoadCode(start),"Replay to boss");
            for(int tick=0;tick<8000 && view.Replaying;tick++) view.Advance(.43f);
            g=view.Game;
            Check(!view.Replaying && g.UseKit(0),"Smoke for the opening charge");
            view.Issue(g.Hand.IndexOf(Card.Retreat));
            view.Issue(g.Hand.IndexOf(Card.Charge));
            view.Target(g.Center);
            for(int i=0;i<4;i++) view.Advance(1.1f);
            Check(!g.Center.Alive && g.Boss.Fortifying,"Clear the center");
            view.EndTurn();
            for(int i=0;i<4;i++) view.Advance(1.1f);
            view.Issue(g.Hand.IndexOf(Card.Strike));
            view.Target(g.Boss);
            for(int i=0;i<4;i++) view.Advance(1.1f);
            Check(g.Boss.Attacking && g.Boss.Health==40 && g.Boss.Guard==2,"Shield hit triggers retaliation");
            view.Issue(g.Hand.IndexOf(Card.Guard));
            view.Issue(g.Hand.IndexOf(Card.Cavalry));
            File.WriteAllText(Path.Combine(Application.temporaryCachePath,"FortAxe.txt"),g.ReplayCode);
            view.EndTurn();
            AdvanceToBoss(view);
            view.Advance(Battlefield.Contact);
            Check(view.Field.AxePose==6 && g.Round==3,"Swing at first opportunity");
            yield return new WaitForEndOfFrame();
            Save("FortAxe");
            for(int i=0;i<4;i++) view.Advance(1.1f);
            Check(g.State==Phase.Command && g.Health<20 && g.Deck.Count==1 &&
                g.Boss.Attacking && g.Boss.Guard==0,"Axe hit and next hand");
            view.OpenPile(Jieting.Inspection.Draw);
            yield return new WaitForEndOfFrame();
            Save("FortQingyePile");
            view.CloseInspection();
            if(!g.Hand.Contains(Card.Qingye)) {
                Check(g.Deck[0]==Card.Qingye && g.Grain==3,"Undrawn Qingye stays inactive");
                view.ChooseKit(g.Bag.IndexOf(Kit.BrickForJade));
                view.Issue(0);
            }
            Check(g.Hand.Contains(Card.Qingye) && g.Grain==2,"Qingye reserves grain only once drawn");
            yield return new WaitForEndOfFrame();
            Save("FortQingye");
            view.Issue(g.Hand.IndexOf(Card.Qingye));
            Check(g.Grain==1 && g.Discard.Contains(Card.Qingye),"Release the grain when played");
            Check(view.LoadCode(g.ReplayCode),"Replay through axe");
            for(int tick=0;tick<8000 && view.Replaying;tick++) view.Advance(.43f);
            Check(!view.Replaying && view.Game.ReplayCode==g.ReplayCode && view.Game.Health==g.Health &&
                view.Game.Boss.Morale==30 && view.Game.Grain==1 && view.Game.Discard.Contains(Card.Qingye),
                "Deterministic retaliation");
            Check(string.Join(",",view.Game.Hand)==string.Join(",",g.Hand) &&
                string.Join(",",view.Game.Deck)==string.Join(",",g.Deck),"Replay preserves card order");
            view.EndTurn();
            FinishMarch(view);
            g=view.Game;
            Check(g.State==Phase.Overrun && !g.Deck.Contains(Card.Qingye) && !g.Discard.Contains(Card.Qingye),
                "Remove both the discarded and the lethal hit's temporary card");
            Debug.Log("PASS fortification, morale, axe retaliation, temporary Qingye cleanup and replay");
        }

        static void CheckFortClearance(Jieting view)
        {
            var field=view.Field;
            float bottom=view.EnemyBarPosition(Slot.Boss).y-Battlefield.PlateBorder+Battlefield.PlateHeight;
            float seat=field.EnemyFeet(Slot.Boss).y;
            float highest=Mathf.Min(TroopMesh.Chair.Top,TroopMesh.OrderAxe(2).Top);
            Check(Mathf.Min(field.LianPoTop,seat+highest*field.LianPoScale)-bottom>=7.99f,
                "Chair back and raised axe stay clear of the boss health bar");
        }

        IEnumerator CheckLianPo(Jieting view)
        {
            var field=view.Field;
            var game=view.Game;
            Check(field.HasLianPo && field.AxePose==0 && !view.EnemyHitArea(game.Center).Overlaps(view.EnemyHitArea(game.Boss)),
                "Seated general has a separate target");
            Check(field.VisibleTowerGuards==10,"Four center and six wing guards");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return new WaitForEndOfFrame();
            Save("ChangpingLianPo");
            var seat=field.EnemyFeet(Slot.Boss);
            foreach(int height in new[]{640,715,800,880,920,1000}) {
                field.Resize(height);
                CheckFortClearance(view);
                Check(!view.EnemyHitArea(game.Center).Overlaps(view.EnemyHitArea(game.Boss)),
                    "Seat and center retain separate targets at height "+height);
            }
            field.Resize(view.Arena.height);
            CheckFortClearance(view);
            view.EndTurn();
            AdvanceToBoss(view);
            int poses=0;
            for(int frame=1;frame<=48;frame++) {
                view.Advance(1f/24);
                Check(field.VisibleTowerGuards==10,"Tower shields throughout the advance and withdrawal");
                poses|=1<<field.AxePose;
                if(frame==19) Check(game.Round==1 && field.AxePose==5,"Swing precedes damage");
                if(frame==20) {
                    Vector2 strike=field.EnemyPosition(Slot.Boss);
                    Check(game.Round==2 && field.AxePose==6,"Axe contact resolves the round");
                    Check(strike.y>seat.y+240 && Mathf.Abs(strike.y-field.TargetY*view.Arena.height)<2 &&
                        Mathf.Abs(strike.x+76*field.UnitScale-field.TargetX)<2,"Axe reaches the player");
                    Check(field.EnemyPosition(Slot.Center).x-strike.x>140,"Guards make space for the charge");
                }
                yield return new WaitForEndOfFrame();
                Save("Axe"+frame.ToString("D2"));
            }
            Check(poses==255 && field.AxePose==0 && field.EnemyPosition(Slot.Boss)==field.EnemyFeet(Slot.Boss),
                "All eight action poses and return to chair");
            game.Boss.Doubt=true;
            view.EndTurn();
            view.Advance(.6f);
            Check(field.Moving && field.AxePose==0 && field.EnemyPosition(Slot.Boss)==seat,"No movement while doubtful");
            FinishMarch(view);
            game.Riders.Add(new Rider { Elite=true, Life=3 });
            view.EndTurn();
            AdvanceToBoss(view);
            view.Advance(Battlefield.Contact);
            float line=field.EnemyPosition(Slot.Boss).y;
            Check(field.AxePose==6 && line>seat.y+130 && line<field.PlayerFeet.y-135 &&
                Mathf.Abs(line-field.TargetY*view.Arena.height)<2,"Axe stops at cavalry");
            yield return new WaitForEndOfFrame();
            Save("LianPoCavalry");
            view.Advance(1.3f);
            view.Advance(1.2f);
            Check(field.EnemyPosition(Slot.Boss)==seat && field.AxePose==0,"Return after cavalry strike");
            game.Center.Health=0;
            game.ChangeMorale(50);
            game.Hand.Add(Card.Strike);
            view.Issue(game.Hand.IndexOf(Card.Strike));
            view.Target(game.Boss);
            view.Advance(1.15f);
            view.Advance(.23f);
            Check(field.ShowingDefeat(Slot.Boss) && field.AxePose==8,"Lian Po kneels on defeat");
            Check(field.ShowingDefeat(Slot.Center) && field.VisibleTowerGuards==10,"Defeated guards keep their shields");
            yield return new WaitForEndOfFrame();
            Save("LianPoDefeat");
            Debug.Log("PASS Lian Po charge, player and cavalry contact, recovery, doubt and defeat");
        }

        IEnumerator CheckKit(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            view.Game.AddKit(Kit.BrickForJade);
            var game=view.Game;
            string initial=game.ReplayCode;
            void Tap(Vector2 point) {
                view.HandlePointer(EventType.MouseDown,point);
                view.HandlePointer(EventType.MouseUp,point);
            }
            view.SwitchTab(Jieting.Tab.Kits);
            Tap(view.KitSlot(0).center);
            view.EndTurn();
            view.ConfirmKit();
            Check(view.Discarding && view.CurrentTab==Jieting.Tab.Kits && !view.Field.Moving &&
                game.Bag.Count==1 && game.ReplayCode==initial,"Wait for discard");
            yield return new WaitForEndOfFrame();
            Save("KitPick");
            Tap(view.DiscardSlot(2).center);
            Check(view.KitDiscard==2 && game.ReplayCode==initial,"Tap previews a discard");
            Tap(view.DiscardSlot(2).center);
            Check(view.KitDiscard<0,"Tap again to clear");
            Tap(view.DiscardSlot(1).center);
            view.CancelSelection();
            Check(!view.Discarding && view.KitDiscard<0 && view.CurrentTab==Jieting.Tab.Kits &&
                game.Bag.Count==1 && game.Hand.Count==5 && game.ReplayCode==initial,"Cancel returns to the bag");
            Tap(view.KitSlot(0).center);
            Tap(view.DiscardSlot(1).center);
            int strike=game.Hand.IndexOf(Card.Strike);
            Tap(view.DiscardSlot(strike).center);
            Check(view.KitDiscard==strike && game.ReplayCode==initial,"Change the choice before committing");
            yield return new WaitForEndOfFrame();
            Save("KitSelected");
            view.ConfirmKit();
            view.ConfirmKit();
            Check(game.ReplayCode==initial+"K0"+strike && view.CurrentTab==Jieting.Tab.Action,"Record exactly one kit use");
            view.Advance(.7f);
            Check(!view.Targeting && !view.Discarding && game.Hand.Count==7 && game.Bag.Count==0 &&
                game.Grain==3 && game.Deck.Count==5 && game.Discard[0]==Card.Strike,"Exchange attack");
            yield return new WaitForEndOfFrame();
            Save("KitResult");
            view.StartBattle(1824,CaptureRules);
            view.Game.AddKit(Kit.BrickForJade);
            game=view.Game;
            game.AddKit(Kit.Rations);
            game.AddKit(Kit.Medicine);
            view.SwitchTab(Jieting.Tab.Kits);
            yield return new WaitForEndOfFrame();
            Save("KitsFull");
            Tap(view.KitSlot(1).center);
            yield return new WaitForEndOfFrame();
            Save("KitRations");
            view.CancelSelection();
            game.Draw(2);
            view.ChooseKit(0);
            yield return new WaitForEndOfFrame();
            Save("KitHand");
            Tap(view.DiscardSlot(6).center);
            view.ConfirmKit();
            Check(game.Hand.Count==9 && game.Bag.Count==2 && game.Bag[0]==Kit.Rations,"Seventh card");
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            game.AddKit(Kit.BrickForJade);
            game.Draw(5);
            view.ChooseKit(0);
            for(int i=0;i<10;i++) {
                Tap(view.DiscardSlot(i).center);
                Check(view.KitDiscard==i && game.Hand.Count==10,"Tap any of ten choices");
            }
            yield return new WaitForEndOfFrame();
            Save("KitFullHand");
            view.ConfirmKit();
            Check(game.Hand.Count==10 && game.ReplayCode.EndsWith("K09"),"One open slot after discard");
            view.StartBattle(1824);
            game=view.Game;
            game.AddKit(Kit.BrickForJade);
            game.Hand.Clear();
            game.Hand.AddRange(new[]{Card.Retreat,Card.Guard,Card.Trample});
            view.SwitchTab(Jieting.Tab.Kits);
            Tap(view.KitSlot(game.Bag.IndexOf(Kit.BrickForJade)).center);
            yield return new WaitForEndOfFrame();
            Save("KitThree");
            Tap(view.DiscardSlot(1).center);
            yield return new WaitForEndOfFrame();
            Save("KitThreeSelected");
            view.ConfirmKit();
            view.Advance(.7f);
            yield return new WaitForEndOfFrame();
            Save("KitThreeResult");
            view.StartBattle(1824,CaptureRules);
            view.Game.AddKit(Kit.BrickForJade);
            view.Game.Hand.Clear();
            view.ChooseKit(0);
            Check(!view.Discarding && view.Game.Bag.Count==1,"Empty hand");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS kit selection, change, cancel, single commit, draw, ten cards and empty hand");
        }

        IEnumerator CheckDefenseMotion(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var field=view.Field;
            var game=view.Game;
            view.Issue(game.Hand.IndexOf(Card.Guard));
            for(int frame=0;frame<44;frame++) {
                if(frame%12==0 && frame<36) {
                    if(game.Grain==0) { game.AddKit(Kit.Rations); game.UseKit(game.Bag.IndexOf(Kit.Rations)); }
                    game.Hand.Add(Card.Cavalry);
                    view.Issue(game.Hand.Count-1);
                }
                view.Advance(1f/24);
                yield return new WaitForEndOfFrame();
                Save("RideIn"+frame.ToString("D2"));
            }
            view.StartBattle(1824,CaptureRules);
            game=view.Game;
            view.Issue(game.Hand.IndexOf(Card.Guard));
            for(int n=0;n<4;n++) {
                if(game.Grain==0) { game.AddKit(Kit.Rations); game.UseKit(game.Bag.IndexOf(Kit.Rations)); }
                game.Hand.Add(Card.Cavalry);
                view.Issue(game.Hand.Count-1);
                int file=Mathf.Min(n,2);
                var start=field.SquadPosition(file);
                Check(start.y>view.Arena.height && start.x==field.SquadFeet(file).x,"Enter below own file");
                view.Advance(.14f);
                var mid=field.SquadPosition(file);
                Check(mid.x==start.x && mid.y<start.y && mid.y>field.SquadFeet(file).y,"Ride up the file");
                if(n==1) Check(field.EntryRemaining(0)>0,"Independent overlapping arrivals");
                if(n==2) {
                    yield return new WaitForEndOfFrame();
                    Save("RidersEntering");
                }
            }
            view.Advance(.61f);
            Check(game.Riders.Count==3 && field.SquadPosition(2)==field.SquadFeet(2),"Reinforcements in place");

            OpenFort(view);
            game=view.Game;
            view.Issue(game.Hand.IndexOf(Card.Cavalry));
            Check(game.Riders.Count==1,"Summon at the fort");
            game.ChangeFormationBonus(8);
            game.ChangeMorale(-game.Morale);
            view.Issue(game.Hand.IndexOf(Card.Guard));
            if(game.Distance==0) view.Issue(game.Hand.IndexOf(Card.Retreat));
            view.Advance(.65f);
            view.EndTurn();
            Check(field.Buffing && field.Attacker==Slot.Boss,"Lian Po orders defense first");
            for(int frame=0;frame<=31;frame++) {
                if(frame>0) view.Advance(1f/24);
                CheckFortClearance(view);
                if(frame==7) Check(field.OrderPose==2 && game.Boss.Guard==0,"Axe up before defense");
                if(frame==14) Check(field.OrderPose==3 && game.Boss.Guard==5,"Guard appears on downswing");
                yield return new WaitForEndOfFrame();
                Save("FortOrder"+frame.ToString("D2"));
            }
            FinishMarch(view);
            Check(field.Riding && game.RiderImpacts[0].Blocked>0 && view.VisibleGuard(game.Center)==5,
                "No early guard loss");
            view.Advance(Battlefield.RideContact+.05f);
            Check(view.VisibleGuard(game.Center)==game.Center.Guard && game.Center.Guard<5,
                "Riders connect with guard");
            yield return new WaitForEndOfFrame();
            Save("RiderBlock");
            Debug.Log("PASS bottom entry, overlapping summons, full formation, seated axe, guard and rider contact");
        }

        static readonly int[] FormationHeights={554,640,715,840,920,1000};

        static void CheckFormationSize(Jieting view,string note)
        {
            var field=view.Field;
            Check(field.FormationMatchesTiers && field.CommandersLargest,"Commander hierarchy "+note);
            Check(field.RidersFitFormation,"Squad bounds "+note);
            for(int i=0;i<field.Squads.Count;i++) {
                var feet=field.SquadFeet(i);
                var bar=view.RiderBarPosition(i);
                float top=bar.y-field.RiderLabelHeight;
                Check(Mathf.Abs(bar.x-feet.x)<.01f && bar.y+(field.CompactRiderPlate?8:12)<
                    feet.y-field.SquadHeight(field.Squads[i].Elite),"Centered overhead HP "+note);
                Check(top>field.EnemyFeet(Slot.Center).y && feet.y-field.SquadHeight(field.Squads[i].Elite)>
                    field.EnemyFeet(Slot.Center).y,"Squad and plate clear enemies "+note);
                if(Mathf.Abs(feet.x-360)<100) Check(feet.y<field.PlayerTop,"Squad clears hero "+note);
            }
        }

        IEnumerator CheckCommanderScale(Jieting view)
        {
            view.PreviewClock=true;
            var field=view.Field;
            foreach(var job in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Archer,StarterSet.Shield}) {
                view.StartCampaign(2,starters:job);
                view.EnterRoom(0);
                Check(view.Game!=null,"Opening fight "+job);
                var riders=view.Game.Riders;
                foreach(int height in FormationHeights) {
                    field.Resize(height);
                    string note=job+" at "+height;
                    float baseline=field.CommanderHeight;
                    for(int count=0;count<=Battle.FormationSize;count++) {
                        if(count>0) riders.Add(new Rider { Shield=job==StarterSet.Shield, Elite=count==2 && job!=StarterSet.Shield });
                        view.Advance(.01f);
                        Check(field.CommanderHeight==baseline,"Fixed scale "+note);
                        CheckFormationSize(view,note+" squads="+count);
                    }
                    field.HitSquads.AddRange(riders);
                    riders.Clear();
                    // Tick the formation alone so the HUD cannot retire the hit snapshot first.
                    field.Step(.01f);
                    Check(field.Squads.Count==Battle.FormationSize,"Retain pre-hit line "+note);
                    CheckFormationSize(view,note+" hit");
                    field.HitSquads.Clear();
                    view.Advance(.01f);
                    CheckFormationSize(view,note+" cleared");
                }
                field.Resize(view.Arena.height);
            }
            view.StartBattle(1824,CaptureRules);
            var game=view.Game;
            view.Issue(game.Hand.IndexOf(Card.Cavalry));
            Check(game.Riders.Count==1,"Summon before sortie");
            view.Advance(.65f);
            int hp=game.Center.Health;
            view.Issue(game.Hand.IndexOf(Card.Strike));
            view.Target(game.Center);
            for(int i=0;i<50;i++) {
                view.Advance(1f/24);
                Check(field.FormationMatchesTiers && field.CommandersLargest,"Sortie frame "+i);
            }
            Check(!field.Moving && game.Center.Health<hp,"Hit and return with cavalry");
            CheckFormationSize(view,"returned");
            JumpToStory(view,"SC63-22-Q1XH2XC0XR0XP4XP10P0XE0XP00C0XR0X");
            game=view.Game;
            Check(game.Special==Encounter.Tigers,"Reach enemy Tiger Cavalry");
            for(int i=0;i<Battle.FormationSize;i++) game.Riders.Add(new Rider());
            foreach(int height in FormationHeights) {
                field.Resize(height);
                game.Riders[0].Elite=false;
                field.Step(.01f);
                CheckFormationSize(view,"ordinary "+height);
                // The enemy wings and the promoted squad are both Tiger Cavalry.
                Check(Mathf.Abs(field.EnemyHeight(Slot.Center)-field.SoldierHeight(false))<.01f &&
                    Mathf.Abs(field.EnemyHeight(Slot.Left)-field.SoldierHeight(true))<.01f,"Matched opposing ranks "+height);
                game.Riders[0].Elite=true;
                field.Step(.01f);
                CheckFormationSize(view,"promoted "+height);
            }
            field.Resize(view.Arena.height);
            if(Application.platform!=RuntimePlatform.WebGLPlayer) {
                yield return new WaitForEndOfFrame();
                Save("MatchedTigers");
            }
            JumpToStory(view,YianRun()+"H2XC0XR0X");
            Check(view.Game.LiMu && view.Game.AllyPresent && view.Game.Riders.Count==2,"Yian deployment");
            view.Advance(.01f);
            CheckFormationSize(view,"Yian");
            Check(Mathf.Abs(field.AllyFeet(BattleAlly.Huan).y-field.PlayerFeet.y)<.01f,
                "Huan stands beside the player");
            yield return new WaitForEndOfFrame();
#if SHACHANG_WECHAT && !UNITY_EDITOR
            while(PixelSheets.WaitingForFrame) {
                Check(!PixelSheets.Failed,"Yian atlases");
                yield return new WaitForEndOfFrame();
            }
#endif
            Debug.Log("PASS equal tiers 100/80/70/65, four professions, six heights, 0-3 squads, impact, removal, sortie, promotion and Yian deployment");
            if(Application.platform!=RuntimePlatform.WebGLPlayer) Save("CommanderYian");
        }

        IEnumerator CheckSquads(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824,CaptureRules);
            var field=view.Field;
            var riders=view.Game.Riders;
            for(int i=0;i<Battle.FormationSize;i++) riders.Add(new Rider());
            foreach(bool elite in new[]{false,true}) {
                foreach(var rider in riders) { rider.Elite=elite; rider.Life=elite?3:1; }
                foreach(int height in FormationHeights) {
                    field.Resize(height);
                    view.Advance(.01f);
                    Check(field.VisibleAllies==Battlefield.SquadSize*3+1 && field.RidersFitFormation,
                        "Three readable cavalry squads at height "+height);
                    CheckFormationSize(view,"cavalry "+height);
                }
            }
            riders[1].Elite=riders[2].Elite=false;
            riders[1].Life=riders[2].Life=1;
            field.Resize(view.Arena.height);
            view.Advance(.01f);
            yield return new WaitForEndOfFrame();
            Save("SquadLine");
            view.StartBattle(1824,CaptureRules);
            view.PreviewClock=false;
            Debug.Log("PASS cavalry artwork, scale, plate clearance and full formation at six heights");
        }

        IEnumerator CheckGuard(Jieting view)
        {
            view.PreviewClock=true;
            var field=view.Field;
            for(int count=0;count<=Battle.FormationSize;count++) {
                view.StartBattle(1824,CaptureRules);
                var game=view.Game;
                for(int i=0;i<count;i++) game.Riders.Add(new Rider());
                view.Advance(.01f);
                float center=field.SquadFeet(0).y;
                float rear=field.SquadFeet(1).y;
                Check(rear>center && field.VisibleAllies==count*Battlefield.SquadSize+1,"Resting formation");
                Check(field.RidersFitFormation,"Resting riders fit below the plate at readable size");
                if(count>0) {
                    float plateTop=view.RiderBarPosition(0).y-field.RiderLabelHeight;
                    Check(plateTop>field.EnemyFeet(Slot.Center).y,"Squad plate clears enemy feet");
                }
                yield return new WaitForEndOfFrame();
                if(count==3) Save("Guard00");
                view.Issue(game.Hand.IndexOf(Card.Guard));
                for(int frame=1;frame<=14;frame++) {
                    view.Advance(1f/24);
                    Check(game.Guard==1 && field.VisibleAllies==count*Battlefield.SquadSize+1,"Guard changed unit count");
                    for(int i=1;i<count;i++) {
                        float y=field.SquadFeet(i).y;
                        if(frame==5) Check(center<y && y<rear,"Wing must advance gradually");
                        if(frame>=12) Check(Mathf.Approximately(y,center),"Wing out of line");
                    }
                    if(count==3) {
                        yield return new WaitForEndOfFrame();
                        Save("Guard"+frame.ToString("D2"));
                    }
                }
                yield return new WaitForEndOfFrame();
                Save("Defend"+count);
            }
            var battle=view.Game;
            battle.ChangeFormationBonus(3);
            battle.Hand.Add(Card.Guard);
            view.Issue(battle.Hand.Count-1);
            view.Advance(.1f);
            Check(battle.Guard==5 && field.SquadFeet(1).y==field.SquadFeet(0).y,"Stack defense in place");
            yield return new WaitForEndOfFrame();
            Save("GuardStack");
            view.EndTurn();
            AdvanceToBoss(view);
            int remaining=battle.Guard;
            view.Advance(.8f);
            Check(battle.Guard==remaining && remaining<5 && field.SquadFeet(2).y==field.SquadFeet(0).y,"Hold through approach");
            view.Advance(.1f);
            Check(battle.Guard==0 && battle.Riders.Count==3,"Block at impact");
            yield return new WaitForEndOfFrame();
            Save("GuardGone");
            view.Advance(1.2f);
            float line=field.SquadFeet(0).y;
            Check(battle.State==Phase.Command && field.SquadFeet(1).y==line && field.SquadFeet(2).y==line,
                "Hold through enemy return");
            Check(!field.Riding && field.Withdrawing,"No opening attack: withdraw immediately");
            view.Advance(.22f);
            Check(field.SquadFeet(1).y>line && field.Withdrawing,"Withdrawal in progress");
            view.Advance(.3f);
            Check(!field.Withdrawing && field.SquadFeet(2).y>line,"Wings return");

            // Repeat with a damaging opening attack. Capture from the turn boundary.
            view.StartBattle(1824,CaptureRules);
            battle=view.Game;
            for(int i=0;i<3;i++) battle.Riders.Add(new Rider());
            view.Issue(battle.Hand.IndexOf(Card.Retreat));
            battle.ChangeFormationBonus(4);
            view.Issue(battle.Hand.IndexOf(Card.Guard));
            view.Advance(.6f);
            view.EndTurn();
            FinishMarch(view);
            Check(battle.Guard==0 && field.SquadFeet(1).y==line,"Guard expires before withdrawal");
            Check(battle.LastRiderDamage==3 && field.Riding,"Open with all three attacks");
            for(int frame=0;frame<=40;frame++) {
                if(frame>0) view.Advance(1f/24);
                if(frame<=27) Check(field.Riding && field.SquadFeet(1).y==line && field.SquadFeet(2).y==line,
                    "Wings must attack from the front line");
                if(frame==32) {
                    Check(!field.Riding && field.Withdrawing && field.SquadFeet(1).y>line,"Withdraw after attack");
                    view.EndTurn();
                    Check(!field.Moving && battle.Round==2,"Finish returning before accepting commands");
                }
                yield return new WaitForEndOfFrame();
                Save("Regroup"+frame.ToString("D2"));
            }
            Check(!field.Withdrawing && field.SquadFeet(2).y>line,"Complete withdrawal");

            // Legacy replays still use the defensive saddle.
            view.StartBattle(1824,"SC2");
            battle=view.Game;
            for(int i=0;i<2;i++) battle.Riders.Add(new Rider());
            battle.Acquire(Treasure.Saddle);
            view.Issue(battle.Hand.IndexOf(Card.Guard));
            view.Advance(.6f);
            battle.AddKit(Kit.Rations);
            battle.UseKit(battle.Bag.IndexOf(Kit.Rations));
            battle.Hand.Add(Card.Thunder);
            view.Issue(battle.Hand.Count-1);
            view.EndTurn();
            view.Advance(.6f);
            Check(battle.IsExtraTurn && battle.Guard==1 && field.SquadFeet(1).y==line,"Fresh guard holds on extra turn");
            view.StartBattle(1824,CaptureRules);
            Debug.Log("PASS guard expiry, auto draw, opening strike, delayed withdrawal and fresh guard");
        }
    }

    public sealed partial class Jieting
    {
        internal bool ReadyAfterBreach => Active && !Busy;
        internal void ConfirmFinalReport() { if(FinalRoomReport) BeginFinal(); }

        internal IEnumerator CheckEnemyHold()
        {
            void Hold(Enemy unit,Vector2 point) {
                string before=campaign.ReplayCode;
                int grain=game.Grain;
                HandlePointer(EventType.MouseDown,point);
                Advance(.25f);
                PreviewCapture.Check(!Inspecting,"Short press stays on the field");
                HandlePointer(EventType.MouseDrag,point+Vector2.right*4);
                Advance(.16f);
                HandlePointer(EventType.MouseUp,point);
                PreviewCapture.Check(InspectedEnemy==unit && !Active && pressed==default &&
                    campaign.ReplayCode==before && game.Grain==grain,"Inspect the intended unit without issuing a command");
            }
            Advance(1);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Check(game.ZhaoScouts && !HasPursuits,"Ordinary Changping skirmish");
            var scout=game.Center;
            var plate=TargetRect(scout).center;
            plate.y=TargetRect(scout).y+34;
            HandlePointer(EventType.MouseDown,plate);
            HandlePointer(EventType.MouseDrag,plate+Vector2.down*30);
            Advance(.6f);
            HandlePointer(EventType.MouseUp,plate);
            PreviewCapture.Check(!Inspecting,"Movement cancels enemy hold");
            Hold(scout,plate);
            PreviewCapture.Check(enemyActions[0].mark.Icon==IntentIcon.Guard && enemyActions[0].meaning.Contains("10") &&
                scout.Guard==0 && enemyEffects[0].text.Contains("3"),"Upcoming shield and withdrawal, no guard yet");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("ScoutHold");
            CloseDialog();
            scout.Doubt=true;
            scout.Status.Weaken(2);
            scout.Status.Expose(1);
            Hold(scout,plate);
            PreviewCapture.Check(enemyActions[0].mark.Icon==IntentIcon.Wait && enemyEffects.Count==5 &&
                enemyEffects[3].text.Contains("4"),"Doubt defers this squad's withdrawal");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("ScoutHoldStatus");
            CloseDialog();
            var run=new Campaign(FirstWorld());
            PreviewCapture.Check(run.Enter(2) && run.Fight.Play(run.Fight.Hand.IndexOf(Card.Retreat)) &&
                run.Fight.Play(run.Fight.Hand.IndexOf(Card.Charge),run.Fight.Center) && run.Continue(1) &&
                run.Enter(run.Map.Width(2)-1),"Guided second skirmish");
            SetCampaign(run);
            guide=Guide.FirstMarch|Guide.Welcomed|Guide.Inspected|Guide.Discard;
            Advance(1);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("WolfHoldGuide");
            var wolf=game.Center;
            Hold(wolf,field.EnemyPosition(wolf.Slot)+Vector2.up*(FieldTop-36));
            PreviewCapture.Check(Learned(Guide.EnemyInspected) && enemyActions[0].mark.Icon==IntentIcon.Attack,
                "Wolf body teaches enemy inspection");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("WolfHold");
            CloseDialog();
            PreviewCapture.Check(Active && game.Incoming==20 && game.Guard==0,"Guide proceeds to defense");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("WolfAfterHold");
            foreach(int seed in new[]{18,4}) {
                PreviewCapture.Check(RunAction.TryRead($"SC56-{seed}-Q1XR0X",out _,out _,out _,out _,out var example),
                    "Load known enemy orders");
                SetCampaign(example);
                Advance(1);
                yield return new WaitForEndOfFrame();
                var enemy=seed==18 ? game.Boss : game.Enemies[(int)Slot.Right];
                Hold(enemy,TargetRect(enemy).center);
                if(seed==18) {
                    PreviewCapture.Check(enemyActions.Count==2 && enemyActions[0].mark.Icon==IntentIcon.Prepare &&
                        enemyActions[1].mark.Icon==IntentIcon.Attack && enemyActions[1].when=="下轮","Known heavy attack");
                    yield return new WaitForEndOfFrame();
                    PreviewCapture.Save("HoldForecast");
                } else PreviewCapture.Check(enemyActions.Count==1 && enemyActions[0].meaning.Contains("招架"),
                    "Shield for parry, no hidden orders");
                CloseDialog();
            }
            Debug.Log("PASS enemy plate and body hold, cancellation, scout countdown, status and guide");
        }

        internal IEnumerator CheckBenefits()
        {
            var sheet=Resources.Load<Texture2D>("Jieting/PositiveStatus");
            PreviewCapture.Check(sheet && sheet.width==80 && sheet.height==80 && sheet.filterMode==FilterMode.Point,
                "Positive status sprite grid");
            PreviewAllProfessions();
            void Begin(StarterSet profession) {
                StartCampaign(4,starters:profession);
                if(ShowingActIntro) EndActIntro();
                if(campaign.Council) { campaign.Decide(2); ContinueRoute(); }
                EnterRoom(0);
                Advance(1.2f);
                game.Riders.Clear();
                game.Hand.Clear();
            }
            Begin(StarterSet.Cavalry);
            game.Hand.AddRange(new[]{Card.Strike,Card.Charge,Card.Guard});
            void Use(Card card) {
                game.Hand.Add(card);
                PreviewCapture.Check(game.Play(game.Hand.Count-1),"Benefit trigger "+card);
            }
            void Play(Card card) {
                while(game.Grain<=game.Cost(card)) Use(Card.Supply);
                Use(card);
                TickCardFlight(3);
            }
            Play(Card.LoneStand);
            Play(Card.UnityRide);
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(.55f);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Check(benefits[0].Number=="+30" && benefits[1].State==BuffState.Waiting,"Solo and next turn");
            PreviewCapture.Save("BenefitSolo");
            game.Riders.Add(new Rider{Life=10});
            Advance(.75f);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Check(benefits[0].State==BuffState.Inactive && benefits[1].State==BuffState.Inactive,"Squad temporarily suppresses both");
            PreviewCapture.Save("BenefitSquad");
            game.Riders.Clear();
            Play(Card.LoneStand);
            Play(Card.WindRider);
            Play(Card.Dust);
            Play(Card.Dust);
            Advance(.75f);
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(.55f);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Check(benefits[0].Number=="+60" && benefits[2].Number=="2/3","Stacking and progress");
            PreviewCapture.Save("BenefitStack");
            Play(Card.SevenCharges);
            Play(Card.FineSteed);
            Play(Card.Veterans);
            Play(Card.Comeback);
            Play(Card.Harass);
            game.Status.Expose(2);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Check(visibleBenefits==5 && benefits.Count==8 && moreBenefits.width>0,"Overflow after five");
            PreviewCapture.Save("BenefitCrowd");
            game.ChangeMorale(2);
            game.ChangeFormationBonus(1);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Check(visibleBenefits==3,"Leave space for formation and morale");
            PreviewCapture.Save("BenefitCompact");
            Vector2 point=moreBenefits.center;
            HandlePointer(EventType.MouseDown,point);
            HandlePointer(EventType.MouseUp,point);
            PreviewCapture.Check(inspection==Inspection.Benefits,"Expand hidden effects");
            CloseInspection();
            HandlePointer(EventType.MouseDown,benefitHits[0].center);
            Advance(.42f);
            PreviewCapture.Check(inspection==Inspection.Benefits && focusBenefit==0,"Hold a tactic");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("BenefitDetails");
            CloseInspection();
            StartBattle(2);
            Advance(1.2f);
            Play(Card.Fury);
            Play(Card.SnowStep);
            game.Boss.Status.Expose(2);
            game.Status.Weaken(2);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Check(game.TacticCount==0 && benefits.Count==2,"Only current battle effects");
            PreviewCapture.Save("BenefitMixed");
            OpenEnemyDetail(game.Boss);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("BenefitEnemy");
            ReplaceDialog(page:JournalPage.Guide);
            guideTab=GuideTab.Benefits;
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("BenefitGuide");
            benefitPage=1;
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("BenefitGuide2");
            CloseJournal();
            PreviewCapture.Check(!Inspecting && Active,"Guide closes directly to battle");
            foreach(var profession in new[]{StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield}) {
                Begin(profession);
                switch(profession) {
                    case StarterSet.Archer:
                        Play(Card.SustainedDraw); Play(Card.HeavyBow); Play(Card.Precision); break;
                    case StarterSet.Infantry:
                        Play(Card.SwordTraining); Play(Card.SwordUnity); Play(Card.SnowStep); break;
                    default:
                        Play(Card.BloodValor); Play(Card.LivingWall); Play(Card.ShieldSpikes); break;
                }
                yield return new WaitForEndOfFrame();
                PreviewCapture.Check(benefits.Count>=3 && game.TacticCount==2,"Tactics and temporary effects for "+profession);
                PreviewCapture.Save("Benefit"+profession);
            }
            Debug.Log("PASS positive statuses, stacking, activity, overflow, inspection and guide");
        }

        internal IEnumerator CheckStatusIcons()
        {
            var sheet=Resources.Load<Texture2D>("Jieting/StatusAtlas");
            PreviewCapture.Check(sheet && sheet.width==100 && sheet.height==20 && sheet.filterMode==FilterMode.Point,
                "Five unfiltered 20px status icons");
            var bear=game.Boss;
            PreviewCapture.Check(bear.IsBear,"Status example on the bear");
            string before=campaign.ReplayCode;
            bear.Status.Expose(1);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("StatusOne");
            bear.Status.Expose(1);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("StatusTwo");
            bear.Status.Expose(1);
            bear.Status.Weaken(2);
            game.Status.Expose(2);
            game.Status.Weaken(1);
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("StatusBoth");
            bear.Doubt=true;
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("StatusTriple");
            OpenOptions();
            ReplaceDialog(page:JournalPage.Guide);
            PreviewCapture.Check(guideTab==GuideTab.Actions,"Battle guide starts on actions");
            guideTab=GuideTab.Status;
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("StatusGuide");
            CloseJournal();
            PreviewCapture.Check(!Modal && before==campaign.ReplayCode && bear.Doubt &&
                bear.Status.ExposedRounds==3 && bear.Status.WeakenedRounds==2,"Read-only status guide returns to battle");
            var run=new Campaign(8,"SC80",0,StarterSet.Shield);
            if(run.Council) PreviewCapture.Check(run.Decide(2) && run.Continue(),"Rumor route");
            PreviewCapture.Check(run.Enter(0) && run.Fight.Center.SpreadingRumor,"Rumor encounter");
            SetCampaign(run);
            for(int rounds=2;rounds>=0;rounds--) {
                game.EndRound();
                PreviewCapture.Check(game.RumorRoundsLeft==rounds,"Rumor duration");
                yield return new WaitForEndOfFrame();
                PreviewCapture.Save("StatusRumor"+rounds);
            }
            Debug.Log("PASS negative status atlas, counters, guide and rumor expiry");
        }

        internal bool AtShopHome => shopPanel==ShopPanel.Home && shopSelection<0;
        internal bool AtExchangeList => shopPanel==ShopPanel.Exchange && shopSelection<0;

        internal bool ShowingTreasure(Treasure item) => inspection==Inspection.Item && inspectedItem.Equipment==item &&
            game.Treasures[selectedTreasure]==item && !string.IsNullOrEmpty(TreasureRules(item));

        internal void CheckItemHold(Offer entry)
        {
            string before=campaign?.ReplayCode ?? game.ReplayCode;
            BeginHold(entry,Vector2.one);
            Advance(.41f);
            HandlePointer(EventType.MouseUp,Vector2.one);
            PreviewCapture.Check(inspection==Inspection.Item && inspectedItem.Equipment==entry.Equipment &&
                inspectedItem.Consumable==entry.Consumable && !held.HasValue && pressed==default &&
                (campaign?.ReplayCode ?? game.ReplayCode)==before,"Item details survive release without a gameplay action");
            CloseDialog();
        }

        internal void CheckOptionsReturn(string expectedBack=null)
        {
            string before=campaign?.ReplayCode ?? game.ReplayCode;
            string back=expectedBack ?? (game==null?"返回行军图":"返回战场");
            foreach(var page in new[]{JournalPage.Guide,JournalPage.Settings,JournalPage.Scores}) {
                OpenOptions();
                PreviewCapture.Check(journalPage==JournalPage.Options && JournalBack==back,"Options destination");
                ReplaceDialog(page:page);
                PreviewCapture.Check(journalPage==page && JournalBack==back,"Options replaced by "+page);
                if(game!=null) EndTurn();
                CloseJournal();
                PreviewCapture.Check(journalPage==JournalPage.Closed && dialog==GameDialog.None,"Direct return to "+back);
            }
            OpenOptions();
            OpenRestart();
            OpenReplayTools();
            PreviewCapture.Check(!restart && dialog==GameDialog.Replay,"Replay replaces restart");
            CloseDialog();
            PreviewCapture.Check(journalPage==JournalPage.Closed && dialog==GameDialog.None &&
                (campaign?.ReplayCode ?? game.ReplayCode)==before && !Busy,"No previous dialog or gameplay input");
        }

        internal IEnumerator CheckHandValues()
        {
            StartBattle(1824);
            Advance(1);
            game.Hand[0]=game.Hand[1]=Card.Retreat;
            game.Hand[2]=Card.Guard;
            game.Hand[3]=Card.Wind;
            game.Acquire(Treasure.RedHare);
            game.ChangeFormationBonus(-1);
            string code=game.ReplayCode;
            void Inspect(int index,string expected,params (string source,int delta)[] changes) {
                var id=game.Hand[index];
                var point=HandRect(index,HandTop).center;
                HandlePointer(EventType.MouseDown,point);
                Advance(.6f);
                HandlePointer(EventType.MouseUp,point);
                string heading=HandHeading(id,DisplayedCard(id),out string rules);
                PreviewCapture.Check(EnlargedCard==id && heading==expected &&
                    handValues.Count==(changes.Length==0?0:1),"Hold value "+id+" "+heading);
                if(id==Card.Retreat) PreviewCapture.Check(rules=="" && HandEffect(id)==null,"No repeated retreat text");
                if(changes.Length==0) return;
                var value=handValues[0];
                PreviewCapture.Check(value.Changes.Count==changes.Length,"Source count "+id);
                for(int i=0;i<changes.Length;i++)
                    PreviewCapture.Check(value.Changes[i]==changes[i],"Source "+i+" on "+id);
            }
            void Close() {
                var point=DetailCloseButton.center;
                HandlePointer(EventType.MouseDown,point);
                HandlePointer(EventType.MouseUp,point);
                Advance(.3f);
            }
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("HandValues");
            Inspect(0,"距离 <color=#006440>+4</color>",("赤兔马",3));
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("HandRetreat");
            Close();
            Inspect(2,"防御 <color=#AF2419>10</color>",("阵势",-10));
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("HandGuard");
            Close();
            PreviewCapture.Check(game.ReplayCode==code && game.Distance==0,"Inspections never spend a bonus");
            Issue(0);
            Advance(1);
            Inspect(0,"距离 +1");
            PreviewCapture.Check(game.Distance==4 && notice=="后撤 · 距离 +4","Two retreats share one Red Hare, notice matches gain");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("HandRetreatUsed");
            Close();
            StartBattle(1824);
            Advance(1);
            game.Hand[0]=Card.Wind;
            game.Hand[1]=Card.Retreat;
            game.Acquire(Treasure.RedHare);
            Issue(0);
            Advance(1);
            Inspect(0,"距离 <color=#006440>+5</color>",("其疾如风",1),("赤兔马",3));
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("HandRetreatStack");
            Close();
            Debug.Log("PASS hand value sources, stacking, shared use and read-only hold");
        }

        internal void CheckHandLabels()
        {
            HandLabel Read(Card card) => HandText(card,DisplayedCard(card));
            string before=game.ReplayCode;
            int morale=game.Morale,formation=game.FormationBonus;
            game.ChangeMorale(-morale);
            game.ChangeFormationBonus(-formation);
            foreach(Card card in System.Enum.GetValues(typeof(Card))) {
                var text=Read(card);
                string label=text.Main+" · "+text.Keyword+" · "+text.LastLine+" · "+text.FourthLine;
                PreviewCapture.Check(!label.Contains("更强") && !label.Contains("增强") && !label.Contains("强化") &&
                    !label.Contains("增伤") && !label.Contains("可取"),"Show actual bonus on "+card);
                PreviewCapture.Check(!System.Text.RegularExpressions.Regex.IsMatch(label,@"抽(?:到)?(?=\s*[0-9一两二三四五六七八九十])(?![0-9]+张牌)"),
                    "Full draw count on hand card "+card);
                if(label.Contains("冲锋"))
                    PreviewCapture.Check(label.Contains(Battle.ChargeCardLabel),"Explicit charge condition on "+card);
                PreviewCapture.Check(!string.IsNullOrEmpty(text.Main) && !label.Contains("\n") &&
                    !label.Contains("穿甲 · 穿甲"),"Short hand label "+card);
            }
            var rein=Read(Card.ReinIn);
            PreviewCapture.Check(rein.Main==$"防御{game.ReinGuard}点" && rein.Keyword==$"距离 −{game.DistanceCost(Card.ReinIn)}" &&
                Read(Card.RideShoot).Keyword==$"距离 −{game.DistanceCost(Card.RideShoot)}" &&
                Read(Card.RangeGuard).Keyword==DistanceLoss(System.Math.Min(game.Distance,2)),
                "Show live distance changes without a second cost description");
            PreviewCapture.Check(Read(Card.Stockpile).Keyword=="按当前距离估算" &&
                Read(Card.CloudPiercer).Keyword=="弓力伤害翻倍","Separate estimates and damage multipliers from gains");
            foreach(var id in new[]{Card.ReformRanks,Card.ChargeRecruit,Card.SwallowSpear,Card.CheckReins,Card.RestHorse}) {
                var text=Read(id);
                PreviewCapture.Check((text.FourthLine??text.LastLine)==Battle.ChargeCardLabel &&
                    (text.FourthLine==null?text.Keyword:text.LastLine).Contains("本回合"),"Turn and named charge on "+id);
            }
            foreach(var id in new[]{Card.Charge,Card.LightCharge,Card.MassCharge,Card.ThousandRide,Card.SweepCharge,Card.Decapitate}) {
                var text=Read(id);
                PreviewCapture.Check(text.Main.Contains("造成 "+text.Current+" 伤害") && text.Keyword==DistanceLoss(game.ChargeDistanceSpent) &&
                    text.LastLine.Contains("伤害：距离 × ") && HandRules(id,DisplayedCard(id)).Contains(text.LastLine),
                    "Charge shows actual hit, distance spent and formula on "+id);
            }
            foreach(var id in new[]{Card.Counter,Card.TurningShot}) {
                var text=Read(id);
                string condition=id==Card.Counter ? "若本回合增加过距离" : "若本回合减少过距离";
                string bonus="则伤害 +"+3*game.Scale;
                PreviewCapture.Check(text.Keyword==condition && text.LastLine.StartsWith(bonus) &&
                    HandRules(id,DisplayedCard(id)).Contains(bonus),"Numeric bonus in hand and detail for "+id);
            }
            PreviewCapture.Check(Read(Card.DrawBow).Keyword=="弓力 +1" &&
                Read(Card.SwordWave).Keyword=="第3张连击起免费" &&
                Read(Card.DesperateCounter).Main=="防御 20" && Read(Card.DesperateCounter).Keyword=="全挡反击 20" &&
                Read(Card.AwaitOpening).Main=="防御 20" && Read(Card.CoverShot).Main=="防御 20",
                "SC98 hand values before drawing power, moving or playing combos");
            foreach(var id in new[]{Card.Regroup,Card.ReformShields}) {
                var text=Read(id);
                PreviewCapture.Check(text.Main+"\n"+text.Keyword==DisplayedCard(id).Text &&
                    text.LastLine==null,"Keep both actions on "+id);
            }
            var breath=Read(Card.HoldBreath);
            PreviewCapture.Check(breath.Main.StartsWith("弓力 +") && breath.Keyword==Battle.NoAttackCondition &&
                breath.LastLine=="则在回合结束时" && breath.FourthLine=="再获得 2 点弓力" &&
                Read(Card.StandStill).Main==Battle.NoAttackCondition,
                "Show what increases and when the whole turn is checked");
            var comeback=Read(Card.Comeback);
            PreviewCapture.Check(comeback.Main=="距离 +2" && comeback.Keyword==Battle.ChargeCardLabel &&
                comeback.LastLine=="每回合首次减少距离","Distance gain before charge condition and turn limit");
            PreviewCapture.Check(Read(Card.Plunder).Main=="粮草 +2" && Read(Card.WindRider).Main=="抽1张牌" &&
                Read(Card.SwordTraining).Main=="自身" && Read(Card.SwordTraining).Keyword=="剑意 +1" && Read(Card.StringWind).Main=="距离 +1" &&
                Read(Card.HoldGround).Main=="召唤盾兵 1 队","Effects first across professions");
            PreviewCapture.Check(Read(Card.Strike).Main=="伤害 20" && Read(Card.Guard).Main=="防御 20" &&
                Read(Card.SwordGuard).Main=="防御 20" && Read(Card.Sheathe).Main=="防御 10" &&
                Read(Card.Stronghold).Keyword=="敌人全体" && Read(Card.Stronghold).LastLine=="力竭一轮" &&
                Read(Card.PaperStrategy).LastLine=="自身" && Read(Card.PaperStrategy).FourthLine=="破绽一轮",
                "Retain all-enemy and self recipients alongside other effects");
            foreach(var id in new[]{Card.Expose,Card.Weaken,Card.FindGap,Card.Doubt,Card.FeignRetreat,Card.InsightStrike}) {
                var status=Read(id);
                bool mixed=id==Card.FeignRetreat || id==Card.InsightStrike;
                PreviewCapture.Check((mixed?status.Keyword:status.Main)=="指定单个敌人" &&
                    DisplayedCard(id).Text.EndsWith(mixed?status.LastLine:status.Keyword),"Single enemy status in hand "+id);
            }
            PreviewCapture.Check(HandRules(Card.Strike,DisplayedCard(Card.Strike))=="" &&
                HandRules(Card.Guard,DisplayedCard(Card.Guard))=="" &&
                HandRules(Card.InsightStrike,DisplayedCard(Card.InsightStrike)).Contains("破绽") &&
                HandRules(Card.Swallow,DisplayedCard(Card.Swallow)).Contains(Tactic.ExhaustLabel),
                "One live heading, retaining secondary rules and traits");
            CheckAimedHand();
            game.ChangeMorale(1);
            game.ChangeFormationBonus(-1);
            foreach(Card id in System.Enum.GetValues(typeof(Card))) {
                var label=Read(id);
                var heading=HandHeading(id,DisplayedCard(id),out _);
                if(label.Stat!=null && label.Live!=label.Basis)
                    PreviewCapture.Check(heading==label.Main && handValues.Count>0 && handValues[0].Value==label.Live,
                        "Primary source sum on "+id);
                foreach(var value in handValues) {
                    int sum=value.Basis;
                    foreach(var change in value.Changes) sum+=change.delta;
                    PreviewCapture.Check(sum==value.Value && sum!=value.Basis,"Nonempty breakdown on "+id);
                }
            }
            foreach(Card card in new[]{Card.Strike,Card.BowStrike,Card.SwordStrike,Card.ShieldStrike})
                PreviewCapture.Check(Read(card).Current.Contains("#006440"),"Raised attack "+card);
            foreach(Card card in new[]{Card.Guard,Card.BowGuard,Card.SwordGuard,Card.ShieldGuard})
                PreviewCapture.Check(Read(card).Current.Contains("#AF2419"),"Lowered defense "+card);
            game.ChangeMorale(-2);
            game.ChangeFormationBonus(2);
            PreviewCapture.Check(Read(Card.Strike).Current.Contains("#AF2419") && Read(Card.United).Current.Contains("#006440")
                && Read(Card.United).Keyword=="我方" && Read(Card.United).LastLine=="本场战斗阵势 +2","Only modified attack and defense numbers change color");
            game.ChangeMorale(1+morale);
            game.ChangeFormationBonus(formation-1);
            PreviewCapture.Check(game.ReplayCode==before && game.Morale==morale && game.FormationBonus==formation,"Hand preview stays read-only");
            Debug.Log("PASS hand labels, four professions, attack and defense colors");
        }

        void CheckAimedHand()
        {
            // The opening encounter has two scouts. Only one has an exposed status.
            var targets=new System.Collections.Generic.List<Enemy>(game.Enemies).FindAll(e=>game.CanTarget(Card.Strike,e));
            PreviewCapture.Check(targets.Count>=2,"Two available targets for the hand test");
            var first=game.Hand[0];
            var second=game.Hand[1];
            int grain=game.Grain;
            game.Hand[0]=game.Hand[1]=Card.Strike;
            targets[1].Status.Expose(1);
            string Value(int index) => HandCardText(Card.Strike,DisplayedCard(Card.Strike),index).Current;
            var start=HandRect(0,HandTop).center;
            HandlePointer(EventType.MouseDown,start);
            HandlePointer(EventType.MouseDrag,TargetRect(targets[1]).center);
            PreviewCapture.Check(Value(0)==HandLabel.Number(30,20) && Value(1)=="20","Only the aimed copy gains damage");
            HandlePointer(EventType.MouseDrag,TargetRect(targets[0]).center);
            PreviewCapture.Check(Value(0)=="20","Recalculate when switching targets");
            HandlePointer(EventType.MouseDrag,TargetRect(targets[1]).center);
            HandlePointer(EventType.MouseDrag,start);
            PreviewCapture.Check(Value(0)=="20","Leaving a target restores the untargeted value");
            HandlePointer(EventType.MouseUp,start);
            PreviewCapture.Check(game.Grain==grain && !Targeting,"Cancelling aim costs nothing");
            targets[1].Status.EndRound();
            game.Hand[0]=first;
            game.Hand[1]=second;
        }

        internal void CheckHandCardReturn()
        {
            var point=HandRect(0,HandTop).center;
            HandlePointer(EventType.MouseDown,point);
            Advance(.5f);
            HandlePointer(EventType.MouseUp,point);
            PreviewCapture.Check(EnlargedCard==game.Hand[0],"Long press opens hand card directly");
            CloseDialog();
            PreviewCapture.Check(Active && !EnlargedCard.HasValue,"One close returns to battle");
        }

        internal int PreviewRetriesUsed => retriesUsed;

        internal void PreviewFirstMarch()
        {
            PreviewCapture.Check(PreviewClock && campaign.Row==0 && campaign.Changping,"First march briefing");
            guide=Guide.FirstMarch|Guide.Welcomed;
        }

        internal void PreviewLiveDefeat()
        {
            PreviewCapture.Check(PreviewClock && game.State==Phase.Overrun && !Replaying,"Preview defeat");
            playbackRun=false;
        }

        internal void PreviewRetryMoves(string opening,string result,bool archived)
        {
            PreviewCapture.Check(PreviewClock && InReview==archived && playbackRun==archived && currentRun==null,"Retry mode");
            RunAction.TryRead(opening,out _,out var before);
            PreviewCapture.Check(RunAction.TryRead(result,out _,out var actions),"Retry solution");
            for(int i=before.Length;i<actions.Length;i++) {
                var a=actions[i];
                if(a.Kind=='P') PlayCard(a.Index,a.Pick<0?null:game.Enemies[a.Pick]);
                else if(a.Kind=='E') EndTurn();
                for(int t=0;t<500 && (Busy || CardsInFlight);t++) Advance(.25f);
            }
            PreviewCapture.Check(campaign.ReplayCode==result && playbackRun==archived && InReview==archived,"Retry outcome");
        }

        internal IEnumerator CheckPlayerName()
        {
            PreviewClock=true;
            journal=new Journal();
            OpenMenu();
            PreviewCapture.Check(PlayerName=="小将军" && Dialogue("{玩家}，撤退吧")=="小将军，撤退吧","Default name");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("NameMenu");
            ReplaceDialog(page:JournalPage.Settings);
            // Escapes keep these test names out of the font subset built from source.
            const string rare="\u9f98\u9c7b\u9ea4\u9750";
            const string outsideBmp="\U00020bb7\u7530\u4e00\u90ce";
            PreviewCapture.Check(nameDraft==PlayerName && !ValidName("   ") && !ValidName("一二三四五") &&
                !ValidName("a\nb") && ValidName(rare) && ValidName(outsideBmp) &&
                LimitName(outsideBmp+"x")==outsideBmp && ValidName("e\u0301abc"),"Name input and length");
            nameDraft=rare;
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("NameEdit");
            journal.playerName=nameDraft;
            journal=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(journal));
            PreviewCapture.Check(Dialogue("{玩家}，撤退吧")==rare+"，撤退吧" &&
                Dialogue(ChronicleText.Chapters[8].Ends[0].Story).StartsWith("李白：“"+rare+"，你先走吧。") &&
                Dialogue(ChronicleText.Chapters[5].Ends[2].Story).StartsWith("刘备：“子龙，") &&
                Dialogue("关将军")=="关将军","Journal name and intended addressee");
            CloseJournal();
            journal.playerName=outsideBmp;
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("NameUnicode");
            journal.playerName=rare;
        }

        internal void PreviewAllProfessions()
        {
            if(PreviewClock) journal=new Journal{sharedProfessionProgress=true,professionActs=ShieldUnlockActs};
        }

        internal void ShowChapterDraft()
        {
            summitDismissed=tumuDismissed=riverDismissed=true;
        }

        internal void CheckSevenChargesJournal(string oldWin)
        {
            var prior=new Journal{checkedNorthernRecords=true,checkedTianRecords=true,tianUnlocks=1};
            prior.runs.Add(new LocalRun{seed=9,clearedActs=1,replayCode="SC78-9-W64Q1X"});
            prior.runs.Add(new LocalRun{seed=campaign.Seed,clearedActs=1,replayCode=oldWin});
            prior.RestoreBossRewards();
            prior.runs.Clear();
            var saved=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(prior));
            saved.RestoreBossRewards();
            PreviewCapture.Check(saved.checkedSevenCharges && saved.tianUnlocks==(1|Campaign.TianBit(Card.SevenCharges)),
                "Previously migrated journal retains seven charges after rollover");
            PreviewCapture.Check(PreviewClock && playbackRun && YilingStory,"Preview leaves live progress alone");
            yilingDismissed=true;
        }

        internal void CheckMemorialJournal(string victory,string recall)
        {
            var old=new Journal();
            var row=new LocalRun { seed=7, act=3, won=true, clearedActs=3, replayCode=recall };
            old.runs.Add(row);
            var recalled=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(old));
            recalled.RestoreBossRewards();
            PreviewCapture.Check(!recalled.northernVictory,"Recall cannot unlock the memorial");
            row.replayCode=victory;
            old.RestoreBossRewards();
            old.runs.Clear();
            var restored=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(old));
            restored.RestoreBossRewards();
            PreviewCapture.Check(restored.northernVictory,"Victory survives journal rollover");
            var prior=new Journal{checkedNorthernRecords=true};
            prior.runs.Add(new LocalRun{seed=83,archer=true,clearedActs=1,
                replayCode=Resources.Load<TextAsset>("Jieting/StoryMountedArchery").text.Trim()});
            prior.runs.Add(new LocalRun{seed=9,clearedActs=1,replayCode="SC74-9-W63Q1X"});
            prior.RestoreBossRewards();
            prior.runs.Clear();
            var migrated=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(prior));
            PreviewCapture.Check(migrated.checkedTianRecords && migrated.checkedChapterCards &&
                migrated.tianUnlocks==(Campaign.TianBit(Card.MountedArchery)|Campaign.TianBit(Card.MasterArcher)),
                "Only verified boss victories survive migration and rollover");
            Debug.Log("PASS memorial journal, recall, old victory and permanent unlock");
        }

        internal IEnumerator CheckProfessions()
        {
            PreviewClock=true;
            var progress=new Journal();
            var rider=new LocalRun();
            progress.runs.Add(rider);
            progress.CreditCards(rider,1);
            progress=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(progress));
            progress.CreditCards(progress.runs[0],1);
            progress.CreditCards(new LocalRun{archer=true},2);
            PreviewCapture.Check(progress.Wins(StarterSet.Cavalry)==1 && progress.Wins(StarterSet.Archer)==2 &&
                progress.Wins(StarterSet.Infantry)==0,"Boss wins survive resume and stay separate by profession");
            journal=JsonUtility.FromJson<Journal>("{\"runs\":[]}");
            journal.RestoreProfessionProgress();
            ChooseProfession(123);
            PreviewCapture.Check(profession==StarterSet.Cavalry && !journal.Unlocked(StarterSet.Archer) &&
                !journal.Unlocked(StarterSet.Infantry) && !journal.Unlocked(StarterSet.Shield),"Fresh selection");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("ProfessionStart");
            profession=StarterSet.Archer;
            ConfirmProfession();
            PreviewCapture.Check(journalPage==JournalPage.Profession,"Locked confirmation rejected");
            var last=new LocalRun{act=1,chapter="长平之战"};
            journal.runs.Add(last);
            journal.Credit(last,1);
            journal.Credit(last,1);
            journal=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(journal));
            journal.RestoreProfessionProgress();
            journal.Credit(journal.runs[0],1);
            PreviewCapture.Check(journal.professionActs==1 && journal.Unlocked(profession) &&
                !journal.Unlocked(StarterSet.Infantry),"First act persists, resume cannot double-credit");
            yield return new WaitForEndOfFrame();
            PreviewCapture.Save("ProfessionArcher");
            ConfirmProfession();
            PreviewCapture.Check(campaign.Archer && campaign.Seed==123,"Unlocked archer can deploy");
            for(int i=2;i<=8;i++) {
                journal.Credit(new LocalRun{act=2,archer=i%2==0},1);
                PreviewCapture.Check(journal.Unlocked(StarterSet.Infantry)==(i>=4) &&
                    journal.Unlocked(StarterSet.Shield)==(i>=8),"Shared unlock boundary "+i);
                if(i==4 || i==8) {
                    ChooseProfession(123);
                    profession=i==4 ? StarterSet.Infantry : StarterSet.Shield;
                    yield return new WaitForEndOfFrame();
                    PreviewCapture.Save(i==4?"ProfessionSword":"ProfessionShield");
                    ConfirmProfession();
                    PreviewCapture.Check(campaign.Profession==profession,"New class can deploy");
                }
            }
            var fast=new Journal{sharedProfessionProgress=true};
            var first=new LocalRun{act=2};
            fast.Credit(first,2);
            PreviewCapture.Check(!fast.Unlocked(StarterSet.Infantry),"Second reward is not yet act three");
            first.act=3;
            fast.Credit(first,2);
            PreviewCapture.Check(fast.Unlocked(StarterSet.Infantry) && !fast.Unlocked(StarterSet.Shield),"Enter act three");
            first.won=true;
            fast.Credit(first,3);
            PreviewCapture.Check(fast.professionActs==3 && fast.Unlocked(StarterSet.Shield),"One cavalry victory unlocks all");
            var prior=new Journal{professionProgress=new[]{3,0,0}};
            prior.runs.Add(new LocalRun{act=2,clearedActs=1});
            prior.RestoreProfessionProgress();
            prior.RestoreProfessionProgress();
            PreviewCapture.Check(prior.professionActs==3 && !prior.Unlocked(StarterSet.Infantry),"Old rows overlap permanent progress");
            prior.Credit(new LocalRun{archer=true,act=2},1);
            PreviewCapture.Check(prior.Unlocked(StarterSet.Infantry),"Continue migrated progress");
            var retired=new Journal{professionProgress=new[]{10,0,0}};
            retired.RestoreProfessionProgress();
            PreviewCapture.Check(retired.Unlocked(StarterSet.Shield),"Old progress retained without recent rows");
            var legacy=new Journal();
            legacy.runs.Add(new LocalRun{archer=true,act=3,step=15});
            legacy.RestoreProfessionProgress();
            legacy.RestoreProfessionProgress();
            PreviewCapture.Check(legacy.Unlocked(StarterSet.Infantry) && !legacy.Unlocked(StarterSet.Shield) &&
                legacy.professionActs==2,"Legacy incomplete third act");
            Debug.Log("PASS profession locks, 1/4/8 acts, third act, victory, resume and old saves");
        }
    }
}
