using System.Runtime.InteropServices;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        const int RetryLimit=3;
        int retriesUsed;
        float reportHintUntil;
        // Only imported battles return to the original report. Live retries keep the same journal entry.
        Campaign reviewOrigin;
        bool friendReport, historyReport, returnToOpening;
        bool InReview => reviewOrigin!=null;
        string ReviewEnemy => game.Wujiang ? "乌江 · 灌婴" : game.ScriptedEncounter ? game.EncounterName :
            game.Leaderless ? game.Center.Name : game.Boss.Name;
        string ReviewProfession => ProfessionNames[campaign.Archer?1:campaign.Shield?3:campaign.Infantry?2:0];

#if SHACHANG_WECHAT && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void ShachangListenReview();
        [DllImport("__Internal")] static extern int ShachangReadReview([Out] byte[] data,int capacity,int ready);
        [DllImport("__Internal")] static extern int ShachangShareReview(string title,string token);
        [DllImport("__Internal")] static extern int ShachangCopyReview(string token);
        [DllImport("__Internal")] static extern void ShachangPasteReview();
        [DllImport("__Internal")] static extern int ShachangReadPaste([Out] byte[] data,int capacity);
        [DllImport("__Internal")] static extern void ShachangInvalidReview();
        readonly byte[] reviewBuffer=new byte[BattleReview.CardLimit+1];
        byte[] pasteBuffer;
        float nextReviewPoll;

        void CheckInvitations()
        {
            if(Time.unscaledTime<nextReviewPoll) return;
            nextReviewPoll=Time.unscaledTime+.4f;
            if(journalPage==JournalPage.Custom) {
                pasteBuffer??=new byte[RunAction.MaxCodeLength+1];
                int count=ShachangReadPaste(pasteBuffer,pasteBuffer.Length);
                if(count>0) {
                    code=System.Text.Encoding.ASCII.GetString(pasteBuffer,0,count);
                    codeHint="";
                }
            }
            bool ready=(mainMenu || openingDusk) && journalPage==JournalPage.Closed;
            int n=ShachangReadReview(reviewBuffer,reviewBuffer.Length,ready?1:0);
            if(n>0 && !OpenSharedReport(System.Text.Encoding.ASCII.GetString(reviewBuffer,0,n))) ShachangInvalidReview();
        }
#endif

        internal bool OpenSharedReport(string token,bool friend=true)
        {
            if(!BattleReview.TryOpen(token,out var defeat)) return false;
            returnToOpening=openingDusk;
            if(openingDusk) EndOpening();
            if(mainMenu) LeaveMenu();
            else CloseJournal();
            RecordProgress(true);
            currentRun=null;
            friendReport=friend;
            historyReport=!friend;
            retriesUsed=friend ? 0 : Mathf.Clamp(journal.lastDefeatRetries,0,RetryLimit);
            playbackRun=true;
            reviewOrigin=null;
            campaign=defeat;
            replay=null;
            ShowBattle(defeat.Fight);
            return true;
        }

        internal bool RetryDefeat(System.Func<string,string,bool> share)
        {
            if(WatchOnly || Replaying || game?.State!=Phase.Overrun || campaign==null || retriesUsed>=RetryLimit)
                return false;
            if(!BattleReview.TryRestart(campaign,out var start,out _)) {
                codeHint="无法还原本场战斗，请检查回放版本";
                return false;
            }
            string token=BattleReview.Pack(campaign.ReplayCode);
            string title=$"{campaign.ActName} · 第 {game.Round} 轮败给{ReviewEnemy}，你能翻盘吗？";
            if(token.Length>BattleReview.CardLimit) {
                token="";
                title=$"来无限沙场挑战平行世界 {campaign.Seed}";
            }
            if(!share(title,token)) {
                codeHint="分享未能打开，请重试";
                return false;
            }

            retriesUsed++;
            if(playbackRun) {
                reviewOrigin=campaign;
                if(historyReport && !PreviewClock) {
                    journal.lastDefeatRetries=retriesUsed;
                    SaveJournal();
                }
            } else {
                recordedDefeat=null; // Refresh the saved report with the new retry count.
                RecordProgress();
            }
            campaign=start;
            replay=null;
            cursor=0;
            ShowBattle(start.Fight);
            RecordProgress(true);
            return true;
        }

        internal void BackToReport()
        {
            campaign=reviewOrigin;
            reviewOrigin=null;
            replay=null;
            ShowBattle(campaign.Fight);
        }

        void LeaveReport()
        {
            friendReport=historyReport=false;
            if(returnToOpening) {
                returnToOpening=false;
                campaign=null;
                ShowBattle(null);
                BeginOpening();
            } else OpenMenu();
        }

        bool ShareRetry(string title,string token)
        {
#if SHACHANG_WECHAT && !UNITY_EDITOR
            return ShachangShareReview(title,token)==1;
#else
            // Desktop has no WeChat picker. Copy a pasteable invitation instead.
            GUIUtility.systemCopyBuffer=token.Length>0 ? token : campaign.Seed.ToString();
            return true;
#endif
        }

        static string CopyWorldNumber(int number)
        {
            string value=number.ToString();
#if SHACHANG_WECHAT && !UNITY_EDITOR
            return ShachangCopyReview(value)==1 ? "" : "复制失败，请重试";
#else
            GUIUtility.systemCopyBuffer=value;
            return "已复制平行世界编号";
#endif
        }

        void DefeatReport()
        {
            string farewell=ChapterDefeat;
            float y=Window(farewell==null?948:1044);
            Banner(y,SceneStrip.Rain,$"第 {campaign.Act} 关  ·  {campaign.ActName}  ·  第 {campaign.Step} 步",
                friendReport?"好友战报":"战败复盘");
            if(farewell!=null) {
                Lines(Left,y+181,Span,92,farewell,26,Gold,true);
                y+=96;
            }
            string subtitle=$"{ReviewProfession}  对阵  {ReviewEnemy}    ·    第 {game.Round} 轮";
            Text(Left,y+181,Span,62,subtitle,FitLabel(subtitle,Span,29,true),Paper,true,true);
            int remaining=0;
            foreach(var enemy in game.Enemies) if(enemy.Alive) remaining+=enemy.Health;
            Stat(0,y+255,"累计失血",game.LifeLost.ToString());
            Stat(1,y+255,"致命伤害",game.FatalDamage.ToString(),true);
            Stat(2,y+255,"敌军剩余生命",remaining.ToString());
            Box(Left,y+365,Span,116,Hex(0x203247));
            Box(Left,y+365,5,116,Red);
            Lines(88,y+368,544,46,"致命一击  ·  "+(game.FatalSource??ReviewEnemy),25,Gold,true);
            Lines(88,y+415,544,60,$"受击前生命 {game.FatalLoss}  ·  再少受 {game.FatalDamage-game.FatalLoss+1} 点伤害即可存活",23,Paper,true);
            if(Link(Left,y+488,194,$"牌库 · {campaign.Deck.Count} 张")) { OpenRunDeck(); return; }
            string info=$"宝物 {game.Treasures.Count} 件"+(game.ScoutPenalty?"  ·  军机泄露 −1 阵势":"");
            Text(266,y+488,380,64,info,23,Grey,true);
            Box(Left,y+558,Span,2,Divider);
            Text(Left,y+572,430,72,$"平行世界:{campaign.Seed}",28,Gold,false,true);
            if(Button(508,y+578,144,62,"复制")) {
                codeHint=CopyWorldNumber(campaign.Seed);
                reportHintUntil=Time.unscaledTime+2;
                return;
            }

            bool available=!WatchOnly && retriesUsed<RetryLimit;
            string hint=WatchOnly ? "该职业尚未解锁" : $"本局游戏剩余重试 {RetryLimit-retriesUsed}/{RetryLimit} 次";
            if(available && playbackRun) hint+="  ·  仅复盘本场战斗";
#if !SHACHANG_WECHAT || UNITY_EDITOR
            if(available) hint+="  ·  将复制分享内容";
#endif
            bool feedback=codeHint.Length>0 && Time.unscaledTime<reportHintUntil;
            Lines(Left,y+652,Span,56,feedback?codeHint:hint,23,feedback?Gold:Jade,true);
            if(!available) Button(Left,y+718,Span,80,WatchOnly?"职业未解锁":"本局游戏重试次数已用完",false,false);
            else if(ActionButton(Left,y+718,Span,"分享好友并重试")) {
                if(!RetryDefeat(ShareRetry)) reportHintUntil=Time.unscaledTime+2;
                return;
            }
            if(ActionButton(Left,y+818,friendReport?Span:282,returnToOpening?"返回序章":"返回主菜单",false)) {
                LeaveReport();
                return;
            }
            if(!friendReport && ActionButton(368,y+818,284,NewRunLabel,false)) NewRun(false);
        }

        void ReviewResult()
        {
            float y=Window(594);
            bool won=game.State==Phase.Held;
            Banner(y,won?SceneStrip.Victory:SceneStrip.Rain,$"{campaign.ActName}  ·  第 {game.Round} 轮",
                won?"重试告捷":game.State==Phase.Escaped?"重试结束":"重试失利");
            BattleStats(y+189);
            string outcome=won ? $"原战第 {reviewOrigin.Fight.Round} 轮失利，本次第 {game.Round} 轮击退敌军" :
                game.State==Phase.Overrun ? $"致命一击  ·  {game.FatalSource}    伤害 {game.FatalDamage}" : game.Report;
            Lines(Left,y+295,Span,92,outcome??"",23,Paper,true);
            Text(Left,y+393,Span,50,"仅复盘本场战斗，不计军功和成就",23,Jade,true);
            if(ActionButton(Left,y+464,Span,"返回战报")) BackToReport();
        }
    }
}
