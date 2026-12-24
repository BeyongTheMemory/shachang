using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        enum Symbol { Deck, Add, Skip, Replay, Back, Copy, Retry, Load, Flag, Defeat, Victory, Map, Check, Compass, Horse, Book }
        Texture2D dialogs => PixelSheet("Dialogs");
        Texture2D landscapes => PixelSheet("QLandscapes");
        Texture2D bannerShade;
        Font titleFont;
        enum SceneStrip { Victory, Rain, Camp, Fortress }
        const float Left=68, Span=584;
        const string WorldReplayTitle="平行世界与回放";
        const string RetryWorld="再战当前平行世界", NewRunLabel="新的轮回";
        const string InvalidWorldCode="平行世界编号或回放码无效，请检查后重试";
        static string WorldLabel(int number) => $"平行世界 {number}";
        static void Scrim(float h) => Box(0,0,Width,h,new Color(.012f,.035f,.09f,.73f));

        // The scroll and horse extend across the nominal cell boundaries.
        // Keep the transparent padding out of the fit, preserving each silhouette.
        static readonly Rect[] symbols={
            new Rect(17,56,307,235), new Rect(365,41,233,262), new Rect(653,72,253,204), new Rect(932,48,310,262),
            new Rect(30,355,264,244), new Rect(344,353,253,256), new Rect(652,351,251,258), new Rect(961,342,271,269),
            new Rect(12,632,303,293), new Rect(316,665,299,240), new Rect(619,633,304,301), new Rect(939,661,304,243),
            new Rect(20,961,274,264), new Rect(336,942,237,290), new Rect(586,960,340,259), new Rect(939,970,304,269)
        };
        void Icon(Symbol symbol,float cx,float cy,float size)
        {
            Rect src=symbols[(int)symbol];
            float scale=size/Mathf.Max(src.width,src.height);
            float w=scale*src.width,h=scale*src.height;
            GUI.DrawTextureWithTexCoords(new Rect(cx-w/2,cy-h/2,w,h),dialogs,
                new Rect(src.x/1254,1-src.yMax/1254,src.width/1254,src.height/1254));
        }


        void DialogFrame(Rect r)
        {
            CutBox(new Rect(r.x-4,r.y-3,r.width+8,r.height+13),Hex(0x070f1b),12);
            PixelPanel(r,Gold,Night,9);
        }

        float Window(float h,float w=652)
        {
            float y=Mathf.Round((height-h)/2);
            DialogFrame(new Rect((Width-w)/2,y,w,h));
            return y;
        }

        void Title(Rect r,string label,int size,Color color,bool center=false)
        {
            style.font=titleFont;
            style.fontSize=size;
            style.fontStyle=FontStyle.Normal;
            style.normal.textColor=color;
            style.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
            GUI.Label(r,label,style);
            style.font=body;
        }

        void Caption(float x,float y,string text)
        {
            Box(x,y+9,8,21,Hex(0xe15a42));
            Text(x+18,y,456,38,text,22,Paper,false,true);
        }

        void Banner(float y,SceneStrip scene,string caption,string label)
        {
            if(!bannerShade) {
                bannerShade=new Texture2D(64,1,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
                for(int i=0;i<64;i++) {
                    Color shade=Hex(0x0a1429);
                    shade.a=.9f*(1-Mathf.SmoothStep(0,1,i/42f));
                    bannerShade.SetPixel(i,0,shade);
                }
                bannerShade.Apply();
            }
            Rect r=new Rect(37,y+4,646,160);
            if(scene==SceneStrip.Victory && (campaign?.Infantry==true || campaign?.Shield==true || campaign?.Archer==true)) {
                // The right third of the original sunset contains the mounted hero.
                GUI.DrawTextureWithTexCoords(r,landscapes,new Rect(.005f,.785f,.685f,.17f));
                if(campaign.Archer) DrawArcher(new Rect(476,y+11,184,151),5);
                else if(campaign.Shield) DrawShieldman(new Rect(476,y+11,184,151),5);
                else DrawSwordsman(new Rect(476,y+11,184,151),5);
            } else GUI.DrawTextureWithTexCoords(r,landscapes,new Rect(0,.753f-.25f*(int)scene,1,.244f));
            GUI.DrawTexture(r,bannerShade);
            Caption(Left,y+29,caption);
            Title(new Rect(Left,y+62,536,82),label,Mathf.Min(54,406/label.Length),Linen);
            Box(36,y+163,648,2,Hex(0xb0905b));
            Diamond(360,y+164,9,Night);
            Diamond(360,y+164,6,Gold);
        }

        static void Diamond(float x,float y,float size,Color color)
        {
            // Decorative rotations must not remap the pointer during button input.
            if(Event.current.type!=EventType.Repaint) return;
            var saved=GUI.matrix;
            GUI.matrix=saved*Matrix4x4.TRS(new Vector2(x,y),Quaternion.Euler(0,0,45),Vector3.one);
            Box(-size/2,-size/2,size,size,color);
            GUI.matrix=saved;
        }

        void SimpleHeading(float y,string sub,string title,string extra=null)
        {
            Box(37,y+8,646,144,Hex(0x203247));
            Caption(Left,y+22,sub);
            Title(new Rect(Left,y+55,520,74),title,44,Linen);
            if(extra!=null) Text(482,y+32,176,90,extra,28,Gold,true,true);
            Box(36,y+152,648,2,Hex(0x856e4c));
        }

        bool ActionButton(float x,float y,float w,string label,bool primary=true)
        {
            var r=new Rect(x,y,w,80);
            bool hover=r.Contains(Event.current.mousePosition);
            ButtonFace(r,primary?(hover?Hex(0xd65339):Red):(hover?Rule:Panel),primary,true);
            int size=Mathf.Min(29,(int)(w-(primary?85:28))/label.Length);
            if(primary) {
                float dx=label.Length*size*.5f+23;
                Diamond(x+w/2-dx,y+38,8,Gold);
                Diamond(x+w/2+dx,y+38,8,Gold);
            }
            Text(x,y-2,w,78,label,size,primary?Color.white:Paper,true,true);
            return Click(r);
        }

        bool Link(float x,float y,float w,string label)
        {
            var r=new Rect(x,y,w,64);
            Text(x,y,w-18,64,label,24,Gold,true,true);
            for(int i=-3;i<=3;i++) Box(x+w-10-Mathf.Abs(i)*2,y+31+i*2,4,3,Gold);
            return Click(r);
        }

        bool TabTitle(float x,float y,float w,string label,bool selected)
        {
            Text(x,y,w,74,label,26,selected?Gold:Grey,true,true);
            Box(x,y+72,w,2,Divider);
            if(selected) Box(x+w*.23f,y+70,w*.54f,4,Gold);
            return Click(new Rect(x,y,w,74));
        }

        void Lines(float x,float y,float w,float h,string label,int size,Color color,bool center=false)
        {
            style.wordWrap=true;
            style.font=LabelFont(label);
            style.fontStyle=FontStyle.Normal;
            style.fontSize=size;
            var content=new GUIContent(Dialogue(label));
            while(style.fontSize>17 && style.CalcHeight(content,w)>h) style.fontSize--;
            Text(x,y,w,h,label,style.fontSize,color,center);
            style.wordWrap=false;
        }

        void Stat(int column,float y,string label,string value,bool warning=false)
        {
            float x=Left+column*195;
            if(column>0) Box(x,y+4,2,78,Divider);
            Text(x,y,194,37,label,23,Grey,true);
            Text(x,y+37,194,54,value,Mathf.Min(34,184/value.Length),warning?Coral:Paper,true,true);
        }

        void OnDestroy()
        {
            ReleaseFinalArt();
            if(routeDisc) Destroy(routeDisc);
            if(greyMarks) Destroy(greyMarks);
            if(greySymbols) Destroy(greySymbols);
            if(mapGrey) Destroy(mapGrey);
            PixelSheets.Clear();
            SetProfileButton(default);
            ReleaseNameResources();
#if UNITY_WEBGL && !UNITY_EDITOR
            if(journalPage==JournalPage.Settings) ShachangCloseName();
#endif
            if(playerAvatar) Destroy(playerAvatar);
            if(bannerShade) Destroy(bannerShade);
            foreach(var frame in cardFrames) if(frame.Border) Destroy(frame.Border);
        }

        void SmallCard(Card card,Rect art,bool chosen=false,bool innate=false,bool retained=false)
        {
            var frame=FrameFor(card);
            var move=DisplayedCard(card);
            float x=art.x,y=art.y,w=art.width;
            var cell=new Rect(x-3,y-3,w+6,art.height+60);
            Fill(cell,frame.Dark);
            DrawCardArt(card,art);
            DrawNameplate(card,new Rect(x,art.yMax,w,54));
            DrawRankBorder(card,cell);
            if(!move.Unplayable) {
                int cost=game?.BaseCost(card)??move.Cost;
                PixelPanel(new Rect(x+3,y+3,38,40),Gold,Night,4);
                Text(x+3,y+3,38,40,cost.ToString(),28,Paper,true,true);
            }
            if(chosen) {
                HandFrame(cell,3,Jade);
                Box(art.xMax-39,y+3,36,36,Gold);
                Icon(Symbol.Check,art.xMax-21,y+21,31);
            }
            float traitY=art.yMax-(IsAbility(card)?71:39);
            if(innate) KeywordBadge(x+5,traitY);
            if(retained) KeywordBadge(art.xMax-61,traitY,true);
            string name=card==Card.MassCharge ? "骑兵队\n冲锋！" : move.Name;
            int size=move.Name.Length>5 ? 20 : Mathf.Min(26,(int)(w-17)/move.Name.Length);
            Text(x+6,art.yMax-2,w-12,52,name,size,frame.Title,true,true);
        }

        void RewardPanel(string headline)
        {
            float y=Window(HasDrops?1198:1088);
            string caption=game.DeliveredLetter?"家书送达  ·  军功 +60":"战报  ·  "+RoomName(campaign.Current);
            if(campaign.ChapterCard.HasValue) caption="战果  ·  可选「"+Cards[(int)campaign.ChapterCard.Value].Name+"」";
            if(game.HeldSummit && campaign.SummitOffersUnyielding) caption="撤离山顶  ·  可选「不屈」";
            if(game.ScoutPursuit) caption=game.ScoutResult;
            if(game.ScriptedEncounter && !game.DeliveredLetter) caption=game.EncounterResult;
            Banner(y,SceneStrip.Victory,caption,campaign.Current==Room.Elite?"大获全胜":headline);
            BookBanner(y);
            if(game.Yiling) Text(Left,y+176,Span,84,YilingReport+
                (campaign.SevenChargesReward?"\n「七进七出」本局选取后入库":""),
                23,Gold,true);
            else if(campaign.CurrentRescue!=YilingTeam.None) Text(Left,y+176,Span,84,
                campaign.PairedRescues ? campaign.RescueLabel(campaign.CurrentRescue)+"归队 · 已接应 "+campaign.RescueCount+"/6" :
                Campaign.RescueNames[(int)campaign.CurrentRescue]+"已接应 · "+campaign.TeamSupply(campaign.CurrentRescue),24,Jade,true);
            else if(game.Wujiang) Text(Left,y+176,Span,84,RiverSummary,23,Gold,true);
            else if(ChangpingVictory is string reportText) Lines(Left,y+176,Span,84,reportText,25,Gold,true);
            else if(game.JinGeneral) Lines(Left,y+176,Span,84,NorthReport,24,Gold,true);
            else if(game.ZhangHe && campaign.Jieting) Lines(Left,y+176,Span,84,StreetReport,23,Gold,true);
            else if(game.Bitiguan) Lines(Left,y+176,Span,84,BitiRollCall,24,Gold,true);
            else if(game.Tumu) Text(Left,y+176,Span,84,TumuSummary,23,Gold,true);
            else if(game.Tongguan) PassReport(y+176,84,PassEnding);
            else if(game.Mobei) {
                if(game.SealedSummit) HoldItem(new Rect(Left,y+176,Span,84),new Offer(Treasure.ChampionSeal,0));
                Lines(Left,y+176,Span,84,game.SealedSummit && !campaign.Owns(Treasure.ChampionSeal)?"封狼居胥 · 未带走冠军侯印":game.SealedSummit?$"霍去病赠你冠军侯印。每战首次打出\n{ChargeCardLabel}时，保留距离并抽1张牌。":BeyondSummit,25,Gold,true);
            } else if(game.LiMu) {
                if(game.HuanSurvived) HoldItem(new Rect(Left,y+176,Span,84),new Offer(Treasure.RavenWhistle,0));
                Lines(Left,y+176,Span,84,YianReport(),23,game.HuanSurvived || campaign.EarnsMountedArchery?Gold:Paper,true);
            } else {
                Coin(Left,y+197,40);
                Text(121,y+180,282,72,"军功 +"+campaign.Reward,31,Gold,false,true);
                if(game.ScoutPursuit)
                    Text(304,y+176,360,84,game.ScoutEscapes==0 ? "无人逃脱" :
                        $"军机泄露\n后续 {campaign.ScoutPenaltyBattles} 战开局阵势 −1",
                        23,game.ScoutEscapes==0 ? Jade : Coral,true,true);
                else if(campaign.EarnedBulwark)
                    Text(304,y+176,360,84,"下一战阵势 +1\n「万夫莫开」已加入牌库",23,Gold,true,true);
                else if(campaign.EarnedLastStand)
                    Text(304,y+176,360,84,"下一战阵势 +1\n「死战不退」已加入牌库",23,Gold,true,true);
                else if(game.StolenCard.HasValue)
                    Text(330,y+180,326,72,"追回「"+game.StolenName+"」",24,Jade,true);
                else if(campaign.Current==Room.Elite) {
                    Tile(new Rect(436,y+202,34,34),marks,9);
                    Text(476,y+180,195,72,"下一战阵势 +1",25,Jade,false,true);
                }
            }
            if(HasDrops) {
                Box(Left,y+263,Span,2,Divider);
                DrawDrops(y+277);
                y+=110;
            }
            Box(Left,y+263,Span,2,Divider);
            var group=campaign.NewGroup;
            if(group!=null) {
                string unlocked=Campaign.HasItemProgress(campaign.RulesVersion) ?
                    $"解锁「{group.Name}」及宝物、锦囊" : $"解锁「{group.Name}」· {group.Cards.Length} 张";
                Text(Left,y+269,380,42,unlocked,FitLabel(unlocked,376,25,true),Jade,false,true);
                Text(Left,y+311,364,42,"选一张加入牌库",24,Paper);
            } else Text(Left,y+280,364,74,"选一张加入牌库",30,Paper,false,true);
            if(!Replaying && Link(458,y+285,194,$"牌库 · {campaign.Deck.Count} 张")) OpenRunDeck();
            for(int i=0;i<campaign.CardRewards.Count;i++) {
                Card card=campaign.CardRewards[i];
                bool chosen=selectedReward==i;
                bool five=campaign.CardRewards.Count==5;
                float w=five?108:137;
                float x=Left+(five?(Span-w)/4:149)*i;
                var art=new Rect(x,y+(chosen?378:388),w,w);
                SmallCard(card,art,chosen);
                int owned=0;
                foreach(var copy in campaign.Deck) if(copy==card) owned++;
                bool fresh=group!=null && CardGroup.WinsFor(card)==campaign.CardWins;
                Text(x,y+588,w,46,fresh?"新解锁":owned==0?"未拥有":$"已有 {owned} 张",21,fresh?Jade:chosen?Gold:Grey,true);
                if(!Replaying && CardClick(new Rect(x,art.y,w,250),card)) PreviewReward(i);
            }
            Card current=campaign.CardRewards[selectedReward];
            var pick=DisplayedCard(current);
            Box(Left,y+653,Span,192,Hex(0x203247));
            Box(Left,y+653,4,192,Gold);
            bool grants=campaign.GrantsUnyielding(current);
            Text(92,y+662,398,58,grants ? pick.Name+" · 另获「不屈」" : pick.Name,grants?25:31,Gold,false,true);
            Tile(new Rect(507,y+675,34,34),items,15);
            Text(551,y+662,100,58,game.BaseCost(current)+" 粮草",24,Paper);
            Lines(92,y+720,538,115,pick.Detail,25,Paper);
            if(Replaying) {
                if(ActionButton(Left,y+880,Span,WatchOnly?"返回主菜单":"接管回放")) StopReplay();
                return;
            }
            if(ActionButton(Left,y+880,198,campaign.SkipBonus?"跳过 +10":"跳过",false)) { ContinueRoute(); return; }
            if(ActionButton(284,y+880,368,"加入牌库")) { ClaimReward(); return; }
            Box(Left,y+989,Span,2,Divider);
            Text(Left,y+1000,Span,64,$"第 {campaign.Act} 关 · {campaign.Step}/{RouteMap.Steps} 步    军功 {campaign.Merit}",22,Grey,true);
        }

        int helpTab;
        static readonly string[] helpTitles={"战斗要点","出牌规则","骑兵与距离"};
        static readonly string[] rules={"胜利条件","粮草与手牌","弃牌与洗牌","士气、阵势与行动","骑兵队","距离与伤害","操作"};
        static readonly int[][] helpRows={new[]{0,1,3},new[]{6,2,1},new[]{4,5}};

        void HelpPanel(string[] tips)
        {
            float y=Window(1060);
            Banner(y,SceneStrip.Fortress,(campaign?.ActName??"街亭")+"  ·  第 "+game.Round+" 轮","军略");
            for(int i=0;i<3;i++)
                if(TabTitle(Left+i*195,y+182,195,game.Archer && i==2?"弓手与距离":game.Shield && i==2?"盾阵与援军":game.Infantry && i==2?"剑士连击":helpTitles[i],helpTab==i)) helpTab=i;
            float top=y+276;
            foreach(int i in helpRows[helpTab]) {
                float h=i==0?244:199;
                if(i==0) {
                    Box(Left,top,Span,h,Hex(0x203247));
                    Box(Left,top,4,h,Gold);
                }
                var icon=new Rect(80,top+24,58,58);
                switch(i) {
                    case 0: Tile(icon,marks,2); break;
                    case 1: Tile(icon,items,0); break;
                    case 2: Tile(icon,marks,11); break;
                    case 3: Tile(icon,marks,8); break;
                    case 4: if(game.Archer) DrawArcher(icon,2); else if(game.Shield) DrawShieldman(icon,4); else if(game.Infantry) DrawSwordsman(icon,4); else Icon(Symbol.Horse,109,top+53,58); break;
                    case 5: if(game.Archer) DrawArcher(icon,5); else if(game.Shield) DrawShieldBearer(icon,5); else Tile(icon,marks,13); break;
                    case 6: Icon(Symbol.Deck,109,top+53,56); break;
                }
                Text(155,top+15,480,49,game.Archer && (i==4 || i==5) ? (i==4?"距离与伤害":"隐蔽与精准") : game.Shield && (i==4 || i==5) ? (i==4?"盾阵":"盾兵召唤") : game.Infantry && i>=4 && i<=5 ? (i==4?"连击与剑意":"闪避") : rules[i],28,Gold,false,true);
                string tip=tips[i];
                if(i==0 && game.BreakCampOrder) tip=game.Round<=3?"第三轮敌军行动前击破三营可过关，无击杀奖励。也可击败廉颇。":"粮车进寨，须击败廉颇。";
                if(i==0 && game.LimitedMarch) tip="第四轮敌军行动结束前击败金兀术。逾期班师，随机失去一件可失宝物，无选牌。";
                Lines(155,top+60,480,h-74,tip.Replace("，\n","，"),i==0 && (game.Yongwang || game.Wujiang)?20:24,Paper);
                top+=h;
                Box(Left,top,Span,2,Divider);
            }
            if(ActionButton(Left,y+944,Span,"返回战场")) CloseDialog();
        }

        void KitConfirmation()
        {
            var kit=game.Bag[selectedKit];
            float y=PanelTop-76;
            Box(0,y,Width,76,Panel);
            Box(0,y,Width,3,Gold);
            DrawKit(kit,new Rect(14,y+5,66,66));
            Text(84,y,155,76,KitNames[(int)kit],30,Gold,true,true);
            Box(247,y+14,2,48,Rule);
            string effect=kit==Kit.LastStand ? KitPrompt(kit) : KitEffect(kit,DisplayVersion);
            if(kit==Kit.Windfall && game.Bag.Count==BagCapacity) effect="袋满只能收下 1 个锦囊";
            Paragraph(260,y,448,76,effect,kit==Kit.LastStand?23:26,Paper);
        }

        void KitReceipt(float bottom)
        {
            float y=bottom-100;
            PixelPanel(new Rect(56,y,608,90),Jade,Night,8);
            DrawKit(usedKit.Value,new Rect(68,y+5,80,80));
            Text(158,y+3,490,38,"已使用 · "+KitNames[(int)usedKit.Value],23,Jade,false,true);
            string result=usedKit==Kit.LastStand ? KitPrompt(usedKit.Value) : notice;
            Text(158,y+38,490,46,result,usedKit==Kit.LastStand?19:FitLabel(result,490,27,true),Paper,false,true);
        }

        // Keep the bottom row in the usual hand position. No two choices share a hit area.
        const float KitRowHeight=270;
        internal Rect DiscardSlot(int index)
        {
            int count=game.Hand.Count;
            int first=count>HandSize ? (count+1)/2 : 0;
            bool upper=index<first;
            int column=upper ? index : index-first;
            int columns=upper ? first : count-first;
            return new Rect(290+(column-(columns-1)*.5f)*144,HandTop+5-(upper?KitRowHeight:0),140,244);
        }

        int DiscardHit(Vector2 point)
        {
            for(int i=0;i<game.Hand.Count;i++) {
                Rect r=DiscardSlot(i);
                // Include the raised edge without making a stationary drag lose its target.
                if(i==(dragging?hoverCard:KitDiscard)) r.yMin-=10;
                if(r.Contains(point)) return i;
            }
            return -1;
        }

        void DiscardPicker()
        {
            float y=PanelTop-208-(game.Hand.Count>HandSize?KitRowHeight:0);
            Box(0,0,Width,y,new Color(.025f,.045f,.10f,.56f));
            Box(0,y,Width,height-y,Night);
            Box(0,y,Width,144,Panel);
            Box(0,y,Width,4,Gold);
            var kit=game.Bag[selectedKit];
            DrawKit(kit,new Rect(44,y+10,124,124));
            CutBox(new Rect(192,y+27,86,42),Gold);
            Text(192,y+27,86,42,"锦囊",25,Ink,true,true);
            Text(296,y+13,400,66,KitNames[(int)kit],39,Linen,false,true);
            int draw=Mathf.Min(3,HandLimit-game.Hand.Count+1);
            string effect=draw<3 ? $"弃 1 张手牌，最多抽 {draw} 张牌" : "弃 1 张手牌，抽 3 张牌";
            Text(192,y+73,515,54,effect,28,Paper,false,true);

            int pick=dragging ? hoverCard : KitDiscard;
            string hint=dragging ? "拖到要弃掉的手牌上" : "请选择要弃掉的手牌";
            if(pick>=0) hint=(dragging?"松开弃掉":"将弃掉")+"「"+DisplayedCard(game.Hand[pick]).Name+"」";
            Color accent=pick>=0 ? Jade : Gold;
            Box(46,y+174,100,2,Rule);
            Box(574,y+174,100,2,Rule);
            Text(148,y+144,424,62,hint,FitLabel(hint,418,28,true),accent,true,true);
            for(int i=0;i<game.Hand.Count;i++) {
                Rect r=DiscardSlot(i);
                bool chosen=i==pick;
                if(chosen) r.y-=10;
                PaintCardFace(game.Hand[i],r,r.width,chosen,true,handIndex:i);
                if(chosen) {
                    HandFrame(r,5,Jade);
                    CheckMark(new Vector2(r.center.x,r.y+8),19);
                } else if(pick>=0) Fill(r,new Color(.04f,.08f,.16f,.38f));
            }
        }

        void WorldFooter(float top,bool showMenu=false)
        {
            Box(Left,top,Span,2,Divider);
            if(showMenu) {
                if(Link(Left,top+12,183,"返回主菜单")) { OpenMenu(); return; }
            } else Text(Left,top+12,372,64,WorldLabel(campaign?.Seed??game.Seed),23,Grey);
            if(Link(436,top+12,216,WorldReplayTitle)) OpenReplayTools();
        }

        string RunCaption => campaign==null?"街亭  ·  单场战斗":$"{campaign.ActName}  ·  第 {campaign.Act} 关";

        void RestartPanel()
        {
            float y=Window(928);
            Banner(y,SceneStrip.Camp,RunCaption,"重新出发？");
            Text(Left,y+198,Span,59,"重开将舍弃当前进度",31,Paper,true,true);
            Text(Left,y+262,Span,45,campaign==null?"本场战斗将从头开始。":"本局获得的卡牌、宝物和军功都会清空。",23,Grey,true);
            if(campaign!=null) {
                Stat(0,y+336,"行军",campaign.Step+" / "+RouteMap.Steps);
                Stat(1,y+336,"军功",campaign.Merit.ToString());
                Stat(2,y+336,"牌库",campaign.Deck.Count+" 张");
            } else BattleStats(y+336);
            for(int i=0;i<2;i++) {
                float top=y+456+i*121;
                Box(Left,top,Span,2,Divider);
                Icon(i==0?Symbol.Retry:Symbol.Flag,98,top+60,51);
                Text(145,top+13,350,49,i==0?RetryWorld:NewRunLabel,28,Paper,false,true);
                Text(145,top+61,380,44,i==0?"从本局起点重新出发":"随机生成一条新路线",23,Grey);
                if(Link(553,top+28,99,"重开")) { NewRun(i==0); return; }
            }
            Box(Left,y+698,Span,2,Divider);
            if(ActionButton(Left,y+732,268,"返回主菜单",false)) { OpenMenu(); return; }
            if(ActionButton(356,y+732,296,"继续本局")) CloseDialog();
            WorldFooter(y+835);
        }

        void NewRun(bool retry)
        {
            if(!retry) ChooseProfession(NextSeed());
            else if(campaign!=null && !journal.Unlocked(campaign.Profession)) ChooseProfession(campaign.Seed);
            // A fresh attempt keeps the seed and profession. Only playback uses recorded rules.
            else if(campaign!=null && playbackRun && HasCheckpoint) ChooseProfession(campaign.Seed);
            else if(campaign!=null) StartOfficialCampaign(campaign.Seed,campaign.Profession);
            else StartBattle(game.Seed);
        }

        void BattleStats(float y)
        {
            var foe=game.Leaderless?game.Center:game.Boss;
            Stat(0,y,game.Leaderless?"敌军":"敌方主将",foe.Name);
            Stat(1,y,"敌军生命",game.FinalBoss?"？":foe.Health.ToString());
            Stat(2,y,"我方生命",game.Health.ToString(),game.Health<=0);
        }

        void ResultPanel(string headline,string reason,bool next)
        {
            bool won=game?.State==Phase.Held || campaign?.Recalled==true;
            float y=Window(Replaying?622:752);
            string caption=game!=null?"战报  ·  第 "+game.Round+" 轮":"战报  ·  "+campaign.ActName;
            if(game?.EscortingLetter==true)
                caption=game.DeliveredLetter?"家书送达  ·  军功 +60":"道路未通  ·  木匣已交还驿站";
            Banner(y,won?SceneStrip.Victory:SceneStrip.Rain,caption,headline);
            BookBanner(y);
            if(game?.Bitiguan==true) BitiReport(y+181,reason);
            else if(game?.Tongguan==true) PassReport(y+181,127,reason);
            else Lines(Left,y+181,Span,127,reason,27,Paper,true);
            if(game!=null && !won && !next) BattleStats(y+328);
            else if(campaign!=null) {
                Stat(0,y+328,"关卡",campaign.Act+" / "+Campaign.Acts);
                Stat(1,y+328,"行军",campaign.Step+" / "+RouteMap.Steps);
                Stat(2,y+328,"军功",campaign.Merit.ToString());
            } else BattleStats(y+328);
            Box(Left,y+449,Span,88,Hex(0x203247));
            Box(Left,y+449,4,88,Hex(0x668094));
            string note=FinalRoomReport?"三关告捷，整军后进入终战。":campaign?.Complete==true?"三关行军结束，可复制回放码重温本局。":
                game?.Report??"";
            if(game?.ScoutPursuit==true && game.State==Phase.Escaped)
                note=$"军机泄露 · 后续 {campaign.ScoutPenaltyBattles} 战开局阵势 −1";
            Lines(88,y+452,544,82,note,23,Paper,true);
            if(Replaying) {
                if(ActionButton(Left,y+542,Span,WatchOnly?"返回主菜单":"接管回放")) StopReplay();
                return;
            }
            if(FinalRoomReport) {
                if(ActionButton(Left,y+564,Span,"进入终战")) BeginFinal();
                return;
            }
            if(next) {
                string action=campaign.FightingXuHuang?"迎战吕蒙":campaign.Current==Room.Boss?"进入下一关":"继续行军";
                if(ActionButton(Left,y+564,Span,action)) { ContinueRoute(); return; }
            } else {
                if(ActionButton(Left,y+564,260,NewRunLabel,false)) { NewRun(false); return; }
                if(ActionButton(346,y+564,306,RetryWorld)) { NewRun(true); return; }
            }
            WorldFooter(y+662,!next);
        }

        void CodeField(float top,float width)
        {
            if(inputStyle==null) {
                inputStyle=new GUIStyle {
                    font=body,fontSize=24,alignment=TextAnchor.MiddleLeft,clipping=TextClipping.Clip,
                    padding=new RectOffset(14,14,0,0)
                };
                inputStyle.normal.textColor=inputStyle.focused.textColor=Paper;
            }
            Box(Left,top,width,80,Rule);
            Box(Left+2,top+2,width-4,76,Hex(0x0c1626));
            GUI.SetNextControlName("replayCode");
            code=GUI.TextField(new Rect(Left+2,top+2,width-4,76),code,RunAction.MaxCodeLength,inputStyle);
            if(code.Length==0 && GUI.GetNameOfFocusedControl()!="replayCode")
                Text(86,top+2,width-34,76,"输入平行世界编号或粘贴回放码",23,Grey);
        }

        void ReplayPanel()
        {
            float y=Window(837);
            int seed=campaign?.Seed??game.Seed;
            Banner(y,SceneStrip.Camp,campaign==null?"街亭  ·  单场战斗":ProgressLabel,WorldReplayTitle);
            Text(Left,y+202,358,42,"平行世界编号",23,Grey);
            Text(Left,y+241,358,65,seed.ToString(),39,Gold,false,true);
            if(Link(508,y+222,144,"复制编号")) codeHint=CopyWorldNumber(seed);
            Box(Left,y+331,Span,2,Divider);
            Icon(Symbol.Replay,101,y+399,66);
            Text(157,y+349,290,50,"本局回放",28,Paper,false,true);
            Text(157,y+397,290,41,"重现这局的操作",23,Grey);
            if(Link(480,y+367,172,"复制回放码")) {
                GUIUtility.systemCopyBuffer=campaign?.ReplayCode??game.ReplayCode;
                codeHint="已复制回放码";
            }
            Box(Left,y+467,Span,2,Divider);
            Text(Left,y+494,Span,53,"载入对局",26,Paper,false,true);
            CodeField(y+563,434);
            if(ActionButton(520,y+563,132,"载入",false)) {
                if(LoadCode(code)) return;
                codeHint=InvalidWorldCode;
            }
            Text(Left,y+652,Span,49,codeHint.Length>0?codeHint:"载入后会替换当前进度。",23,codeHint.Length>0?Jade:Grey);
            string back=ShowingMap?"返回行军图":
                game?.State==Phase.Command?"返回战场":game==null && campaign?.Recalled!=true?"继续本局":"返回战报";
            if(ActionButton(Left,y+723,Span,back)) CloseDialog();
        }
    }
}
