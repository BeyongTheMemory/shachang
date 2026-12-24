using System.Collections.Generic;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // Only the invitation sets FirstMarch. A shared world number is not a tutorial.
        // Derive the current move from the real encounter, never from an action script.
        [System.Flags]
        enum Guide {
            FirstMarch=1, Welcomed=2, Inspected=4, Discard=8, Draw=16,
            Legend=32, Done=64, EnemyInspected=128
        }
        Guide guide;
        bool askingSkip, pickedReward;
        float grainUntil;
        int grainBefore, drawBefore, discardBefore, discardAtPlay;
        bool Learned(Guide flag) => (guide & flag)!=0;
        bool FirstMarch => Learned(Guide.FirstMarch) && campaign?.Act==1 && !Replaying && !playbackRun;
        bool Guiding => FirstMarch && !Learned(Guide.Done) && campaign.Row<=4;
        bool FirstReward => FirstMarch && campaign.Row==1 && game?.State==Phase.Held && campaign.CardRewards.Count>0;

#if SHACHANG_WECHAT && !UNITY_EDITOR
        // Both answers lead to the same march. Keep predictions local to this
        // invitation, never roll a reward or visit a room to discover its art.
        static readonly string[] invitationArt={"QFields","Chibi","QMap","Marks","Dialogs","RouteClouds"};
        static readonly string[] firstFightArt={"QStories","QFields","Chibi","QMap","Marks","Dialogs","RouteClouds",
            "QCommand","Items","EnemyHits","QMotion","BattleFx"};
        static readonly string[] firstLootArt={"QLandscapes","QCardsA","QCardsB","CavalrySupport"};
        static readonly string[] firstStrikeArt={"QCommand","Chibi","QFields","Items","QMotion","BattleFx","EnemyHits",
            "QLandscapes","QCardsA","QCardsB","CavalrySupport"};
        static readonly string[] firstWinArt={"QLandscapes","QCardsA","QCardsB","CavalrySupport",
            "QMap","RouteClouds","QWild","Squad"};
        static readonly string[] wolvesArt={"QWild","Squad","QFields","Chibi","Items","EnemyHits","QMotion","BattleFx"};
        static readonly string[] secondLootArt={"QLandscapes","CavalryCards3","QCardsB","QCardsA"};
        static readonly string[] secondFightArt={"QWild","Squad","QFields","Chibi","Items","EnemyHits","BattleFx","QMotion",
            "CavalryCards3","QCardsB","QCardsA"};
        static readonly string[] secondWinArt={"QLandscapes","CavalryCards3","QCardsB","QCardsA",
            "QMap","RouteClouds","QStories","Quartermaster"};
        static readonly string[] campArt={"QMap","RouteClouds","QStories","Quartermaster"};
        static readonly string[] shopArt={"Quartermaster","Items","OpeningTreasures","CavalrySchools","RiderSupport","QCardsA"};

        void TickGuideSheets()
        {
            if(openingDusk && reportedFrame && !PreviewClock) PixelSheets.Tick(invitationArt);
            else if(!Guiding || PreviewClock || InReview) PixelSheets.Tick();
            else if(campaign.Row==0) PixelSheets.Tick(firstFightArt,firstLootArt);
            else if(campaign.Row==1 && game!=null) {
                if(FirstReward && !Busy) PixelSheets.Tick(firstWinArt);
                else PixelSheets.Tick(firstStrikeArt,FirstReward ? wolvesArt : firstLootArt);
            } else if(campaign.Row==1 || (campaign.Row==2 && game!=null)) {
                // The first pick is appended to the deck and can appear in the next hand.
                Card pick=campaign.Deck[campaign.Deck.Count-1];
                string keep=pick==Card.CavalryCover ? "CavalrySupport" :
                    pick>=Card.Whip && pick<=Card.Decapitate ? cavalryCards[(pick-Card.Whip)/12] : null;
                if(campaign.Row==1) PixelSheets.Tick(wolvesArt,secondLootArt,keep);
                else if(game.State==Phase.Held && !Busy) PixelSheets.Tick(secondWinArt);
                else PixelSheets.Tick(secondFightArt,game.State==Phase.Held ? campArt : secondLootArt,keep);
            } else if(campaign.Row==2) PixelSheets.Tick(campArt,shopArt);
            else if(campaign.Row==3 || campaign.Shopping) PixelSheets.Tick(shopArt);
            else PixelSheets.Tick();
        }
#endif

        void ResetGuide()
        {
            guide=0;
            askingSkip=pickedReward=false;
            grainUntil=0;
            drawBefore=discardBefore=discardAtPlay=-1;
        }

        void Learn(Guide flag)
        {
            guide|=flag;
            if(checkpointEnabled && LiveCampaign) SaveJournal();
        }

        void GuidePlayed(int before,int discard)
        {
            if(!Guiding || campaign.Row>2 || game.Round!=1) return;
            grainBefore=before;
            discardAtPlay=discard;
            grainUntil=Time.unscaledTime+1.55f;
        }

        void GuideEndingTurn()
        {
            if(!Guiding || campaign.Row!=2 || game.Round!=1) return;
            grainUntil=0;
            grainBefore=game.Grain;
            drawBefore=game.Deck.Count;
            discardBefore=game.Discard.Count;
        }

        // Draw and filter input from the same rectangles, in the game's safe-area coordinates.
        readonly List<(Rect rect,Color color)> lights=new List<(Rect,Color)>();
        readonly List<Rect> shade=new List<Rect>();
        bool passGuide;
        Rect GrainArea => new Rect(3,height-81,255,77);
        Rect GuideDeck => new Rect(482,0,116,MapTop);

        void Light(Rect r,Color color,bool allow=false)
        {
            if(Event.current.type==EventType.Repaint) lights.Add((r,color));
            else if(allow && r.Contains(Event.current.mousePosition)) passGuide=true;
        }

        void DimGuide()
        {
            if(Event.current.type!=EventType.Repaint) return;
            // Subtract each hole so overlapping highlights never double-darken the board.
            shade.Clear();
            shade.Add(new Rect(0,0,Width,height));
            foreach(var light in lights) {
                Rect cut=light.rect;
                for(int i=shade.Count-1;i>=0;i--) {
                    Rect r=shade[i];
                    if(!r.Overlaps(cut)) continue;
                    shade.RemoveAt(i);
                    float top=Mathf.Max(r.y,cut.y),bottom=Mathf.Min(r.yMax,cut.yMax);
                    if(top>r.y) shade.Add(Rect.MinMaxRect(r.x,r.y,r.xMax,top));
                    if(bottom<r.yMax) shade.Add(Rect.MinMaxRect(r.x,bottom,r.xMax,r.yMax));
                    if(r.x<cut.x) shade.Add(Rect.MinMaxRect(r.x,top,cut.x,bottom));
                    if(r.xMax>cut.xMax) shade.Add(Rect.MinMaxRect(cut.xMax,top,r.xMax,bottom));
                }
            }
            foreach(var r in shade) Fill(r,new Color(.02f,.04f,.11f,.55f));
            foreach(var light in lights)
                if(light.color.a>0) HandFrame(light.rect,4+Mathf.Sin(Time.unscaledTime*5),light.color);
        }

        void GuideTag(float center,string value,Color color)
        {
            if(Event.current.type!=EventType.Repaint) return;
            float x=center-94, y=HandTop-78;
            PixelPanel(new Rect(x,y,188,60),color,Night);
            Text(x+6,y,176,60,value,FitLabel(value,176,25,true),color,true,true);
        }

        void GuideArrow(Vector2 from,Vector2 to)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Vector2 d=(to-from).normalized, side=new Vector2(-d.y,d.x);
            Vector2 tip=to-d*(6+6*Mathf.Cos(Time.unscaledTime*5));
            for(int i=0;i<2;i++) {
                Color c=i==0?Ink:Gold;
                int w=i==0?13:6;
                FinalLine(from,tip,w,c);
                FinalLine(tip,tip-d*22+side*16,w,c);
                FinalLine(tip,tip-d*22-side*16,w,c);
            }
        }

        bool GuideButton(Rect r,string label,bool primary)
        {
            if(Event.current.type==EventType.Repaint) {
                ButtonFace(r,pressed==r?Rule:primary?Red:Panel,primary,true);
                Text(r.x,r.y,r.width,r.height,label,25,Paper,true,true);
            }
            return Click(r);
        }

        bool Note(float y,string title,string body,string next=null,bool canSkip=true)
        {
            DimGuide();
            var lines=body.Split('\n');
            float h=96+lines.Length*42+(next!=null?82:0);
            var skip=next!=null ? new Rect(78,y+h-83,210,64) : new Rect(486,y+12,174,56);
            if(Event.current.type==EventType.Repaint) {
                PixelPanel(new Rect(38,y,644,h),Gold,Night,8);
                float w=next==null && canSkip?408:584;
                Text(68,y+12,w,56,title,FitLabel(title,w,33,true),Gold,false,true);
                for(int i=0;i<lines.Length;i++)
                    Text(68,y+76+i*42,584,42,lines[i],FitLabel(lines[i],584,26),Paper);
            }
            if(canSkip && GuideButton(skip,"跳过引导",false)) askingSkip=true;
            return next!=null && GuideButton(new Rect(canSkip?318:190,y+h-83,canSkip?324:340,64),next,true);
        }

        void SkipQuestion()
        {
            float y=height*.5f-170;
            if(Event.current.type==EventType.Repaint) {
                Fill(new Rect(0,0,Width,height),new Color(.01f,.02f,.06f,.76f));
                PixelPanel(new Rect(48,y,624,340),Gold,Night,8);
                Text(56,y+22,608,68,"确定跳过新手引导吗？",34,Gold,true,true);
                Text(56,y+103,608,48,"保留当前进度，本局不再提示。",26,Paper,true);
                Text(56,y+151,608,48,campaign.Row<=1?"首战胜利后，仍需选一张牌。":"之后由你自由行军。",26,Paper,true);
            }
            var e=Event.current;
            if(GuideButton(new Rect(90,y+230,240,76),"确认跳过",false)) {
                askingSkip=false;
                Learn(Guide.Done);
            } else if(GuideButton(new Rect(358,y+230,270,76),"继续引导",true) ||
                (e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape) ||
                Click(new Rect(0,0,Width,y)) || Click(new Rect(0,y+340,Width,height-y-340))) askingSkip=false;
        }

        bool GuideOverlay(Event e)
        {
            if((!Guiding && !FirstReward) || journalPage!=JournalPage.Closed || Inspecting ||
               dialog!=GameDialog.None || StoryPanel || (StoryPending && !campaign.Changping) ||
               InReview || ShowSeal || ChoosingTreasure) return false;
            bool paint=e.type==EventType.Repaint;
            // The existing detail panel already explains the card and how to close it.
            if(EnlargedCard.HasValue || pointing || dragging) return false;
            if(heldEnemy!=null && (e.type==EventType.MouseDrag || e.type==EventType.MouseUp)) return false;
            if(!paint && !e.isMouse && !e.isKey && e.type!=EventType.ScrollWheel) return false;
            lights.Clear();
            passGuide=false;
            if(askingSkip) SkipQuestion();
            else if(campaign.OnMap) {
                if(!GuideRoute()) return false;
            } else if(campaign.AwaitingCamp && trainingPage<0 && !campaign.ExtraTraining) {
                Light(new Rect(0,MapTop+490,Width,height-MapTop-490),Color.clear,true);
                if(Note(188,"营地","个人训练可以永久移除一张牌。\n休整能恢复生命，满血时也可以休整。\n也可以什么都不做，直接离开。","直接离开") && campaign.LeaveCamp())
                    ContinueRoute();
            } else if(campaign.AwaitingCamp && trainingPage>=0 && !campaign.ExtraTraining) {
                if(paint) {
                    HandFrame(new Rect(36,MapBottom+65,230,84),4,Jade);
                    if(trainingCard>=0) HandFrame(new Rect(286,MapBottom+65,398,84),4,Gold);
                }
                return false;
            } else if(campaign.Shopping && shopPanel==ShopPanel.Home) {
                Light(new Rect(380,0,180,MapTop),Gold);
                Light(new Rect(24,height-382,672,374),Color.clear,true);
                Note(205,"军需官","军功在这里用作军需。点「兑换」查看价格。\n宝物持续生效，锦囊用一次，卡牌加入牌库。\n也可以上缴物品，或直接继续行军。");
            } else if(campaign.Shopping && shopPanel==ShopPanel.Exchange && !ViewingShopCard) {
                if(paint) {
                    PixelPanel(new Rect(16,9,560,78),Gold,Night);
                    string hint=shopSelection<0 ? "点商品看价格，确认兑换才会花军需。" :
                        $"现有 {campaign.Merit} 军需，兑换需要 {campaign.Stock[shopSelection].Price} 军需。";
                    Text(28,9,536,78,hint,FitLabel(hint,536,25),Gold,true);
                }
                return false;
            } else if(game!=null && !Busy && !CardsInFlight && FirstReward) GuideReward();
            else if(game!=null && campaign.Row<=2 && game.State!=Phase.Overrun) {
                if(!Busy && !CardsInFlight && game.State==Phase.Command) {
                    if(!GuideBattle()) return false;
                } else if(campaign.Row!=1) return false;
                if(paint && Time.unscaledTime<grainUntil && game.State!=Phase.Held) {
                    HandFrame(GrainArea,5,Gold);
                    GuideTag(120,$"−{grainBefore-game.Grain} 粮草  {grainBefore} → {game.Grain}",Gold);
                }
            } else return false;
            if(paint || e.type==EventType.Used) return true;
            if(passGuide && e.isMouse && e.button==0) return false;
            if(e.rawType==EventType.MouseUp) ClearPointer();
            e.Use();
            return true;
        }

        static readonly string[] markTips={
            "可能发生事件，也可能开战","恢复生命或移除一张牌","击败敌人，获得军功和选牌机会",
            "敌人更强，有机会获得宝物","用军功兑换卡牌、锦囊和宝物","在斥候撤离前击败他",
            "接应友军","查看战场故事"
        };

        bool GuideRoute()
        {
            if(!Learned(Guide.Welcomed)) {
                if(Note(height*.32f,"{玩家}，你好！这里是无限沙场",
                    "每次轮回，你都会来到一个平行世界。\n这里有三个随机选出的古战场。\n这一次，你的征途从长平开始。","开始行军")) Learn(Guide.Welcomed);
                return true;
            }
            int row=campaign.Row;
            if(StoryPending) {
                var stop=StoryPoint(row);
                if(stop.y<Ridge || stop.y>MapBottom) { FocusRoute(); stop=StoryPoint(row); }
                Light(new Rect(stop.x-70,stop.y-60,140,166),Jade,true);
                Note(245,"秦军前营","点亮起的卷轴，看看谁来找你。");
                GuideArrow(stop-Vector2.up*142,stop-Vector2.up*68);
                return true;
            }
            if(row==4) {
                if(!Learned(Guide.Legend)) {
                    Light(new Rect(3,MapBottom,714,MapFooter-4),Jade,true);
                    DimGuide();
                    float h=244+LegendCount*72, y=(MapBottom-h+MapTop)*.5f;
                    if(Event.current.type==EventType.Repaint) {
                        PixelPanel(new Rect(34,y,652,h),Gold,Night,8);
                        Text(70,y+20,570,54,"行军图标志",33,Gold,false,true);
                        Text(70,y+76,570,44,"点下方的标志，地图上同类地点会亮起。",26,Paper);
                        for(int i=0;i<LegendCount;i++) {
                            MapMark mark=LegendMark(i);
                            float top=y+126+i*72;
                            MapIcon(mark,new Vector2(100,top+36),54);
                            Text(146,top,98,72,markNames[(int)mark],26,Jade,false,true);
                            Text(240,top,418,72,markTips[(int)mark],24,Paper);
                        }
                    }
                    if(GuideButton(new Rect(76,y+h-88,200,66),"跳过引导",false)) askingSkip=true;
                    if(GuideButton(new Rect(300,y+h-88,340,66),"下一步",true)) Learn(Guide.Legend);
                } else {
                    Light(GuideDeck,Jade,true);
                    Light(new Rect(600,0,118,MapTop),Gold,true);
                    if(Note(height*.3f,"接下来，由你指挥",
                        "沿青线行军，接下来可以自由选择路线。\n点上方牌库查看所有卡牌。\n点「选项」里的「战役图鉴」查看战场\n和敌军行动。战斗中也可点「军略」。","继续行军",false)) Learn(Guide.Done);
                }
                return true;
            }
            int next=row+1, column=campaign.Map.Width(next)-1;
            while(column>=0 && !campaign.CanEnter(column)) column--;
            if(column<0) return false;
            Vector2 p=MapPoint(next,column);
            if(p.y<Ridge || p.y>MapBottom) { FocusRoute(); p=MapPoint(next,column); }
            Light(new Rect(p.x-60,p.y-60,120,120),Jade,true);
            float yNote=Mathf.Min(245,p.y-370);
            if(row==0) Note(yNote,"现在，开始行军吧！","青线连着你能前往的地点。\n点右侧的双剑，进入第一场小战。");
            if(row==1) {
                Light(GuideDeck,Gold,true);
                Note(yNote,"新牌已加入牌库",$"点上方牌库，可以查看全部 {campaign.Deck.Count} 张牌。\n沿青线点双剑，下一战要面对两只小狼。");
            }
            if(row==2) Note(yNote,"前往营地","点亮起的营地，休整或训练。");
            if(row==3) Note(yNote,"前往军需官",$"你有 {campaign.Merit} 军功。点亮起的军需官去看看。");
            GuideArrow(p-Vector2.up*142,p-Vector2.up*68);
            return true;
        }

        void GuideReward()
        {
            float y=Mathf.Round((height-(HasDrops?1198:1088))/2)+(HasDrops?110:0);
            Light(new Rect(59,y+368,602,279),pickedReward?Color.clear:Jade,true);
            Light(new Rect(458,y+285,194,74),Color.clear,true);
            if(pickedReward) {
                Light(new Rect(68,y+653,584,192),Color.clear);
                Light(new Rect(284,y+880,368,80),Gold,true);
            }
            Light(new Rect(68,y+(HasDrops?66:176),584,HasDrops?197:87),Color.clear);
            Note(y+18-(HasDrops?110:0),"首战告捷",pickedReward ?
                "可以改选其他牌。确定后点「加入牌库」。" :
                "点一张牌查看效果，选一张加入牌库。",canSkip:Guiding);
            if(Event.current.type!=EventType.Repaint) return;
            PixelPanel(new Rect(68,y+880,198,80),Rule,Night);
            Text(68,y+880,198,80,"首战必选",24,Gold,true);
            if(!pickedReward) {
                PixelPanel(new Rect(284,y+880,368,80),Rule,Night);
                Text(284,y+880,368,80,"请先选牌",26,Paper,true);
            }
        }

        void GuidePile(Inspection pile)
        {
            Light(PileRect(pile),pile==Inspection.Draw?Jade:Coral,true);
        }

        bool GuideBattle()
        {
            float top=HandTop-392;
            Rect discard=PileRect(Inspection.Discard);
            if(campaign.Row==1 && game.Round==1) {
                if(!Learned(Guide.Inspected)) {
                    int i=game.Hand.IndexOf(Card.Charge);
                    if(i<0) return false;
                    Rect card=HandRect(i,HandTop);
                    Light(card,Jade);
                    Light(GrainArea,Gold);
                    Note(top-104,"出牌要花粮草",$"左下角是剩余粮草，本轮有 {game.Grain} 点。\n牌左上角的数字是出牌消耗。\n点「冲锋」放大。平时长按就能查看。");
                    if(Event.current.type==EventType.Repaint) {
                        HandFrame(new Rect(card.x,card.y,56,56),5,Jade);
                        GuideArrow(card.center-Vector2.up*218,card.center-Vector2.up*131);
                    }
                    if(Click(card)) {
                        OpenCardDetail(Card.Charge);
                        Learn(Guide.Inspected);
                    }
                    return true;
                }
                if(game.Distance==0)
                    return GuideDrag(Card.Retreat,"先后撤，拉开距离","冲锋时，距离越远，伤害越高。\n把任意一张「后撤」拖到战场空地松手。");
                if(!Learned(Guide.Discard) && game.Discard.Count>0) {
                    GuidePile(Inspection.Discard);
                    Light(GrainArea,Gold);
                    if(Note(top,"「后撤」去了哪里？","打出的普通牌会进入弃牌堆。\n点开就能看到刚打出的「后撤」。\n查看牌堆不花粮草。","知道了")) Learn(Guide.Discard);
                    GuideTag(discard.center.x,discardAtPlay<0?"弃牌堆":$"弃牌堆 {discardAtPlay} → {game.Discard.Count}",Coral);
                    return true;
                }
                return GuideDrag(Card.Charge,"向敌人冲锋",$"现在距离是 {game.Distance}，剩余 {game.Grain} 点粮草。\n把「冲锋」拖到敌人身上，松手攻击。");
            }
            if(campaign.Row!=2) return false;
            if(game.Round==1) {
                if(!Learned(Guide.EnemyInspected)) {
                    foreach(var unit in game.Enemies)
                        if(unit.Alive) Light(TargetRect(unit),Gold,true);
                    Note(Arena.yMax-195,"长按查看敌情",
                        "长按任意一只小狼或它的血条，查看状态\n和行动图标的含义。松手后可以继续看。");
                    return true;
                }
                int need=game.Incoming-game.Guard;
                if(need>0 && game.Hand.Contains(Card.Guard))
                    return GuideDrag(Card.Guard,game.Guard==0?"剑旁是本轮伤害":$"还差 {need} 点防御",
                        game.Guard==0?$"两只小狼共攻击 {game.Incoming} 点。拖「防御」到战场。":
                        $"已有 {game.Guard} 点防御，再打一张「防御」。");
                if(game.Grain>0 && game.Hand.Contains(Card.Retreat)) return GuideDrag(Card.Retreat,"准备下一轮",
                    $"已有 {game.Guard} 点防御，再用「后撤」拉开距离。");
                if(game.Grain>0 && game.Hand.Contains(Card.Cavalry)) return GuideDrag(Card.Cavalry,"召唤骑兵队",
                    "把「骑兵队」拖到战场。防御先替骑兵挡伤害，\n存活的骑兵下回合会按距离自动攻击。");
                for(int i=0;i<game.Hand.Count;i++) Light(HandRect(i,HandTop),Color.clear);
                GuidePile(Inspection.Discard);
                Light(new Rect(478,height-79,231,73),Gold,true);
                Note(top,"回合结束，手牌去哪儿？","未打出的普通牌也会进入弃牌堆。\n带「保留」的牌会留在手中。\n点「结束回合」，看看下一轮的新牌。");
                return true;
            }
            if(game.Round!=2 || Learned(Guide.Draw)) return false;
            GuidePile(Inspection.Draw);
            GuidePile(Inspection.Discard);
            Light(GrainArea,Gold);
            Light(new Rect(0,HandTop,Width,254),Color.clear);
            if(Note(top-68,"新牌从哪里来？",$"粮草补到 {game.Grain} 点，新手牌来自青色抽牌堆。\n抽牌堆空了，再抽时会将弃牌洗回抽牌堆。\n点两个牌堆都能查看，不花粮草。\n接下来试着集中攻击一只小狼。","自己来试试")) Learn(Guide.Draw);
            if(drawBefore>=0) GuideTag(120,$"粮草 {grainBefore} → {game.Grain}",Gold);
            GuideTag(360,drawBefore<0?"抽牌堆":$"抽牌 {drawBefore} → {game.Deck.Count}",Jade);
            GuideTag(600,discardBefore<0?"弃牌堆":$"弃牌 {discardBefore} → {game.Discard.Count}",Coral);
            return true;
        }

        bool GuideDrag(Card card,string title,string body)
        {
            int first=-1;
            for(int i=0;i<game.Hand.Count;i++) {
                if(game.Hand[i]!=card || game.Blocked(i)!=null) continue;
                if(first<0) first=i;
                Light(HandRect(i,HandTop-(FocusedCard==i?Lift:0)),Jade,true);
            }
            if(first<0) return false;
            Light(GrainArea,Gold);
            GuidePile(Inspection.Discard);
            Light(Arena,Color.clear);
            Enemy target=null;
            foreach(var enemy in game.Enemies) {
                if(!enemy.Alive) continue;
                if(card==Card.Charge && game.CanTarget(card,enemy)) { target=enemy; break; }
                if(card==Card.Guard) Light(TargetRect(enemy),Coral,true);
            }
            if(card==Card.Charge && target==null) return false;
            if(target!=null) Light(TargetRect(target),Gold,true);
            if(game.Guard>0) Light(new Rect(610,Arena.yMax+4,106,66),Jade);
            if(game.Distance>0) Light(new Rect(166,Arena.yMax+66,162,60),Gold);
            Note(12,title,body);
            Vector2 start=HandRect(first,HandTop).center-Vector2.up*134;
            Vector2 end=target==null ? new Vector2(start.x<360?196:524,Arena.yMax-112) :
                new Vector2(TargetRect(target).center.x,TargetRect(target).yMax-10);
            GuideArrow(start,end);
            return true;
        }
    }
}
