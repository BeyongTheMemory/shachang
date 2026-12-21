using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Texture2D mainMenu;
        int memoryPage;
        string JournalBack => mainMenu ? "返回主菜单" : "返回行军图";

        void OpenMenu()
        {
            mainMenu=PixelSheet("MainMenu");
            if(!mainMenu) return;
            RecordProgress(true);
            currentRun=null;
            campaign=null;
            replay=null;
            ShowBattle(null);
            openingTime=0;
        }

        void LeaveMenu()
        {
            CloseJournal();
            PixelSheets.Release("MainMenu");
            mainMenu=null;
        }

        // Draw and hit-test in the approved 852 x 1846 artwork's coordinate system.
        // Only the sky and foreground margins stretch to clear the WeChat controls.
        void DrawMainMenu(Rect safe)
        {
            var e=Event.current;
            float sx=Mathf.Min(safe.width/852, safe.height/1440);
            float top=Mathf.Max(Screen.height-safe.yMax+12*sx,ShowGameTitle?185*sx:0);
            float bottom=Mathf.Max(safe.yMin+12*sx,36*sx);
            float sy=Mathf.Min(sx,(Screen.height-top-bottom)/(1710-84));
            float y=Mathf.Clamp((Screen.height-1846*sy)*.5f,top-84*sy,Screen.height-bottom-1710*sy);
            float x=safe.center.x-426*sx;
            if(e.type==EventType.Repaint) {
                Box(0,0,Screen.width,Screen.height,Ink);
                float sky=Mathf.Round(y+84*sy), ground=Mathf.Round(y+1710*sy);
                GUI.DrawTextureWithTexCoords(new Rect(x,0,852*sx,sky),mainMenu,new Rect(0,1762f/1846,1,84f/1846));
                GUI.DrawTextureWithTexCoords(new Rect(x,sky,852*sx,ground-sky),mainMenu,new Rect(0,136f/1846,1,1626f/1846));
                GUI.DrawTextureWithTexCoords(new Rect(x,ground,852*sx,Screen.height-ground),mainMenu,new Rect(0,0,1,136f/1846));
            }
            GUI.matrix=Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,new Vector3(sx,sy,1));
            if(e.type==EventType.Repaint) {
                PixelPanel(new Rect(250,854,352,130),Rule,Night,8);
                DrawProfile(266,867);
            }
            if(e.type==EventType.MouseDown) pressed=default;
            if(MenuButton(126,1005,600,146)) {
                ChooseProfession(NextSeed());
                return;
            }
            if(MenuButton(126,1153,600,146)) {
                journalPage=JournalPage.Memories;
                memoryPage=0;
                codeHint="";
            }
            if(MenuButton(126,1301,600,146)) {
                journalPage=JournalPage.Custom;
                code=codeHint="";
            }
            if(MenuButton(144,1451,564,135)) { board=Board.Progress; journalPage=JournalPage.Scores; }
            if(MenuButton(122,1596,254,128)) journalPage=JournalPage.Settings;
            if(MenuButton(476,1596,254,128)) journalPage=JournalPage.Achievements;
            if(e.rawType==EventType.MouseUp) pressed=default;
        }

        bool MenuButton(float x,float y,float w,float h)
        {
            Rect r=new Rect(x,y,w,h);
            if(Event.current.type==EventType.Repaint && r.Contains(Event.current.mousePosition)) {
                float inset=pressed==r ? 10 : 22+5*Mathf.Sin(openingTime*5);
                float size=pressed==r?22:14;
                Diamond(x-inset,r.center.y,size,Gold);
                Diamond(x+w+inset,r.center.y,size,Gold);
            }
            return Click(r);
        }

        int professionSeed;
        StarterSet profession;
        JournalPage previousPage;
        static readonly StarterSet[] ProfessionOrder={StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield};
        static readonly string[] ProfessionNames={"骑兵","弓手","剑士","盾兵"};

        internal void ChooseProfession(int seed)
        {
            professionSeed=seed;
            if(journalPage!=JournalPage.Profession) previousPage=journalPage;
            profession=campaign?.Profession ?? StarterSet.Cavalry;
            if(!journal.Unlocked(profession)) profession=StarterSet.Cavalry;
            journalPage=JournalPage.Profession;
            pressed=default;
        }

        internal void ConfirmProfession()
        {
            if(!journal.Unlocked(profession)) return;
            if(mainMenu) LeaveMenu();
            else CloseJournal();
            StartCampaign(professionSeed,starters:profession);
        }

        void ProfessionChoice(float y,int index,string styleName,Color color,
            TroopMesh.Frame frame,Texture2D sheet)
        {
            var choice=ProfessionOrder[index];
            bool unlocked=journal.Unlocked(choice);
            bool selected=choice==profession;
            float x=44+index*160, center=x+76;
            var card=new Rect(x,y+188,152,412);
            PixelPanel(card,selected?Gold:Rule,selected?Hex(0x33445a):Night,9);
            Disc(new Vector2(center,y+347),68,color,6);
            DrawUnit(new Rect(x+5,y+230,142,234),frame,sheet);
            if(!unlocked) Box(x+10,y+210,132,260,new Color(.03f,.06f,.1f,.55f));
            Text(x,y+473,152,62,ProfessionNames[index],36,selected?Gold:Grey,true,true);
            Text(x,y+533,152,47,unlocked?styleName:"未解锁",24,unlocked?Paper:Grey,true);
            if(selected) {
                Diamond(center,card.yMax,20,Gold);
                Diamond(center,card.yMax,10,Red);
            }
            if(Click(card)) profession=choice;
        }

        void ProfessionPanel(float y)
        {
            SimpleHeading(y,"本局职业固定","选择职业");
            DrawProfile(342,y+28);
            ProfessionChoice(y,0,"蓄势冲锋",Hex(0x155358),TroopMesh.Rider(19),riderSheet);
            ProfessionChoice(y,1,"远射制敌",Hex(0x334574),TroopMesh.Archer(5),archerSheet);
            ProfessionChoice(y,2,"持剑连击",Hex(0x69343a),TroopMesh.Swordsman(5),infantrySheet);
            ProfessionChoice(y,3,"列盾护军",Hex(0x305147),TroopMesh.Shieldman(5),shieldSheet);
            string title,detail,deck;
            int count;
            switch(profession) {
                case StarterSet.Archer:
                    title="每场战斗开始时距离 +3";
                    detail="攻击伤害 10，距离大于 2 时为 30。攻击后距离 −1。";
                    count=9;
                    deck="攻击 ×5   防御 ×2   隐蔽 ×1   精准 ×1\n每战从牌库随机抽 5 张";
                    break;
                case StarterSet.Shield:
                    title="每队盾兵每回合初防御 +10";
                    detail="攻击 10 点，防御 30 点。盾阵使本回合阵势 +3。";
                    count=10;
                    deck="攻击 ×3   防御 ×5   盾阵 ×1   盾兵召唤 ×1\n每战从牌库随机抽 5 张";
                    break;
                case StarterSet.Infantry:
                    title="连续两剑攻击同一目标";
                    detail="每剑造成 10 点伤害，士气加成只算一次。";
                    count=12;
                    deck="攻击 ×5   防御 ×5   看破一击 ×1   激昂 ×1\n每战从牌库随机抽 5 张";
                    break;
                default:
                    title="拉开距离，指挥骑兵冲锋";
                    detail="冲锋造成距离 30 倍的伤害，随后距离清零。";
                    count=13;
                    deck="出击 ×4     防御 ×4     骑兵队 ×2\n后撤 ×2     冲锋 ×1     "+
                        (journal.tutorialBattlePending ? "首战各发一张" : "随机抽 5 张");
                    break;
            }
            Text(48,y+618,624,64,title,31,Linen,true,true);
            Text(48,y+680,624,64,detail,24,Paper,true);
            Box(58,y+750,604,2,Rule);
            Text(52,y+759,616,58,$"初始牌组  ·  {count} 张",25,Gold,true,true);
            Text(40,y+814,640,110,deck,26,Paper,true);
            bool unlocked=journal.Unlocked(profession);
            int target=System.Array.IndexOf(ProfessionOrder,profession)+(unlocked?1:0);
            if(target<ProfessionOrder.Length && !journal.Unlocked(ProfessionOrder[target])) {
                int passed=journal.professionProgress[target-1];
                string hint=$"{ProfessionNames[target-1]}通关或累计通过 {UnlockActs} 个大关解锁{ProfessionNames[target]}  ·  {passed}/{UnlockActs}";
                Text(36,y+937,648,68,hint,24,Jade,true,true);
            }
            if(ActionButton(Left,y+1033,216,"返回",false)) {
                journalPage=previousPage;
                if(!mainMenu && campaign==null && game==null) OpenMenu();
                return;
            }
            if(!unlocked) Button(306,y+1033,346,80,"未解锁",false,false);
            else if(ActionButton(306,y+1033,346,"出征")) ConfirmProfession();
        }

        void MemoriesPanel(float y)
        {
            const int rows=5;
            int count=journal.runs.Count, pages=Mathf.Max(1,(count+rows-1)/rows);
            SimpleHeading(y,noStorage?"本次战绩":"最近 30 局","旧的回忆",$"{memoryPage+1} / {pages}");
            if(count==0) {
                Icon(Symbol.Book,360,y+462,128);
                Paragraph(36,y+562,648,128,"赢得首场遭遇战后，可以在这里回放本局。\n已有回放码？从「指定轮回」载入。",25,Paper);
            }
            for(int i=0;i<rows && memoryPage*rows+i<count;i++) {
                var run=journal.runs[memoryPage*rows+i];
                float row=y+175+i*135;
                Text(55,row,252,60,run.chapter+(run.archer?" · 弓手":run.shield?" · 盾兵":run.infantry?" · 剑士":""),run.archer || run.shield || run.infantry?24:29,Paper,false,true);
                Text(294,row,190,60,run.won?"已通关":$"第 {run.act} 关 {run.step} 步",23,Jade);
                Text(55,row+56,428,54,$"种子 {run.seed}    军功 {run.earned}",22,Grey);
                bool replayable=!string.IsNullOrEmpty(run.replayCode);
                if(DialogButton(492,row+17,172,78,replayable?Symbol.Replay:Symbol.Retry,replayable?"回放":"重玩")) {
                    if(LoadCode(replayable?run.replayCode:run.seed.ToString())) return;
                    codeHint="回放码无效，请在指定轮回输入种子。";
                }
                Box(48,row+125,624,2,Rule);
            }
            Text(28,y+850,664,62,codeHint!=""?codeHint:count>0?"解锁职业后可接管回放，重玩将从相同种子出发。":"",23,Jade,true);
            if(pages>1) {
                if(Button(60,y+924,284,72,"上一页",false,memoryPage>0)) memoryPage--;
                if(Button(376,y+924,284,72,"下一页",false,memoryPage+1<pages)) memoryPage++;
            }
            if(!string.IsNullOrEmpty(journal.lastDefeat)) {
                if(ActionButton(Left,y+1033,262,JournalBack,false)) { CloseJournal(); return; }
                if(ActionButton(348,y+1033,304,"上次战败") && !OpenSharedReport(journal.lastDefeat,false))
                    codeHint="战报无效或版本不符";
            } else if(DialogButton(152,y+1033,416,90,Symbol.Back,JournalBack,true)) CloseJournal();
        }

        void CustomPanel(float y)
        {
            SimpleHeading(y,"种子与回放","指定轮回");
            Text(Left,y+188,Span,60,"输入种子从头开始，或粘贴回放码重现操作。",24,Paper,true);
            string before=code;
#if SHACHANG_WECHAT && !UNITY_EDITOR
            CodeField(y+267,Span-130);
            if(Link(Left+Span-120,y+275,120,"粘贴")) ShachangPasteReview();
#else
            CodeField(y+267,Span);
#endif
            for(int i=0;i<12;i++) {
                string key=i==9?"清空":i==10?"0":i==11?"退格":(i+1).ToString();
                if(!Button(Left+i%3*200,y+395+i/3*119,184,98,key)) continue;
                GUI.FocusControl(null);
                if(i==9) code="";
                else if(i==11) { if(code.Length>0) code=code.Substring(0,code.Length-1); }
                else if(code.Length<10) code+=key;
            }
            if(code!=before) codeHint="";
            Text(Left,y+882,Span,68,codeHint!=""?codeHint:"种子范围  0 - 2147483647",24,codeHint!=""?Coral:Grey,true);
            if(ActionButton(Left,y+1033,256,JournalBack,false)) { CloseJournal(); return; }
            if(ActionButton(348,y+1033,304,"载入") && !LoadCode(code))
                codeHint="种子或回放码无效，请检查版本和内容";
        }

        int honorPage;
        void AchievementsPanel(float y)
        {
            int unlocked=0;
            void Row(int i,Symbol icon,string name,string goal,bool done)
            {
                if(done) unlocked++;
                if(i/6!=honorPage) return;
                i%=6;
                float row=y+151+i*142;
                if(honorPage==2 && i==0) TrenchIcon(new Rect(61,row+38,74,74));
                else if(honorPage==2 && i<3) TongguanIcon(new Rect(61,row+38,74,74),i==1?2:1);
                else if(honorPage==1 && i<4 && i!=2) TumuIcon(new Rect(61,row+38,74,74),i==3?5:i+3);
                else Icon(icon,98,row+75,74);
                Text(162,row+14,324,63,name,30,done?Gold:Paper,false,true);
                Text(162,row+76,354,52,goal,goal.Length>14?21:23,Grey);
                Text(512,row+32,156,85,done?"已达成":"未达成",25,done?Jade:Grey,true,true);
                Box(48,row+141,624,2,Rule);
            }
            Row(0,Symbol.Flag,"初战告捷","首次获得军功",journal.bestMerit>0);
            Row(1,Symbol.Horse,"长驱直入","进入第二关",journal.bestAct>=2);
            Row(2,Symbol.Map,"征战四方","进入第三关",journal.bestAct>=3);
            Row(3,Symbol.Compass,"战功赫赫","单局累计获得 300 军功",journal.bestMerit>=300);
            Row(4,Symbol.Victory,"百战功成","完成一次三关轮回",journal.cleared);
            Row(5,Symbol.Flag,"与有荣焉","随霍去病封狼居胥",journal.sealedSummit);
            for(int i=0;i<6;i++) {
                bool done=(journal.tumuHonors&(TumuHonor)(1<<i))!=0;
                Row(6+i,Symbol.Flag,i==5 && !done?"隐藏成就":HonorNames[i],HonorGoals[i],done);
            }
            for(int i=0;i<3;i++)
                Row(12+i,Symbol.Flag,PassTitles[i],PassGoals[i],(journal.passHonors&(1<<i))!=0);
            Row(15,Symbol.Horse,"应名归队","救下李有声并获胜",journal.bitiOrders!=0);
            Row(16,Symbol.Flag,"三路归营","三种军令均救人获胜",journal.bitiOrders==7);
            Row(17,Symbol.Flag,journal.knightErrant?"侠客行":"隐藏成就",
                journal.knightErrant?"同局集齐十步杀一人和千里不留行":"十步杀一人，千里不留行",journal.knightErrant);
            Row(18,Symbol.Flag,"六旗俱归","夷陵接应六队并过关",(journal.yilingHonors&1)!=0);
            Row(19,Symbol.Victory,"六旗破吴","夷陵接应六队并击退陆逊",(journal.yilingHonors&2)!=0);
            if(honorPage==2) {
                string progress="";
                for(int i=0;i<3;i++) progress+=BitiOrders[i]+((journal.bitiOrders&(1<<i))!=0?" 已成  ":" 未成  ");
                Text(38,y+997,644,32,journal.bitiOrders==7?"李有声「将军，这回我来点名。」":progress,21,Gold,true);
            }
            SimpleHeading(y,noStorage?"仅本次生效":"本机记录",honorPage==3?"夷陵之战":honorPage==2?"潼关与碧蹄馆":honorPage==1?"土木堡":"成就",$"{unlocked} / 20");
            if(DialogButton(60,y+1033,276,90,Symbol.Back,JournalBack,true)) { honorPage=0; CloseJournal(); }
            if(Button(356,y+1033,304,90,honorPage==3?"基础成就  1 / 4":honorPage==2?"夷陵之战  4 / 4":honorPage==1?"潼关与碧蹄馆 3 / 4":"土木堡  2 / 4")) honorPage=(honorPage+1)%4;
        }
    }
}
