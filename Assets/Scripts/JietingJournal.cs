using UnityEngine;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Shachang
{
    public sealed partial class Jieting
    {
        enum JournalPage { Closed, Guide, Settings, Scores, Memories, Custom, Achievements, Profession }
        JournalPage journalPage;
        const int MaxRuns=30;
        const int UnlockActs=10;
        [System.Serializable]
        sealed class LocalRun
        {
            public int seed, act, step, earned, clearedActs;
            public int finalRound;
            public long finalDamage;
            public string chapter, replayCode;
            public bool won, infantry, shield, archer;
            public StarterSet Profession => archer ? StarterSet.Archer : shield ? StarterSet.Shield :
                infantry ? StarterSet.Infantry : StarterSet.Cavalry;
            public int Progress => won ? 1000 : act*100+step;
        }

        [System.Serializable]
        sealed class Journal
        {
            public bool hideAim, hideShake, hideMagnifier, introduced;
            // Old journals default to false, including players with no recorded wins.
            public bool tutorialBattlePending;
            public string lastDefeat;
            public int speed, bestAct, bestMerit;
            public bool cleared, sealedSummit, knightErrant;
            public bool northernVictory, checkedNorthernRecords;
            public int tianUnlocks;
            public bool checkedTianRecords;
            public TumuHonor tumuHonors;
            public int passHonors;
            public int yilingHonors;
            public int bitiOrders;
            public int shopUnlocks;
            // One permanent counter per link in ProfessionOrder, independent of the last 30 runs.
            public int[] professionProgress;
            public bool Unlocked(StarterSet choice)
            {
                int index=System.Array.IndexOf(ProfessionOrder,choice);
                for(int i=0;i<index;i++)
                    if(professionProgress[i]<UnlockActs) return false;
                return index>=0;
            }

            public void Credit(LocalRun run,int clearedActs)
            {
                int index=System.Array.IndexOf(ProfessionOrder,run.Profession);
                if(index>=0 && index<professionProgress.Length) {
                    int added=Mathf.Max(0,clearedActs-run.clearedActs);
                    professionProgress[index]=run.won ? UnlockActs : Mathf.Min(UnlockActs,professionProgress[index]+added);
                }
                run.clearedActs=clearedActs;
            }

            public void RestoreProfessionProgress()
            {
                if(professionProgress!=null && professionProgress.Length==ProfessionOrder.Length-1) return;
                professionProgress=new int[ProfessionOrder.Length-1];
                foreach(var run in runs) {
                    // Old records store the current act. Step 15 alone does not prove a boss win.
                    int passed=Mathf.Clamp(run.act-1,0,Campaign.Acts-1);
                    if(!run.won && run.step==RouteMap.Steps &&
                       RunAction.TryRead(run.replayCode,out _,out _,out _,out _,out var restored) &&
                       restored!=null && restored.Profession==run.Profession && restored.Act==run.act)
                        passed=restored.ClearedActs;
                    Credit(run,run.won?Campaign.Acts:passed);
                }
            }
            public void RestoreBossRewards()
            {
                bool restoreNorthern=!checkedNorthernRecords && !northernVictory;
                bool restoreTian=!checkedTianRecords;
                if(!restoreNorthern && !restoreTian) return;
                checkedNorthernRecords=true;
                checkedTianRecords=true;
                // Credit verified outcomes only. Possession and replay header flags prove no victories.
                foreach(var row in runs) {
                    if(row.clearedActs==0 && !row.won) continue;
                    if(RunAction.TryRead(row.replayCode,out int seed,out _,out _,out _,out var restored) &&
                       restored!=null && seed==row.seed && restored.Profession==row.Profession) {
                        if(restoreNorthern) northernVictory|=restored.NorthernVictory;
                        if(restoreTian) tianUnlocks|=restored.EarnedTian;
                    }
                }
            }
            public bool EarnTumu(Campaign run)
            {
                int next=TumuLoot.Merge(shopUnlocks,run.TumuRewards);
                var honors=tumuHonors|run.Honors;
                if(honors==tumuHonors && next==shopUnlocks) return false;
                tumuHonors=honors;
                shopUnlocks=next;
                return true;
            }

            public void Remember(LocalRun run)
            {
                bestAct=Mathf.Max(bestAct,run.act);
                bestMerit=Mathf.Max(bestMerit,run.earned);
                cleared|=run.won;
            }
            public List<LocalRun> runs=new List<LocalRun>();
        }
        Journal journal=new Journal{professionProgress=new int[ProfessionOrder.Length-1],checkedNorthernRecords=true,checkedTianRecords=true};
        LocalRun currentRun;
        bool noStorage, playbackRun;
        enum Board { Progress, Merit, Damage }
        Board board;
        int guideIndex;
        Texture2D guideImage => PixelSheet("QGuide");

        static readonly string[] guideText={
            "战国至明朝，七场战役中抽取三场\n重回军令下达前，决定这一战如何打。",
            "调遣骑兵，分配粮草。\n先后撤拉开距离，再冲锋直击敌军。",
            "长平之战  ·  赵军守将\n坚守营寨，击败他可选「坚壁清野」。",
            "襄樊之战  ·  水淹七军\n连胜徐晃、吕蒙，获得关羽的战役牌。",
            "长平之战  ·  临阵换将\n采纳范雎的离间计，赵括将替代廉颇。",
            "街亭  ·  中军议事\n支持任用马谡可获羽扇，但只能守山。",
            "宜安之战  ·  桓齮与李牧\n桓齮生还可获黑鸦哨，危急时黑骑来援。",
            "漠北之战  ·  霍去病\n赶在骠骑离场前击败左贤王，封狼居胥。",
            "潼关之战  ·  哥舒翰与崔乾祐\n据险守关，或出关破伏、架桥撤军。",
            "碧蹄馆之战  ·  李如松与小早川隆景\n两翼铁炮轮射，三轮内击破金甲武士救李有声。"
        };
        static readonly string[] speeds={"1 倍","1.5 倍","2 倍"};

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int ShachangSaveJournal(string json);
        [DllImport("__Internal")] static extern int ShachangReadJournal([Out] byte[] data,int size);
#endif
        void ReadJournal()
        {
            try {
#if UNITY_WEBGL && !UNITY_EDITOR
                // ASCII replay codes plus the original allowance for scores and settings.
                var buffer=new byte[16384+(MaxRuns+1)*RunAction.MaxCodeLength];
                int n=ShachangReadJournal(buffer,buffer.Length);
                string json=System.Text.Encoding.UTF8.GetString(buffer,0,n);
#else
                string json=PlayerPrefs.GetString("shachang.journal.v1","");
#endif
                if(string.IsNullOrEmpty(json)) return;
                var saved=JsonUtility.FromJson<Journal>(json);
                if(saved==null || saved.runs==null || saved.runs.Count>MaxRuns) return;
                saved.runs.RemoveAll(r=>r==null || string.IsNullOrEmpty(r.chapter));
                saved.speed=Mathf.Clamp(saved.speed,0,2);
                foreach(var run in saved.runs) saved.Remember(run);
                saved.RestoreProfessionProgress();
                saved.tianUnlocks&=Campaign.TianMask;
                saved.RestoreBossRewards();
                if(!TumuLoot.Valid(saved.shopUnlocks)) saved.shopUnlocks=0;
                journal=saved;
            } catch(System.Exception) { noStorage=true; }
        }

        void SaveJournal()
        {
            try {
                string json=JsonUtility.ToJson(journal);
#if UNITY_WEBGL && !UNITY_EDITOR
                noStorage=ShachangSaveJournal(json)==0;
#else
                PlayerPrefs.SetString("shachang.journal.v1",json);
                PlayerPrefs.Save();
                noStorage=false;
#endif
            } catch(System.Exception) { noStorage=true; }
        }

        // One row per run. A replay or a catalog visit must never grant a score.
        Battle recordedDefeat;
        void RecordProgress(bool leaving=false)
        {
            if(PreviewClock || playbackRun || Replaying || campaign==null) return;
            if(game?.State==Phase.Overrun && !game.FinalBoss && recordedDefeat!=game) {
                recordedDefeat=game;
                string loss=campaign.ReplayCode;
                if(loss.Length<=RunAction.MaxCodeLength) {
                    journal.lastDefeat=BattleReview.Pack(loss);
                    SaveJournal();
                }
            }
            int newCards=campaign.EarnedTian&~journal.tianUnlocks;
            if(newCards!=0) {
                journal.tianUnlocks|=newCards;
                SaveJournal();
                Notify("后续轮回已解锁 · "+Campaign.TianNames(newCards));
            }
            if(campaign.NorthernVictory && !journal.northernVictory) {
                journal.northernVictory=true;
                SaveJournal();
                Notify("后续轮回已解锁 · 家祭无忘告乃翁");
            }
            if(!journal.knightErrant && campaign.KnightErrant) {
                journal.knightErrant=true;
                SaveJournal();
                Notify("达成隐藏成就 · 侠客行");
            }
            if(campaign.Fight?.LiSaved==true && campaign.Fight.State==Phase.Held) {
                int bit=1<<((int)campaign.Advance-1);
                if((journal.bitiOrders&bit)==0) {
                    journal.bitiOrders|=bit;
                    SaveJournal();
                }
            }
            if(campaign.Fight?.Tongguan==true && campaign.Fight.State==Phase.Held) {
                int bit=1<<PassResult(campaign.Fight);
                if((journal.passHonors&bit)==0) {
                    journal.passHonors|=bit;
                    SaveJournal();
                }
            }
            if(campaign.YilingEnding!=null && campaign.RescueCount==6) {
                int earned=campaign.YilingEnding=="六旗破吴"?3:1;
                if((journal.yilingHonors&earned)!=earned) {
                    journal.yilingHonors|=earned;
                    SaveJournal();
                    Notify("达成成就 · "+campaign.YilingEnding);
                }
            }
            if(campaign.Honors!=TumuHonor.None && journal.EarnTumu(campaign)) SaveJournal();
            if(campaign.Fight?.SealedSummit==true && !journal.sealedSummit) {
                journal.sealedSummit=true;
                SaveJournal();
            }
            if(currentRun==null) {
                if(campaign.ClearedActs==0 && campaign.TotalEarned==0) return;
                currentRun=new LocalRun{seed=campaign.Seed,infantry=campaign.Infantry,shield=campaign.Shield,archer=campaign.Archer};
                journal.runs.Insert(0,currentRun);
                if(journal.runs.Count>MaxRuns) journal.runs.RemoveAt(MaxRuns);
            }
            if(!leaving && currentRun.act==campaign.Act && currentRun.step==campaign.Step &&
               currentRun.earned==campaign.TotalEarned && currentRun.won==campaign.Complete &&
               currentRun.clearedActs==campaign.ClearedActs && (!FinalEnded || currentRun.finalRound>0)) return;
            if(FinalEnded) { currentRun.finalRound=game.Round; currentRun.finalDamage=game.FinalDamage; }
            currentRun.act=campaign.Act;
            currentRun.step=campaign.Step;
            currentRun.chapter=campaign.ActName;
            currentRun.earned=campaign.TotalEarned;
            currentRun.won=campaign.Complete;
            journal.Credit(currentRun,campaign.ClearedActs);
            var transcript=campaign.ReplayCode;
            currentRun.replayCode=transcript.Length<=RunAction.MaxCodeLength ? transcript : null;
            journal.Remember(currentRun);
            SaveJournal();
        }

        internal bool CheckTumuJournal()
        {
            // Exercise the same serializer as both platforms without touching a real profile.
            var scratch=JsonUtility.FromJson<Journal>("{\"cleared\":true}");
            if(scratch.shopUnlocks!=0 || !scratch.EarnTumu(campaign)) return false;
            var restored=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(scratch));
            return restored.cleared && restored.shopUnlocks==15 && restored.tumuHonors==(TumuHonor)63 &&
                !restored.EarnTumu(campaign);
        }

        internal void PreviewTumuHonors(bool open)
        {
            if(!PreviewClock) return;
            honorPage=open?1:0;
            journalPage=open?JournalPage.Achievements:JournalPage.Closed;
        }

        void JournalMenu()
        {
            if(journalPage==JournalPage.Closed && campaign!=null && campaign.OnMap && !restart && !Replaying) {
                if(Button(200,-72,82,60,"图鉴")) { journalPage=JournalPage.Guide; TurnPage(0); }
                if(Button(288,-72,82,60,"设置")) journalPage=JournalPage.Settings;
                if(Button(376,-72,82,60,"排行")) journalPage=JournalPage.Scores;
            }
        }

        void DrawJournal()
        {
            Box(0,0,Width,height,Ink);
            if(journalPage==JournalPage.Guide) { DrawGuide(); return; }
            GUI.DrawTexture(new Rect(0,0,Width,height),mapArt);
            Box(0,0,Width,height,new Color(.03f,.06f,.1f,.76f));
            float y=(height-1190)/2;
            DialogFrame(new Rect(10,y,700,1190));
            switch(journalPage) {
                case JournalPage.Settings: SettingsPanel(y); break;
                case JournalPage.Scores: ScoresPanel(y); break;
                case JournalPage.Memories: MemoriesPanel(y); break;
                case JournalPage.Profession: ProfessionPanel(y); break;
                case JournalPage.Custom: CustomPanel(y); break;
                case JournalPage.Achievements: AchievementsPanel(y); break;
            }
        }

        void TurnPage(int delta)
        {
            guideIndex=(guideIndex+delta+guideText.Length)%guideText.Length;
        }
        void CloseJournal()
        {
            journalPage=JournalPage.Closed;
            PixelSheets.Release("QGuide");
            pressed=default;
        }
        bool DialogButton(float x,float y,float w,float h,Symbol icon,string label,bool strong=false,bool enabled=true)
        {
            var r=new Rect(x,y,w,h);
            bool hover=enabled && r.Contains(Event.current.mousePosition);
            Color face=strong ? (hover?Hex(0xcd573b):Red) : (hover?Rule:Panel);
            ButtonFace(r,face,strong,enabled);
            int size=strong?30:h<73?24:26;
            float side=strong?46:38;
            style.font=body;
            style.fontSize=size;
            style.fontStyle=strong?FontStyle.Bold:FontStyle.Normal;
            float labelWidth=style.CalcSize(new GUIContent(label)).x;
            float left=x+(w-labelWidth-side-12)/2;
            float mid=y+h/2-(hover && pressed==r ? 0 : 2);
            Icon(icon,left+side/2,mid,side);
            Text(left+side+8,mid-h/2,labelWidth+8,h,label,size,strong?Color.white:Paper,true,strong);
            return enabled && Click(r);
        }

        void DrawGuide()
        {
            Box(0,0,720,74,Panel);
            Icon(Symbol.Book,48,37,47);
            Text(88,0,205,74,"战役图鉴",31,Gold,false,true);
            Text(290,0,200,74,guideIndex<2?"沙场卷":"人物卷",26,Paper,true);
            Text(550,0,146,74,$"第 {guideIndex+1} / {guideText.Length} 页",23,Jade,true);
            float space=height-300;
            if(guideIndex==guideText.Length-1) {
                float y=88+(space-460)/2;
                Box(0,y-3,720,466,Gold);
                BitiScene(y,460);
            } else if(guideIndex==8) {
                float y=88+(space-460)/2;
                Box(0,y-3,720,466,Gold);
                TongguanScene(y,460);
            } else if(guideIndex==7) {
                float y=88+(space-670)/2;
                Box(22,y-3,676,676,Gold);
                GUI.DrawTexture(new Rect(25,y,670,670),mobeiStory);
            } else if(guideIndex==6) {
                float y=88+(space-446)/2;
                Box(22,y-3,676,452,Gold);
                GUI.DrawTexture(new Rect(25,y,670,446),yianStory);
            } else if(guideImage) {
                float w=Mathf.Min(670,space*guideImage.width*2/(guideImage.height*3));
                float h=w*guideImage.height*3/(guideImage.width*2);
                float x=(720-w)/2, top=88+(space-h)/2;
                Box(x-3,top-3,w+6,h+6,Gold);
                GUI.DrawTextureWithTexCoords(new Rect(x,top,w,h),guideImage,CellUV(guideIndex,3,2,.012f));
            }
            float line=height-205;
            Paragraph(20,line,680,86,guideText[guideIndex],26,Paper);
            if(Button(24,height-100,160,75,"上一页")) TurnPage(-1);
            if(DialogButton(198,height-100,324,78,Symbol.Back,"返回行军图",true)) CloseJournal();
            if(Button(536,height-100,160,75,"下一页")) TurnPage(1);
        }

        void OptionLine(float y,Symbol icon,string label,string detail,ref bool off)
        {
            Icon(icon,89,y+68,62);
            Text(152,y+12,340,60,label,30,Paper,false,true);
            Text(152,y+68,361,46,detail,22,Grey);
            Box(516,y+36,135,66,off?Rule:Hex(0x246d61));
            Text(516,y+36,135,66,off?"关闭":"开启",27,off?Paper:Color.white,true,true);
            Box(48,y+136,624,2,Rule);
            if(Click(new Rect(48,y,624,134))) { off=!off; SaveJournal(); }
        }
        void SettingsPanel(float y)
        {
            SimpleHeading(y,noStorage?"仅本次生效":"本机偏好","游戏设置");
            OptionLine(y+210,Symbol.Deck,"长按放大手牌","按住手牌查看完整效果",ref journal.hideMagnifier);
            OptionLine(y+348,Symbol.Flag,"瞄准轨迹","拖牌时显示目标引导线",ref journal.hideAim);
            OptionLine(y+486,Symbol.Horse,"血条震动","受击时轻微晃动血条",ref journal.hideShake);
            Icon(Symbol.Skip,89,y+701,56);
            Text(152,y+669,384,65,"战斗速度",30,Paper,false,true);
            for(int i=0;i<3;i++) {
                float x=48+i*212;
                if(i==journal.speed) {
                    Box(x,y+772,200,75,Gold);
                    Text(x,y+772,200,75,speeds[i],27,Ink,true,true);
                } else if(Button(x,y+772,200,75,speeds[i])) { journal.speed=i; SaveJournal(); }
            }
            Paragraph(36,y+864,648,96,"调整动画速度不改变回合顺序和伤害。",24,Jade);
            Box(48,y+977,624,2,Rule);
            if(DialogButton(48,y+1033,244,90,Symbol.Retry,"恢复默认")) {
                journal.hideAim=journal.hideMagnifier=journal.hideShake=false;
                journal.speed=0;
                SaveJournal();
            }
            if(DialogButton(310,y+1033,362,90,Symbol.Back,JournalBack,true)) CloseJournal();
        }

        internal void PreviewFinalBoard()
        {
            if(!PreviewClock) return;
            journal=new Journal();
            journal.runs.Add(new LocalRun { seed=80,chapter="史外",won=true,finalRound=9,finalDamage=28760 });
            journal.runs.Add(new LocalRun { seed=92,chapter="史外",won=true,finalRound=7,finalDamage=3100000000L,shield=true });
            journal.runs.Add(new LocalRun { seed=1,chapter="史外",won=true });
            journal=JsonUtility.FromJson<Journal>(JsonUtility.ToJson(journal));
            PreviewCapture.Check(journal.runs[1].finalDamage==3100000000L,"Long score persistence");
            board=Board.Damage;
            journalPage=JournalPage.Scores;
        }

        void ScoresPanel(float y)
        {
            SimpleHeading(y,noStorage?"本次战绩":"本机战绩","排行榜");
            DrawProfile(342,y+28);
            if(Button(42,y+215,188,72,"闯关榜",board==Board.Progress)) board=Board.Progress;
            if(Button(240,y+215,188,72,"军功榜",board==Board.Merit)) board=Board.Merit;
            if(Button(438,y+215,240,72,"终战伤害榜",board==Board.Damage)) board=Board.Damage;
            bool meritFirst=board==Board.Merit, damage=board==Board.Damage;
            Box(38,y+311,644,62,Panel);
            Text(40,y+311,100,62,"名次",23,Grey,true);
            Text(143,y+311,197,62,damage?"职业":"战役",23,Grey,true);
            Text(350,y+311,152,62,"进度",23,Grey,true);
            Text(508,y+311,168,62,damage?"累计伤害":"累计军功",23,Grey,true);
            var list=new List<LocalRun>(journal.runs);
            if(damage) list.RemoveAll(r=>r.finalRound==0);
            list.Sort((a,b)=>{
                if(damage) return b.finalDamage.CompareTo(a.finalDamage);
                int progress=b.Progress.CompareTo(a.Progress), merit=b.earned.CompareTo(a.earned);
                return meritFirst ? (merit!=0?merit:progress) : (progress!=0?progress:merit);
            });
            if(list.Count==0) {
                Icon(Symbol.Flag,360,y+556,118);
                Paragraph(34,y+642,652,117,damage?"通过三关，完成终战后记录累计伤害。":"赢得首场遭遇战后，\n你的闯关进度与军功将在这里记录。",26,Paper);
            }
            int rank=0;
            for(int i=0;i<Mathf.Min(6,list.Count);i++) {
                var run=list[i]; float row=y+376+i*87;
                if(run==currentRun) Box(38,row,644,85,Hex(0x203943));
                if(!damage || i==0 || list[i-1].finalDamage!=run.finalDamage) rank=i+1;
                Text(38,row,102,86,rank.ToString(),32,rank<=3?Gold:Paper,true,true);
                string title=damage ? ProfessionNames[System.Array.IndexOf(ProfessionOrder,run.Profession)] : run.chapter;
                Text(130,row+2,226,45,title,26,Paper,true,true);
                Text(119,row+42,248,38,run==currentRun?"本局":"种子 "+run.seed,19,run==currentRun?Jade:Grey,true);
                if(damage) {
                    Text(350,row,152,86,$"第 {run.finalRound} 轮",23,Jade,true);
                    string total=run.finalDamage.ToString("N0");
                    Text(503,row,176,86,total,FitLabel(total,174,27,true),Gold,true,true);
                    continue;
                }
                Text(350,row,152,86,run.won?"已通关":$"{run.act}关{run.step}步",24,Jade,true);
                Coin(536,row+22,40);
                Text(585,row,101,86,run.earned.ToString(),28,Gold,false,true);
                Box(38,row+85,644,2,Rule);
            }
            Paragraph(30,y+906,660,112,damage?"按终战累计伤害排名，同分并列。\n显示最近 30 局中的前 6 名。":meritFirst?"按单局累计军功排序，兑换不扣排名分数。\n显示最近 30 局中的前 6 名。":"先比较闯关进度，进度相同时比较军功。\n显示最近 30 局中的前 6 名。",24,Jade);
            if(DialogButton(152,y+1033,416,90,Symbol.Back,JournalBack,true)) CloseJournal();
        }
    }
}
