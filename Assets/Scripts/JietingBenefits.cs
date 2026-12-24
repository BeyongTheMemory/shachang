using System.Collections.Generic;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // PositiveStatus.png in reading order. Hourglass is a badge, not an effect.
        enum BuffIcon { Dodge, Armor, Protected, Cover, Hourglass, Fury, Precision, FullDraw,
            Retain, Bypass, ExtraTurn, Free, Counter, Spikes, Save, Immune, None }
        enum BuffState { Active, Waiting, Inactive }
        static readonly string[] buffNames={
            "闪避","铁甲","中军保护","代受伤害","","怒发冲冠","精准","满弓",
            "留牌","直攻主将","额外回合","免费出牌","反击","盾刺","免死","免伤"
        };
        static readonly string[] buffRules={
            "每层避开一次攻击，连击逐段计算。",$"每次最多受到 {IronArmorLimit} 点伤害。",
            "中军保护主将，通常需要先击破中军。","由友军代为承受伤害。","",
            "下次伤害翻倍。每多一层再翻一倍。","本回合下一张攻击牌伤害提高 50%。",
            "下一张攻击牌伤害翻倍，可留到下回合。","本回合结束时保留手牌。",
            "本回合可越过中军，直接攻击主将。","回合结束后再行动，期间敌人不行动。",
            "下一张牌不消耗粮草。","完全格挡后，反击攻击者。","本回合每受一击，对攻击者造成固定伤害。",
            "受到致命伤害时保住性命。","抵挡一次伤害，或在指定时间内免疫伤害。"
        };
        Texture2D positiveSheet;
        void BuffGlyph(BuffIcon icon,Rect r)
        {
            if(!positiveSheet) positiveSheet=Resources.Load<Texture2D>("Jieting/PositiveStatus");
            int i=(int)icon;
            GUI.DrawTextureWithTexCoords(r,positiveSheet,new Rect(i%4*.25f,(3-i/4)*.25f,.25f,.25f));
        }

        // Keep the row independent of hand, discard and exhaust order. No effect timers live in the UI.
        readonly struct Benefit
        {
            internal readonly Card? Source;
            internal readonly Treasure? Item;
            internal readonly BuffIcon Icon;
            internal readonly BuffState State;
            internal readonly string Note;
            internal readonly int Value,Goal;
            internal Benefit(Card? source,BuffIcon icon,BuffState state,string note,int value,int goal,Treasure? item=null)
            {
                Source=source;Item=item;Icon=icon;State=state;Note=note;Value=value;Goal=goal;
            }
            internal bool HasValue => Goal>0 || Value>0;
            internal string Number => Goal>0 ? $"{Value}/{Goal}" : Value==0 ? "" :
                Icon==BuffIcon.Dodge || Icon==BuffIcon.Fury || Icon==BuffIcon.ExtraTurn ||
                Icon==BuffIcon.Spikes || Icon==BuffIcon.Counter ? Value.ToString() : "+"+Value;
        }
        readonly List<Benefit> benefits=new List<Benefit>(16);
        readonly Rect[] benefitHits=new Rect[6];
        int visibleBenefits,heldBenefit=-1,focusBenefit=-1,shownTacticPlays;
        float tacticGlowUntil;
        Rect moreBenefits;

        void ReadBenefits()
        {
            benefits.Clear();
            for(int i=0;i<game.TacticCount;i++) {
                var played=game.PlayedTactic(i);
                ReadTactic(played.card,played.plays);
            }
            void Icon(BuffIcon icon,int value=0,string note=null,Card? source=null) =>
                benefits.Add(new Benefit(source,icon,BuffState.Active,note,value,0));
            void Temp(Card card,int value=0,int goal=0,bool waiting=false,string note=null) =>
                benefits.Add(new Benefit(card,BuffIcon.None,waiting?BuffState.Waiting:BuffState.Active,note,value,goal));

            if(game.DodgeAll) Icon(BuffIcon.Dodge,note:"本回合全部闪避",source:game.NextSwordGrain>0?Card.LeaveNoTrace:(Card?)null);
            else if(game.Dodges>0) Icon(BuffIcon.Dodge,game.Dodges);
            if(game.FuryStacks>0) Icon(BuffIcon.Fury,game.FuryStacks>1?game.FuryStacks:0,source:Card.Fury);
            if(game.PrecisionReady) Icon(BuffIcon.Precision,source:Card.Precision);
            if(game.FullDrawReady) Icon(BuffIcon.FullDraw,source:Card.FullDraw);
            if(game.RetainHand) Icon(BuffIcon.Retain);
            if(game.BypassCenter) Icon(BuffIcon.Bypass);
            if(game.ExtraTurns>0 || game.IsExtraTurn)
                Icon(BuffIcon.ExtraTurn,game.ExtraTurns,game.IsExtraTurn?"当前为额外回合":"待行动");
            if(game.BloodFree || game.TokenFree || game.FifthCardFree)
                Icon(BuffIcon.Free,note:game.BloodFree?"燃血":game.TokenFree?TreasureTitles[(int)Treasure.ImperialToken]:TreasureTitles[(int)Treasure.CommandFlag]);
            if(game.CanRevive) Icon(BuffIcon.Save,source:Card.Unyielding);
            if(game.WineReady) Icon(BuffIcon.Save,note:"家酿");
            if(game.RevivalProtection) Icon(BuffIcon.Immune,note:"不屈");
            if(game.MirrorReady) Icon(BuffIcon.Immune,note:TreasureTitles[(int)Treasure.HeartMirror]);
            if(game.Spikes>0) Icon(BuffIcon.Spikes,game.Spikes,source:Card.ShieldSpikes);
            if(game.ParryStacks>0) Icon(BuffIcon.Counter,game.ParryStacks,source:Card.Parry);
            if(game.DesperateCounters>0) Icon(BuffIcon.Counter,game.DesperateCounters,source:Card.DesperateCounter);
            if(game.ReadMovesActive) Temp(Card.ReadMoves,game.NextBlockDraw,2);
            if(game.IntimidateActive) Temp(Card.Intimidate);
            if(game.RedirectActive) Temp(Card.Redirect);
            if(game.NextMoraleBonus>0) Temp(Card.Fervor,game.NextMoraleBonus,waiting:true);
            if(game.RestingDistance>0) Temp(Card.RestHorse,game.RestingDistance,waiting:true);
            if(game.AmbushDistance>0) Temp(Card.LayAmbush,game.AmbushDistance,waiting:true);
            if(game.WindDrawsLeft>0) Temp(Card.ChaseWind,game.WindDrawsLeft,3,note:"剩余抽牌次数");
            if(game.RoamDrawsLeft>0) Temp(Card.Roam,game.RoamDrawsLeft,3,note:"剩余抽牌次数");
            if(game.MeteorDrawsLeft>0) Temp(Card.Meteor,game.MeteorDrawsLeft,3,note:"剩余抽牌次数");
            if(game.RetreatGuardStacks>0) Temp(Card.RetreatGuard,game.RetreatGuardStacks*game.Scale);
            if(game.PursuitStacks>0) Temp(Card.Pursuit,game.PursuitStacks*game.Scale);
            if(game.MomentumActive) Temp(Card.ArrowMomentum,game.MomentumBonus);
            if(game.Stockpiling) Temp(Card.Stockpile,game.ReserveGrain,waiting:true);
            if(game.SavingGrain) Temp(Card.RestDraw,game.SavedGrainPower,waiting:true,note:"回合结束时");
            if(!game.AttackedThisTurn && game.Treasures.Contains(Treasure.TigerBow))
                benefits.Add(new Benefit(null,BuffIcon.None,BuffState.Waiting,"回合结束时",2,0,Treasure.TigerBow));
            if(game.BreathBonus>0) Temp(Card.HoldBreath,game.BreathBonus,waiting:true,note:"回合结束时");
            if(game.StillStacks>0) Temp(Card.StandStill,5*game.StillStacks,waiting:true,note:"回合结束时");
        }

        void ReadTactic(Card card,int plays)
        {
            BuffState state=BuffState.Active;
            string note=null;
            int value=0,goal=0;
            void Off(string why="本回合已用") { state=BuffState.Inactive; note=why; }
            void Wait(string when="下回合开始时") { state=BuffState.Waiting; note=when; }
            void Progress(int current,int limit) { value=current; goal=limit; }
            switch(card) {
                case Card.LoneStand:
                    if(game.Lone) value=game.SoloBonus; else Off("需要孤骑");
                    break;
                case Card.UnityRide: if(game.Lone) Wait(); else Off("需要孤骑"); break;
                case Card.Wind: value=game.Wind; break;
                case Card.Veterans: if(game.Lone) Off("当前没有骑兵队"); else value=game.Scale*plays; break;
                case Card.Comeback: if(game.SpentDistanceThisTurn) Off(); else note="本回合未触发"; break;
                case Card.Harass: value=2*game.Scale*plays; break;
                case Card.WindRider:
                    if(game.WindRewards>=3) Off("本回合已达上限"); else Progress(game.WindProgress,3);
                    break;
                case Card.SevenCharges: Progress(Mathf.Min(game.ChargeCount,2),2); break;
                case Card.Breakthrough: case Card.PerfectAim: if(game.KilledThisTurn) Off(); break;
                case Card.FineSteed: case Card.MountedArchery: case Card.SustainedDraw: Wait(); break;
                case Card.FieryAssault: value=game.FieryAssaultBonus; break;
                case Card.SwiftWind: case Card.LightningRide: if(game.GainedDistance) Off(); break;
                case Card.Flow: if(game.MovedBothWays) Off(); break;
                case Card.FlyingGeneral: case Card.NockedArrow: case Card.SwordUnity:
                    if(game.AttackedThisTurn) Off(); break;
                case Card.Unerring: if(game.EnteredRangeThisTurn) Off(); break;
                case Card.HeavyBow: value=5*plays; break;
                case Card.SwordTraining:
                    if(game.TrainingRewards>=3) Off("本回合已达上限"); else Progress(game.TrainingHits,3);
                    break;
                case Card.TenBlades: Progress(game.BladeCount,10); break;
                case Card.SwordChime: Progress(game.ChimeCount,3); break;
                case Card.DodgeIntent:
                    if(game.DodgeRewards>=2) Off("本回合已达上限"); else Progress(game.DodgeRewards,2);
                    break;
                case Card.Relentless: if(game.ComboPlayedThisTurn) Off(); else value=game.RelentlessStacks; break;
                case Card.Wandering: if(game.DodgeDraw>0) { Wait();value=game.DodgeDraw; } break;
                case Card.BloodValor: value=game.MoralePerLoss; break;
                case Card.PatientDefense: value=game.MoralePerBlock; break;
                case Card.LivingWall: value=game.GuardPerLife; break;
                case Card.Brotherhood: value=game.ShieldMoraleOnDeath; break;
                case Card.Bulwark: if(game.ShieldCount==0) Off("当前没有盾兵"); else Wait(); break;
                case Card.HoldGround:
                    if(game.HoldGroundUsed) Off();
                    else if(game.Riders.Count>=game.RiderCapacity) Off("需要空位");
                    break;
                case Card.StandFirm: if(game.Health>game.HealthLimit*3/4) Off("生命过高"); break;
                case Card.IronWall: value=plays; break;
                case Card.United: value=2*plays; break;
                case Card.Immovable: Wait("回合结束时"); break;
            }
            benefits.Add(new Benefit(card,BuffIcon.None,state,note,value,goal));
        }

        static Color BenefitColor(BuffState state) =>
            state==BuffState.Active ? Jade : state==BuffState.Waiting ? Gold : Grey;

        void BenefitArt(Benefit b,Rect r,bool flash=false)
        {
            if(b.Icon!=BuffIcon.None) { BuffGlyph(b.Icon,r); return; }
            Color edge=BenefitColor(b.State);
            PixelPanel(r,flash?Color.white:edge,Ink,3);
            var art=new Rect(r.x+4,r.y+4,r.width-8,r.height-8);
            if(b.Item.HasValue) DrawTreasure(b.Item.Value,art);
            else DrawCardArt(b.Source.Value,art);
            if(flash) Box(r.x+3,r.y+3,r.width-6,r.height-6,new Color(1,.86f,.42f,.24f));
            if(b.State==BuffState.Active) return;
            if(b.State==BuffState.Inactive) Box(r.x+3,r.y+3,r.width-6,r.height-6,new Color(.04f,.08f,.17f,.72f));
            Box(r.xMax-23,r.yMax-23,24,24,Ink);
            if(b.State==BuffState.Waiting) BuffGlyph(BuffIcon.Hourglass,new Rect(r.xMax-22,r.yMax-22,22,22));
            else Box(r.xMax-19,r.yMax-13,16,4,edge);
        }

        void DrawBenefits(float y,bool distance)
        {
            if(Event.current.type!=EventType.Repaint) return;
            float x=164;
            void StatIcon(int id,int amount)
            {
                if(amount==0) return;
                Tile(new Rect(x,y+5,40,40),marks,MoraleMark+id);
                string n=amount.ToString("+0;-0;0");
                Text(x+41,y,49,50,n,FitLabel(n,49,24,true),amount>0?Jade:Coral,false,true);
                x+=90;
            }
            StatIcon(0,game.Morale);
            StatIcon(1,game.FormationBonus);
            if(distance) {
                Text(x+4,y,106,50,"距离 "+game.Distance,23,Gold,false,true);
                x+=108;
            }
            if(x>164) {
                x=Mathf.Max(x+19,358);
                Box(x-12,y+3,2,44,Rule);
            }
            if(shownTacticPlays!=game.TacticPlays) {
                shownTacticPlays=game.TacticPlays;
                tacticGlowUntil=Time.unscaledTime+.45f;
            }
            float side=Mathf.Min(54,Mathf.Floor(Arena.yMax+130-y));
            int slots=Mathf.Min(6,Mathf.FloorToInt((720-x)/60));
            visibleBenefits=Mathf.Min(benefits.Count,slots-1);
            int extra=benefits.Count-visibleBenefits;
            float space=720-x-(visibleBenefits+(extra>0?1:0))*60;
            bool glow=Time.unscaledTime<tacticGlowUntil;
            for(int i=0;i<visibleBenefits;i++) {
                Benefit b=benefits[i];
                var r=new Rect(x,y,side,side);
                BenefitArt(b,r,glow && i==game.LastTacticIndex);
                x+=60;
                if(b.HasValue && space>=53) {
                    string n=b.Number;
                    Text(x-4,y,52,side,n,FitLabel(n,52,23,true),BenefitColor(b.State),true,true);
                    space-=53;
                    x+=53;
                    r.width+=53;
                }
                benefitHits[i]=r;
            }
            moreBenefits=default;
            if(extra>0) {
                moreBenefits=new Rect(x,y,54,side);
                PixelPanel(moreBenefits,glow && game.LastTacticIndex>=visibleBenefits?Color.white:Gold,Ink,3);
                Text(x,y,54,side,"+"+extra,23,Gold,true,true);
            }
        }

        void OpenBenefits(int index)
        {
            if(!Active || benefits.Count==0) { ClearPointer(); return; }
            ReplaceDialog();
            inspection=Inspection.Benefits;
            focusBenefit=index<benefits.Count?index:-1;
            pileOffset=(focusBenefit<0?visibleBenefits:index)*BenefitStride;
        }

        const int BenefitStride=154;
        void DrawBenefitsDetail()
        {
            float total=benefits.Count*BenefitStride,h=Mathf.Min(height-80,128+total);
            Rect window=new Rect(15,(height-h)/2,690,h);
            DialogFrame(window);
            float top=window.y;
            Text(48,top+12,445,80,"战法与正面状态",36,Paper,false,true);
            Text(478,top+12,94,80,benefits.Count+" 项",24,Gold,true);
            var close=new Rect(575,top+14,112,76);
            DrawCloseIcon(close);
            if(Click(close)) { CloseInspection(); return; }
            var view=new Rect(33,top+100,654,h-128);
            var e=Event.current;
            bool down=e.type==EventType.MouseDown && e.button==0;
            if(down && !window.Contains(e.mousePosition)) { CloseInspection(); e.Use(); return; }
            pileOffset=Mathf.Clamp(pileOffset,0,Mathf.Max(0,total-view.height));
            ScrollInspection(view,total,down && view.Contains(e.mousePosition));
            if(e.type!=EventType.Repaint) return;
            GUI.BeginGroup(view);
            for(int i=0;i<benefits.Count;i++) {
                float y=i*BenefitStride-pileOffset;
                if(y+BenefitStride<=0 || y>=view.height) continue;
                Benefit b=benefits[i];
                Box(0,y,642,BenefitStride-8,Panel);
                Color color=BenefitColor(b.State);
                if(i==focusBenefit) Box(0,y,4,BenefitStride-8,color);
                BenefitArt(b,new Rect(19,y+32,82,82));
                string name,rules;
                if(b.Item.HasValue) {
                    name=TreasureTitles[(int)b.Item.Value];
                    rules=TreasureEffect(b.Item.Value,DisplayVersion);
                } else if(b.Source.HasValue) {
                    var move=DisplayedCard(b.Source.Value);
                    name=move.Name;
                    rules=move.Effect.Replace("\n","");
                } else {
                    name=buffNames[(int)b.Icon];
                    rules=buffRules[(int)b.Icon];
                    if(b.Icon==BuffIcon.Save) rules=$"受到致命伤害时恢复至 {game.WineLife} 点生命。";
                    if(b.Icon==BuffIcon.Immune) rules=game.MirrorReady && b.Note==TreasureTitles[(int)Treasure.HeartMirror] ? TreasureEffect(Treasure.HeartMirror,DisplayVersion) : "免疫本回合剩余伤害。";
                    if(b.Icon==BuffIcon.Dodge && game.DodgeAll) rules="本回合闪避全部攻击。";
                }
                string state=b.Note ?? (b.HasValue?"":"已生效");
                if(b.HasValue) state=(state+" "+b.Number).TrimStart();
                if(b.Source==Card.LoneStand && game.Lone) {
                    int count=game.PlayedTactic(i).plays;
                    rules=$"孤骑时，主将每张攻击牌的首击伤害 +{game.SoloBonus}。";
                    if(count>1) state=count+" 张叠加";
                } else if(b.Source==Card.WindRider) {
                    if(b.HasValue) state="距离变化 "+b.Number;
                    rules="距离每变化 3 次，抽1张牌，粮草 +1。进度跨回合保留，每回合最多触发 3 次。";
                }
                else if(b.Source==Card.SevenCharges) state=$"本回合已打出 {game.ChargeCount} 张";
                if(b.Icon==BuffIcon.Counter) state=b.Value+" 层";
                if(b.Icon==BuffIcon.Spikes) state="每击反伤 "+b.Value;
                if(b.Icon==BuffIcon.Dodge && b.Value>0) state=b.Value+" 层";
                if(b.Icon==BuffIcon.Fury && b.Value>0) state=b.Value+" 层";
                Text(121,y+5,220,46,name,FitLabel(name,220,28,true),Paper,false,true);
                Text(337,y+5,287,46,state,FitLabel(state,287,23,true),color,true,true);
                Lines(121,y+49,506,89,rules,24,Paper);
            }
            GUI.EndGroup();
        }
    }
}
