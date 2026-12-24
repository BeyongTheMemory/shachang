using System.Collections.Generic;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // Compare each hit to the printed value, including any modifiers from the aimed target.
        // The same distance, guard or other input feeds both sides of a variable formula.
        readonly struct HandLabel
        {
            internal readonly string Main, Keyword, LastLine, FourthLine, Stat, Current;
            internal readonly int Basis, Live, Later;
            const string Up="#006440",Down="#AF2419";

            internal HandLabel(string main,string keyword=null,string lastLine=null,string fourthLine=null)
            {
                Main=main;
                Keyword=keyword;
                LastLine=lastLine;
                FourthLine=fourthLine;
                Stat=Current=null;
                Basis=Live=Later=0;
            }

            internal static HandLabel FromFace(string text)
            {
                int first=text.IndexOf('\n');
                if(first<0) return new HandLabel(text);
                int second=text.IndexOf('\n',first+1);
                if(second<0) return new HandLabel(text.Substring(0,first),text.Substring(first+1));
                int third=text.IndexOf('\n',second+1);
                return new HandLabel(text.Substring(0,first),text.Substring(first+1,second-first-1),
                    third<0 ? text.Substring(second+1) : text.Substring(second+1,third-second-1),
                    third<0 ? null : text.Substring(third+1));
            }

            // Keep the printed condition when a live value replaces the headline.
            HandLabel(HandLabel live,HandLabel face,string bonus,bool included,string extra) {
                Main=live.Main;
                Stat=live.Stat;
                Current=live.Current;
                Basis=live.Basis;
                Live=live.Live;
                Later=live.Later;
                Keyword=bonus??face.Keyword;
                LastLine=included ? face.LastLine+"（已计入）" : face.LastLine;
                FourthLine=extra??face.FourthLine;
            }

            internal HandLabel WithRules(Tactic move,string bonus=null,bool included=false,string extra=null) {
                return new HandLabel(this,FromFace(move.Text),bonus,included,extra);
            }

            internal static string Number(int value,int initial,bool signed=false)
            {
                string text=signed ? "+"+value : value.ToString();
                if(value==initial) return text;
                string color=value>initial ? Up : Down;
                return $"<color={color}>{text}</color>";
            }

            internal HandLabel(Tactic charge,int initial,int current,string distance,bool combined)
            {
                var rules=FromFace(charge.Text);
                Stat=combined?"总伤害":"伤害";
                Basis=initial;
                Live=Later=current;
                Current=Number(current,initial);
                Main=(combined?"共造成 ":"造成 ")+Current+" 伤害";
                Keyword=distance;
                LastLine=rules.Main;
                FourthLine=rules.LastLine;
            }

            internal HandLabel(string stat,int initial,int current,string keyword=null,int hits=1,int? later=null,string lastLine=null,string unit=null)
            {
                LastLine=lastLine;
                FourthLine=null;
                Stat=stat;
                Basis=initial;
                Live=current;
                Later=hits>1 ? later??current : current;
                Keyword=keyword;
                string repeat=hits>1 ? "×"+hits : "";
                Current=Number(current,initial);
                if(hits>1 && later.HasValue && later.Value!=current)
                    Current+="＋"+Number(later.Value,initial)+(hits>2 ? "×"+(hits-1) : "");
                else Current+=repeat;
                Main=unit==null ? stat+" "+Current : stat+Current+unit;
            }
        }

        void HandLine(float x,float y,float w,float h,string text,int preferred,bool bold)
        {
            bool previous=style.richText;
            style.richText=true;
            int size=FitLabel(text,w,preferred,bold);
            if(size==12) {
                style.fontSize=size;
                float used=style.CalcSize(measureLabel).x;
                if(used>w) size=Mathf.Max(8,Mathf.FloorToInt(size*w/used));
            }
            Text(x,y,w,h,text,size,Ink,true,bold);
            style.richText=previous;
        }

        void DrawHandText(float x,float y,float w,HandLabel label)
        {
            if(label.FourthLine!=null) {
                HandLine(x,y-1,w,21,label.Main,20,true);
                HandLine(x,y+19,w,19,label.Keyword,17,false);
                HandLine(x,y+38,w,18,label.LastLine,16,false);
                HandLine(x,y+55,w,18,label.FourthLine,16,false);
                return;
            }
            if(label.LastLine!=null) {
                HandLine(x,y-1,w,22,label.Main,21,true);
                HandLine(x,y+20,w,22,label.Keyword,19,false);
                HandLine(x,y+41,w,22,label.LastLine,18,false);
                return;
            }
            bool two=!string.IsNullOrEmpty(label.Keyword);
            HandLine(x,y,w,two?32:62,label.Main,two?24:27,true);
            if(two) HandLine(x,y+31,w,29,label.Keyword,21,false);
        }

        void DrawCompactHandText(float x,float y,float w,Card card,HandLabel label)
        {
            // On narrow strips keep a readable number. Raising a card reveals the complete effect.
            string main=label.Main, note=label.Keyword;
            // Keep the distance cost with the guard amount, and statuses with their recipients.
            if(card==Card.ReinIn || card==Card.RangeGuard || card==Card.RideShoot || card==Card.Restock ||
                card==Card.Stockpile || main=="指定单个敌人" || main=="敌人全体" || main=="攻击者" || main=="自身" ||
                main=="我方" || main=="我方全体" || main=="我方全体骑兵" || main=="我方全体盾兵") {
                HandLine(x,y,w,24,main,17,true);
                HandLine(x,y+24,w,25,note,17,false);
                return;
            }
            bool Fits(string text,bool bold) {
                if(string.IsNullOrEmpty(text)) return true;
                bool previous=style.richText;
                style.richText=true;
                int size=FitLabel(text,w,15,bold);
                style.richText=previous;
                return size==15;
            }
            if(!Fits(note,false)) note=null;
            if(!Fits(main,true)) {
                if(label.Stat!=null) {
                    main=label.Stat;
                    note=label.Current;
                } else if(main.StartsWith("抽<color=")) {
                    note=main.Substring(1);
                    main="抽";
                } else {
                    int split=main.IndexOf(' ');
                    if(split<1 || split>4) split=System.Math.Max(1,main.Length/2);
                    note=main.Substring(split).TrimStart();
                    main=main.Substring(0,split);
                }
            }
            bool two=!string.IsNullOrEmpty(note);
            HandLine(x,y,w,two?26:50,main,two?20:22,true);
            if(two) HandLine(x,y+24,w,25,note,19,false);
        }

        HandLabel HandCardText(Card card,Tactic move,int handIndex)
        {
            // Only the lifted copy tracks the pointer. Lists and long-press details have no target.
            Enemy target=dragging && !kitSource && Targeting && handIndex==selected && hoverEnemy!=null &&
                game.CanTarget(card,hoverEnemy) ? hoverEnemy : null;
            return HandText(card,move,target);
        }

        static string DistanceLoss(int amount) => amount>0 ? $"距离 −{amount}" : "距离不变";
        string ChargeDistanceText() => game.ChampionReady ? "保留全部距离，抽1张牌" : DistanceLoss(game.ChargeDistanceSpent);
        string ArrowDistanceText() => game.KeepAttackDistance ? "保留距离" : DistanceLoss(game.Distance);

        HandLabel ReinInLabel()
        {
            int cost=game.DistanceCost(Card.ReinIn);
            return new HandLabel("防御",3*game.Scale*cost,game.ReinGuard,DistanceLoss(cost),unit:"点");
        }

        string GainText(string stat,int amount,List<HandValue> details,int? basis=null)
        {
            int initial=basis??amount;
            var value=details==null ? null : new HandValue(stat,initial);
            if(basis.HasValue) value?.Step("骑兵",amount);
            int gain=stat=="距离" ? game.DistanceAfterGain(amount,value)-game.Distance :
                game.PowerAfterGain(amount,value)-game.BowPower;
            if(gain!=initial) details?.Add(value);
            return stat+" "+HandLabel.Number(gain,initial,true);
        }

        HandLabel HandText(Card card,Tactic move,Enemy target=null,List<HandValue> details=null)
        {
            int u=game.Scale;
            string DistanceGain(int amount) => GainText("距离",amount,details);
            HandLabel Fixed(int amount,string note) => new HandLabel("固定伤害",amount,target==null ? amount : game.PreviewAttack(card,target),note);
            HandLabel Guard(int initial,int live,string note=null) => new HandLabel("防御",initial,live,note);
            HandLabel Hit(int initial,int live,string note=null) => new HandLabel("伤害",initial,live,note);

            if(IsCharge(card)) {
                bool combined=card==Card.MassCharge;
                int initial,current;
                if(combined) game.SquadPreview(card,out initial,out current,target);
                else {
                    initial=game.ChargePower(card,false);
                    current=game.Damage(game.ChargePower(card),target);
                }
                return new HandLabel(move,initial,current,ChargeDistanceText(),combined);
            }
            if(IsSwordAttack(card)) {
                game.SwordHits(card,target,out int first,out int later);
                string note=card switch {
                    Card.SwordWave => game.SwordWaveFree ? "免费" : game.RevisedCards ? "第3张连击起免费" : "连击后免费",
                    Card.BambooBreak => $"本回合已打出{game.CombosThisTurn}张连击牌",
                    Card.ChaseMoon => game.ComboPlayedThisTurn ? "抽1张牌" : "连击后抽1张牌",
                    Card.LotusSong => "击杀转移",
                    _ => IsForestStrike(card) ? ForestEffect : "连击"
                };
                var strikes=new HandLabel("伤害",game.SwordHitBase(card),first,note,game.SwordHitsFor(card),later);
                return card==Card.InsightStrike ? strikes.WithRules(move) : strikes;
            }
            if(SingleSword(card) || card==Card.SwordStorm) {
                int initial=game.SwordBaseUnits(card)*u, damage=game.SingleSwordDamage(card,target);
                if(card==Card.SwordStorm) return game.DiscardAttacks==0 ? new HandLabel("随机伤害 "+initial,"弃牌堆无攻击牌") :
                    new HandLabel("首剑",initial,damage,$"随机 {game.DiscardAttacks} 剑");
                if(card==Card.SwallowTurn) return Hit(initial,damage).WithRules(move);
                if(card==Card.PierceHeart)
                    return Hit(initial,damage).WithRules(move,included:target?.Status.ExposedRounds>0);
                string note=card switch {
                    Card.Rainbow => "穿甲",
                    Card.ShadowStrike => "越阵",
                    Card.TenSteps => "越阵 · 击杀回手",
                    _ => move.Text.Substring(move.Text.IndexOf('\n')+1)
                };
                return Hit(initial,damage,note);
            }
            if(IsVolley(card)) {
                if(card==Card.SunShot && !game.AtFullTension) return HandLabel.FromFace(move.Text);
                string note=card==Card.SunShot ? "穿甲" : card==Card.HighVolley ? ArrowDistanceText() :
                    card==Card.Hunt ? "击杀距离 +2" : "保留距离";
                if(card==Card.ArrowRain)
                    return new HandLabel("全敌",2*u,game.VolleyDamage(card)).WithRules(move,
                        game.MasterArcherActive?"若距离为 2 至 6":null,game.InArrowRange);
                return new HandLabel("全敌",game.VolleyBase(card),game.VolleyDamage(card),note);
            }
            if(IsBowAttack(card)) {
                int initial=game.BowBase(card,false);
                if(card==Card.LongShot && game.Distance<game.DistanceCost(card)) return new HandLabel("距离 ×"+2*u+" 伤害","需要距离 3");
                if(card==Card.DoubleShot) {
                    game.DoubleShotHits(target,out int first,out int second);
                    string distance=game.KeepAttackDistance?"保留距离":game.Distance==0?"距离不变":"每箭距离 −1";
                    return new HandLabel("伤害",initial,first,distance,2,second,game.PiercesGuard(card)?"首箭穿甲":null);
                }
                if(card==Card.Barrage) return game.Distance==0 ? new HandLabel("每箭伤害 "+initial,"需要距离 1") :
                    new HandLabel("首箭伤害",initial,game.ArrowDamage(card),
                        (game.PiercesGuard(card)?"首箭穿甲 · ":"")+$"随机射{game.Distance}箭",lastLine:ArrowDistanceText());
                string note=card switch {
                    Card.BowStrike => game.KeepAttackDistance ? "保留距离" : game.Distance>0 ? "距离 −1" : null,
                    Card.Snipe => "越阵 · "+DistanceGain(1),
                    Card.HalberdShot => "越阵 · "+ArrowDistanceText(),
                    Card.PartingShot => DistanceGain(1),
                    Card.RetreatingShot => game.Distance<3 ? DistanceGain(2) : "距离不足 3 时距离 +2",
                    Card.TrialShot => "抽1张牌",
                    Card.LongShot => game.KeepAttackDistance ? "保留距离" : "距离 −3",
                    Card.ArmorPiercer => "并穿甲",
                    Card.LastShot => game.Distance==0 ? DistanceGain(3) : "需距离为 0",
                    Card.FeintShot => "保留弓力",
                    Card.TwinEagles => "再中一敌",
                    Card.OpportunityShot => "击杀返弓力",
                    Card.CloudPiercer => "弓力伤害翻倍",
                    Card.HeartShot => "穿甲",
                    _ => null
                };
                if(card==Card.BowStrike || card==Card.Snipe || card==Card.CloseShot ||
                    card==Card.TurningShot || card==Card.ArmorPiercer) {
                    if(card==Card.BowStrike && note==null) note="距离不变";
                    if(game.PiercesGuard(card))
                        note=card==Card.ArmorPiercer || note==null ? "穿甲" : "穿甲 · "+note;
                    return Hit(initial,game.ArrowDamage(card,target)).WithRules(move,
                        card==Card.Snipe && game.MasterArcherActive?"若距离为 2 至 6":null,game.BonusActive(card),note);
                }
                if(game.PiercesGuard(card) && note!="穿甲") note=note==null ? "穿甲" : "穿甲 · "+note;
                return Hit(initial,game.ArrowDamage(card,target),note);
            }
            if(IsSquadOrder(card) || card==Card.Elite || card==Card.ShieldAdvance || card==Card.ShieldCrash) {
                game.SquadPreview(card,out int initial,out int live,target);
                if(card==Card.ShieldCrash) return Hit(initial,live,$"全敌 · {game.ShieldCount} 队");
                string note=card==Card.Elite ? "每队攻击 2 次" : card==Card.RaidSquad ? "召唤 · 攻击 2 次" :
                    card==Card.IronTorrent ? "虎豹骑齐攻" : $"盾兵 {game.ShieldCount} 队";
                return new HandLabel("总伤害",initial,live,note);
            }
            if(IsCavalrySchool(card) && IsAttack(card)) {
                int power=game.NewAttackBase(card);
                string note=card switch {
                    Card.Sling or Card.RideShoot => DistanceLoss(game.DistanceCost(card)),
                    Card.PiercingLance => "破防 "+5*u,
                    Card.Trample => "击杀距离 +2",
                    _ => null
                };
                int hits=card==Card.RideShoot ? game.DistanceCost(card) : 1;
                var hit=new HandLabel("伤害",game.NewAttackBase(card,false),game.Damage(power+game.SoloBonus,target),note,
                    hits,hits>1 ? game.FollowUpDamage(power,target) : null);
                if(card==Card.LoneStrike) return hit.WithRules(move,included:game.Lone);
                return card==Card.SwallowSpear ? hit.WithRules(move,game.ChargedThisTurn?DistanceGain(1)+"，抽1张牌":null) : hit;
            }
            if(game.LifeCost(card)>0 && game.Health<=game.LifeCost(card) && !game.UnyieldingReady)
                return new HandLabel(HandLabel.FromFace(move.Text).Main,"生命不足","需要不屈");
            switch(card) {
                case Card.Strike: return Hit(game.StrikePower,game.Damage(game.StrikePower+game.SoloBonus,target));
                case Card.Overlord: return Hit(8*u,game.Damage(8*u,target));
                case Card.Counter: return Hit(game.CounterInitial,game.Damage(game.CounterBase+game.SoloBonus,target)).WithRules(move,included:game.BonusActive(card));
                case Card.ShieldStrike: return Hit(game.ShieldPower,game.Damage(game.ShieldPower,target));
                case Card.CoveredStrike: return Hit(2*u,game.Damage(game.CoveredStrikeBase,target)).WithRules(move,included:game.BonusActive(card));
                case Card.ShieldBash: case Card.GuardAssault:
                    return game.Guard==0 ? new HandLabel("防御转伤害","需要防御") :
                        Fixed(game.Guard,card==Card.ShieldBash?$"防御 −{game.Guard}":"保留防御");
                case Card.BreakRanks: return game.Guard<2*u ? new HandLabel("全敌固定伤害","防御的一半","需要防御 "+2*u) :
                    new HandLabel("固定伤害",game.Guard/2,game.Guard/2,$"全敌 · 防御 −{game.Guard}");
                case Card.DefyDeath: return Fixed(game.MissingLife,"已损生命");
                case Card.Flood: return new HandLabel("全敌",game.FloodDamage,game.FloodDamage,"固定伤害");
                case Card.Guard: case Card.SwordGuard: return Guard(game.GuardBase,game.GuardValue);
                case Card.Sheathe: return Guard(u,game.SheatheGuard,game.ComboPlayedThisTurn?"抽1张牌":"连击后抽1张牌");
                case Card.HiddenSword: return Guard(2*u,game.SkirmishGuard).WithRules(move);
                case Card.CartShield: return Guard(2*u,2*u,"不受阵势影响");
                case Card.Stronghold: return Guard(5*u,game.StrongholdGuard).WithRules(move);
                case Card.CavalryCover: return Guard(game.Points(game.Distance),game.CoverGuard,"保留距离");
                case Card.CoverShot: return Guard(game.CoverShotBase,game.CoverShotGuard,"保留距离");
                case Card.ReformRanks: return Guard(2*u,game.ReformGuard).WithRules(move,game.ChargedThisTurn?"额外"+DistanceGain(1):null);
                case Card.ReinIn: return ReinInLabel();
                case Card.MountedGuard: return Guard(2*u,game.MountedGuardValue,$"骑兵 {game.CavalryCount} 队");
                case Card.RestHorse: return Guard(3*u,game.CavalryDefense(3)).WithRules(move);
                case Card.RegimentalRest: return Guard(u*game.CavalryCount,game.CavalryDefense(game.CavalryCount)).WithRules(move);
                case Card.LoneGuard: return Guard(2*u,game.CavalryDefense(game.Lone?5:2)).WithRules(move,included:game.BonusActive(card));
                case Card.BowGuard: return Guard(game.BowGuardBase,game.BowGuardValue);
                case Card.Skirmish: return Guard(2*u,game.SkirmishGuard,DistanceGain(1));
                case Card.SteadyBreath: return Guard(2*u,game.SkirmishGuard,GainText("弓力",2,details));
                case Card.AwaitOpening: return Guard(game.PowerGuardBase,game.PowerGuard,"保留弓力");
                case Card.RangeGuard: return new HandLabel("防御",game.RangeGuardBase,game.RangeGuardValue,
                    DistanceLoss(System.Math.Min(2,game.Distance)),unit:"点");
                case Card.ShieldGuard: return Guard(3*u,game.ShieldGuardValue);
                case Card.United: return Guard(3*u,game.ShieldGuardValue).WithRules(move);
                case Card.BackToWater: return Guard(3*u,game.BackToWaterGuard).WithRules(move,included:game.BonusActive(card));
                case Card.BloodShield: return Guard(5*u,game.BloodShieldGuard,game.Health<=u?"触发不屈":"生命 −"+u);
                case Card.ReadMoves: return Guard(3*u,game.ShieldGuardValue).WithRules(move);
                case Card.ShieldSpikes: return Guard(2*u,game.SpikeGuard,"每击反伤 "+u);
                case Card.SideBySide: return Guard(2*u*game.ShieldCount,game.SideBySideGuard,$"盾兵 {game.ShieldCount} 队");
                case Card.Parry: return Guard(3*u,game.ShieldGuardValue,"全挡反击 "+HandLabel.Number(game.CounterDamage(2*u),2*u));
                case Card.DesperateCounter:
                    if(game.RevisedCards) return Guard(2*u,game.DesperateGuard).WithRules(move,
                        "全挡反击 "+HandLabel.Number(game.CounterDamage(game.DesperatePower),2*u),
                        extra:game.BonusActive(card) ? "反击 +30（已计入）" : null);
                    return new HandLabel("反击",2*u,game.CounterDamage(game.DesperatePower)).WithRules(move,included:game.BonusActive(card));
            }
            return UtilityLabel(card,move,details);
        }

        HandLabel UtilityLabel(Card card,Tactic move,List<HandValue> details)
        {
            string Gain(int n) => GainText("距离",n,details);
            string Draw(int n) => $"抽{n}张牌";
            string Power(int n) => GainText("弓力",n,details);
            string Boost(int n,bool grain=false) {
                if(details!=null && n!=1) {
                    var value=new HandValue(grain?"粮草":"抽牌",1);
                    if(card==Card.Courier) value.Step("骑兵",n);
                    else value.Step(card,n);
                    details.Add(value);
                }
                string number=HandLabel.Number(n,1,grain);
                return grain ? "粮草 "+number : "抽"+number+"张牌";
            }
            if(card==Card.BloodRecruit) {
                if(game.RiderCapacity==0) return new HandLabel("召唤盾兵","暂无空位");
                return new HandLabel("召唤盾兵 1 队",game.Health<=game.Scale?"触发不屈":$"生命 −{game.Scale}",
                    game.Riders.Count>=game.RiderCapacity?"替换最早一队":null);
            }
            if((card==Card.DodgeIntent && game.DodgeIntentActive) || (card==Card.SwordTraining && game.SwordTrainingActive) ||
                (card==Card.Intimidate && game.IntimidateActive) || (card==Card.Redirect && game.RedirectActive)) {
                var face=HandLabel.FromFace(move.Text);
                return new HandLabel(face.Main,face.Keyword,IsAbility(card)?"已生效":"本回合已生效");
            }
            if((card==Card.VolleyPower && game.VolleyPowerActive) ||
                (card==Card.HoldGround && game.HoldGroundActive)) return new HandLabel(HandLabel.FromFace(move.Text).Main,"已生效");
            if(game.LifeCost(card)>0 && game.Health<=game.LifeCost(card))
                return new HandLabel(card==Card.BitterRuse?Draw(2):"下张牌免费","触发不屈");
            switch(card) {
                case Card.Thunder: return new HandLabel("额外回合 +1");
                case Card.Draw: return new HandLabel(Draw(2));
                case Card.LongRaid: return new HandLabel(Gain(game.Distance),"距离翻倍");
                case Card.DrawBow: return new HandLabel(Gain(1),game.RevisedCards ? Power(1) : null);
                case Card.Retreat: case Card.Conceal: case Card.Whip: return new HandLabel(Gain(1));
                case Card.Dust: return new HandLabel(Gain(3));
                case Card.NightRide: return new HandLabel(Gain(2),"下回合少抽1张牌");
                case Card.CheckReins: return new HandLabel(Gain(2)).WithRules(move);
                case Card.FeignRetreat: return new HandLabel(Gain(1)).WithRules(move);
                case Card.Cavalry: return game.RiderCapacity==0 ? new HandLabel("召唤骑兵","暂无空位") : new HandLabel($"骑兵 {game.NewRiderLife} 血","回合初攻击");
                case Card.ChargeRecruit:
                    if(game.NoRecruit) return new HandLabel(game.ChargedThisTurn?Gain(1):"距离 +1","需本回合打出过",ChargeCardLabel);
                    if(game.RiderCapacity==0) return new HandLabel("召唤骑兵","暂无空位");
                    string recruit=game.Riders.Count>=game.RiderCapacity ? "替换最早一队" : "召唤 1 队骑兵";
                    return new HandLabel(recruit).WithRules(move,game.ChargedThisTurn ? "额外"+Gain(1) : null);
                case Card.FlankingRide: return new HandLabel(GainText("距离",game.FlankingGain,details,1),$"骑兵 {game.CavalryCount} 队");
                case Card.DismissRiders:
                    int riders=game.CavalryCount;
                    if(riders==0) return new HandLabel("遣散全部骑兵","需要骑兵");
                    return new HandLabel($"遣散{riders}队骑兵",Draw(game.PreviewDrawCount(riders)),$"粮草 +{riders}");
                case Card.Restock: case Card.SwordCall: case Card.FillQuiver:
                    int fetched=game.PreviewFetchCount(card);
                    string kind=card==Card.SwordCall?"连击牌":"攻击牌";
                    if(card==Card.Restock) return new HandLabel(fetched==0?"无法取回攻击牌":$"取回{fetched}张攻击牌",DistanceLoss(game.DistanceCost(card)));
                    if(fetched==0) return new HandLabel("无法取得"+kind);
                    return new HandLabel("从抽牌堆随机取",$"{fetched}张{kind}");
                case Card.GrainRaid: return game.GainedDistance ?
                    new HandLabel(Boost(game.RaidGrain,true),"本回合已增加距离") : HandLabel.FromFace(move.Text);
                case Card.Courier: return game.BonusActive(card) ? new HandLabel(Boost(game.CourierDraw),"我方有骑兵") : HandLabel.FromFace(move.Text);
                case Card.Plunder:
                    if(game.PlunderedThisTurn) return new HandLabel("粮草 +2","本回合已用");
                    return game.SpentDistanceThisTurn ? new HandLabel("粮草 +2","本回合可用") : HandLabel.FromFace(move.Text);
                case Card.Forage: return new HandLabel("粮草 +"+game.CavalryCount,game.ForagedThisTurn?"已使用":"每回合一次");
                case Card.Recruit: return new HandLabel(Draw(2),game.BonusActive(card)?"召唤骑兵":null);
                case Card.SwordCourage: return game.BonusActive(card) ? new HandLabel("我方全体","本回合士气 +4","生命低于一半") : HandLabel.FromFace(move.Text);
                case Card.Breeze: return game.NoAttacksInHand ? new HandLabel(Boost(2),"手中没有攻击牌") : HandLabel.FromFace(move.Text);
                case Card.StringWind when game.StringWindActive: return new HandLabel(HandLabel.FromFace(move.Text).Main,"已生效");
                case Card.RelaxString: return new HandLabel(Draw(game.PreviewDrawCount(game.BowPower/2)),
                    game.BowPower>0?$"弓力 −{game.BowPower}":"弓力不变");
                case Card.FallBackDraw: return new HandLabel(Gain(1),Power(2));
                case Card.DrawString: case Card.MoonBow:
                    int gain=card==Card.MoonBow?6:3;
                    return new HandLabel(Power(gain),game.PowerAfterGain(gain)==game.BowLimit?"满弦":null);
                case Card.Nock: return new HandLabel(Power(1),Draw(1));
                case Card.PullString: return new HandLabel(Power(3),"距离 −1");
                case Card.HoldBreath:
                    return game.BonusActive(card) ? new HandLabel(Power(2)).WithRules(move) :
                        new HandLabel(Power(2),"本回合已打出攻击牌","不再额外获得弓力");
                case Card.Tumble: return new HandLabel(Gain(1),Draw(1));
                case Card.Hare: return new HandLabel(Gain(3),Draw(2),"距离为 0 时可用");
                case Card.QuickStep: return new HandLabel(Gain(2),"抽1张牌，弃1张牌");
                case Card.QuickRetreat: return new HandLabel(Gain(2)).WithRules(move);
                case Card.Sidestep: return new HandLabel(game.Distance%2==1?Gain(1):game.Distance>0?"距离 −1":"距离不变",Draw(1));
                case Card.ShedGuard: return new HandLabel(Gain(game.DistanceFromGuard),game.Guard>0?$"防御 −{game.Guard}":"防御不变");
                case Card.Stockpile: return new HandLabel($"下回合粮草 +{game.ReserveGrain}","按当前距离估算");
                case Card.Roam when game.Roaming: return new HandLabel("抽1张牌","已生效",$"还可抽{game.RoamDrawsLeft}张牌");
                case Card.Meteor when game.MeteorActive: return new HandLabel("抽1张牌","已生效",$"还可抽{game.MeteorDrawsLeft}张牌");
                case Card.ChaseWind when game.ChasingWind: return new HandLabel("抽1张牌","已生效",$"还可抽{game.WindDrawsLeft}张牌");
                case Card.DoubleBack: return game.MovedBothWays ? new HandLabel(Boost(3),"距离已有增有减") :
                    HandLabel.FromFace(move.Text);
                case Card.Bide: return game.Distance==0 ? new HandLabel(Boost(2),"距离为 0") : HandLabel.FromFace(move.Text);
                case Card.HiddenBlade: return new HandLabel(Draw(2),"防御 −"+2*game.Scale);
                case Card.ShedArmor: return new HandLabel("粮草 +1","防御 −"+3*game.Scale);
                case Card.ShieldReinforcements:
                case Card.ShieldSummon when !game.LegacyShieldAttack:
                    if(game.RiderCapacity==0) return new HandLabel("召唤盾兵","暂无空位");
                    int count=card==Card.ShieldSummon?1:Mathf.Min(2,game.RiderCapacity);
                    return new HandLabel($"召唤盾兵 {count} 队","回合初防 +"+(game.BulwarkActive?3:1)*game.Scale);
                case Card.Replenish: return game.CanReplenishBySummoning ? new HandLabel("召唤盾兵",$"生命 {game.ShieldLife}") :
                    new HandLabel(game.ShieldCount==0?"暂无空位":$"盾兵恢复 {game.ReplenishLife}");
            }
            // Other utility cards already supply a short, version-specific face.
            return HandLabel.FromFace(move.Text);
        }
    }
}
