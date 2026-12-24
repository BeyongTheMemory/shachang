using System;
using System.Collections.Generic;

namespace Shachang
{
    // Persistent replay IDs. Append new cards and map their art in Jieting.DrawCardArt.
    public enum Card
    {
        Strike, Guard, Cavalry, Retreat, Charge,
        Wind, Dust, Counter, Tiger, Elite,
        MassCharge, Scout, Drum, FirstDrum, SecondDrum,
        ThirdDrum, Doubt, Thunder, Supply, Draw,
        Qingye, Wound, Fury, Weaken, Expose, Stronghold, PaperStrategy, Flood, LeadCharge, LongRaid,
        CavalryCover, GrainRaid, Courier, ReformRanks, Plunder, Regroup,
        ReinIn, TravelLight, SpurOn, MountedGuard, Forage, Recruit, Rescue,
        BridgeThree, BridgeTwo, BridgeOne, Recall, SwordStrike, SwordGuard, InsightStrike, Fervor,
        ForestStrike, FreeForestStrike, Lamplight, Relentless, Dismantle,
        ShieldStrike, ShieldGuard, ShieldWall, ShieldSummon,
        BowStrike, BowGuard, Conceal, Precision, SwordWave, ArrowRain, MountedArchery,
        ShieldBash, ShieldSpikes, SideBySide, Replenish, IronWall, ShieldAdvance, Snipe, Immovable,
        PartingShot, QuickRetreat, CloseShot, LongShot, ChaseWind,
        HiddenBlade, CoveredStrike, ReformShields, GuardAssault, Brotherhood, Bulwark,
        Lure, Skirmish, DoubleShot, TurningShot, Sidestep, LayAmbush,
        RetreatGuard, Pursuit, FullDraw, HighVolley, ArmorPiercer, LastShot, CoverShot, Restock,
        BambooBreak,
        FlyingGeneral, MasterArcher, LightningRide, Unerring, HalberdShot,
        Parry, Redirect, PatientDefense,
        FieryAssault,
        DrawBow, RetreatingShot, Calibrate, ShedGuard, BreakWind,
        Roam, SwiftWind, Barrage, RangeGuard, ArrowMomentum, Hunt, Stockpile,
        ReadMoves, Intimidate, ShieldReinforcements, ShieldCrash, ShedArmor, BreakRanks,
        BitterRuse, BurnBlood, BloodShield, BackToWater, BloodValor, LivingWall, DefyDeath, DesperateCounter,
        Unyielding, StandFirm,
        Tumble, LightPack, TrialShot, DoubleBack, Bide, ScoutPath, QuickStep,
        Flow, Meteor, FreeStep, Hare, HoldFire, PerfectAim, FillQuiver,
        Swallow, ChaseMoon, FlowingSword, SwordWind, SwordChime, TenBlades,
        TemperSword, HiddenSword, FocusSword, Rainbow, ThroatCut, SplitSky,
        SnowStep, SwallowTurn, Shift, RippleStep, Wandering, LeaveNoTrace,
        BackEdge, FlyingSword, SwordCall, SwallowReturn, SwordControl, SwordStorm,
        FindGap, PierceHeart, ShadowStrike, FatalCut, BrushOff, TenSteps,
        Breeze, SwordCourage, Sheathe, DrinkAlone, LotusSong, SwordUnity,
        Whip, NightRide, RestHorse, FineSteed, ReadyCharge, ThousandRide,
        Enlist, Barding, RegimentalRest, Veterans, RaidSquad, IronTorrent,
        CheckReins, SwallowSpear, LightCharge, ReturnCharge, Comeback, SevenCharges,
        Sling, FeignRetreat, RideShoot, Harass, Outflank, WindRider,
        PiercingLance, Trample, ExploitWin, Breakthrough, SweepCharge, Overrun,
        LoneStrike, LoneGuard, DismissRiders, LoneStand, UnityRide, Decapitate,
        Straggler, Nightmare, United,
        DrawString, Nock, SteadyBreath, FallBackDraw, HoldBreath, PullString, FeintShot,
        MoonBow, RestDraw, SustainedDraw, StandStill, HeavyBow, CloudPiercer, TwinEagles, RelaxString, AwaitOpening, OpportunityShot,
        CarvedBow, HeartShot, NockedArrow, SunShot, Overlord, Ferry, CartShield, FieldRations, MountainExit, BoatExit, ConquerorSpirit,
        ChargeRecruit, FlankingRide, SwordTraining, StringWind,
        DodgeIntent, VolleyPower, BloodRecruit, HoldGround, WaterRelief, Pincer, ChangeOrder
    }

    public enum CardRank { Huang, Xuan, Di, Tian }

    public readonly struct Tactic
    {
        public readonly string Name, Text, Detail;
        internal readonly string Effect;
        public readonly int Cost;
        public const string RetainRule="【保留】回合结束时留在手牌中。";
        public const string InnateLabel="天生", InnateRule="必定出现在起手牌";
        public const string AbilityLabel="战法", AbilityRule="【"+AbilityLabel+"】打出后，效果持续至本场战斗结束。";
        public const string ExhaustLabel="消失", TemporaryLabel="临时";
        public const string ExhaustRule="打出后移除，本场战斗不再抽到。";
        public const string TemporaryRule="本场战斗结束后移除。";
        public readonly bool Exhaust, Temporary, Unplayable, Retain;
        // Optional, side-effect-free condition for the card's bonus, independent of its cost.
        readonly Func<Battle,bool> bonus;
        public bool BonusActive(Battle battle) => bonus!=null && bonus(battle);
        public Tactic(string name, int cost, string text, string detail, bool exhaust = false, bool temporary = false,
            bool unplayable = false, Func<Battle,bool> bonus = null, bool retain = false)
        {
            Name=name; Cost=cost; Text=text;
            this.bonus=bonus;
            Exhaust=exhaust; Temporary=temporary; Unplayable=unplayable;
            Retain=retain;
            Effect=detail;
            Detail=WithTraits(detail,retain,exhaust,temporary);
        }

        internal string WithTraits(string text) => WithTraits(text,Retain,Exhaust,Temporary);

        static string WithTraits(string text,bool retain,bool exhaust,bool temporary)
        {
            if(retain) text+="\n"+RetainRule;
            if(exhaust) text+="\n【"+ExhaustLabel+"】"+ExhaustRule;
            if(temporary) text+="\n【"+TemporaryLabel+"】"+TemporaryRule;
            return text.TrimStart('\n');
        }
    }

    public enum Phase { Command, Held, Overrun, Escaped }

    // Version SC1. Keep integer overflow and sampling identical on Mono and IL2CPP.
    public sealed class RunRandom
    {
        uint state;
        internal RunRandom Copy() => new RunRandom(unchecked((int)state));
        public RunRandom(int seed) { state=unchecked((uint)seed); }
        public int Next(int bound)
        {
            if(bound<=0) throw new ArgumentOutOfRangeException(nameof(bound));
            unchecked {
                uint n=(uint)bound, threshold=(0u-n)%n;
                while(true) {
                    uint z=(state+=0x9e3779b9u);
                    z=(z^(z>>16))*0x21f0aaadu;
                    z=(z^(z>>15))*0x735a2d97u;
                    z^=z>>15;
                    if(z>=threshold) return (int)(z%n);
                }
            }
        }
    }

    public readonly struct RunAction
    {
        public readonly char Kind;
        public readonly int Index, Pick;
        public RunAction(char kind,int index,int pick)
        { Kind=kind; Index=index; Pick=pick; }
        // Four decimal digits for a discard index (L) or an archer selection (V).
        public override string ToString() => Kind=='L' || Kind=='V' ? $"{Kind}{Index}{Pick:D4}" : $"{Kind}{Index:X}{(Pick<0?"X":Pick.ToString())}";

        public const int MaxCodeLength=16384;

        // Verify a complete transcript against the rules before replacing a live run.
        public static bool TryRead(string input,out int seed,out RunAction[] actions)
            => TryRead(input,out seed,out actions,out _);

        public static bool TryRead(string input,out int seed,out RunAction[] actions,out string version)
        {
            return TryRead(input,out seed,out actions,out version,out _);
        }

        public static bool TryRead(string input,out int seed,out RunAction[] actions,out string version,out int shopUnlocks)
        {
            return TryRead(input,out seed,out actions,out version,out shopUnlocks,out _);
        }

        internal static bool TryRead(string input,out int seed,out RunAction[] actions,out string version,out int shopUnlocks,out Campaign verified,int lengthLimit=MaxCodeLength)
        {
            verified=null;
            shopUnlocks=0;
            version=Campaign.Version;
            seed=0;
            actions=Array.Empty<RunAction>();
            if(string.IsNullOrWhiteSpace(input) || input.Length>lengthLimit) return false;
            string[] parts=input.Trim().Split('-');
            bool code=parts.Length==3 && (Campaign.Supports(parts[0]) || Battle.HasSingleArmyDrums(parts[0]) || parts[0]=="SC31S" || parts[0]=="SC26S" || parts[0]=="SC22S" || parts[0]=="SC21S" || parts[0]=="SC2" || parts[0]=="SC1");
            if(!code && parts.Length!=1) return false;
            if(!int.TryParse(parts[code?1:0],out seed) || seed<0) return false;
            if(!code) return true;
            string log=parts[2];
            if(log.Length%3!=0) return false;
            version=parts[0];
            if(Campaign.HasShopUnlocks(version) && log.Length>=3 && log[0]=='U') {
                if(log[1]<'0' || log[1]>'9' || log[2]<'0' || log[2]>'9') return false;
                shopUnlocks=(log[1]-'0')*10+log[2]-'0';
                if(!TumuLoot.Valid(shopUnlocks) || shopUnlocks==0) return false;
                log=log.Substring(3);
            }
            bool memorial=Campaign.HasMemorial(version) && log.StartsWith("N1X",StringComparison.Ordinal);
            if(memorial) log=log.Substring(3);
            int tianUnlocks=0;
            if(Campaign.HasTianRewards(version) && log.Length>=3 && log[0]=='W') {
                int length=Campaign.HasChapterCards(version) ? 6 : 3;
                if(log.Length<length) return false;
                for(int i=1;i<length;i++) {
                    int digit=length==3 && i==1 ? "0123456789ABC".IndexOf(log[i]) : "0123456789".IndexOf(log[i]);
                    if(digit<0) return false;
                    tianUnlocks=tianUnlocks*10+digit;
                }
                if(tianUnlocks==0 || (tianUnlocks&~Campaign.TianMaskFor(version))!=0) return false;
                log=log.Substring(length);
            }
            int startingWins=0;
            if(Campaign.HasCardProgress(version) && log.Length>=3 && log[0]=='K') {
                if(log[1]<'0' || log[1]>'9' || log[2]<'0' || log[2]>'9') return false;
                startingWins=(log[1]-'0')*10+log[2]-'0';
                if(startingWins==0 || startingWins>CardGroup.Limit) return false;
                log=log.Substring(3);
            }
            var starters=Campaign.HasProfessions(version) ? StarterSet.LegacyCavalry : StarterSet.Cavalry;
            bool tutorialRun=Campaign.HasRandomOpening(version) && log.StartsWith("Q2X",StringComparison.Ordinal);
            if(tutorialRun || (Campaign.HasProfessions(version) && log.StartsWith("Q1X",StringComparison.Ordinal))) {
                starters=StarterSet.Cavalry;
                log=log.Substring(3);
            } else if(Campaign.HasProfessions(version) && log.Length>=3 && (log[0]=='G' || log[0]=='D')) {
                if(log[2]!='X' || !Campaign.TryProfessionSet(log[0],log[1],out starters) ||
                    (starters==StarterSet.Archer && !Campaign.HasEncounterOrders(version))) return false;
                log=log.Substring(3);
            } else if(log.Length>=3 && log[0]=='I') {
                if(!Campaign.HasInfantry(version) || log[2]!='X') return false;
                if(log[1]=='B') starters=StarterSet.Infantry;
                else if(log[1]=='A') starters=StarterSet.InfantryBamboo;
                else if(log[1]>='1' && log[1]<='9') starters=(StarterSet)(log[1]-'0');
                else return false;
                if(starters>Campaign.LatestInfantry(version)) return false;
                log=log.Substring(3);
            }
            if(Campaign.HasCardProgress(version) && starters!=StarterSet.Cavalry && starters!=StarterSet.Archer &&
               starters!=StarterSet.Infantry && starters!=StarterSet.Shield) return false;
            var campaign=Campaign.Supports(version) ? new Campaign(seed,version,shopUnlocks,starters,tutorialRun,memorial,tianUnlocks,startingWins) : null;
            var single=campaign==null ? new Battle(seed,version) : null;
            var parsed=new List<RunAction>(log.Length/3);
            for(int offset=0;offset<log.Length;offset+=3) {
                char kind=log[offset], arg=log[offset+2];
                int index=log[offset+1]-'0', pick=arg=='X'?-1:arg-'0';
                // The eleventh shop slot uses A so every action remains three characters.
                if((kind=='X' || kind=='O') && (log[offset+1]=='A' || log[offset+1]=='B')) index=10+log[offset+1]-'A';
                else if(kind=='B' && log[offset+1]=='A') index=10;
                else if(index<0 || index>9) return false;
                if(arg!='X' && (pick<0 || pick>9)) return false;
                var check=campaign?.Fight ?? single;
                if((kind=='P' || kind=='K' || kind=='E') && check?.State!=Phase.Command) return false;
                switch(kind) {
                    case 'A':
                        if(pick!=-1 || check==null || !check.Aid(index)) return false;
                        break;
                    case 'Z':
                        if(index!=0 || pick!=-1 || campaign==null || !campaign.EnterFinal()) return false;
                        break;
                    case 'R':
                        if(pick!=-1 || campaign==null || !campaign.Enter(index)) return false;
                        break;
                    case 'B':
                        if(pick!=-1 || campaign==null || !campaign.Buy(index)) return false;
                        break;
                    case 'F':
                        if(index!=0 || pick!=-1 || campaign==null || !campaign.RefreshShop()) return false;
                        break;
                    case 'M':
                        if(pick<0 || campaign==null || !campaign.DiscardTreasure(index*10+pick)) return false;
                        break;
                    case 'N':
                        if(pick<0 || campaign==null || !campaign.ResolveTreasure(index*10+pick)) return false;
                        break;
                    case 'X':
                        if(pick<0 || campaign==null || !campaign.ChooseVisit(pick,index)) return false;
                        break;
                    case 'O':
                        if(pick<0 || campaign==null || !campaign.ExchangeTreasure(index,pick)) return false;
                        break;
                    case 'Y':
                        if(pick<0 || campaign==null || !campaign.TurnIn(index*10+pick)) return false;
                        break;
                    case 'H':
                        if(pick!=-1 || campaign==null || !campaign.Decide(index)) return false;
                        break;
                    case 'S':
                        if(pick!=-1 || campaign==null ||
                            !(index==0 ? campaign.Rest() : index==1 && campaign.LeaveCamp())) return false;
                        break;
                    case 'J':
                        if(pick<0 || campaign==null || !campaign.ChooseVisit(index*10+pick)) return false;
                        break;
                    case 'T':
                        if(pick<0 || campaign==null || !campaign.Train(index*10+pick)) return false;
                        break;
                    case 'C':
                        if(pick!=-1 || campaign==null || !campaign.Continue(index)) return false;
                        break;
                    case 'P':
                        if(pick>=check.Enemies.Count || !check.Play(index,pick<0?null:check.Enemies[pick])) return false;
                        break;
                    case 'V':
                    case 'L':
                        if(check==null || index>=check.Hand.Count || pick<0 || offset+6>log.Length ||
                            (kind=='L')!=(check.Hand[index]==Card.Lamplight)) return false;
                        for(int digit=3;digit<6;digit++) {
                            int value=log[offset+digit]-'0';
                            if(value<0 || value>9) return false;
                            pick=pick*10+value;
                        }
                        if(!check.Play(index,discardIndex:pick)) return false;
                        offset+=3;
                        break;
                    case 'K':
                        if(!check.UseKit(index,pick)) return false;
                        break;
                    case 'E':
                        if(index!=0 || pick!=-1) return false;
                        check.EndRound();
                        break;
                    default: return false;
                }
                parsed.Add(new RunAction(kind,index,pick));
            }
            verified=campaign;
            actions=parsed.ToArray();
            return true;
        }
    }
    public enum Kit { Rations, Medicine, Smoke, BrickForJade, Windfall, LastStand, Retain, Prepared, Feint }
    public enum Treasure { Seal, Bow, Saddle, SupplyCart, SixTeachings, CommandFlag, FeatherFan,
        VanguardDrum, FormationChart, Caltrops, HeartMirror, RavenWhistle, ChampionSeal, ImperialToken, Parasol, Artillery, GeshuSaber,
        EagleEye, GooseArrow, FeatherBoots, IronBow, Quiver,
        RedHare, HorseArmor, TigerTally, Reins, ShortBow, ArmyLance, Dilu, Wuzhui, ZhaoToken,
        DragonString, SteelBow, ThumbRing, EagleArrow, TigerBow, YangBow, LegacyOfXiang, PoetFlask, DragonSpear, LastBanner,
        HanManual, SilverStirrup, MilitiaRoll, HeavyArmor, Repeater, Sunzi, Wumu, Yinfu, Warrant,
        BurnBoats, LastStandFlag, ForcedMarch, LoneMarch, MeritSeal, JadeSeal }

    public enum Slot { Center, Left, Right, Boss }
    public enum BattleAlly { None, Huan, Huo, Emperor, ZhangFu, Xiang, LiBai, ZhaoYun, LiuBei }

    internal enum Beast { Bear, Tiger }

    public sealed class DamageStatus
    {
        public int WeakenedRounds { get; private set; }
        public int ExposedRounds { get; private set; }
        public void Weaken(int rounds) => WeakenedRounds+=Math.Max(0,rounds);
        public void Expose(int rounds) => ExposedRounds+=Math.Max(0,rounds);

        internal void EndRound()
        {
            if(WeakenedRounds>0) WeakenedRounds--;
            if(ExposedRounds>0) ExposedRounds--;
        }

        // Combine all ratios before truncating. Even maximum fury fits in long
        // after capping hits that would saturate despite weakness.
        internal int Modify(long damage,DamageStatus defender,bool precision=false)
        {
            damage=Math.Min(2L*int.MaxValue,damage);
            bool exposed=defender?.ExposedRounds>0;
            int divisor=(WeakenedRounds>0 ? 2 : 1)*(exposed ? 2 : 1);
            if(precision) { damage*=3; divisor*=2; }
            return (int)Math.Min(int.MaxValue,damage*(exposed ? 3 : 1)/divisor);
        }
    }

    // Atlas order is shared by the battlefield, replay and guide. None consumes
    // no space. Wait is a dash, never a zero-damage attack.
    internal enum IntentIcon { None, Attack, Guard, Heal, Summon, Boost, Weaken, Prepare, Leave, Wait }

    internal readonly struct IntentMark
    {
        internal readonly IntentIcon Icon;
        internal readonly int? Amount, Second;
        internal readonly string Number;
        internal IntentMark(IntentIcon icon,int? amount=null,int? second=null)
        {
            Icon=icon;
            Amount=amount;
            Second=second;
            Number=amount==null ? "" : second!=null ?
                (second==amount ? amount+"×2" : amount+"+"+second) :
                (icon==IntentIcon.Weaken ? "−" : icon==IntentIcon.Guard || icon==IntentIcon.Heal || icon==IntentIcon.Boost ? "+" : "")+amount;
        }
        public static implicit operator IntentMark(IntentIcon icon) => new IntentMark(icon);
    }

    internal struct EnemyPlan
    {
        internal IntentMark Now, Also, Next;
        internal int Morale, Delay;
    }

    internal enum EnemyRole { None, Scout, Captain, Center, Left, Right, Bandit, Wolf, WolfKing, Bear, Tiger }
    internal enum EnemyOrder { None, Attack, Strong, WindUp, Heavy, Rest, Parry, Brace, Cover, Heal, Hunt, Hide, Claw }

    internal enum Rebel { None, Drummer, Breaker, Brute, Shield, Blade }

    public sealed class Enemy
    {
        public readonly Slot Slot;
        public readonly string Name;
        public int MaxHealth { get; private set; }
        public int Health { get; internal set; }
        public bool Alive => Health>0 && !Escaped;
        public readonly bool IsThief, IsBarricade, IsBear, IsTiger;
        public bool IsBeast => IsBear || IsTiger;
        public bool Escaped { get; internal set; }
        public int EscapeRounds { get; internal set; }
        public bool Doubt { get; internal set; }
        public int Morale { get; internal set; }
        // Rebel orders advance only after the unit gets its action. Extra turns and
        // Doubt preserve both the declared order and damage already dealt to the brute.
        internal Rebel RebelRole { get; }
        int rebelStep, heavyStart;
        bool drumDeclared;
        internal bool Drumming => RebelRole==Rebel.Drummer && drumDeclared;
        internal bool DrumReady => Drumming && gang.Enemies[(int)Slot.Left].Alive;
        internal bool Bracing => RebelRole==Rebel.Shield && rebelStep%2==1;
        internal bool WindingUp => RebelRole==Rebel.Brute && rebelStep==1;
        internal bool HeavyWindow => RebelRole==Rebel.Brute && rebelStep==2;
        internal int BreakRemaining => Math.Max(0,3*gang.Scale-(heavyStart-Health));
        internal bool HeavySwing => HeavyWindow && BreakRemaining>0;
        int RebelPower(int step)
        {
            switch(RebelRole) {
                case Rebel.Drummer: return (step==rebelStep ? drumDeclared :
                    step%2==1 && gang.Enemies[(int)Slot.Left].Alive) ? 0 : 1;
                case Rebel.Breaker: return step%2==0 ? 2 : 3;
                case Rebel.Brute:
                    if(step==0) return gang.RebelFirstHit;
                    // A successful interrupt still earns the weaker 20-point strike.
                    return step==2 ? (step==rebelStep && !HeavySwing ? 2 : 8) : 0;
                case Rebel.Shield: return step==0 ? gang.RebelFirstHit : step==2 ? gang.ShieldSecondHit : 0;
                default: return 1;
            }
        }
        internal IntentIcon NextRebelIcon {
            get {
                int step=Doubt ? rebelStep : (rebelStep+1)%4;
                if(RebelPower(step)>0) return IntentIcon.Attack;
                if(RebelRole==Rebel.Drummer) return IntentIcon.Boost;
                if(RebelRole==Rebel.Shield) return IntentIcon.Guard;
                return step==1 ? IntentIcon.Prepare : IntentIcon.Wait;
            }
        }
        internal EnemyOrder NextOrder => Available(Doubt ? current : next);
        internal bool NextPackStrike => role==EnemyRole.Wolf && gang.Boss.HuntForecast;
        internal bool CanParry => counters<2;
        internal int HeavyDamage => gang.Points(2*NormalUnits);
        internal string RebelForecast {
            get {
                int step=Doubt ? rebelStep : (rebelStep+1)%4;
                int hit=RebelPower(step);
                if(hit>0) return RebelRole==Rebel.Brute && hit==8 ? "重击" :
                    RebelRole==Rebel.Breaker && hit==3 ? "破阵" : "攻击";
                if(RebelRole==Rebel.Drummer) return "鼓舞";
                if(RebelRole==Rebel.Shield) return "架盾";
                return step==1 ? "蓄力" : "喘息";
            }
        }
        internal string RebelHint => RebelRole==Rebel.Blade ? "叛军刀兵 · 每轮攻击一次" :
            RebelRole==Rebel.Drummer ? "同伴先攻，鼓舞后全军士气 +1，独处时停鼓" :
            RebelRole==Rebel.Breaker ? $"破阵伤害中有 {gang.Scale} 点无视防御" :
            RebelRole==Rebel.Shield ? (gang.StrongerElites ? "开局带盾，架盾后防御至下次敌方行动前" : "架盾后防御持续至下次敌方行动前") :
            HeavyWindow ? (HeavySwing ? $"再伤力士 {BreakRemaining} 点可将重击打断为普攻" : "重击已打断，本轮改为普攻") :
            "蓄力后亮出重击，届时打掉 30 血可打断";
        string RebelIntent => Drumming ? (DrumReady ? "鼓舞 +1" : "鼓舞落空") :
            Bracing ? "架盾 "+3*gang.Scale : WindingUp ? "蓄力" :
            RebelRole==Rebel.Brute && rebelStep==3 ? "喘息" :
            (HeavySwing ? "重击 " : Piercing ? "破阵 " : "攻击 ")+Damage;
        // Roll only when an order is committed. Inspecting intentions never advances either RNG.
        RunRandom orderRandom;
        EnemyRole role;
        EnemyOrder current, next;
        bool pounceUsed, pouncing;
        int counters;
        internal bool Evading { get; private set; }
        internal bool HasOrders => role!=EnemyRole.None;
        internal bool Biting => IsTiger && Order!=EnemyOrder.Claw && Attacking;
        internal void Assign(EnemyRole kind,RunRandom stream)
        {
            role=kind;
            orderRandom=stream;
            current=RollOrder(EnemyOrder.None,1);
            next=RollOrder(current,2);
        }

        EnemyOrder RollOrder(EnemyOrder previous,int round)
        {
            if(previous==EnemyOrder.WindUp) return EnemyOrder.Heavy;
            switch(role) {
                case EnemyRole.Bear:
                    return previous==EnemyOrder.Heavy ? EnemyOrder.Rest :
                        previous==EnemyOrder.Attack ? EnemyOrder.WindUp : EnemyOrder.Attack;
                case EnemyRole.WolfKing:
                    return round%3==0 ? EnemyOrder.Hunt : EnemyOrder.Attack;
                case EnemyRole.Wolf: return EnemyOrder.Attack;
            }
            int roll=orderRandom.Next(100);
            switch(role) {
                case EnemyRole.Scout:
                    return roll<25 ? EnemyOrder.WindUp : roll<63 ? EnemyOrder.Attack : EnemyOrder.Strong;
                case EnemyRole.Captain:
                    return roll<40 ? EnemyOrder.Attack : roll<70 ? EnemyOrder.Strong : EnemyOrder.WindUp;
                case EnemyRole.Center:
                    if(previous!=EnemyOrder.Brace && roll<40) return EnemyOrder.Brace;
                    break;
                case EnemyRole.Left:
                    if(previous!=EnemyOrder.Cover && roll<40) return EnemyOrder.Cover;
                    break;
                case EnemyRole.Right:
                    if(previous!=EnemyOrder.Heal && roll<30) return EnemyOrder.Heal;
                    break;
                case EnemyRole.Bandit:
                    if(previous!=EnemyOrder.Parry && roll<25) return EnemyOrder.Parry;
                    break;
                case EnemyRole.Tiger:
                    if(roll>=85 && previous!=EnemyOrder.Hide) return EnemyOrder.Hide;
                    if(roll>=60 && roll<85) return EnemyOrder.Claw;
                    break;
            }
            return EnemyOrder.Attack;
        }

        internal Enemy HealTarget {
            get {
                Enemy best=null;
                foreach(var ally in gang.Enemies)
                    if(ally!=this && ally.Alive && ally.Health<ally.MaxHealth &&
                        (best==null || ally.Health*best.MaxHealth<best.Health*ally.MaxHealth)) best=ally;
                return best;
            }
        }

        EnemyOrder Available(EnemyOrder order)
        {
            if(order==EnemyOrder.Cover && !gang.Center.Alive ||
               order==EnemyOrder.Heal && HealTarget==null ||
               order==EnemyOrder.Hunt && !gang.HasBanditFollowers) return EnemyOrder.Attack;
            return order;
        }
        internal EnemyOrder Order => Available(current);
        internal bool Covering => CanAct && Order==EnemyOrder.Cover;
        bool HuntForecast => (Doubt ? current : next)==EnemyOrder.Hunt;
        internal bool Hunting => CanAct && !SummonPending && Order==EnemyOrder.Hunt;
        bool PackStrike => role==EnemyRole.Wolf && gang.Boss.Hunting;
        internal bool Supporting => CanAct && (RebelRole!=Rebel.None && Power==0 || Order==EnemyOrder.Brace || Order==EnemyOrder.Heal ||
            Order==EnemyOrder.Hide || Order==EnemyOrder.WindUp || Order==EnemyOrder.Rest);
        internal void Support()
        {
            if(Drumming) {
                if(DrumReady) foreach(var unit in gang.Enemies) if(unit.Alive) unit.Morale++;
            } else if(Bracing) Guard+=3*gang.Scale;
            else if(Order==EnemyOrder.Brace) Guard+=2*gang.Scale;
            else if(Order==EnemyOrder.Hide) Evading=true;
            else if(Order==EnemyOrder.Heal) {
                var unit=HealTarget;
                unit.Health=Math.Min(unit.MaxHealth,unit.Health+2*gang.Scale);
            }
        }
        internal void ExpireDefense()
        {
            Guard=0;
            Evading=false;
        }
        internal bool TryEvade()
        {
            if(!Evading) return false;
            Evading=false;
            return true;
        }
        internal void AllyFell()
        {
            if(role==EnemyRole.Wolf && !pounceUsed) pouncing=true;
        }
        internal void AfterStrike()
        {
            if(pouncing) { pounceUsed=true; pouncing=false; }
        }
        internal bool Counter()
        {
            if(!CanAct || Order!=EnemyOrder.Parry || counters>=2) return false;
            counters++;
            return true;
        }
        int BaseUnits(EnemyOrder order)
        {
            switch(order) {
                case EnemyOrder.Strong: return 2;
                case EnemyOrder.Heavy: return 2*NormalUnits;
                case EnemyOrder.Claw: return 1;
                case EnemyOrder.Attack: return NormalUnits;
                default: return 0;
            }
        }
        int NormalUnits => role==EnemyRole.Bear || role==EnemyRole.Tiger || role==EnemyRole.WolfKing ? 2 : 1;
        internal string ForecastText {
            get {
                var order=NextOrder;
                switch(order) {
                    case EnemyOrder.WindUp: return "蓄力";
                    case EnemyOrder.Rest: return "喘息";
                    case EnemyOrder.Parry: return "招架";
                    case EnemyOrder.Brace: return "架盾";
                    case EnemyOrder.Cover: return "掩护";
                    case EnemyOrder.Heal: return "治疗";
                    case EnemyOrder.Hunt: return "群猎";
                    case EnemyOrder.Hide: return "潜伏";
                    case EnemyOrder.Claw: return "10×2";
                    default:
                        if(role==EnemyRole.Bandit) return gang.Scale+"×2";
                        if(NextPackStrike) return Forecast+"+10";
                        return Forecast.ToString();
                }
            }
        }
        string OrderIntent {
            get {
                switch(Order) {
                    case EnemyOrder.WindUp: return "蓄力 → "+HeavyDamage;
                    case EnemyOrder.Heavy: return "重击 "+Damage;
                    case EnemyOrder.Rest: return "喘息";
                    case EnemyOrder.Parry: return counters==2 ? "招架结束" : $"招架 {gang.Scale}×{2-counters}";
                    case EnemyOrder.Brace: return "架盾 +"+2*gang.Scale;
                    case EnemyOrder.Cover: return "掩护中军";
                    case EnemyOrder.Heal:
                        var patient=HealTarget;
                        return "治疗"+patient.Name+" +"+Math.Min(2*gang.Scale,patient.MaxHealth-patient.Health);
                    case EnemyOrder.Hunt: return "群猎 +1击";
                    case EnemyOrder.Hide: return "潜伏 +1闪避";
                    case EnemyOrder.Claw: return $"利爪 {PredictedHit}×2";
                }
                if(pouncing) return PackStrike ? $"扑击 {PredictedHit}+{ExtraHit}" : "扑击 "+Damage;
                if(PackStrike) return $"群猎 {PredictedHit}×2";
                return null;
            }
        }

        int power, nextPower;
        internal int PursuitTurn { get; private set; }
        public bool TargetsXiang => gang?.XiangPresent==true && !gang.PursuersHere && Slot==Slot.Left;
        internal bool SweepsXiang => gang?.XiangPresent==true && Slot==Slot.Boss && PowerUnits==2;
        int PowerUnits => RebelRole!=Rebel.None ? RebelPower(rebelStep) : gang?.RiverFight==true ? gang.RiverPower(this,0) : gang?.FinalBoss==true ? gang.FinalBaseDamage/gang.Scale : Staggered ? (gang.ChargeIn(this)==0 ? 8 : 0) : gang?.ScriptedEncounter==true ? gang.EncounterPower(this,gang.Round) : HasOrders ? (pouncing ? 2 : BaseUnits(Order)) : gang?.Bitiguan==true ? gang.BitiPower(Slot,gang.Round) : gang?.Tongguan==true ? gang.PassPower(Slot,gang.Round) : power;
        public int Power => BattleOwner.Points(PowerUnits);
        public int NextPower => BattleOwner.Points(RebelRole!=Rebel.None ? RebelPower((rebelStep+1)%4) : HasOrders ? BaseUnits(Available(next)) : nextPower);
        public readonly bool ScorchedEarth;
        public bool Fortifying { get; internal set; }
        public int Guard { get; internal set; }
        public const int RallyMorale=2;
        public readonly bool IsWolf;
        internal Battle BattleOwner { get; private set; }
        internal void EnterBattle(Battle owner,int extraLife=0)
        {
            BattleOwner=owner;
            // Zero represents an empty slot. Apply the floor once, never to wounded units.
            if(MaxHealth>0) {
                int baseLife=owner.EnforceEnemyHealthFloor ? Math.Max(MaxHealth,Battle.MinimumEnemyUnits) : MaxHealth;
                Health=MaxHealth=owner.EnemyEntryLife(Slot,owner.Points(baseLife))+extraLife;
            }
        }
        Battle gang => MaxHealth>0 ? BattleOwner : null;
        public bool IsBandit => gang?.Bandits==true;
        public bool IsScout => gang?.ZhaoScouts==true;
        public bool IsVanguard => gang?.ZhaoVanguard==true;
        int scoutTurns;
        public bool Defended => scoutTurns>0;
        internal int ScoutTurnsLeft => (gang.ScoutPursuit ? 3 : 2)-scoutTurns;
        public int ChargeDistance { get; private set; }
        internal bool Staggered => IsVanguard && gang.StaggeredCharges;
        internal int ChargeRound { get; set; }
        internal int ReadyRound => ChargeRound+(Doubt && ChargeDistance<4 ? 1 : 0);
        internal bool ClosingRanks => Staggered && ChargeRound>gang.Round+2;
        internal string ChargeIntent {
            get {
                int wait=gang.ChargeIn(this);
                string action=Doubt ? "狐疑" : ClosingRanks ? "整队" : ChargeDistance==4 ? "待命" : "增距";
                if(wait==0) return "本轮冲锋 "+Damage;
                if(wait==1) return action+" 下轮冲锋 "+gang.Points(8);
                return action+" "+wait+"轮后冲锋";
            }
        }
        public bool Piercing => RebelRole==Rebel.Breaker && rebelStep%2==1 || gang?.Mobei==true && Slot==Slot.Right;
        public bool Harassing => gang?.Mobei==true && Campaign.LegacyEnemyDistance(gang.RulesVersion) && Slot==Slot.Left;
        public bool BorderRider => gang?.LiMu==true && (Slot==Slot.Left || Slot==Slot.Right);
        public bool Ambushing => BorderRider && gang.AmbushNow;
        public bool Capturing => gang?.EmperorPresent==true && gang.Round%2==0 && (Slot==Slot.Left || Slot==Slot.Right);
        public bool Raiding => gang?.CampAttacker==this && gang.ThreatenedCamp>=0;
        public bool Diverted => Capturing || Raiding;
        public bool TargetsHuan => Ambushing && !gang.Rescuing && CanAct;
        public bool Preparing => CanAct && !Prepared && ((IsScout && !Defended) || (IsVanguard && !ClosingRanks && ChargeDistance<4 && Power==0) || (BorderRider && !Ambushing && ChargeDistance<4));
        public bool Prepared { get; private set; }
        internal void Prepare()
        {
            Prepared=true;
            if(IsScout) Guard+=gang.Scale;
            else ChargeDistance+=2;
        }
        internal void FinishCharge()
        {
            ChargeDistance=0;
            if(Staggered) {
                gang.LastChargeRound=gang.Round;
                ChargeRound=gang.Round+3;
            }
        }
        internal bool Fleeing => CanAct && IsScout && ScoutTurnsLeft==1;
        public bool IsRouted => gang?.Routed==true;
        public bool SpreadingRumor => CanAct && IsRouted && Power==0;
        public bool IsMarauder => gang?.Marauders==true;
        public bool JustSummoned { get; internal set; }
        internal bool Called { get; set; }
        bool CanAct => Alive && !Doubt && !JustSummoned && !Called;
        public bool Inspiring => IsBandit && Slot==Slot.Boss && gang.HasBanditFollowers;
        public bool Buffing => CanAct && (Fortifying || Inspiring);
        public int Strikes => gang?.Special==Encounter.Archers || IsBandit || Order==EnemyOrder.Claw || PackStrike ? 2 : 1;
        public bool SummonPending { get; private set; }
        // Re-evaluate before each contact: a preceding ally may have filled the vacancy.
        public bool Summoning => CanAct && (SummonPending || (IsMarauder && !gang.FullRanks && gang.MarauderReserves!=0));
        public bool Attacking => gang?.Executing==true || CanAct && EscapeRounds==0 && !Fortifying && !Inspiring && !Summoning && (Diverted || gang?.AllOutCharge==true || (BorderRider ? Ambushing || (!Prepared && ChargeDistance>=4) : Power>0));
        public readonly DamageStatus Status=new DamageStatus();
        // The palisade blunts a full charge, but cannot stop an ambush outside camp.
        int BaseHit => Capturing ? 2 : Raiding ? 4 : gang?.AllOutCharge==true ? 3 : !BorderRider ? PowerUnits : Ambushing ? 3 : gang.DefendingCamp ? 6 : 8;
        int HitAtMorale(int morale,int? units=null) => Status.Modify(
            BattleOwner.AttackAtMorale(BattleOwner.Points(units ?? BaseHit),morale),
            TargetsHuan || TargetsXiang || Diverted ? null : BattleOwner.Status);
        internal int PursuitDamage => HitAtMorale(Morale,gang.PassPower(Slot,gang.Round,true));
        public int AttackDamage => HitAtMorale(Morale);
        public int HitDamage => Attacking ? AttackDamage : 0;
        // Intent includes the chief's upcoming buff. Actual hits use current morale.
        public int PredictedHit => !Attacking ? 0 : !IsBandit ? AttackDamage :
            HitAtMorale(Morale+gang.PendingRally);
        int ExtraHit => HitAtMorale(Morale,1);
        public int Damage => PackStrike && Attacking ? PredictedHit+ExtraHit : PredictedHit*Strikes;
        public string Intent {
            get {
                if(gang?.Executing==true) return gang.Round==8 ? "绝命 · 无视防御" : "终卷 · 必死";
                if(JustSummoned) return "本轮待命";
                if(Called) return "已召唤";
                if(IsBarricade) return "不行动";
                if(Escaped) return "已逃走";
                if(EscapeRounds>0) return $"{EscapeRounds} 轮后逃走";
                if(Staggered) return ChargeIntent;
                if(Doubt) return "狐疑";
                if(RebelRole!=Rebel.None) return RebelIntent;
                if(gang?.RiverFight==true) return gang.RiverIntent(this);
                if(gang?.FinalBoss==true) return "落笔 · 攻击 "+Damage;
                if(gang?.ScriptedEncounter==true) return gang.EncounterIntent(this);
                if(gang?.Bitiguan==true) {
                    if(Slot==Slot.Boss) return Power==0 ? "整军" : "进击 "+Damage;
                    if(Slot==Slot.Center) return "斩击 "+Damage;
                    if(Power>0) return "开火 "+Damage;
                    return gang.LegacyBiti ? (Slot==Slot.Left ? "远距 2 以上" : "近距 0～1") : "装填";
                }
                if(gang?.Tongguan==true) {
                    if(gang.GuardingPass) return Slot!=Slot.Boss ? "攻击 "+Damage : Power==0 ? "擂鼓" : "冲阵 "+Damage;
                    if(Slot==Slot.Center) return "佯退";
                    if(Slot==Slot.Boss) return Power==0 ? "观望" : (PowerUnits==6?"火攻 ":"进击 ")+Damage;
                    return Power==0 ? "埋伏" : (Slot==Slot.Left?"落石 ":"绕后 ")+Damage;
                }
                if(Capturing) return "围捕 "+Damage;
                if(Raiding) return Battle.CampNames[gang.ThreatenedCamp]+" −"+Damage;
                if(gang?.AllOutCharge==true) return "合围 "+Damage;
                if(Prepared) return IsScout ? "已防御" : "距离 "+ChargeDistance;
                if(IsScout && gang.ScoutPursuit)
                    return !Defended ? $"防御 +{gang.Scale}" : Fleeing ? "本轮逃脱" : "准备撤离";
                if(IsScout) return Defended ? "逃跑" : $"防御 +{gang.Scale}";
                if(BorderRider) {
                    if(Ambushing) return (TargetsHuan?"围杀 ":"拦截 ")+Damage;
                    return ChargeDistance>=4 ? "冲锋 "+Damage : $"距离 {ChargeDistance} → {ChargeDistance+2}";
                }
                if(Attacking && Piercing) return "穿甲 "+Damage;
                if(Attacking && Harassing) return "减距 "+Damage;
                if(Attacking && gang?.Mobei==true && Slot==Slot.Boss) return "骑射 "+Damage;
                if(IsVanguard) return Power>0 ? "冲锋 "+Damage : $"距离 {ChargeDistance} → {ChargeDistance+2}";
                if(SpreadingRumor) return "流言  士气 −1";
                if(Summoning) return IsMarauder ? "召唤流寇" : "召唤小狼";
                if(HasOrders) {
                    string action=OrderIntent;
                    if(action!=null) return action;
                }
                if(IsTiger) return "扑咬 "+Damage;
                if(IsBear) return "熊掌 "+Damage;
                if(IsThief) return "窃取 "+Damage;
                if(Fortifying) return $"全军防御 +{gang.FortGuard}";
                if(Inspiring) return $"鼓舞 +{RallyMorale}";
                if(IsBandit) return $"双刀 {PredictedHit}×{Strikes}";
                if(ScorchedEarth) return "挥斧 "+Damage;
                return Power==0 ? "整备" : (PowerUnits==2?"猛攻 ":"攻击 ")+Damage;
            }
        }
        public int Forecast => RebelRole!=Rebel.None ? (Doubt ? Power : NextPower) : IsRouted && gang.TimedRumor ? gang.RoutedForecast(this) :
            gang?.RiverFight==true ? gang.Points(gang.RiverPower(this,Doubt?0:1)) : gang?.FinalBoss==true ? (gang.Round<7 ? 2*gang.FinalBaseDamage : 0) : Staggered ? (gang.ChargeIn(this)==1 ? gang.Points(8) : 0) : gang?.ScriptedEncounter==true ? gang.Points(gang.EncounterPower(this,gang.Round+1)) : HasOrders ? (Doubt ? Power : NextPower) : BattleOwner.Points(gang?.Bitiguan==true ? gang.BitiPower(Slot,gang.Round+1) : gang?.Tongguan==true ? gang.PassPower(Slot,gang.Round+1) : Doubt ? PowerUnits : nextPower);

        internal int RoutedRoll(bool forecast) => forecast && !Doubt ? nextPower : power;
        internal void SetRoutedIntent(int units) => power=units;

        internal Enemy(Slot slot,string name,int health,RunRandom random=null,bool scorchedEarth=false)
        {
            Slot=slot; Name=name; MaxHealth=Health=health;
            ScorchedEarth=Fortifying=scorchedEarth;
            if(random==null) return; // Scripted orders use the battle round.
            power=Roll(random);
            nextPower=Roll(random);
        }

        internal Enemy(Rebel role,Slot slot,Battle battle)
        {
            Slot=slot;
            RebelRole=role;
            switch(role) {
                case Rebel.Blade: Name="叛军刀兵"; Health=3; break;
                case Rebel.Drummer: Name="叛军鼓手"; Health=4; break;
                case Rebel.Breaker: Name="叛军锐卒"; Health=5; break;
                case Rebel.Brute: Name="叛军力士"; Health=battle.StrongerElites ? 20 : 12; break;
                case Rebel.Shield:
                    Name="叛军盾卫";
                    Health=battle.StrongerElites ? 18 : 12;
                    // Set once before opening attacks. The normal defense expiry
                    // keeps the following brace turn open, even after Doubt.
                    if(battle.StrongerElites) Guard=3*battle.Scale;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(role));
            }
            MaxHealth=Health;
        }

        internal Enemy(Beast beast,int health)
        {
            Slot=Slot.Boss;
            IsBear=beast==Beast.Bear;
            IsTiger=beast==Beast.Tiger;
            Name=IsBear ? "巨熊" : "凶虎";
            MaxHealth=Health=health;
            power=nextPower=2;
        }

        internal Enemy(int health,bool thief)
        {
            Slot=thief ? Slot.Boss : Slot.Center;
            MaxHealth=Health=health;
            IsThief=thief;
            IsBarricade=!thief;
            Name=thief ? "飞贼" : "路障";
            power=nextPower=thief ? 1 : 0;
        }

        // Empty positions keep their slot index for targeting and replay codes.
        internal Enemy(Slot slot,int health,Battle group=null,bool tutorialWolf=false)
        {
            Slot=slot;
            MaxHealth=Health=health;
            if(health>0 && group!=null) {
                BattleOwner=group;
                if(IsScout || IsVanguard) {
                    Name=IsScout ? "斥候" : "先锋";
                    return;
                }
                if(IsRouted) {
                    Name="溃兵";
                    power=group.RollRoutedIntent();
                    nextPower=group.RollRoutedIntent();
                    return;
                }
                Name=IsMarauder ? "流寇" : slot==Slot.Boss ? "头领" : "山贼";
                power=nextPower=1;
                return;
            }
            IsWolf=health>0;
            SummonPending=IsWolf && slot==Slot.Boss;
            Name=!IsWolf ? "" : SummonPending ? "狼王" : tutorialWolf ? "野狼" : "小狼";
            power=nextPower=!IsWolf ? 0 : SummonPending ? 2 : 1;
        }

        int Roll(RunRandom random)
        {
            switch(Slot) {
                case Slot.Boss: return 1+random.Next(2);
                case Slot.Center: return 1;
                default: return random.Next(2);
            }
        }

        internal void FinishTurn(RunRandom random)
        {
            if(!Alive) return;
            Called=false;
            if(JustSummoned) { JustSummoned=false; return; }
            if(Doubt) {
                // A missed setup action delays readiness. A rider already at
                // distance four retains its original place in the charge queue.
                if(Staggered) ChargeRound=ReadyRound;
                Doubt=false;
                return;
            }
            if(RebelRole!=Rebel.None) {
                rebelStep=(rebelStep+1)%4;
                if(HeavyWindow) heavyStart=Health;
                drumDeclared=RebelRole==Rebel.Drummer && rebelStep%2==1 && gang.Enemies[(int)Slot.Left].Alive;
                return;
            }
            if(gang?.RiverFight==true) { PursuitTurn++; return; }
            Prepared=false;
            if(HasOrders) {
                counters=0;
                current=next;
                next=RollOrder(current,gang.Round+2);
            }
            if(gang?.FinalBoss==true || gang?.ScriptedEncounter==true) return;
            if(BorderRider || gang?.Bitiguan==true || gang?.Tongguan==true) return;
            if(IsScout) { scoutTurns++; return; }
            if(Staggered) return;
            if(IsVanguard) {
                power=ChargeDistance==4 ? ChargeDistance*2 : 0;
                nextPower=ChargeDistance==2 ? (ChargeDistance+2)*2 : 0;
                return;
            }
            if(IsThief || IsBarricade || IsBeast) return;
            if(IsWolf || IsBandit || IsMarauder) { SummonPending=false; return; }
            power=nextPower;
            nextPower=IsRouted ? gang.RollRoutedIntent() : Roll(random);
        }
    }

    public sealed class Rider
    {
        public int Life { get; internal set; } = 1;
        public bool Shield { get; internal set; }
        public bool Elite { get; internal set; }
        internal int Armor;
        public bool JustSummoned { get; internal set; }
        internal int RiverFile=-1;
        public int Multiplier => Elite ? 2 : 1;
    }

    internal enum SkirmishTier { None, Easy, Standard, Advanced }

    // Chapter-specific armies are selected separately. Keep the relative weights
    // of the remaining common groups and the existing formation IDs.
    internal static class SkirmishPools
    {
        const int Wolves=0, Bandits=2, Thief=3, Marauders=4, Routed=5;

        internal static SkirmishTier Tier(int number,int row)
        {
            if(number<=2) return SkirmishTier.Easy;
            if(number<=4 || row<8) return SkirmishTier.Standard;
            return SkirmishTier.Advanced;
        }

        // Common rooms only. An independent node roll leaves the campaign RNG
        // untouched. Both variants share the 5% trial allocation and repeat lock.
        internal const int RebelGroup=6;
        internal static Rebel PickRebel(int act,int row,int visits,bool small,int previous,int roll)
        {
            if(previous==RebelGroup || roll>=5) return Rebel.None;
            if(small) {
                if(act==1 && (row<8 || visits<=2)) return Rebel.None;
                return act>=3 && roll>=2 ? Rebel.Breaker : Rebel.Drummer;
            }
            if(act<2) return Rebel.None;
            return (act>=3 || row>=8) && roll>=3 ? Rebel.Shield : Rebel.Brute;
        }

        // Preserve the original group order and roll ranges for older replays.
        static readonly (int id,int weight)[] easy={(Routed,1),(Wolves,1)};
        static readonly (int id,int weight)[] standard={(Routed,20),(Wolves,30),(Bandits,25)};
        static readonly (int id,int weight)[] advanced={(Routed,10),(Wolves,20),(Bandits,20),(Thief,15),(Marauders,15)};

        internal static (int group,int count) Draw(SkirmishTier tier,RunRandom random,int previous=-1,bool late=false)
        {
            var pool=tier==SkirmishTier.Easy ? easy : tier==SkirmishTier.Standard ? standard :
                tier==SkirmishTier.Advanced ? advanced : throw new ArgumentOutOfRangeException(nameof(tier));
            int total=0;
            foreach(var item in pool) if(item.id!=previous && !(late && item.id==Routed)) total+=item.weight;
            int roll=random.Next(total);
            foreach(var item in pool) {
                if(item.id==previous || (late && item.id==Routed)) continue;
                if(roll<item.weight) {
                    int count=tier==SkirmishTier.Easy ? (item.id==Routed ? 1 : 2) :
                        tier==SkirmishTier.Standard ? (item.id==Wolves ? 2+random.Next(2) : 2) :
                        item.id==Bandits ? 2+random.Next(2) : item.id==Routed ? 2 : item.id==Thief ? 1 : 3;
                    // Keep the standard pack-size roll in the campaign random stream.
                    return (item.id,late && item.id==Wolves ? 3 : count);
                }
                roll-=item.weight;
            }
            throw new InvalidOperationException();
        }

        // Common elites and later skirmishes have equal weights. ID 1 belongs
        // to the chapter-specific draw, so skip it after indexing the common list.
        internal static int Uniform(bool small,RunRandom random,int previous)
        {
            int n=small ? 5 : 4;
            int excluded=previous>0 ? previous-1 : previous;
            int index=random.Next(excluded<0 ? n : n-1);
            if(excluded>=0 && index>=excluded) index++;
            return index==0 ? 0 : index+1;
        }
    }

    // All effects resolve here, independent of rendering and animation timing.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed partial class Battle
    {
        // Rank never changes a card's replay ID, cost, or conditional bonus.
        public static CardRank RankOf(Card card)
        {
            switch(card) {
                case Card.Strike: case Card.Guard: case Card.Cavalry: case Card.Retreat: case Card.Charge:
                case Card.SwordStrike: case Card.SwordGuard: case Card.InsightStrike: case Card.Fervor:
                case Card.ShieldStrike: case Card.ShieldGuard: case Card.ShieldWall: case Card.ShieldSummon:
                case Card.BowStrike: case Card.BowGuard: case Card.Conceal: case Card.Precision:
                case Card.CartShield: case Card.FieldRations: case Card.MountainExit: case Card.BoatExit:
                case Card.Ferry: case Card.Qingye: case Card.Wound: case Card.Straggler: case Card.Nightmare:
                    return CardRank.Huang;
                case Card.DrawBow: case Card.RetreatingShot: case Card.Calibrate: case Card.ShedGuard: case Card.BreakWind:
                case Card.Lure: case Card.Skirmish: case Card.DoubleShot: case Card.TurningShot: case Card.Sidestep: case Card.LayAmbush:
                case Card.PartingShot: case Card.QuickRetreat: case Card.CloseShot:
                case Card.BloodRecruit: case Card.BitterRuse: case Card.BurnBlood: case Card.BloodShield: case Card.BackToWater:
                case Card.ReadMoves: case Card.ShieldReinforcements: case Card.ShedArmor:
                case Card.Parry: case Card.HiddenBlade: case Card.CoveredStrike: case Card.ReformShields:
                case Card.ShieldBash: case Card.ShieldSpikes: case Card.SideBySide: case Card.Replenish:
                case Card.Dust: case Card.Counter: case Card.Scout: case Card.Drum:
                case Card.Supply: case Card.Draw: case Card.Weaken: case Card.Expose:
                case Card.CavalryCover: case Card.GrainRaid: case Card.Courier: case Card.ReformRanks:
                case Card.Regroup: case Card.ReinIn: case Card.TravelLight: case Card.SpurOn:
                case Card.MountedGuard: case Card.Recruit: case Card.Rescue: case Card.Relentless: case Card.Dismantle: case Card.SwordWave:
                case Card.DrawString: case Card.Nock: case Card.SteadyBreath: case Card.FallBackDraw:
                case Card.HoldBreath: case Card.PullString: case Card.FeintShot:
                case Card.Tumble: case Card.LightPack: case Card.TrialShot: case Card.DoubleBack:
                case Card.Bide: case Card.ScoutPath: case Card.QuickStep:
                case Card.Swallow: case Card.ChaseMoon: case Card.FlowingSword: case Card.TemperSword:
                case Card.HiddenSword: case Card.FocusSword: case Card.SnowStep: case Card.SwallowTurn:
                case Card.Shift: case Card.BackEdge: case Card.FlyingSword: case Card.SwordCall:
                case Card.FindGap: case Card.PierceHeart: case Card.ShadowStrike: case Card.Breeze:
                case Card.SwordCourage: case Card.Sheathe: case Card.DrinkAlone:
                case Card.ChargeRecruit: case Card.FlankingRide:
                case Card.Whip: case Card.NightRide: case Card.RestHorse:
                case Card.Enlist: case Card.Barding: case Card.RegimentalRest:
                case Card.CheckReins: case Card.SwallowSpear: case Card.LightCharge:
                case Card.Sling: case Card.FeignRetreat: case Card.RideShoot:
                case Card.PiercingLance: case Card.Trample: case Card.ExploitWin:
                case Card.LoneStrike: case Card.LoneGuard: case Card.DismissRiders:
                    return CardRank.Xuan;
                case Card.Roam: case Card.SwiftWind: case Card.Barrage: case Card.RangeGuard:
                case Card.ArrowMomentum: case Card.Hunt: case Card.Stockpile:
                case Card.BloodValor: case Card.LivingWall: case Card.DefyDeath: case Card.DesperateCounter:
                case Card.Intimidate: case Card.ShieldCrash: case Card.BreakRanks:
                case Card.Redirect: case Card.PatientDefense:
                case Card.GuardAssault: case Card.Brotherhood:
                case Card.IronWall: case Card.ShieldAdvance: case Card.Immovable:
                case Card.RetreatGuard: case Card.Pursuit: case Card.FullDraw: case Card.HighVolley:
                case Card.ArmorPiercer: case Card.LastShot: case Card.CoverShot: case Card.Restock:
                case Card.LongShot: case Card.ChaseWind: case Card.FieryAssault:
                case Card.Snipe: case Card.ArrowRain: case Card.Wind: case Card.Tiger: case Card.Elite: case Card.MassCharge:
                case Card.FirstDrum: case Card.SecondDrum: case Card.ThirdDrum:
                case Card.Doubt: case Card.Thunder: case Card.LeadCharge: case Card.LongRaid:
                case Card.Plunder: case Card.Forage: case Card.ForestStrike: case Card.FreeForestStrike: case Card.Lamplight: case Card.BambooBreak:
                case Card.MoonBow: case Card.RestDraw: case Card.SustainedDraw: case Card.StandStill: case Card.HeavyBow:
                case Card.WaterRelief: case Card.Pincer: case Card.ChangeOrder:
                case Card.DodgeIntent: case Card.VolleyPower: case Card.HoldGround:
                case Card.StringWind: case Card.CloudPiercer: case Card.TwinEagles: case Card.RelaxString: case Card.AwaitOpening: case Card.OpportunityShot:
                case Card.Flow: case Card.Meteor: case Card.FreeStep: case Card.Hare:
                case Card.HoldFire: case Card.PerfectAim: case Card.FillQuiver:
                case Card.SwordWind: case Card.SwordChime: case Card.SwordTraining: case Card.Rainbow: case Card.ThroatCut:
                case Card.RippleStep: case Card.Wandering: case Card.SwallowReturn: case Card.SwordControl:
                case Card.FatalCut: case Card.BrushOff: case Card.LotusSong: case Card.SwordUnity:
                case Card.FineSteed: case Card.ReadyCharge:
                case Card.Veterans: case Card.RaidSquad:
                case Card.ReturnCharge: case Card.Comeback:
                case Card.Harass: case Card.Outflank:
                case Card.Breakthrough: case Card.SweepCharge:
                case Card.LoneStand: case Card.UnityRide:
                    return CardRank.Di;
                case Card.ConquerorSpirit: case Card.Overlord: case Card.CarvedBow: case Card.HeartShot: case Card.NockedArrow: case Card.SunShot:
                case Card.FlyingGeneral: case Card.MasterArcher: case Card.LightningRide:
                case Card.Unerring: case Card.HalberdShot:
                case Card.Unyielding: case Card.StandFirm:
                case Card.United: case Card.Bulwark: case Card.MountedArchery: case Card.Fury: case Card.Stronghold: case Card.PaperStrategy: case Card.Flood:
                case Card.BridgeThree: case Card.BridgeTwo: case Card.BridgeOne: case Card.Recall:
                case Card.TenBlades: case Card.SplitSky: case Card.LeaveNoTrace: case Card.SwordStorm:
                case Card.TenSteps:
                case Card.ThousandRide:
                case Card.IronTorrent:
                case Card.SevenCharges:
                case Card.WindRider:
                case Card.Overrun:
                case Card.Decapitate:
                    return CardRank.Tian;
                default: throw new ArgumentOutOfRangeException(nameof(card));
            }
        }

        public const int HandLimit=10;
        public const string Version="SC98S";
        static bool CardBalance98(string version) => version==Version || Campaign.HasCardBalance98(version);
        internal bool RevisedCards => CardBalance98(RulesVersion);
        static bool Sc96Single(string version) => version==Version || version=="SC96S";
        static bool StrongerGuard(string version) => Sc96Single(version) || Campaign.HasStrongerGuard(version);
        static bool Sc88Single(string version) => Sc96Single(version) || version=="SC88S";
        static bool Sc84Single(string version) => Sc88Single(version) || version=="SC84S";
        static bool NewCardRules(string version) => Sc84Single(version) || Campaign.HasSc84Balance(version);
        static bool RandomSingleOpening(string version) => Sc84Single(version) || version=="SC57S";
        static bool ModernSingle(string version) => RandomSingleOpening(version) || version=="SC54S";
        static bool LegacyDrumOrder(string version) => !Campaign.HasProfessions(version) && version!="SC52" && version!="SC51" && version!="SC50" && !ModernSingle(version) && version!="SC50S";
        internal static bool HasSingleArmyDrums(string version) => ModernSingle(version) || version=="SC50S" || version=="SC45S" || version=="SC33S";
        bool HasModernSingleRules => HasSingleArmyDrums(RulesVersion) || RulesVersion=="SC31S" || RulesVersion=="SC26S";
        internal bool LegacyMorale => !HasModernSingleRules && RulesVersion!="SC26" && !Campaign.HasDebuffCards(RulesVersion);
        public readonly string RulesVersion;
        readonly System.Text.StringBuilder history;
        readonly Campaign campaign;
        public string ReplayCode => $"{RulesVersion}-{Seed}-{history}";
        // Cards use whole layers for morale, formation, sword intent and distance.
        // Convert those layers once, before applying ratios or mixing with actual HP/guard.
        public const int MaxGrain=3, MaxHealth=100, Unit=10;
        internal const int StrikeUnits=2, MinimumEnemyUnits=StrikeUnits+1, BossUnits=40;
        public const int EnemyMax=BossUnits*Unit, StrikeDamage=StrikeUnits*Unit, MinimumEnemyHealth=MinimumEnemyUnits*Unit;
        internal static bool ExpandedStats(string version) => Campaign.HasRoadEvents(version) || version=="SC54" || ModernSingle(version);
        internal static int PlayerLimit(string version) => ExpandedStats(version) ? MaxHealth : 20;
        public readonly int Scale, HealthLimit;
        internal int Points(int units) => (int)Math.Max(int.MinValue,Math.Min(int.MaxValue,(long)units*Scale));
        public int StrikePower => StrikeUnits*Scale;
        public int ShieldPower => Scale;
        public int ShieldSquadDamage => 2*Scale;
        public int ShieldLife => 3*Scale;
        public int FloodDamage => 7*Scale;
        public int GuardCarryLimit => 10*Scale;
        internal const int SortieRound=4, FortMoraleRound=6;
        internal bool Sc84Balance => Campaign.HasSc84Balance(RulesVersion);
        internal bool LastFortRound => Sc84Balance && Boss.Fortifying && Round==SortieRound-1;
        public int FortGuard => (Sc84Balance?3:5)*Scale;
        internal int FortMorale => Sc84Balance?1:10;
        readonly bool secondActElite, thirdActBoss;
        // Capture the room and act at entry. Reinforcements use the same scaling.
        readonly int scaledAct;
        readonly Room battleRoom;
        readonly bool lateSkirmish;
        internal bool LastWolfPounces => lateSkirmish && WolfPack;
        internal bool EliteDisruption => scaledAct==2 && secondActElite;
        internal string EliteDisruptionRule => ScriptedEncounter ? "第 3 轮少抽 1 张牌" : "第 3 轮我方阵势 −1";

        internal int EnemyEntryLife(Slot slot,int life)
        {
            if(lateSkirmish) {
                if(ZhaoVanguard) return slot==Slot.Center ? 50 : life;
                return PursuitRounds(Special,false)>0 ? life : life+10;
            }
            int percent=0;
            if(scaledAct==2) percent=battleRoom==Room.Skirmish?20:battleRoom==Room.Elite?25:0;
            if(scaledAct==3) percent=battleRoom==Room.Skirmish?35:battleRoom==Room.Elite?40:
                battleRoom==Room.Boss && slot==Slot.Boss?20:0;
            return (life*(100+percent)+50)/100;
        }
        const int RampartBreakRound=6;
        bool LimitedRampart => Special==Encounter.Rampart && Campaign.HasSc85Balance(RulesVersion);
        bool StrongerRiverElite => secondActElite && Campaign.HasSc85Balance(RulesVersion);

        // Use the same schedule for next-round intent and normal-round resolution.
        internal int ScheduledMorale(Enemy unit,int round)
        {
            if(!unit.Alive) return 0;
            // A scripted gain on the same turn takes precedence.
            int scripted=EncounterMorale(unit,round);
            if(scripted!=0) return scripted;
            if(scaledAct==2 && battleRoom!=Room.Boss && round==4 && unit==(Leaderless?Center:Boss)) return 1;
            if(scaledAct==3) {
                if(battleRoom==Room.Skirmish) return round==3 && unit==(Leaderless?Center:Boss) ? 1 : 0;
                if((round==3 || round==5) && unit==Boss) return 1;
            }
            return 0;
        }
        int EncounterMorale(Enemy unit,int round)
        {
            if(LimitedRampart && unit==Boss && round==RampartBreakRound && Center.Alive) return 1;
            if(unit.ScorchedEarth) return !Sc84Balance || round>=FortMoraleRound ? FortMorale : 0;
            if(thirdActBoss && Tumu && (round==3 || (unit==Boss && (round==4 || round==5)))) return 1;
            if(!secondActElite || round!=3) return 0;
            if(unit.IsBeast) return 1;
            if(Special==Encounter.Disguise)
                return unit.Slot==(Enemies[(int)Slot.Left].Alive ? Slot.Left : Slot.Right) ? 1 : 0;
            return 0;
        }
        internal bool EnforceEnemyHealthFloor => HasSingleArmyDrums(RulesVersion) || Campaign.HasEnemyHealthFloor(RulesVersion);
        public const int FormationSize = 3, BagCapacity = 3, HandSize = 5;
        internal const int MedicineUnits=1;
        static bool NewMedicine(string version) => Sc88Single(version) || Campaign.HasRepricedMedicine(version);
        internal static int MedicineHealing(string version) =>
            NewMedicine(version) ? MedicineUnits*Unit : ExpandedStats(version) ? 3*Unit : 3;
        public const int ArcherDistance=3, WallBonus=3;
        public const int CloseBowBase=15;
        const int ForestHit=3, SwordWaveHit=2;
        internal const string ForestEffect="弃牌堆＋0费牌";
        internal const string NoAttackCondition="若本回合未打出攻击牌";
        const string NoAttackFace=NoAttackCondition+"\n则在回合结束时";
        internal const string NoAttackRule=NoAttackCondition+"，则在回合结束时";
        internal const string ChargeCardLabel="牌名含「冲锋」的牌";
        internal const string ChargePlayedRule="需本回合打出过\n"+ChargeCardLabel;
        internal const string ChargeDistanceBonus="额外距离 +1\n"+ChargePlayedRule;
        static readonly Tactic[] previousCards=BuildCards(Unit,MaxHealth);
        public static readonly Tactic[] Cards=RebalanceCards(previousCards);
        static readonly Tactic[] legacyCards=BuildCards(1,20);
        static Tactic[] RebalanceCards(Tactic[] original)
        {
            var cards=(Tactic[])original.Clone();
            cards[(int)Card.Counter]=new Tactic("回马枪",1,"伤害 20\n若本回合增加过距离\n则伤害 +30",
                "造成 20 点伤害。若本回合增加过距离，则伤害 +30。",bonus:g=>g.GainedDistance);
            cards[(int)Card.DrawBow]=new Tactic("引弓",0,"距离 +1\n弓力 +1",
                "距离 +1，弓力 +1。",exhaust:true,bonus:g=>g.WindBonus(1)>0 || g.PowerAfterGain(1)>g.BowPower+1);
            cards[(int)Card.DesperateCounter]=DesperateCounterInfo(Unit,MaxHealth,true);
            cards[(int)Card.SwordWave]=new Tactic("剑气纵横",1,$"伤害 {SwordWaveHit*Unit}×2\n本回合第3张\n连击牌起免费",
                $"对同一目标连击两次，每次造成 {SwordWaveHit*Unit} 点伤害。"+SwordWaveRule,bonus:g=>g.SwordWaveFree);
            cards[(int)Card.CoverShot]=new Tactic("伏射",1,"防御为距离 ×10\n基础防御至少 20\n保留距离",
                "每点距离获得 10 点防御，基础防御至少 20 点。距离不变。");
            cards[(int)Card.AwaitOpening]=new Tactic("待机而动",1,"防御为弓力 ×10\n基础防御至少 20\n保留弓力",
                "每点弓力获得 10 点防御，基础防御至少 20 点。保留弓力。");
            return cards;
        }
        internal const string SwordWaveRule="若本回合此前已打出至少 2 张连击牌，此牌免费。";
        internal static Tactic BackToWaterInfo(int u,int hp) =>
            new Tactic("背水一战",1,$"防御 {3*u}\n若生命不高于 {hp/2}\n则防御 +{5*u}",$"获得 {3*u} 点防御。生命不高于 {hp/2} 时改为 {8*u} 点。",bonus:g=>g.Health<=g.HealthLimit/2 && !g.GuardLocked);
        internal static Tactic DesperateCounterInfo(int u,int hp,bool revised=false) => revised ?
            new Tactic("绝境反击",1,$"防御 {2*u}\n全挡反击 {2*u}\n若生命不高于 {hp/4}\n则反击伤害 +{3*u}",
                $"获得 {2*u} 点防御。本回合每次完全格挡时，反击 {2*u} 点伤害。生命不高于 {hp/4} 时改为 {5*u} 点。",bonus:g=>g.Health<=g.HealthLimit/4) :
            new Tactic("绝境反击",1,$"反击 {2*u}\n若生命不高于 {hp/4}\n则反击伤害 +{3*u}\n本回合每次完全格挡时",$"本回合每次完全格挡时，反击 {2*u} 点伤害。生命不高于 {hp/4} 时改为 {5*u} 点。",bonus:g=>g.Health<=g.HealthLimit/4);
        internal static Tactic StandFirmInfo(int u,int hp) =>
            new Tactic("死战不退",2,"自身\n获得多项增益\n生命越低越多",$"本场战斗中，生命不高于 {hp*3/4} 时士气 +1，不高于 {hp/2} 时阵势 +1。回合初生命不高于 {hp/4} 时粮草 +1，为 1 时另获 {5*u} 点防御，不受阵势影响。",exhaust:true);
        const int RaidThreshold=10, RaidBonusUnits=15, DecapitateUnits=8;
        internal const string SpendAllDistance="距离清零";
        static int ChargeMultiplier(Card card) => card==Card.ThousandRide ? 5 :
            card==Card.LightCharge || card==Card.SweepCharge ? 2 : 3;

        // The card catalog has no live target. In battle the current hit goes above these rules.
        static Tactic ChargeInfo(Card card,string name,int cost,int u,bool exhaust=false,Func<Battle,bool> bonus=null)
        {
            string formula=(card==Card.MassCharge?"主将伤害":"伤害")+"：距离 × "+ChargeMultiplier(card)*u;
            if(card==Card.Decapitate) formula+=" + "+DecapitateUnits*u;
            string extra=card==Card.MassCharge ? "每队骑兵再攻击一次" :
                card==Card.SweepCharge ? "攻击所有敌方前排" :
                card==Card.ThousandRide ? $"距离至少 {RaidThreshold} 时伤害 +{RaidBonusUnits*u}" :
                card==Card.Decapitate ? "仅孤骑可用，可越阵" : null;
            string face=formula+"\n"+SpendAllDistance+(extra==null?"":"\n"+extra);
            string detail=card==Card.MassCharge ? "每队骑兵再攻击同一目标 1 次。" :
                card==Card.Decapitate ? "仅孤骑可用。可攻击任意敌人。" :
                card==Card.ThousandRide ? $"若距离至少为 {RaidThreshold}，则伤害 +{RaidBonusUnits*u}。" :
                card==Card.SweepCharge ? "对所有敌方前排分别造成伤害。" : "";
            return new Tactic(name,cost,face,formula+"。"+detail+SpendAllDistance+"。",exhaust,bonus:bonus);
        }

        static Tactic[] BuildCards(int u,int hp)
        {
            string reinInText=$"每点距离换{3*u}点防御\n最多用2点距离";
            string forestText=$"伤害 {ForestHit*u}＋{ForestHit*u}\n"+ForestEffect;
            string forestDetail=$"对同一目标连击两剑，每剑造成 {ForestHit*u} 点伤害。将一张 0 费「其徐如林」加入弃牌堆。副本仅在本场战斗中有效，也能生成新副本。";
            return new Tactic[] {
            new Tactic("出击",1,$"造成 {2*u} 点\n伤害",$"造成 {2*u} 点伤害。"),
            GuardInfo(u,u==Unit?2:1),
            new Tactic("骑兵队",1,$"召唤 {u} 血\n回合初攻击",$"召唤一队骑兵，共享 {u} 血。回合初造成距离 ×{u} 的伤害。"),
            new Tactic("后撤",1,"距离 +1","与敌人距离增加 1。",bonus:g=>g.WindBonus(1)>0),
            ChargeInfo(Card.Charge,"冲锋",2,u),
            new Tactic("其疾如风",1,"距离额外 +1\n每次增加距离时","本场战斗中，每次增加距离时额外加 1，可叠加。"),
            new Tactic("一骑绝尘",1,"距离 +3","距离增加 3。",true,bonus:g=>g.WindBonus(3)>0),
            new Tactic("回马枪",1,$"伤害 {u}\n若本回合增加过距离\n则伤害 +{2*u}",$"造成 {u} 点伤害。若本回合增加过距离，则伤害 +{2*u}。",bonus:g=>g.GainedDistance),
            new Tactic("虎豹骑",2,"我方普通骑兵\n全部升级为虎豹骑",$"普通骑兵每队升至 {3*u} 血，回合初攻击为距离 ×{2*u}。"),
            new Tactic("天下骁锐",1,"骑兵队各\n攻击两次","每队骑兵攻击目标 2 次。"),
            ChargeInfo(Card.MassCharge,"骑兵队，冲锋！",2,u,exhaust:true),
            new Tactic("斥候",1,"预看下轮\n持续 3 轮","持续 3 轮，额外预告各敌人下轮的基础攻击。"),
            new Tactic("擂鼓",1,"我方全体\n士气 +1\n持续 2 回合","我方全体士气增加 1，持续 2 回合。"),
            new Tactic("一鼓作气",1,"我方全体\n本回合士气 +1\n【再而衰】入抽牌堆","本回合我方全军士气 +1，随机将再而衰插入抽牌堆。",true),
            new Tactic("再而衰",1,"我方全体士气 +1\n敌人全体士气 −2\n本回合\n【三而竭】入抽牌堆","本回合我方全军士气 +1，全体敌军士气 −2。随机将三而竭插入抽牌堆。",true),
            new Tactic("三而竭",1,"我方全体士气 +5\n敌人全体士气 −5\n本回合","本回合我方全军士气 +5，全体敌军士气 −5。",true),
            new Tactic("难知如阴",2,"指定单个敌人\n狐疑一轮","指定单个敌人，使其狐疑一轮，跳过一次行动。下一轮继续原行动。"),
            new Tactic("动如雷霆",3,"获得额外\n一个回合","结束回合后再行动一回合，期间敌人不会行动。"),
            new Tactic("粮草先行",1,"粮草 +2","支付 1 粮草后获得 2 粮草，可超过 3。"),
            new Tactic("无中生有",1,"抽2张牌","立即抽2张牌。"),
            new Tactic("清野",2,"粮草 −1\n在手牌时","在手占 1 粮草，离手释放。打出时粮草 −2。",temporary:true),
            new Tactic("受伤",0,"我方全体\n士气 −1\n在手牌时\n无法打出","无法打出。每张在手时我方全体士气 −1，离手即恢复。",temporary:true,unplayable:true),
            new Tactic("怒发冲冠",1,"我方\n下次伤害 ×2\n可叠加","下次造成伤害翻倍。可跨回合叠加，两层为四倍。多段攻击仅首个有效命中生效。"),
            new Tactic("力竭",1,"指定单个敌人\n力竭两轮","指定单个敌人，使其力竭两轮，造成的伤害减少 50%。再次施加延长轮数。"),
            new Tactic("破绽",1,"指定单个敌人\n破绽两轮","指定单个敌人，使其破绽两轮，受到的伤害增加 50%。再次施加延长轮数。"),
            new Tactic("坚壁清野",2,$"防御 {5*u}\n敌人全体\n力竭一轮",$"获得 {5*u} 点防御。\n敌人全体力竭一轮，造成的伤害减半。",exhaust:true),
            new Tactic("纸上谈兵",1,"抽2张牌\n我方本回合士气 +3\n自身\n破绽一轮","抽2张牌，我方本回合士气 +3。\n自身破绽一轮，受到的伤害增加 50%。",exhaust:true),
            new Tactic("水淹七军",2,$"敌军全体\n{7*u} 点伤害",$"对所有敌人造成 {7*u} 点固定伤害，含受保护的主将。防御可抵扣。",exhaust:true),
            new Tactic("一骑当先",2,"我方全体\n本回合士气 +2","本回合我方全军士气 +2。"),
            new Tactic("长途奔袭",1,"距离 ×2","距离翻倍。",bonus:g=>g.WindBonus(g.Distance)>0),
            new Tactic("游骑掩护",1,"按距离防御\n距离不变",$"获得距离 ×{u} 点防御。距离不变。"),
            new Tactic("轻骑劫粮",0,"粮草 +1\n若本回合增加过距离\n则粮草 +1","获得 1 粮草。本回合增加过距离，改为获得 2 粮草。",exhaust:true,bonus:g=>g.GainedDistance),
            new Tactic("飞骑传书",1,"抽1张牌\n若我方有骑兵\n则多抽2张牌","抽1张牌。有己方骑兵时改为抽3张牌。",bonus:g=>g.CavalryCount>0),
            new Tactic("回马列阵",1,$"防御 +{2*u}\n{ChargeDistanceBonus}",$"获得 {2*u} 点防御。若本回合已打出过{ChargeCardLabel}，额外获得 1 点距离。",bonus:g=>g.ChargedThisTurn),
            new Tactic("趁势夺粮",0,$"粮草 +2\n{ChargeCardLabel}\n减少距离后可用",$"本回合用{ChargeCardLabel}减少过距离才能打出。获得 2 粮草。每回合限用 1 张。",bonus:g=>g.PlunderBlock==null),
            new Tactic("重整旗鼓",1,"抽2张牌\n并从弃牌堆取回【后撤】","若弃牌堆有【后撤】，则先取回 1 张。然后抽2张牌。",bonus:g=>g.Discard.Contains(Card.Retreat)),
            new Tactic("勒马拒敌",1,reinInText,$"距离 −1，防御 +{3*u}。若距离至少为 2，则改为距离 −2，防御 +{6*u}。"),
            new Tactic("轻装疾行",0,"粮草 +2\n距离 −2","距离 −2，粮草 +2。粮草可以超过上限。"),
            new Tactic("快马加鞭",0,"抽2张牌\n距离 −1","距离 −1，抽2张牌。"),
            new Tactic("铁骑护主",1,$"防御 +{2*u}\n额外防御 +{u}\n每有 1 队骑兵",$"获得 {2*u} 点防御。每队骑兵额外提供 {u} 点防御。",bonus:g=>g.CavalryCount>0 && g.MountedGuardValue>0),
            new Tactic("以战养战",0,"粮草 +1\n每有 1 队骑兵\n每回合限 1 次","场上每有一队我方骑兵，获得 1 粮草。至少需要一队骑兵。所有同名牌每回合合计限用一次。",bonus:g=>g.ForageBlock==null),
            new Tactic("招兵买马",1,"抽2张牌\n无骑兵招 1","抽2张牌。若场上没有我方骑兵，额外召唤一队普通骑兵。",bonus:g=>!g.NoRecruit && g.CavalryCount==0 && g.RiderCapacity>0),
            new Tactic("舍身相护",1,"替桓齮承伤\n持续一轮","仅在围杀桓齮时可用。伤害先由我方防御抵消，再由骑兵和自身依次承受。",exhaust:true,temporary:true),
            new Tactic("架桥",3,"抽牌堆加入\n2 费架桥","将一张 2 费「架桥」加入抽牌堆。",true,true),
            new Tactic("架桥",2,"抽牌堆加入\n1 费架桥","将一张 1 费「架桥」加入抽牌堆。",true,true),
            new Tactic("架桥",1,"抽牌堆加入\n鸣金归关","将一张 0 粮草的「鸣金归关」加入抽牌堆。",true,true),
            new Tactic("鸣金归关",0,"立即撤退\n保全三军","立即撤退，保留军功、牌库和物品。本场战斗无选牌奖励。",true,true),
            new Tactic("攻击",1,$"伤害 {u}＋{u}\n连续两剑",$"连击 2 次，每次造成 {u} 点伤害。"),
            GuardInfo(u,u==Unit?2:1),
            new Tactic("看破一击",2,$"伤害 {u}×2\n指定单个敌人\n破绽两轮",$"指定单个敌人，连击 2 次，每次造成 {u} 点伤害。\n随后使该敌人破绽两轮。"),
            new Tactic("激昂",1,"我方全体\n下回合士气 +2","下回合我方全体士气 +2，仅持续该回合。",exhaust:true),
            new Tactic("其徐如林",3,forestText,forestDetail),
            new Tactic("其徐如林",0,forestText,forestDetail,temporary:true),
            new Tactic("挑灯看剑",1,"从弃牌堆\n选 1 张入手","从弃牌堆选择 1 张牌加入手牌。保留该牌的费用和临时效果。"),
            new Tactic("连绵不绝",1,"多攻击 1 次\n每回合首张连击牌","本场战斗每回合打出的第一张连击牌多攻击 1 次，伤害与第二剑相同。可叠加。",exhaust:true),
            new Tactic("过河拆桥",1,"随机消耗弃牌\n至多 3 张","随机消耗弃牌堆中的至多 3 张牌。被消耗的牌本场战斗不再抽到。"),
            new Tactic("攻击",1,$"造成 {u} 点\n伤害",$"对目标造成 {u} 点伤害。"),
            new Tactic("防御",1,$"获得 {3*u} 点\n防御",$"本回合获得 {3*u} 点防御。"),
            new Tactic("盾阵",1,$"我方\n本回合阵势 +{WallBonus}",$"我方本回合阵势 +{WallBonus}。"),
            new Tactic("盾兵召唤",1,$"召唤 {3*u} 血\n回合初防 +{u}",$"召唤一队 {3*u} 血盾兵，替我方主将承伤。下回合起每回合初提供 {u} 点防御，不受阵势影响，不自动攻击。满员替换最早一队。"),
            BowStrikeInfo(u,u==Unit?CloseBowBase:u),
            GuardInfo(u,u==Unit?2:1),
            new Tactic("隐蔽",1,"距离 +1","与敌人距离增加 1。",bonus:g=>g.WindBonus(1)>0),
            new Tactic("精准",2,"自身\n本回合下次攻击\n伤害 ×1.5","本回合下一张攻击牌造成 1.5 倍伤害，向下取整。"),
            new Tactic("剑气纵横",1,$"伤害 {SwordWaveHit*u}×2\n连击后免费",$"对同一目标连击两次，每次造成 {SwordWaveHit*u} 点伤害。若本回合已打出过任意连击牌，此牌免费。",bonus:g=>g.ComboPlayedThisTurn),
            new Tactic("箭雨",2,$"全体伤害 {2*u}\n若距离为 3 至 5\n则伤害 +{3*u}\n保留距离",$"对所有敌人造成 {2*u} 点伤害，距离为 3 至 5 时改为 {5*u} 点。可命中受保护的主将，保留距离。",bonus:g=>g.InArrowRange),
            new Tactic("骑射",2,$"距离重置为 {ArcherDistance}\n每回合开始时",$"本场战斗从下回合起，每回合开始时将距离重置为 {ArcherDistance}。",exhaust:true),
            new Tactic("盾击",1,"防御转伤害\n清空防御","清空防御，对目标造成等量固定伤害。仍抵扣敌方防御。"),
            new Tactic("盾刺",1,$"防御 +{2*u}\n每击反伤 {u}",$"获得 {2*u} 点防御。本回合我方每受一击，对攻击者造成 {u} 点固定伤害。完全格挡也触发，可叠加。"),
            new Tactic("并肩作战",1,$"防御 +{2*u}\n每有 1 队盾兵",$"每有一队我方盾兵，获得 {2*u} 点防御。"),
            new Tactic("补充兵员",1,$"盾兵各回 {2*u} 血\n无盾兵召 1",$"每队盾兵恢复 {2*u} 点生命，不超过上限。没有盾兵时，改为召唤一队满血盾兵。",bonus:g=>g.CanReplenishBySummoning),
            new Tactic("铜墙铁壁",2,"我方\n本场战斗阵势 +1","我方本场战斗阵势 +1，立即生效，可叠加。",exhaust:true),
            new Tactic("盾墙推进",1,"全体盾兵\n各攻击一次","每队盾兵攻击目标 1 次。"),
            new Tactic("狙杀",3,$"伤害 {3*u}\n若距离为 3 至 5\n则伤害 +{3*u}\n越阵 · 距离 +1",$"可越过中军和路障，选择任意一名敌人。造成 {3*u} 点伤害，距离为 3 至 5 时改为 {6*u} 点。攻击后距离 +1。",bonus:g=>g.InArrowRange),
            new Tactic("不动如山",2,$"自身\n保留至多 {10*u} 防御\n每回合结束时",$"本场战斗每回合结束时，保留至多 {10*u} 点剩余防御到下回合。上限不叠加。",exhaust:true),
            new Tactic("边退边射",1,$"伤害 {2*u}\n距离 +1",$"对一名敌人造成 {2*u} 点伤害，攻击后距离 +1。"),
            new Tactic("急退",1,"距离 +2\n若出牌前距离小于 3\n则抽1张牌","距离 +2。若出牌前距离小于 3，额外抽1张牌。",bonus:g=>g.Distance<3),
            new Tactic("贴身短射",1,$"伤害 {2*u}\n若距离小于 3\n则伤害 +{3*u}",$"对一名敌人造成 {2*u} 点伤害，距离小于 3 时改为 {5*u} 点。",bonus:g=>g.Distance<3),
            new Tactic("百步穿杨",2,$"距离 ×{2*u} 伤害\n距离 −3",$"至少需要 3 点距离。对一名敌人造成当前距离 {2*u} 倍的伤害，攻击后距离 −3。",bonus:g=>g.Distance>=3),
            new Tactic("追风",1,"抽1张牌\n每次增加距离时\n本回合最多3张牌","本回合每次增加距离时抽1张牌，最多抽3张牌。重复打出不叠加。"),
            new Tactic("藏锋",0,$"抽2张牌\n防御 −{2*u}",$"防御 −{2*u}，抽2张牌。防御不足时无法打出。"),
            new Tactic("掩护突击",1,$"伤害 {2*u}\n若我方有盾兵\n则伤害 +{2*u}",$"对目标造成 {2*u} 点伤害。有己方盾兵时改为 {4*u} 点。",bonus:g=>g.ShieldCount>0),
            new Tactic("重整盾阵",1,"抽1张牌\n并从弃牌堆取回【防御】","若弃牌堆有【防御】，则先取回 1 张。然后抽1张牌。",bonus:g=>g.Discard.Contains(Card.ShieldGuard)),
            new Tactic("以守为攻",2,"防御转伤害\n保留防御","对目标造成等同当前防御的固定伤害，保留防御。敌方防御可抵扣。"),
            new Tactic("同袍之义",1,"我方全体\n士气 +2\n每阵亡 1 队盾兵","本场战斗每阵亡一队我方盾兵，我方全体士气 +2。替换队伍不触发。可叠加。",exhaust:true),
            new Tactic("万夫莫开",2,$"我方全体盾兵\n每队额外提供\n{2*u} 防御\n每回合开始时",$"本场战斗从下回合起，每回合开始时每队盾兵额外提供 {2*u} 点防御，不受阵势影响。",exhaust:true),
            new Tactic("诱敌",0,"粮草 +1\n距离 −2","距离 −2，粮草 +1。",exhaust:true),
            new Tactic("游击",1,$"防御 +{2*u}\n距离 +1",$"获得 {2*u} 点防御。距离 +1。"),
            new Tactic("连珠箭",1,$"伤害 {2*u} ×2\n每箭距离 −1",$"向同一名敌人连续射两箭，每箭造成 {2*u} 点伤害，命中后距离 −1，最低为 0。目标阵亡后停射。"),
            new Tactic("回身箭",1,$"伤害 {2*u}\n若本回合减少过距离\n则伤害 +{3*u}",$"造成 {2*u} 点伤害。若本回合减少过距离，则伤害 +{3*u}。",bonus:g=>g.LostDistance),
            new Tactic("侧移",0,"奇增偶减\n抽1张牌","距离为奇数时 +1，偶数时 −1，最低为 0。随后抽1张牌。"),
            new Tactic("埋伏",1,"距离 +3\n下回合开始时","下回合初距离 +3。可叠加。"),
            new Tactic("以退为进",1,$"自身\n防御 +{u}\n每增加 1 点距离\n仅本回合",$"本回合每增加 1 点距离，获得 {u} 点防御。可叠加，不受阵势影响。"),
            new Tactic("乘胜追击",1,$"随机固定伤害 {u}\n每减少 1 点距离\n仅本回合",$"本回合每减少 1 点距离，对随机一名存活敌人造成 {u} 点固定伤害。可叠加。"),
            new Tactic("满弓",1,"自身\n下次攻击伤害 ×2\n距离 −2","距离 −2。下一张攻击牌伤害翻倍，可以留到下回合。重复打出不叠加。"),
            new Tactic("抛射",2,"全敌距离伤害\n距离清零",$"对所有敌人各造成当前距离 ×{u} 的伤害。结算后距离清零。"),
            new Tactic("破甲箭",2,$"伤害 {4*u}\n若距离至少为 6\n则伤害 +{4*u}\n并穿甲",$"造成 {4*u} 点伤害。距离至少为 6 时改为 {8*u} 点，并无视目标防御。",bonus:g=>g.Distance>=6),
            new Tactic("绝地反击",1,$"伤害 {7*u}\n距离 +3",$"仅距离为 0 时可打出。对一名敌人造成 {7*u} 点伤害，随后距离 +3。",bonus:g=>g.Distance==0),
            new Tactic("伏射",1,$"距离 ×{u}\n防御",$"获得距离 ×{u} 点防御。距离不变。"),
            new Tactic("整备箭囊",1,"从弃牌堆随机取回\n最多2张攻击牌\n距离 −2","至少需要 2 点距离。从弃牌堆随机取回最多2张攻击牌，手牌满时停止。随后距离 −2。"),
            new Tactic("势如破竹",2,$"伤害 {u}×3\n本回合此前每打出\n1张连击牌，多攻击1次",$"对同一目标连击3次，每次造成 {u} 点伤害。本回合此前每打出1张连击牌，就多攻击1次。",bonus:g=>g.ComboPlayedThisTurn),
            new Tactic("飞将",2,"自身\n保留距离\n每回合首张攻击牌","本场战斗中，每回合首张攻击牌保留距离。多段攻击均生效，仍须满足出牌距离。",exhaust:true),
            new Tactic("神射",2,"自身\n最佳射程\n扩至 2 至 6","本场战斗最佳射程从 3 至 5 扩大到 2 至 6。",exhaust:true),
            new Tactic("风驰电掣",2,"粮草 +1\n增加距离时\n每回合限 1 次","本场战斗每回合第一次增加距离时获得 1 粮草。一次增加多点距离也只获得 1 粮草。",exhaust:true),
            new Tactic("箭无虚发",2,"抽2张牌\n每回合首次\n进入最佳射程时","本场战斗每回合首次从最佳射程外移入射程时抽2张牌。增加或减少距离均可触发。",exhaust:true),
            new Tactic("辕门射戟",3,$"距离 ×{6*u} 伤害\n距离清零",$"可越过中军和路障，任选一名敌人，造成当前距离 {6*u} 倍的伤害，随后距离清零。",exhaust:true),
            new Tactic("格挡反击",1,$"防御 +{3*u}\n全挡反击 {2*u}",$"获得 {3*u} 点防御。\n本回合每次完全格挡时，\n反击 {2*u} 点伤害。可叠加。"),
            new Tactic("借力打力",1,"攻击者\n受到反弹伤害\n等于格挡伤害的一半\n本回合完全格挡时","本回合每次完全格挡时，\n反弹一半伤害，向下取整。\n不受士气影响，不叠加。"),
            new Tactic("后发制人",2,"我方全体\n士气 +1\n每次完全格挡时","本场战斗中，每次完全格挡后，我方全体士气 +1。可叠加。",exhaust:true),
            new Tactic("侵略如火",2,$"自身\n攻击伤害 +{u}\n距离每减少1点\n加成限本回合",$"本场战斗中，距离每减少1点，本回合攻击牌伤害 +{u}。逐箭生效，回合结束时加成清零。重复打出不叠加。",exhaust:true),
            new Tactic("引弓",0,"距离 +1","距离增加 1。",exhaust:true,bonus:g=>g.WindBonus(1)>0),
            new Tactic("且战且退",1,$"伤害 {2*u}\n命中后距离 +2\n若距离不足 3",$"对一名敌人造成 {2*u} 点伤害。距离不足 3 时，命中后距离 +2。",bonus:g=>g.Distance<3),
            new Tactic("校准",1,"距离调至 4\n抽1张牌","将距离重置为 4，抽1张牌。重置不算增加或减少距离。"),
            new Tactic("弃守",0,$"距离 +1\n每{2*u}点防御\n清空防御",$"清空自身防御，每失去 {2*u} 点防御获得 1 点距离。不足 {2*u} 点的部分舍去。",exhaust:true),
            new Tactic("破风",1,"抽2张牌\n距离 −1","距离 −1，抽2张牌。至少需要 1 点距离。"),
            new Tactic("游弋",1,"抽1张牌\n每次减少距离时\n本回合最多3张牌","本回合每次减少距离抽1张牌，一次减少多点也只抽1张牌。重复打出共用 3 张上限。"),
            new Tactic("其疾如风",2,"距离额外 +2\n增加距离时\n每回合限 1 次","本场战斗每回合首次增加距离时，额外增加 2 点距离。重复打出不叠加。",exhaust:true),
            new Tactic("万箭齐发",3,$"每箭伤害 {3*u}\n每点距离射1箭\n随机目标\n每箭距离 −1",$"至少需要 1 点距离。出牌时每点距离射1箭。每箭随机对一名敌人造成 {3*u} 点伤害，随后距离 −1。可命中受保护的主将。"),
            new Tactic("以远制近",2,$"防御为距离 ×{2*u}\n距离 −2，最低为0",$"按出牌时的距离计算，每点距离获得 {2*u} 点防御。随后距离 −2，最低为 0。"),
            new Tactic("箭势如虹",1,$"自身\n后续攻击伤害 +{u}\n每打出 1 张攻击牌\n仅本回合",$"本回合此后每打出一张攻击牌，后续攻击牌伤害 +{u}，逐张累积。多段攻击只计一张。重复打出不叠加。"),
            new Tactic("围猎",2,$"全体伤害 {3*u}\n击杀距离 +2",$"对所有存活敌人造成 {3*u} 点伤害。结算后，每击杀一名敌人，距离增加 2。"),
            new Tactic("蓄势待发",1,"本回合结束时\n每剩2点距离\n下回合粮草 +1\n最多 +3","本回合结束时，每剩2点距离，下回合粮草 +1，最多 +3。重复打出共用上限。"),
            new Tactic("见招拆招",1,$"防御 {3*u}\n本回合每完全格挡一次\n下回合多抽1张牌\n最多2张牌",$"获得 {3*u} 点防御。本回合每完全格挡一击，下回合多抽1张牌，合计最多2张牌。重复打出只增加防御。"),
            new Tactic("震慑",1,"攻击者\n下轮力竭\n本回合完全格挡时","本回合完全格挡时，使攻击者下回合力竭，伤害减半。同一敌人只触发一次。"),
            new Tactic("增援",2,$"召唤两队\n{3*u} 血盾兵",$"召唤两队各 {3*u} 血的盾兵。\n满员时依次替换最早的队伍。\n下回合起，每队在回合初提供\n{u} 点防御，不受阵势影响。"),
            new Tactic("盾墙冲撞",2,"全体盾兵\n各攻击全敌 1 次","每队盾兵攻击所有敌人 1 次。"),
            new Tactic("卸甲",0,$"粮草 +1\n防御 −{3*u}",$"防御 −{3*u}，获得 1 点粮草。防御不足时无法打出。"),
            new Tactic("破阵",1,"全敌固定伤害\n等于防御的一半\n清空防御",$"清空防御，对所有敌人造成原防御一半的固定伤害，向下取整。至少需要 {2*u} 点防御。"),
            new Tactic("苦肉计",0,$"抽2张牌\n生命 −{u}",$"自身生命 −{u}，抽2张牌。"),
            new Tactic("燃血",0,$"下张牌免费\n生命 −{2*u}",$"自身生命 −{2*u}。本回合下一张打出的牌免费。"),
            new Tactic("以血筑墙",0,$"防御 +{5*u}\n生命 −{u}",$"自身生命 −{u}，随后获得 {5*u} 点防御。"),
            BackToWaterInfo(u,hp),
            new Tactic("浴血奋战",2,"我方全体\n士气 +1\n自身每次失去生命时","本场战斗中，自身每次失去生命，我方全体士气 +1。一次失去多点只触发一次。可叠加。",exhaust:true),
            new Tactic("血肉长城",1,"自身\n防御 +2\n每失去 1 点生命","本场战斗中，自身每失去 1 点生命，获得 2 点防御。不受阵势影响，可叠加。",exhaust:true),
            new Tactic("向死而生",2,"固定伤害\n等于已损生命","对一名敌人造成等同于自身已损失生命的固定伤害。",exhaust:true),
            DesperateCounterInfo(u,hp),
            new Tactic("不屈",1,"自身\n复活至 1 生命\n本场战斗首次阵亡时","本场战斗中，首次阵亡时复活至 1 生命，免疫本回合剩余伤害。主动失血也能触发。",exhaust:true),
            StandFirmInfo(u,hp),
            new Tactic("腾挪",0,"距离 +1\n抽1张牌","距离增加 1，抽1张牌。",exhaust:true),
            new Tactic("轻装",0,"抽2张牌\n先弃 1 张牌","选择 1 张其他手牌弃掉，再抽2张牌。",exhaust:true),
            new Tactic("试射",1,$"伤害 {2*u}\n抽1张牌",$"对一名敌人造成 {2*u} 点伤害，抽1张牌。"),
            new Tactic("折返",1,"抽1张牌\n额外抽2张牌\n距离有增有减时","抽1张牌。若本回合既增加过距离又减少过距离，改为抽3张牌。",bonus:g=>g.MovedBothWays),
            new Tactic("伺机",0,"抽1张牌\n若距离为 0\n则多抽1张牌","抽1张牌。距离为 0 时额外抽1张牌。",exhaust:true,bonus:g=>g.Distance==0),
            new Tactic("探路",1,"查看顶牌 3 张\n取 2 弃余","查看抽牌堆顶 3 张牌，选择 2 张加入手牌，其余弃掉。牌或手牌空位不足时尽量取。查看后必须确认。"),
            new Tactic("疾步",1,"距离 +2\n抽1张牌，弃1张牌","距离增加 2，抽1张牌，随后选择 1 张手牌弃掉。查看新牌后必须确认。"),
            new Tactic("行云流水",2,"抽2张牌\n距离有增有减时\n每回合限 1 次","本场战斗每回合首次既增加过距离又减少过距离时，抽2张牌。先后不限，重复打出不叠加。",exhaust:true),
            new Tactic("箭如流星",1,"抽1张牌\n每打出 1 张攻击牌\n本回合最多3张牌","本回合此后每打出一张攻击牌，抽1张牌。多段攻击计一次，重复打出共用 3 张上限。"),
            new Tactic("进退自如",1,"距离 ±2\n抽2张牌","选择距离增加 2 或减少 2，最低为 0。随后抽2张牌。"),
            new Tactic("动如脱兔",0,"距离 +3\n抽2张牌\n距离为 0 时可用","仅距离为 0 时可用。距离增加 3，抽2张牌。",exhaust:true),
            new Tactic("引而不发",1,"弃几张牌就抽几张牌\n每弃2张牌，距离 +1","选择任意数量的其他手牌弃掉，抽取等量的牌。每弃掉 2 张牌，距离增加 1。"),
            new Tactic("百发百中",2,"抽2张牌\n粮草 +1\n每回合首次击杀时","本场战斗每回合首次击杀敌人时，抽2张牌并获得 1 粮草。重复打出不叠加。",exhaust:true),
            new Tactic("箭囊充盈",1,"从抽牌堆随机取\n最多2张攻击牌","从抽牌堆随机取最多2张攻击牌加入手牌。手牌满时停止。"),
            new Tactic("飞燕",0,$"伤害{u}×2",$"对同一目标连续攻击两次，每剑造成 {u} 点伤害。",exhaust:true),
            new Tactic("流星赶月",1,$"伤害{u}×2\n连击后抽1张牌",$"对同一目标连击两次，每剑造成 {u} 点伤害。若本回合已打出过连击牌，再抽1张牌。",bonus:g=>g.ComboPlayedThisTurn),
            new Tactic("行云流水",0,"抽2张牌\n本回合已打出\n至少 2 张连击牌","本回合已打出至少两张连击牌时，抽2张牌。",exhaust:true,bonus:g=>g.CombosThisTurn>=2),
            new Tactic("其疾如风",1,"抽2张牌\n抽到的连击牌\n本回合少花 1 粮草","抽2张牌。其中的连击牌本回合少花 1 粮草。",exhaust:true),
            new Tactic("剑鸣",1,"抽1张牌\n每打出 3 张连击牌","本场战斗中，每打出 3 张连击牌就抽1张牌。跨回合累计。",exhaust:true),
            new Tactic("剑落星沉",2,$"追加固定伤害 {10*u}\n每命中 10 剑",$"本场战斗中，每累计命中 10 剑，对该目标追加 {10*u} 点固定伤害。跨回合累计。",exhaust:true),
            new Tactic("养剑",1,"自身\n剑意 +3","获得 3 层剑意。"),
            new Tactic("剑隐于鞘",1,$"防御 {2*u}\n自身剑意 +2",$"获得 {2*u} 点防御和 2 层剑意。"),
            new Tactic("凝神",0,"自身\n剑意 +2\n弃 1 张牌","选择一张其他手牌弃掉，获得 2 层剑意。"),
            new Tactic("长虹贯日",2,$"伤害{6*u}\n无视防御",$"造成 {6*u} 点伤害，无视目标的防御，保留其防御值。"),
            new Tactic("一剑封喉",2,$"伤害{4*u}\n剑意伤害翻倍",$"造成 {4*u} 点伤害。每层剑意额外增加 {2*u} 点伤害，随后清空剑意。",bonus:g=>g.SwordIntent>0),
            new Tactic("一剑开天",3,$"伤害{8*u}\n剑意伤害 ×3",$"造成 {8*u} 点伤害。每层剑意额外增加 {3*u} 点伤害，随后清空剑意。",exhaust:true,bonus:g=>g.SwordIntent>0),
            new Tactic("踏雪无痕",1,"自身\n闪避 +1","获得 1 层闪避。每层避开一次来袭，连击逐段计算。敌方行动结束后失效。"),
            new Tactic("燕子回身",1,$"伤害 {2*u}\n若本回合出过防御牌\n则自身闪避 +1",$"造成 {2*u} 点伤害。本回合已打出过防御牌时，获得 1 层闪避。",bonus:g=>g.DefendedThisTurn),
            new Tactic("移形换影",0,$"自身\n闪避 +1\n防御 −{2*u}",$"防御 −{2*u}，获得 1 层闪避。防御不足时无法打出。"),
            new Tactic("凌波微步",2,"自身\n闪避 +2\n抽1张牌","获得 2 层闪避，抽1张牌。"),
            new Tactic("逍遥游",1,"下回合多抽1张牌\n每次闪避时","本场战斗每成功闪避一次，下回合多抽1张牌。",exhaust:true),
            new Tactic("千里不留行",2,"自身\n本回合闪避所有攻击\n下回合粮草 +1","闪避本回合所有对自身的攻击，下回合粮草＋1。",exhaust:true),
            new Tactic("回锋",1,$"伤害{2*u}\n攻击牌置顶",$"造成 {2*u} 点伤害。随机将弃牌堆一张攻击牌放至抽牌堆顶。",bonus:g=>g.DiscardAttacks>0),
            new Tactic("飞剑",0,$"伤害{2*u}\n放回牌底",$"造成 {2*u} 点伤害，随后将此牌放回抽牌堆底。"),
            new Tactic("剑引",1,"从抽牌堆随机取\n最多2张连击牌","从抽牌堆随机取最多2张连击牌加入手牌。手牌满时停止。"),
            new Tactic("燕去燕归",1,"取回上次攻击\n本回合免费","将本回合上一张打出的攻击牌从弃牌堆取回，该牌本回合免费。",exhaust:true,bonus:g=>g.CanReturnAttack),
            new Tactic("以气御剑",1,"本回合少花 1 粮草\n从弃牌堆直接\n回到手中的牌","本场战斗中，每当一张牌从弃牌堆直接回到手中，该牌本回合少花 1 粮草。",exhaust:true),
            new Tactic("万剑归宗",3,$"随机伤害 {2*u}\n弃牌堆每有\n1 张攻击牌",$"弃牌堆每有一张攻击牌，便对随机存活敌人出剑一次，每剑造成 {2*u} 点伤害。",exhaust:true),
            new Tactic("寻隙",0,"指定单个敌人\n破绽一轮","指定单个敌人，使其破绽一轮，受到的伤害增加 50%。",exhaust:true),
            new Tactic("穿心",1,$"伤害 {2*u}\n若目标有破绽\n则伤害 +{2*u}",$"造成 {2*u} 点伤害。目标已有破绽时，基础伤害改为 {4*u}，仍受破绽加成。"),
            new Tactic("绝影",1,$"伤害{3*u}\n任意敌人",$"可越过前排攻击任意一名敌人，造成 {3*u} 点伤害。"),
            new Tactic("见血封喉",2,$"伤害{5*u}\n击杀返2粮",$"造成 {5*u} 点伤害。若击杀目标，返还 2 粮草。"),
            new Tactic("拂衣去",0,"抽2张牌\n自身闪避 +1\n本回合击杀后可用","本回合已击杀敌人时，抽2张牌并获得 1 层闪避。",exhaust:true,bonus:g=>g.KilledThisTurn),
            new Tactic("十步杀一人",2,$"任意敌人{8*u}\n击杀免费回手",$"攻击任意敌人，造成 {8*u} 点伤害。击杀后此牌返回手牌，本回合免费。"),
            new Tactic("清风徐来",0,"抽1张牌\n若手中没有攻击牌\n则多抽1张牌","抽1张牌。打出时若手中没有攻击牌，改为抽2张牌。",exhaust:true,bonus:g=>g.NoAttacksInHand),
            new Tactic("剑胆",1,"我方全体\n本回合士气 +2\n若生命低于一半\n则士气再 +2","本回合我方全体士气 +2。若自身生命低于上限的一半，则改为 +4。",bonus:g=>g.Health*2<g.HealthLimit),
            new Tactic("收剑入鞘",0,$"防御＋{u}\n连击后抽1张牌",$"获得 {u} 点防御。本回合已打出过连击牌时，抽1张牌。",bonus:g=>g.ComboPlayedThisTurn),
            new Tactic("独酌",1,"弃光手牌\n多抽1张牌","弃掉其余所有手牌，再抽取比弃掉数量多 1 张的牌。"),
            new Tactic("青莲剑歌",2,$"伤害{u}×4\n击杀转移",$"连击 4 次，每剑造成 {u} 点伤害。击杀后剩余剑数自动转向下一名可攻击的敌人。"),
            new Tactic("人剑合一",2,"少花 1 粮草\n每回合首张攻击牌","本场战斗每回合第一张攻击牌少花 1 粮草，最低为 0。",exhaust:true),
            new Tactic("扬鞭",0,"距离＋1","距离增加1。",exhaust:true,bonus:g=>g.WindBonus(1)>0),
            new Tactic("星夜兼程",1,"距离＋2\n下回合少抽1张牌","距离增加2，下回合少抽1张牌。"),
            new Tactic("养精蓄锐",1,$"防御 +{3*u}\n下回合距离 +2\n若本回合没打出\n{ChargeCardLabel}",$"获得{3*u}防御。若本回合没打出{ChargeCardLabel}，下回合开始时距离 +2。"),
            new Tactic("宝马良驹",2,"距离 +1\n每回合开始时","本场战斗从下回合起，每回合开始时距离＋1。",exhaust:true),
            new Tactic("蓄势待击",1,$"取 1 张\n{ChargeCardLabel}\n本回合少花 1 粮草",$"从抽牌堆顶取第一张{ChargeCardLabel}。若没有，取回最近弃掉的同类牌。该牌本回合少花 1 粮草。"),
            ChargeInfo(Card.ThousandRide,"千里冲锋",3,u,exhaust:true,bonus:g=>g.Distance>=RaidThreshold),
            new Tactic("募骑",0,"召唤1队\n普通骑兵","召唤一队普通骑兵。满员时替换最早一队。",exhaust:true),
            new Tactic("披甲",1,$"我方全体骑兵\n生命及上限 +{u}",$"所有骑兵队当前生命与生命上限各＋{u}。"),
            new Tactic("整军",1,$"每队提供 {u} 防御\n我方全体骑兵\n各恢复 {2*u} 生命",$"每队骑兵恢复{2*u}点生命。每有一队骑兵，获得{u}防御。"),
            new Tactic("精兵强将",1,$"我方全体骑兵\n每次攻击伤害 +{u}",$"本场战斗中，所有骑兵队每击伤害 +{u}。可叠加。",exhaust:true),
            new Tactic("骁骑突袭",1,"召唤1队\n立即攻击2次","召唤一队普通骑兵，\n立即攻击目标 2 次。\n满员时替换最早一队。"),
            new Tactic("铁骑洪流",3,"满编虎豹骑\n全军齐攻","补满空位，普通骑兵升为虎豹骑。\n每队骑兵立即攻击目标 1 次。",exhaust:true),
            new Tactic("勒马",0,$"距离 +2\n{ChargePlayedRule}",$"本回合打出过{ChargeCardLabel}才能使用。距离 +2。",exhaust:true,bonus:g=>g.ChargedThisTurn),
            new Tactic("燕回枪",1,$"伤害 {3*u}\n距离 +1，抽1张牌\n{ChargePlayedRule}",$"造成 {3*u} 点伤害。本回合打出过{ChargeCardLabel}，则距离 +1，抽1张牌。",bonus:g=>g.ChargedThisTurn),
            ChargeInfo(Card.LightCharge,"轻骑冲锋",1,u),
            new Tactic("回马再战",1,$"取回 1 张\n{ChargeCardLabel}\n本回合免费",$"从弃牌堆取回最近一张{ChargeCardLabel}。该牌本回合免费。",exhaust:true),
            new Tactic("卷土重来",2,$"距离 +2\n{ChargeCardLabel}\n每回合首次减少距离",$"本场战斗中，每回合首次使用\n{ChargeCardLabel}减少距离后，\n距离 +2。",exhaust:true),
            new Tactic("七进七出",2,$"抽1张牌，防御 +{2*u}\n每次打出\n{ChargeCardLabel}\n每回合第 2 张粮草 +2",$"本场战斗中，每次打出{ChargeCardLabel}，抽1张牌并获得 {2*u} 点防御。每回合第 2 张额外获得 2 粮草。",exhaust:true),
            new Tactic("飞石",0,$"伤害 {3*u}\n距离 −1",$"造成{3*u}点伤害，距离 −1。"),
            new Tactic("佯退",1,"距离 +1\n指定单个敌人\n力竭一轮","距离 +1。指定单个敌人，使其力竭一轮。"),
            new Tactic("走马射敌",1,$"每箭伤害 {2*u}\n每箭距离 −1\n最多射3箭",$"至少需要 1 点距离。每点距离射1箭，最多3箭。每箭对同一目标造成 {2*u} 点伤害。每箭距离 −1。即使目标提前阵亡，仍按原箭数扣除距离。"),
            new Tactic("袭扰",1,$"随机固定伤害 {2*u}\n每次增加距离时",$"本场战斗中，每次增加距离时，随机对一名可攻击的敌人造成 {2*u} 点固定伤害。可叠加。",exhaust:true),
            new Tactic("迂回穿插",1,$"随机固定伤害 {3*u}\n每次出牌减少距离时\n{ChargeCardLabel}\n不触发",$"本场战斗中，每次出牌减少距离时，随机对一名可攻击的敌人造成 {3*u} 点固定伤害。{ChargeCardLabel}除外。",exhaust:true),
            new Tactic("来去如风",2,"抽1张牌\n粮草 +1\n距离每变化 3 次","距离每变化 3 次，\n抽1张牌，获得 1 粮草。\n一次增加或减少多点也只算 1 次。\n进度跨回合保留，\n每回合最多触发 3 次。",exhaust:true),
            new Tactic("破甲枪",1,$"先破{5*u}防\n伤害{3*u}",$"先移除目标至多{5*u}防御，再造成{3*u}点伤害。"),
            new Tactic("踏阵",1,$"伤害{3*u}\n击杀后距离 +2",$"造成{3*u}点伤害。击杀目标时距离＋2。"),
            new Tactic("乘胜",0,"抽2张牌\n粮草 +1\n本回合击杀后可用","本回合击杀过敌人才能使用。抽2张牌，获得1粮草。",exhaust:true,bonus:g=>g.KilledThisTurn),
            new Tactic("摧锋陷阵",1,"距离 +2\n粮草 +1\n每回合首次击杀时","本场战斗中，每回合首次击杀敌人时，距离＋2，获得1粮草。",exhaust:true),
            ChargeInfo(Card.SweepCharge,"全线冲锋",2,u),
            new Tactic("长驱直入",2,$"转移剩余伤害\n主将用\n{ChargeCardLabel}\n击杀敌人时",$"本场战斗中，主将用{ChargeCardLabel}击杀敌人时，剩余伤害依次转向存活的中军、左翼、右翼和主将，逐一扣防。",exhaust:true),
            new Tactic("独闯敌阵",1,$"伤害 {3*u}\n若我方没有骑兵\n则伤害 +{3*u}",$"造成{3*u}点伤害，孤骑时改为{6*u}点。",bonus:g=>g.Lone),
            new Tactic("单骑护身",1,$"防御 {2*u}\n若我方没有骑兵\n则防御 +{3*u}",$"获得{2*u}防御，孤骑时改为{5*u}防御。",bonus:g=>g.Lone),
            new Tactic("遣散部众",0,"遣散全部骑兵\n每队抽1张牌\n每队粮草 +1","遣散全部骑兵。每遣散1队，粮草 +1，抽1张牌。手牌满时停止抽牌。",exhaust:true),
            new Tactic("单骑当关",1,$"我方主将\n首击伤害 +{3*u}\n孤骑时",$"本场战斗中，孤骑时，主将每张攻击牌的首击伤害＋{3*u}。可叠加。",exhaust:true),
            new Tactic("人马合一",2,"多抽1张牌\n距离 +1\n回合开始时为孤骑","本场战斗从下回合起，回合开始时若为孤骑，多抽1张牌，距离＋1。",exhaust:true),
            ChargeInfo(Card.Decapitate,"斩将冲锋",2,u,exhaust:true,bonus:g=>g.Lone),
            new Tactic("溃兵",2,"我方全体\n士气 −1\n在手牌时","在手时我方全体士气 −1，离手即恢复。战后保留，可在营地移除。",exhaust:true),
            new Tactic("梦魇",0,"生命 −3\n抽到时\n无法打出","无法打出。每次抽到时生命 −3。战后保留，可在营地移除。",unplayable:true),
            new Tactic("众志成城",1,"防御 30\n我方\n本场战斗阵势 +2","获得 30 点防御。我方本场战斗阵势 +2。",exhaust:true),
            new Tactic("张弓",1,"弓力 +3","获得 3 点弓力。"),
            new Tactic("搭箭",0,"弓力 +1\n抽1张牌","获得 1 点弓力，抽1张牌。",exhaust:true),
            new Tactic("凝息",1,$"弓力 +2\n防御 +{2*u}",$"获得 2 点弓力和 {2*u} 点防御。"),
            new Tactic("后撤蓄力",1,"距离 +1\n弓力 +2","距离增加 1，获得 2 点弓力。"),
            new Tactic("屏息",1,$"弓力 +2\n{NoAttackFace}\n再获得 2 点弓力",$"立即获得 2 点弓力。{NoAttackRule}再获得 2 点弓力。",bonus:g=>!g.attackedThisTurn),
            new Tactic("引弦",0,"弓力 +3\n距离 −1","距离 −1，弓力 +3。至少需要 1 点距离。",exhaust:true),
            new Tactic("虚发",1,$"伤害 {2*u}\n保留弓力",$"对一名敌人造成 {2*u} 点伤害。本箭不获得弓力或满弦加成，保留全部弓力。"),
            new Tactic("弓如满月",2,"弓力 +6","获得 6 点弓力。达到弓力上限时进入满弦。",bonus:g=>!g.AtFullTension && g.PowerAfterGain(6)==g.BowLimit),
            new Tactic("养精蓄锐",1,"弓力 +3\n回合结束时\n每剩余 1 粮草","本回合结束时，每剩余 1 粮草获得 3 点弓力。"),
            new Tactic("蓄而待发",2,"弓力 +2\n每回合开始时","本场战斗从下回合起，每回合开始时获得 2 点弓力。重复打出不叠加。",exhaust:true),
            new Tactic("静若处子",1,$"{NoAttackFace}\n获得 5 点弓力\n下回合多抽2张牌",$"{NoAttackRule}获得 5 点弓力，下回合多抽2张牌。",bonus:g=>!g.attackedThisTurn),
            new Tactic("百石强弓",2,"自身\n弓力上限 +5\n本场战斗","本场战斗弓力上限增加 5，可叠加。达到新上限才算满弦。",exhaust:true),
            new Tactic("穿云箭",2,$"伤害 {3*u}\n弓力伤害翻倍",$"对一名敌人造成 {3*u} 点伤害。每点弓力额外造成 {2*u} 点伤害。",bonus:g=>g.BowPower>0),
            new Tactic("一箭双雕",2,$"伤害 {3*u}\n再中一敌",$"对一名敌人造成 {3*u} 点伤害，另随机对一名存活敌人造成相同的格挡前伤害。弓力只结算一次。"),
            new Tactic("松弦",0,"每2点弓力抽1张牌\n弓力清零","弓力清零。每2点弓力抽1张牌，不足2点的部分舍去。",exhaust:true,bonus:g=>g.BowPower>=2),
            new Tactic("待机而动",1,$"防御\n弓力 ×{u}",$"每点弓力获得 {u} 点防御。保留弓力。"),
            new Tactic("伺隙而射",1,$"伤害 {3*u}\n击杀返弓力",$"对一名敌人造成 {3*u} 点伤害。若本箭击杀敌人，返还本次扣除的弓力。"),
            new Tactic("力挽雕弓",2,"自身\n获得弓力翻倍\n本场战斗","本场战斗获得的弓力翻倍，返还的弓力除外。重复打出不叠加。",exhaust:true),
            new Tactic("一箭穿心",3,$"弓力 ×{3*u}\n无视防御\n弓力清零",$"对一名敌人造成弓力 ×{3*u} 点伤害，无视防御。弓力清零。"),
            new Tactic("箭在弦上",2,"自身\n弓力只扣一半\n每回合首张攻击牌","本场战斗每回合第一张攻击牌若要扣除弓力，只扣一半，向上取整。写明弓力清零的牌除外。",exhaust:true),
            new Tactic("后羿射日",3,$"全敌穿甲\n弓力 ×{2*u} 伤害\n弓力清零\n满弦时可用",$"仅满弦时可用。对所有敌人造成弓力 ×{2*u} 点伤害，无视防御。弓力清零。",bonus:g=>g.AtFullTension),
            new Tactic("霸王出击",0,"项羽出击\n伤害 80","项羽对一名敌人造成 80 点基础伤害。遵守中军保护。",exhaust:true,temporary:true),
            new Tactic("渡船",2,"护送一船\n百姓渡江",$"护送一船百姓。首船李白从左向右出剑，每剑造成 {8*u} 点固定伤害，击杀后追斩。第三船使本回合闪避所有攻击。",exhaust:true,temporary:true,retain:true),
            new Tactic("车阵",0,"防御 +20\n不受阵势影响","获得 20 点防御，不受阵势影响。",exhaust:true,temporary:true,retain:true),
            new Tactic("军粮",0,"粮草 +1\n抽1张牌","本回合粮草 +1，抽1张牌。保留，打出后消耗。",exhaust:true,temporary:true,retain:true),
            new Tactic("山路撤离",0,"立即撤离\n护驾过关","经山道撤离，立即过关。没有击退奖励。回合结束移除。",exhaust:true,temporary:true),
            new Tactic("乘舟撤离",0,"立即撤离\n护驾过关","乘舟撤离，立即过关。没有击退奖励。回合结束移除。",exhaust:true,temporary:true),
            new Tactic("霸王之勇",1,"我方全体\n本回合士气 +5\n抽1张牌","本回合我方全体士气 +5，抽1张牌。",exhaust:true),
            new Tactic("破阵招骑",1,$"召唤 1 队骑兵\n{ChargeDistanceBonus}",$"召唤一队普通骑兵，满员时替换最早一队。若本回合已打出过{ChargeCardLabel}，额外获得 1 点距离。若主将本回合用这类牌击杀过敌人，本牌免费。",exhaust:true,bonus:g=>g.ChargedThisTurn),
            new Tactic("迂回包抄",1,"距离 +1\n每队骑兵再 +1\n合计最多 +3","距离 +1，每队骑兵使距离再 +1，合计最多 +3。",bonus:g=>g.FlankingGain>1 || g.WindBonus(1)>0),
            new Tactic("以战养剑",1,"自身\n剑意 +1\n每命中 3 剑","本场战斗中，每累计命中 3 剑，在该牌结算后获得 1 层剑意。跨回合累计，每回合获得 3 层后暂停计数。重复打出不叠加。",exhaust:true),
            new Tactic("弦动如风",1,"距离 +1\n单次弓力减少\n至少3点","本场战斗中，若一张牌使弓力减少至少3点，则该牌结算后距离 +1。重复打出不叠加。",exhaust:true),
            new Tactic("避实击虚",1,"自身\n闪避 +1\n每次闪避时剑意 +1\n每回合最多两次","获得 1 层闪避。本场战斗中，每成功闪避一击，获得 1 层剑意，每回合最多获得 2 层。重复打出不叠加。",exhaust:true),
            new Tactic("连珠蓄势",1,"弓力 +1\n每多射 1 箭\n每张牌最多 +3","本场战斗中，打出连珠箭或万箭齐发时，从第二箭起每射一箭，结算后获得 1 点弓力。每张牌最多获得 3 点基础弓力。重复打出不叠加。",exhaust:true),
            new Tactic("招募死士",0,$"召唤盾兵 1 队\n生命 −{u}",$"自身生命 −{u}，召唤一队 {3*u} 血盾兵。满员替换最早一队。下回合起，每回合初提供 {u} 点防御，不受阵势影响。"),
            new Tactic("坚守阵地",1,"召唤盾兵 1 队\n每回合首次完全格挡\n需有空位",$"本场战斗中，每回合首次完全格挡敌军来袭时，若有空位，召唤一队 {3*u} 血盾兵。重复打出不叠加。",exhaust:true),
            new Tactic("王平送水",0,"粮草 +2\n固定防御 +30","获得 2 粮草和 30 固定防御。",exhaust:true,temporary:true,retain:true),
            new Tactic("两面夹击",0,"解除断水减攻\n抽1张牌","本回合抵消断水的 5 点士气惩罚，抽1张牌。",exhaust:true,temporary:true,retain:true),
            new Tactic("换令",0,"手牌置底\n抽1张牌","仅首轮可用。将一张手牌放至抽牌堆底，抽1张牌。",exhaust:true,temporary:true)
            };
        }
        internal static readonly Tactic LegacyShieldSummon = new Tactic("盾兵召唤",1,"召唤 3 血\n回合初攻 2","召唤一队 3 血盾兵，替我方主将承伤。下回合起每回合开始攻击一次，基础伤害 2，与距离无关。满员替换最早一队。");
        static readonly Tactic LegacyElite = new Tactic("天下骁锐",1,"虎豹骑各\n攻击两次","每队虎豹骑各攻击目标 2 次。");
        static readonly Tactic TopFirstDrum = new Tactic("一鼓作气",1,"我方全体\n本回合士气 +1\n【再而衰】入抽牌堆","本回合我方全军士气 +1，再而衰放到抽牌堆顶。",true);
        static readonly Tactic TopSecondDrum = new Tactic("再而衰",1,"我方全体士气 +1\n敌人全体士气 −2\n本回合\n【三而竭】入抽牌堆","本回合我方全军士气 +1，全体敌军士气 −2。三而竭放到抽牌堆顶。",true);
        static readonly Tactic LegacySecondDrum = new Tactic("再而衰",1,"我方全体士气 +1\n指定单个敌人\n本回合士气 −2\n【三而竭】入抽牌堆","本回合我方全体士气 +1，指定单个敌人，使其士气 −2。将三而竭加入抽牌堆。",true);
        static bool AllRidersStrikeTwice(string version) => HasSingleArmyDrums(version) || version=="SC31S" || Campaign.HasAllRiders(version);
        static bool SingleTargetDrum(string version) => !HasSingleArmyDrums(version) && !Campaign.HasArmyDrums(version);
        static Tactic BowStrikeInfo(int u,int close) => new Tactic("攻击",1,$"伤害 {close}\n若距离大于 2\n则伤害 +{3*u-close}\n距离 −1",$"造成 {close} 点伤害，距离大于 2 时改为 {3*u} 点。攻击后距离 −1，最低为 0。",bonus:g=>g.LongShot);
        static Tactic GuardInfo(int u,int units) => new Tactic("防御",1,$"获得 {units*u} 点\n防御",$"本回合获得 {units*u} 点防御。");
        static readonly Tactic previousBowStrike=BowStrikeInfo(Unit,Unit), sc80BowStrike=BowStrikeInfo(Unit,2*Unit), previousGuard=GuardInfo(Unit,1);
        static readonly Tactic LegacyStraggler = new Tactic("溃兵",0,"我方全体\n士气 −1\n在手牌时\n无法打出","无法打出。在手时我方全体士气 −1，离手即恢复。战后保留，可在营地移除。",unplayable:true);
        static readonly Tactic LegacyThirdDrum = new Tactic("三而竭",1,"我方全体士气 +5\n敌人全体士气 −5\n持续 2 回合","我方全军士气 +5，全体敌军士气 −5，持续 2 回合。",true);
        internal static Tactic CardInfo(Card card,string version) =>
            card==Card.Straggler && !NewCardRules(version) ? LegacyStraggler :
            card==Card.ThirdDrum && !NewCardRules(version) ? LegacyThirdDrum :
            card==Card.BowStrike && version=="SC80" ? sc80BowStrike :
            card==Card.BowStrike && ExpandedStats(version) && !Campaign.HasSkirmishBalance(version) ? previousBowStrike :
            (card==Card.Guard || card==Card.SwordGuard) && ExpandedStats(version) && !StrongerGuard(version) ? previousGuard :
            card==Card.BowGuard && ExpandedStats(version) && !Campaign.HasSkirmishBalance(version) ? previousGuard :
            card==Card.SecondDrum && SingleTargetDrum(version) ? LegacySecondDrum :
            card==Card.FirstDrum && LegacyDrumOrder(version) ? TopFirstDrum :
            card==Card.SecondDrum && LegacyDrumOrder(version) ? TopSecondDrum :
            card==Card.Elite && !AllRidersStrikeTwice(version) ? LegacyElite :
            (CardBalance98(version) ? Cards : ExpandedStats(version) ? previousCards : legacyCards)[(int)card];

        public const int OriginalKitCount=4;
        public static readonly string[] KitNames = { "军粮", "金疮药", "烟幕", "抛砖引玉",
            "锦上添花", "破釜沉舟", "刻舟求剑", "以逸待劳", "声东击西" };
        public static readonly string[] KitEffects = { "粮草 +1", $"恢复 {MedicineUnits*Unit} 生命", "距离 +1", "弃 1 张手牌，抽3张牌",
            "随机获得 2 个其他锦囊", "抽3张牌，粮草 +3，本回合士气 +3，下回合粮草 −1",
            "本回合结束时保留手牌", "本回合阵势 +5", "本回合可越过中军攻击主将" };
        internal static string KitEffect(Kit kit,string version) =>
            kit==Kit.Medicine && !NewMedicine(version) ? $"恢复 {MedicineHealing(version)} 生命" : KitEffects[(int)kit];
        public static string KitDescription(Kit kit,string version=Version) => KitNames[(int)kit]+"  ·  "+KitEffect(kit,version);
        public const string FormationLabel = "阵势";
        public const int OriginalTreasureCount=3;
        public static readonly string[] TreasureTitles = { "将印", "强弓", "马鞍", "辎重车", "六韬", "五色令旗", "羽扇",
            "先锋鼓", "八阵图", "铁蒺藜", "护心镜", "黑鸦哨", "冠军侯印", "御赐金令", "万民伞", "神机营", "哥舒军刀",
            "鹰眼", "雁翎箭", "轻羽靴", "玄铁弓", "箭囊",
            "赤兔马", "重装马铠", "虎符", "回马缰", "蒙古短弓", "破军枪", "的卢", "乌骓马", "赵氏兵符",
            "龙筋弦", "铁胎弓", "扳指", "鹰羽箭", "虎筋弓", "养由基之弓", "霸王遗志", "谪仙酒壶", "龙胆亮银枪", "不倒的军旗",
            "韩信兵书", "白马银镫", "乡勇名册", "玄铁重甲", "连弩机括", "孙子兵法", "武穆遗书", "太公阴符", "军令状",
            "焚舟军令", "背水战旗", "急行军令", "孤军深入", "赏功金印", "传国玉玺" };
        internal const string XiangInscription="「生当作人杰，死亦为鬼雄。」";
        public static readonly string[] TreasureEffects=BuildTreasureEffects(Unit);
        static readonly string[] legacyTreasureEffects=BuildTreasureEffects(1);
        internal static string TreasureEffect(Treasure item,string version) =>
            item==Treasure.FeatherFan && Campaign.HasRelics(version) ? "据守街亭山顶前，可请王平接应一次" :
            (ExpandedStats(version) ? TreasureEffects : legacyTreasureEffects)[(int)item];
        static string[] BuildTreasureEffects(int u) => new string[] { FormationLabel+" +1", "士气 +1", "每回合开始时距离 +1",
            "首回合粮草 +2", "首回合多抽2张牌", "每回合第 5 张牌免费", "诸葛亮所赠，暂无战斗效果",
            "首回合士气 +1", "首回合阵势 +1", $"首回合结束时防御 +{5*u}", "每战免疫首次破防伤害", "半血时黑骑奇袭，每战一次", $"每战首次打出{ChargeCardLabel}时，保留全部距离，抽1张牌",
            "首轮粮草 +2，多抽2张牌，首牌免费", "开战时召唤一队骑兵", "第三轮全军齐射，敌军力竭", $"每战首次击破敌方前排，粮草 +1，防御 +{2*u}",
            "每战开场距离额外 +2", $"距离至少 6 时攻击伤害 +{2*u}", "每回合首次降至 0 距离时距离 +2",
            $"距离为 5 时攻击伤害 +{3*u}", "每回合首次增加距离时抽1张牌",
            "每战首次增加距离时，额外增加 3 点距离", $"新召唤的骑兵生命及上限＋{u}", "每战首队召唤的普通骑兵升为虎豹骑",
            $"每战首次打出{ChargeCardLabel}后取回该牌，本回合少花 1 粮草，消失牌除外", $"每回合首次出牌减少距离时，随机造成 {4*u} 点固定伤害",
            "每回合首次击杀抽1张牌", $"回合初孤骑时防御＋{2*u}", "每战首次受伤至半血时距离＋3，下回合粮草＋2",
            "每战首次受伤至半血或以下，获得 50 点固定防御并抽2张牌",
            "弓力上限 +5", "每场战斗开始时获得 3 点弓力", "每回合首次获得弓力时额外 +1",
            "弓力一次减少至少 5 点后抽2张牌", $"{NoAttackRule}获得 2 点弓力", "满弦攻击伤害翻倍",
            "每战首次受致命伤时，反击敌方主将，\n造成 100 固定伤害。若因此获胜，保留 1 生命。",
            "每战首次实际消耗至少 2 粮出牌时，返还 1 粮。",
            "每打出 7 张牌，粮草 +1，抽2张牌。\n跨回合累计，每战重新计数。",
            "每战首次受伤降至半血或以下时，\n获得 50 固定防御和 2 士气。",
            "每战首支用牌召出的部队立即行动一次，已随牌行动的除外",
            $"每轮首次用{ChargeCardLabel}减少距离时保留一半，向下取整",
            "开战随机召来骑兵或盾兵，首轮只承伤。骑兵会解除孤骑",
            "每轮保留至多 30 防御，开场距离至多 1",
            "每轮首张原费 0 或 1 的单体攻击，追加 10 固定伤害",
            "跳过遭遇战选牌，军功 +10，每关 5 次。长平另备 100 可断粮",
            "训练后可付 100 军功再删一张，每关一次",
            "每关首次主动删牌后，可指定一张牌在下一场战斗获得【天生-临时】",
            "精英战奖励多看一张牌，仍选一张",
            "每轮粮草 +1。营地无法休整",
            "轮初生命不高于 40% 时士气 +3。本局游戏生命上限 −20",
            "起手多抽2张牌，首轮首张付费牌减 1 粮。每战失去 5 生命，至少留 1",
            "每轮多抽1张牌，距离 +1。无法召唤普通部队，每战首轮阵势 −2",
            "遭遇战基础军功 +50%。军需官兑换价 +30%",
            "每战起手获得一张「换令」，首轮可换一张手牌" };
        internal static bool IsCavalryTreasure(Treasure item) => item>=Treasure.RedHare && item<=Treasure.Wuzhui;
        internal static bool IsCavalrySchool(Card card) => (card>=Card.Whip && card<=Card.Decapitate) ||
            card==Card.ChargeRecruit || card==Card.FlankingRide;
        internal static bool IsPowerTreasure(Treasure item) => item>=Treasure.DragonString && item<=Treasure.YangBow;
        internal static bool IsArcherTreasure(Treasure item) => IsPowerTreasure(item) || (item>=Treasure.EagleEye && item<=Treasure.Quiver);
        public static readonly string[] TreasureNames = Array.ConvertAll((Treasure[])Enum.GetValues(typeof(Treasure)),
            item=>TreasureTitles[(int)item]+"  ·  "+TreasureEffects[(int)item]);
        public bool DistanceSaddle => HasModernSingleRules || RulesVersion=="SC22S" || RulesVersion=="SC21S" || Campaign.HasDistanceSaddle(RulesVersion);
        public bool LegacyLoot => !HasModernSingleRules && RulesVersion!="SC22S" && !Campaign.HasBattleDrops(RulesVersion);
        public string TreasureLabel(Treasure item) => item==Treasure.Saddle && !DistanceSaddle
            ? "马鞍  ·  每回合开始获得 1 点基础防御" : TreasureTitles[(int)item]+"  ·  "+TreasureEffect(item,RulesVersion);
        public static bool IsCavalryExclusive(Card card) => IsCavalrySchool(card) ||
            card==Card.Strike || card==Card.Guard || card==Card.Cavalry || card==Card.Retreat || card==Card.Charge ||
            card==Card.Wind || card==Card.Dust || card==Card.Counter || card==Card.Tiger ||
            card==Card.Elite || card==Card.MassCharge || card==Card.Thunder || card==Card.LeadCharge ||
            card==Card.LongRaid || card==Card.CavalryCover || card==Card.GrainRaid || card==Card.Courier ||
            card==Card.ReformRanks || card==Card.Plunder || card==Card.Regroup ||
            card==Card.ReinIn || card==Card.TravelLight || card==Card.SpurOn ||
            card==Card.MountedGuard || card==Card.Forage || card==Card.Recruit;

        public bool Infantry => campaign?.Infantry==true;
        public bool Shield => campaign?.Shield==true;
        internal bool LegacyShieldAttack => campaign?.LegacyShieldAttack==true;
        internal int ShieldOpeningGuard { get; private set; }
        public bool Archer => campaign?.Archer==true;
        bool LegacyInfantryOpening => Infantry && campaign.Starters<StarterSet.InfantryFive;
        internal static bool IsForestStrike(Card? card) => card==Card.ForestStrike || card==Card.FreeForestStrike;
        internal static bool IsSwordSchool(Card card) => card==Card.DodgeIntent || card==Card.SwordTraining ||
            (card>=Card.Swallow && card<=Card.SwordUnity && card!=Card.LeaveNoTrace);
        internal static bool SingleSword(Card? card) => card==Card.Rainbow || card==Card.ThroatCut || card==Card.SplitSky ||
            card==Card.SwallowTurn || card==Card.BackEdge || card==Card.FlyingSword || card==Card.PierceHeart ||
            card==Card.ShadowStrike || card==Card.FatalCut || card==Card.TenSteps;
        internal static bool SwordAction(Card? card) => SingleSword(card) || card==Card.SwordStorm || IsSwordAttack(card);
        public static bool IsSwordAttack(Card? card) => card==Card.Swallow || card==Card.ChaseMoon || card==Card.LotusSong ||
            card==Card.SwordStrike || card==Card.InsightStrike || card==Card.SwordWave || card==Card.BambooBreak || IsForestStrike(card);
        public static bool IsInfantryExclusive(Card card) => IsSwordSchool(card) || IsSwordAttack(card) || card==Card.SwordGuard || card==Card.Fervor || card==Card.Lamplight || card==Card.Relentless;
        static bool IsShieldStarter(Card card) => card>=Card.ShieldStrike && card<=Card.ShieldSummon;
        internal static bool IsResolveTactic(Card card) => card==Card.BloodRecruit || (card>=Card.BitterRuse && card<=Card.DesperateCounter);
        internal int LifeCost(Card card) => card==Card.BurnBlood ? 2*Scale :
            card==Card.BitterRuse || card==Card.BloodShield || card==Card.BloodRecruit ? Scale : 0;
        internal static bool IsShieldExclusive(Card card) => card==Card.BloodRecruit || card==Card.HoldGround || IsShieldStarter(card) || card==Card.Immovable || (card>=Card.ShieldBash && card<=Card.ShieldAdvance) ||
            (card>=Card.HiddenBlade && card<=Card.Bulwark) || (card>=Card.Parry && card<=Card.PatientDefense) ||
            (card>=Card.ReadMoves && card<=Card.BreakRanks) || (card>=Card.BitterRuse && card<=Card.StandFirm);
        static bool IsArcherStarter(Card card) => card>=Card.BowStrike && card<=Card.Precision;
        internal static bool IsArcherExclusive(Card card) => card==Card.VolleyPower || card==Card.StringWind || IsArcherStarter(card) || card==Card.ArrowRain || card==Card.MountedArchery || card==Card.Snipe ||
            (card>=Card.PartingShot && card<=Card.ChaseWind) || (card>=Card.Lure && card<=Card.Restock) ||
            (card>=Card.FlyingGeneral && card<=Card.HalberdShot) || card==Card.FieryAssault ||
            (card>=Card.DrawBow && card<=Card.Stockpile) || (card>=Card.Tumble && card<=Card.FillQuiver) ||
            (card>=Card.DrawString && card<=Card.SunShot);
        internal static bool IsStarter(Card card) => IsArcherStarter(card) || IsShieldStarter(card) || card<=Card.Charge || (card>=Card.SwordStrike && card<=Card.Fervor);
        internal static bool BypassesProtection(Card? card) => card==Card.Decapitate || card==Card.ShadowStrike || card==Card.TenSteps || card==Card.Snipe || card==Card.HalberdShot;
        internal static bool IsBowAttack(Card? card) => card==Card.FeintShot || card==Card.CloudPiercer || card==Card.TwinEagles ||
            card==Card.OpportunityShot || card==Card.HeartShot || card==Card.TrialShot || card==Card.Barrage || card==Card.RetreatingShot || card==Card.BowStrike || card==Card.Snipe || card==Card.HalberdShot ||
            card==Card.PartingShot || card==Card.CloseShot || card==Card.LongShot ||
            card==Card.DoubleShot || card==Card.TurningShot || card==Card.ArmorPiercer || card==Card.LastShot;
        internal static bool IsVolley(Card? card) => card==Card.SunShot || card==Card.ArrowRain || card==Card.HighVolley || card==Card.Hunt;
        internal static bool IsAreaAttack(Card? card) => card==Card.SweepCharge || IsVolley(card) || card==Card.ShieldCrash || card==Card.BreakRanks;
        public static bool IsAttack(Card card) => card==Card.Overlord || card==Card.DefyDeath || card==Card.CoveredStrike || card==Card.GuardAssault || card==Card.ShieldBash || card==Card.ShieldAdvance || IsAreaAttack(card) || IsBowAttack(card) || SwordAction(card) || card==Card.ShieldStrike || card==Card.Strike || card==Card.Counter ||
            IsCharge(card) || card==Card.Elite || IsSquadOrder(card) || card==Card.SwallowSpear || card==Card.Sling ||
            card==Card.RideShoot || card==Card.PiercingLance || card==Card.Trample || card==Card.LoneStrike;
        public static bool NeedsTarget(Card card,string version=Version) => (IsAttack(card) && !IsAreaAttack(card) && card!=Card.Barrage && card!=Card.SwordStorm) || card==Card.FeignRetreat || card==Card.FindGap || card==Card.Doubt ||
            (card==Card.SecondDrum && SingleTargetDrum(version)) || card==Card.Weaken || card==Card.Expose;

        public readonly int Seed;
        RunRandom random;
        public int Round { get; private set; } = 1;
        public int Health { get; private set; }
        readonly Enemy[] formation;
        readonly int wolfHealth;
        public bool WolfPack => wolfHealth>0;
        public readonly bool TutorialWolf;
        bool NewOrders => Campaign.HasEncounterOrders(RulesVersion);
        internal Enemy Recipient(Enemy target)
        {
            if(target==Center && formation[(int)Slot.Left].Covering) return formation[(int)Slot.Left];
            return target;
        }

        void AssignOrders(int group,bool small)
        {
            // A separate stream keeps intent rolls out of card shuffles and campaign rewards.
            var stream=new RunRandom(random.Copy().Next(int.MaxValue));
            foreach(var unit in Enemies) {
                if(!unit.Alive) continue;
                bool boss=unit==Boss;
                if(unit.IsWolf) unit.Assign(boss ? EnemyRole.WolfKing : EnemyRole.Wolf,stream);
                else if(unit.IsBear) unit.Assign(EnemyRole.Bear,stream);
                else if(unit.IsTiger) unit.Assign(EnemyRole.Tiger,stream);
                else if(Bandits && !boss) unit.Assign(EnemyRole.Bandit,stream);
                else if(group==1 && !ZhaoTroops) {
                    var role=small ? EnemyRole.Scout : boss ? EnemyRole.Captain :
                        unit==Center ? EnemyRole.Center : unit.Slot==Slot.Left ? EnemyRole.Left : EnemyRole.Right;
                    unit.Assign(role,stream);
                }
            }
        }
        public bool Bandits { get; }
        internal Rebel RebelLeader { get; }
        internal bool Rebels => RebelLeader!=Rebel.None;
        internal bool StrongerElites => Campaign.HasRebelEliteBalance(RulesVersion);
        internal int RebelFirstHit => StrongerElites ? 3 : 2;
        internal int ShieldSecondHit => StrongerElites ? 5 : 3;
        internal string RebelTitle => Leaderless ? RebelLeader==Rebel.Drummer ? "叛军拦路" : "叛军突袭" : Boss.Name;
        internal string RebelRule => RebelLeader==Rebel.Drummer ?
            "鼓手攻击与鼓舞交替，刀兵先行动。鼓舞使存活叛军士气 +1。\n刀兵阵亡则当轮鼓舞落空，之后鼓手只进攻。" :
            RebelLeader==Rebel.Breaker ? "锐卒交替攻击 20、破阵 30。其中破阵的 10 点无视防御，仍可闪避或由部队承受。" :
            RebelLeader==Rebel.Brute ? $"攻击 {Points(RebelFirstHit)}、蓄力、重击 80、喘息。亮出重击后，出手前打掉力士 30 生命，重击改为攻击 20。" :
            (StrongerElites ? "开局防御 30。" : "")+$"攻击 {Points(RebelFirstHit)}、架盾 30、攻击 {Points(ShieldSecondHit)}、架盾 30。防御持续至下次敌方行动前，不叠加。";
        public bool Marauders { get; }
        // Negative reserves are unlimited in pre-SC80 replays.
        public int MarauderReserves { get; private set; }
        public bool Routed { get; }
        // Always draw both intents, even when the shared cooldown forces an attack.
        internal int RollRoutedIntent() => random.Next(2);
        public bool TimedRumor => Routed && Campaign.HasSkirmishBalance(RulesVersion);
        int rumorRelease;
        public int RumorRoundsLeft => Math.Max(0,rumorRelease-Round);
        public string RumorRule => TimedRumor ?
            "流言使士气 −1，持续两轮，不叠加。期间只能攻击。双人各 10，单人开轮时攻击 20，每过一轮 +10，最高 40。" :
            "每名溃兵每轮独立选择流言或攻击，各占一半。流言使我方士气 −1，可叠加至本场战斗结束。";

        // Resolve duplicate rolls once in action order, before the player acts.
        // Killing or disabling the chosen caster cannot transfer its intent.
        int RoutedIntent(Enemy forecast=null)
        {
            bool next=forecast!=null;
            bool taken=rumorRelease>Round+(next?1:0);
            int alive=0;
            foreach(var e in Enemies) if(e.Alive) {
                alive++;
                if(next && e.SpreadingRumor) taken=true;
            }
            for(int i=4;i<AttackOrder.Length;i++) {
                var unit=Enemies[(int)AttackOrder[i]];
                if(!unit.Alive) continue;
                bool rumor=!taken && unit.RoutedRoll(next)==0;
                if(rumor) taken=true;
                int units=rumor ? 0 : alive==1 ? Math.Min(4,Round+(next?2:1)) : 1;
                if(!next) unit.SetRoutedIntent(units);
                else if(unit==forecast) return Points(units);
            }
            return 0;
        }
        internal int RoutedForecast(Enemy unit) => RoutedIntent(unit);
        public bool ZhaoScouts { get; }
        public bool ZhaoVanguard { get; }
        public bool ZhaoTroops => ZhaoScouts || ZhaoVanguard;
        public bool ScoutFlightPending => ZhaoScouts && (Center.Fleeing ||
            Enemies[(int)Slot.Left].Fleeing || Enemies[(int)Slot.Right].Fleeing);
        public bool ScoutPenalty { get; }
        internal bool ScoutPursuit => ZhaoScouts && Campaign.HasScoutPursuit(RulesVersion);
        internal int ScoutTeams { get; }
        internal int ScoutEscapes { get; private set; }
        internal int ScoutKills {
            get {
                int kills=0;
                foreach(var unit in Enemies) if(unit.IsScout && !unit.Alive && !unit.Escaped) kills++;
                return kills;
            }
        }
        internal int ScoutTurnsLeft {
            get {
                int next=4;
                foreach(var unit in Enemies) if(unit.Alive && unit.IsScout)
                    next=Math.Min(next,unit.ScoutTurnsLeft+(unit.Doubt ? 1 : 0));
                return next;
            }
        }
        // Partial interceptions keep the escape outcome. Only an actual wipe is a victory.
        internal bool EarnsRewards => State==Phase.Held || (State==Phase.Escaped && ScoutPursuit && ScoutKills>0);
        internal int ScoutMerit => ScoutKills==ScoutTeams ? (ScoutTeams==3 ? 30 : 25) : 10*ScoutKills;
        internal string ScoutRule => ScoutPursuit ?
            "首轮防御 +10，次轮整队，第三轮末撤离。每逃走一队，后续多一战开局阵势 −1。" : ScoutWarning;
        internal string ScoutResult => ScoutEscapes==0 ? $"全歼 {ScoutTeams} 队斥候" :
            $"拦下 {ScoutKills}/{ScoutTeams} 队，逃走 {ScoutEscapes} 队";
        public const string ScoutWarning="斥候首轮防御，次轮逃跑。任一队逃脱，本场战斗无奖励，接下来三战开局阵势 −1。";
        internal bool StaggeredCharges => ZhaoVanguard && Campaign.HasEncounterPacing(RulesVersion);
        internal int LastChargeRound { get; set; }

        // At most three riders. Forecast and execution use the same queue.
        // Enemies are in center/left/right order, which also breaks ties.
        internal int ChargeIn(Enemy target)
        {
            if(!target.Alive) return -1;
            int used=0;
            for(int turn=LastChargeRound==Round ? Round+1 : Round;turn<=Round+6;turn++) {
                Enemy first=null;
                for(int i=0;i<3;i++) {
                    var unit=Enemies[i];
                    if(!unit.Alive || (used & (1<<i))!=0 || unit.ReadyRound>turn || (turn==Round && unit.Doubt)) continue;
                    if(first==null || unit.ReadyRound<first.ReadyRound) first=unit;
                }
                if(first==null) continue;
                if(first==target) return turn-Round;
                used|=1<<(int)first.Slot;
            }
            return -1;
        }
        public string VanguardRule=> StaggeredCharges ?
            $"中军第 3 轮先冲锋，侧翼依次晚一轮。每轮至多一队冲锋，基础伤害 {8*Scale}。冲锋后重新拉开距离。" :
            $"每队独立计算距离，前两轮各增加 2，第三轮冲锋造成距离 ×{2*Scale} 的伤害，随后重新拉开距离。";
        internal bool FullRanks => Center.Alive && Enemies[(int)Slot.Left].Alive && Enemies[(int)Slot.Right].Alive;
        const int MarauderHealth=2;
        public bool ThiefEncounter => Boss.IsThief;
        public const int EscapeDelay=3;
        public Card? StolenCard { get; private set; }
        public string StolenName => StolenCard.HasValue ? Cards[(int)StolenCard.Value].Name : "";
        public bool FinalBoss { get; }
        public long FinalDamage { get; private set; }
        public bool Executing => FinalBoss && Round>=8;
        internal int FinalBaseDamage => Executing ? 0 : 100 << (Round-1);
        internal bool FinalSaveUsed => FinalBoss && (Revived || WineUsed);
        public bool Leaderless => Boss.MaxHealth==0;
        internal bool HasBanditFollowers => Center.Alive || Enemies[(int)Slot.Left].Alive || Enemies[(int)Slot.Right].Alive;
        internal int PendingRally => !BetweenAttacks && Boss.Buffing && Boss.Inspiring ? Enemy.RallyMorale : 0;
        public Slot? SummonedSlot { get; private set; }
        public IReadOnlyList<Enemy> Enemies { get; }
        public Enemy Center => Enemies[(int)Slot.Center];
        public Enemy Boss => Enemies[(int)Slot.Boss];
        internal Enemy FrontTarget => Center.Alive ? Center : Boss.Alive ? Boss :
            Enemies[(int)Slot.Left].Alive ? Enemies[(int)Slot.Left] : Enemies[(int)Slot.Right];
        bool Cleared => Leaderless ? !FrontTarget.Alive : !Boss.Alive;
        public Enemy PendingTarget { get; private set; }
        public readonly Slot?[] OpeningTargets=new Slot?[FormationSize];
        public int Guard { get; private set; }
        public readonly DamageStatus Status=new DamageStatus();
        int grain;
        public int TurnGrain { get; private set; }
        public int SwordIntent { get; private set; }
        internal bool DodgeIntentActive { get; private set; }
        internal int DodgeRewards { get; private set; }
        public int Dodges { get; private set; }
        public bool DodgeAll { get; private set; }
        public bool LastDodged { get; private set; }
        public int DodgeDraw { get; private set; }
        public bool DefendedThisTurn { get; private set; }
        public bool KilledThisTurn => killedThisTurn;
        public bool NoAttacksInHand => !Hand.Exists(IsAttack);
        public bool SwordUnityActive { get; private set; }
        public bool SwordControlActive { get; private set; }
        public bool WanderingActive { get; private set; }
        public bool SwordChimeActive { get; private set; }
        public int ChimeCount { get; private set; }
        public bool TenBladesActive { get; private set; }
        public int BladeCount { get; private set; }
        internal bool SwordTrainingActive { get; private set; }
        internal int TrainingHits { get; private set; }
        internal int TrainingRewards { get; private set; }
        int pendingSwordIntent;
        int nextSwordGrain, lastAttackIndex=-1;
        public int DiscardAttacks {
            get {
                int count=0;
                foreach(Card card in Discard) if(IsAttack(card)) count++;
                return count;
            }
        }
        public bool CanReturnAttack => lastAttackIndex>=0 && lastAttackIndex<Discard.Count;
        // Discounts belong to a particular copy, even if the hand has identical cards.
        int[] handDiscount;
        internal bool WhistleLocked => whistleLocked;
        bool whistleLocked, stirrupUsed, repeaterUsed, manualUsed, marchUsed;
        bool MarchDiscount(Card card) => OpeningTurn && !marchUsed && BaseCost(card)>0 && Treasures.Contains(Treasure.ForcedMarch);
        int BeforeMarch(int index) => Math.Max(0,Cost(Hand[index])-
            (handDiscount!=null && index<handDiscount.Length ? handDiscount[index] : 0));
        public int CostAt(int index) => Math.Max(0,BeforeMarch(index)-(MarchDiscount(Hand[index]) ? 1 : 0));
        void DiscountAt(int index,int discount)
        {
            if(discount<=0) return;
            if(handDiscount==null) handDiscount=new int[HandLimit];
            handDiscount[index]=discount;
        }
        // Pile and position distinguish identical cards. One slot can carry both keywords.
        sealed class CardMark
        {
            internal bool Innate, Retained, TempInnate;
            internal List<Card> Pile;
            internal int Slot, OriginalSlot;
        }
        List<CardMark> marks;
        bool stolenInnate, stolenRetained;
        int stolenOrder=-1;
        CardMark pendingMark;
        void PlacePlayedMark(List<Card> pile,int slot)
        {
            if(pendingMark==null) return;
            pendingMark.Pile=pile;
            pendingMark.Slot=slot;
            pendingMark=null;
        }
        CardMark MarkAt(List<Card> pile,int index)
        {
            if(marks!=null) foreach(var mark in marks)
                if(mark.Pile==pile && mark.Slot==index) return mark;
            return null;
        }
        internal bool IsTempInnate(List<Card> pile,int index) => MarkAt(pile,index)?.TempInnate==true;
        internal bool IsInnate(List<Card> pile,int index) => MarkAt(pile,index)?.Innate==true;
        internal bool IsRetained(List<Card> pile,int index) => MarkAt(pile,index)?.Retained==true;
        void MoveMark(List<Card> from,int index,List<Card> to=null,bool remove=true)
        {
            if(marks==null) return;
            foreach(var mark in marks) {
                if(mark.Pile!=from) continue;
                if(mark.Slot==index) {
                    mark.Pile=to;
                    mark.Slot=to==null ? -1 : to.Count;
                } else if(remove && mark.Slot>index) mark.Slot--;
            }
        }
        void InsertDraw(int index,Card card)
        {
            if(marks!=null) foreach(var mark in marks)
                if(mark.Pile==Deck && mark.Slot>=index) mark.Slot++;
            Deck.Insert(index,card);
        }
        void SwapDraw(int i,int j)
        {
            if(marks!=null) foreach(var mark in marks)
                if(mark.Pile==Deck) mark.Slot=mark.Slot==i?j:mark.Slot==j?i:mark.Slot;
            Card card=Deck[i];
            Deck[i]=Deck[j];
            Deck[j]=card;
        }
        bool RemoveFromPile(List<Card> pile,Card card,List<Card> to=null)
        {
            int index=pile.IndexOf(card);
            if(index<0) return false;
            if(pile==Hand) HandMoved?.Invoke(HandMove.Remove,index,card);
            MoveMark(pile,index,to);
            pile.RemoveAt(index);
            return true;
        }
        void RemoveHand(int index,List<Card> to=null)
        {
            HandMoved?.Invoke(to==Discard ? HandMove.Discard : HandMove.Remove,index,Hand[index]);
            MoveMark(Hand,index,to);
            Hand.RemoveAt(index);
            if(handDiscount==null) return;
            Array.Copy(handDiscount,index+1,handDiscount,index,HandLimit-index-1);
            handDiscount[HandLimit-1]=0;
        }
        Card RemoveDiscard(int index,List<Card> to=null)
        {
            var card=Discard[index];
            MoveMark(Discard,index,to);
            Discard.RemoveAt(index);
            if(lastAttackIndex==index) lastAttackIndex=-1;
            else if(lastAttackIndex>index) lastAttackIndex--;
            return card;
        }
        void Retrieve(int index,bool free=false)
        {
            var card=RemoveDiscard(index,Hand);
            TakeIntoHand(card,Discard);
            DiscountAt(Hand.Count-1,free ? BaseCost(card) : SwordControlActive ? 1 : 0);
        }

        public int RelentlessStacks { get; private set; }
        public int CombosThisTurn { get; private set; }
        public bool ComboPlayedThisTurn => CombosThisTurn>0;
        internal bool SwordWaveFree => CombosThisTurn>=(RevisedCards ? 2 : 1);
        public int SwordHitCount => SwordHitsFor(Card.SwordStrike);
        public int SwordHitsFor(Card card) =>
            (card==Card.BambooBreak ? 3+CombosThisTurn : card==Card.LotusSong ? 4 : 2)+(ComboPlayedThisTurn ? 0 : RelentlessStacks);
        internal int PendingSwordHits { get; private set; }
        public int CardsPlayedThisTurn { get; private set; }
        public bool BloodFree { get; private set; }
        public bool UnyieldingReady { get; private set; }
        public bool Revived { get; private set; }
        internal bool LegacyUsed { get; private set; }
        internal bool FlaskUsed { get; private set; }
        internal bool BannerUsed { get; private set; }
        internal int SpearProgress { get; private set; }
        internal int FerryRestored { get; private set; }
        int baidiTurns;
        internal bool WineUsed { get; private set; }
        internal bool WineReady => campaign?.FamilyWine==true && !WineUsed && !FinalSaveUsed && (!FinalBoss || Round<9);
        internal int WineLife => Math.Min(HealthLimit,31);
        public bool RevivalProtection { get; private set; }
        public bool StandFirmActive { get; private set; }
        public int MoralePerLoss { get; private set; }
        public int GuardPerLife { get; private set; }
        public int DesperateCounters { get; private set; }
        public int DesperatePower => (Health<=HealthLimit/4 ? 5 : 2)*Scale;
        public int MissingLife => HealthLimit-Health;
        public int BackToWaterGuard => GuardLocked ? 0 : GuardFor(Health<=HealthLimit/2 ? 8 : 3);
        public int BloodShieldGuard => GuardLocked ? 0 : Points(Adjust(5,FormationBonusAt(Math.Max(1,Health-Scale))));
        public bool TokenFree => !tokenSpent && Treasures.Contains(Treasure.ImperialToken);
        bool tokenSpent;
        public int ParasolLevel => Treasures.Contains(Treasure.Parasol) ? Math.Max(1,campaign?.ParasolLevel??1) : 0;
        public bool FifthCardFree => CardsPlayedThisTurn==4 && Treasures.Contains(Treasure.CommandFlag);
        public int Grain {
            get {
                int available=grain;
                foreach(var card in Hand) if(card==Card.Qingye) available--;
                return Math.Max(0,available);
            }
        }
        public int Distance { get; private set; }
        public int Wind { get; private set; }
        public bool GainedDistance { get; private set; }
        public bool ChargedThisTurn { get; private set; }
        internal bool ChargeKillThisTurn { get; private set; }
        internal int FlankingGain => Math.Min(3,1+CavalryCount);
        public bool SpentDistanceThisTurn { get; private set; }
        public bool PlunderedThisTurn { get; private set; }
        public bool ForagedThisTurn { get; private set; }
        string ForageBlock => ForagedThisTurn ? "本回合已使用以战养战" :
            CavalryCount==0 ? "需要至少一队我方骑兵" : null;
        string PlunderBlock => PlunderedThisTurn ? "本回合已使用趁势夺粮" :
            !SpentDistanceThisTurn ? $"须先用{ChargeCardLabel}减少距离" : null;
        public int ScoutRounds { get; private set; }
        public int ExtraTurns { get; private set; }
        public bool IsExtraTurn { get; private set; }
        public bool Stunned { get; private set; }
        bool stunNextTurn;
        public const string StunNotice="击晕 · 本回合无法出牌，可用锦囊";
        public Phase State { get; private set; }
        public Card? Pending { get; private set; }
        public List<Card> Hand { get; private set; } = new List<Card>();
        public List<Card> Deck { get; private set; } = new List<Card>();
        public List<Card> Discard { get; private set; } = new List<Card>();
        public readonly List<Card> Exhausted = new List<Card>();
        // Both types share arrival order, formation slots and damage interception.
        public readonly List<Rider> Riders = new List<Rider>();
        internal bool HoldGroundActive { get; private set; }
        internal bool HoldGroundUsed { get; private set; }
        public int ShieldCount => Riders.Count-CavalryCount;
        public bool ImmovableActive { get; private set; }
        public bool BulwarkActive { get; private set; }
        public int ShieldMoraleOnDeath { get; private set; }
        public int CoveredStrikeBase => (ShieldCount>0 ? 4 : 2)*Scale;
        public int Spikes { get; private set; }
        public int LastRetaliation { get; private set; }
        public int ParryStacks { get; private set; }
        public bool ReadMovesActive { get; private set; }
        public bool IntimidateActive { get; private set; }
        public int NextBlockDraw { get; private set; }
        public bool LastBlockDraw { get; private set; }
        public bool LastIntimidated { get; private set; }
        int intimidatedSlots;
        public bool RedirectActive { get; private set; }
        public int MoralePerBlock { get; private set; }
        public int LastBlockMorale { get; private set; }
        public bool Countered { get; private set; }
        public bool CanReplenishBySummoning => ShieldCount==0 && RiderCapacity>0;
        public int ReplenishLife {
            get {
                int life=0;
                foreach(var squad in Riders) if(squad.Shield) life+=Math.Min(2*Scale,ShieldLife-squad.Life);
                return life;
            }
        }
        public int CavalryCount {
            get {
                int count=0;
                foreach(var squad in Riders) if(!squad.Shield) count++;
                return count;
            }
        }
        public readonly List<Kit> Bag = new List<Kit>(BagCapacity);
        public readonly List<Treasure> Treasures = new List<Treasure>();
        public string Loot { get; private set; }
        public const int HoldRounds=8;
        public bool LiMu { get; }
        public bool Bitiguan { get; }
        public bool CannonOrder => Bitiguan && campaign.Advance==BitiOrder.Cannon;
        int ridgeRound;
        internal bool BrokeArmorInTime => Bitiguan && ridgeRound>0 && ridgeRound<=3;
        public bool RidgePending => ridgeRound>0 && ridgeRound==Round;
        public bool LiFallen { get; private set; }
        public bool LiSaved => Bitiguan && !LiFallen && (!Center.Alive || State==Phase.Held);
        public bool LegacyBiti => Bitiguan && RulesVersion=="SC51";
        internal int BitiPower(Slot slot,int round)
        {
            if(LegacyBiti) return LegacyBitiPower(slot,round,Distance);
            return VolleyPower(slot,round,round%2==1);
        }
        static int LegacyBitiPower(Slot slot,int round,int distance) => VolleyPower(slot,round,distance>=2);
        static int VolleyPower(Slot slot,int round,bool left)
        {
            switch(slot) {
                case Slot.Left: return left ? 4 : 0;
                case Slot.Right: return left ? 0 : 5;
                case Slot.Center: return 2;
                default: return round%2==0 ? 4 : 0;
            }
        }
        public int BitiLoss(Card card,Enemy target)
        {
            if(!Bitiguan || ExtraTurns>0 || RevivalProtection || DodgeAll) return 0;
            int damage=PreviewAttack(card,target);
            bool legacyCharge=LegacyBiti && IsCharge(card) &&
                (ChampionUsed || !Treasures.Contains(Treasure.ChampionSeal));
            bool killed=damage>=target.Health+(card==Card.Rainbow ? 0 : target.Guard);
            int dodges=Dodges+(card==Card.SwallowTurn && DefendedThisTurn ? 1 : 0);
            if(killed && target==Boss) return 0;
            long block=Guard+(caltropsReady?5L*Scale:0L);
            if(killed && !SaberUsed && Treasures.Contains(Treasure.GeshuSaber)) block+=2*Scale;
            bool mirror=MirrorReady, token=!ZhaoTokenUsed && Treasures.Contains(Treasure.ZhaoToken);
            int life=Health, reserve=0;
            bool wine=WineReady, banner=!BannerUsed && Treasures.Contains(Treasure.LastBanner);
            bool legacy=!LegacyUsed && Treasures.Contains(Treasure.LegacyOfXiang);
            foreach(var rider in Riders) reserve+=rider.Life;
            bool mayRecruit=HoldGroundActive && !HoldGroundUsed && RiderCapacity>0;
            int afterFirstLoss=Riders.Count==0 ? 0 : reserve-Riders[0].Life;
            int bossLife=Boss.Health-(target==Boss?damage:0);
            for(int i=4;i<AttackOrder.Length;i++) {
                var enemy=Enemies[(int)AttackOrder[i]];
                if(!enemy.Alive || enemy.Doubt || (target==enemy && killed)) continue;
                int power=legacyCharge ? LegacyBitiPower(enemy.Slot,Round,0) : enemy.Power;
                if(power==0) continue;
                int incoming=enemy.Status.Modify(AttackAtMorale(power,enemy.Morale),Status);
                if(incoming>0 && dodges>0) { dodges--; continue; }
                int blocked=(int)Math.Min(block,incoming);
                block-=blocked;
                incoming-=blocked;
                if(incoming==0) {
                    if(blocked>0 && mayRecruit) {
                        mayRecruit=false;
                        if(Riders.Count<RiderCapacity || reserve<=afterFirstLoss) reserve+=ShieldLife;
                    }
                    continue;
                }
                if(mirror) { mirror=false; continue; }
                int absorbed=Math.Min(reserve,incoming);
                reserve-=absorbed;
                if(absorbed==incoming) continue;
                int loss=Math.Min(life,incoming-absorbed);
                life-=loss;
                if(life<=0) {
                    if(legacy && bossLife+Boss.Guard<=100 && Boss.Alive) return Health-1;
                    legacy=false;
                    if(UnyieldingReady) return Health-1;
                    if(!wine) return Health;
                    wine=false;
                    life=WineLife;
                }
                if(!GuardLocked) block+=(long)GuardPerLife*loss;
                if(banner && life<=HealthLimit/2) { banner=false; if(!GuardLocked) block+=50; }
                if(token && life<=HealthLimit/2) { token=false; block+=50; }
                if(!whistleLocked && !WhistleUsed && life<=HealthLimit/2 && bossLife<=10*Scale && Treasures.Contains(Treasure.RavenWhistle)) break;
            }
            return Health-life;
        }
        public bool Tongguan { get; }
        public bool GuardingPass => Tongguan && campaign.HoldPass==true;
        public bool Sortie => Tongguan && !GuardingPass;
        public bool Withdrew { get; private set; }
        internal readonly bool EscortingLetter;
        internal bool DeliveredLetter => EscortingLetter && State==Phase.Held && !Withdrew && Cleared;
        internal int FerryTurns { get; private set; }
        public bool SaberUsed { get; private set; }
        public int Trenches { get; private set; }
        int trenchBlocked, pursuitRound;
        public bool Pursuit => Round==pursuitRound && pursuitRound>0;
        public bool TriggersPursuit(Card card,Enemy target) => Sortie && Round<=3 && pursuitRound==0 &&
            IsCharge(card) && target==Boss && !BossProtected;

        // Resolve in the same order as TakeHit. A guard card may save a trench for a later attack.
        internal bool StopsAtTrench(Enemy target,int extraGuard=0)
        {
            int guard=Adjust(Guard,extraGuard), left=Trenches;
            for(int i=4;i<AttackOrder.Length && left>0;i++) {
                var enemy=Enemies[(int)AttackOrder[i]];
                int damage=enemy.Damage;
                bool stopped=damage>guard;
                if(target==enemy) return stopped;
                if(stopped) left--;
                guard=Math.Max(0,guard-damage);
            }
            return false;
        }

        internal int PassPower(Slot slot,int round,bool previewPursuit=false)
        {
            bool even=round%2==0;
            if(GuardingPass) {
                if(slot!=Slot.Boss) return slot==Slot.Center?1:2;
                if(!even) return 0;
                if(!Sc84Balance || campaign.Act==1 || round==2) return 6;
                return thirdActBoss ? (round==4?10:12) : (round==4?8:10);
            }
            switch(slot) {
                case Slot.Left: return even || previewPursuit || round==pursuitRound ? 4 : 0;
                case Slot.Right: return (!even && round>=3) || previewPursuit || round==pursuitRound ? 5 : 0;
                case Slot.Boss: return round<4 ? 0 : even ? 6 : 3;
                default: return 0;
            }
        }
        public bool DefendingCamp => LiMu && campaign.Order==YianOrder.GuardCamp;
        public int HuanLife { get; private set; }
        public bool Mobei { get; }
        public const int HuoLastRound=6, EscapeLimit=16;
        public int HuoStrike => 18*Scale;
        public bool Escort => Mobei && campaign.MarchOrder==MobeiOrder.Escort;
        public bool GuardLocked => Mobei && campaign.MarchOrder==MobeiOrder.Vanguard && Round<=2;
        public bool HuoPresent => HasAlly(BattleAlly.Huo);
        public bool SealedSummit => HuoPresent && State==Phase.Held;
        public int HuoDistance { get; private set; }
        public int HuoImpact { get; private set; }
        public int Flight { get; private set; }
        public bool ChampionUsed { get; private set; }
        // Story units own their files even while moving. Riders remain in arrival order.
        public BattleAlly LeftAlly { get; private set; }
        public BattleAlly RightAlly { get; private set; }
        public int AllyCount => RightAlly!=BattleAlly.None ? 2 : LeftAlly!=BattleAlly.None ? 1 : 0;
        public bool AllyPresent => AllyCount!=0;
        public bool HasAlly(BattleAlly ally) => ally!=BattleAlly.None && (LeftAlly==ally || RightAlly==ally);

        internal bool TryDeployAlly(BattleAlly ally)
        {
            if(ally==BattleAlly.None || HasAlly(ally) || AllyCount>=2) return false;
            // Pass defenses break from the left, then the center, then the right.
            if(!AllyPresent && Trenches<FormationSize) LeftAlly=ally;
            else if(AllyPresent && Trenches==0) RightAlly=ally;
            else return false;
            while(Riders.Count>RiderCapacity) Riders.RemoveAt(0);
            return true;
        }

        internal void WithdrawAlly(BattleAlly ally)
        {
            if(!HasAlly(ally)) return;
            if(LeftAlly==ally) LeftAlly=RightAlly;
            RightAlly=BattleAlly.None;
        }
        public readonly bool Tumu;
        public bool Both => Tumu && campaign.RescueOrder==TumuOrder.Both;
        public bool DefendingArmy => Tumu && campaign.RescueOrder!=TumuOrder.Emperor;
        public int EmperorLife { get; private set; }
        public int ZhangLife { get; private set; }
        public bool EmperorPresent => HasAlly(BattleAlly.Emperor);
        public bool ZhangPresent => HasAlly(BattleAlly.ZhangFu);
        public bool EmperorSaved => State==Phase.Held && EmperorLife>0 && (!Both || breakoutRound>0);
        public static readonly string[] CampNames={"五军营","三千营","神机营"};
        readonly int[] campHp=new int[3];
        public int CampLife(int index) => campHp[index];
        public int Rescued { get; private set; }
        public int SavedCount { get; private set; }
        public bool Saved(int index) => (Rescued & (1<<index))!=0;
        public int ThreatenedCamp { get; private set; }=-1;
        public Enemy CampAttacker { get; private set; }
        int aidRound, breakoutRound;
        public bool AllOutCharge => breakoutRound>0 && Round>breakoutRound && (Round-breakoutRound)%2==0;

        public string AidBlocked(int index)
        {
            if(!DefendingArmy || index<0 || index>=3 || State!=Phase.Command || Pending.HasValue || BetweenAttacks) return "无法驰援";
            if(Saved(index)) return "已接应"+CampNames[index];
            if(campHp[index]==0) return "该营已覆灭";
            if(aidRound==Round) return "每轮只能驰援一次";
            if(Stunned) return "眩晕中";
            return Grain<1 || Distance<2 ? "驰援需要 1 粮草和 2 距离" : null;
        }

        // A standing order beside the flags. It never displaces a card in a full hand.
        public bool Aid(int index)
        {
            if(AidBlocked(index)!=null) return false;
            history.Append(new RunAction('A',index,-1));
            grain--;
            LoseDistance(2);
            aidRound=Round;
            Rescued|=1<<index;
            SavedCount++;
            if(index==ThreatenedCamp) ThreatenedCamp=-1;
            if(Health==0) Finish(Phase.Overrun);
            else if(Cleared) Finish(Phase.Held);
            return true;
        }

        void PrepareTumu()
        {
            if(EmperorPresent) ChangeMorale(2);
            if(!DefendingArmy) return;
            if(Saved(0)) Guard+=3*Scale;
            if(Saved(1)) GainDistance(2);
            if(Saved(2)) foreach(var unit in Enemies) if(unit.Alive) ApplyHit(unit,3*Scale);
            if(ZhangPresent && !Cleared) ApplyHit(FrontTarget,4*Scale);
            CheckBreakout();
            ThreatenedCamp=-1;
            CampAttacker=null;
            for(int i=0;i<3;i++) {
                int target=(Round-1+i)%3;
                if(campHp[target]<=0 || Saved(target)) continue;
                ThreatenedCamp=target;
                break;
            }
            if(ThreatenedCamp<0) return;
            // Reserve the two wings for the imperial escort on capture rounds.
            for(int i=0;i<4;i++) {
                var unit=Enemies[(Round-1+i)%4];
                if(!unit.Alive || unit.Capturing) continue;
                CampAttacker=unit;
                break;
            }
        }

        void CheckBreakout()
        {
            if(!Both || breakoutRound!=0 || Center.Alive) return;
            breakoutRound=Round;
            WithdrawAlly(BattleAlly.Emperor);
            if(ZhangLife>0) TryDeployAlly(BattleAlly.ZhangFu);
            if(!Boss.Alive) return;
            Boss.Morale+=10;
            for(int i=1;i<=2;i++) {
                if(formation[i].Alive) continue;
                var wing=new Enemy((Slot)i,"瓦剌精骑",10,random);
                wing.EnterBattle(this);
                foreach(var buff in buffs) if(buff.Target==null) wing.Morale+=buff.Penalty;
                formation[i]=wing;
            }
        }

        void RaidCamp(int damage)
        {
            if(ZhangLife>0 && damage>=campHp[ThreatenedCamp]) {
                ZhangLife=Math.Max(0,ZhangLife-damage);
                if(ZhangLife==0) WithdrawAlly(BattleAlly.ZhangFu);
            }
            else campHp[ThreatenedCamp]=Math.Max(0,campHp[ThreatenedCamp]-damage);
        }
        public bool HuanSurvived => LiMu && (HuanLife>0 || (DefendingCamp && Round<6));
        public int HuanDamage => HuanLife==0 ? 0 : (HuanLife<=2*Scale ? 12 : HuanLife<=4*Scale ? 8 : 5)*Scale;
        public bool Rescuing { get; private set; }
        public bool WhistleUsed { get; private set; }
        public int RiderCapacity => FormationSize-Trenches-AllyCount;
        public int RiderFile(int index)
        {
            if((Wujiang || Yiling) && index>=0 && index<Riders.Count && Riders[index].RiverFile>=0)
                return Riders[index].RiverFile;
            // The renderer also asks for the two inactive files and intact trenches.
            if(!AllyPresent) return GuardingPass && index<2 ? 1-index : index;
            if(Trenches>=2) return index<2 ? 1-index : index;
            if(index==0) return (int)Slot.Center;
            if(RightAlly==BattleAlly.None && Trenches==0)
                return (int)(index==1 ? Slot.Right : Slot.Left);
            return index;
        }
        int FirstAmbush => DefendingCamp ? 7 : campaign.Order==YianOrder.Follow ? 2 : 3;
        public bool AmbushNow => HuanLife>0 && (Round-FirstAmbush)%3==0;
        public bool AmbushNext => HuanLife>0 && (Round+1-FirstAmbush)%3==0;
        public bool CanAmbush => Enemies[(int)Slot.Left].Alive || Enemies[(int)Slot.Right].Alive;
        public bool HuanActs => HuanLife>0 && ExtraTurns==0 && !BetweenAttacks && State==Phase.Command;
        bool afterHuan, whistleReported;
        public bool ZhangHe { get; }
        public bool JinGeneral { get; }
        public bool CutOff { get; }
        public bool HeldSummit => CutOff && State==Phase.Held && Boss.Alive;
        public int FuryStacks { get; private set; }
        public bool PrecisionReady { get; private set; }
        public bool MountedArcheryActive { get; private set; }
        public bool LongShot => Distance>2;
        public int CloseBowDamage => Campaign.HasCloseBow15(RulesVersion) ? CloseBowBase :
            Campaign.HasSkirmishBalance(RulesVersion) ? 2*Scale : Scale;
        public int BowDamage => LongShot ? 3*Scale : CloseBowDamage;
        public bool FlyingGeneralActive { get; private set; }
        public bool MasterArcherActive { get; private set; }
        public bool LightningRideActive { get; private set; }
        public bool UnerringActive { get; private set; }
        public bool EnteredRangeThisTurn { get; private set; }
        bool attackedThisTurn, killedThisTurn;
        public bool MovedBothWays => GainedDistance && LostDistance;
        public bool FlowActive { get; private set; }
        public bool PerfectAimActive { get; private set; }
        public bool MeteorActive { get; private set; }
        public int MeteorDrawsLeft { get; private set; }
        public bool KeepAttackDistance => FlyingGeneralActive && !attackedThisTurn;
        public bool InArrowRange => MasterArcherActive ? Distance>=2 && Distance<=6 : Distance>=3 && Distance<=5;
        public int ArrowRainBase => (InArrowRange ? 5 : 2)*Scale;
        public int SnipeBase => (InArrowRange ? 6 : 3)*Scale;
        public bool ChasingWind { get; private set; }
        public int WindDrawsLeft { get; private set; }
        public bool LostDistance { get; private set; }
        public bool BootsUsed { get; private set; }
        public bool FullDrawReady { get; private set; }
        public int AmbushDistance { get; private set; }
        public int RetreatGuardStacks { get; private set; }
        public int PursuitStacks { get; private set; }
        public bool FieryAssaultActive { get; private set; }
        public int FieryAssaultBonus { get; private set; }
        public bool Roaming { get; private set; }
        public int RoamDrawsLeft { get; private set; }
        public bool SwiftWindActive { get; private set; }
        public bool MomentumActive { get; private set; }
        public int MomentumBonus { get; private set; }
        public bool Stockpiling { get; private set; }
        public int ReserveGrain => Math.Min(3,Distance/2);
        int nextReserve;
        internal int ArrowsLeft { get; private set; }
        internal int RangeGuardBase => ScaledDistance(2);
        public int RangeGuardValue => GuardLocked ? 0 : Adjust(RangeGuardBase,Points(FormationBonus));
        public int BowPower { get; private set; }
        public int BowLimit => Adjust(10+ (Treasures.Contains(Treasure.DragonString)?5:0),extraBowLimit);
        public bool AtFullTension => BowPower>=BowLimit;
        internal bool VolleyPowerActive { get; private set; }
        int pendingVolleyPower;
        public bool StringWindActive { get; private set; }
        internal int StringWindGain { get; private set; }
        bool pendingStringWind;
        public bool SustainedDrawActive { get; private set; }
        public bool CarvedBowActive { get; private set; }
        public bool NockedArrowActive { get; private set; }
        public bool HalfDrawReady => NockedArrowActive && !attackedThisTurn;
        int ArcherGuardUnits(int resource) => RevisedCards ? Math.Max(2,resource) : resource;
        internal int PowerGuardBase => Points(ArcherGuardUnits(BowPower));
        public int PowerGuard => GuardLocked || (!RevisedCards && BowPower==0) ? 0 : GuardFor(ArcherGuardUnits(BowPower));
        internal int CoverShotBase => Points(ArcherGuardUnits(Distance));
        internal int CoverShotGuard => GuardLocked ? 0 : GuardFor(ArcherGuardUnits(Distance));
        public int NextStillDraw { get; private set; }
        public int QuietPower => attackedThisTurn ? 0 : breathBonus+5*stillStacks+(Treasures.Contains(Treasure.TigerBow)?2:0);
        public int SavedGrainPower => savedGrainStacks*3*Grain;
        int extraBowLimit, breathBonus, stillStacks, savedGrainStacks;
        bool gainedPower, firstArrow;
        // Only an expanded hand card requests the individual changes. Ordinary previews
        // and combat take the same path without creating a list or spending a trigger.
        internal sealed class HandValue
        {
            internal readonly string Stat;
            internal readonly int Basis;
            internal int Value { get; private set; }
            internal readonly List<(string source,int delta)> Changes=new List<(string,int)>();
            internal HandValue(string stat,int basis) { Stat=stat; Basis=Value=basis; }
            internal void Step(string source,int next)
            {
                if(next==Value) return;
                Changes.Add((source,next-Value));
                Value=next;
            }
            internal void Step(Card card,int next) => Step(Cards[(int)card].Name,next);
            internal void Step(Treasure item,int next) => Step(TreasureTitles[(int)item],next);
        }

        public int PowerAfterGain(int amount) => PowerAfterGain(amount,null);
        internal int PowerAfterGain(int amount,HandValue detail)
        {
            if(amount<=0) return BowPower;
            long gain=amount;
            if(!gainedPower && Treasures.Contains(Treasure.ThumbRing)) gain++;
            detail?.Step(Treasure.ThumbRing,(int)Math.Min(int.MaxValue,gain));
            if(CarvedBowActive) gain*=2;
            detail?.Step(Card.CarvedBow,(int)Math.Min(int.MaxValue,gain));
            int next=(int)Math.Min(BowLimit,BowPower+gain);
            detail?.Step("弓力上限",next-BowPower);
            return next;
        }

        void GainPower(int amount)
        {
            int next=PowerAfterGain(amount);
            if(next>BowPower) gainedPower=true;
            BowPower=next;
        }

        int SpendPower(bool all)
        {
            int spent=all || !HalfDrawReady ? BowPower : BowPower-BowPower/2;
            BowPower-=spent;
            // The first arrow pays, but the whole volley uses its original distance rules.
            if(StringWindActive && spent>=3) pendingStringWind=true;
            return spent;
        }

        void EagleDraw(int spent)
        {
            if(spent>=5 && Treasures.Contains(Treasure.EagleArrow)) Draw(2);
        }

        void EndBowTurn()
        {
            GainPower(SavedGrainPower);
            GainPower(QuietPower);
            if(!attackedThisTurn) NextStillDraw=2*stillStacks;
            breathBonus=stillStacks=savedGrainStacks=0;
        }

        internal static bool UsesPower(Card? card) => card==Card.SunShot || (IsBowAttack(card) && card!=Card.FeintShot);
        int PowerMultiplier(Card card) => card==Card.HeartShot ? 3 : card==Card.CloudPiercer || card==Card.SunShot ? 2 : 1;
        int PowerFury(Card card) => UsesPower(card) && AtFullTension && Treasures.Contains(Treasure.YangBow) ? 1 : 0;
        public bool PiercesGuard(Card card) => card==Card.HeartShot || (card==Card.ArmorPiercer && Distance>=6) ||
            (UsesPower(card) && AtFullTension);

        // The first hit alone takes the stored power. Previewing never consumes it.
        int ArrowPower(Card card)
        {
            int bonus=UsesPower(card) ? Points((int)Math.Min(int.MaxValue,(long)BowPower*PowerMultiplier(card))) : 0;
            return Adjust(BowBase(card),bonus);
        }
        public int ArrowDamage(Card card,Enemy target=null) =>
            Damage(ArrowPower(card),target,FuryStacks+PowerFury(card));

        internal Enemy SecondEagleTarget { get; private set; }
        void Shoot(Card card,Enemy target)
        {
            // Count only extra arrows actually fired, even if a volley ends early.
            if(VolleyPowerActive && !firstArrow && (card==Card.DoubleShot || card==Card.Barrage))
                pendingVolleyPower=Math.Min(3,pendingVolleyPower+1);
            bool release=firstArrow && UsesPower(card);
            int damage=firstArrow ? ArrowDamage(card,target) : Damage(BowBase(card),target);
            bool pierce=firstArrow && PiercesGuard(card);
            firstArrow=false;
            int spent=release ? SpendPower(card==Card.HeartShot) : 0;
            if(damage>0 && target.Alive && (card==Card.Barrage || BypassesProtection(card) || target!=Boss || !BossProtected)) {
                FuryStacks=0;
                var victim=Recipient(target);
                ApplyHit(target,damage,pierce);
                if(card==Card.OpportunityShot && !victim.Alive) BowPower=Adjust(BowPower,spent);
                if(card==Card.TwinEagles) {
                    SecondEagleTarget=RandomLivingEnemy(victim);
                    if(SecondEagleTarget!=null) ApplyHit(SecondEagleTarget,damage,pierce);
                }
            }
            EagleDraw(spent);
        }

        bool secondArrow;
        public int VolleyBase(Card card) => card==Card.SunShot ? Points(BowPower*PowerMultiplier(card)) : card==Card.HighVolley ? Points(Distance) : card==Card.Hunt ? 3*Scale : ArrowRainBase;
        public int SkirmishGuard => BaseTwoGuard;
        public int BowBase(Card card) => BowBase(card,true);
        internal int BowBase(Card card,bool enhanced)
        {
            switch(card) {
                case Card.HeartShot: return 0;
                case Card.OpportunityShot: case Card.CloudPiercer: case Card.TwinEagles: return 3*Scale;
                case Card.FeintShot: case Card.TrialShot: return 2*Scale;
                case Card.BowStrike: return enhanced ? BowDamage : CloseBowDamage;
                case Card.Snipe: return enhanced ? SnipeBase : 3*Scale;
                case Card.HalberdShot: return ScaledDistance(6);
                case Card.PartingShot: case Card.DoubleShot: case Card.RetreatingShot: return 2*Scale;
                case Card.Barrage: return 3*Scale;
                case Card.TurningShot: return (enhanced && LostDistance ? 5 : 2)*Scale;
                case Card.ArmorPiercer: return (enhanced && Distance>=6 ? 8 : 4)*Scale;
                case Card.LastShot: return 7*Scale;
                case Card.CloseShot: return (enhanced && BonusActive(card) ? 5 : 2)*Scale;
                case Card.LongShot: return ScaledDistance(2);
                default: throw new ArgumentOutOfRangeException(nameof(card));
            }
        }
        public string Objective => Yiling ? "击退陆逊或打出撤离牌" : RiverFight ? RiverObjective : FinalBoss ? "此敌不可击败，尽力造成伤害" : GuardingPass ? "守住六轮或击败崔乾祐" : Sortie ? "击败崔乾祐或鸣金归关" : DefendingCamp ? "守住八轮或击败李牧" : CutOff ? "守住八轮或击败张郃" : TutorialWolf ? "击败野狼" : Rebels && Leaderless ? "击败全部叛军" : Leaderless ? $"击败所有{Center.Name}" : $"击败{Boss.Name}";
        public string Report { get; private set; }
        public int LastRiderDamage { get; private set; }
        // One visual impact per target, even if several squads converge on it.
        internal struct RiderImpact { public int Lost, Blocked, Hits; }
        internal readonly RiderImpact[] RiderImpacts=new RiderImpact[4];
        public int Incoming {
            get {
                int total=0;
                foreach(var enemy in Enemies) if(!enemy.TargetsHuan && !enemy.TargetsXiang && !enemy.Diverted) total+=enemy.Damage;
                return total;
            }
        }
        // Attack order is independent of targeting indices and the intent RNG order.
        // Buffs resolve first. The second pass retains the usual left-to-right order.
        static readonly Slot[] AttackOrder={Slot.Boss,Slot.Left,Slot.Center,Slot.Right,
            Slot.Left,Slot.Center,Slot.Right,Slot.Boss};
        bool BuffsFirst => Campaign.HasBandits(RulesVersion);
        int actualIncoming;
        int attackCursor, strikesDone, blockedThisRound, absorbedThisRound, lostThisRound, rumorsThisRound;
        // Lethal damage can end the battle in the middle of a multi-hit action.
        // ResolveContact cannot advance a terminal fight, including during replay.
        internal bool BetweenAttacks => State==Phase.Command && (afterHuan || attackCursor>0);
        int NextAttackIndex {
            get {
                if(State!=Phase.Command || ExtraTurns>0 || Pending.HasValue) return -1;
                for(int i=attackCursor;i<AttackOrder.Length;i++) {
                    var unit=Enemies[(int)AttackOrder[i]];
                    if(i<Enemies.Count ? BuffsFirst && unit.Buffing : unit.Attacking || unit.Summoning || unit.Preparing || unit.Supporting || unit.SpreadingRumor) return i;
                }
                return -1;
            }
        }
        internal Enemy NextAttacker {
            get {
                int i=NextAttackIndex;
                return i<0 ? null : Enemies[(int)AttackOrder[i]];
            }
        }
        public bool EnemyActs => NextAttacker!=null;
        int morale;
        public int NextMoraleBonus { get; private set; }
        public int Morale {
            get {
                int total=morale;
                if(DefendingCamp && Sc84Balance && Round<=2) total--;
                total+=(StandFirmActive && Health<=HealthLimit*3/4 ? 1 : 0);
                foreach(var card in Hand) if(card==Card.Wound || card==Card.Straggler) total--;
                return total;
            }
        }
        int formationBonus,turnFormation;
        int FormationBonusAt(int health) => formationBonus+turnFormation+(StandFirmActive && health<=HealthLimit/2 ? 1 : 0);
        public int FormationBonus => FormationBonusAt(Health);
        public int NextGrainPenalty { get; private set; }
        public bool RetainHand { get; private set; }
        public bool BypassCenter { get; private set; }
        public bool BossProtected => Center.Alive && !BypassCenter;
        public string KitResult { get; private set; }

        struct Buff { public int Ally, Penalty, Turns; public Enemy Target; }
        readonly List<Buff> buffs = new List<Buff>();

        public Battle(int seed,string version=Version)
            : this(seed,version,new RunRandom(seed),new System.Text.StringBuilder(),Room.Boss,3) {}

        internal Battle(int seed,string version,RunRandom random,System.Text.StringBuilder history,Room room,int act,Campaign campaign=null)
        {
            RulesVersion=version;
            Scale=ExpandedStats(version) ? Unit : 1;
            Health=HealthLimit=campaign?.HealthLimit ?? PlayerLimit(version);
            Seed=seed;
            this.random=random;
            this.history=history;
            bool small=room==Room.Skirmish, elite=room==Room.Elite;
            int center=small?0:elite?3:6, flank=small?0:elite?2:4;
            secondActElite=Sc84Balance && elite && act==2;
            thirdActBoss=Sc84Balance && room==Room.Boss && act==3;
            bool fortified=room==Room.Boss && campaign?.FortifiedBoss==true;
            int leader=small?4+2*act:elite?10+2*act:fortified && Sc84Balance?32:BossUnits;
            string name=small?"斥候":elite?"先锋":campaign?.BossName ?? "张郃";
            this.campaign=campaign;
            FinalBoss=campaign?.FinalStarted==true;
            battleRoom=room;
            scaledAct=!FinalBoss && Campaign.HasEncounterScaling(version) ? act : 0;
            Yiling=room==Room.Boss && campaign?.Yiling==true && !FinalBoss;
            if(Yiling) {
                TryDeployAlly(BattleAlly.ZhaoYun);
                TryDeployAlly(BattleAlly.LiuBei);
            }
            Yongwang=room==Room.Boss && campaign?.Yongwang==true && !FinalBoss;
            if(Yongwang) TryDeployAlly(BattleAlly.LiBai);
            Wujiang=room==Room.Boss && campaign?.Wujiang==true && !FinalBoss;
            if(Wujiang && campaign.RiverOrder==WujiangOrder.Challenge) DeployXiang();
            Bitiguan=room==Room.Boss && campaign?.Bitiguan==true;
            if(LegacyBiti) Distance=campaign.Advance==BitiOrder.Cavalry ? 3 : CannonOrder ? 0 : 1;
            Tongguan=room==Room.Boss && campaign?.Tongguan==true;
            if(GuardingPass) Trenches=3;
            Tumu=room==Room.Boss && campaign?.Tumu==true;
            if(Tumu) {
                leader=65;
                center=15;
                flank=10;
                if(campaign.RescueOrder!=TumuOrder.Army) EmperorLife=8*Scale;
                if(DefendingArmy) {
                    ZhangLife=12*Scale;
                    for(int i=0;i<3;i++) campHp[i]=10*Scale;
                }
            }
            if(EmperorLife>0) TryDeployAlly(BattleAlly.Emperor);
            if(ZhangLife>0 && !Both) TryDeployAlly(BattleAlly.ZhangFu);
            Mobei=room==Room.Boss && campaign?.Mobei==true;
            if(Mobei) {
                leader=80;
                center=15;
                flank=10;
            }
            LiMu=room==Room.Boss && campaign?.Yian==true;
            if(LiMu) {
                flank=8;
                center=4;
                if(DefendingCamp) {
                    if(!Sc84Balance) ChangeMorale(-3);
                }
                else if(campaign.Order==YianOrder.Unite) {
                    HuanLife=6*Scale;
                    Riders.Add(new Rider { Life=Scale });
                    Riders.Add(new Rider { Life=Scale });
                } else {
                    HuanLife=4*Scale;
                    Status.Expose(2);
                }
            }
            if(HuanLife>0) TryDeployAlly(BattleAlly.Huan);
            ZhangHe=room==Room.Boss && campaign?.Jieting==true;
            JinGeneral=room==Room.Boss && campaign?.NorthernExpedition==true;
            CutOff=ZhangHe && campaign.Summit==true;
            if(CutOff) ChangeMorale(-5);
            if(campaign!=null) {
                if(Campaign.HasCampChoices(version)) Health=campaign.Health;
                EscortingLetter=campaign.CarryLetter;
                FerryTurns=campaign.FerryArmor?2:0;
                baidiTurns=campaign.BaidiBattles>0?2:0;
                int proclamation=campaign.ProclaimedVictory && room==Room.Boss ? 3 : 0;
                ChangeMorale(campaign.AttackBonus+campaign.PermanentMorale+campaign.NextMorale+(campaign.VillageBattles>0?1:0)+proclamation);
                ScoutPenalty=campaign.ScoutPenaltyBattles>0;
                ChangeFormationBonus(campaign.GuardBonus+campaign.PermanentFormation-(ScoutPenalty?1:0));
                foreach(var item in campaign.Equipment) Acquire(item);
                whistleLocked=campaign.ravenGuard;
                if(Treasures.Contains(Treasure.ForcedMarch)) Health=Math.Max(1,Health-5);
                if(Treasures.Contains(Treasure.LoneMarch)) turnFormation-=2;
                Bag.InsertRange(0,campaign.Supplies);
            }
            if(LegacyLoot) Bag.Add(Kit.BrickForJade);
            var cards=campaign?.Deck ?? StarterDeck(version);
            // Only the tutorial and pre-SC57 recordings reserve cards before shuffling.
            if((Campaign.HasRandomOpening(version) || RandomSingleOpening(version)) && campaign?.TutorialOpening!=true) {
                Deck.AddRange(cards);
                if(campaign!=null && (campaign.InnateCount>0 || campaign.HasRetained || campaign.HasOpeningOrders)) {
                    marks=new List<CardMark>();
                    for(int i=0;i<cards.Count;i++) {
                        bool innate=campaign.IsInnate(i), retained=campaign.IsRetained(i);
                        bool temp=campaign.HasOpeningOrders && campaign.ActiveOrder(i);
                        if(innate || temp || retained) marks.Add(new CardMark { Pile=Deck, Slot=i, OriginalSlot=i, Innate=innate || temp, TempInnate=temp, Retained=retained });
                    }
                }
                if(LiMu) Deck.Add(Card.Rescue);
                if(Yongwang) for(int i=0;i<FerryCount;i++) Deck.Add(Card.Ferry);
                Shuffle();
            } else PrepareFixedOpening(cards);
            // SC11 had only wolves (0) and troops (1). SC12 adds bandits (2).
            TutorialWolf=small && campaign?.TutorialOpening==true && Campaign.HasTutorialWolf(version);
            int group=1, poolCount=0;
            if((small || elite) && campaign?.ChapterEncounters==true) {
                int roll=TutorialWolf ? 0 : campaign.CurrentRescue!=YilingTeam.None ? campaign.RescueRoll : random.Next(100);
                Special=campaign.PickEncounter(small,roll,TutorialWolf);
                lateSkirmish=scaledAct==1 && small && campaign.SkirmishesThisAct>=4;
                // Preserve common group IDs (0,2,3,4,5). Slot 1 is now chapter-specific.
                int previous=campaign.PreviousGroup(small);
                if(Campaign.HasRebels(version) && Special==Encounter.None && !TutorialWolf && campaign.CurrentRescue==YilingTeam.None) {
                    int node=unchecked(seed*397+act*1000+campaign.Row*4+campaign.Column(campaign.Row));
                    RebelLeader=SkirmishPools.PickRebel(act,campaign.Row,campaign.SkirmishesThisAct,small,previous,new RunRandom(node).Next(100));
                }
                // ID 6 is outside the historical uniform pool.
                if(previous==SkirmishPools.RebelGroup) previous=-1;
                if(campaign.FirstMarchWolves) { group=0; poolCount=3; }
                else if(Rebels) group=SkirmishPools.RebelGroup;
                else if(TutorialWolf) group=0;
                else if(small && campaign.CurrentSkirmishTier!=SkirmishTier.None) {
                    var tier=campaign.CurrentSkirmishTier;
                    easyChapterFight=Campaign.HasChapterTiers(version) && tier==SkirmishTier.Easy;
                    if(Special==Encounter.None)
                        (group,poolCount)=SkirmishPools.Draw(tier,random,previous,lateSkirmish);
                    else if(Special==Encounter.ZhaoCharge)
                        poolCount=tier==SkirmishTier.Advanced ? 3 : 2;
                    else if(Special==Encounter.ZhaoScout && Campaign.HasChapterTiers(version) && tier!=SkirmishTier.Standard)
                        poolCount=tier==SkirmishTier.Advanced ? 3 : 2;
                } else if(Special==Encounter.None) {
                    group=SkirmishPools.Uniform(small,random,previous);
                }
                campaign.RecordGroup(small,Special==Encounter.None ? group : -1);
                ZhaoScouts=Special==Encounter.ZhaoScout;
                ZhaoVanguard=Special==Encounter.ZhaoCharge;
            } else if(TutorialWolf) group=0;
            else if(small || elite) {
                if(elite && Campaign.HasTiger(version)) group=random.Next(5);
                else if(elite && Campaign.HasBear(version)) group=random.Next(4);
                else if(small && Campaign.HasRouted(version)) group=random.Next(6);
                else if(small && Campaign.HasMarauders(version)) group=random.Next(5);
                else if(small && version=="SC14") group=random.Next(4);
                else if(Campaign.HasBandits(version)) group=random.Next(3);
                else if(version=="SC11") group=random.Next(2);
            }
            // In Changping the generic troop slot fields Zhao cavalry.
            if(small && campaign?.Changping==true && !campaign.ChapterEncounters && Campaign.HasZhao(version)) {
                ZhaoScouts=campaign.ScoutRoom(campaign.Row,campaign.Column(campaign.Row));
                ZhaoVanguard=!ZhaoScouts && group==1;
                if(ZhaoScouts) group=1;
            }
            Bandits=group==2;
            Marauders=small && group==4;
            if(Marauders) MarauderReserves=Campaign.HasSkirmishBalance(version) ? 3 : -1;
            Routed=small && group==5;
            if(FinalBoss) {
                formation=new[] { new Enemy(Slot.Center,0),new Enemy(Slot.Left,0),new Enemy(Slot.Right,0),
                    new Enemy(Slot.Boss,"？",1) };
            } else if(RiverFight) formation=RiverFormation(act);
            else if(ScriptedEncounter) formation=EncounterFormation(small,leader,act);
            else if(Rebels) {
                // Left acts before center. A drummer never buffs the advertised hit.
                formation=new[] {
                    small ? new Enemy(RebelLeader,Slot.Center,this) : new Enemy(Slot.Center,0),
                    small ? new Enemy(Rebel.Blade,Slot.Left,this) : new Enemy(Slot.Left,0),
                    new Enemy(Slot.Right,0),
                    small ? new Enemy(Slot.Boss,0) : new Enemy(RebelLeader,Slot.Boss,this)
                };
            } else if(Marauders) {
                formation=new[] {
                    new Enemy(Slot.Center,MarauderHealth,this),
                    new Enemy(Slot.Left,MarauderHealth,this),
                    new Enemy(Slot.Right,MarauderHealth,this),
                    new Enemy(Slot.Boss,0)
                };
            } else if(elite && (group==3 || group==4)) {
                formation=new[] {
                    new Enemy(Slot.Center,0),
                    new Enemy(Slot.Left,0),
                    new Enemy(Slot.Right,0),
                    group==3 ? new Enemy(Beast.Bear,leader+4) : new Enemy(Beast.Tiger,leader+2)
                };
            } else if(group==3) {
                formation=new[] {
                    new Enemy(4,thief:false),
                    new Enemy(Slot.Left,0),
                    new Enemy(Slot.Right,0),
                    new Enemy(leader,thief:true)
                };
            } else if(group==0 || Bandits || ZhaoTroops || Routed) {
                wolfHealth=group==0 ? 2+act : 0;
                int hp=ZhaoVanguard || Routed ? 3 : group==0 ? wolfHealth : 2;
                int count=TutorialWolf ? 1 : poolCount>0 ? poolCount : (small && !Routed?2:1)+random.Next(2);
                if(ZhaoScouts) ScoutTeams=count;
                bool left=count==3 || (count==2 && random.Next(2)==0);
                bool right=count==3 || (count==2 && !left);
                Battle gang=group==0 ? null : this;
                formation=new[] {
                    new Enemy(Slot.Center,hp,gang,TutorialWolf),
                    new Enemy(Slot.Left,left?hp:0,gang),
                    new Enemy(Slot.Right,right?hp:0,gang),
                    new Enemy(Slot.Boss,elite?leader:0,gang)
                };
            } else if(Bitiguan) {
                formation=new[] {
                    new Enemy(Slot.Center,"金甲武士",CannonOrder?15:12),
                    new Enemy(Slot.Left,"左铁炮",6),
                    new Enemy(Slot.Right,"右铁炮",9),
                    new Enemy(Slot.Boss,name,24)
                };
            } else if(Tongguan) {
                formation=new[] {
                    new Enemy(Slot.Center,Sortie?"诱兵":"步卒",Sortie?3:6),
                    new Enemy(Slot.Left,Sortie?"山伏":"轻骑",Sortie?8:5),
                    new Enemy(Slot.Right,Sortie?"同罗骑":"轻骑",Sortie?8:5),
                    new Enemy(Slot.Boss,name,Sortie?48:40)
                };
            } else {
                formation=new[] {
                    new Enemy(Slot.Center,Tumu?"怯薛亲卫":Mobei?"王庭亲卫":"中军",center,random),
                    new Enemy(Slot.Left,Tumu?"瓦剌精骑":Mobei?"匈奴游骑":LiMu?"赵国边骑":ZhangHe?"虎豹骑":"左军",flank,random),
                    new Enemy(Slot.Right,Tumu?"瓦剌精骑":Mobei?"匈奴弓骑":LiMu?"赵国边骑":ZhangHe?"虎豹骑":"右军",flank,random),
                    new Enemy(Slot.Boss,name,leader,random,fortified)
                };
            }
            foreach(var unit in formation) unit.EnterBattle(this);
            Enemies=Array.AsReadOnly(formation);
            if(StaggeredCharges) {
                int firstCharge=3;
                foreach(var unit in Enemies) if(unit.Alive) unit.ChargeRound=firstCharge++;
            }
            if(NewOrders && !ScriptedEncounter && (small || elite)) AssignOrders(group,small);
            string detail=Routed ? RumorRule : ZhaoScouts ? ScoutRule : ZhaoVanguard ? VanguardRule : Boss.IsTiger ? "扑咬击伤我方主将会将两张受伤随机插入抽牌堆。" :
                Boss.IsBear ? "熊掌击伤我方主将后，下回合无法出牌，仍可使用锦囊。" :
                Marauders ? (MarauderReserves<0 ? "不足三人时，流寇会召唤同伴。新援本轮待命。" :
                    $"流寇不足三人时召唤同伴，本场战斗共 {MarauderReserves} 名援军。新援本轮待命。") :
                ThiefEncounter ? "先破路障。飞贼击伤我方主将会偷牌，得手后停手三轮再逃走。" : Bandits ? (small ? "每名山贼连砍两刀。" : "头领先鼓舞全体，每刀都受士气加成。") :
                Boss.Summoning ? "狼王首轮召唤一只小狼。" : campaign==null ? "魏军已至山口。" : "";
            if(NewOrders && Bandits) detail="山贼会双刀或招架，招架时受击可反击两次。";
            if(ScriptedEncounter) detail=EncounterRule;
            if(Rebels) detail=RebelRule;
            Report=FinalBoss ? Objective : detail+Objective+"即可获胜。";
            Begin();
        }

        void PrepareFixedOpening(IReadOnlyList<Card> cards)
        {
            var opening=new List<Card>(HandSize+2);
            int attacksLeft=LegacyInfantryOpening ? 3 : 2, guardsLeft=LegacyInfantryOpening || Shield ? 2 : 1;
            if(campaign?.HasUnyielding==true) guardsLeft=1;
            foreach(Card card in cards) {
                if(Shield && card==Card.Unyielding && !opening.Contains(card)) {
                    opening.Insert(0,card);
                    continue;
                }
                bool reserve=Archer ?
                    (card==Card.BowStrike ? attacksLeft-- > 0 : IsArcherStarter(card) && !opening.Contains(card)) :
                    Shield ?
                    (card==Card.ShieldGuard ? guardsLeft-- > 0 : IsShieldStarter(card) && !opening.Contains(card)) :
                    Infantry ?
                    (card==Card.SwordStrike && attacksLeft-- > 0) || (card==Card.SwordGuard && guardsLeft-- > 0) ||
                    ((card==Card.InsightStrike || card==Card.Fervor) && !opening.Contains(card)) :
                    IsStarter(card) && !opening.Contains(card);
                if(!reserve) Deck.Add(card);
                else opening.Add(card);
            }
            if(LiMu) Deck.Add(Card.Rescue);
            Shuffle();
            for(int i=opening.Count-1;i>=0;i--) Deck.Add(opening[i]);
        }

        internal static List<Card> StarterDeck(string version=Version,StarterSet starters=StarterSet.Cavalry)
        {
            if(Campaign.IsArcher(starters)) return new List<Card> {
                Card.BowStrike, Card.BowGuard, Card.BowStrike, Card.Conceal, Card.Precision,
                Card.BowStrike, Card.BowGuard, Card.BowStrike, Card.BowStrike
            };
            if(Campaign.IsShield(starters)) return new List<Card> {
                Card.ShieldStrike, Card.ShieldGuard, Card.ShieldGuard, Card.ShieldWall, Card.ShieldSummon,
                Card.ShieldStrike, Card.ShieldGuard, Card.ShieldStrike, Card.ShieldGuard, Card.ShieldGuard
            };
            if(starters!=StarterSet.Cavalry && starters!=StarterSet.LegacyCavalry) {
                int basicCount=starters>=StarterSet.InfantryTwelve ? 10 : 13;
                var swords=new List<Card>(basicCount+2);
                for(int i=0;i<basicCount;i++) swords.Add(i%2==0 ? Card.SwordStrike : Card.SwordGuard);
                if(starters>=StarterSet.InfantryInsight) swords.Add(Card.InsightStrike);
                if(starters>=StarterSet.InfantryFervor) swords.Add(Card.Fervor);
                return swords;
            }
            // Keep the first copy of each tactic in opening-hand order.
            var cards=new List<Card> {
                Card.Strike, Card.Guard, Card.Cavalry, Card.Retreat, Card.Charge,
                Card.Strike, Card.Guard, Card.Cavalry, Card.Retreat
            };
            if(ModernSingle(version) || version=="SC50S" || version=="SC45S" || Campaign.HasExpandedDeck(version))
                cards.AddRange(new[]{Card.Strike, Card.Guard, Card.Strike, Card.Guard});
            else cards.Add(Card.Charge);
            return cards;
        }

        void Shuffle() => ShuffleDeck(random,Deck.Count,this);

        // The map runs the same draws on a copied stream without moving any cards.
        internal static void ShuffleDeck(RunRandom stream,int count,Battle target=null)
        {
            for(int i=count-1;i>0;i--) {
                int j=stream.Next(i+1);
                target?.SwapDraw(i,j);
            }
        }

        void Refill()
        {
            if(Deck.Count!=0 || Discard.Count==0) return;
            HandMoved?.Invoke(HandMove.Shuffle,-1,default);
            if(marks!=null) foreach(var mark in marks)
                if(mark.Pile==Discard) mark.Pile=Deck;
            Deck.AddRange(Discard);
            Discard.Clear();
            lastAttackIndex=-1;
            Shuffle();
        }

        bool TakeTop(List<Card> to,out Card card)
        {
            Refill();
            if(Deck.Count==0) { card=default; return false; }
            card=Deck[Deck.Count-1];
            MoveMark(Deck,Deck.Count-1,to);
            Deck.RemoveAt(Deck.Count-1);
            // Account for the last card against the old deck before the automatic refill.
            if(to==Hand) HandMoved?.Invoke(HandMove.Draw,Hand.Count,card);
            Refill();
            return true;
        }

        // The view attaches after construction. Keep only the original deal's slot mask.
        internal int OpeningDrawSlots { get; private set; }
        internal enum HandMove { Draw, Retrieve, Remove, Discard, PlayedDiscard, Shuffle }
        internal event Action<HandMove,int,Card> HandMoved;

        void TakeIntoHand(Card card,List<Card> source)
        {
            Hand.Add(card);
            HandMoved?.Invoke(source==Discard ? HandMove.Retrieve : HandMove.Draw,Hand.Count-1,card);
        }

        public void Draw(int count)
        {
            while(count-->0 && Health>0 && Hand.Count<HandLimit && TakeTop(Hand,out Card card)) {
                Hand.Add(card);
                if(card==Card.Nightmare) LoseLife(3,Cards[(int)card].Name);
            }
        }

        // Commit removes the played card, then DeliverOrders fills reserved slots before the effect.
        int FreeSlotsAfterPlay => Math.Max(0,HandLimit-Hand.Count+1-
            (reliefCard.HasValue?1:0)-(changeWaiting && OpeningTurn?1:0));

        internal int PreviewDrawCount(int requested) =>
            Math.Min(requested,Math.Min(FreeSlotsAfterPlay,Deck.Count+Discard.Count));

        internal int PreviewFetchCount(Card card)
        {
            int limit=Math.Min(2,FreeSlotsAfterPlay);
            if(limit==0) return 0;
            int count=0;
            foreach(var move in card==Card.Restock ? Discard : Deck) {
                if(card==Card.SwordCall ? !IsSwordAttack(move) : !IsAttack(move)) continue;
                if(++count==limit) break;
            }
            return count;
        }

        void FetchAttacks(List<Card> source,bool combosOnly=false)
        {
            for(int pick=0;pick<2 && Hand.Count<HandLimit;pick++) {
                int remaining=0;
                foreach(var move in source) if(combosOnly ? IsSwordAttack(move) : IsAttack(move)) remaining++;
                if(remaining==0) break;
                int chosen=random.Next(remaining);
                for(int i=0;i<source.Count;i++) if((combosOnly ? IsSwordAttack(source[i]) : IsAttack(source[i])) && chosen--==0) {
                    if(source==Discard) Retrieve(i);
                    else { MoveMark(source,i,Hand); TakeIntoHand(source[i],source); source.RemoveAt(i); }
                    break;
                }
            }
        }

        List<Card> ScoutCards()
        {
            var cards=new List<Card>(3);
            while(cards.Count<3 && TakeTop(cards,out Card card)) cards.Add(card);
            return cards;
        }

        void TakeQuickStep() { GainDistance(2); Draw(1); }

        internal static bool RequiresChoice(Card card) => card==Card.ChangeOrder || card==Card.FocusSword || card==Card.LightPack || card==Card.QuickStep ||
            card==Card.ScoutPath || card==Card.HoldFire || card==Card.FreeStep;

        // Only simulate draws and movement. Do not advance the campaign RNG while
        // showing choices or validating a replay, even if a shuffle is needed.
        internal List<Card> ChoiceCards(int index)
        {
            var cards=new List<Card>(Hand);
            Card card=cards[index];
            cards.RemoveAt(index);
            if(card!=Card.ScoutPath && card!=Card.QuickStep) return cards;
            var preview=(Battle)MemberwiseClone();
            preview.previewDraw=true;
            preview.HandMoved=null;
            preview.marks=null; // Never move real markers in a simulated draw.
            preview.random=random.Copy();
            preview.Hand=cards;
            preview.Deck=new List<Card>(Deck);
            preview.Discard=new List<Card>(Discard);
            if(card==Card.ScoutPath) return preview.ScoutCards();
            preview.TakeQuickStep();
            return cards;
        }

        internal static int SelectionCount(int mask)
        {
            int count=0;
            while(mask>0) { count++; mask&=mask-1; }
            return count;
        }

        internal int RequiredPicks(Card card,int available) => card==Card.HoldFire ? -1 :
            card==Card.ScoutPath ? Math.Min(2,Math.Min(available,HandLimit-Hand.Count+1)) : 1;

        internal static bool CanExchange(Card c) => !IsExit(c) && c!=Card.Ferry && c!=Card.Rescue &&
            c!=Card.BridgeThree && c!=Card.BridgeTwo && c!=Card.BridgeOne && c!=Card.Recall && c!=Card.ChangeOrder;
        Card? reliefCard;
        bool changeWaiting;
        void DeliverOrders()
        {
            if(reliefCard.HasValue && Hand.Count<HandLimit) {
                Hand.Add(reliefCard.Value);
                reliefCard=null;
            }
            if(changeWaiting && OpeningTurn && Hand.Count<HandLimit) {
                Hand.Add(Card.ChangeOrder);
                changeWaiting=false;
            }
        }
        void ExchangeOrder()
        {
            int slot=0;
            while((pendingPick>>slot)>1) slot++;
            Card card=Hand[slot];
            var mark=MarkAt(Hand,slot);
            RemoveHand(slot);
            InsertDraw(0,card);
            if(mark!=null) { mark.Pile=Deck; mark.Slot=0; }
            Draw(1);
        }
        bool ValidChoice(int index,int pick)
        {
            Card card=Hand[index];
            if(card==Card.Lamplight) return pick>=0 && pick<Discard.Count;
            if(card==Card.ChangeOrder) {
                if(pick<=0 || SelectionCount(pick)!=1) return false;
                int slot=0;
                while((pick>>slot)>1) slot++;
                if(slot>=Hand.Count-1 || !CanExchange(Hand[slot>=index ? slot+1 : slot])) return false;
            }
            if(!RequiresChoice(card)) return pick==-1;
            if(pick<0) return false;
            if(card==Card.FreeStep) return pick<=1; // 0 retreat, 1 advance
            int available=ChoiceCards(index).Count;
            int required=RequiredPicks(card,available);
            return (pick>>available)==0 && (required<0 || SelectionCount(pick)==required);
        }

        int DiscardChosen(int mask)
        {
            int count=0;
            for(int i=0;mask>0;mask>>=1) {
                if((mask&1)==0) i++;
                else { DiscardAt(i); count++; }
            }
            return count;
        }

        public void DiscardAt(int index)
        {
            Card card=Hand[index];
            if(IsYilingCard(card)) { RemoveHand(index); return; }
            RemoveHand(index,Discard);
            Discard.Add(card);
        }

        Tactic PlayRules(Card card) => card==Card.Straggler ? CardInfo(card,RulesVersion) : Cards[(int)card];

        // SC1 replays, including manual takeover, keep their original grain costs.
        public int Cost(Card card) =>
            (BloodFree || TokenFree || FifthCardFree || (card==Card.ChargeRecruit && ChargeKillThisTurn) ||
             (card==Card.SwordWave && SwordWaveFree)) &&
            !PlayRules(card).Unplayable ? 0 : Math.Max(0,BaseCost(card)-(SwordUnityActive && !attackedThisTurn && IsAttack(card) ? 1 : 0));
        public int BaseCost(Card card) => RulesVersion=="SC1" && card==Card.Cavalry ? 2 : PlayRules(card).Cost;
        public int DistanceCost(Card card) => card==Card.Sling ? 1 : card==Card.RideShoot ? Math.Max(1,Math.Min(3,Distance)) : card==Card.LongShot ? 3 :
            card==Card.Lure || card==Card.FullDraw || card==Card.Restock || card==Card.TravelLight ? 2 :
            card==Card.ReinIn ? (Distance>=2 ? 2 : 1) : card==Card.SpurOn || card==Card.BreakWind || card==Card.PullString || card==Card.Barrage ? 1 : 0;
        public int ReinGuard => GuardLocked ? 0 : GuardFor(3*DistanceCost(Card.ReinIn));

        public string Blocked(int index)
        {
            if(State!=Phase.Command || BetweenAttacks || Pending.HasValue || index<0 || index>=Hand.Count) return "当前无法出牌";
            if(Stunned) return StunNotice;
            if(IsExit(Hand[index]) && (!Yiling || !RoadOpen || Hand[index]!=ExitCard)) return "退路未通";
            if(Hand[index]==Card.Ferry && (!Yongwang || Boats>=FerryCount)) return "已无渡船";
            if(Hand[index]==Card.ChangeOrder && (!OpeningTurn || Deck.Count==0 || !Hand.Exists(CanExchange))) return "没有可换的手牌或抽牌堆已空";
            if(NoRecruit) {
                switch(Hand[index]) {
                    case Card.ChargeRecruit: if(ChargedThisTurn) break; goto case Card.Cavalry;
                    case Card.IronTorrent: if(!Lone) break; goto case Card.Cavalry;
                    case Card.Cavalry: case Card.ShieldSummon: case Card.ShieldReinforcements: case Card.BloodRecruit:
                    case Card.Enlist: case Card.RaidSquad: return "孤军深入 · 无法召唤普通部队";
                }
            }
            if(Hand[index]==Card.SunShot && !AtFullTension) return "需要满弦";
            if(PlayRules(Hand[index]).Unplayable) return Hand[index]==Card.Nightmare ?
                "梦魇无法打出 · 抽到时生命 −3" : Cards[(int)Hand[index]].Name+"无法打出 · 在手时我方全体士气 −1";
            if((Hand[index]==Card.Cavalry || Hand[index]==Card.ShieldSummon || Hand[index]==Card.ShieldReinforcements || Hand[index]==Card.BloodRecruit) && RiderCapacity==0) return "三险占位，暂无空位";
            if(IsCavalrySchool(Hand[index])) {
                var reason=CavalryBlock(Hand[index]);
                if(reason!=null) return reason;
            }
            int cost=LifeCost(Hand[index]);
            if(cost>0 && Health<=cost && !UnyieldingReady) return "生命不足 · 需先打出不屈";
            if(Hand[index]==Card.Unyielding && (UnyieldingReady || Revived || FinalSaveUsed || FinalBoss && Round>=9)) return "不屈每战只能生效一次";
            if(Hand[index]==Card.StandFirm && StandFirmActive) return "死战不退已生效";
            if(Hand[index]==Card.DefyDeath && MissingLife==0) return "自身生命已满";
            if(Hand[index]==Card.FlowingSword && CombosThisTurn<2) return "本回合需先打出两张连击牌";
            if(Hand[index]==Card.BrushOff && !killedThisTurn) return "本回合尚未击杀敌人";
            if(Hand[index]==Card.SwallowReturn && !CanReturnAttack) return "上一张攻击牌不在弃牌堆中";
            if(Hand[index]==Card.SwordStorm && DiscardAttacks==0) return "弃牌堆中没有攻击牌";
            if(Hand[index]==Card.Shift && Guard<2*Scale) return $"需要至少 {2*Scale} 点防御";
            if((Hand[index]==Card.DodgeIntent && DodgeIntentActive) ||
               (Hand[index]==Card.VolleyPower && VolleyPowerActive) ||
               (Hand[index]==Card.HoldGround && HoldGroundActive) ||
               (Hand[index]==Card.StringWind && StringWindActive) ||
               (Hand[index]==Card.SwordTraining && SwordTrainingActive) ||
               (Hand[index]==Card.SwordChime && SwordChimeActive) || (Hand[index]==Card.TenBlades && TenBladesActive) ||
               (Hand[index]==Card.Wandering && WanderingActive) || (Hand[index]==Card.SwordControl && SwordControlActive) ||
               (Hand[index]==Card.SwordUnity && SwordUnityActive)) return "本场战斗已生效";
            if((Hand[index]==Card.LightPack || Hand[index]==Card.FocusSword) && Hand.Count<2) return "没有其他手牌可弃";
            if((Hand[index]==Card.ScoutPath || (Hand[index]==Card.QuickStep && Hand.Count<2)) &&
                Deck.Count+Discard.Count==0) return "没有可抽取的牌";
            if((Hand[index]==Card.LastShot || Hand[index]==Card.Hare) && Distance!=0) return "仅距离为 0 时可用";
            if(Hand[index]==Card.Redirect && RedirectActive) return "借力打力本回合已生效";
            if(Hand[index]==Card.Intimidate && IntimidateActive) return "震慑本回合已生效";
            if(Hand[index]==Card.ShedArmor && Guard<3*Scale) return $"需要至少 {3*Scale} 点防御";
            if((Hand[index]==Card.HiddenBlade || Hand[index]==Card.BreakRanks) && Guard<2*Scale) return $"需要至少 {2*Scale} 点防御";
            if((Hand[index]==Card.ShieldBash || Hand[index]==Card.GuardAssault) && Guard==0) return "需要至少 1 点防御";
            if((Hand[index]==Card.SideBySide || Hand[index]==Card.ShieldAdvance || Hand[index]==Card.ShieldCrash) && ShieldCount==0) return "需要至少一队盾兵";
            if(Hand[index]==Card.Replenish && !CanReplenishBySummoning && ReplenishLife==0)
                return ShieldCount==0 ? "三险占位，暂无空位" : "盾兵生命已满";
            if(Hand[index]==Card.Rescue && (!AmbushNow || !CanAmbush || Rescuing)) return "仅在围杀桓齮时可用";
            if(Hand[index]==Card.Lamplight && Discard.Count==0) return "弃牌堆已空";
            if(Hand[index]==Card.Plunder) return PlunderBlock;
            if(Hand[index]==Card.Forage) return ForageBlock;
            if(Distance<DistanceCost(Hand[index])) return $"距离不足 · 需要 {DistanceCost(Hand[index])} 点";
            return Grain<CostAt(index) ? "粮草不足" : null;
        }

        public bool CanTarget(Card card,Enemy target)
        {
            if(!NeedsTarget(card,RulesVersion)) return target==null;
            if(target==null || !target.Alive || Enemies[(int)target.Slot]!=target) return false;
            return BypassesProtection(card) || !IsAttack(card) || target!=Boss || !BossProtected;
        }

        int pendingPick=-1;
        public bool Commit(int index,Enemy target=null,int discardIndex=-1)
        {
            if(Blocked(index)!=null || !CanTarget(Hand[index],target)) return false;
            if(!ValidChoice(index,discardIndex)) return false;
            pendingPick=discardIndex;
            history.Append(discardIndex>=0 ? new RunAction(Hand[index]==Card.Lamplight?'L':'V',index,discardIndex) :
                new RunAction('P',index,target==null?-1:(int)target.Slot));
            Pending=Hand[index];
            firstArrow=true;
            StringWindGain=0;
            SecondEagleTarget=null;
            PendingTarget=target;
            if(Pending==Card.Barrage) {
                ArrowsLeft=Distance;
                PendingTarget=RandomLivingEnemy();
            }
            if(Pending==Card.SwordStorm) {
                PendingSwordHits=DiscardAttacks;
                PendingTarget=RandomLivingEnemy();
            }
            int paid=CostAt(index);
            if(MarchDiscount(Hand[index]) && BeforeMarch(index)>0) marchUsed=true;
            grain-=paid;
            if(!FlaskUsed && paid>=2 && Treasures.Contains(Treasure.PoetFlask)) {
                FlaskUsed=true;
                grain++;
            }
            BloodFree=false;
            tokenSpent=true;
            if(IsSwordAttack(Pending)) {
                PendingSwordHits=SwordHitsFor(Pending.Value);
                CombosThisTurn++;
            }
            CardsPlayedThisTurn++;
            pendingMark=MarkAt(Hand,index);
            RemoveHand(index);
            // Reserve the first free slot before a draw card can fill it. Hand pickers
            // must finish against exactly the list of cards shown at confirmation.
            if(!RequiresChoice(Pending.Value)) DeliverOrders();
            // Form up before the charge animation. Damage waits for contact.
            if(Pending==Card.RaidSquad) SummonSquad();
            else if(Pending==Card.IronTorrent) {
                if(!NoRecruit) while(Riders.Count<RiderCapacity) SummonSquad();
                foreach(var rider in Riders) Upgrade(rider);
            }
            return true;
        }

        // A battle-long passive is independent of exhaust, duration-limited buffs and summons.
        // An exhausted card may have been discarded without ever resolving.
        // Keep first-play order per battle, including tactics which return to the deck.
        List<(Card card,int plays)> tactics;
        internal int TacticCount => tactics?.Count ?? 0;
        internal (Card card,int plays) PlayedTactic(int index) => tactics[index];
        internal int TacticPlays { get; private set; }
        internal int LastTacticIndex { get; private set; }
        void RecordTactic(Card card)
        {
            if(tactics==null) tactics=new List<(Card,int)>();
            TacticPlays++;
            for(int i=0;i<tactics.Count;i++) if(tactics[i].card==card) {
                tactics[i]=(card,tactics[i].plays+1);
                LastTacticIndex=i;
                return;
            }
            LastTacticIndex=tactics.Count;
            tactics.Add((card,1));
        }

        internal bool AttackedThisTurn => attackedThisTurn;
        internal int RestingDistance => ChargedThisTurn ? 0 : 2*rested;
        internal int BreathBonus => attackedThisTurn ? 0 : breathBonus;
        internal int StillStacks => attackedThisTurn ? 0 : stillStacks;
        internal bool SavingGrain => savedGrainStacks>0;
        internal int NextSwordGrain => nextSwordGrain;
        internal bool CanRevive => UnyieldingReady && (!FinalBoss || Round<9 && !FinalSaveUsed);

        // Card names overlap across professions, so use the actual card identifier.
        internal static bool IsAbility(Card card)
        {
            switch(card) {
                case Card.Wind: case Card.FineSteed: case Card.Veterans: case Card.Comeback:
                case Card.SevenCharges: case Card.Harass: case Card.Outflank: case Card.WindRider:
                case Card.Breakthrough: case Card.Overrun: case Card.LoneStand: case Card.UnityRide:
                case Card.Relentless: case Card.SwordChime: case Card.TenBlades: case Card.Wandering:
                case Card.SwordControl: case Card.SwordUnity: case Card.SwordTraining: case Card.DodgeIntent:
                case Card.IronWall: case Card.Immovable: case Card.Brotherhood: case Card.Bulwark:
                case Card.PatientDefense: case Card.BloodValor: case Card.LivingWall: case Card.StandFirm:
                case Card.United: case Card.HoldGround:
                case Card.MountedArchery: case Card.FlyingGeneral: case Card.MasterArcher: case Card.LightningRide:
                case Card.Unerring: case Card.FieryAssault: case Card.SwiftWind: case Card.Flow: case Card.PerfectAim:
                case Card.SustainedDraw: case Card.HeavyBow: case Card.CarvedBow: case Card.NockedArrow:
                case Card.StringWind: case Card.VolleyPower:
                    return true;
                default: return false;
            }
        }

        // Cavalry effects share the same event path for starter cards, new cards and equipment.
        internal static bool IsCharge(Card? card) => card==Card.Charge || card==Card.MassCharge ||
            card==Card.LightCharge || card==Card.ThousandRide || card==Card.SweepCharge || card==Card.Decapitate;
        internal static bool IsSquadOrder(Card? card) => card==Card.RaidSquad || card==Card.IronTorrent;
        internal bool Lone => CavalryCount==0;
        internal int ChargeCount { get; private set; }
        internal int MovesThisTurn { get; private set; }
        internal int WindProgress { get; private set; }
        internal int WindRewards { get; private set; }
        internal bool HasRideDamage => harass>0 || outflank || Treasures.Contains(Treasure.ShortBow);
        internal bool WindRiderActive { get; private set; }
        bool fineSteed, comeback, seven, outflank, breakthrough, overrun, unityRide;
        bool redHareUsed, tallyUsed, reinsUsed, shortBowUsed, wuzhuiUsed, charging, deferredAdvance;
        int rested, nightPenalty, veterans, harass, loneStands, horseGrain;
        internal int SoloBonus => Lone ? Points(loneStands*3) : 0;
        internal int NewRiderLife => Points((ParasolLevel==3 ? 4 : 1)+RiderArmor);
        internal int DistanceFromGuard => Guard/(2*Scale);
        internal int RiderArmor => Treasures.Contains(Treasure.HorseArmor) ? 1 : 0;
        internal int MaxRiderLife(Rider rider) => rider.Shield ? ShieldLife :
            Points((rider.Elite ? 3 : 1)+(ParasolLevel==3 ? 3 : 0)+rider.Armor);
        void Upgrade(Rider rider)
        {
            if(rider.Shield || rider.Elite) return;
            rider.Elite=true;
            rider.Life=MaxRiderLife(rider);
        }
        internal int CavalryDefense(int value) => GuardLocked ? 0 : GuardFor(value);
        void CavalryGuard(int value) => Guard=Adjust(Guard,CavalryDefense(value));
        string CavalryBlock(Card card)
        {
            switch(card) {
                case Card.ReadyCharge:
                    if(!Deck.Exists(IsChargeCard) && !Discard.Exists(IsChargeCard)) return $"牌堆中没有{ChargeCardLabel}";
                    break;
                case Card.ReturnCharge: if(!Discard.Exists(IsChargeCard)) return $"弃牌堆中没有{ChargeCardLabel}"; break;
                case Card.ChargeRecruit: case Card.Enlist: case Card.RaidSquad: case Card.IronTorrent:
                    if(RiderCapacity<=0) return "没有可用阵位";
                    break;
                case Card.Barding: case Card.RegimentalRest: case Card.DismissRiders:
                    if(Lone) return "需要至少一队骑兵";
                    break;
                case Card.CheckReins: if(!ChargedThisTurn) return $"本回合尚未打出{ChargeCardLabel}"; break;
                case Card.ExploitWin: if(!KilledThisTurn) return "本回合尚未击杀敌人"; break;
                case Card.SweepCharge: if(!HasBanditFollowers) return "敌方前排已空"; break;
                case Card.Decapitate: if(!Lone) return "需要处于孤骑状态"; break;
            }
            if((card==Card.FineSteed && fineSteed) || (card==Card.Comeback && comeback) ||
               (card==Card.SevenCharges && seven) || (card==Card.Outflank && outflank) ||
               (card==Card.WindRider && WindRiderActive) || (card==Card.Breakthrough && breakthrough) ||
               (card==Card.Overrun && overrun) || (card==Card.UnityRide && unityRide)) return "本场战斗已生效";
            return null;
        }
        static bool IsChargeCard(Card card) => IsCharge(card);
        void RetrieveCharge(bool free)
        {
            if(Hand.Count>=HandLimit) return;
            int i=free ? -1 : Deck.FindLastIndex(IsChargeCard);
            if(i>=0) {
                MoveMark(Deck,i,Hand);
                TakeIntoHand(Deck[i],Deck);
                Deck.RemoveAt(i);
            } else TakeIntoHand(RemoveDiscard(Discard.FindLastIndex(IsChargeCard),Hand),Discard);
            DiscountAt(Hand.Count-1,free ? BaseCost(Hand[Hand.Count-1]) : 1);
        }
        void FixedRaid(int damage)
        {
            if(Cleared) return;
            int count=0;
            foreach(var unit in Enemies) if(unit.Alive && (unit!=Boss || !BossProtected)) count++;
            if(count==0) return;
            int index=random.Next(count);
            foreach(var unit in Enemies) if(unit.Alive && (unit!=Boss || !BossProtected) && index--==0) {
                ApplyHit(unit,Points(damage));
                return;
            }
        }
        void Maneuver()
        {
            MovesThisTurn++;
            if(!WindRiderActive || WindRewards>=3) return;
            if(++WindProgress<3) return;
            WindProgress=0;
            WindRewards++;
            grain++;
            Draw(1);
        }
        void SpendDistance(int amount,bool charge=false)
        {
            if(amount<=0) return;
            Distance-=amount;
            Maneuver();
            if(!shortBowUsed && Treasures.Contains(Treasure.ShortBow)) {
                shortBowUsed=true;
                FixedRaid(4);
            }
            if(!charge && outflank) FixedRaid(3);
        }
        internal int ChargePower(Card card,bool enhanced=true,HandValue detail=null)
        {
            int power=ScaledDistance(ChargeMultiplier(card));
            if(card==Card.ThousandRide && enhanced && Distance>=RaidThreshold) power=Adjust(power,RaidBonusUnits*Scale);
            if(card==Card.Decapitate) power=Adjust(power,DecapitateUnits*Scale);
            detail?.Step(card,power);
            return enhanced ? Adjust(power,SoloBonus) : power;
        }
        void ChargeHit(Enemy target,int power)
        {
            if(!target.Alive) return;
            int damage=Damage(power,target);
            if(damage<=0) return;
            FuryStacks=0;
            while(true) {
                var recipient=Recipient(target);
                // Damage absorbed by heavy armor cannot spill onto the next unit.
                damage=LimitHit(recipient,damage);
                int excess=recipient.Evading ? 0 : Math.Max(0,damage-recipient.Guard)-recipient.Health;
                ApplyHit(target,damage);
                // Count the commander's actual recipient, never the following squad or distance procs.
                if(!recipient.Alive) ChargeKillThisTurn=true;
                if(FinalBoss || !overrun || excess<=0 || Cleared) return;
                damage=excess;
                foreach(var next in Enemies) if(next.Alive && (next!=Boss || !BossProtected)) {
                    target=next;
                    break;
                }
            }
        }
        internal bool ChampionReady => !ChampionUsed && Treasures.Contains(Treasure.ChampionSeal);
        internal int ChargeDistanceSpent => ChampionReady ? 0 : StirrupReady ? Distance-Distance/2 : Distance;
        internal bool StirrupReady => Distance>0 && !stirrupUsed && Treasures.Contains(Treasure.SilverStirrup);
        internal bool RepeatReady(Card card) => !repeaterUsed && IsAttack(card) && NeedsTarget(card,RulesVersion) &&
            BaseCost(card)<=1 && Treasures.Contains(Treasure.Repeater);
        void ResolveCharge(Card card,Enemy target)
        {
            if(TriggersPursuit(card,target)) pursuitRound=Round;
            charging=true;
            int power=ChargePower(card);
            if(card==Card.SweepCharge) {
                bool first=true;
                foreach(var unit in Enemies) if(unit!=Boss && unit.Alive && !Cleared) {
                    ChargeHit(unit,first ? power : power-SoloBonus);
                    first=false;
                }
            } else ChargeHit(target,power);
            if(card==Card.MassCharge) SquadAttack(card,target);
            ChargedThisTurn=true;
            ChargeCount++;
            if(Mobei) Flight=Math.Max(0,Flight-2);
            if(ChampionReady) {
                ChampionUsed=true;
                Draw(1);
            } else if(Distance>0) {
                bool firstSpend=!SpentDistanceThisTurn;
                SpentDistanceThisTurn=true;
                int spent=ChargeDistanceSpent;
                if(StirrupReady) stirrupUsed=true;
                SpendDistance(spent,true);
                if(firstSpend && comeback) GainDistance(2);
            }
            charging=false;
            // A kill during the hit grants distance after the original distance is spent.
            if(deferredAdvance) { deferredAdvance=false; GainDistance(2); }
            if(seven) {
                Draw(1);
                CavalryGuard(2);
                if(ChargeCount==2) grain+=2;
            }
        }
        internal int NewAttackBase(Card card,bool enhanced=true) => (enhanced && card==Card.LoneStrike && Lone ? 6 : card==Card.RideShoot ? 2 : 3)*Scale;
        void ResolveCavalry(Card card,Enemy target)
        {
            switch(card) {
                case Card.Whip: GainDistance(1); break;
                case Card.NightRide: GainDistance(2); nightPenalty++; break;
                case Card.RestHorse: CavalryGuard(3); rested++; break;
                case Card.FineSteed: fineSteed=true; break;
                case Card.ReadyCharge: case Card.ReturnCharge: RetrieveCharge(card==Card.ReturnCharge); break;
                case Card.ChargeRecruit:
                    SummonSquad(played:true);
                    if(ChargedThisTurn) GainDistance(1);
                    break;
                case Card.FlankingRide: GainDistance(FlankingGain); break;
                case Card.Enlist: SummonSquad(played:true); break;
                case Card.Barding:
                    foreach(var rider in Riders) if(!rider.Shield) { rider.Armor++; rider.Life+=Scale; }
                    break;
                case Card.RegimentalRest:
                    foreach(var rider in Riders) if(!rider.Shield) rider.Life=Math.Min(rider.Life+2*Scale,MaxRiderLife(rider));
                    CavalryGuard(CavalryCount);
                    break;
                case Card.Veterans: veterans+=Scale; break;
                case Card.RaidSquad: case Card.IronTorrent:
                    SquadAttack(card,target);
                    break;
                case Card.CheckReins: GainDistance(2); break;
                case Card.SwallowSpear: case Card.Sling: case Card.RideShoot:
                case Card.PiercingLance: case Card.Trample: case Card.LoneStrike:
                    int hits=card==Card.RideShoot ? DistanceCost(card) : 1;
                    if(card==Card.PiercingLance) target.Guard=Math.Max(0,target.Guard-5*Scale);
                    for(int n=0;n<hits && target.Alive && !Cleared;n++)
                        Hit(target,NewAttackBase(card)+(n==0 ? SoloBonus : 0));
                    if(card==Card.Sling || card==Card.RideShoot) SpendDistance(hits);
                    if(card==Card.Trample && !target.Alive) GainDistance(2);
                    if(card==Card.SwallowSpear && ChargedThisTurn) { GainDistance(1); Draw(1); }
                    break;
                case Card.Comeback: comeback=true; break;
                case Card.SevenCharges: seven=true; break;
                case Card.FeignRetreat: target.Status.Weaken(1); GainDistance(1); break;
                case Card.Harass: harass++; break;
                case Card.Outflank: outflank=true; break;
                case Card.WindRider: WindRiderActive=true; break;
                case Card.ExploitWin: Draw(2); grain++; break;
                case Card.Breakthrough: breakthrough=true; break;
                case Card.Overrun: overrun=true; break;
                case Card.LoneGuard: CavalryGuard(Lone ? 5 : 2); break;
                case Card.DismissRiders:
                    int count=Riders.RemoveAll(r=>!r.Shield);
                    grain+=count;
                    Draw(count);
                    break;
                case Card.LoneStand: loneStands++; break;
                case Card.UnityRide: unityRide=true; break;
                default: throw new InvalidOperationException(card.ToString());
            }
        }

        internal bool NoRecruit => Treasures.Contains(Treasure.LoneMarch);
        void SummonSquad(bool shield=false,bool played=false)
        {
            if(NoRecruit || RiderCapacity==0) return;
            if(Riders.Count>=RiderCapacity) Riders.RemoveAt(0);
            var recruit=new Rider { Shield=shield, Armor=shield ? 0 : RiderArmor, JustSummoned=Campaign.HasMarauders(RulesVersion) };
            recruit.Life=MaxRiderLife(recruit);
            if(!shield && !tallyUsed && Treasures.Contains(Treasure.TigerTally)) {
                tallyUsed=true;
                Upgrade(recruit);
            }
            if(Wujiang || Yiling) recruit.RiverFile=OpenRiverFile();
            Riders.Add(recruit);
            if(!played || manualUsed || !Treasures.Contains(Treasure.HanManual)) return;
            manualUsed=true;
            if(shield) {
                if(!GuardLocked) Guard=Adjust(Guard,BulwarkActive?30:10);
            } else if(!Cleared) {
                var target=Enemies[RiderFile(Riders.Count-1)];
                SquadHit(recruit,target.Alive?target:FrontTarget,false);
            }
        }

        public void Resolve()
        {
            while(Pending.HasValue) ResolveCardContact();
        }

        // A card stays pending until the final contact. Replays drain all contacts synchronously.
        int? nextSwordHit;
        internal void ResolveCardContact()
        {
            if(!Pending.HasValue) return;
            Card card=Pending.Value;
            Enemy target=PendingTarget;
            if(card==Card.Barrage) {
                Shoot(card,target);
                if(!KeepAttackDistance) LoseDistance(1);
                if(--ArrowsLeft>0 && !Cleared && Health>0) {
                    PendingTarget=RandomLivingEnemy();
                    return;
                }
                if(!KeepAttackDistance && ArrowsLeft>0) LoseDistance(ArrowsLeft);
                ArrowsLeft=0;
            }
            if(card==Card.DoubleShot) {
                Shoot(card,target);
                if(!KeepAttackDistance) LoseDistance(1);
                if(!secondArrow && target.Alive && !Cleared && Health>0) {
                    secondArrow=true;
                    return;
                }
                secondArrow=false;
            }
            if(SwordAction(card)) {
                int damage;
                if(IsSwordAttack(card)) {
                    if(!nextSwordHit.HasValue) {
                        SwordHits(card,target,out damage,out int second);
                        nextSwordHit=second;
                    } else damage=nextSwordHit.Value;
                } else damage=SingleSwordDamage(card,target);
                SwordIntent=0;
                if(damage>0) {
                    FuryStacks=0;
                    bool landed=ApplyHit(target,damage,card==Card.Rainbow);
                    if(landed && SwordTrainingActive && TrainingRewards<3 && ++TrainingHits==3) {
                        TrainingHits=0;
                        TrainingRewards++;
                        pendingSwordIntent++;
                    }
                    if(TenBladesActive && ++BladeCount==10) {
                        BladeCount=0;
                        ApplyHit(target,10*Scale);
                    }
                }
                if(PendingSwordHits>0 && --PendingSwordHits>0 && !Cleared && Health>0) {
                    if(card==Card.SwordStorm) { PendingTarget=RandomLivingEnemy(); return; }
                    if(target.Alive) return;
                    if(card==Card.LotusSong) {
                        PendingTarget=FrontTarget;
                        SwordHits(card,PendingTarget,out _,out int remaining);
                        nextSwordHit=remaining;
                        return;
                    }
                }
                PendingSwordHits=0;
                nextSwordHit=null;
                // Even when a combo stops early, bank its rewards only after the last contact.
                if(pendingSwordIntent>0) {
                    SwordIntent=Adjust(SwordIntent,pendingSwordIntent);
                    pendingSwordIntent=0;
                }
            }
            Pending=null;
            PendingTarget=null;
            LastRiderDamage=0;
            int lifeCost=LifeCost(card);
            if(lifeCost>0) LoseLife(lifeCost);
            if(IsCharge(card)) ResolveCharge(card,target);
            else if(IsCavalrySchool(card)) ResolveCavalry(card,target);
            else switch(card) {
                case Card.ChangeOrder: ExchangeOrder(); break;
                case Card.WaterRelief: grain+=2; if(!GuardLocked) Guard=Adjust(Guard,30); break;
                case Card.Pincer: if(CutOff) Boost(5,0,1); Draw(1); break;
                case Card.BridgeThree: GenerateDrawCards(Card.BridgeTwo); break;
                case Card.BridgeTwo: GenerateDrawCards(Card.BridgeOne); break;
                case Card.BridgeOne: GenerateDrawCards(Card.Recall); break;
                case Card.CartShield: Guard=Adjust(Guard,2*Scale); break;
                case Card.FieldRations: grain++; Draw(1); break;
                case Card.BoatExit: case Card.MountainExit:
                case Card.Recall: Withdrew=true; break;
                case Card.Ferry: SendFerry(); break;
                case Card.Overlord: Hit(target,8*Scale); break;
                case Card.Strike: Hit(target,StrikePower+SoloBonus); break;
                case Card.FeintShot: case Card.CloudPiercer: case Card.TwinEagles: case Card.OpportunityShot: case Card.HeartShot:
                case Card.TrialShot:
                case Card.RetreatingShot:
                case Card.BowStrike: case Card.Snipe: case Card.PartingShot: case Card.CloseShot: case Card.LongShot:
                case Card.TurningShot: case Card.ArmorPiercer: case Card.LastShot: case Card.HalberdShot:
                    Shoot(card,target);
                    if(card==Card.TrialShot) Draw(1);
                    if(card==Card.LastShot) GainDistance(3);
                    if(card==Card.RetreatingShot && BonusActive(card)) GainDistance(2);
                    if(!KeepAttackDistance) {
                        if(card==Card.BowStrike) LoseDistance(1);
                        if(card==Card.LongShot) LoseDistance(DistanceCost(card));
                        if(card==Card.HalberdShot) LoseDistance(Distance);
                    }
                    if(card==Card.Snipe || card==Card.PartingShot) GainDistance(1);
                    break;
                case Card.DrawString: GainPower(3); break;
                case Card.Nock: GainPower(1); Draw(1); break;
                case Card.SteadyBreath: GainPower(2); Guard=Adjust(Guard,BaseTwoGuard); break;
                case Card.FallBackDraw: GainDistance(1); GainPower(2); break;
                case Card.HoldBreath: GainPower(2); breathBonus+=2; break;
                case Card.PullString: LoseDistance(1); GainPower(3); break;
                case Card.MoonBow: GainPower(6); break;
                case Card.RestDraw: savedGrainStacks++; break;
                case Card.StringWind: StringWindActive=true; break;
                case Card.VolleyPower: VolleyPowerActive=true; break;
                case Card.SustainedDraw: SustainedDrawActive=true; break;
                case Card.StandStill: stillStacks++; break;
                case Card.HeavyBow: extraBowLimit=Adjust(extraBowLimit,5); break;
                case Card.RelaxString:
                    int released=SpendPower(true);
                    Draw(released/2);
                    EagleDraw(released);
                    break;
                case Card.AwaitOpening: Guard=Adjust(Guard,PowerGuard); break;
                case Card.CarvedBow: CarvedBowActive=true; break;
                case Card.NockedArrow: NockedArrowActive=true; break;
                case Card.Tumble: GainDistance(1); Draw(1); break;
                case Card.ChaseMoon: if(CombosThisTurn>1) Draw(1); break;
                case Card.FlowingSword: Draw(2); break;
                case Card.SwordWind:
                    int start=Hand.Count;
                    Draw(2);
                    for(int i=start;i<Hand.Count;i++) if(IsSwordAttack(Hand[i])) DiscountAt(i,1);
                    break;
                case Card.SwordChime: SwordChimeActive=true; break;
                case Card.SwordTraining: SwordTrainingActive=true; break;
                case Card.TenBlades: TenBladesActive=true; break;
                case Card.TemperSword: SwordIntent=Adjust(SwordIntent,3); break;
                case Card.HiddenSword:
                    if(!GuardLocked) Guard=Adjust(Guard,GuardFor(2));
                    SwordIntent=Adjust(SwordIntent,2);
                    break;
                case Card.FocusSword: DiscardChosen(pendingPick); SwordIntent=Adjust(SwordIntent,2); break;
                case Card.DodgeIntent: DodgeIntentActive=true; Dodges++; break;
                case Card.SnowStep: Dodges++; break;
                case Card.SwallowTurn: if(DefendedThisTurn) Dodges++; break;
                case Card.Shift: Guard-=2*Scale; Dodges++; break;
                case Card.RippleStep: Dodges+=2; Draw(1); break;
                case Card.Wandering: WanderingActive=true; break;
                case Card.LeaveNoTrace: DodgeAll=true; nextSwordGrain++; break;
                case Card.BackEdge:
                    int attacks=DiscardAttacks;
                    if(attacks>0) {
                        int chosen=random.Next(attacks);
                        for(int i=0;i<Discard.Count;i++) if(IsAttack(Discard[i]) && chosen--==0) {
                            Deck.Add(RemoveDiscard(i,Deck));
                            break;
                        }
                    }
                    break;
                case Card.SwordCall: FetchAttacks(Deck,true); break;
                case Card.SwallowReturn: Retrieve(lastAttackIndex,true); break;
                case Card.SwordControl: SwordControlActive=true; break;
                case Card.FindGap: target.Status.Expose(1); break;
                case Card.FatalCut: if(!target.Alive) grain+=2; break;
                case Card.BrushOff: Draw(2); Dodges++; break;
                case Card.Breeze: Draw(NoAttacksInHand ? 2 : 1); break;
                case Card.SwordCourage: Boost(Health*2<HealthLimit ? 4 : 2,0,1); break;
                case Card.Sheathe:
                    Guard=Adjust(Guard,SheatheGuard);
                    if(ComboPlayedThisTurn) Draw(1);
                    break;
                case Card.DrinkAlone:
                    int count=Hand.Count;
                    while(Hand.Count>0) DiscardAt(Hand.Count-1);
                    Draw(count+1);
                    break;
                case Card.SwordUnity: SwordUnityActive=true; break;
                case Card.LightPack: DiscardChosen(pendingPick); Draw(2); break;
                case Card.DoubleBack: Draw(MovedBothWays?3:1); break;
                case Card.Bide: Draw(Distance==0?2:1); break;
                case Card.ScoutPath:
                    var revealed=ScoutCards();
                    for(int i=0;i<revealed.Count;i++) {
                        var to=(pendingPick&(1<<i))!=0 ? Hand : Discard;
                        MoveMark(revealed,i,to,false);
                        if(to==Hand) TakeIntoHand(revealed[i],Deck);
                        else to.Add(revealed[i]);
                    }
                    break;
                case Card.QuickStep: TakeQuickStep(); DiscardChosen(pendingPick); break;
                case Card.Flow: FlowActive=true; break;
                case Card.Meteor:
                    if(!MeteorActive) MeteorDrawsLeft=3;
                    MeteorActive=true;
                    break;
                case Card.FreeStep:
                    if(pendingPick==0) GainDistance(2);
                    else LoseDistance(2);
                    Draw(2);
                    break;
                case Card.Hare: GainDistance(3); Draw(2); break;
                case Card.HoldFire:
                    int swapped=DiscardChosen(pendingPick);
                    Draw(swapped);
                    if(swapped>=2) GainDistance(swapped/2);
                    break;
                case Card.PerfectAim: PerfectAimActive=true; break;
                case Card.FillQuiver: FetchAttacks(Deck); break;
                case Card.DrawBow:
                    GainDistance(1);
                    if(RevisedCards) GainPower(1);
                    break;
                case Card.Calibrate: SetDistance(4); Draw(1); break;
                case Card.ShedGuard:
                    int exchanged=DistanceFromGuard;
                    Guard=0;
                    GainDistance(exchanged);
                    break;
                case Card.BreakWind: LoseDistance(1); Draw(2); break;
                case Card.Roam:
                    if(!Roaming) RoamDrawsLeft=3;
                    Roaming=true;
                    break;
                case Card.SwiftWind: SwiftWindActive=true; break;
                case Card.RangeGuard: Guard=Adjust(Guard,RangeGuardValue); LoseDistance(2); break;
                case Card.ArrowMomentum: MomentumActive=true; break;
                case Card.Stockpile: Stockpiling=true; break;
                case Card.Lure: LoseDistance(2); grain++; break;
                case Card.Skirmish: Guard=Adjust(Guard,SkirmishGuard); GainDistance(1); break;
                case Card.Sidestep:
                    if(Distance%2==1) GainDistance(1);
                    else LoseDistance(1);
                    Draw(1);
                    break;
                case Card.LayAmbush: AmbushDistance=Adjust(AmbushDistance,3); break;
                case Card.RetreatGuard: RetreatGuardStacks++; break;
                case Card.Pursuit: PursuitStacks++; break;
                case Card.FieryAssault: FieryAssaultActive=true; break;
                case Card.FullDraw: LoseDistance(2); FullDrawReady=true; break;
                case Card.CoverShot: Guard=Adjust(Guard,CoverShotGuard); break;
                case Card.Restock:
                    FetchAttacks(Discard);
                    LoseDistance(2);
                    break;
                case Card.QuickRetreat:
                    bool drawOnRetreat=BonusActive(card);
                    GainDistance(2);
                    if(drawOnRetreat) Draw(1);
                    break;
                case Card.ChaseWind:
                    if(!ChasingWind) WindDrawsLeft=3;
                    ChasingWind=true;
                    break;
                case Card.Precision: PrecisionReady=true; break;
                case Card.MountedArchery: MountedArcheryActive=true; break;
                case Card.FlyingGeneral: FlyingGeneralActive=true; break;
                case Card.MasterArcher: MasterArcherActive=true; break;
                case Card.LightningRide: LightningRideActive=true; break;
                case Card.Unerring: UnerringActive=true; break;
                case Card.ShieldStrike: Hit(target,ShieldPower); break;
                case Card.ShieldGuard: Guard=Adjust(Guard,ShieldGuardValue); break;
                case Card.ShieldWall: turnFormation+=WallBonus; break;
                case Card.HoldGround: HoldGroundActive=true; break;
                case Card.BloodRecruit: case Card.ShieldSummon: SummonSquad(true,true); break;
                case Card.ShieldBash:
                    int bash=Guard;
                    Guard=0;
                    ApplyHit(target,bash);
                    break;
                case Card.ShieldSpikes:
                    Guard=Adjust(Guard,SpikeGuard);
                    Spikes+=Scale;
                    break;
                case Card.SideBySide: Guard=Adjust(Guard,SideBySideGuard); break;
                case Card.Replenish:
                    if(CanReplenishBySummoning) SummonSquad(true,true);
                    else foreach(var squad in Riders)
                        if(squad.Shield) squad.Life=Math.Min(ShieldLife,squad.Life+2*Scale);
                    break;
                case Card.IronWall: ChangeFormationBonus(1); break;
                case Card.Immovable: ImmovableActive=true; break;
                case Card.HiddenBlade:
                    Guard-=2*Scale;
                    Draw(2);
                    break;
                case Card.CoveredStrike: Hit(target,CoveredStrikeBase); break;
                case Card.ReformShields:
                    if(Hand.Count<HandLimit && RemoveFromPile(Discard,Card.ShieldGuard,Hand)) TakeIntoHand(Card.ShieldGuard,Discard);
                    Draw(1);
                    break;
                case Card.GuardAssault: ApplyHit(target,Guard); break;
                case Card.Brotherhood: ShieldMoraleOnDeath+=2; break;
                case Card.Bulwark: BulwarkActive=true; break;
                case Card.BitterRuse: Draw(2); break;
                case Card.BurnBlood: BloodFree=true; break;
                case Card.BloodShield: Guard=Adjust(Guard,StrongholdGuard); break;
                case Card.BackToWater: Guard=Adjust(Guard,BackToWaterGuard); break;
                case Card.BloodValor: MoralePerLoss++; break;
                case Card.LivingWall: GuardPerLife+=2; break;
                case Card.DefyDeath: ApplyHit(target,MissingLife); break;
                case Card.DesperateCounter:
                    Guard=Adjust(Guard,DesperateGuard);
                    DesperateCounters++;
                    break;
                case Card.Unyielding: UnyieldingReady=true; break;
                case Card.StandFirm: StandFirmActive=true; break;
                case Card.Parry:
                    Guard=Adjust(Guard,ShieldGuardValue);
                    ParryStacks++;
                    break;
                case Card.Redirect: RedirectActive=true; break;
                case Card.PatientDefense: MoralePerBlock++; break;
                case Card.ReadMoves:
                    Guard=Adjust(Guard,ShieldGuardValue);
                    ReadMovesActive=true;
                    break;
                case Card.Intimidate: IntimidateActive=true; break;
                case Card.ShieldReinforcements:
                    for(int i=0;i<Math.Min(2,RiderCapacity);i++) SummonSquad(true,true);
                    break;
                case Card.ShedArmor: Guard-=3*Scale; grain++; break;
                case Card.BreakRanks:
                    int wave=Guard/2;
                    Guard=0;
                    foreach(var enemy in Enemies) if(enemy.Alive) ApplyHit(enemy,wave);
                    break;
                case Card.ShieldCrash:
                case Card.ShieldAdvance: SquadAttack(card,target); break;
                case Card.InsightStrike:
                    if(target.Alive) target.Status.Expose(2);
                    break;
                case Card.BowGuard: Guard=Adjust(Guard,BowGuardValue); break;
                case Card.SwordGuard: case Card.Guard: Defend(); break;
                case Card.Rescue: Rescuing=true; break;
                case Card.Cavalry: SummonSquad(played:true); break;
                case Card.Conceal: case Card.Retreat: GainDistance(1); break;
                case Card.Wind: Wind++; break;
                case Card.Dust: GainDistance(3); break;
                case Card.LongRaid: GainDistance(Distance); break;
                case Card.CavalryCover: Guard=Adjust(Guard,CoverGuard); break;
                case Card.GrainRaid: grain+=RaidGrain; break;
                case Card.Courier: Draw(CourierDraw); break;
                case Card.ReformRanks:
                    Guard=Adjust(Guard,ReformGuard);
                    if(BonusActive(card)) GainDistance(1);
                    break;
                case Card.Plunder:
                    PlunderedThisTurn=true;
                    grain+=2;
                    break;
                case Card.Regroup:
                    // Recover before Draw can shuffle the discard pile back into the deck.
                    if(Hand.Count<HandLimit && RemoveFromPile(Discard,Card.Retreat,Hand)) TakeIntoHand(Card.Retreat,Discard);
                    Draw(2);
                    break;
                case Card.ReinIn:
                    Guard=Adjust(Guard,ReinGuard);
                    SpendDistance(DistanceCost(card));
                    break;
                case Card.TravelLight:
                    SpendDistance(DistanceCost(card));
                    grain+=2;
                    break;
                case Card.SpurOn:
                    SpendDistance(DistanceCost(card));
                    Draw(2);
                    break;
                case Card.MountedGuard: Guard=Adjust(Guard,MountedGuardValue); break;
                case Card.Forage:
                    ForagedThisTurn=true;
                    grain+=CavalryCount;
                    break;
                case Card.Recruit:
                    Draw(2);
                    if(BonusActive(card)) SummonSquad(played:true);
                    break;
                case Card.Counter: Hit(target,CounterBase+SoloBonus); break;
                case Card.Tiger: foreach(var rider in Riders) Upgrade(rider); break;
                case Card.Elite: SquadAttack(card,target); break;
                case Card.Scout: ScoutRounds=3; break;
                case Card.Dismantle:
                    // Sample before the played card itself enters the discard pile.
                    for(int i=0;i<3 && Discard.Count>0;i++) {
                        int index=random.Next(Discard.Count);
                        Card removed=RemoveDiscard(index);
                        ExhaustCard(removed);
                    }
                    break;
                case Card.Lamplight:
                    Retrieve(pendingPick);
                    pendingPick=-1;
                    break;
                case Card.Relentless: RelentlessStacks++; break;
                case Card.Fervor: NextMoraleBonus+=2; break;
                case Card.ConquerorSpirit: Boost(5,0,1); Draw(1); break;
                case Card.Drum: Boost(1,0,2); break;
                case Card.LeadCharge: Boost(2,0,1); break;
                case Card.FirstDrum: Boost(1,0,1); GenerateDrawCards(Card.SecondDrum,onTop:LegacyDrumOrder(RulesVersion)); break;
                case Card.SecondDrum: Boost(1,-2,1,target); GenerateDrawCards(Card.ThirdDrum,onTop:LegacyDrumOrder(RulesVersion)); break;
                case Card.ThirdDrum: Boost(5,-5,NewCardRules(RulesVersion)?1:2); break;
                case Card.Doubt: target.Doubt=true; break;
                case Card.Thunder: ExtraTurns++; break;
                case Card.Supply: grain+=2; break;
                case Card.Draw: Draw(2); break;
                case Card.Fury: FuryStacks++; break;
                case Card.Weaken: target.Status.Weaken(2); break;
                case Card.Expose: target.Status.Expose(2); break;
                case Card.United:
                    Guard=Adjust(Guard,ShieldGuardValue);
                    ChangeFormationBonus(2);
                    break;
                case Card.Stronghold:
                    Guard=Adjust(Guard,StrongholdGuard);
                    foreach(var enemy in Enemies) if(enemy.Alive) enemy.Status.Weaken(1);
                    break;
                case Card.SunShot:
                    foreach(var enemy in Enemies) if(enemy.Alive) {
                        int sunDamage=VolleyDamage(card,enemy,FuryStacks);
                        if(sunDamage<=0) continue;
                        FuryStacks=0;
                        ApplyHit(enemy,sunDamage,true);
                    }
                    EagleDraw(SpendPower(true));
                    break;
                case Card.ArrowRain: case Card.HighVolley: case Card.Hunt:
                    int power=VolleyBase(card), kills=0;
                    foreach(var enemy in Enemies) if(enemy.Alive) {
                        Hit(enemy,power,bypassProtection:true);
                        if(!enemy.Alive) kills++;
                    }
                    if(card==Card.Hunt)
                        for(int i=0;i<kills;i++) GainDistance(2);
                    if(card==Card.HighVolley && !KeepAttackDistance) LoseDistance(Distance);
                    break;
                case Card.Flood:
                    // A single wave hits every living slot, including a protected commander.
                    foreach(var enemy in Enemies) if(enemy.Alive) ApplyHit(enemy,FloodDamage);
                    break;
                case Card.PaperStrategy:
                    Draw(2);
                    Boost(3,0,1);
                    Status.Expose(1);
                    break;
            }
            if(IsAttack(card)) {
                if(MeteorDrawsLeft>0 && Hand.Count<HandLimit && Deck.Count+Discard.Count>0) {
                    MeteorDrawsLeft--;
                    Draw(1);
                }
                if(MomentumActive) MomentumBonus=Adjust(MomentumBonus,Scale);
                attackedThisTurn=true;
                PrecisionReady=FullDrawReady=false;
            }
            if(IsAbility(card)) RecordTactic(card);
            if(pendingVolleyPower>0) {
                GainPower(pendingVolleyPower);
                pendingVolleyPower=0;
            }
            if(pendingStringWind) {
                pendingStringWind=false;
                int before=Distance;
                GainDistance(1);
                StringWindGain=Distance-before;
            }
            CheckBreakout();
            if(Treasures.Contains(Treasure.DragonSpear) && ++SpearProgress==7) {
                SpearProgress=0;
                grain++;
                Draw(2);
            }
            if(card==Card.SwordGuard || card==Card.Guard || card==Card.HiddenSword || card==Card.Sheathe)
                DefendedThisTurn=true;
            if(IsAttack(card)) lastAttackIndex=-1;
            bool takeBack=IsCharge(card) && !reinsUsed && Treasures.Contains(Treasure.Reins);
            if(takeBack) reinsUsed=true;
            if(takeBack && !PlayRules(card).Exhaust && Hand.Count<HandLimit) {
                PlacePlayedMark(Hand,Hand.Count);
                Hand.Add(card);
                DiscountAt(Hand.Count-1,1);
            } else if(card==Card.FlyingSword) {
                InsertDraw(0,card);
                PlacePlayedMark(Deck,0);
            } else if(card==Card.TenSteps && !target.Alive) {
                PlacePlayedMark(Hand,Hand.Count);
                Hand.Add(card);
                DiscountAt(Hand.Count-1,BaseCost(card));
            } else {
                if(IsSwordAttack(card) && SwordChimeActive && ++ChimeCount==3) {
                    ChimeCount=0;
                    Draw(1);
                }
                if(PlayRules(card).Exhaust) { PlacePlayedMark(Exhausted,Exhausted.Count); ExhaustCard(card); }
                else {
                    if(IsAttack(card)) lastAttackIndex=Discard.Count;
                    PlacePlayedMark(Discard,Discard.Count);
                    Discard.Add(card);
                    HandMoved?.Invoke(HandMove.PlayedDiscard,-1,card);
                }
            }
            if(target!=null && RepeatReady(card)) {
                repeaterUsed=true;
                if(target.Alive && !Cleared && Health>0) ApplyHit(target,10);
            }
            DeliverOrders();
            if(IsForestStrike(card)) {
                Discard.Add(Card.FreeForestStrike);
                CardsGeneratedOrExhausted?.Invoke(Card.FreeForestStrike,CardDestination.Discard,1);
            }
            if(Health==0) Finish(Phase.Overrun);
            else if(ObjectiveMet() || Withdrew) Finish(Phase.Held);
            else if(Yiling) { OpenRoad(); DeliverConvoy(); }
        }

        public bool Play(int index,Enemy target=null,int discardIndex=-1)
        {
            if(!Commit(index,target,discardIndex)) return false;
            Resolve();
            return true;
        }

        public void ChangeFormationBonus(int delta) => formationBonus+=delta;
        public void ChangeMorale(int delta) => morale+=delta;
        static int Adjust(int value,int points) => (int)Math.Min(int.MaxValue,Math.Max(0L,(long)value+points));
        int GuardFor(int units) => Points(Adjust(units,FormationBonus));
        internal int GuardBase => StrongerGuard(RulesVersion) ? 2*Scale : Scale;
        public int GuardValue => StrongerGuard(RulesVersion) ? BaseTwoGuard : BaseOneGuard;
        internal int SheatheGuard => BaseOneGuard;
        internal int BowGuardBase => Campaign.HasSkirmishBalance(RulesVersion) ? 2*Scale : Scale;
        public int BowGuardValue => Campaign.HasSkirmishBalance(RulesVersion) ? BaseTwoGuard : BaseOneGuard;
        public int ShieldGuardValue => GuardLocked ? 0 : GuardFor(3);
        public int CoverGuard => GuardLocked ? 0 : GuardFor(Distance);
        internal int DesperateGuard => RevisedCards ? BaseTwoGuard : 0;
        public int SpikeGuard => BaseTwoGuard;
        public int ReformGuard => BaseTwoGuard;
        int BaseOneGuard => GuardLocked ? 0 : GuardFor(1);
        int BaseTwoGuard => GuardLocked ? 0 : GuardFor(2);
        public int ShieldCrashPower => Damage(ShieldSquadDamage,null,0,squad:true);
        public int SideBySideGuard => GuardLocked || ShieldCount==0 ? 0 : GuardFor(2*ShieldCount);
        public int ReformDistance => BonusActive(Card.ReformRanks) ? DistanceAfterGain(1)-Distance : 0;
        public int RaidGrain => BonusActive(Card.GrainRaid) ? 2 : 1;
        public int CourierDraw => BonusActive(Card.Courier) ? 3 : 1;
        public int MountedGuardValue => GuardLocked ? 0 : GuardFor(2+CavalryCount);
        public int StrongholdGuard => GuardLocked ? 0 : GuardFor(5);

        // Apply per hit, after distance and before fury and guard.
        internal int AttackAtMorale(int value,int stacks) => ApplyMorale(value,Points(stacks),LegacyMorale);
        internal static int ApplyMorale(int value,int points,bool legacy=false)
        {
            if(!legacy || points>=0) return Adjust(value,points);
            // Keep pre-SC26 replays deterministic, including manual takeover.
            return points<=-5 || value<=0 ? 0 : (int)((long)value*(5+points)/5);
        }
        // Previewing a card must not spend fury. Double after morale, before guard.
        public int Damage(int value,Enemy target=null) => Damage(value,target,FuryStacks);
        int Damage(int value,Enemy target,int fury,int? distance=null,bool squad=false) =>
            LimitHit(target,AdjustedDamage(value,target,fury,distance,squad));

        int AdjustedDamage(int value,Enemy target,int fury,int? distance=null,bool squad=false,HandValue detail=null,int bowFury=0)
        {
            if(!squad) {
                value=Adjust(value,FieryAssaultBonus);
                detail?.Step(Card.FieryAssault,value);
                value=Adjust(value,MomentumBonus);
                detail?.Step(Card.ArrowMomentum,value);
                int range=distance ?? Distance;
                if(range==5 && Treasures.Contains(Treasure.IronBow)) value=Adjust(value,3*Scale);
                detail?.Step(Treasure.IronBow,value);
                if(range>=6 && Treasures.Contains(Treasure.GooseArrow)) value=Adjust(value,2*Scale);
                detail?.Step(Treasure.GooseArrow,value);
            }
            long damage=AttackAtMorale(value,Morale);
            detail?.Step("士气",(int)damage);
            detail?.Step(Card.Fury,(int)Math.Min(int.MaxValue,damage<<Math.Min(31,fury-bowFury)));
            detail?.Step(Treasure.YangBow,(int)Math.Min(int.MaxValue,damage<<Math.Min(31,fury)));
            if(!squad && FullDrawReady) fury++;
            damage<<=Math.Min(31,fury);
            detail?.Step(Card.FullDraw,(int)Math.Min(int.MaxValue,damage));
            if(PrecisionReady) detail?.Step(Card.Precision,(int)Math.Min(int.MaxValue,damage+damage/2));
            int result=Status.Modify(damage,target==null ? null : Recipient(target).Status,PrecisionReady);
            detail?.Step("力竭",result);
            return result;
        }

        internal int SwordBaseUnits(Card card,Enemy target=null)
        {
            int power;
            switch(card) {
                case Card.Rainbow: power=6; break;
                case Card.ThroatCut: power=4; break;
                case Card.SplitSky: case Card.TenSteps: power=8; break;
                case Card.ShadowStrike: power=3; break;
                case Card.FatalCut: power=5; break;
                case Card.PierceHeart: power=target?.Status.ExposedRounds>0 ? 4 : 2; break;
                default: power=2; break;
            }
            return power;
        }

        int SingleSwordPower(Card card,Enemy target)
        {
            int power=SwordBaseUnits(card,target);
            int factor=card==Card.SplitSky ? 3 : card==Card.ThroatCut ? 2 : 1;
            return (int)Math.Min(int.MaxValue,(power+(long)SwordIntent*factor)*Scale);
        }
        internal int SingleSwordDamage(Card card,Enemy target=null) => Damage(SingleSwordPower(card,target),target);

        internal int SwordHitBase(Card card) => (IsForestStrike(card) ? ForestHit : card==Card.SwordWave ? SwordWaveHit : 1)*Scale;

        // Round status and morale once for the entire card. Fury affects the first blade only.
        public void SwordHits(Card card,Enemy target,out int first,out int second)
        {
            int total=AdjustedDamage(2*SwordHitBase(card),target,0);
            second=total/2;
            first=LimitHit(target,(int)Math.Min(int.MaxValue,(long)Adjust(total-second,Points(SwordIntent))<<Math.Min(31,FuryStacks)));
            second=LimitHit(target,second);
        }

        public void DoubleShotHits(Enemy target,out int first,out int second)
        {
            first=ArrowDamage(Card.DoubleShot,target);
            second=SecondArrowDamage(target,first,null);
        }
        int SecondArrowDamage(Enemy target,int first,HandValue detail)
        {
            int next=KeepAttackDistance ? Distance : Math.Max(0,Distance-1);
            if(!KeepAttackDistance && Distance==1 && !BootsUsed && Treasures.Contains(Treasure.FeatherBoots)) next=2;
            // The first arrow spends distance before the second, even when boots restore it.
            bool spent=Distance>0 && !KeepAttackDistance;
            int power=(FieryAssaultActive && spent ? 3 : 2)*Scale;
            detail?.Step(Card.FieryAssault,power);
            return LimitHit(target,AdjustedDamage(power,target,first>0?0:FuryStacks,next,detail:detail));
        }

        // Full attack before guard. Only the first positive hit can spend fury.
        public int VolleyDamage(Card card,Enemy target=null) => VolleyDamage(card,target,FuryStacks);
        int VolleyDamage(Card card,Enemy target,int fury) => Damage(VolleyBase(card),target,fury+PowerFury(card));

        internal int FollowUpDamage(int power,Enemy target) => Damage(power,target,0);
        internal int CounterDamage(int power) => Damage(power,null,0,squad:true);

        int OrderPower(Card card)
        {
            bool elite=card==Card.IronTorrent || (!tallyUsed && Treasures.Contains(Treasure.TigerTally));
            return Adjust(ScaledDistance(elite ? 2 : 1),veterans);
        }
        internal int OrderHits(Card card) => card==Card.IronTorrent ? (NoRecruit?CavalryCount:RiderCapacity) : 2;

        // Use the same target for all ordered hits, without spending first-hit bonuses.
        void AddSquadHits(int basis,int power,int count,Enemy target,ref int initial,ref int current)
        {
            for(int i=0;i<count;i++) {
                initial=Adjust(initial,basis);
                current=Adjust(current,Damage(power,target,current==0?FuryStacks:0,squad:true));
            }
        }

        internal void SquadPreview(Card card,out int initial,out int current,Enemy target=null)
        {
            initial=card==Card.MassCharge ? ChargePower(card,false) : 0;
            current=card==Card.MassCharge ? Damage(ChargePower(card),target) : 0;
            if(IsSquadOrder(card))
                AddSquadHits(ScaledDistance(card==Card.IronTorrent?2:1),OrderPower(card),OrderHits(card),target,ref initial,ref current);
            else foreach(var rider in Riders)
                AddSquadHits(rider.Shield?ShieldSquadDamage:ScaledDistance(rider.Multiplier),SquadPower(rider),RiderStrikes(rider,card),target,ref initial,ref current);
        }

        // Long press has no aimed target. Attribute each change in resolution order,
        // including rounding each blade and applying first-hit bonuses only once.
        internal HandValue ExplainHandValue(Card card,string stat,int basis,int result,int? firstHit=null)
        {
            var value=new HandValue(stat,basis);
            if(stat=="防御") {
                if(card==Card.MountedGuard) value.Step("骑兵",basis+Points(CavalryCount));
                if(card==Card.LoneGuard && Lone) value.Step("孤骑",5*Scale);
                if(card==Card.BackToWater && Health<=HealthLimit/2) value.Step(card,8*Scale);
                value.Step(GuardLocked?"先锋":FormationLabel,result);
            } else if(stat=="反击") {
                if(card==Card.DesperateCounter) value.Step(card,DesperatePower);
                AdjustedDamage(value.Value,null,0,squad:true,detail:value);
            } else if(IsSwordAttack(card)) {
                var pair=new HandValue(stat,2*basis);
                AdjustedDamage(pair.Basis,null,0,detail:pair);
                int total=pair.Basis;
                foreach(var step in pair.Changes) {
                    total+=step.delta;
                    value.Step(step.source,firstHit.HasValue ? total/2 : total-total/2);
                }
                if(!firstHit.HasValue) {
                    value.Step("剑意",Adjust(value.Value,Points(SwordIntent)));
                    value.Step(Card.Fury,result);
                }
            } else if(firstHit.HasValue && card==Card.DoubleShot) {
                SecondArrowDamage(null,firstHit.Value,value);
            } else if(card==Card.MassCharge || IsSquadOrder(card) || card==Card.Elite || card==Card.ShieldAdvance || card==Card.ShieldCrash) {
                ExplainSquad(card,value);
            } else {
                if(SingleSword(card) || card==Card.SwordStorm) value.Step("剑意",SingleSwordPower(card,null));
                if(IsBowAttack(card)) {
                    value.Step(card,BowBase(card));
                    value.Step("弓力",ArrowPower(card));
                }
                if(IsVolley(card)) value.Step(card,VolleyBase(card));
                if(card==Card.Counter) value.Step(card,CounterBase);
                if(card==Card.CoveredStrike) value.Step("盾兵",CoveredStrikeBase);
                if(card==Card.LoneStrike) value.Step("孤骑",NewAttackBase(card));
                if(IsCharge(card)) ChargePower(card,true,value);
                if(!firstHit.HasValue && (IsCharge(card) || card==Card.Counter || card==Card.Strike || IsCavalrySchool(card)))
                    value.Step(Card.LoneStand,Adjust(value.Value,SoloBonus));
                int bowFury=PowerFury(card);
                AdjustedDamage(value.Value,null,firstHit.HasValue?0:FuryStacks+bowFury,detail:value,bowFury:bowFury);
            }
            return value;
        }

        void ExplainSquad(Card card,HandValue value)
        {
            int total=0;
            var changes=new Dictionary<string,long>();
            void HitBreakdown(int basis,int power,bool commander=false) {
                var hit=new HandValue("伤害",basis);
                if(commander) hit.Step(Card.LoneStand,power);
                else {
                    if(card==Card.RaidSquad && !tallyUsed && Treasures.Contains(Treasure.TigerTally))
                        hit.Step(Treasure.TigerTally,ScaledDistance(2));
                    hit.Step(Card.Veterans,power);
                }
                total=Adjust(total,AdjustedDamage(power,null,total==0?FuryStacks:0,squad:!commander,detail:hit));
                foreach(var step in hit.Changes) {
                    changes.TryGetValue(step.source,out long amount);
                    changes[step.source]=amount+step.delta;
                }
            }
            if(card==Card.MassCharge) HitBreakdown(ChargePower(card,false),ChargePower(card),true);
            if(IsSquadOrder(card)) {
                for(int i=0;i<OrderHits(card);i++) HitBreakdown(ScaledDistance(card==Card.IronTorrent?2:1),OrderPower(card));
            } else foreach(var rider in Riders)
                for(int i=0;i<RiderStrikes(rider,card);i++)
                    HitBreakdown(rider.Shield?ShieldSquadDamage:ScaledDistance(rider.Multiplier),SquadPower(rider));
            foreach(var change in changes)
                value.Step(change.Key,(int)Math.Max(0,Math.Min(int.MaxValue,value.Value+change.Value)));
        }

        // Full attack before guard. Only the first positive hit can spend fury.
        public int PreviewAttack(Card card,Enemy target)
        {
            int damage=PreviewCardDamage(card,target);
            if(target==null || !target.Alive || !RepeatReady(card) || damage>=target.Guard+target.Health) return damage;
            return Adjust(damage,LimitHit(target,10));
        }
        int PreviewCardDamage(Card card,Enemy target)
        {
            if(card==Card.BreakRanks) return target?.Alive==true ? LimitHit(target,Guard/2) : 0;
            if(card==Card.Flood) return LimitHit(target,FloodDamage);
            if(card==Card.ShieldCrash) {
                if(target==null || !target.Alive || ShieldCount==0) return 0;
                int fury=FuryStacks;
                foreach(var enemy in Enemies) {
                    if(!enemy.Alive) continue;
                    int first=Damage(ShieldSquadDamage,enemy,fury,squad:true);
                    if(enemy==target) return (int)Math.Min(int.MaxValue,first+
                        (long)(ShieldCount-1)*Damage(ShieldSquadDamage,enemy,0,squad:true));
                    if(first>0) fury=0;
                }
                return 0;
            }
            if(card==Card.SweepCharge) {
                bool first=true;
                foreach(var enemy in Enemies) if(enemy!=Boss && enemy.Alive) {
                    if(enemy==target) return Damage(ChargePower(card)-(first ? 0 : SoloBonus),target,first ? FuryStacks : 0);
                    first=false;
                }
                return 0;
            }
            if(IsVolley(card)) {
                // Preview in formation order. Precision covers the volley, fury only the first positive hit.
                int fury=FuryStacks;
                foreach(var enemy in Enemies) {
                    if(!enemy.Alive) continue;
                    int hit=VolleyDamage(card,enemy,fury);
                    if(enemy==target) return hit;
                    if(hit>0) fury=0;
                }
                return 0;
            }
            if(!IsAttack(card) || !CanTarget(card,target)) return 0;
            if(card==Card.DoubleShot) {
                DoubleShotHits(target,out int first,out int second);
                return Adjust(first,second);
            }
            if(SingleSword(card)) {
                int hit=SingleSwordDamage(card,target);
                return TenBladesActive && BladeCount==9 && hit>0 ? Adjust(hit,LimitHit(target,10*Scale)) : hit;
            }
            if(IsBowAttack(card)) return ArrowDamage(card,target);
            if(card==Card.Overlord) return Damage(8*Scale,target);
            if(card==Card.Strike) return Damage(StrikePower+SoloBonus,target);
            if(IsSquadOrder(card)) {
                int value=OrderPower(card);
                int hits=OrderHits(card);
                return hits<=0 ? 0 : (int)Math.Min(int.MaxValue,Damage(value,target,FuryStacks,squad:true)+
                    (long)(hits-1)*Damage(value,target,0,squad:true));
            }
            if(IsCavalrySchool(card) && !IsCharge(card)) {
                int power=NewAttackBase(card);
                return (int)Math.Min(int.MaxValue,Damage(power+SoloBonus,target)+
                    (card==Card.RideShoot ? (long)(DistanceCost(card)-1)*Damage(power,target,0) : 0L));
            }
            if(card==Card.DefyDeath) return LimitHit(target,MissingLife);
            if(card==Card.ShieldStrike) return Damage(ShieldPower,target);
            if(card==Card.CoveredStrike) return Damage(CoveredStrikeBase,target);
            if(card==Card.ShieldBash || card==Card.GuardAssault) return LimitHit(target,Guard);
            if(IsSwordAttack(card)) {
                SwordHits(card,target,out int first,out int second);
                int more=SwordHitsFor(card)-1;
                int hits=(first>0 ? 1 : 0)+(second>0 ? more : 0);
                int finish=TenBladesActive ? (BladeCount+hits)/10 : 0;
                return (int)Math.Min(int.MaxValue,first+(long)second*more+(long)LimitHit(target,10*Scale)*finish);
            }
            if(card==Card.Counter) return Damage(CounterBase+SoloBonus,target);
            if(IsCharge(card) && card!=Card.MassCharge) return Damage(ChargePower(card),target);
            long total=card==Card.MassCharge ? Damage(ChargePower(card),target) : 0;
            foreach(var rider in Riders) {
                int strikes=RiderStrikes(rider,card);
                for(int i=0;i<strikes;i++)
                    total+=Damage(SquadPower(rider),target,total==0 ? FuryStacks : 0);
            }
            return (int)Math.Min(int.MaxValue,total);
        }
        public bool BonusActive(Card card) => CardInfo(card,RulesVersion).BonusActive(this);
        internal int CounterInitial => (RevisedCards ? 2 : 1)*Scale;
        internal int CounterBonus => (RevisedCards ? 3 : 2)*Scale;
        public int CounterBase => CounterInitial+(GainedDistance ? CounterBonus : 0);
        // Repeated doublings can exceed a signed int even in a single battle.
        int ScaledDistance(int multiplier) => (int)Math.Min(int.MaxValue,(long)Distance*multiplier*Scale);
        public int ChargeBase => ScaledDistance(ChargeMultiplier(Card.Charge));
        void Defend() => Guard=Adjust(Guard,GuardValue);
        int WindBonus(int value) => value<=0 ? 0 : Math.Min(Adjust(Wind,SwiftWindActive && !GainedDistance ? 2 : 0),Math.Max(0,int.MaxValue-Distance-value));
        public int DistanceAfterGain(int value) => DistanceAfterGain(value,null);
        internal int DistanceAfterGain(int value,HandValue detail)
        {
            int gain=Math.Min(value,int.MaxValue-Distance);
            detail?.Step("距离上限",gain);
            gain+=WindBonus(value);
            detail?.Step(Card.Wind,gain);
            if(value>0 && !redHareUsed && Treasures.Contains(Treasure.RedHare))
                gain=(int)Math.Min(int.MaxValue-Distance,(long)gain+3);
            detail?.Step(Treasure.RedHare,gain);
            return Distance+gain;
        }
        // A reset can enter range without granting the benefits of gaining or spending distance.
        void SetDistance(int next)
        {
            bool wasInRange=InArrowRange;
            Distance=next;
            if(!wasInRange && InArrowRange && !EnteredRangeThisTurn) {
                EnteredRangeThisTurn=true;
                if(UnerringActive) Draw(2);
            }
        }
        void GainDistance(int value)
        {
            int next=DistanceAfterGain(value);
            if(next<=Distance) return;
            int gain=next-Distance;
            if(RetreatGuardStacks>0 && !GuardLocked)
                Guard=Adjust(Guard,(int)Math.Min(int.MaxValue,(long)Points(gain)*RetreatGuardStacks));
            bool quiver=!GainedDistance && Treasures.Contains(Treasure.Quiver);
            if(!GainedDistance && LightningRideActive) grain++;
            bool complete=FlowActive && LostDistance && !GainedDistance;
            GainedDistance=true;
            SetDistance(next);
            if(Treasures.Contains(Treasure.RedHare)) redHareUsed=true;
            if(!Archer && !Infantry && !Shield) {
                Maneuver();
                for(int i=0;i<harass && !Cleared;i++) FixedRaid(2);
            }
            if(complete) Draw(2);
            if(quiver) Draw(1);
            if(WindDrawsLeft>0 && Hand.Count<HandLimit && (Deck.Count>0 || Discard.Count>0)) {
                WindDrawsLeft--;
                Draw(1);
            }
        }
        Enemy RandomLivingEnemy(Enemy except=null)
        {
            int alive=0;
            foreach(var enemy in Enemies) if(enemy.Alive && Recipient(enemy)!=except) alive++;
            if(alive==0 && except!=null) return null;
            int pick=random.Next(alive);
            foreach(var enemy in Enemies) if(enemy.Alive && Recipient(enemy)!=except && pick--==0) return enemy;
            throw new InvalidOperationException("No living enemy");
        }

        void LoseDistance(int amount,bool spent=true)
        {
            int lost=Math.Min(amount,Distance);
            if(lost<=0) return;
            SetDistance(Distance-lost);
            if(!Archer && !Infantry && !Shield) Maneuver();
            bool complete=FlowActive && GainedDistance && !LostDistance;
            LostDistance=true;
            if(complete) Draw(2);
            if(spent && FieryAssaultActive) FieryAssaultBonus=Adjust(FieryAssaultBonus,Points(lost));
            if(RoamDrawsLeft>0 && Hand.Count<HandLimit && (Deck.Count>0 || Discard.Count>0)) {
                RoamDrawsLeft--;
                Draw(1);
            }
            for(long n=(long)lost*PursuitStacks;n>0 && !Cleared;n--) ApplyHit(RandomLivingEnemy(),Scale);
            if(Distance==0 && !BootsUsed && Treasures.Contains(Treasure.FeatherBoots)) {
                BootsUsed=true;
                GainDistance(2);
            }
        }

        void Hit(Enemy target,int value,bool bypassProtection=false,bool ignoreGuard=false,bool squad=false)
        {
            if(!target.Alive || (!bypassProtection && target==Boss && BossProtected)) return;
            int damage=Damage(value,target,FuryStacks,squad:squad);
            if(damage==0) return;
            FuryStacks=0;
            ApplyHit(target,damage,ignoreGuard);
        }

        // Only actual contacts reach the renderer. Guard expiry and passive stat
        // changes must not produce the same reaction as a blow.
        internal event Action<Enemy,int,int> HitLanded;

        // A guarded hit still lands. An evaded or cancelled attack earns no sword progress.
        bool ApplyHit(Enemy target,int damage,bool ignoreGuard=false,bool lastStrike=false)
        {
            if(!target.Alive || (!lastStrike && Health==0 && (ScriptedEncounter || Bandits && NewOrders))) return false;
            target=Recipient(target);
            if(damage>0 && target.TryEvade()) return false;
            target.Fortifying=false;
            // Fixed damage, piercing hits, retaliation and procs also pass through here.
            damage=LimitHit(target,damage);
            int blocked=ignoreGuard ? 0 : Math.Min(target.Guard,damage);
            target.Guard-=blocked;
            if(damage>0) HitLanded?.Invoke(target,damage-blocked,blocked);
            if(FinalBoss) {
                // No finite health pool. The same post-mitigation contact covers allies and reactions.
                FinalDamage+=Math.Max(0,damage-blocked);
                return true;
            }
            target.Health=Math.Max(0,target.Health-(damage-blocked));
            if(ScriptedEncounter && damage>0) EncounterHit(target,damage>blocked);
            if(!target.Alive && target.IsWolf && NewOrders) {
                int survivors=0;
                foreach(var ally in Enemies) if(ally.Alive) survivors++;
                if(!LastWolfPounces || survivors==1)
                    foreach(var ally in Enemies) if(ally.Alive) ally.AllyFell();
            }
            if(damage>0 && Health>0 && target.Counter())
                ReceiveStrike(Scale,false,out _,source:target.Name+"反击");
            if(!target.Alive && !killedThisTurn) {
                killedThisTurn=true;
                if(PerfectAimActive) { Draw(2); grain++; }
                if(Treasures.Contains(Treasure.ArmyLance)) Draw(1);
                if(breakthrough) {
                    grain++;
                    if(charging) deferredAdvance=true;
                    else GainDistance(2);
                }
            }
            if(Bitiguan && target==Center && !target.Alive) ridgeRound=Round;
            if(!target.Alive && target.Slot!=Slot.Boss && !SaberUsed && Treasures.Contains(Treasure.GeshuSaber)) {
                SaberUsed=true;
                grain++;
                if(!GuardLocked) Guard=Adjust(Guard,2*Scale);
            }
            return true;
        }

        int SquadPower(Rider rider) => rider.Shield ? ShieldSquadDamage : Adjust(ScaledDistance(rider.Multiplier),veterans);

        internal int RiderStrikes(Rider rider,Card? card)
        {
            // A card can order a fresh squad without changing its automatic attack timing.
            if(card==Card.ShieldAdvance || card==Card.ShieldCrash) return rider.Shield ? 1 : 0;
            if(rider.Shield && (card.HasValue || !LegacyShieldAttack)) return 0;
            if(rider.JustSummoned && (card==null || !Campaign.CanCommandRecruits(RulesVersion))) return 0;
            if(card==Card.RaidSquad) return Riders.Count>0 && rider==Riders[Riders.Count-1] ? 2 : 0;
            if(card==null || card==Card.MassCharge || card==Card.IronTorrent) return 1;
            if(card==Card.Elite && (rider.Elite || AllRidersStrikeTwice(RulesVersion))) return 2;
            return 0;
        }

        // Only automatic opening attacks can pick a new foe between squads.
        // A targeted card keeps its single target even when the first hit kills it.
        void SquadAttack(Card? card=null,Enemy selected=null)
        {
            LastRiderDamage=0;
            Array.Clear(RiderImpacts,0,RiderImpacts.Length);
            if(selected==null) Array.Clear(OpeningTargets,0,OpeningTargets.Length);
            // A parry may remove the first squad mid-volley. Retain each original file once.
            IReadOnlyList<Rider> line=(Bandits && NewOrders || Special==Encounter.Spears || Special==Encounter.Decoy) && Riders.Count>0 ? (IReadOnlyList<Rider>)Riders.ToArray() : Riders;
            for(int i=0;i<line.Count && !Cleared;i++) {
                var rider=line[i];
                if(rider.Life<=0) continue;
                int strikes=RiderStrikes(rider,card);
                if(strikes==0) continue;
                if(card==Card.ShieldCrash) {
                    foreach(var enemy in Enemies) if(rider.Life>0 && enemy.Alive) SquadHit(rider,enemy,true);
                    continue;
                }
                Enemy target=selected;
                if(target==null) {
                    target=Enemies[RiderFile(i)];
                    if(!target.Alive) target=FrontTarget;
                    OpeningTargets[i]=Recipient(target).Slot;
                }
                for(int strike=0;strike<strikes && rider.Life>0;strike++) SquadHit(rider,target,false);
            }
        }

        void SquadHit(Rider rider,Enemy target,bool bypassProtection)
        {
            target=Recipient(target);
            int hp=target.Health, guard=target.Guard;
            long score=FinalDamage;
            Hit(target,SquadPower(rider),bypassProtection:bypassProtection,squad:true);
            int lost=FinalBoss ? (int)(FinalDamage-score) : hp-target.Health;
            if(lost==0 && guard==target.Guard) return;
            ref RiderImpact impact=ref RiderImpacts[(int)target.Slot];
            impact.Hits++;
            impact.Lost+=lost;
            impact.Blocked+=guard-target.Guard;
            LastRiderDamage+=lost+guard-target.Guard;
        }

        void ApplyPenalty(Buff buff,int sign)
        {
            if(buff.Penalty==0) return;
            foreach(var enemy in Enemies)
                if(buff.Target==null || buff.Target==enemy) enemy.Morale+=sign*buff.Penalty;
        }

        void Boost(int ally,int penalty,int turns,Enemy target=null)
        {
            var buff=new Buff { Ally=ally, Penalty=penalty, Turns=turns, Target=target };
            ChangeMorale(ally);
            ApplyPenalty(buff,1);
            buffs.Add(buff);
        }

        void TickBuffs()
        {
            for(int i=buffs.Count-1;i>=0;i--) {
                var buff=buffs[i];
                if(--buff.Turns>0) { buffs[i]=buff; continue; }
                ChangeMorale(-buff.Ally);
                ApplyPenalty(buff,-1);
                buffs.RemoveAt(i);
            }
        }

        public bool AddKit(Kit kit)
        {
            if(Bag.Count>=BagCapacity) return false;
            Bag.Add(kit);
            return true;
        }

        public bool UseKit(int index,int discardIndex=-1)
        {
            if(State!=Phase.Command || BetweenAttacks || Pending.HasValue || index<0 || index>=Bag.Count) return false;
            if(Bag[index]!=Kit.BrickForJade && discardIndex!=-1) return false;
            Kit kit=Bag[index];
            switch(kit) {
                case Kit.Rations: grain++; break;
                case Kit.Medicine: Health=Math.Min(HealthLimit,Health+MedicineHealing(RulesVersion)); break;
                case Kit.Smoke: GainDistance(1); break;
                case Kit.Windfall: break; // Free the consumed slot before rolling replacements.
                case Kit.LastStand:
                    Draw(3);
                    grain+=3;
                    Boost(3,0,1);
                    NextGrainPenalty++;
                    break;
                case Kit.Retain: RetainHand=true; break;
                case Kit.Prepared: turnFormation+=5; break;
                case Kit.Feint: BypassCenter=true; break;
                case Kit.BrickForJade:
                    if(discardIndex<0 || discardIndex>=Hand.Count) return false;
                    DiscardAt(discardIndex);
                    DeliverOrders();
                    Draw(3);
                    break;
                default: return false;
            }
            history.Append(new RunAction('K',index,discardIndex));
            campaign?.ConsumeSupply(index);
            if(Health==0) Finish(Phase.Overrun);
            else if(ObjectiveMet()) Finish(Phase.Held);
            else if(Yiling) DeliverConvoy();
            Bag.RemoveAt(index);
            KitResult=KitDescription(kit,RulesVersion);
            if(kit==Kit.Windfall) {
                Kit first=RollOtherKit(), second=RollOtherKit();
                AddGeneratedKit(first);
                KitResult="获得"+KitNames[(int)first]+(AddGeneratedKit(second) ? "、"+KitNames[(int)second] : " · 袋满未收下"+KitNames[(int)second]);
            }
            return true;
        }

        Kit RollOtherKit()
        {
            if(campaign!=null && Campaign.HasItemProgress(RulesVersion)) return campaign.RollKit(random,true);
            int id=random.Next(KitNames.Length-1);
            return (Kit)(id>=(int)Kit.Windfall ? id+1 : id);
        }

        bool AddGeneratedKit(Kit kit)
        {
            if(!AddKit(kit)) return false;
            campaign?.CarryKit(kit);
            return true;
        }

        bool OpeningTurn => Round==1 && !IsExtraTurn;
        bool caltropsReady;
        public bool MirrorReady { get; private set; }
        int preventedThisRound;

        public void Acquire(Treasure item)
        {
            if((IsCavalryTreasure(item) && (Archer || Shield || Infantry || campaign?.CavalryArts==false)) || (IsArcherTreasure(item) && !Archer) || Treasures.Contains(item)) return;
            Treasures.Add(item);
            if(item==Treasure.Seal) ChangeFormationBonus(1);
            if(item==Treasure.Bow) ChangeMorale(1);
            if(item==Treasure.HeartMirror) MirrorReady=true;
            if(!OpeningTurn) return;
            if(item==Treasure.VanguardDrum) Boost(1,0,1);
            if(item==Treasure.FormationChart) turnFormation++;
            if(item==Treasure.Caltrops) caltropsReady=true;
        }

        // The animated turn shows the guard before the first enemy starts moving.
        // Unanimated replay reaches the same one-shot step at first contact.
        internal bool DeployCaltrops()
        {
            if(!caltropsReady || State!=Phase.Command || Pending.HasValue) return false;
            caltropsReady=false;
            if(GuardLocked) return false;
            Guard=Adjust(Guard,5*Scale);
            return true;
        }

        public bool QingyeOnTop => RulesVersion=="SC9";

        void Steal()
        {
            // Sample cards, not piles. Unplayed cards are still in hand at contact.
            int count=Deck.Count+Discard.Count;
            if(count==0) return;
            int index=random.Next(count);
            var pile=Deck;
            if(index>=Deck.Count) {
                index-=Deck.Count;
                pile=Discard;
            }
            stolenInnate=IsInnate(pile,index) && !IsTempInnate(pile,index);
            stolenRetained=IsRetained(pile,index);
            if(IsTempInnate(pile,index)) stolenOrder=MarkAt(pile,index).OriginalSlot;
            MoveMark(pile,index);
            StolenCard=pile[index];
            pile.RemoveAt(index);
            Boss.EscapeRounds=EscapeDelay;
        }

        void ExhaustCard(Card card)
        {
            Exhausted.Add(card);
            CardsGeneratedOrExhausted?.Invoke(card,CardDestination.Exhausted,1);
        }

        internal enum CardDestination { Draw, Exhausted, Discard }
        internal event Action<Card,CardDestination,int> CardsGeneratedOrExhausted;

        void GenerateDrawCards(Card card,int count=1,bool onTop=false)
        {
            for(int i=0;i<count;i++) {
                // The top is the end of the list. Random inserts roll once per card.
                int slot=Deck.Count==0 || onTop ? Deck.Count : random.Next(Deck.Count+1);
                InsertDraw(slot,card);
            }
            CardsGeneratedOrExhausted?.Invoke(card,CardDestination.Draw,count);
        }

        int Blockable(int hit,bool piercing) => Math.Min(Guard,Math.Max(0,hit-(piercing?Scale:0)));
        public int Blockable(Enemy attacker) => Blockable(attacker.HitDamage,attacker.Piercing);

        bool previewDraw;
        public bool ZhaoTokenUsed { get; private set; }
        // Life costs bypass guard, troops and on-hit ailments.
        public int LifeLost { get; private set; }
        public int FatalLoss { get; private set; }
        public int FatalDamage { get; private set; }
        public string FatalSource { get; private set; }
        void LoseLife(int amount,string source="出牌耗血")
        {
            int lost=Math.Min(Health,amount);
            if(lost<=0) return;
            Health-=lost;
            LifeLost+=lost;
            // Resolve the last strike before spending a separate rescue. A preview must never hit real enemies.
            if(Health==0 && !LegacyUsed && !previewDraw && Boss.Alive && !Executing &&
               Treasures.Contains(Treasure.LegacyOfXiang)) {
                LegacyUsed=true;
                ApplyHit(Boss,100,lastStrike:true);
                if(Cleared && !(Wujiang && !PursuersHere)) Health=1;
                Report+=Health==1?" 霸王遗志击退主将，保留 1 生命。":" 霸王遗志反击主将。";
            }
            if(Health==0 && CanRevive) {
                Health=1;
                UnyieldingReady=false;
                Revived=RevivalProtection=true;
            } else if(Health==0 && WineReady) {
                Health=WineLife;
                WineUsed=true;
                if(!previewDraw) campaign.FamilyWine=false;
                Report+=$" 家酿救命，生命恢复至 {Health}。";
            }
            if(Health==0) { FatalSource=source; FatalLoss=lost; FatalDamage=amount; }
            if(MoralePerLoss>0) ChangeMorale(MoralePerLoss);
            if(GuardPerLife>0 && !GuardLocked) Guard=Adjust(Guard,GuardPerLife*lost);
            if(!BannerUsed && Health>0 && Health<=HealthLimit/2 && Treasures.Contains(Treasure.LastBanner)) {
                BannerUsed=true;
                if(!GuardLocked) Guard=Adjust(Guard,50);
                ChangeMorale(2);
            }
            if(!ZhaoTokenUsed && Health>0 && Health<=HealthLimit/2 && Treasures.Contains(Treasure.ZhaoToken)) {
                ZhaoTokenUsed=true;
                if(!GuardLocked) Guard=Adjust(Guard,50);
                Draw(2);
            }
            if(!wuzhuiUsed && Health>0 && Health<=HealthLimit/2 && Treasures.Contains(Treasure.Wuzhui)) {
                wuzhuiUsed=true;
                horseGrain=2;
                GainDistance(3);
            }
            if(!previewDraw && !whistleLocked && !WhistleUsed && Health>0 && Health<=HealthLimit/2 && Treasures.Contains(Treasure.RavenWhistle)) {
                WhistleUsed=true;
                if(Boss.Alive) ApplyHit(Boss,10*Scale);
                foreach(var unit in Enemies) if(unit.Alive) unit.Status.Expose(2);
            }
        }

        Card? TakeHit(Enemy attacker,out int fullyBlocked)
        {
            fullyBlocked=0;
            if(attacker.Diverted) {
                if(attacker.Capturing) {
                    EmperorLife=Math.Max(0,EmperorLife-attacker.HitDamage);
                    if(EmperorLife==0) WithdrawAlly(BattleAlly.Emperor);
                }
                else RaidCamp(attacker.HitDamage);
                return null;
            }
            if(attacker.TargetsXiang || attacker.SweepsXiang) {
                bool single=attacker.TargetsXiang;
                HurtXiang(single ? attacker.HitDamage : attacker.Status.Modify(AttackAtMorale(attacker.Power,attacker.Morale),null));
                if(single) return null;
            }
            if(attacker.TargetsHuan) {
                HuanLife=Math.Max(0,HuanLife-attacker.HitDamage);
                if(HuanLife==0) WithdrawAlly(BattleAlly.Huan);
                return null;
            }
            if(!ReceiveStrike(attacker.HitDamage,attacker.Piercing,out fullyBlocked,attacker.Harassing,attacker.Name)) return null;
            if(Cleared) return null;
            // Only the ordinary bear swipe and tiger bite inflict ailments.
            if(attacker.IsBear && attacker.Order!=EnemyOrder.Heavy && !Stunned && Health>0) stunNextTurn=true;
            if(attacker.IsThief) Steal();
            if(attacker.Biting) {
                GenerateDrawCards(Card.Wound,2);
                return Card.Wound;
            }
            if(!attacker.ScorchedEarth) return null;
            GenerateDrawCards(Card.Qingye,onTop:QingyeOnTop);
            return Card.Qingye;
        }

        // Fixed parry damage uses ordinary defenses but cannot start another reaction chain.
        bool ReceiveStrike(int hit,bool piercing,out int fullyBlocked,bool harassing=false,string source="敌军反击")
        {
            fullyBlocked=0;
            if(RevivalProtection) return false;
            if(hit>0 && (DodgeAll || Dodges>0)) {
                if(!DodgeAll) Dodges--;
                LastDodged=true;
                if(WanderingActive) DodgeDraw++;
                if(DodgeIntentActive && DodgeRewards<2) {
                    DodgeRewards++;
                    SwordIntent=Adjust(SwordIntent,1);
                }
                return false;
            }
            if(harassing) LoseDistance(1,spent:false);
            int blocked=Blockable(hit,piercing);
            Guard-=blocked;
            blockedThisRound+=blocked;
            int damage=hit-blocked;
            // Only guard can earn a perfect block. Zero damage, troops and immunity do not count.
            if(damage==0) fullyBlocked=blocked;
            if(damage>0 && Trenches>0) {
                Trenches--;
                trenchBlocked+=damage;
                return false;
            }
            if(damage>0 && MirrorReady) {
                MirrorReady=false;
                preventedThisRound=damage;
                return false;
            }
            while(damage>0 && Riders.Count>0) {
                var rider=Riders[0];
                int loss=Math.Min(damage,rider.Life);
                rider.Life-=loss;
                absorbedThisRound+=loss;
                damage-=loss;
                if(rider.Life==0) {
                    Riders.RemoveAt(0);
                    if(rider.Shield && ShieldMoraleOnDeath>0) ChangeMorale(ShieldMoraleOnDeath);
                }
            }
            int wound=Math.Min(Health,damage);
            if(wound==0) return false;
            lostThisRound+=wound;
            LoseLife(damage,source);
            return true;
        }

        void Summon(Enemy caller)
        {
            // Keep slot order stable (center, left, right), even for a slot
            // whose turn is still ahead in the left-to-right action sequence.
            int index=0;
            while(index<(int)Slot.Boss && formation[index].Alive) index++;
            if(index==(int)Slot.Boss) return;
            var unit=caller.IsMarauder ? new Enemy((Slot)index,MarauderHealth,this) :
                new Enemy((Slot)index,wolfHealth);
            unit.EnterBattle(this);
            if(NewOrders && unit.IsWolf) unit.Assign(EnemyRole.Wolf,null);
            unit.JustSummoned=true;
            caller.Called=true;
            if(caller.IsMarauder && MarauderReserves>0) MarauderReserves--;
            foreach(var buff in buffs) if(buff.Target==null) unit.Morale+=buff.Penalty;
            formation[index]=unit;
            SummonedSlot=unit.Slot;
        }

        internal bool BreakCampOrder => Boss.ScorchedEarth && campaign?.CutSupply==true;
        internal bool LimitedMarch => JinGeneral && campaign?.Deadline==true;
        internal int BrokenCount => (Center.Alive?0:1)+(Enemies[(int)Slot.Left].Alive?0:1)+(Enemies[(int)Slot.Right].Alive?0:1);
        internal bool CampsBroken { get; private set; }
        internal bool TimedRetreat { get; private set; }
        // Only check after a complete action, so an area kill still earns the normal victory.
        bool ObjectiveMet()
        {
            if(Cleared) return true;
            if(Health==0 || !BreakCampOrder || Round>3 || BrokenCount!=3) return false;
            CampsBroken=true;
            Report="三营尽破，赵军夜退。";
            return true;
        }

        void Begin()
        {
            State=Phase.Command;
            if(TimedRumor && !IsExtraTurn) {
                if(rumorRelease==Round) {
                    ChangeMorale(1);
                    rumorRelease=0;
                    Report+=" 流言消散，士气 +1。";
                }
                RoutedIntent();
            }
            Stunned=stunNextTurn;
            stunNextTurn=false;
            if(Stunned) Report+=" "+StunNotice+"。";
            CardsPlayedThisTurn=0;
            CombosThisTurn=0;
            TrainingRewards=DodgeRewards=0;
            HoldGroundUsed=false;
            DefendedThisTurn=false;
            Dodges=0;
            DodgeAll=false;
            lastAttackIndex=-1;
            handDiscount=null;
            bool opening=OpeningTurn;
            if(!IsExtraTurn) {
                stirrupUsed=repeaterUsed=false;
                if(Treasures.Contains(Treasure.LastStandFlag) && Health*5<=HealthLimit*2) Boost(3,0,1);
            }
            if(Mobei && !IsExtraTurn) {
                if(Round==(Escort ? 3 : 1)) TryDeployAlly(BattleAlly.Huo);
                if(Round==HuoLastRound+1) WithdrawAlly(BattleAlly.Huo);
            }
            if(NextMoraleBonus>0) {
                Boost(NextMoraleBonus,0,1);
                NextMoraleBonus=0;
            }
            if(ScriptedEncounter && !IsExtraTurn) BeginEncounterRound();
            if(RiverFight && !IsExtraTurn) BeginRiverRound();
            if(opening && campaign?.GrainRaid==true) NextGrainPenalty++;
            if(opening && campaign?.DreamPenalty==true) NextGrainPenalty++;
            if(opening && campaign!=null && !GuardLocked) Guard=Adjust(Guard,campaign.NextArmor);
            if(opening && whistleLocked) Guard=Adjust(Guard,40);
            if(FerryTurns>0) {
                if(!GuardLocked) Guard=Adjust(Guard,30);
                FerryTurns--;
            }
            bool brokenBridge=opening && campaign?.BreakBridge==true;
            if(brokenBridge) foreach(var unit in Enemies) if(unit.Alive) unit.Status.Weaken(1);
            bool lastStand=StandFirmActive && Health<=HealthLimit/4;
            TurnGrain=Math.Max(0,MaxGrain+(!IsExtraTurn && Treasures.Contains(Treasure.BurnBoats)?1:0)+(opening && campaign?.WellWater==true?1:0)+(baidiTurns>0?1:0)-(brokenBridge?1:0)+(opening && campaign?.ProvisionBattles>0?1:0)+horseGrain+nextSwordGrain+(lastStand?1:0)+nextReserve+(Escort?1:0)-(CutOff?2:0)+(opening && Treasures.Contains(Treasure.ImperialToken)?2:0)+(opening && Treasures.Contains(Treasure.SupplyCart)?2:0)-NextGrainPenalty);
            horseGrain=nextSwordGrain=nextReserve=NextGrainPenalty=0;
            int restGains=ChargedThisTurn ? 0 : rested;
            rested=ChargeCount=MovesThisTurn=WindRewards=0;
            shortBowUsed=false;
            grain=TurnGrain;
            if(!IsExtraTurn && (scaledAct>=2 || Boss.ScorchedEarth || LimitedRampart || secondActElite || (thirdActBoss && Tumu))) {
                if(Sc84Balance && Boss.ScorchedEarth && Round>=SortieRound) Boss.Fortifying=false;
                foreach(var unit in Enemies) unit.Morale+=ScheduledMorale(unit,Round);
            }
            killedThisTurn=attackedThisTurn=EnteredRangeThisTurn=false;
            gainedPower=false;
            if(opening && Treasures.Contains(Treasure.SteelBow)) GainPower(3);
            if(SustainedDrawActive) GainPower(2);
            BootsUsed=LostDistance=false;
            GainedDistance=ChargedThisTurn=ChargeKillThisTurn=SpentDistanceThisTurn=PlunderedThisTurn=ForagedThisTurn=false;
            if(Bitiguan && !IsExtraTurn) {
                if(campaign.Advance==BitiOrder.Infantry) Guard+=3*Scale;
                if(opening && !LegacyBiti && campaign.Advance==BitiOrder.Cavalry) ApplyHit(Center,8*Scale);
                if(ridgeRound>0 && Round==ridgeRound+1) {
                    if(LegacyBiti) GainDistance(2);
                    else { TurnGrain+=2; grain+=2; }
                }
            }
            if(Treasures.Contains(Treasure.Saddle)) {
                if(DistanceSaddle) GainDistance(1);
                else Defend(); // Original SC1–SC20 replays.
            }
            if(opening && ParasolLevel>0) {
                if(ParasolLevel==3) foreach(var rider in Riders) rider.Life+=3*Scale;
                SummonSquad();
            }
            if(!IsExtraTurn && ParasolLevel>=2) Guard+=2*Scale;
            for(int i=0;i<restGains;i++) GainDistance(2);
            if(fineSteed) GainDistance(1);
            if(Lone && unityRide) GainDistance(1);
            if(Lone && Treasures.Contains(Treasure.Dilu) && !GuardLocked) Guard=Adjust(Guard,2*Scale);
            if(baidiTurns>0) baidiTurns--;
            if(opening && campaign?.JiangdongBattles>0) {
                foreach(var unit in Enemies) if(unit.Alive) ApplyHit(unit,30);
                Report+=" 江东精兵驰援，全敌各受 30 固定伤害。";
                CheckBreakout();
            }
            if(!IsExtraTurn && Round==3 && Treasures.Contains(Treasure.Artillery)) {
                foreach(var unit in Enemies) {
                    for(int n=0;n<3 && unit.Alive;n++) ApplyHit(unit,4*Scale);
                    if(unit.Alive) unit.Status.Weaken(1);
                }
                Report+=" 神机营三轮齐射，全敌力竭。";
                CheckBreakout();
            }
            if(CannonOrder && Round==3 && !IsExtraTurn && !Cleared) {
                foreach(var unit in Enemies) ApplyHit(unit,8*Scale);
                Report+=$" 炮车齐射，全敌各受 {8*Scale} 点伤害。";
            }
            if(Tumu && !IsExtraTurn) PrepareTumu();
            if(LiMu && !IsExtraTurn) PrepareYianRound();
            HuoImpact=0;
            if(opening && Archer) GainDistance(ArcherDistance+(Treasures.Contains(Treasure.EagleEye)?2:0));
            if(opening && (GuardLocked || Sortie)) GainDistance(3);
            // Reset after opening distance bonuses and before automatic squad attacks.
            if(MountedArcheryActive) SetDistance(ArcherDistance);
            if(AmbushDistance>0) {
                GainDistance(AmbushDistance);
                AmbushDistance=0;
            }
            if(!IsExtraTurn && NoRecruit) GainDistance(1);
            if(opening && Distance>1 && Treasures.Contains(Treasure.HeavyArmor)) Distance=1;
            if(HuoPresent && !IsExtraTurn) {
                HuoDistance+=3;
                if(HuoDistance>=6) {
                    HuoDistance=0;
                    HuoImpact=Math.Min(HuoStrike,Boss.Health);
                    ApplyHit(Boss,HuoStrike);
                    Report+=$" 霍去病直击左贤王，造成 {HuoImpact} 点伤害。";
                }
            }
            foreach(var rider in Riders) rider.JustSummoned=false;
            if(StandFirmActive && Health==1 && !GuardLocked) {
                Guard=Adjust(Guard,5*Scale);
                Report+=$" 死战不退提供 {5*Scale} 点防御。";
            }
            ShieldOpeningGuard=LegacyShieldAttack || GuardLocked ? 0 : ShieldCount*(BulwarkActive ? 3 : 1)*Scale;
            if(ShieldOpeningGuard>0) {
                Guard=Adjust(Guard,ShieldOpeningGuard);
                Report+=$" 盾兵提供 {ShieldOpeningGuard} 点防御。";
            }
            if(opening && !NoRecruit && Riders.Count<RiderCapacity && Treasures.Contains(Treasure.MilitiaRoll))
                SummonSquad(random.Next(2)==0);
            SquadAttack();
            CheckBreakout();
            if(Health==0 && (ScriptedEncounter || Bandits && NewOrders)) { Finish(Phase.Overrun); return; }
            if(LastRiderDamage>0) Report+=$" {(Shield?"援军":"骑兵")}造成 {LastRiderDamage} 点伤害。";
            if(ObjectiveMet()) { Finish(Phase.Held); return; }
            if(opening && Sortie) Hand.Add(Card.BridgeThree);
            // Move a real copy to the top after the normal shuffle. The draw count stays unchanged.
            int guaranteed=0;
            if(opening && marks!=null)
                foreach(var mark in marks) if(mark.Innate && mark.Pile==Deck)
                    SwapDraw(mark.Slot,Deck.Count-1-guaranteed++);
            Card? reserved=campaign?.FamilyLetter;
            if(opening && reserved.HasValue && Deck.Remove(reserved.Value))
                Deck.Add(reserved.Value);
            int extraStarters=opening && LegacyInfantryOpening ?
                (Deck.Contains(Card.InsightStrike)?1:0)+(Deck.Contains(Card.Fervor)?1:0) : 0;
            if(opening && XiangPresent) {
                int reservedCount=Math.Min(Deck.Count,guaranteed+(reserved.HasValue ? 1 : 0));
                int available=Deck.Count-reservedCount;
                InsertDraw(available-random.Next(Math.Min(15-reservedCount,available+1)),Card.Overlord);
            }
            int count=HandSize+(!IsExtraTurn && NoRecruit?1:0)+(opening && Treasures.Contains(Treasure.ForcedMarch)?2:0)+(opening ? campaign?.InitialDraw ?? 0 : 0)+(Lone && unityRide ? 1 : 0)-nightPenalty+extraStarters+DodgeDraw+NextStillDraw+NextBlockDraw+(opening && Treasures.Contains(Treasure.ImperialToken)?2:0)+(opening && Treasures.Contains(Treasure.SixTeachings)?2:0);
            if(EliteDisruption && Round==3 && !IsExtraTurn) {
                if(ScriptedEncounter) count=Math.Max(1,count-1);
                else turnFormation--;
                Report+=" "+EliteDisruptionRule+"。";
            }
            if(guaranteed>0) count=Math.Max(count,guaranteed);
            int beforeDeal=Hand.Count;
            if(Yiling) DrawYiling(count);
            else Draw(count);
            if(opening) OpeningDrawSlots=(1<<Hand.Count)-(1<<beforeDeal);
            if(opening) {
                if(CutOff && campaign.Relief==1) reliefCard=Card.WaterRelief;
                if(CutOff && campaign.Relief==2) reliefCard=Card.Pincer;
                changeWaiting=Treasures.Contains(Treasure.JadeSeal);
            }
            DeliverOrders();
            nightPenalty=DodgeDraw=NextStillDraw=NextBlockDraw=0;
            if(Health==0) Finish(Phase.Overrun);
            else if(ObjectiveMet()) Finish(Phase.Held);
        }

        void PrepareYianRound()
        {
            bool relief=DefendingCamp && Round==6;
            if(DefendingCamp) Guard+=3*Scale;
            if(relief) {
                HuanLife=6*Scale;
                TryDeployAlly(BattleAlly.Huan);
            }
            // Reserves fill both vacant flanks on relief, one every three rounds otherwise.
            if(!relief && (Round==1 || Round%3!=1)) return;
            for(int i=(int)Slot.Left;i<=(int)Slot.Right;i++) {
                if(formation[i].Alive) continue;
                var border=new Enemy((Slot)i,"赵国边骑",8,random);
                border.EnterBattle(this);
                foreach(var buff in buffs) if(buff.Target==null) border.Morale+=buff.Penalty;
                formation[i]=border;
                if(!relief) break;
            }
        }

        public bool Yiling { get; }
        public bool RoadOpen => Yiling && !HasAlly(BattleAlly.ZhaoYun);
        bool LegacySupport => Yiling && !campaign.PairedRescues;
        bool BoatReady => LegacySupport && campaign.WaterChosen && Round>=4;
        Card ExitCard => BoatReady ? Card.BoatExit : Card.MountainExit;
        internal static bool IsExit(Card c) => c==Card.MountainExit || c==Card.BoatExit;
        static bool IsYilingCard(Card c) => IsExit(c) || c==Card.CartShield || c==Card.FieldRations;
        bool convoyPending;
        void OpenRoad()
        {
            if(RoadOpen || (Center.Alive && !BoatReady && Round<5)) return;
            WithdrawAlly(BattleAlly.LiuBei);
            WithdrawAlly(BattleAlly.ZhaoYun);
        }
        void DeliverConvoy()
        {
            if(!convoyPending || Hand.Count>=HandLimit || Health<=0) return;
            convoyPending=false;
            Hand.Add(campaign.GrainChosen?Card.FieldRations:Card.CartShield);
        }
        void DrawYiling(int count)
        {
            OpenRoad();
            if(LegacySupport && !IsExtraTurn) {
                if(Round==1 && campaign.Saved(YilingTeam.Wounded)) Guard=Adjust(Guard,Scale);
                if(Round==2) {
                    convoyPending=campaign.Saved(YilingTeam.Convoy);
                    if(campaign.Saved(YilingTeam.Zhang)) { grain++; TurnGrain++; }
                }
                if((Round==3 && campaign.Saved(YilingTeam.Feng)) || (Round==4 && campaign.Saved(YilingTeam.Fu)))
                    Guard=Adjust(Guard,2*Scale);
            }
            // An exit consumes a draw. Convoy support only reserves hand capacity.
            if(RoadOpen && count>0 && Hand.Count<HandLimit) { Hand.Add(ExitCard); count--; }
            Draw(Math.Min(count,HandLimit-Hand.Count-(convoyPending?1:0)));
            DeliverConvoy();
            if(LegacySupport && !IsExtraTurn && Round==3 && campaign.Saved(YilingTeam.Boats) && !campaign.WaterChosen) Draw(2);
        }

        static bool IsTemporary(Card card) => Cards[(int)card].Temporary;

        // Finish only after the final card or attack has resolved, including
        // any cards created by a lethal hit. Temporary cards cycle until then.
        void Finish(Phase result)
        {
            if(Health==0 && Campaign.HasRoadEvents(RulesVersion)) result=Phase.Overrun;
            if(Wujiang && !PursuersHere && result==Phase.Held) {
                // An early clear closes this turn without appending a player end-turn command.
                ResolveContact(true);
                return;
            }
            if(ScoutPursuit && (result==Phase.Held || result==Phase.Escaped)) {
                if(ScoutEscapes>0) {
                    result=Phase.Escaped;
                    campaign.ScoutsEscaped(ScoutEscapes);
                }
                Report=ScoutResult+"。"+(ScoutKills==0 ? "本场战斗无奖励。" : $"军功 +{ScoutMerit}。");
                if(ScoutEscapes>0) Report+=$"军机泄露，后续 {campaign.ScoutPenaltyBattles} 战开局阵势 −1。";
            }
            State=result;
            if(Yiling) {
                convoyPending=false;
                Report=campaign.YilingResult(Withdrew,result==Phase.Overrun)+" · 接应 "+campaign.RescueCount+"/6";
            }
            Stunned=stunNextTurn=false;
            if(marks!=null) foreach(var mark in marks)
                if(mark.TempInnate) mark.Innate=mark.TempInnate=false;
            Hand.RemoveAll(IsTemporary);
            Deck.RemoveAll(IsTemporary);
            Discard.RemoveAll(IsTemporary);
            Exhausted.RemoveAll(IsTemporary);
            if(!previewDraw && result!=Phase.Overrun && Health>0 && campaign?.FerryHeals>0) {
                campaign.FerryHeals--;
                FerryRestored=Math.Min(5,HealthLimit-Health);
                Health+=FerryRestored;
                Report+=$" 渡口恢复 {FerryRestored} 生命，余 {campaign.FerryHeals} 战。";
            }
            if(EarnsRewards && campaign?.Fight==this) campaign.VictoryRewards();
        }

        // Replays without animation drain exactly the same sequence of contacts.
        public void EndRound()
        {
            do { ResolveContact(); } while(BetweenAttacks);
        }

        internal void ResolveContact() => ResolveContact(false);
        void ResolveContact(bool autoAdvance)
        {
            if(State!=Phase.Command || Pending.HasValue) return;
            LastRetaliation=LastBlockMorale=0;
            LastDodged=LastBlockDraw=LastIntimidated=false;
            Countered=false;
            if(!BetweenAttacks && (Spikes>0 || ParryStacks>0 || DesperateCounters>0 || RedirectActive)) {
                LastRiderDamage=0;
                Array.Clear(RiderImpacts,0,RiderImpacts.Length);
            }
            if(!BetweenAttacks) {
                if(!autoAdvance) history.Append(new RunAction('E',0,-1));
                EndBowTurn();
                nextReserve=Stockpiling ? ReserveGrain : 0;
                Stockpiling=MomentumActive=Roaming=MeteorActive=false;
                MeteorDrawsLeft=0;
                MomentumBonus=RoamDrawsLeft=FieryAssaultBonus=0;
                PursuitStacks=RetreatGuardStacks=0;
                ChasingWind=false;
                WindDrawsLeft=0;
                PrecisionReady=false;
                Loot=null;
                actualIncoming=trenchBlocked=blockedThisRound=absorbedThisRound=lostThisRound=rumorsThisRound=preventedThisRound=0;
                DeployCaltrops();
                if(BuffsFirst && ExtraTurns==0)
                    foreach(var unit in Enemies) unit.ExpireDefense();
            }
            if(HuanActs) {
                ApplyHit(Boss,HuanDamage);
                if(Cleared) Finish(Phase.Held);
                else afterHuan=true;
                return;
            }
            afterHuan=false;
            int incoming=Incoming;
            bool waiting=Boss.EscapeRounds>0;
            SummonedSlot=null;
            int index=NextAttackIndex;
            Card? addedCard=null;
            if(index>=0) {
                var attacker=Enemies[(int)AttackOrder[index]];
                if(Executing) {
                    // Judgment bypasses defense, evade, troops and damage triggers.
                    // LoseLife still resolves a single available revival on round eight.
                    LoseLife(Health,Round==8?"绝命":"终卷");
                    if(Health==0) { Finish(Phase.Overrun); return; }
                } else if(attacker.SpreadingRumor) {
                    if(TimedRumor) rumorRelease=Round+3;
                    rumorsThisRound++;
                    ChangeMorale(-1);
                } else if(attacker.Supporting) {
                    attacker.Support();
                } else if(attacker.Preparing) {
                    attacker.Prepare();
                } else if(attacker.Buffing) {
                    foreach(var unit in Enemies) if(unit.Alive) {
                        if(attacker.Fortifying) unit.Guard+=FortGuard;
                        else unit.Morale+=Enemy.RallyMorale;
                    }
                } else if(attacker.Summoning) Summon(attacker);
                else {
                    bool direct=!attacker.Diverted && !attacker.TargetsHuan && !attacker.TargetsXiang;
                    if(direct) actualIncoming+=attacker.HitDamage;
                    int beforeHealth=Health;
                    addedCard=TakeHit(attacker,out int fullyBlocked);
                    if(ScriptedEncounter) EncounterStrike(attacker,Health<beforeHealth);
                    attacker.AfterStrike();
                    int response=direct && !LastDodged ? Spikes : 0;
                    if(fullyBlocked>0) {
                        if(HoldGroundActive && !HoldGroundUsed) {
                            HoldGroundUsed=true;
                            if(Riders.Count<RiderCapacity) SummonSquad(true);
                        }
                        LastBlockDraw=ReadMovesActive && NextBlockDraw<2;
                        if(LastBlockDraw) NextBlockDraw++;
                        int bit=1<<(int)attacker.Slot;
                        LastIntimidated=IntimidateActive && (intimidatedSlots & bit)==0;
                        if(LastIntimidated) intimidatedSlots|=bit;
                        // Resolve before the morale gain. A reaction never spends the next attack card's Fury.
                        long counter=RedirectActive ? fullyBlocked/2 : 0;
                        if(ParryStacks>0) counter+=(long)ParryStacks*Damage(2*Scale,attacker,0,squad:true);
                        if(DesperateCounters>0) counter+=(long)DesperateCounters*Damage(DesperatePower,attacker,0,squad:true);
                        Countered=counter>0;
                        response=(int)Math.Min(int.MaxValue,response+counter);
                        LastBlockMorale=MoralePerBlock;
                        ChangeMorale(LastBlockMorale);
                    }
                    if(response>0 && Health>0 && attacker.Alive) {
                        LastRetaliation=FinalBoss ? response : Math.Min(LimitHit(attacker,response),Adjust(attacker.Health,attacker.Guard));
                        ApplyHit(attacker,response);
                        CheckBreakout();
                    }
                    if(attacker.IsVanguard || attacker.BorderRider) attacker.FinishCharge();
                    if((Cleared || Round<3 && ObjectiveMet()) && !(Wujiang && !PursuersHere)) {
                        attackCursor=strikesDone=0;
                        Finish(Phase.Held);
                        return;
                    }
                    // A second blade belongs to this same sortie, even if the first killed a rider.
                    if(++strikesDone<attacker.Strikes && Health>0 && (response==0 || attacker.Alive)) {
                        attackCursor=index;
                        return;
                    }
                    strikesDone=0;
                }
                attackCursor=index+1;
                if(Health>0 && EnemyActs) return;
                attackCursor=0;
            }

            if(ExtraTurns==0) {
                Rescuing=false;
                if(LiMu && !HuanSurvived) {
                    RemoveFromPile(Hand,Card.Rescue);
                    RemoveFromPile(Deck,Card.Rescue);
                    RemoveFromPile(Discard,Card.Rescue);
                }
            }
            if(OpeningTurn && Treasures.Contains(Treasure.JadeSeal)) {
                changeWaiting=false;
                RemoveFromPile(Hand,Card.ChangeOrder);
                RemoveFromPile(Deck,Card.ChangeOrder);
                RemoveFromPile(Discard,Card.ChangeOrder);
            }
            if(Yiling) for(int i=Hand.Count-1;i>=0;i--) if(IsExit(Hand[i])) RemoveHand(i);
            if(!RetainHand) for(int held=Hand.Count-1;held>=0;held--)
                if(!Cards[(int)Hand[held]].Retain && !IsRetained(Hand,held)) DiscardAt(held);
            RetainHand=BypassCenter=false;
            turnFormation=Spikes=ParryStacks=DesperateCounters=0;
            BloodFree=RevivalProtection=false;
            RedirectActive=ReadMovesActive=IntimidateActive=false;
            IsExtraTurn=ExtraTurns>0 && !(Wujiang && !PursuersHere && Cleared);
            if(IsExtraTurn) {
                ExtraTurns--;
                Report="动如雷霆，获得额外回合。";
            } else {
                if(Rebels || StaggeredCharges || ScriptedEncounter || NewOrders && (Boss.HasOrders || Center.HasOrders)) incoming=actualIncoming;
                string mirror=preventedThisRound>0 ? $"护心镜免疫 {preventedThisRound}，" : "";
                Report=(WhistleUsed && !whistleReported ? "黑鸦哨响，黑骑奇袭！" : "")+$"敌军合计 {incoming}  ·  防御抵消 {blockedThisRound}，{mirror}{(Shield?"援军":"骑兵")}承受 {absorbedThisRound}，我方失去 {lostThisRound} 点生命。";
                if(trenchBlocked>0) Report+=$" 关外三险挡下 {trenchBlocked} 点。";
                whistleReported=WhistleUsed;
                if(StolenCard.HasValue) {
                    if(waiting) Boss.EscapeRounds--;
                    Report+=$" 飞贼携「{StolenName}」，{Boss.EscapeRounds} 轮后逃走。";
                }
                if(rumorsThisRound>0) Report+=$" 溃兵散布流言，我方士气 −{rumorsThisRound}。";
                if(addedCard==Card.Wound) Report+=" 凶虎扑咬命中，抽牌堆加入两张受伤。";
                if(addedCard==Card.Qingye) Report+=" 廉颇挥斧命中，清野加入抽牌堆。";
                if(Center.DrumReady && Center.Alive && !Center.Doubt) Report+=" 叛军鼓舞，全军士气 +1。";
                if(Boss.Bracing && !Boss.Doubt) Report+=$" 盾卫架盾，防御 +{3*Scale}。";
                if(Boss.Inspiring && !Boss.Doubt) Report+=$" 头领鼓舞，全体士气 +{Enemy.RallyMorale}。";
                if(ScriptedEncounter && Health>0 && EndEncounterRound()) return;
                if(ScoutFlightPending) {
                    foreach(var unit in Enemies) if(unit.Fleeing) {
                        unit.Escaped=true;
                        ScoutEscapes++;
                    }
                    if(!ScoutPursuit) {
                        campaign?.ScoutsEscaped(ScoutEscapes);
                        Report="斥候逃脱，本场战斗无奖励。接下来三战开局阵势 −1。";
                        Finish(Phase.Escaped);
                        return;
                    }
                    // Doubt may leave a delayed team in play. Settle exactly
                    // once, including when the last team is killed by a card.
                    if(Cleared) { Finish(Phase.Escaped); return; }
                    Report=$"已有 {ScoutEscapes} 队逃走，继续拦截剩余斥候。";
                }
                bool fortify=Boss.Fortifying && !Boss.Doubt;
                foreach(var enemy in Enemies) {
                    if(!BuffsFirst) enemy.Guard=fortify && enemy.Alive ? FortGuard : 0;
                    if(enemy.Called) Report+=enemy.IsMarauder ? " 流寇召来一名同伴。" : " 狼王召唤了一只小狼。";
                    enemy.FinishTurn(random);
                }
                if(fortify) Report+=$" 廉颇坚守，全军防御 +{FortGuard}。";
            }
            // Cap only what survived enemy actions. New turn bonuses apply afterwards.
            int carry=ImmovableActive ? GuardCarryLimit : 0;
            if(!IsExtraTurn && Treasures.Contains(Treasure.HeavyArmor)) carry=GuardLocked ? 0 : Math.Max(30,carry);
            Guard=Math.Min(Guard,carry);
            TickBuffs();
            if(IsExtraTurn) { Begin(); return; }
            Status.EndRound();
            foreach(var enemy in Enemies) {
                enemy.Status.EndRound();
                // Defer weakness until every strike is resolved, including the second blade.
                if(enemy.Alive && (intimidatedSlots & (1<<(int)enemy.Slot))!=0 && enemy.Status.WeakenedRounds==0)
                    enemy.Status.Weaken(1);
            }
            intimidatedSlots=0;
            if(ScoutRounds>0) ScoutRounds--;
            if(Health==0) { Finish(Phase.Overrun); return; }
            if(Mobei) {
                Flight+=2;
                if(Flight>=EscapeLimit) {
                    Boss.Escaped=true;
                    Report="左贤王远遁，汉军收兵。本场战斗无奖励。";
                    Finish(Phase.Escaped);
                    return;
                }
            }
            if(LimitedMarch && Round>=4 && Boss.Alive) {
                TimedRetreat=true;
                Report="四日已过，奉诏班师。";
                Finish(Phase.Held);
                return;
            }
            if(Bitiguan && Round==3 && Center.Alive) LiFallen=true;
            if(GuardingPass && Round>=6) { Finish(Phase.Held); return; }
            if((CutOff || DefendingCamp) && Round>=HoldRounds) { Finish(Phase.Held); return; }
            if(StolenCard.HasValue && Boss.EscapeRounds==0) {
                Boss.Escaped=true;
                if(stolenOrder>=0) campaign.RemoveDeckCard(stolenOrder);
                else campaign?.LoseCard(StolenCard.Value,stolenInnate,stolenRetained);
                Report=$"飞贼逃走，永久失去「{StolenName}」。";
                Finish(Phase.Escaped);
                return;
            }
            if(LegacyLoot && !ZhaoScouts) GiveLegacyLoot();
            Round++;
            Begin();
        }

        void GiveLegacyLoot()
        {
            if(Round%2==0) {
                // Only the three scheduled drops exist. Long battles keep cycling kits.
                int index=Round/2-1;
                if(index>=OriginalTreasureCount) return;
                var item=(Treasure)index;
                if(Treasures.Contains(item)) return;
                Acquire(item);
                Loot="获得宝物  "+TreasureLabel(item);
            } else {
                var kit=(Kit)(Round/2%OriginalKitCount);
                Loot=AddKit(kit) ? "获得锦囊  "+KitDescription(kit,RulesVersion) : "锦囊袋已满，原锦囊保留";
            }
        }

    }

    // SC61 chapter formations. Keep the rules in the standalone battle assembly so
    // the game, headless checks and replay validator use the same contact sequence.
    public sealed partial class Battle
    {
        internal Encounter Special { get; }
        readonly bool easyChapterFight;
        int ambushWing; // Zero means both wings. Otherwise use the formation's existing side draw.
        internal bool AmbushDue => AmbushParty && Round==1 && WingCount==0;
        internal bool AmbushAt(int wing) => ambushWing==0 || ambushWing==wing;
        internal int LeaveRound => Special==Encounter.Chieftain ? 6 : WithdrawalRound;
        string AmbushSide => ambushWing==1 ? "左翼" : ambushWing==2 ? "右翼" : "两翼";
        internal static int PursuitRounds(Encounter enemy,bool easy)
        {
            switch(enemy) {
                case Encounter.FerryScout: return easy?3:2;
                case Encounter.MarshRiders: return 2;
                case Encounter.ZhaoScout: return 3;
                case Encounter.WeiScout: return easy ? 3 : 2;
                case Encounter.Nomad: return easy ? 4 : 3;
                default: return 0;
            }
        }
        int WithdrawalRound => PursuitRounds(Special,easyChapterFight);
        bool PreparingWithdrawal(int round) => easyChapterFight &&
            (Special==Encounter.WeiScout || Special==Encounter.Nomad) && round==WithdrawalRound-1;
        internal const int IronArmorLimit=30;
        internal bool HasIronArmor(Enemy target) => Special==Encounter.Armor && target!=null && target==Center && Campaign.HasIronArmor(RulesVersion);
        int LimitHit(Enemy target,int damage) => HasIronArmor(target) ? Math.Min(IronArmorLimit,damage) : damage;

        public bool Yongwang { get; }
        public const int FerryCount=3;
        public int Boats { get; private set; }
        internal static readonly Slot[] SwordPath={Slot.Left,Slot.Center,Slot.Right,Slot.Boss};
        internal string FerryObjective => $"击退永王即可获胜。已渡 {Boats}/{FerryCount} 船。\n首船从左向右每剑 80，击破追斩。第三船本回合全闪避。";
        internal string FerryLoot => (Infantry?"首船得十步杀一人。":"")+"渡满三船得千里不留行。";
        internal string FerryEnding => State==Phase.Overrun ? "江口失守" :
            Boats==FerryCount ? "重开金樽" : Boats==0 ? "江上孤影" : "明月照孤舟";

        void SendFerry()
        {
            Boats++;
            // Commit the rescue before the first sword can end the encounter.
            if(Boats==1) {
                foreach(var slot in SwordPath) {
                    var enemy=Enemies[(int)slot];
                    if(!enemy.Alive) continue;
                    ApplyHit(enemy,8*Scale);
                    if(enemy.Alive || Health<=0 || Cleared) break;
                }
            } else if(Boats==FerryCount) DodgeAll=true;
        }

        internal bool ScriptedEncounter => Yiling || Yongwang || Special!=Encounter.None && !ZhaoTroops;
        internal string EncounterName { get; private set; }
        internal string EncounterRule { get; private set; }
        internal bool RescuedMing { get; private set; }
        internal bool SuppliesTaken { get; private set; }
        internal int EncounterMerit => RescuedMing || Special==Encounter.Chieftain ? 20 :
            SuppliesTaken && Round>4 ? -10 : 0;
        internal string EncounterObjective {
            get {
                if(Special==Encounter.Siege) return RescuedMing?"明军已脱围":Round>3?"明军失守":"三轮破双翼救明军";
                if(Special==Encounter.Armor && Center.Alive)
                    return HasIronArmor(Center) ? $"重甲 · 每击上限 {IronArmorLimit}" : "破两翼削弱铁浮屠";
                return null;
            }
        }
        internal string EncounterHint {
            get {
                switch(Special) {
                    case Encounter.Siege: return EncounterObjective;
                    case Encounter.Chieftain: return "第六轮末远遁";
                    case Encounter.Nomad: return easyChapterFight ? "第四轮末撤离" : "第三轮末撤离";
                    case Encounter.WeiScout: return easyChapterFight ? "三轮末逃跑 · 下战粮草 −1" : "逃脱 · 下战粮草 −1";
                    case Encounter.Raiders: return Round>4?"军需失守":SuppliesTaken?"本轮全歼追回军需":"第三轮末劫掠";
                    case Encounter.Mountain:
                    case Encounter.ZhaoAmbush: return Round==1 && WingCount==0?"次轮"+AmbushSide+"有伏兵":null;
                    case Encounter.Reinforcements: return "每两轮补一翼";
                    case Encounter.Yanmen: return "每三轮补一翼";
                    case Encounter.Disguise:
                    case Encounter.Navy: return Round>2 ? null : !Surprise?"荆州有备":campaign.GarrisonHeld==false?"强袭 · 士气 −2":"突袭 · 士气 −1";
                    case Encounter.Armor: return EncounterObjective;
                    case Encounter.Decoy: return "击杀触发伏击";
                    case Encounter.HorseBow: return "近战打断射击";
                    default: return null;
                }
            }
        }
        internal string EncounterResult => RescuedMing ? "明军脱围 · 额外军功 +20" :
            Special==Encounter.Chieftain ? "追击成功 · 额外军功 +20" :
            SuppliesTaken ? (Round>4 ? "军需失守 · 军功 −10" : "追回军需") : EncounterName;
        bool AmbushParty => Special==Encounter.Mountain || Special==Encounter.ZhaoAmbush;
        bool Wu => Special==Encounter.Navy || Special==Encounter.Disguise;
        internal bool Surprise => Wu && campaign.GarrisonHeld!=true;
        int WingCount => (Enemies[1].Alive?1:0)+(Enemies[2].Alive?1:0);
        int interrupted, counteredSpears;
        bool brokeMorale, exposed;

        Enemy[] EncounterFormation(bool small,int leader,int act)
        {
            if(Yiling) {
                EncounterName="马鞍山 · 陆逊";
                EncounterRule=campaign.YilingBrief;
                return new[] {new Enemy(Slot.Center,"封路盾兵",6+2*act),new Enemy(Slot.Left,"吴军矛手",3+act),
                    new Enemy(Slot.Right,"吴军弓手",3+act),new Enemy(Slot.Boss,"陆逊",20+6*act)};
            }
            if(Yongwang) {
                EncounterName="永王东征";
                EncounterRule="亲卫保护永王，偶数轮火攻。";
                return new[] {new Enemy(Slot.Center,"亲卫",12),new Enemy(Slot.Left,"楼船卫",10),
                    new Enemy(Slot.Right,"弩手",9),new Enemy(Slot.Boss,"永王李璘",36)};
            }
            bool side=small && random.Next(2)==0;
            if(AmbushParty && easyChapterFight) ambushWing=side ? 1 : 2;
            string title, rule, center=null, left=null, right=null, boss=null;
            switch(Special) {
                case Encounter.WuChase:
                    title="东吴追兵"; rule="中军每轮刺击，侧翼首轮绕行，次轮突袭。"; break;
                case Encounter.Torch:
                    title="负茅火卒"; rule="中军奇数轮举火，偶数轮投炬。侧翼奇数轮掩护。"; break;
                case Encounter.Overseer:
                    title="江岸督军"; center="吴军刀盾"; left="吴军矛手"; right="吴军弓手"; boss="江岸督军";
                    rule=StrongerRiverElite ? "两翼交替进攻，中军每轮攻击。督军第 2、3 轮各攻 30，此后每三轮攻 20。" :
                        "两翼交替进攻，中军每轮攻击。督军每三轮进攻。"; break;
                case Encounter.FordAmbush:
                    title="截江伏兵"; center="截江盾兵"; left=right="伏弩手"; boss="截江校尉";
                    rule=StrongerRiverElite ? "奇数轮中军架盾，两翼各射 20。偶数轮中军与校尉合攻，校尉第 2、4 轮各攻 30。" :
                        "奇数轮中军架盾，两翼射击。偶数轮中军与校尉合攻。"; break;
                case Encounter.RiverPatrol:
                    title="江口巡舟"; rule="楼船卫奇数轮出击，弩手偶数轮射击。"; break;
                case Encounter.RiverChain:
                    title="横江索"; rule="索卫每轮出击，弩手偶数轮射击。"; break;
                case Encounter.FireShip:
                    title="火舟前锋"; center="索卫"; left=right="弩手"; boss="火舟校尉";
                    rule="两翼交替射击，偶数轮校尉火攻。"; break;
                case Encounter.Rampart:
                    title="赵军壁垒"; center="盾阵"; left=right="赵军弓手"; boss="守将";
                    rule=LimitedRampart ? "前五轮中军补防 20，其余各补 10。第六轮停补防，盾阵未破则守将士气 +1。破阵清全军防御。" :
                        "中军每轮获 20 防御，两翼持续射击。破盾阵可清除全军防御。"; break;
                case Encounter.Border:
                    title="赵军边骑"; rule="先袭击，再拉开距离，第三轮冲锋。每三轮重复。"; break;
                case Encounter.ZhaoAmbush:
                    title="赵军伏兵"; rule="第二轮"+AmbushSide+"增援。提前击破前哨可逼伏兵现身，本轮待命。"; break;
                case Encounter.Yanmen:
                    title="雁门精骑"; center="赵军前卫"; left=right="雁门骑兵"; boss="骑将";
                    rule="两翼齐全时夹击。每三轮结束，骑将补一翼。"; break;
                case Encounter.Nomad:
                    title="匈奴游骑"; rule=easyChapterFight ? "第三轮准备撤离，第四轮射后撤，逃脱无奖励。" :
                        "边战边撤，第三轮结束逃离，逃脱无奖励。"; break;
                case Encounter.HorseBow:
                    title="匈奴弓骑"; rule="每轮射击。以近战或骑兵造成伤害，可打断当轮射击。"; break;
                case Encounter.Chieftain:
                    title=boss="匈奴万骑长"; center="亲卫"; left="游骑"; right="弓骑";
                    rule="双翼轮攻。第六轮结束远遁，无奖励。及时击败额外获 20 军功。"; break;
                case Encounter.Cao:
                    title="曹军先锋"; rule="首轮架盾，次轮齐攻，之后普通攻击。"; break;
                case Encounter.Navy:
                case Encounter.Disguise:
                    title=Special==Encounter.Navy?"东吴水军":"白衣渡江";
                    if(!small) { center="白衣兵"; left=right="吴军水兵"; boss="吴军校尉"; }
                    rule=(small?"首轮潜伏。":"首轮伪装。")+
                        (!Surprise ? "荆州有备，次轮无突袭。" : campaign.GarrisonHeld==false ?
                        "守军北上，次轮强袭，下回合士气 −2。" : "次轮突袭，下回合士气 −1。");
                    if(!small && campaign.ReplacedCommanders) rule+="换将设防，两翼次轮停攻。";
                    if(StrongerRiverElite && Special==Encounter.Disguise) rule+="第三轮校尉攻 40。";
                    break;
                case Encounter.Reinforcements:
                    title="曹军援军"; center="盾兵"; left=right="曹军步卒"; boss="曹军校尉";
                    rule="中军每轮架盾。每两轮结束补一翼。"+(campaign.RequestedAid?"上庸援骑已到。":""); break;
                case Encounter.WeiScout:
                    title="魏军斥候"; rule=(easyChapterFight ? "第二轮准备撤离，第三轮结束逃跑。" : "第二轮结束逃跑。")+
                        "逃脱无奖励，下一战起手粮草 −1。"; break;
                case Encounter.Supplies:
                    title="魏军断粮队"; rule="首轮准备，第二轮断粮。仅第三轮粮草 −1，最多扣一点。"; break;
                case Encounter.Tigers:
                    title="虎豹骑"; center="魏军盾兵"; left=right="虎豹骑"; boss="魏军骑督";
                    rule="中军架盾，两翼隔轮冲锋。先破一翼可解除夹击。"; break;
                case Encounter.Decoy:
                    title="叛军诱兵"; rule="诱兵阵亡时各触发一次 10 点伏击，可防御。"; break;
                case Encounter.Mountain:
                    title="山间伏兵"; rule="次轮"+AmbushSide+"出现，首次击伤我方主将附加一轮破绽。击破前哨可逼伏兵现身。"; break;
                case Encounter.Yan:
                    title="燕军铁骑"; center="诱兵"; left=right="燕军铁骑"; boss="燕军骑将";
                    rule="中军佯退，两翼偶数轮夹击。先破一翼可解除夹击。"; break;
                case Encounter.Jin:
                    title="金军游骑"; rule="两队轮流冲锋，击破一队后该轮停攻。"; break;
                case Encounter.Archers:
                    title="女真弓手"; rule="每轮连射两箭，受到伤害后中断本轮射击。"; break;
                case Encounter.Armor:
                    title="铁浮屠与拐子马"; center="铁浮屠"; left=right="拐子马"; boss="金军统领";
                    rule=Campaign.HasIronArmor(RulesVersion) ?
                        $"铁浮屠每击上限 {IronArmorLimit}，再扣防御。每翼提供 20 防御。破双翼附加破绽，限伤保留。" :
                        "两翼交替包抄。每翼为铁浮屠提供 20 防御，两翼尽失则铁浮屠陷入破绽。";
                    break;
                case Encounter.Oirat:
                    title="瓦剌游骑"; rule="优先追击召唤部队。有援军时，攻击额外增加 10 点。"; break;
                case Encounter.Raiders:
                    title="瓦剌劫掠队"; rule="第三轮末掠走军需。第四轮结束前全歼可追回，否则少得 10 军功。"; break;
                case Encounter.Siege:
                    title="瓦剌围猎队"; center="瓦剌前军"; left=right="围猎骑兵"; boss="瓦剌头领";
                    rule="三轮内击破双翼，解救明军，额外得 20 军功。也可直接击败头领。"; break;
                case Encounter.Spears:
                    title="足轻枪兵"; rule="开场列阵获 10 防御。每队首次受击存活时反击 10 点。"; break;
                case Encounter.Guns:
                    title="铁炮足轻"; rule="奇数轮装填，偶数轮齐射。"; break;
                case Encounter.Samurai:
                    title=boss="武士大将"; center="护卫武士"; left="左铁炮"; right="右铁炮";
                    rule="左铁炮奇数轮开火，右铁炮偶数轮开火。缺阵不补射。"; break;
                default: throw new InvalidOperationException(Special.ToString());
            }
            EncounterName=title;
            EncounterRule=rule;
            if(small) {
                int life=Special==Encounter.Decoy ? 3 : 3+(act-1);
                if(Special==Encounter.RiverPatrol || Special==Encounter.RiverChain) {
                    bool chain=Special==Encounter.RiverChain;
                    return new[] {new Enemy(Slot.Center,chain?"索卫":"楼船卫",life+(chain?2:1)),
                        new Enemy(Slot.Left,0),new Enemy(Slot.Right,"弩手",life+(chain?1:0)),new Enemy(Slot.Boss,0)};
                }
                return new[] {
                    new Enemy(Slot.Center,title,life),
                    new Enemy(Slot.Left,title,!AmbushParty && side ? life : 0),
                    new Enemy(Slot.Right,title,!AmbushParty && !side ? life : 0),
                    new Enemy(Slot.Boss,0)
                };
            }
            return new[] {
                new Enemy(Slot.Center,center,Special==Encounter.Armor ? 5 : 3),
                new Enemy(Slot.Left,left,3),new Enemy(Slot.Right,right,3),
                new Enemy(Slot.Boss,boss,leader)
            };
        }

        // Power is in units, before morale, weakness and exposure. Zero is a
        // telegraphed pause. Preview queries must never change the formation.
        internal int EncounterPower(Enemy unit,int round)
        {
            bool wing=unit.Slot==Slot.Left || unit.Slot==Slot.Right;
            bool odd=round%2==1;
            bool active=odd==(unit.Slot==Slot.Left);
            if(round==Round && (interrupted & (1<<(int)unit.Slot))!=0) return 0;
            if(PreparingWithdrawal(round)) return 0;
            if(Yiling || Special==Encounter.Overseer) {
                if(wing) return active?1:0;
                if(unit==Center) return 1;
                if(!Yiling && StrongerRiverElite && round==2) return 3;
                if(!Yiling) return secondActElite && round==3 ? 3 : round%3==0 ? 2 : 0;
                return round==4 ? 3 : round==2 || round>=5 ? 2 : 0;
            }
            if(Special==Encounter.FordAmbush) {
                if(StrongerRiverElite && wing && odd) return 2;
                if(StrongerRiverElite && unit==Boss && round==2) return 3;
                if(unit==Boss && secondActElite && round==4) return 3;
                return wing ? (odd?1:0) : odd?0:unit==Boss?2:1;
            }
            if(Special==Encounter.WuChase) return !wing?1:round==1?0:round==2 && !easyChapterFight?2:1;
            if(Special==Encounter.Torch) return wing ? (odd?1:0) : odd?0:easyChapterFight && round==2?1:2;
            if(Yongwang) {
                if(unit==Boss) return odd?0:thirdActBoss && round>=4?6:campaign.Act+1;
                if(unit==Center) return 1;
                return active ? 1 : 0;
            }
            if(Wu) {
                if(round==1 || (round==2 && wing && !Leaderless && campaign.ReplacedCommanders)) return 0;
                if(StrongerRiverElite && Special==Encounter.Disguise && unit==Boss && round==3) return 4;
                if(round==2 && Surprise) return campaign.GarrisonHeld==false ? 3 : 2;
                return 1;
            }
            switch(Special) {
                case Encounter.RiverPatrol: return (unit==Center)==odd ? (easyChapterFight?1:2) : 0;
                case Encounter.RiverChain: return unit==Center ? 1 : odd ? 0 : (easyChapterFight?1:2);
                case Encounter.FireShip: return wing ? (active?2:0) : unit==Center ? 1 : odd ? 0 : 3;
                case Encounter.Border: return round%3==2 ? 0 : round%3==0 ? 3 : 1;
                case Encounter.Cao: return round==1 ? 0 : round==2 ? 2 : 1;
                case Encounter.WeiScout: return round==1 ? 1 : 0;
                case Encounter.Supplies: return round<=2 ? 0 : 1;
                case Encounter.Jin: return (unit==Center)==odd ? 2 : 0;
                case Encounter.Guns: return odd ? 0 : 3;
                case Encounter.Oirat: return Riders.Count>0 ? 2 : 1;
                case Encounter.Yanmen: if(wing) return WingCount==2 ? 2 : 1; break;
                case Encounter.Yan:
                case Encounter.Tigers: if(wing) return odd ? 0 : WingCount==2 ? 3 : 1; break;
                case Encounter.Chieftain:
                case Encounter.Samurai:
                case Encounter.Armor: if(wing) return active ? 2 : 0; break;
            }
            if(unit==Center && (Special==Encounter.Rampart || Special==Encounter.Reinforcements ||
                Special==Encounter.Tigers || Special==Encounter.Yan)) return 0;
            return unit==Boss && !odd ? 2 : 1;
        }

        // Read committed orders only. Intent/ForecastText are battle log copy,
        // never parsed or displayed by the battlefield.
        internal EnemyPlan PlanFor(Enemy e,bool previewPursuit=false)
        {
            if(!e.Alive || e.Called || e.Prepared && !e.Attacking) return default;
            var plan=new EnemyPlan();
            if(Executing) plan.Now=IntentIcon.Attack;
            else if(e.JustSummoned || e.IsBarricade || e.Doubt) plan.Now=IntentIcon.Wait;
            else if(previewPursuit && Sortie && (e.Slot==Slot.Left || e.Slot==Slot.Right))
                plan.Now=new IntentMark(IntentIcon.Attack,e.PursuitDamage);
            else if(e.EscapeRounds>0) {
                if(e.EscapeRounds==1) plan.Now=IntentIcon.Leave;
                else {
                    plan.Next=IntentIcon.Leave;
                    if(e.EscapeRounds>2) plan.Delay=e.EscapeRounds-1;
                }
            } else if(e.Attacking) {
                int first=e.PredictedHit;
                plan.Now=new IntentMark(IntentIcon.Attack,first,e.Strikes>1 ? (int?)(e.Damage-first) : null);
                if(ScriptedEncounter) {
                    if(Special==Encounter.Spears && (counteredSpears & (1<<(int)e.Slot))==0) {
                        plan.Also=plan.Now;
                        plan.Now=IntentIcon.Guard;
                    } else if(Reinforcing(e,Round)) plan.Also=IntentIcon.Summon;
                    else if(Withdrawing(e,Round)) plan.Also=IntentIcon.Leave;
                }
            } else plan.Now=NonAttack(e);

            if(Sc84Balance) plan.Morale=ScheduledMorale(e,Round+1);
            if(FinalBoss) {
                if(Round<8) plan.Next=new IntentMark(IntentIcon.Attack,Round==7 ? (int?)null : 100<<Round);
            } else if(e.ScorchedEarth && LastFortRound) plan.Next=IntentIcon.Attack;
            else if(e.Staggered) {
                int wait=ChargeIn(e);
                if(wait>0) {
                    plan.Next=new IntentMark(IntentIcon.Attack,wait==1 ? (int?)Points(8) : null);
                    if(wait>1) plan.Delay=wait;
                }
            } else if(!e.Doubt && e.Order==EnemyOrder.WindUp)
                plan.Next=new IntentMark(IntentIcon.Attack,e.HeavyDamage);
            else if(Bitiguan && !LegacyBiti && (e.Slot==Slot.Left || e.Slot==Slot.Right) && e.Forecast>0 && ScoutRounds==0)
                plan.Next=IntentIcon.Attack;
            else if(ScoutRounds>0 && !e.BorderRider && !e.IsBarricade && !e.IsThief)
                plan.Next=ScoutedAction(e);
            return plan;
        }

        bool Reinforcing(Enemy e,int round) => e==Boss && WingCount<2 &&
            (Yiling && round==3 || Special==Encounter.Reinforcements && round%2==0 ||
             Special==Encounter.Yanmen && round%3==0);
        bool Withdrawing(Enemy e,int round) =>
            (Special==Encounter.WeiScout || Special==Encounter.Nomad) && round>=WithdrawalRound ||
            Special==Encounter.Chieftain && e==Boss && round>=6;

        IntentMark NonAttack(Enemy e)
        {
            if(e.Summoning) return IntentIcon.Summon;
            if(e.Fortifying) return new IntentMark(IntentIcon.Guard,FortGuard);
            if(e.Inspiring) return new IntentMark(IntentIcon.Boost,Enemy.RallyMorale);
            if(e.DrumReady) return new IntentMark(IntentIcon.Boost,1);
            if(e.Bracing) return new IntentMark(IntentIcon.Guard,3*Scale);
            if(e.WindingUp) return IntentIcon.Prepare;
            if(e.SpreadingRumor) return new IntentMark(IntentIcon.Weaken,1);
            if(e.Fleeing) return IntentIcon.Leave;
            if(e.IsScout) return e.Defended ? new IntentMark(IntentIcon.Prepare) : new IntentMark(IntentIcon.Guard,Scale);
            if(e.Preparing) return IntentIcon.Prepare;
            if(e.HasOrders) {
                switch(e.Order) {
                    case EnemyOrder.Heal:
                        var target=e.HealTarget;
                        return new IntentMark(IntentIcon.Heal,Math.Min(2*Scale,target.MaxHealth-target.Health));
                    case EnemyOrder.Brace: return new IntentMark(IntentIcon.Guard,2*Scale);
                    case EnemyOrder.Hunt: return new IntentMark(IntentIcon.Boost,1);
                    case EnemyOrder.Parry: if(!e.CanParry) return IntentIcon.Wait; break;
                }
                return OrderIcon(e.Order);
            }
            return FormationAction(e,Round);
        }

        static IntentIcon OrderIcon(EnemyOrder order)
        {
            switch(order) {
                case EnemyOrder.Brace: case EnemyOrder.Parry: case EnemyOrder.Cover: case EnemyOrder.Hide: return IntentIcon.Guard;
                case EnemyOrder.Heal: return IntentIcon.Heal;
                case EnemyOrder.Hunt: return IntentIcon.Boost;
                case EnemyOrder.WindUp: return IntentIcon.Prepare;
                default: return IntentIcon.Wait;
            }
        }

        // A zero-power order may still change the battlefield at round end.
        IntentMark FormationAction(Enemy e,int round)
        {
            bool wing=e.Slot==Slot.Left || e.Slot==Slot.Right;
            if(RiverFight) return Special==Encounter.MarshRiders && !(PursuersHere && e.PursuitTurn==0) ? IntentIcon.Prepare : IntentIcon.Wait;
            if(Bitiguan) return wing && !LegacyBiti ? IntentIcon.Prepare : IntentIcon.Wait;
            if(Tongguan) return GuardingPass ? IntentIcon.Boost : e==Boss ? IntentIcon.Wait : IntentIcon.Prepare;
            if(!ScriptedEncounter || round==Round && (interrupted & (1<<(int)e.Slot))!=0) return IntentIcon.Wait;
            if(Reinforcing(e,round)) return IntentIcon.Summon;
            if(Withdrawing(e,round)) return IntentIcon.Leave;
            if(PreparingWithdrawal(round) || Wu && round==1) return IntentIcon.Prepare;
            switch(Special) {
                case Encounter.Cao: return new IntentMark(IntentIcon.Guard,Scale);
                case Encounter.FordAmbush: if(e==Center) return new IntentMark(IntentIcon.Guard,2*Scale); break;
                case Encounter.Supplies: return round==1 ? new IntentMark(IntentIcon.Prepare) : new IntentMark(IntentIcon.Weaken,1);
                case Encounter.Guns: case Encounter.Samurai: if(wing || Leaderless) return IntentIcon.Prepare; break;
                case Encounter.WuChase: case Encounter.Border: case Encounter.Yan: return IntentIcon.Prepare;
                case Encounter.Torch: if(e==Center) return IntentIcon.Prepare; break;
                case Encounter.Tigers: return wing ? IntentIcon.Prepare : IntentIcon.Guard;
                case Encounter.Reinforcements: return IntentIcon.Guard;
                case Encounter.Rampart: if(!LimitedRampart || round<RampartBreakRound) return IntentIcon.Guard; break;
            }
            if(Special==Encounter.FireShip && wing || e.Slot==Slot.Right &&
                (Yongwang || Special==Encounter.RiverPatrol || Special==Encounter.RiverChain)) return IntentIcon.Prepare;
            return IntentIcon.Wait;
        }

        IntentMark ScoutedAction(Enemy e)
        {
            if(Rebels) return e.NextRebelIcon;
            if(e.HasOrders) {
                var order=e.NextOrder;
                if(order==EnemyOrder.Claw || e.IsBandit && order!=EnemyOrder.Parry)
                    return new IntentMark(IntentIcon.Attack,Scale,Scale);
                if(e.Forecast>0) return new IntentMark(IntentIcon.Attack,e.Forecast,e.NextPackStrike ? (int?)Scale : null);
                return OrderIcon(order);
            }
            if(e.IsRouted) return e.Forecast==0 ? IntentIcon.Weaken : IntentIcon.Attack;
            if(e.IsScout) {
                if(e.Fleeing) return default;
                if(e.Doubt && !e.Defended) return IntentIcon.Guard;
                return e.ScoutTurnsLeft-(e.Doubt?0:1)==1 ? IntentIcon.Leave : IntentIcon.Prepare;
            }
            if(e.IsVanguard) return e.Forecast>0 ? IntentIcon.Attack : IntentIcon.Prepare;
            if(e.Fortifying) return IntentIcon.Guard;
            if(e.IsMarauder) return default;
            if(e.IsBandit) return e.Inspiring ? new IntentMark(IntentIcon.Boost) : new IntentMark(IntentIcon.Attack,Scale,Scale);
            if(ScriptedEncounter && Withdrawing(e,Round)) return default;
            int hit=e.Forecast;
            return hit>0 ? new IntentMark(IntentIcon.Attack,hit,Special==Encounter.Archers ? (int?)hit : null) : FormationAction(e,Round+1);
        }

        internal string EncounterIntent(Enemy unit)
        {
            bool wing=unit.Slot==Slot.Left || unit.Slot==Slot.Right;
            if((interrupted & (1<<(int)unit.Slot))!=0) return "射击中断";
            if(Yiling && unit==Boss) return Round==1 ? "试探" : Round==3 ? "调兵 · 补一翼" :
                (Round==2 || Round==4 ? "火攻 " : "进击 ")+unit.Damage;
            if(Special==Encounter.WuChase && wing && Round<=2) return Round==1?"绕行":"突袭 "+unit.Damage;
            if(Special==Encounter.Torch && unit==Center) return unit.Power==0?"举火":"投炬 "+unit.Damage;
            if(Special==Encounter.FordAmbush && unit==Center && Round%2==1) return "架盾 20";
            if((Yiling || Special==Encounter.FordAmbush || Special==Encounter.Overseer) && unit.Power>0)
                return (unit.Name.Contains("弓") || unit.Name.Contains("弩")?"射击 ":"进攻 ")+unit.Damage;
            if(Yongwang || Special==Encounter.FireShip || Special==Encounter.RiverPatrol || Special==Encounter.RiverChain) {
                if(unit==Boss) return unit.Power==0?"整军":"火攻 "+unit.Damage;
                if(unit.Power==0) return unit.Name=="弩手"?"上弦":"换桨";
                return (unit.Name=="弩手"?"射击 ":"攻击 ")+unit.Damage;
            }
            if(Wu && Round==1) return Leaderless?"潜伏":"伪装";
            if(LimitedRampart && unit==Center && Round>=RampartBreakRound-1)
                return Round==RampartBreakRound-1 ? "下轮停补防" : "保护守将";
            if(Wu && Round==2 && Surprise && unit.Power>0) return "突袭 "+unit.Damage;
            if(AmbushParty && Round==1) return "诱敌 "+unit.Damage;
            if(unit==Boss && (Special==Encounter.Reinforcements || Special==Encounter.Yanmen) &&
                Round%(Special==Encounter.Yanmen?3:2)==0 && WingCount<2) return "补翼 · 攻 "+unit.Damage;
            switch(Special) {
                case Encounter.WeiScout:
                case Encounter.Nomad:
                    if(PreparingWithdrawal(Round)) return "准备撤离";
                    if(Round>=WithdrawalRound) return Special==Encounter.WeiScout ? "逃跑" : "射后撤 "+unit.Damage;
                    break;
                case Encounter.Chieftain: if(unit==Boss && Round>=6) return "远遁 "+unit.Damage; break;
                case Encounter.Cao: if(Round==1) return "架盾 +10"; break;
                case Encounter.Supplies: if(Round<=2) return Round==1?"准备断粮":"粮草 −1"; break;
                case Encounter.Archers: return "连射 "+unit.PredictedHit+"×2";
                case Encounter.HorseBow: return "骑射 "+unit.Damage;
                case Encounter.Guns:
                case Encounter.Samurai:
                    if(wing || Leaderless) return unit.Power==0?"装填":"开火 "+unit.Damage;
                    break;
                case Encounter.Border:
                    if(Round%3==2) return "拉开距离";
                    if(Round%3==0) return "冲锋 "+unit.Damage;
                    break;
                case Encounter.Yan:
                    if(unit==Center) return "佯退";
                    goto case Encounter.Tigers;
                case Encounter.Tigers:
                case Encounter.Yanmen:
                    if(wing && WingCount==2) return unit.Power==0?"蓄力":"夹击 "+unit.Damage;
                    break;
                case Encounter.Raiders: if(Round==3) return "劫掠 "+unit.Damage; break;
                case Encounter.Siege: if(wing && Round<=3) return "围猎 "+unit.Damage; break;
                case Encounter.Decoy: return "诱敌 "+unit.Damage;
                case Encounter.Spears:
                    if((counteredSpears & (1<<(int)unit.Slot))==0) return "反击 · 攻 "+unit.Damage;
                    break;
            }
            if(unit.Power==0) return unit==Center?"架盾":"待命";
            return (unit.Power>1?"冲锋 ":"攻击 ")+unit.Damage;
        }

        void AddWing(int index,string name,int life,bool wait=false)
        {
            var unit=new Enemy((Slot)index,name,life);
            unit.EnterBattle(this);
            unit.JustSummoned=wait;
            foreach(var buff in buffs) if(buff.Target==null) unit.Morale+=buff.Penalty;
            formation[index]=unit;
        }

        void RevealAmbush(bool early)
        {
            if(Enemies[1].MaxHealth!=0 || Enemies[2].MaxHealth!=0) return;
            for(int i=1;i<=2;i++) if(ambushWing==0 || ambushWing==i) AddWing(i,EncounterName,3,early);
        }

        void BeginEncounterRound()
        {
            interrupted=0;
            if(AmbushParty && Round==2) RevealAmbush(false);
            if(Round==1) {
                if(Special==Encounter.Spears) foreach(var unit in Enemies) if(unit.Alive) unit.Guard=Scale;
                if(Special==Encounter.Reinforcements && campaign.RequestedAid) SummonSquad();
            }
            if(Special==Encounter.Armor && Center.Alive) Center.Guard=WingCount*2*Scale;
            if(Special==Encounter.Rampart && Center.Alive && (!LimitedRampart || Round<RampartBreakRound)) {
                Center.Guard=2*Scale;
                foreach(var unit in Enemies) if(unit.Alive && unit!=Center) unit.Guard=Scale;
            }
            if(Center.Alive && (Special==Encounter.Reinforcements || Special==Encounter.Tigers))
                Center.Guard=Scale;
        }

        void EncounterHit(Enemy target,bool wounded)
        {
            bool wing=target.Slot==Slot.Left || target.Slot==Slot.Right;
            int bit=1<<(int)target.Slot;
            if(wounded && (Special==Encounter.Archers || (Special==Encounter.HorseBow &&
                (!Pending.HasValue || IsCharge(Pending) || Pending==Card.Strike || IsSwordAttack(Pending) ||
                 Pending==Card.ShieldStrike || Pending==Card.ShieldBash || IsSquadOrder(Pending)))))
                interrupted|=bit;
            if(target.Alive) {
                if(Special==Encounter.Spears && !target.Doubt && (counteredSpears & bit)==0) {
                    counteredSpears|=bit;
                    ReceiveStrike(Scale,false,out _,source:target.Name+"反击");
                }
                return;
            }
            if(AmbushParty && Round==1 && target==Center) RevealAmbush(true);
            if(Special==Encounter.Decoy && !target.Doubt) ReceiveStrike(Scale,false,out _,source:target.Name+"反击");
            if(Special==Encounter.Rampart && target==Center)
                foreach(var unit in Enemies) unit.Guard=0;
            if(wing && Special==Encounter.Armor && Center.Alive) {
                Center.Guard=Math.Min(Center.Guard,WingCount*2*Scale);
                if(WingCount==0) Center.Status.Expose(2);
            }
            if(wing && Special==Encounter.Siege && WingCount==0 && Round<=3 && Boss.Alive)
                RescuedMing=true;
        }

        void EncounterStrike(Enemy unit,bool wounded)
        {
            if(Surprise && Round==2 && !brokeMorale && !LastDodged) {
                Boost(campaign.GarrisonHeld==false ? -2 : -1,0,2); // expires after the next player turn
                brokeMorale=true;
            }
            if(Special==Encounter.Mountain && unit!=Center && wounded && !exposed) {
                Status.Expose(2);
                exposed=true;
            }
        }

        bool EndEncounterRound()
        {
            bool active=false;
            foreach(var unit in Enemies) if(unit.Alive && !unit.Doubt && !unit.JustSummoned) {
                active=true;
                if(Special==Encounter.Cao && Round==1) unit.Guard=Scale;
            }
            if(Special==Encounter.FordAmbush && Center.Alive && !Center.Doubt && Round%2==1) Center.Guard=2*Scale;
            if(Yiling && Boss.Alive && !Boss.Doubt && Round==3 && WingCount<2) {
                int index=Enemies[1].Alive?2:1;
                AddWing(index,Enemies[index].Name,3+campaign.Act);
                Report+=" 陆逊增援"+(index==1?"左":"右")+"翼。";
            }
            if(active && Special==Encounter.Supplies && Round==2) {
                NextGrainPenalty++;
                Report+=" 粮道被截，下轮粮草 −1。";
            }
            if(active && Special==Encounter.Raiders && Round==3) {
                SuppliesTaken=true;
                Report+=" 下轮全歼可追回军需。";
            }
            int period=Special==Encounter.Yanmen ? 3 : Special==Encounter.Reinforcements ? 2 : 0;
            if(period>0 && Round%period==0 && !Boss.Doubt && WingCount<2) {
                int index=Enemies[1].Alive?2:1;
                AddWing(index,Enemies[index].Name,3);
                Report+=" 敌军补充一翼。";
            }
            if(((Special==Encounter.WeiScout || Special==Encounter.Nomad) && Round>=WithdrawalRound && active) ||
               (Special==Encounter.Chieftain && Round>=6 && !Boss.Doubt)) {
                foreach(var unit in Enemies) if(unit.Alive) unit.Escaped=true;
                if(Special==Encounter.WeiScout) campaign.GrainRaid=true;
                Report=EncounterName+"已撤离，本场战斗无奖励。"+(campaign.GrainRaid?"下一战起手粮草 −1。":"");
                Finish(Phase.Escaped);
                return true;
            }
            return false;
        }
    }

    // 敌军阵位始终按中、左、右、主将排列。所有增援及冲锋均由战斗轮次驱动。
    public sealed partial class Battle
    {
        public bool Wujiang { get; }
        internal bool RiverFight => Wujiang || Special==Encounter.FerryScout ||
            Special==Encounter.MarshRiders || Special==Encounter.Dongcheng;
        internal int RiverLimit => Wujiang || Special==Encounter.Dongcheng ? 3 : PursuitRounds(Special,easyChapterFight);
        internal int ArrivalRound { get; private set; }
        internal bool PursuersHere => ArrivalRound!=0;
        internal int FerryRemainder { get; private set; }
        internal const int RiverGuardLife=80;
        internal bool FerryTaken => Wujiang && PursuersHere && FerryRemainder==0;
        internal bool ReturnOrder => Wujiang && campaign.RiverOrder==WujiangOrder.Return;
        internal int XiangLife { get; private set; }
        internal bool XiangPresent => HasAlly(BattleAlly.Xiang);
        internal int ChargeBefore { get; private set; }
        internal bool XiangFell => ChargeBefore>0;
        internal int ChargeRemainder => ChargeBefore<100 ? 1 : 20;
        internal int ChargeRound => ArrivalRound+2;
        internal string RiverObjective => Wujiang ? (PursuersHere ? "击退灌婴" : "争夺渡船，再击退灌婴") :
            Special==Encounter.Dongcheng && PursuersHere ? "击退赤泉侯" : "全歼敌军";
        internal string RiverRules {
            get {
                if(!Wujiang) return RiverObjective+"。"+(PursuersHere ? "追兵已到。" : EncounterRule);
                string text=!PursuersHere ? $"争夺渡船 · 含本轮还可打 {RiverLimit-Round+1} 轮。全歼后追兵狐疑、破绽各 1 轮。超时换阵，剩余生命均分加给三队 80 血卫骑。" :
                    FerryTaken ? (Round==ArrivalRound ? "夺船成功 · 追兵本轮停手，承伤增加 50%。" : "渡船已夺下。") :
                    $"夺舟军共剩 {FerryRemainder} 血，卫骑左、中、右 {Enemies[1].MaxHealth}、{Center.MaxHealth}、{Enemies[2].MaxHealth} 血。"+(BossProtected?"亲卫骑保护灌婴。":"");
                if(ReturnOrder && !XiangFell && (!PursuersHere || XiangPresent))
                    text+=(PursuersHere?$"还可打 {ChargeRound-Round} 轮，第 {ChargeRound} 轮开始":"灌婴到场两轮后")+"项羽冲锋战死，灌婴剩 20 血，原不足 100 则剩 1 血。";
                if(XiangFell) text+="项羽已战死。";
                return text+"击退灌婴即可渡江，不能主动撤离。";
            }
        }

        Enemy[] RiverFormation(int act)
        {
            bool advanced=act>1 || campaign.CurrentSkirmishTier==SkirmishTier.Advanced;
            var line=new Enemy[4];
            for(int i=0;i<line.Length;i++) line[i]=new Enemy((Slot)i,0);
            switch(Special) {
                case Encounter.FerryScout:
                    EncounterName="渡口探骑";
                    EncounterRule=$"两哨轮流射击。第 {RiverLimit+1} 轮追骑赶到。";
                    line[1]=new Enemy(Slot.Left,"左哨骑",easyChapterFight?3:advanced?6:4);
                    line[2]=new Enemy(Slot.Right,"右哨骑",easyChapterFight?3:4);
                    break;
                case Encounter.MarshRiders:
                    EncounterName="大泽弩骑";
                    EncounterRule="弩骑上弦后射 30。第 3 轮增援弩手。";
                    line[0]=new Enemy(Slot.Center,"汉军弩骑",6);
                    line[1]=new Enemy(Slot.Left,"汉军轻骑",advanced?6:4);
                    break;
                case Encounter.Dongcheng:
                    EncounterName="东城围骑";
                    EncounterRule="两翼轮刺。第 4 轮赤泉侯入场，届时击退他即可突围。";
                    line[0]=new Enemy(Slot.Center,"汉军都尉",act==1?10:14);
                    line[1]=new Enemy(Slot.Left,"东城左骑",4);
                    line[2]=new Enemy(Slot.Right,"东城右骑",4);
                    break;
                default:
                    line[0]=new Enemy(Slot.Center,"夺舟校尉",10);
                    line[1]=new Enemy(Slot.Left,"汉军左骑",act==1?6:8);
                    line[2]=new Enemy(Slot.Right,"汉军右骑",act==1?6:8);
                    break;
            }
            return line;
        }

        // Keep each surviving squad in its file when Xiang joins, falls or a new squad replaces the oldest.
        int OpenRiverFile()
        {
            int occupied=Yiling && !RoadOpen ? (1<<(int)Slot.Left)|(1<<(int)Slot.Right) : XiangPresent ? 1<<(int)Slot.Left : 0;
            foreach(var rider in Riders) if(rider.RiverFile>=0) occupied|=1<<rider.RiverFile;
            for(int file=0;file<FormationSize;file++) if((occupied & (1<<file))==0) return file;
            throw new InvalidOperationException("No free river file");
        }

        void DeployXiang()
        {
            if(XiangFell || !TryDeployAlly(BattleAlly.Xiang)) return;
            XiangLife=60;
            foreach(var rider in Riders)
                if(rider.RiverFile<0 || rider.RiverFile==(int)Slot.Left) rider.RiverFile=OpenRiverFile();
        }
        void HurtXiang(int amount)
        {
            XiangLife=Math.Max(0,XiangLife-amount);
            if(XiangLife>0) return;
            WithdrawAlly(BattleAlly.Xiang);
            RemoveFromPile(Hand,Card.Overlord);
            RemoveFromPile(Deck,Card.Overlord);
            RemoveFromPile(Discard,Card.Overlord);
        }

        void BeginRiverRound()
        {
            if(!PursuersHere && (Round>RiverLimit || Wujiang && Cleared)) {
                ArrivalRound=Round;
                switch(Special) {
                    case Encounter.FerryScout: AddWing(0,"汉军追骑",easyChapterFight?3:4); break;
                    case Encounter.MarshRiders: AddWing(2,"汉军弩手",4); break;
                    case Encounter.Dongcheng: AddWing(3,"赤泉侯",campaign.Act==1?12:16); break;
                    default: ReplaceFerryArmy(); break;
                }
                Report+=" "+RiverObjective+"。";
            }
            if(!ReturnOrder || !PursuersHere || Round!=ChargeRound || !XiangPresent || !Boss.Alive) return;
            ChargeBefore=Boss.Health;
            Boss.Health=ChargeRemainder;
            HurtXiang(XiangLife);
            Report+=$" 项羽越阵冲锋，灌婴 {ChargeBefore} → {ChargeRemainder}，项羽战死。";
        }

        void ReplaceFerryArmy()
        {
            foreach(var e in Enemies) if(e.Alive) FerryRemainder+=e.Health;
            // 旧军离场后，跨轮士气效果只能在我方到期，不能回加给新敌人。
            for(int i=0;i<buffs.Count;i++) {
                var b=buffs[i]; b.Penalty=0; b.Target=null; buffs[i]=b;
            }
            var next=new[] {
                new Enemy(Slot.Center,FerryTaken?"":"亲卫骑",FerryTaken?0:RiverGuardLife/Scale),
                new Enemy(Slot.Left,FerryTaken?"汉精骑":"左卫骑",FerryTaken?6:RiverGuardLife/Scale),
                new Enemy(Slot.Right,FerryTaken?"":"右卫骑",FerryTaken?0:RiverGuardLife/Scale),
                new Enemy(Slot.Boss,"灌婴",campaign.Act==1?24:30)
            };
            for(int i=0;i<4;i++) {
                var e=next[i];
                // 零头先给左，再给中。按生命点分配，不按十点单位取整。
                int order=i==1?0:i==0?1:2;
                int bonus=i==3 ? 0 : FerryRemainder/3+(order<FerryRemainder%3?1:0);
                e.EnterBattle(this,bonus);
                if(FerryTaken && e.Alive) { e.Doubt=true; e.Status.Expose(1); }
                formation[i]=e;
            }
            if(ReturnOrder) DeployXiang();
        }

        internal int RiverPower(Enemy e,int ahead)
        {
            int turn=e.PursuitTurn+ahead;
            bool left=e.Slot==Slot.Left;
            switch(Special) {
                case Encounter.FerryScout: return e==Center ? (turn==0?0:1) : (turn%2==0)==left?1:0;
                case Encounter.MarshRiders: return left?1:turn%2==0?0:e==Center?3:2;
                case Encounter.Dongcheng:
                    if(e==Boss) return turn==0?0:turn%2==1?2:3;
                    return e==Center ? 1+turn%2 : (turn%2==0)==left?1:0;
                default:
                    if(!PursuersHere) return e==Center ? 1+turn%2 : 1;
                    if(turn==0) return 0;
                    return e==Boss && turn%2==0?2:1;
            }
        }
        internal string RiverIntent(Enemy e)
        {
            if(e.Power==0) {
                if(PursuersHere && e.PursuitTurn==0) return "整队";
                return Special==Encounter.MarshRiders?"上弦":"待命";
            }
            return (e.TargetsXiang?"项羽 ":e.SweepsXiang?"全军 ":"攻击 ")+e.Damage;
        }
    }
}
