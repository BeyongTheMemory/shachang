using System.Collections.Generic;
using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // Keep this tiny sheet local, including in WeChat builds with remote art.
        Texture2D actionSheet;
        EnemyPlan actingPlan;

        // Same left-to-right order in StatusAtlas, the battle HUD and the guide.
        enum StatusIcon { Exposed, Weakened, Doubt, Stun, Rumor, Dodge, Armor, Protected, Cover }
        Texture2D statusSheet;

        void StatusGlyph(StatusIcon icon,Rect rect)
        {
            if(icon>=StatusIcon.Dodge) {
                BuffGlyph((BuffIcon)(icon-StatusIcon.Dodge),rect);
                return;
            }
            if(!statusSheet) statusSheet=Resources.Load<Texture2D>("Jieting/StatusAtlas");
            GUI.DrawTextureWithTexCoords(rect,statusSheet,new Rect((int)icon*.2f,0,.2f,1));
        }

        void DrawEnemyStatus(Enemy enemy,Rect bounds,Color background,bool beside=false)
        {
            DrawStatusRow(bounds,background,enemy.Status.ExposedRounds,enemy.Status.WeakenedRounds,enemy.Doubt,enemy:enemy,beside:beside);
        }

        void DrawStatusRow(Rect bounds,Color background,int exposed,int weakened,bool doubt=false,
            bool stunned=false,int rumor=0,Enemy enemy=null,bool beside=false)
        {
            if(Event.current.type!=EventType.Repaint) return;
            const int size=27, gap=10;
            // Reserve space only for visible icons and multi-round counters.
            int CounterWidth(int n) => n<2 ? 0 : n<10 ? 31 : n<100 ? 44 : 18+13*n.ToString().Length;
            int Span(int n) => n>0 ? size+gap+CounterWidth(n) : 0;
            int width=Span(exposed)+Span(weakened)+Span(doubt?1:0)+Span(stunned?1:0)+Span(rumor)-gap;
            bool dodge=enemy?.Evading==true, armor=enemy!=null && game.HasIronArmor(enemy);
            bool protect=enemy!=null && enemy==game.Boss && game.BossProtected;
            bool cover=enemy!=null && game.Recipient(enemy)!=enemy;
            width+=Span(dodge?1:0)+Span(armor?1:0)+Span(protect?1:0)+Span(cover?1:0);
            if(width<=0) return;
            if(beside) bounds.width=Mathf.Min(bounds.width,width+10);
            Box(bounds.x,bounds.y,bounds.width,bounds.height,background);
            var matrix=GUI.matrix;
            var center=bounds.center;
            if(width>bounds.width-6)
                GUIUtility.ScaleAroundPivot(Vector2.one*((bounds.width-6)/width),center);
            float x=Mathf.Round(center.x-width/2f);
            void Mark(StatusIcon icon,int rounds)
            {
                if(rounds<=0) return;
                StatusGlyph(icon,new Rect(x,Mathf.Round(center.y-size/2f),size,size));
                x+=size;
                if(rounds>1) {
                    int w=CounterWidth(rounds);
                    Text(x,center.y-15,w,30,"×"+rounds,21,Hex(0xffe3b8),true,true);
                    x+=w;
                }
                x+=gap;
            }
            if(dodge) Mark(StatusIcon.Dodge,1);
            if(armor) Mark(StatusIcon.Armor,1);
            if(protect) Mark(StatusIcon.Protected,1);
            if(cover) Mark(StatusIcon.Cover,1);
            Mark(StatusIcon.Exposed,exposed);
            Mark(StatusIcon.Weakened,weakened);
            if(doubt) Mark(StatusIcon.Doubt,1);
            if(stunned) Mark(StatusIcon.Stun,1);
            Mark(StatusIcon.Rumor,rumor);
            GUI.matrix=matrix;
        }

        void ActionGlyph(IntentIcon icon,float x,float y,float size)
        {
            if(icon==IntentIcon.Wait) {
                Box(x+2,y-1,size-4,3,Grey);
                return;
            }
            var rect=new Rect(Mathf.Round(x),Mathf.Round(y-size/2),size,size);
            if(icon==IntentIcon.Boost) { Tile(rect,marks,MoraleMark); return; }
            if(!actionSheet) actionSheet=Resources.Load<Texture2D>("Jieting/EnemyActions");
            int index=(int)icon-1;
            GUI.DrawTextureWithTexCoords(rect,actionSheet,new Rect(index%4*.25f,(1-index/4)*.5f,.25f,.5f));
        }

        // Draw the exact same row in the plate, moving header, final and guide.
        // Measure once before centering. Squeeze only rows that would overflow.
        void DrawPlan(EnemyPlan plan,float center,float y,float width,int size,int danger=0)
        {
            if(Event.current.type!=EventType.Repaint) return;
            int font=Mathf.RoundToInt(size*.83f);
            float gap=Mathf.Max(2,Mathf.Round(size*.13f));
            style.font=body;
            style.fontSize=font;
            style.fontStyle=FontStyle.Bold;
            float Measure(string value) {
                if(string.IsNullOrEmpty(value)) return 0;
                measureLabel.text=value;
                return Mathf.Ceil(style.CalcSize(measureLabel).x)+gap;
            }
            float SpanOf(IntentMark mark) => mark.Icon==IntentIcon.None ? 0 : size+Measure(mark.Number)+gap;
            IntentMark gain=plan.Morale>0 ? new IntentMark(IntentIcon.Boost,plan.Morale) : default;
            bool later=plan.Next.Icon!=IntentIcon.None || plan.Morale>0;
            string delay=plan.Delay>0 ? plan.Delay.ToString() : "";
            float arrow=Mathf.Round(size*.65f);
            float span=SpanOf(plan.Now)+SpanOf(plan.Also)+SpanOf(plan.Next)+SpanOf(gain)+Measure(delay)+
                (later ? arrow+gap : 0)-gap;
            if(span<=0) return;
            var matrix=GUI.matrix;
            if(span>width) GUIUtility.ScaleAroundPivot(new Vector2(width/span,1),new Vector2(center,y));
            float x=Mathf.Round(center-span/2);
            void Number(string value,Color tint) {
                if(string.IsNullOrEmpty(value)) return;
                float w=Measure(value);
                Text(x,y-size*.7f,w,size*1.4f,value,font,tint,true,true);
                x+=w;
            }
            void Mark(IntentMark mark,int warning=0) {
                if(mark.Icon==IntentIcon.None) return;
                ActionGlyph(mark.Icon,x,y,size);
                x+=size;
                Number(mark.Number,mark.Icon==IntentIcon.Attack ? Paper : mark.Icon==IntentIcon.Weaken ? Coral : Jade);
                // Final round 8 can be survived with a save. Round 9 cannot.
                if(warning>0) for(int i=0;i<warning;i++) {
                    Box(x-size+2,y+size*.42f-4*i,size-4,3,Coral);
                }
                x+=gap;
            }
            Mark(plan.Now,danger);
            Mark(plan.Also);
            if(later) {
                float step=arrow/8;
                for(int i=-2;i<=2;i++)
                    for(int j=0;j<2;j++)
                        Box(x+(2-Mathf.Abs(i)+j*3.5f)*step,y+(i-.5f)*step,step*2,step+1,Gold);
                x+=arrow+gap;
            }
            Number(delay,Gold);
            Mark(plan.Next,plan.Next.Icon==IntentIcon.Attack && plan.Next.Number=="" && game?.FinalBoss==true ? 1 : 0);
            Mark(gain);
            GUI.matrix=matrix;
        }

        // Snapshot the visible marks only. Opening a detail pauses commands and
        // never asks for a new order or reveals an unscouted forecast.
        readonly List<(IntentMark mark,string when,string meaning)> enemyActions=new List<(IntentMark,string,string)>();
        readonly List<(string text,StatusIcon? icon,EnemyPlan warning)> enemyEffects=new List<(string,StatusIcon?,EnemyPlan)>();
        float EnemyDetailHeight => 386+enemyActions.Count*106+enemyEffects.Count*42;

        void OpenEnemyDetail(Enemy enemy)
        {
            ReplaceDialog();
            inspection=Inspection.Enemy;
            InspectedEnemy=enemy;
            enemyActions.Clear();
            enemyEffects.Clear();
            var plan=game.PlanFor(enemy);
            void Add(IntentMark mark,string when,bool later=false) {
                if(mark.Icon!=IntentIcon.None)
                    enemyActions.Add((mark,when,ExplainMark(enemy,mark,later)));
            }
            Add(plan.Now,"本轮");
            Add(plan.Also,"本轮");
            Add(plan.Next,plan.Delay>1 ? $"{plan.Delay} 轮后" : "下轮",true);
            if(plan.Morale>0)
                enemyActions.Add((new IntentMark(IntentIcon.Boost,plan.Morale),"下轮",$"本队士气 +{plan.Morale}。"));

            void Effect(string text,StatusIcon? icon=null) => enemyEffects.Add((text,icon,default));
            var status=enemy.Status;
            if(status.ExposedRounds>0) Effect($"破绽 {status.ExposedRounds} 轮 · 受到的攻击伤害增加 50%",StatusIcon.Exposed);
            if(status.WeakenedRounds>0) Effect($"力竭 {status.WeakenedRounds} 轮 · 造成的伤害减少 50%",StatusIcon.Weakened);
            if(enemy.Doubt) Effect("狐疑 · 跳过一次行动",StatusIcon.Doubt);
            if(enemy.Evading) Effect("闪避 · 可躲开下一击",StatusIcon.Dodge);
            if(game.HasIronArmor(enemy)) Effect($"铁甲 · 每次最多受到 {Battle.IronArmorLimit} 点伤害",StatusIcon.Armor);
            if(enemy==game.Boss && game.BossProtected) Effect(ProtectedMessage,StatusIcon.Protected);
            if(game.Recipient(enemy)!=enemy) Effect("掩护 · 左军代替本队承受伤害",StatusIcon.Cover);
            if(enemy.HeavyWindow) Effect(enemy.RebelHint);
            if(enemy.IsVanguard || enemy.BorderRider) Effect($"当前距离 {enemy.ChargeDistance}");
            if(enemy.IsScout) {
                int delay=enemy.ScoutTurnsLeft-1+(enemy.Doubt?1:0);
                if(delay>0) enemyEffects.Add(($"本队将在第 {game.Round+delay} 轮结束时撤离",null,ScoutCountdown(delay)));
                Effect(game.ScoutPursuit ? "每逃走一队，后续多一战开局阵势 −1" : "任一队逃走，接下来三战开局阵势 −1");
            }
            if(Guiding && campaign.Row==2 && game.Round==1 && !Learned(Guide.EnemyInspected))
                Learn(Guide.EnemyInspected);
        }

        string ExplainMark(Enemy unit,IntentMark mark,bool later)
        {
            string value=mark.Number;
            var order=later && unit.HasOrders ? unit.NextOrder : unit.Order;
            switch(mark.Icon) {
                case IntentIcon.Attack:
                    if(game.FinalBoss && value=="") return game.Round>=9 ?
                        "终卷无视防御，无法免死。" : "绝命无视防御，可用免死保命。";
                    if(value=="") return "将发动攻击，伤害待定。";
                    string target=later ? "我方" : unit.Capturing ? "天子" : unit.Raiding ? Battle.CampNames[game.ThreatenedCamp] :
                        unit.TargetsHuan ? "桓齮" : unit.TargetsXiang ? "项羽" : "我方";
                    if(mark.Second.HasValue) return mark.Amount==mark.Second ?
                        $"连续攻击{target}两次，每次造成 {mark.Amount} 点伤害。" :
                        $"先对{target}造成 {mark.Amount} 点伤害，再造成 {mark.Second} 点。";
                    string hit=$"对{target}造成 {value} 点伤害。";
                    if(later) return $"预计造成 {value} 点伤害。";
                    if(unit.IsThief) hit+="击伤主将会偷走一张牌。";
                    if(unit.Biting) hit+="击伤主将会塞入两张「受伤」。";
                    if(unit.IsBear && order!=EnemyOrder.Heavy && !game.Stunned) hit+="击伤主将会使其下回合被击晕。";
                    if(unit.Piercing) hit+=$"其中最多 {game.Scale} 点无视防御。";
                    if(unit.SweepsXiang) hit+="同时攻击项羽。";
                    return hit;
                case IntentIcon.Guard:
                    if(order==EnemyOrder.Parry) return $"招架时受击会反击 {game.Scale} 点伤害，每轮最多两次。";
                    if(order==EnemyOrder.Cover) return "掩护中军，代替中军承受伤害。";
                    if(order==EnemyOrder.Hide) return "潜伏，获得一次闪避。";
                    if(game.Special==Encounter.Spears) return $"首次受击后若存活，反击 {game.Scale} 点伤害。";
                    if(mark.Amount.HasValue) return (unit.ScorchedEarth?"敌军全体":"本队")+$"将获得 {mark.Amount} 点防御，优先抵消伤害。";
                    return "架盾保护自己，防御优先抵消伤害。";
                case IntentIcon.Heal:
                    return later ? "为受伤的友军恢复生命。" : $"为{unit.HealTarget.Name}恢复 {mark.Amount} 点生命。";
                case IntentIcon.Summon:
                    return unit.IsMarauder ? "召唤流寇补充空位。" : game.WolfPack ? "召唤小狼补充空位。" : "召来援军，补充空位。";
                case IntentIcon.Boost:
                    if(order==EnemyOrder.Hunt) return "群猎使每只小狼追加一次攻击。";
                    if(game.GuardingPass) return "擂鼓整军，本轮不攻击。";
                    return value=="" ? "鼓舞部队，提升士气。" : $"敌军全体士气 {value}。";
                case IntentIcon.Weaken:
                    if(game.Special==Encounter.Supplies) return "断粮使我方下轮粮草 −1，最多扣 1 点。";
                    return game.TimedRumor ? "流言使我方士气 −1，持续两轮。" : "流言使我方士气 −1。";
                case IntentIcon.Prepare:
                    if(unit.IsScout) return "整队，准备撤离。";
                    if(unit.IsVanguard || unit.BorderRider) return !later && unit.ClosingRanks ? "整队，准备冲锋。" : "拉开距离，准备冲锋。";
                    if(order==EnemyOrder.WindUp || unit.RebelRole==Rebel.Brute) return "蓄力，准备重击。";
                    if(game.Special==Encounter.Supplies) return "准备截断我方粮道。";
                    if(game.Special==Encounter.Nomad || game.Special==Encounter.WeiScout) return "准备撤离。";
                    if(game.Bitiguan || game.Special==Encounter.Guns || game.Special==Encounter.Samurai) return "装填，准备射击。";
                    return "准备下一次行动，此时不攻击。";
                case IntentIcon.Leave:
                    return unit.IsThief ? "带着偷走的牌逃离战场。" : later ? "下轮结束时离开战场。" : "本轮结束时离开战场。";
                case IntentIcon.Wait:
                    return unit.IsBarricade ? "路障保护飞贼，自身不行动。" : later ? "下轮没有行动。" : "本轮没有行动。";
                default: return "";
            }
        }

        void DrawEnemyDetail(float y)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var unit=InspectedEnemy;
            string slot=unit.Slot==Slot.Left?"左翼":unit.Slot==Slot.Right?"右翼":unit.Slot==Slot.Center?"中军":"主将";
            string title=game.FinalBoss ? "？" : slot+" · "+unit.Name;
            Text(70,y+16,476,64,title,FitLabel(title,476,36,true),Gold,false,true);
            Box(66,y+92,588,72,Panel);
            string life=game.FinalBoss?"？":$"{unit.Health}/{unit.MaxHealth}";
            Text(72,y+92,228,72,"生命 "+life,26,Paper,true,true);
            Text(300,y+92,174,72,"防御 "+unit.Guard,26,Jade,true,true);
            Text(474,y+92,174,72,"士气 "+unit.Morale,26,unit.Morale<0?Coral:Paper,true,true);
            float top=y+173;
            foreach(var effect in enemyEffects) {
                if(effect.icon.HasValue) StatusGlyph(effect.icon.Value,new Rect(76,top+4,34,34));
                float x=effect.icon.HasValue?120:76;
                if(effect.warning.Next.Icon!=IntentIcon.None) {
                    DrawPlan(effect.warning,118,top+21,86,30);
                    x=172;
                }
                Text(x,top,644-x,42,effect.text,FitLabel(effect.text,644-x,24),Paper);
                top+=42;
            }
            Box(68,top+10,584,2,Rule);
            Text(72,top+14,230,64,"行动说明",29,Gold,false,true);
            if(enemyActions.Count>1)
                DrawPlan(game.PlanFor(unit),488,top+46,310,36,game.FinalBoss?Mathf.Max(0,game.Round-7):0);
            top+=82;
            foreach(var row in enemyActions) {
                Box(66,top,588,99,Panel);
                int danger=game.FinalBoss && row.mark.Number=="" ? (game.Round>=9?2:1) : 0;
                DrawPlan(new EnemyPlan{Now=row.mark},144,top+49,138,38,danger);
                string name=row.mark.Icon==IntentIcon.Wait ? "待命" : actionNames[(int)row.mark.Icon-1];
                Text(226,top+3,414,37,row.when+" · "+name,24,Jade,false,true);
                Lines(226,top+39,414,56,row.meaning,23,Paper);
                top+=106;
            }
        }

        void DrawEncounterNotice(float y)
        {
            // Only objectives and resolved outcomes use text here.
            string objective=null;
            EnemyPlan warning=default;
            float x=game.Leaderless?360:128;
            switch(game.Special) {
                case Encounter.Siege: case Encounter.Armor:
                    objective=game.EncounterObjective;
                    break;
                case Encounter.Raiders:
                    if(game.Round>=3) objective=game.Round>4?"军需失守":"本轮全歼追回军需";
                    else objective="第三轮前保住军需";
                    break;
                case Encounter.Mountain: case Encounter.ZhaoAmbush:
                    if(game.AmbushDue) {
                        for(int i=1;i<=2;i++) if(game.AmbushAt(i)) {
                            float side=i==1?125:595;
                            Box(side-57,y+7,114,36,Ink);
                            DrawPlan(new EnemyPlan{Next=IntentIcon.Summon},side,y+25,110,27);
                        }
                    }
                    return;
                case Encounter.Navy: case Encounter.Disguise:
                    if(game.Round>2) return;
                    if(!game.Surprise) objective="荆州有备";
                    else {
                        var penalty=new IntentMark(IntentIcon.Weaken,campaign.GarrisonHeld==false?2:1);
                        if(game.Round==1) warning.Next=penalty;
                        else warning.Now=penalty;
                    }
                    break;
                case Encounter.Nomad: case Encounter.WeiScout: case Encounter.Chieftain:
                    int left=game.LeaveRound-game.Round;
                    if(left<1) return;
                    warning.Next=IntentIcon.Leave;
                    if(left>1) warning.Delay=left;
                    break;
                default:
                    if(game.Yiling) objective=game.RoadOpen ?
                        (game.Hand.Exists(Battle.IsExit)?"打出撤离牌可过关":"下次起手抽撤离牌") : "击破封路盾兵可开路";
                    else if(game.LimitedMarch) objective="限日进兵 · 余 "+(5-game.Round)+" 轮";
                    else if(game.BreakCampOrder && game.Round<=3) objective=$"破营 {game.BrokenCount}/3 · 余 {4-game.Round} 轮";
                    else return;
                    break;
            }
            if(objective==null && warning.Next.Icon==IntentIcon.None && warning.Now.Icon==IntentIcon.None) return;
            Box(x-117,y+7,234,36,Ink);
            if(objective!=null) Text(x-114,y+7,228,36,objective,FitLabel(objective,228,20,true),Gold,true,true);
            else DrawPlan(warning,x,y+25,226,26);
        }

        static EnemyPlan ScoutCountdown(int turns) => turns<=0 ? new EnemyPlan{Now=IntentIcon.Leave} :
            new EnemyPlan{Next=IntentIcon.Leave,Delay=turns>1?turns:0};

        void DrawScoutNotice(float y)
        {
            var plan=ScoutCountdown(game.ScoutTurnsLeft-1);
            string progress=game.ScoutPursuit ? $"拦下 {game.ScoutKills}/{game.ScoutTeams} 队" : "后三战阵势 −1";
            if(game.ScoutEscapes>0) progress+=$" · 逃走 {game.ScoutEscapes}";
            Box(236,y+12,248,76,Ink);
            DrawPlan(plan,360,y+32,234,27);
            Text(236,y+48,248,36,progress,FitLabel(progress,240,22,true),Paper,true,true);
        }

        bool Threatened(BattleAlly ally)
        {
            foreach(var e in game.Enemies) {
                if(!e.Alive || !e.Attacking) continue;
                if(ally==BattleAlly.Emperor && e.Capturing || ally==BattleAlly.Huan && e.TargetsHuan ||
                   ally==BattleAlly.Xiang && (e.TargetsXiang || e.SweepsXiang)) return true;
            }
            return false;
        }
    }
}
