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
            internal readonly string Main, Keyword, LastLine, Stat, Current;
            const string Up="#006440",Down="#AF2419";

            internal HandLabel(string main,string keyword=null,string lastLine=null)
            {
                Main=main;
                Keyword=keyword;
                LastLine=lastLine;
                Stat=Current=null;
            }

            internal static HandLabel FromFace(string text)
            {
                int first=text.IndexOf('\n');
                if(first<0) return new HandLabel(text);
                int last=text.LastIndexOf('\n');
                if(first==last) return new HandLabel(text.Substring(0,first),text.Substring(first+1));
                return new HandLabel(text.Substring(0,first),text.Substring(first+1,last-first-1),text.Substring(last+1));
            }

            internal static string Number(int value,int initial)
            {
                if(value==initial) return value.ToString();
                string color=value>initial ? Up : Down;
                return $"<color={color}>{value}</color>";
            }

            internal HandLabel(string stat,int initial,int current,string keyword=null,int hits=1,int? later=null,string lastLine=null)
            {
                LastLine=lastLine;
                Stat=stat;
                Keyword=keyword;
                string repeat=hits>1 ? "×"+hits : "";
                Current=Number(current,initial);
                if(hits>1 && later.HasValue && later.Value!=current)
                    Current+="＋"+Number(later.Value,initial)+(hits>2 ? "×"+(hits-1) : "");
                else Current+=repeat;
                Main=stat+" "+Current;
            }
        }

        void HandLine(float x,float y,float w,float h,string text,int preferred,bool bold)
        {
            bool previous=style.richText;
            style.richText=true;
            int size=FitLabel(text,w,preferred,bold);
            if(size==12 && w<90) {
                style.fontSize=size;
                float used=style.CalcSize(measureLabel).x;
                if(used>w) size=Mathf.Max(8,Mathf.FloorToInt(size*w/used));
            }
            Text(x,y,w,h,text,size,Ink,true,bold);
            style.richText=previous;
        }

        void DrawHandText(float x,float y,float w,HandLabel label)
        {
            if(label.LastLine!=null) {
                HandLine(x,y-1,w,22,label.Main,19,label.Stat!=null);
                HandLine(x,y+20,w,22,label.Keyword,20,label.Stat==null);
                HandLine(x,y+41,w,22,label.LastLine,18,false);
                return;
            }
            bool two=!string.IsNullOrEmpty(label.Keyword);
            HandLine(x,y,w,two?32:62,label.Main,two?24:27,true);
            if(two) HandLine(x,y+31,w,29,label.Keyword,21,false);
        }

        void DrawCompactHandText(float x,float y,float w,HandLabel label)
        {
            // On narrow strips keep a readable number. Raising a card shows both lines at full size.
            string main=label.Main, note=label.Keyword;
            bool Fits(string text,bool bold) {
                if(string.IsNullOrEmpty(text)) return true;
                bool previous=style.richText;
                style.richText=true;
                int size=FitLabel(text,w,15,bold);
                style.richText=previous;
                return size==15;
            }
            if(label.Stat==null && label.LastLine!=null && (!Fits(main,true) || !Fits(note,false))) {
                main=label.Keyword;
                note=null;
            }
            if(!Fits(note,false)) note=null;
            if(!Fits(main,true)) {
                if(label.Stat!=null) {
                    main=label.Stat;
                    note=label.Current;
                } else {
                    int split=main.IndexOf(' ');
                    if(split<1 || split>4) split=(main.Length+1)/2;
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

        HandLabel HandText(Card card,Tactic move,Enemy target=null)
        {
            int u=game.Scale;
            string DistanceGain(int amount) => "距离 +"+(game.DistanceAfterGain(amount)-game.Distance);
            HandLabel Fixed(int amount,string note) => new HandLabel("固定伤害",amount,target==null ? amount : game.PreviewAttack(card,target),note);
            HandLabel Guard(int initial,int live,string note=null) => new HandLabel("防御",initial,live,note);
            HandLabel Hit(int initial,int live,string note=null) => new HandLabel("伤害",initial,live,note);
            string clear=game.KeepAttackDistance ? "保留距离" : "距离清零";

            if(IsCharge(card)) {
                bool keep=!game.ChampionUsed && game.Treasures.Contains(Treasure.ChampionSeal);
                string note=card==Card.MassCharge ? "骑兵齐攻" : card==Card.SweepCharge ? "全体前排" :
                    card==Card.Decapitate ? "孤骑越阵" : "距离清零";
                if(card==Card.MassCharge) {
                    game.SquadPreview(card,out int initial,out int current,target);
                    return new HandLabel("总伤害",initial,current,keep?"齐攻 · 留距抽一":note);
                }
                return Hit(game.ChargePower(card,false),game.Damage(game.ChargePower(card),target),keep?"留距抽一":note);
            }
            if(IsSwordAttack(card)) {
                game.SwordHits(card,target,out int first,out int later);
                string note=card switch {
                    Card.InsightStrike => "破绽 2 轮",
                    Card.SwordWave => game.ComboPlayedThisTurn ? "免费" : "连击后免费",
                    Card.BambooBreak => "连击追加",
                    Card.ChaseMoon => game.ComboPlayedThisTurn ? "抽 1 张" : "连击后抽 1",
                    Card.LotusSong => "击杀转移",
                    _ => IsForestStrike(card) ? ForestEffect : "连击"
                };
                return new HandLabel("伤害",game.SwordHitBase(card),first,note,game.SwordHitsFor(card),later);
            }
            if(SingleSword(card) || card==Card.SwordStorm) {
                int initial=game.SwordBaseUnits(card)*u, damage=game.SingleSwordDamage(card,target);
                if(card==Card.SwordStorm) return game.DiscardAttacks==0 ? new HandLabel("弃牌堆中","无攻击牌") :
                    new HandLabel("首剑",initial,damage,$"随机 {game.DiscardAttacks} 剑");
                string note=card switch {
                    Card.Rainbow => "穿甲",
                    Card.PierceHeart => "破绽增伤",
                    Card.ShadowStrike => "越阵",
                    Card.TenSteps => "越阵 · 击杀回手",
                    _ => move.Text.Substring(move.Text.IndexOf('\n')+1)
                };
                return Hit(initial,damage,note);
            }
            if(IsVolley(card)) {
                if(card==Card.SunShot && !game.AtFullTension) return new HandLabel("需要满弦","全敌穿甲");
                string note=card==Card.SunShot ? "穿甲" : card==Card.HighVolley ? clear :
                    card==Card.Hunt ? "击杀距离 +2" : "保留距离";
                return new HandLabel("全敌",card==Card.ArrowRain?2*u:game.VolleyBase(card),game.VolleyDamage(card),note);
            }
            if(IsBowAttack(card)) {
                int initial=game.BowBase(card,false);
                if(card==Card.LongShot && game.Distance<game.DistanceCost(card)) return new HandLabel("需要距离 3","距离 ×"+2*u);
                if(card==Card.DoubleShot) {
                    game.DoubleShotHits(target,out int first,out int second);
                    return new HandLabel("伤害",initial,first,game.PiercesGuard(card)?"首箭穿甲":game.KeepAttackDistance?"保留距离":"每箭距离 −1",2,second);
                }
                if(card==Card.Barrage) return game.Distance==0 ? new HandLabel("需要距离 1","随机射击") :
                    new HandLabel("首箭",initial,game.ArrowDamage(card),game.PiercesGuard(card)?$"穿甲 · {game.Distance} 箭":$"随机 {game.Distance} 箭");
                string note=card switch {
                    Card.BowStrike => game.KeepAttackDistance ? "保留距离" : game.Distance>0 ? "距离 −1" : null,
                    Card.Snipe => "越阵 · "+DistanceGain(1),
                    Card.HalberdShot => "越阵 · "+clear,
                    Card.PartingShot => DistanceGain(1),
                    Card.RetreatingShot => game.Distance<3 ? DistanceGain(2) : "距离不足 3 时 +2",
                    Card.TrialShot => "抽 1 张",
                    Card.LongShot => game.KeepAttackDistance ? "保留距离" : "距离 −3",
                    Card.CloseShot => "近身增伤",
                    Card.TurningShot => "减少距离后更强",
                    Card.ArmorPiercer => game.PiercesGuard(card) ? "穿甲" : "距离 6 穿甲",
                    Card.LastShot => game.Distance==0 ? DistanceGain(3) : "需距离为 0",
                    Card.FeintShot => "保留弓力",
                    Card.TwinEagles => "再中一敌",
                    Card.OpportunityShot => "击杀返弓力",
                    Card.CloudPiercer => "弓力 ×2",
                    Card.HeartShot => "穿甲",
                    _ => null
                };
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
                    Card.LoneStrike => "孤骑",
                    Card.SwallowSpear => game.ChargedThisTurn ? "抽 1 张牌" : "冲锋后抽 1 张牌",
                    Card.Sling => "距离 −1",
                    Card.RideShoot => "距离 −"+game.DistanceCost(card),
                    Card.PiercingLance => "破防 "+5*u,
                    Card.Trample => "击杀距离 +2",
                    _ => null
                };
                int hits=card==Card.RideShoot ? game.DistanceCost(card) : 1;
                return new HandLabel("伤害",game.NewAttackBase(card,false),game.Damage(power+game.SoloBonus,target),note,
                    hits,hits>1 ? game.FollowUpDamage(power,target) : null,card==Card.SwallowSpear?"距离 +1":null);
            }
            if(game.LifeCost(card)>0 && game.Health<=game.LifeCost(card) && !game.UnyieldingReady)
                return new HandLabel("生命不足","需要不屈");
            switch(card) {
                case Card.Strike: return Hit(game.StrikePower,game.Damage(game.StrikePower+game.SoloBonus,target));
                case Card.Overlord: return Hit(8*u,game.Damage(8*u,target));
                case Card.Counter: return Hit(u,game.Damage(game.CounterBase+game.SoloBonus,target),"增加距离后更强");
                case Card.ShieldStrike: return Hit(game.ShieldPower,game.Damage(game.ShieldPower,target));
                case Card.CoveredStrike: return Hit(2*u,game.Damage(game.CoveredStrikeBase,target),"盾兵掩护");
                case Card.ShieldBash: case Card.GuardAssault:
                    return game.Guard==0 ? new HandLabel("需要防御") :
                        Fixed(game.Guard,card==Card.ShieldBash?"清空防御":"保留防御");
                case Card.BreakRanks: return game.Guard<2*u ? new HandLabel("需要防御 "+2*u) :
                    new HandLabel("固定伤害",game.Guard/2,game.Guard/2,"全敌 · 清空防御");
                case Card.DefyDeath: return Fixed(game.MissingLife,"已损生命");
                case Card.Flood: return new HandLabel("全敌",game.FloodDamage,game.FloodDamage,"固定伤害");
                case Card.Guard: case Card.SwordGuard: return Guard(u,game.GuardValue);
                case Card.Sheathe: return Guard(u,game.GuardValue,game.ComboPlayedThisTurn?"抽 1 张":"连击后抽 1");
                case Card.HiddenSword: return Guard(2*u,game.SkirmishGuard,"剑意 +2");
                case Card.CartShield: return Guard(2*u,2*u,"不受阵势影响");
                case Card.Stronghold: return Guard(5*u,game.StrongholdGuard,"全敌力竭 1 轮");
                case Card.CavalryCover: case Card.CoverShot: return Guard(game.Points(game.Distance),game.CoverGuard,"保留距离");
                case Card.ReformRanks: return Guard(2*u,game.ReformGuard,game.ChargedThisTurn?"距离 +"+game.ReformDistance:"冲锋后距离 +1");
                case Card.ReinIn: return Guard(3*u*game.DistanceCost(card),game.ReinGuard,"距离 −"+game.DistanceCost(card));
                case Card.MountedGuard: return Guard(2*u,game.MountedGuardValue,$"骑兵 {game.CavalryCount} 队");
                case Card.RestHorse: return new HandLabel("防御",3*u,game.CavalryDefense(3),"本回合未冲锋",lastLine:"下回合距离 +2");
                case Card.RegimentalRest: return Guard(u*game.CavalryCount,game.CavalryDefense(game.CavalryCount),"每队恢复 "+2*u);
                case Card.LoneGuard: return Guard(2*u,game.CavalryDefense(game.Lone?5:2),"孤骑");
                case Card.BowGuard: return Guard(game.BowGuardBase,game.BowGuardValue);
                case Card.Skirmish: return Guard(2*u,game.SkirmishGuard,DistanceGain(1));
                case Card.SteadyBreath: return Guard(2*u,game.SkirmishGuard,"弓力 +"+(game.PowerAfterGain(2)-game.BowPower));
                case Card.AwaitOpening: return Guard(game.Points(game.BowPower),game.PowerGuard,"保留弓力");
                case Card.RangeGuard: return Guard(game.Points(game.Distance*2),game.RangeGuardValue,"距离 −"+Mathf.Min(2,game.Distance));
                case Card.ShieldGuard: return Guard(3*u,game.ShieldGuardValue);
                case Card.United: return Guard(3*u,game.ShieldGuardValue,"阵势 +2");
                case Card.BackToWater: return Guard(3*u,game.BackToWaterGuard,"背水");
                case Card.BloodShield: return Guard(5*u,game.BloodShieldGuard,game.Health<=u?"触发不屈":"生命 −"+u);
                case Card.ReadMoves: return Guard(3*u,game.ShieldGuardValue,"全挡下轮抽牌");
                case Card.ShieldSpikes: return Guard(2*u,game.SpikeGuard,"每击反伤 "+u);
                case Card.SideBySide: return Guard(2*u*game.ShieldCount,game.SideBySideGuard,$"盾兵 {game.ShieldCount} 队");
                case Card.Parry: return Guard(3*u,game.ShieldGuardValue,"全挡反击 "+HandLabel.Number(game.CounterDamage(2*u),2*u));
                case Card.DesperateCounter: return new HandLabel("反击",2*u,game.CounterDamage(game.DesperatePower),"完全格挡");
            }
            return UtilityLabel(card,move);
        }

        HandLabel UtilityLabel(Card card,Tactic move)
        {
            string Gain(int n) => "距离 +"+(game.DistanceAfterGain(n)-game.Distance);
            string Draw(int n) => $"抽 {n} 张";
            string Power(int n) => "弓力 +"+(game.PowerAfterGain(n)-game.BowPower);
            if(card==Card.BloodRecruit) {
                if(game.RiderCapacity==0) return new HandLabel("暂无空位");
                return new HandLabel(game.Health<=game.Scale?"触发不屈":$"生命 −{game.Scale}",
                    game.Riders.Count>=game.RiderCapacity?"替换最早一队":"召唤盾兵 1 队");
            }
            if((card==Card.DodgeIntent && game.DodgeIntentActive) || (card==Card.VolleyPower && game.VolleyPowerActive) ||
                (card==Card.HoldGround && game.HoldGroundActive)) return new HandLabel("已生效");
            if(game.LifeCost(card)>0 && game.Health<=game.LifeCost(card))
                return new HandLabel("触发不屈",card==Card.BitterRuse?Draw(2):"下张牌免费");
            switch(card) {
                case Card.PaperStrategy: return new HandLabel("抽 2 · 士气 +3","自身破绽 1 轮");
                case Card.Weaken: return new HandLabel("力竭 2 轮");
                case Card.Expose: return new HandLabel("破绽 2 轮");
                case Card.FindGap: return new HandLabel("破绽 1 轮");
                case Card.Doubt: return new HandLabel("狐疑 1 轮");
                case Card.Fury: return new HandLabel("下次伤害 ×2","可叠加");
                case Card.Thunder: return new HandLabel("额外回合 +1");
                case Card.Draw: return new HandLabel(Draw(2));
                case Card.LongRaid: return new HandLabel(Gain(game.Distance),"距离翻倍");
                case Card.Retreat: case Card.DrawBow: case Card.Conceal: case Card.Whip: return new HandLabel(Gain(1));
                case Card.Dust: return new HandLabel(Gain(3));
                case Card.NightRide: return new HandLabel(Gain(2),"下回合少抽 1");
                case Card.CheckReins: return new HandLabel(Gain(2),"冲锋后可用");
                case Card.FeignRetreat: return new HandLabel(Gain(1),"力竭 1 轮");
                case Card.Cavalry: return game.RiderCapacity==0 ? new HandLabel("暂无空位") : new HandLabel($"骑兵 {game.NewRiderLife} 血","回合初攻击");
                case Card.ChargeRecruit:
                    if(game.RiderCapacity==0) return new HandLabel("暂无空位");
                    string recruit=game.Riders.Count>=game.RiderCapacity ? "替换最早一队" : "召唤 1 队骑兵";
                    return new HandLabel(recruit,game.ChargedThisTurn ? Gain(1) : "冲锋后距离 +1");
                case Card.FlankingRide: return new HandLabel(Gain(game.FlankingGain),$"骑兵 {game.CavalryCount} 队");
                case Card.GrainRaid: return new HandLabel("粮草 +"+game.RaidGrain,game.GainedDistance?"已增加距离":"增加距离后多得 1");
                case Card.Courier: return new HandLabel(Draw(game.CourierDraw),"骑兵强化");
                case Card.Plunder: return new HandLabel("粮草 +2",game.PlunderedThisTurn?"本回合已用":game.SpentDistanceThisTurn?"本回合可用":"须冲锋消耗距离");
                case Card.Regroup: return new HandLabel(Draw(2),game.BonusActive(card)?"取回后撤":"无后撤可取");
                case Card.Forage: return new HandLabel("粮草 +"+game.CavalryCount,game.ForagedThisTurn?"已使用":"每回合一次");
                case Card.Recruit: return new HandLabel(Draw(2),game.BonusActive(card)?"召唤骑兵":null);
                case Card.SwordCourage: return new HandLabel(game.BonusActive(card)?"士气 +4":"士气 +2","半血强化");
                case Card.Breeze: return new HandLabel(Draw(game.NoAttacksInHand?2:1),"无攻击增强");
                case Card.SwordTraining: return game.SwordTrainingActive ? new HandLabel("已生效") :
                    new HandLabel("每命中 3 剑","剑意 +1");
                case Card.SwordChime: return new HandLabel("每 3 张连击",Draw(1));
                case Card.SwordWind: return new HandLabel(Draw(2),"连击减费");
                case Card.StringWind: return game.StringWindActive ? new HandLabel("已生效") :
                    new HandLabel("单次耗弓力 3+","距离 +1");
                case Card.RelaxString: return new HandLabel(Draw(game.BowPower/2),"清空弓力");
                case Card.FallBackDraw: return new HandLabel(Gain(1),Power(2));
                case Card.DrawString: case Card.MoonBow:
                    int gain=card==Card.MoonBow?6:3;
                    return new HandLabel(Power(gain),game.PowerAfterGain(gain)==game.BowLimit?"满弦":null);
                case Card.Nock: return new HandLabel(Power(1),Draw(1));
                case Card.PullString: return new HandLabel(Power(3),"距离 −1");
                case Card.HoldBreath: return new HandLabel(Power(2),"未攻再加 2");
                case Card.Tumble: return new HandLabel(Gain(1),Draw(1));
                case Card.Hare: return new HandLabel(Gain(3),Draw(2));
                case Card.QuickStep: return new HandLabel(Gain(2),"抽 1 弃 1");
                case Card.QuickRetreat: return new HandLabel(Gain(2),game.BonusActive(card)?Draw(1):"近身抽牌");
                case Card.Sidestep: return new HandLabel(game.Distance%2==1?Gain(1):game.Distance>0?"距离 −1":"距离不变",Draw(1));
                case Card.ShedGuard: return new HandLabel(Gain(game.DistanceFromGuard),"清空防御");
                case Card.Stockpile: return new HandLabel("粮草 +"+game.ReserveGrain,"下回合");
                case Card.Roam when game.Roaming: return new HandLabel("已生效",$"还可抽 {game.RoamDrawsLeft} 张");
                case Card.Meteor when game.MeteorActive: return new HandLabel("已生效",$"还可抽 {game.MeteorDrawsLeft} 张");
                case Card.ChaseWind: return game.ChasingWind ? new HandLabel("已生效",$"还可抽 {game.WindDrawsLeft} 张") :
                    HandLabel.FromFace(move.Text);
                case Card.DoubleBack: return new HandLabel(Draw(game.MovedBothWays?3:1),game.MovedBothWays?"距离已有增有减":"距离有增有减时",game.MovedBothWays?null:"多抽 2 张牌");
                case Card.Bide: return new HandLabel(Draw(game.Distance==0?2:1),"近身增强");
                case Card.HiddenBlade: return new HandLabel(Draw(2),"防御 −"+2*game.Scale);
                case Card.ShedArmor: return new HandLabel("粮草 +1","防御 −"+3*game.Scale);
                case Card.ReformShields: return new HandLabel(Draw(1),game.BonusActive(card)?"取回防御":"无防御可取");
                case Card.Intimidate when game.IntimidateActive:
                case Card.Redirect when game.RedirectActive: return new HandLabel("本回合已生效");
                case Card.ShieldReinforcements:
                case Card.ShieldSummon when !game.LegacyShieldAttack:
                    if(game.RiderCapacity==0) return new HandLabel("暂无空位");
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
