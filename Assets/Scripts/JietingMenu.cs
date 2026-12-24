using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Texture2D mainMenu;
        bool resumeFailed, confirmReplacement, focusAfterResume;
        int historyPage;
        string JournalBack => mainMenu ? "返回主菜单" : game!=null ? "返回战场" :
            ShowingMap ? "返回行军图" : campaign?.Shopping==true ? "返回军需官" :
            campaign?.AwaitingCamp==true ? (trainingPage>=0 ? "返回训练" : "返回营地") : "返回游戏";

        void OpenMenu()
        {
            mainMenu=PixelSheet("MainMenu");
            if(!mainMenu) return;
            RecordProgress(true);
            currentRun=null;
            campaign=null;
            replay=null;
            ShowBattle(null);
            resumeFailed=focusAfterResume=false;
            openingTime=0;
        }

        bool ResumeCampaign()
        {
            // TryRead already runs the recorded actions synchronously and validates each choice.
            // Adopt its finished state directly, without entering spectator mode.
            if(!HasCheckpoint || !RunAction.TryRead(journal.resumeCode,out _,out _,out _,out _,out var run,CheckpointLimit) ||
               run==null || run.ReplayCode!=journal.resumeCode || !journal.Unlocked(run.Profession)) return false;
            LocalRun row=null;
            if(journal.resumeHasRow) {
                if(journal.runs.Count==0) return false;
                row=journal.runs[0];
                if(row.seed!=run.Seed || row.Profession!=run.Profession || row.clearedActs>run.ClearedActs) return false;
            }
            LeaveMenu();
            SetCampaign(run);
            if(journal.resumeStoryRead && run.OnMap && StoryAfter(run.Row)) readStoryRow=run.Row;
            bookNumber=journal.resumeNumber>0?journal.resumeNumber:journal.book.Begin();
            journal.resumeNumber=bookNumber;
            checkpointEnabled=true;
            guide=(Guide)journal.resumeGuide;
            currentRun=row;
            retriesUsed=Mathf.Clamp(journal.resumeRetries,0,RetryLimit);
            savedHistoryLength=run.HistoryLength;
            focusAfterResume=true;
            return true;
        }

        void LeaveMenu()
        {
            CloseJournal();
            PixelSheets.Release("MainMenu");
            mainMenu=null;
        }

        // Source rows use the original 852 x 1846 menu. Share the destination
        // rows with hit testing so the painted buttons follow the safe area.
        void DrawMainMenu(Rect safe)
        {
            const int first=963, row=136, history=first+3*row, scores=1483, footer=1608, end=1727;
            var e=Event.current;
            float sx=Mathf.Min(safe.width/852, safe.height/1440);
            float top=Mathf.Max(Screen.height-safe.yMax+12*sx,ShowGameTitle?185*sx:0);
            float bottom=Mathf.Max(safe.yMin+12*sx,36*sx);
            float sy=Mathf.Min(sx,(Screen.height-top-bottom)/(end-84));
            float y=Mathf.Clamp((Screen.height-1846*sy)*.5f,top-84*sy,Screen.height-bottom-end*sy);
            float x=safe.center.x-426*sx;
            void Strip(int from,int to,int start,int stop)
            {
                float a=Mathf.Round(y+start*sy), b=Mathf.Round(y+stop*sy);
                GUI.DrawTextureWithTexCoords(new Rect(x,a,852*sx,b-a),mainMenu,
                    new Rect(0,1-to/1846f,1,(to-from)/1846f));
            }
            if(e.type==EventType.Repaint) {
                Box(0,0,Screen.width,Screen.height,Ink);
                float sky=Mathf.Round(y+84*sy), ground=Mathf.Round(y+end*sy);
                GUI.DrawTextureWithTexCoords(new Rect(x,0,852*sx,sky),mainMenu,new Rect(0,1762f/1846,1,84f/1846));
                Strip(84,1005,84,first);
                Strip(1005,1449,first,history);
                // Extend the empty band above the helmet for the history entry.
                Strip(1449,1466,history,scores);
                Strip(1466,1591,scores,footer);
                // Move the two painted footer controls outward, stretching only the empty centre.
                float a=Mathf.Round(y+footer*sy), b=Mathf.Round(y+end*sy);
                void Footer(float u,float v,float left,float right) {
                    GUI.DrawTextureWithTexCoords(new Rect(x+left*sx,a,(right-left)*sx,b-a),
                        mainMenu,new Rect(u/852,136f/1846,(v-u)/852,119f/1846));
                }
                Footer(0,146,0,85); Footer(146,368,85,307);
                Footer(368,484,307,545);
                Footer(484,706,545,767); Footer(706,852,767,852);
                GUI.DrawTextureWithTexCoords(new Rect(x,ground,852*sx,Screen.height-ground),mainMenu,new Rect(0,0,1,136f/1846));
            }
            GUI.matrix=Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,new Vector3(sx,sy,1));
            if(e.type==EventType.Repaint) {
                if(!HasCheckpoint)
                    CutBox(new Rect(129,first+row+5,594,row-10),new Color(.06f,.07f,.16f,.56f),30);
                PixelPanel(new Rect(136,819,580,130),Rule,Night,8);
                DrawProfile(150,832);
                Box(475,840,3,88,Rule);
                if(HasCheckpoint && !resumeFailed) {
                    string chapter=journal.resumeChapter ?? "";
                    Text(484,834,222,54,chapter,FitLabel(chapter,214,30,true),Linen,true,true);
                    Text(484,886,222,46,$"第 {journal.resumeStep} 步",27,Gold,true);
                } else {
                    Text(484,844,222,80,resumeFailed?"无法读取存档":"暂无续玩进度",27,resumeFailed?Coral:Grey,true);
                }

                float cy=(history+scores)*.5f;
                Box(156,cy,98,4,Gold);
                Box(598,cy,98,4,Gold);
                Diamond(264,cy+2,13,Gold);
                Diamond(588,cy+2,13,Gold);
                Text(276,cy-44,300,94,"历史战绩",55,Night,true,true);
                Text(276,cy-49,300,94,"历史战绩",55,Hex(0xffd47b),true,true);
                BookIcon(337,footer+25,72);
                Text(411,footer+8,116,106,"战史",46,Night,true,true);
                Text(411,footer+4,116,106,"战史",46,Paper,true,true);
                if(journal.book.Unread()) { Disc(new Vector2(525,footer+24),11,Gold); Disc(new Vector2(525,footer+24),8,Red); }
            }
            if(e.type==EventType.MouseDown) pressed=default;
            if(MenuButton(262,showProfileButton?832:844,208,showProfileButton?50:80)) {
                ReplaceDialog(page:JournalPage.Settings);
                return;
            }
            if(MenuButton(126,first,600,row)) {
                ChooseProfession(NextSeed());
                return;
            }
            if(HasCheckpoint && MenuButton(126,first+row,600,row)) {
                resumeFailed=!ResumeCampaign();
                return;
            }
            if(MenuButton(126,first+2*row,600,row)) {
                ReplaceDialog(page:JournalPage.Custom);
                code=codeHint="";
            }
            if(MenuButton(144,history,564,scores-history)) {
                ReplaceDialog(page:JournalPage.History);
                historyPage=0;
                codeHint="";
            }
            if(MenuButton(144,scores,564,footer-scores)) { board=Board.Progress; ReplaceDialog(page:JournalPage.Scores); }
            if(MenuButton(68,footer,238,128)) ReplaceDialog(page:JournalPage.Settings);
            if(MenuButton(315,footer,222,128)) OpenChronicle();
            if(MenuButton(546,footer,238,128)) ReplaceDialog(page:JournalPage.Achievements);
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

        int professionSeed,cardGroupTab=-1;
        bool showUnlockItems;
        int unlockSelection;
        readonly System.Collections.Generic.List<Offer> unlockItems=new System.Collections.Generic.List<Offer>();
        StarterSet profession;
        static readonly StarterSet[] ProfessionOrder={StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield};
        static readonly string[] ProfessionNames={"骑兵","弓手","剑士","盾兵"};

        internal void ChooseProfession(int seed)
        {
            confirmReplacement=false;
            cardGroupTab=-1;
            showUnlockItems=false;
            professionSeed=seed;
            profession=campaign?.Profession ?? StarterSet.Cavalry;
            if(!journal.Unlocked(profession)) profession=StarterSet.Cavalry;
            ReplaceDialog(page:JournalPage.Profession);
            pressed=default;
        }

        internal void ConfirmProfession()
        {
            if(!journal.Unlocked(profession)) return;
            if(mainMenu) LeaveMenu();
            else CloseJournal();
            StartOfficialCampaign(professionSeed,profession);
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

        void SelectUnlockStage(int stage,bool items)
        {
            showUnlockItems=items;
            cardGroupTab=items && stage==CardGroup.Thresholds.Length ? 0 : stage;
            unlockSelection=0;
            unlockItems.Clear();
            if(!items) return;
            int need=CardGroup.Thresholds[cardGroupTab];
            for(int i=0;i<Battle.TreasureTitles.Length;i++) {
                var t=(Treasure)i;
                if(Campaign.WinsFor(t)==need && Campaign.FitsProfession(t,profession)) unlockItems.Add(new Offer(t,0));
            }
            for(int i=0;i<Battle.KitNames.Length;i++)
                if(Campaign.WinsFor((Kit)i)==need) unlockItems.Add(new Offer((Kit)i,0));
        }

        void UnlockItemsPanel(float y,string status)
        {
            int kits=0;
            for(int i=0;i<unlockItems.Count;i++) {
                var offer=unlockItems[i];
                bool selected=unlockSelection==i;
                float x=48+i%3*210,top=y+390+i/3*72;
                var rect=new Rect(x,top,202,64);
                Fill(rect,selected?Hex(0x335259):Panel);
                if(selected) Box(x,top,4,64,Jade);
                var icon=new Rect(x+10,top+8,48,48);
                if(offer.Equipment.HasValue) DrawTreasure(offer.Equipment.Value,icon);
                else { kits++; DrawKit(offer.Consumable.Value,icon); }
                string name=OfferName(offer);
                Text(x+58,top,142,64,name,FitLabel(name,136,24,true),selected?Gold:Paper,true,true);
                if(Click(rect)) unlockSelection=i;
            }
            Text(42,y+317,636,62,$"宝物 {unlockItems.Count-kits} 件  ·  锦囊 {kits} 种  ·  {status}",27,Linen,true,true);
            var current=unlockItems[unlockSelection];
            string source,effect;
            if(current.Equipment is Treasure item) {
                source=item==Treasure.JadeSeal?"荒院探井":item>=Treasure.BurnBoats?"军中立誓 · 本局不可丢弃":
                    item==Treasure.HeavyArmor || item==Treasure.MilitiaRoll?"军需官限定":"军需官、精英战与事件";
                effect=Battle.TreasureEffect(item,Campaign.Version);
            } else {
                source="锦囊 · 军需官、遭遇战与事件";
                effect=Battle.KitEffect(current.Consumable.Value,Campaign.Version);
            }
            Box(48,y+765,624,176,Panel);
            Box(48,y+765,4,176,Jade);
            string title=OfferName(current)+"  ·  "+source;
            Text(70,y+775,580,52,title,FitLabel(title,572,25,true),Gold,true,true);
            Lines(74,y+827,572,100,effect,24,Paper,true);
            Text(40,y+950,640,62,"点选查看效果。战役专属宝物仍按战果获得。",23,Grey,true);
        }

        void CardGroupsPanel(float y)
        {
            int wins=journal.Wins(profession);
            int job=System.Array.IndexOf(ProfessionOrder,profession);
            var groups=CardGroup.For(profession);
            SimpleHeading(y,"每个职业单独累计",ProfessionNames[job]+"解锁",$"守关 {wins}/{CardGroup.Limit} 胜");
            if(TabTitle(48,y+157,312,"卡牌",!showUnlockItems)) SelectUnlockStage(cardGroupTab,false);
            if(TabTitle(360,y+157,312,"宝物与锦囊",showUnlockItems)) SelectUnlockStage(cardGroupTab,true);
            int tabs=groups.Length+(showUnlockItems?0:1);
            float width=624f/tabs;
            for(int i=0;i<tabs;i++) {
                string label=i==groups.Length?"通用":i==0?"初始":CardGroup.Thresholds[i]+" 胜";
                if(TabTitle(48+i*width,y+232,width,label,i==cardGroupTab)) SelectUnlockStage(i,showUnlockItems);
            }
            bool shared=cardGroupTab==groups.Length;
            var group=shared?CardGroup.Shared:groups[cardGroupTab];
            int need=shared?0:CardGroup.Thresholds[cardGroupTab];
            string status=shared?"各职业通用":!journal.Unlocked(profession)?
                (need==0?"解锁职业后开放":$"解锁后守关 {need} 胜"):wins>=need?"已解锁":$"还需 {need-wins} 胜";
            if(showUnlockItems) UnlockItemsPanel(y,status);
            else UnlockCardsPanel(y,group,status);
            if(ActionButton(Left,y+1033,Span,"返回选择职业",false)) {
                cardGroupTab=-1;
                showUnlockItems=false;
            }
        }

        void UnlockCardsPanel(float y,CardGroup group,string status)
        {
            Text(50,y+317,620,58,$"{group.Name}  ·  {group.Cards.Length} 张  ·  {status}",29,Linen,true,true);
            for(int i=0;i<group.Cards.Length;i++) {
                var card=group.Cards[i];
                var rank=Battle.RankOf(card);
                string name=Battle.Cards[(int)card].Name;
                float x=48+i%3*210, top=y+390+i/3*62;
                Box(x,top,202,56,Hex(0x203247));
                Color color=rank==CardRank.Tian?Gold:rank==CardRank.Di?Hex(0xcdabff):rank==CardRank.Xuan?Jade:Grey;
                string tier=rank==CardRank.Tian?"天":rank==CardRank.Di?"地":rank==CardRank.Xuan?"玄":"黄";
                Text(x+4,top,40,56,tier,22,color,true,true);
                Text(x+44,top,150,56,name,FitLabel(name,146,24),Paper,true);
            }
            Box(Left,y+898,Span,2,Divider);
            Text(40,y+915,640,88,"守关获胜后，新牌加入可选范围，跨轮回保留。\n初始牌组不变，战役专属牌仍按战果解锁。",24,Paper,true);
        }

        void ProfessionPanel(float y)
        {
            if(cardGroupTab>=0) { CardGroupsPanel(y); return; }
            if(confirmReplacement) {
                SimpleHeading(y,"旧的回忆","确定出征？");
                Text(36,y+420,648,80,$"{journal.resumeChapter}  ·  第 {journal.resumeStep} 步",34,Gold,true,true);
                Text(36,y+506,648,76,"出征将替换上次游戏进度",31,Paper,true);
                if(ActionButton(Left,y+708,266,"返回",false)) confirmReplacement=false;
                if(ActionButton(352,y+708,300,"确定出征")) ConfirmProfession();
                return;
            }
            SimpleHeading(y,"本局游戏职业固定","选择职业");
            DrawProfile(342,y+28);
            ProfessionChoice(y,0,"蓄势冲锋",Hex(0x155358),TroopMesh.Rider(19),riderSheet);
            ProfessionChoice(y,1,"远射制敌",Hex(0x334574),TroopMesh.Archer(5),archerSheet);
            ProfessionChoice(y,2,"持剑连击",Hex(0x69343a),TroopMesh.Swordsman(5),infantrySheet);
            ProfessionChoice(y,3,"列盾护军",Hex(0x305147),TroopMesh.Shieldman(5),shieldSheet);
            string title,deck;
            int count;
            switch(profession) {
                case StarterSet.Archer:
                    title="把握射程，蓄力放箭";
                    count=9;
                    deck="攻击 ×5   防御 ×2   隐蔽 ×1   精准 ×1\n每战从牌库随机抽5张牌";
                    break;
                case StarterSet.Shield:
                    title="召唤盾兵，格挡反击";
                    count=10;
                    deck="攻击 ×3   防御 ×5   盾阵 ×1   盾兵召唤 ×1\n每战从牌库随机抽5张牌";
                    break;
                case StarterSet.Infantry:
                    title="积蓄剑意，连击破敌";
                    count=12;
                    deck="攻击 ×5   防御 ×5   看破一击 ×1   激昂 ×1\n每战从牌库随机抽5张牌";
                    break;
                default:
                    title="拉开距离，指挥骑兵冲锋";
                    count=13;
                    deck="出击 ×4     防御 ×4     骑兵队 ×2\n后撤 ×2     冲锋 ×1     随机抽5张牌";
                    break;
            }
            Text(48,y+610,624,74,title,31,Linen,true,true);
            int wins=journal.Wins(profession),stage=CardGroup.Stage(wins);
            int next=Mathf.Min(stage+1,CardGroup.Thresholds.Length-1);
            string progress=wins>=CardGroup.Limit?"守关奖励已全部解锁":
                $"守关 {wins}/{CardGroup.Thresholds[next]} 胜  ·  {CardGroup.For(profession)[next].Name}";
            Text(66,y+683,406,64,progress,25,Jade,true);
            if(Link(476,y+683,172,"查看解锁")) cardGroupTab=0;
            Box(58,y+750,604,2,Rule);
            Text(52,y+759,616,58,$"初始牌组  ·  {count} 张",25,Gold,true,true);
            Text(40,y+814,640,110,deck,26,Paper,true);
            bool unlocked=journal.Unlocked(profession);
            var target=profession;
            if(unlocked) foreach(var choice in ProfessionOrder)
                if(!journal.Unlocked(choice)) { target=choice; break; }
            if(!journal.Unlocked(target)) {
                string hint=target==StarterSet.Archer ? "通过第一关解锁弓手" :
                    target==StarterSet.Infantry ? $"进入第三关或累计过 {SwordUnlockActs} 关解锁剑士  ·  {journal.professionActs}/{SwordUnlockActs}" :
                    $"通关一次或累计过 {ShieldUnlockActs} 关解锁盾兵  ·  {journal.professionActs}/{ShieldUnlockActs}";
                Text(36,y+937,648,68,hint,FitLabel(hint,636,24,true),Jade,true,true);
            }
            if(ActionButton(Left,y+1033,216,"返回",false)) {
                DismissJournal();
                return;
            }
            if(!unlocked) Button(306,y+1033,346,80,"未解锁",false,false);
            else if(ActionButton(306,y+1033,346,"出征")) {
                if(HasCheckpoint && !LiveCampaign) confirmReplacement=true;
                else ConfirmProfession();
            }
        }

        void HistoryPanel(float y)
        {
            const int rows=5;
            int count=journal.runs.Count, pages=Mathf.Max(1,(count+rows-1)/rows);
            SimpleHeading(y,noStorage?"本次战绩":"最近 30 局","历史战绩",$"{historyPage+1} / {pages}");
            if(count==0) {
                Icon(Symbol.Book,360,y+462,128);
                Paragraph(36,y+562,648,128,"赢得首场遭遇战后，可以在这里回放本局。\n已有回放码？从「指定轮回」载入。",25,Paper);
            }
            for(int i=0;i<rows && historyPage*rows+i<count;i++) {
                var run=journal.runs[historyPage*rows+i];
                float row=y+175+i*135;
                Text(55,row,252,60,run.chapter+(run.archer?" · 弓手":run.shield?" · 盾兵":run.infantry?" · 剑士":""),run.archer || run.shield || run.infantry?24:29,Paper,false,true);
                Text(294,row,190,60,run.won?"已通关":$"第 {run.act} 关 {run.step} 步",23,Jade);
                string info=$"{WorldLabel(run.seed)}    军功 {run.earned}";
                Text(55,row+56,428,54,info,FitLabel(info,428,22),Grey);
                bool replayable=!string.IsNullOrEmpty(run.replayCode);
                if(DialogButton(492,row+17,172,78,replayable?Symbol.Replay:Symbol.Retry,replayable?"回放":"重玩")) {
                    if(LoadCode(replayable?run.replayCode:run.seed.ToString())) return;
                    codeHint="回放码无效，请在「指定轮回」输入平行世界编号。";
                }
                Box(48,row+125,624,2,Rule);
            }
            Text(28,y+850,664,62,codeHint!=""?codeHint:count>0?"解锁职业后可接管回放。重玩会回到同一平行世界。":"",23,Jade,true);
            if(pages>1) {
                if(Button(60,y+924,284,72,"上一页",false,historyPage>0)) historyPage--;
                if(Button(376,y+924,284,72,"下一页",false,historyPage+1<pages)) historyPage++;
            }
            if(!string.IsNullOrEmpty(journal.lastDefeat)) {
                if(ActionButton(Left,y+1033,262,JournalBack,false)) { CloseJournal(); return; }
                if(ActionButton(348,y+1033,304,"上次战败") && !OpenSharedReport(journal.lastDefeat,false))
                    codeHint="战报无效或版本不符";
            } else if(DialogButton(152,y+1033,416,90,Symbol.Back,JournalBack,true)) CloseJournal();
        }

        void CustomPanel(float y)
        {
            SimpleHeading(y,WorldReplayTitle,"指定轮回");
            Text(Left,y+188,Span,60,"输入平行世界编号从头开始，或粘贴回放码。",24,Paper,true);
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
            Text(Left,y+882,Span,68,codeHint!=""?codeHint:"平行世界编号范围  0 至 2147483647",24,codeHint!=""?Coral:Grey,true);
            if(ActionButton(Left,y+1033,256,JournalBack,false)) { CloseJournal(); return; }
            if(ActionButton(348,y+1033,304,"载入") && !LoadCode(code))
                codeHint=InvalidWorldCode;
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
                Text(38,y+997,644,32,progress,21,Gold,true);
            }
            SimpleHeading(y,noStorage?"仅本次生效":"本机记录",honorPage==3?"夷陵之战":honorPage==2?"潼关与碧蹄馆":honorPage==1?"土木堡":"成就",$"{unlocked} / 20");
            if(DialogButton(60,y+1033,276,90,Symbol.Back,JournalBack,true)) { honorPage=0; CloseJournal(); }
            if(Button(356,y+1033,304,90,honorPage==3?"基础成就  1 / 4":honorPage==2?"夷陵之战  4 / 4":honorPage==1?"潼关与碧蹄馆 3 / 4":"土木堡  2 / 4")) honorPage=(honorPage+1)%4;
        }
    }
}
