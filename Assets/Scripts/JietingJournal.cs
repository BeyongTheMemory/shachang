using UnityEngine;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Shachang
{
    public sealed partial class Jieting
    {
        enum JournalPage { Closed, Guide, Settings, Scores, History, Custom, Achievements, Profession, Options, Chronicle }
        JournalPage journalPage;
        const int MaxRuns=30;
        const int CheckpointLimit=8*RunAction.MaxCodeLength;
        const int SwordUnlockActs=4, ShieldUnlockActs=8;
        [System.Serializable]
        sealed class LocalRun
        {
            public int seed, act, step, earned, clearedActs, bossWins;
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
            public Chronicle book=new Chronicle{version=1};
            public int resumeNumber;
            public bool hideAim, hideShake, hideMagnifier, introduced;
            public string playerName;
            public string lastDefeat;
            public int lastDefeatRetries;
            // A live campaign owns the newest score row only after its first reward.
            public string resumeCode, resumeChapter;
            public int resumeGuide;
            public int resumeStep, resumeRetries;
            public bool resumeHasRow, resumeStoryRead;
            public int speed, bestAct, bestMerit;
            public bool cleared, sealedSummit, knightErrant;
            public bool northernVictory, checkedNorthernRecords;
            public int tianUnlocks;
            public bool checkedTianRecords, checkedSevenCharges, checkedChapterCards;
            public TumuHonor tumuHonors;
            public int passHonors;
            public int yilingHonors;
            public int bitiOrders;
            public int shopUnlocks;
            // Only old saves have per-class counters. They overlap with the retained score rows.
            public int[] professionProgress;
            public bool sharedProfessionProgress;
            public int professionActs;
            // Stored in the stable cavalry, archer, sword, shield order.
            public int[] cardWins;
            public int Wins(StarterSet role) => cardWins?.Length==ProfessionOrder.Length ?
                cardWins[System.Array.IndexOf(ProfessionOrder,role)] : 0;

            public void CreditCards(LocalRun row,int wins)
            {
                if(wins<=row.bossWins) return;
                if(cardWins?.Length!=ProfessionOrder.Length) cardWins=new int[ProfessionOrder.Length];
                int i=System.Array.IndexOf(ProfessionOrder,row.Profession);
                cardWins[i]=Mathf.Min(CardGroup.Limit,cardWins[i]+wins-row.bossWins);
                row.bossWins=wins;
            }

            public bool Unlocked(StarterSet choice)
            {
                switch(choice) {
                    case StarterSet.Cavalry: return true;
                    case StarterSet.Archer: return cleared || bestAct>=2 || professionActs>=1;
                    case StarterSet.Infantry: return cleared || bestAct>=3 || professionActs>=SwordUnlockActs;
                    case StarterSet.Shield: return cleared || professionActs>=ShieldUnlockActs;
                    default: return false;
                }
            }

            public void Credit(LocalRun run,int clearedActs)
            {
                Remember(run);
                int added=Mathf.Max(0,clearedActs-run.clearedActs);
                professionActs=Mathf.Min(ShieldUnlockActs,professionActs+added);
                run.clearedActs+=added;
            }

            public void RestoreProfessionProgress()
            {
                foreach(var run in runs) Remember(run);
                if(sharedProfessionProgress) return;
                int oldTotal=0, recentTotal=0;
                if(professionProgress!=null)
                    foreach(int value in professionProgress) oldTotal+=Mathf.Clamp(value,0,ShieldUnlockActs);
                foreach(var run in runs) {
                    // Old records store the current act. Step 15 alone does not prove a boss win.
                    int passed=Mathf.Clamp(Mathf.Max(run.clearedActs,run.act-1),0,Campaign.Acts-1);
                    if(!run.won && passed<run.act && run.step==RouteMap.Steps &&
                       RunAction.TryRead(run.replayCode,out _,out _,out _,out _,out var restored) &&
                       restored!=null && restored.Profession==run.Profession && restored.Act==run.act)
                        passed=restored.ClearedActs;
                    run.clearedActs=run.won?Campaign.Acts:passed;
                    recentTotal+=run.clearedActs;
                }
                professionActs=Mathf.Min(ShieldUnlockActs,Mathf.Max(oldTotal,recentTotal));
                professionProgress=null;
                sharedProfessionProgress=true;
            }
            public void RestoreBossRewards()
            {
                bool restoreNorthern=!checkedNorthernRecords && !northernVictory;
                int restoreMask=!checkedTianRecords ? Campaign.TianMask :
                    !checkedSevenCharges ? Campaign.TianBit(Card.SevenCharges) : 0;
                if(!checkedChapterCards) restoreMask|=Campaign.TianMaskFor("SC79") & ~Campaign.TianMaskFor("SC78");
                bool restoreCards=cardWins?.Length!=ProfessionOrder.Length;
                if(restoreCards) cardWins=new int[ProfessionOrder.Length];
                else for(int i=0;i<cardWins.Length;i++) cardWins[i]=Mathf.Clamp(cardWins[i],0,CardGroup.Limit);
                if(!restoreCards && !restoreNorthern && restoreMask==0) return;
                checkedNorthernRecords=true;
                checkedTianRecords=checkedSevenCharges=checkedChapterCards=true;
                // Credit verified outcomes only. Possession and replay header flags prove no victories.
                foreach(var row in runs) {
                    if(row.clearedActs==0 && !row.won) continue;
                    if(RunAction.TryRead(row.replayCode,out int seed,out _,out _,out _,out var restored) &&
                       restored!=null && seed==row.seed && restored.Profession==row.Profession) {
                        if(restoreCards) CreditCards(row,restored.BossWins);
                        if(restoreNorthern) northernVictory|=restored.NorthernVictory;
                        tianUnlocks|=restored.VerifiedTian&restoreMask;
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
        Journal journal=new Journal{cardWins=new int[ProfessionOrder.Length],sharedProfessionProgress=true,checkedNorthernRecords=true,checkedTianRecords=true,checkedSevenCharges=true,checkedChapterCards=true};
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
                // Bounded chapter summaries and a separate 160 KiB allowance for archive replays.
                var buffer=new byte[16384+(MaxRuns+1)*RunAction.MaxCodeLength+CheckpointLimit+320*1024];
                int n=ShachangReadJournal(buffer,buffer.Length);
                string json=System.Text.Encoding.UTF8.GetString(buffer,0,n);
#else
                string json=PlayerPrefs.GetString("shachang.journal.v1","");
#endif
                if(string.IsNullOrEmpty(json)) return;
                var saved=JsonUtility.FromJson<Journal>(json);
                if(saved==null || saved.runs==null || saved.runs.Count>MaxRuns) return;
                saved.runs.RemoveAll(r=>r==null || string.IsNullOrEmpty(r.chapter));
                if(!ValidName(saved.playerName)) saved.playerName=DefaultName;
                saved.speed=Mathf.Clamp(saved.speed,0,2);
                saved.RestoreProfessionProgress();
                saved.tianUnlocks&=Campaign.TianMask;
                saved.RestoreBossRewards();
                if(!TumuLoot.Valid(saved.shopUnlocks)) saved.shopUnlocks=0;
                journal=saved;
                journal.book?.UpgradeLetters();
                if(journal.book==null || !journal.book.Valid || !json.Contains("\"book\":")) RestoreChronicle();
            } catch(System.Exception) { noStorage=true; }
        }

        int savedHistoryLength=-1;
        bool checkpointEnabled;
        bool HasCheckpoint => !string.IsNullOrEmpty(journal.resumeCode);
        bool LiveCampaign => campaign!=null && !PreviewClock && !playbackRun && !Replaying;

        // The transcript grows monotonically until a new campaign or a retry.
        // Never rely on a quit callback: WeChat may terminate the process directly.
        void SaveCheckpoint()
        {
            if(checkpointEnabled && LiveCampaign && (savedHistoryLength!=campaign.HistoryLength ||
               (game?.State==Phase.Overrun && HasCheckpoint))) SaveJournal();
        }

        void UpdateCheckpoint()
        {
            if(!checkpointEnabled || !LiveCampaign) return;
            bool ended=game?.State==Phase.Overrun || (campaign.Complete && !Campaign.HasFinalBoss(campaign.RulesVersion));
            journal.resumeGuide=ended ? 0 : (int)guide;
            if(ended) {
                journal.resumeCode=journal.resumeChapter=null;
                journal.resumeHasRow=false;
                journal.resumeRetries=journal.resumeStep=0;
            } else {
                if(savedHistoryLength!=campaign.HistoryLength || !HasCheckpoint) {
                    var code=campaign.ReplayCode;
                    journal.resumeCode=code.Length<=CheckpointLimit ? code : null;
                }
                journal.resumeChapter=campaign.ActName;
                journal.resumeStep=campaign.Step;
                journal.resumeRetries=retriesUsed;
                journal.resumeHasRow=currentRun!=null;
                journal.resumeStoryRead=campaign.OnMap && readStoryRow==campaign.Row;
            }
            savedHistoryLength=campaign.HistoryLength;
        }

        void SaveJournal()
        {
            try {
                SyncChronicle();
                UpdateCheckpoint();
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
            if(!LiveCampaign) return;
            SyncChronicle();
            if(game?.State==Phase.Overrun && !game.FinalBoss && recordedDefeat!=game) {
                recordedDefeat=game;
                string loss=campaign.ReplayCode;
                if(loss.Length<=RunAction.MaxCodeLength) {
                    journal.lastDefeat=BattleReview.Pack(loss);
                    journal.lastDefeatRetries=retriesUsed;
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
               currentRun.clearedActs==campaign.ClearedActs && currentRun.bossWins==campaign.BossWins && (!FinalEnded || currentRun.finalRound>0)) return;
            if(FinalEnded) { currentRun.finalRound=game.Round; currentRun.finalDamage=game.FinalDamage; }
            currentRun.act=campaign.Act;
            currentRun.step=campaign.Step;
            currentRun.chapter=campaign.ActName;
            currentRun.earned=campaign.TotalEarned;
            currentRun.won=campaign.Complete;
            journal.Credit(currentRun,campaign.ClearedActs);
            int before=journal.Wins(campaign.Profession);
            journal.CreditCards(currentRun,campaign.BossWins);
            int stage=CardGroup.Stage(journal.Wins(campaign.Profession));
            if(stage>CardGroup.Stage(before)) {
                var group=CardGroup.For(campaign.Profession)[stage];
                Notify($"解锁「{group.Name}」及宝物、锦囊");
            }
            var transcript=campaign.ReplayCode;
            currentRun.replayCode=transcript.Length<=RunAction.MaxCodeLength ? transcript : null;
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

        string optionsCopyHint;
        float optionsCopyUntil;
        internal void OpenOptions()
        {
            optionsCopyHint="";
            ReplaceDialog(page:JournalPage.Options);
        }

        void OptionsWorldNumber(float top)
        {
            int number=campaign?.Seed ?? game.Seed;
            var row=new Rect(Left,top,Span,96);
            string label=WorldLabel(number);
            const float icon=48, gap=18;
            const int size=30;
            style.font=body;
            style.fontSize=size;
            style.fontStyle=FontStyle.Bold;
            measureLabel.text=label;
            float width=style.CalcSize(measureLabel).x;
            float x=row.center.x-(width+gap+icon)/2;
            Text(x,top,width+4,row.height,label,size,row.Contains(Event.current.mousePosition)?Paper:Gold,false,true);
            Icon(Symbol.Copy,x+width+gap+icon/2,row.center.y,icon);
            if(Click(row)) {
                optionsCopyHint=CopyWorldNumber(number);
                optionsCopyUntil=Time.unscaledTime+1.6f;
            }
        }

        void OptionsPanel()
        {
            float y=Window(706);
            Banner(y,SceneStrip.Camp,RunCaption,"选项");
            OptionsWorldNumber(y+180);
            if(DialogButton(Left,y+294,280,94,Symbol.Book,"战役图鉴")) ReplaceDialog(page:JournalPage.Guide);
            if(DialogButton(372,y+294,280,94,Symbol.Flag,"排行榜")) ReplaceDialog(page:JournalPage.Scores);
            if(DialogButton(Left,y+412,280,94,Symbol.Compass,"游戏设置")) ReplaceDialog(page:JournalPage.Settings);
            if(DialogButton(372,y+412,280,94,Symbol.Retry,"重开")) OpenRestart();
            if(Time.unscaledTime<optionsCopyUntil && optionsCopyHint.Length>0)
                Text(Left,y+508,Span,60,optionsCopyHint,24,Jade,true);
            else Box(Left,y+538,Span,2,Divider);
            if(DialogButton(Left,y+572,Span,94,Symbol.Back,JournalBack,true)) CloseJournal();
        }

        void DrawJournal()
        {
            if(journalPage==JournalPage.Chronicle) { DrawChronicle(); return; }
            if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape) {
                Event.current.Use();
                DismissJournal();
                return;
            }
            Box(0,0,Width,height,Ink);
            if(journalPage==JournalPage.Guide) { DrawGuide(); return; }
            // Repaint the current screen without forwarding dialog input to it.
            bool options=journalPage==JournalPage.Options;
            if(options || (game!=null && (journalPage==JournalPage.Settings || journalPage==JournalPage.Scores))) {
                if(Event.current.type==EventType.Repaint) {
                    if(game!=null) DrawBattle();
                    else DrawCampaign();
                }
                Scrim(height);
            } else {
                GUI.DrawTexture(new Rect(0,0,Width,height),mapArt);
                Box(0,0,Width,height,new Color(.03f,.06f,.1f,.76f));
            }
            if(options) { OptionsPanel(); return; }
            float y=(height-1190)/2;
            DialogFrame(new Rect(10,y,700,1190));
            switch(journalPage) {
                case JournalPage.Settings: SettingsPanel(y); break;
                case JournalPage.Scores: ScoresPanel(y); break;
                case JournalPage.History: HistoryPanel(y); break;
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
#if UNITY_WEBGL && !UNITY_EDITOR
            if(journalPage==JournalPage.Settings) ShachangCloseName();
#endif
            if(journalPage==JournalPage.Chronicle) ReleaseChronicle();
            if(journalPage==JournalPage.Guide) PixelSheets.Release("QGuide");
            journalPage=JournalPage.Closed;
            pressed=default;
        }
        void DismissJournal()
        {
            CloseJournal();
            if(!mainMenu && campaign==null && game==null) OpenMenu();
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

        enum GuideTab { Campaign, Actions, Status, Benefits }
        GuideTab guideTab;
        int actionPage,benefitPage;
        static readonly string[] actionNames={"攻击","防守","治疗","增援","强化","削弱","准备","撤离"};
        static readonly string[] actionExamples={
            "爪击、枪击、挥斧、射击、冲锋、火攻",
            "架盾、招架、掩护、闪避、全军加防",
            "恢复生命，受治疗者的名牌边框亮起",
            "召唤小狼、召唤流寇、调兵、补翼",
            "鼓舞提升士气，群猎让小狼追加一击",
            "流言降低士气，断粮减少起手粮草",
            "蓄力、装填、上弦、举火、拉开距离",
            "逃跑、撤离、远遁"
        };

        void DrawActionGuide()
        {
            float step=Mathf.Min(138,(height-336)/8f), top=(height-8*step)/2-22;
            int page=actionPage;
            Text(24,top-77,672,60,page==0?"基础行动":"组合与时机",36,Gold,true,true);
            void Row(int i,EnemyPlan plan,string title,string description,int danger=0) {
                float y=top+step*i;
                Box(24,y,672,step-6,Panel);
                Box(34,y+9,178,step-24,Ink);
                DrawPlan(plan,123,y+(step-6)/2,166,page==0?56:34,danger);
                Text(232,y+step/2-41,442,38,title,27,Gold,false,true);
                Text(232,y+step/2-1,442,36,description,FitLabel(description,438,22),Paper);
            }
            if(page==0) {
                for(int i=0;i<actionNames.Length;i++)
                    Row(i,new EnemyPlan{Now=(IntentIcon)(i+1)},actionNames[i],actionExamples[i]);
            } else {
                var hit=new IntentMark(IntentIcon.Attack,10);
                Row(0,new EnemyPlan{Now=new IntentMark(IntentIcon.Attack,10,10)},"双刀、连射","连续攻击两次，每次造成 10 点伤害。");
                Row(1,new EnemyPlan{Now=new IntentMark(IntentIcon.Attack,20,10)},"扑击与群猎","先造成 20 点伤害，再追加 10 点。");
                Row(2,new EnemyPlan{Now=hit,Also=IntentIcon.Leave},"射后撤","本轮先攻击，随后撤离。");
                Row(3,new EnemyPlan{Now=IntentIcon.Guard,Also=hit},"招架并攻击","受击可反击，本轮另有一次主动攻击。");
                Row(4,new EnemyPlan{Now=hit,Morale=1},"下轮强化","本轮攻击，下轮士气增加 1 点。");
                Row(5,new EnemyPlan{Now=IntentIcon.Prepare,Next=IntentIcon.Attack,Delay=2},"蓄力与冲锋","双箭头后的数字是等待轮数。");
                Row(6,new EnemyPlan{Now=IntentIcon.Wait},"待命、试探、观望","本轮没有行动。");
                Row(7,new EnemyPlan{Now=IntentIcon.Attack},"终战 · 绝命与终卷","剑下一条线可免死，两条线无法免死。",1);
            }
            Text(24,top+8*step+4,672,53,page==0?"战斗中长按敌人或血条，查看状态和行动说明。":"双箭头左侧是本轮，右侧是已知的后续行动。",23,Jade,true);
            if(Button(24,height-100,160,75,"上一页")) actionPage=1-page;
            if(DialogButton(198,height-100,324,78,Symbol.Back,JournalBack,true)) CloseJournal();
            if(Button(536,height-100,160,75,"下一页")) actionPage=1-page;
        }

        void DrawStatusGuide()
        {
            float step=Mathf.Min(182,(height-430)/5), top=(height-5*step-216)/2;
            Text(24,top-4,672,56,"负面状态",36,Gold,true,true);
            Text(24,top+54,672,46,"剩 1 轮只显示图标，× 后的数字是剩余轮数。",24,Jade,true);
            DrawStatusRow(new Rect(238,top+111,244,52),Ink,3,2,true);
            top+=190;
            void Row(StatusIcon icon,string name,string description)
            {
                float y=top+(int)icon*step;
                Box(24,y,672,step-10,Panel);
                Box(36,y+12,146,step-34,Ink);
                StatusGlyph(icon,new Rect(69,Mathf.Round(y+step/2-45),80,80));
                Text(208,y+step/2-51,464,42,name,30,Gold,false,true);
                Text(208,y+step/2-4,464,40,description,25,Paper);
            }
            Row(StatusIcon.Exposed,"破绽","受到的伤害增加 50%");
            Row(StatusIcon.Weakened,"力竭","造成的伤害减半");
            Row(StatusIcon.Doubt,"狐疑","跳过一次行动");
            Row(StatusIcon.Stun,"击晕","本回合无法出牌，仍可用锦囊");
            Row(StatusIcon.Rumor,"流言","我方士气 −1，持续两轮");
            if(DialogButton(198,height-100,324,78,Symbol.Back,JournalBack,true)) CloseJournal();
        }

        void DrawBenefitGuide()
        {
            Text(24,87,672,60,"正面状态",36,Gold,true,true);
            BenefitArt(new Benefit(Card.LoneStand,BuffIcon.None,BuffState.Active,null,0,0),new Rect(68,149,46,46));
            Text(128,149,108,46,"已生效",24,Jade);
            BenefitArt(new Benefit(Card.UnityRide,BuffIcon.None,BuffState.Waiting,null,0,0),new Rect(252,149,46,46));
            Text(312,149,133,46,"等待触发",24,Gold);
            BenefitArt(new Benefit(Card.LoneStand,BuffIcon.None,BuffState.Inactive,null,0,0),new Rect(460,149,46,46));
            Text(520,149,146,46,"暂未生效",24,Grey);
            Text(24,196,672,40,"战斗中点击状态图标查看详情",22,Paper,true);
            float step=Mathf.Min(158,(height-360)/8);
            int row=0;
            for(int i=benefitPage==0?0:9;i<(benefitPage==0?9:buffNames.Length);i++) {
                if(i==(int)BuffIcon.Hourglass) continue;
                float y=240+row++*step;
                Box(24,y,672,step-8,Panel);
                BuffGlyph((BuffIcon)i,new Rect(44,y+step/2-40,72,72));
                Text(143,y+step/2-52,498,41,buffNames[i],27,Gold,false,true);
                Lines(143,y+step/2-14,531,54,buffRules[i],23,Paper);
            }
            if(Button(24,height-100,160,75,"上一页")) benefitPage=1-benefitPage;
            if(DialogButton(198,height-100,324,78,Symbol.Back,JournalBack,true)) CloseJournal();
            if(Button(536,height-100,160,75,"下一页")) benefitPage=1-benefitPage;
        }

        void DrawGuide()
        {
            Box(0,0,720,74,Panel);
            if(guideTab==GuideTab.Status) Icon(Symbol.Book,40,37,47);
            else {
                string page=guideTab==GuideTab.Campaign?$"{guideIndex+1}/{guideText.Length}":
                    $"{(guideTab==GuideTab.Actions?actionPage:benefitPage)+1}/2";
                Text(1,0,74,74,page,23,Jade,true,true);
            }
            if(Button(76,8,148,58,"战役图鉴",guideTab==GuideTab.Campaign)) guideTab=GuideTab.Campaign;
            if(Button(234,8,148,58,"敌军行动",guideTab==GuideTab.Actions)) guideTab=GuideTab.Actions;
            if(Button(392,8,148,58,"负面状态",guideTab==GuideTab.Status)) guideTab=GuideTab.Status;
            if(Button(550,8,148,58,"正面状态",guideTab==GuideTab.Benefits)) guideTab=GuideTab.Benefits;
            if(guideTab==GuideTab.Benefits) { DrawBenefitGuide(); return; }
            if(guideTab==GuideTab.Status) {
                DrawStatusGuide();
                return;
            }
            if(guideTab==GuideTab.Actions) {
                DrawActionGuide();
                return;
            }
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
            if(DialogButton(198,height-100,324,78,Symbol.Back,JournalBack,true)) CloseJournal();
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
            NameSetting(y+162);
            OptionLine(y+278,Symbol.Deck,"长按放大手牌","按住手牌查看完整效果",ref journal.hideMagnifier);
            OptionLine(y+416,Symbol.Flag,"瞄准轨迹","拖牌时显示目标引导线",ref journal.hideAim);
            OptionLine(y+554,Symbol.Horse,"血条震动","受击时轻微晃动血条",ref journal.hideShake);
            Icon(Symbol.Skip,89,y+741,56);
            Text(152,y+709,384,65,"战斗速度",30,Paper,false,true);
            for(int i=0;i<3;i++) {
                float x=48+i*212;
                if(i==journal.speed) {
                    Box(x,y+795,200,75,Gold);
                    Text(x,y+795,200,75,speeds[i],27,Ink,true,true);
                } else if(Button(x,y+795,200,75,speeds[i])) { journal.speed=i; SaveJournal(); }
            }
            Paragraph(36,y+877,648,96,"调整动画速度不改变回合顺序和伤害。",24,Jade);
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
                Text(119,row+42,248,38,run==currentRun?"本局":WorldLabel(run.seed),19,run==currentRun?Jade:Grey,true);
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
