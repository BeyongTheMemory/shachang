using System;
using System.Collections.Generic;

namespace Shachang
{
    // Row-major order in CavalryCards.png.
    public enum Card
    {
        Strike, Guard, Cavalry, Retreat, Charge,
        Wind, Dust, Counter, Tiger, Elite,
        MassCharge, Scout, Drum, FirstDrum, SecondDrum,
        ThirdDrum, Doubt, Thunder, Supply, Draw
    }

    public readonly struct Tactic
    {
        public readonly string Name, Text, Detail;
        public readonly int Cost;
        public readonly bool Exhaust;
        public Tactic(string name, int cost, string text, string detail, bool exhaust = false)
        { Name = name; Cost = cost; Text = text; Detail = detail; Exhaust = exhaust; }
    }

    public enum Phase { Command, Held, Overrun }

    // Version SC1. Keep integer overflow and sampling identical on Mono and IL2CPP.
    public sealed class RunRandom
    {
        uint state;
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
        public override string ToString() => $"{Kind}{Index}{(Pick<0?"X":Pick.ToString())}";

        // Verify a complete transcript against the rules before replacing a live run.
        public static bool TryRead(string input,out int seed,out RunAction[] actions)
            => TryRead(input,out seed,out actions,out _);

        public static bool TryRead(string input,out int seed,out RunAction[] actions,out string version)
        {
            version=Battle.Version;
            seed=0;
            actions=Array.Empty<RunAction>();
            if(string.IsNullOrWhiteSpace(input) || input.Length>4096) return false;
            string[] parts=input.Trim().Split('-');
            bool code=parts.Length==3 && (parts[0]==Battle.Version || parts[0]=="SC1");
            if(!code && parts.Length!=1) return false;
            if(!int.TryParse(parts[code?1:0],out seed) || seed<0) return false;
            if(!code) return true;
            string log=parts[2];
            if(log.Length%3!=0) return false;
            version=parts[0];
            var check=new Battle(seed,version);
            var parsed=new RunAction[log.Length/3];
            for(int i=0;i<parsed.Length;i++) {
                int offset=i*3;
                char kind=log[offset], arg=log[offset+2];
                int index=log[offset+1]-'0', pick=arg=='X'?-1:arg-'0';
                if(index<0 || index>9 || (arg!='X' && (pick<0 || pick>9)) || check.State!=Phase.Command) return false;
                switch(kind) {
                    case 'P':
                        if(pick>=check.Enemies.Count || !check.Play(index,pick<0?null:check.Enemies[pick])) return false;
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
                parsed[i]=new RunAction(kind,index,pick);
            }
            actions=parsed;
            return true;
        }
    }
    public enum Kit { Rations, Medicine, Smoke, BrickForJade }
    public enum Treasure { Seal, Bow, Saddle }

    public enum Slot { Center, Left, Right, Boss }

    public sealed class Enemy
    {
        public readonly Slot Slot;
        public readonly string Name;
        public readonly int MaxHealth;
        public int Health { get; internal set; }
        public bool Alive => Health>0;
        public bool Doubt { get; internal set; }
        public int Morale { get; internal set; }
        public int Power { get; private set; }
        public int NextPower { get; private set; }
        public bool Attacking => Alive && !Doubt && Power>0;
        public int Damage => Attacking ? Math.Max(0,Power+Morale) : 0;
        public string Intent => Doubt ? "狐疑" : Power==0 ? "整备" : (Power==2?"猛攻 ":"攻击 ")+Damage;
        public int Forecast => Doubt ? Power : NextPower;

        internal Enemy(Slot slot,string name,int health,RunRandom random)
        {
            Slot=slot; Name=name; MaxHealth=Health=health;
            Power=Roll(random);
            NextPower=Roll(random);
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
            if(Doubt) { Doubt=false; return; }
            Power=NextPower;
            NextPower=Roll(random);
        }
    }

    public sealed class Rider
    {
        public int Life { get; internal set; } = 1;
        public bool Elite { get; internal set; }
        public int Multiplier => Elite ? 2 : 1;
    }

    // All effects resolve here, independent of rendering and animation timing.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    public sealed class Battle
    {
        public const int HandLimit=10;
        public const string Version="SC2";
        public readonly string RulesVersion;
        readonly System.Text.StringBuilder history=new System.Text.StringBuilder();
        public string ReplayCode => $"{RulesVersion}-{Seed}-{history}";
        public const int MaxGrain = 3, MaxHealth = 20, EnemyMax = 40, Limit = 8;
        public const int FormationSize = 3, BagCapacity = 3, HandSize = 5;
        public static readonly Tactic[] Cards = {
            new Tactic("出击",1,"造成 2 点\n伤害","造成 2 点伤害。"),
            new Tactic("防御",1,"获得 1 点\n防御","本回合获得 1 点防御。"),
            new Tactic("骑兵队",1,"召唤 1 血\n回合初攻击","召唤一队骑兵，共享 1 血。回合初造成等同距离的伤害。"),
            new Tactic("后撤",1,"距离 +1","与敌人距离增加 1。"),
            new Tactic("冲锋",2,"距离 ×3 伤\n距离清零","造成距离 × 3 伤害，随后失去所有距离。"),
            new Tactic("疾如风",1,"每次增距\n额外 +1","本战每次增加距离时额外加 1，可叠加。"),
            new Tactic("一骑绝尘",1,"距离 +3\n消失","距离增加 3，使用后消失。",true),
            new Tactic("回马枪",1,"伤害 1\n增距后为 3","造成 1 点伤害，若本回合增加过距离则改为 3 点。"),
            new Tactic("虎豹骑",2,"普通骑兵\n全部升级","普通骑兵每队升至 3 血，回合初攻击两倍距离。"),
            new Tactic("天下骁锐",1,"虎豹骑各\n攻击两次","场上所有虎豹骑立即各攻击两次。"),
            new Tactic("骑兵队，冲锋！",2,"冲锋并齐攻\n清距·消失","造成距离 × 3 伤害，全体骑兵攻击后清空距离。本牌消失。",true),
            new Tactic("斥候",1,"预看下轮\n持续 3 轮","持续 3 轮，额外预告各敌人下轮的基础攻击。"),
            new Tactic("擂鼓",1,"士气 +1\n持续 2 回合","己方士气增加 1，持续 2 回合。"),
            new Tactic("一鼓作气",1,"士气 +1\n消失·续鼓","士气加 1 持续 1 回合。消失，抽牌库加入再而衰。",true),
            new Tactic("再而衰",1,"己 +1 敌 −2\n消失·续鼓","士气己方加 1、目标减 2，持续 1 回合。消失，加入三而竭。",true),
            new Tactic("三而竭",1,"己 +5 敌 −5\n2 回合·消失","双方士气分别 +5 和 −5，持续 2 回合。本牌消失。",true),
            new Tactic("难知如阴",2,"狐疑 1 轮\n敌人停手","使目标狐疑，跳过一次行动，下一轮继续原行动。"),
            new Tactic("动如雷霆",3,"获得额外\n一个回合","结束回合后再行动一回合，期间敌人不会行动。"),
            new Tactic("粮草先行",1,"粮草 +2","支付 1 粮草后获得 2 粮草，可超过 3。"),
            new Tactic("无中生有",1,"抽 2 张牌","立即抽 2 张牌。")
        };
        public static readonly string[] KitNames = { "军粮", "金疮药", "烟幕", "抛砖引玉" };
        public static readonly string[] KitEffects = { "粮草 +1", "恢复 3 生命", "距离 +1", "弃 1 张手牌，抽 3 张牌" };
        public static string KitDescription(Kit kit) => KitNames[(int)kit]+"  ·  "+KitEffects[(int)kit];
        public const string FormationLabel = "阵势";
        public static readonly string[] TreasureNames = { "将印  ·  "+FormationLabel+" +1", "强弓  ·  士气 +1", "马鞍  ·  每回合开始获得 1 点基础防御" };
        public static bool IsAttack(Card card) => card==Card.Strike || card==Card.Counter ||
            card==Card.Charge || card==Card.Elite || card==Card.MassCharge;
        public static bool NeedsTarget(Card card) => IsAttack(card) || card==Card.Doubt || card==Card.SecondDrum;

        public readonly int Seed;
        readonly RunRandom random;
        public int Round { get; private set; } = 1;
        public int Health { get; private set; } = MaxHealth;
        public IReadOnlyList<Enemy> Enemies { get; }
        public Enemy Center => Enemies[(int)Slot.Center];
        public Enemy Boss => Enemies[(int)Slot.Boss];
        public Enemy PendingTarget { get; private set; }
        public readonly Slot?[] OpeningTargets=new Slot?[FormationSize];
        public int Guard { get; private set; }
        public int Grain { get; private set; }
        public int Distance { get; private set; }
        public int Wind { get; private set; }
        public bool GainedDistance { get; private set; }
        public int ScoutRounds { get; private set; }
        public int ExtraTurns { get; private set; }
        public bool IsExtraTurn { get; private set; }
        public Phase State { get; private set; }
        public Card? Pending { get; private set; }
        public readonly List<Card> Hand = new List<Card>(), Deck = new List<Card>(),
            Discard = new List<Card>(), Exhausted = new List<Card>();
        public readonly List<Rider> Riders = new List<Rider>();
        public readonly List<Kit> Bag = new List<Kit>(BagCapacity) { Kit.BrickForJade };
        public readonly List<Treasure> Treasures = new List<Treasure>();
        public string Loot { get; private set; }
        public string Report { get; private set; } = "魏军已至山口。击败张郃，或守住八轮。";
        public int LastRiderDamage { get; private set; }
        public int Incoming {
            get {
                int total=0;
                foreach(var enemy in Enemies) total+=enemy.Damage;
                return total;
            }
        }
        public bool EnemyActs {
            get {
                if(ExtraTurns>0) return false;
                foreach(var enemy in Enemies) if(enemy.Attacking) return true;
                return false;
            }
        }
        public int Morale { get; private set; }
        public int FormationBonus { get; private set; }

        struct Buff { public int Ally, Penalty, Turns; public Enemy Target; }
        readonly List<Buff> buffs = new List<Buff>();

        public Battle(int seed,string version=Version)
        {
            RulesVersion=version;
            Seed = seed;
            random = new RunRandom(seed);
            for(int i=0;i<HandSize;i++) Deck.Add((Card)i);
            Shuffle();
            // Guarantee a playable example of every starter in the first hand.
            for(int i=HandSize-1;i>=0;i--) Deck.Add((Card)i);
            Enemies=Array.AsReadOnly(new[] {
                new Enemy(Slot.Center,"中军",6,random),
                new Enemy(Slot.Left,"左军",4,random),
                new Enemy(Slot.Right,"右军",4,random),
                new Enemy(Slot.Boss,"张郃",EnemyMax,random)
            });
            Begin();
        }

        void Shuffle()
        {
            for(int i=Deck.Count-1;i>0;i--) {
                int j=random.Next(i+1);
                Card card=Deck[i];
                Deck[i]=Deck[j];
                Deck[j]=card;
            }
        }

        void Refill()
        {
            if(Deck.Count!=0 || Discard.Count==0) return;
            Deck.AddRange(Discard);
            Discard.Clear();
            Shuffle();
        }

        public void Draw(int count)
        {
            for(int i=0;i<count && Hand.Count<HandLimit;i++) {
                Refill();
                if(Deck.Count==0) break;
                Hand.Add(Deck[Deck.Count-1]);
                Deck.RemoveAt(Deck.Count-1);
                Refill();
            }
        }

        public void DiscardAt(int index)
        {
            Discard.Add(Hand[index]);
            Hand.RemoveAt(index);
        }

        // SC1 replays, including manual takeover, keep their original grain costs.
        public int Cost(Card card) => RulesVersion=="SC1" && card==Card.Cavalry ? 2 : Cards[(int)card].Cost;

        public string Blocked(int index)
        {
            if(State!=Phase.Command || Pending.HasValue || index<0 || index>=Hand.Count) return "当前无法出牌";
            return Grain<Cost(Hand[index]) ? "粮草不足" : null;
        }

        public bool CanTarget(Card card,Enemy target)
        {
            if(!NeedsTarget(card)) return target==null;
            if(target==null || !target.Alive || Enemies[(int)target.Slot]!=target) return false;
            return !IsAttack(card) || target!=Boss || !Center.Alive;
        }

        public bool Commit(int index,Enemy target=null)
        {
            if(Blocked(index)!=null || !CanTarget(Hand[index],target)) return false;
            history.Append(new RunAction('P',index,target==null?-1:(int)target.Slot));
            Pending=Hand[index];
            PendingTarget=target;
            Grain-=Cost(Pending.Value);
            Hand.RemoveAt(index);
            return true;
        }

        public void Resolve()
        {
            if(!Pending.HasValue) return;
            Card card=Pending.Value;
            Enemy target=PendingTarget;
            Pending=null;
            PendingTarget=null;
            LastRiderDamage=0;
            switch(card) {
                case Card.Strike: Hit(target,2); break;
                case Card.Guard: Defend(); break;
                case Card.Cavalry:
                    if(Riders.Count==FormationSize) Riders.RemoveAt(0);
                    Riders.Add(new Rider());
                    break;
                case Card.Retreat: GainDistance(1); break;
                case Card.Charge: Hit(target,ChargeBase); Distance=0; break;
                case Card.Wind: Wind++; break;
                case Card.Dust: GainDistance(3); break;
                case Card.Counter: Hit(target,CounterBase); break;
                case Card.Tiger:
                    foreach(var rider in Riders) {
                        if(rider.Elite) continue;
                        rider.Elite=true;
                        rider.Life=3;
                    }
                    break;
                case Card.Elite: CavalryAttack(true,target); break;
                case Card.MassCharge: Hit(target,ChargeBase); CavalryAttack(false,target); Distance=0; break;
                case Card.Scout: ScoutRounds=3; break;
                case Card.Drum: Boost(1,0,2); break;
                case Card.FirstDrum: Boost(1,0,1); Deck.Add(Card.SecondDrum); break;
                case Card.SecondDrum: Boost(1,-2,1,target); Deck.Add(Card.ThirdDrum); break;
                case Card.ThirdDrum: Boost(5,-5,2); break;
                case Card.Doubt: target.Doubt=true; break;
                case Card.Thunder: ExtraTurns++; break;
                case Card.Supply: Grain+=2; break;
                case Card.Draw: Draw(2); break;
            }
            // The resolving draw card cannot draw itself.
            (Cards[(int)card].Exhaust ? Exhausted : Discard).Add(card);
        }

        public bool Play(int index,Enemy target=null)
        {
            if(!Commit(index,target)) return false;
            Resolve();
            return true;
        }

        public void ChangeFormationBonus(int delta) => FormationBonus+=delta;
        public void ChangeMorale(int delta) => Morale+=delta;
        public int GuardValue => Math.Max(0,1+FormationBonus);
        public int Damage(int value) => Math.Max(0,value+Morale);
        public int CounterBase => GainedDistance ? 3 : 1;
        public int ChargeBase => Distance*3;
        void Defend() => Guard+=GuardValue;
        void GainDistance(int value) { Distance+=value+Wind; GainedDistance=true; }
        void Hit(Enemy target,int value)
        {
            if(!target.Alive || (target==Boss && Center.Alive)) return;
            target.Health=Math.Max(0,target.Health-Damage(value));
            if(!Boss.Alive) State=Phase.Held;
        }

        // Only automatic opening attacks can pick a new foe between squads.
        // A played attack keeps its single target even when the first hit kills it.
        void CavalryAttack(bool eliteOnly,Enemy selected=null)
        {
            LastRiderDamage=0;
            if(selected==null) Array.Clear(OpeningTargets,0,OpeningTargets.Length);
            for(int i=0;i<Riders.Count && Boss.Alive;i++) {
                var rider=Riders[i];
                if(eliteOnly && !rider.Elite) continue;
                Enemy target=selected;
                if(target==null) {
                    target=Enemies[i];
                    if(!target.Alive) target=Center.Alive ? Center : Boss;
                    OpeningTargets[i]=target.Slot;
                }
                int before=target.Health;
                Hit(target,Distance*rider.Multiplier);
                if(eliteOnly) Hit(target,Distance*rider.Multiplier);
                LastRiderDamage+=before-target.Health;
            }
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
            Morale+=ally;
            ApplyPenalty(buff,1);
            buffs.Add(buff);
        }

        void TickBuffs()
        {
            for(int i=buffs.Count-1;i>=0;i--) {
                var buff=buffs[i];
                if(--buff.Turns>0) { buffs[i]=buff; continue; }
                Morale-=buff.Ally;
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
            if(State!=Phase.Command || Pending.HasValue || index<0 || index>=Bag.Count) return false;
            if(Bag[index]!=Kit.BrickForJade && discardIndex!=-1) return false;
            switch(Bag[index]) {
                case Kit.Rations: Grain++; break;
                case Kit.Medicine: Health=Math.Min(MaxHealth,Health+3); break;
                case Kit.Smoke: GainDistance(1); break;
                case Kit.BrickForJade:
                    if(discardIndex<0 || discardIndex>=Hand.Count) return false;
                    DiscardAt(discardIndex);
                    Draw(3);
                    break;
                default: return false;
            }
            history.Append(new RunAction('K',index,discardIndex));
            Bag.RemoveAt(index);
            return true;
        }

        public void Acquire(Treasure item)
        {
            if(Treasures.Contains(item)) return;
            Treasures.Add(item);
            if(item==Treasure.Seal) ChangeFormationBonus(1);
            if(item==Treasure.Bow) ChangeMorale(1);
        }

        void TakeHit()
        {
            int damage=Math.Max(0,Incoming-Guard), absorbed=0;
            while(damage>0 && Riders.Count>0) {
                var rider=Riders[0];
                int loss=Math.Min(damage,rider.Life);
                rider.Life-=loss;
                absorbed+=loss;
                damage-=loss;
                if(rider.Life==0) Riders.RemoveAt(0);
            }
            Health=Math.Max(0,Health-damage);
            Report=$"敌军合计 {Incoming}  ·  防御抵消 {Math.Min(Incoming,Guard)}，骑兵承受 {absorbed}，中军受到 {damage} 点伤害。";
        }

        void Begin()
        {
            State=Phase.Command;
            Grain=MaxGrain;
            GainedDistance=false;
            if(Treasures.Contains(Treasure.Saddle)) Defend();
            CavalryAttack(false);
            if(LastRiderDamage>0) Report+=$" 骑兵造成 {LastRiderDamage} 点伤害。";
            if(State==Phase.Command) Draw(HandSize);
        }

        public void EndRound()
        {
            if(State!=Phase.Command || Pending.HasValue) return;
            history.Append(new RunAction('E',0,-1));
            Loot=null;
            while(Hand.Count>0) DiscardAt(Hand.Count-1);
            IsExtraTurn=ExtraTurns>0;
            if(IsExtraTurn) {
                ExtraTurns--;
                Report="动如雷霆，获得额外回合。";
            } else {
                TakeHit();
                foreach(var enemy in Enemies) enemy.FinishTurn(random);
            }
            Guard=0;
            TickBuffs();
            if(IsExtraTurn) { Begin(); return; }
            if(ScoutRounds>0) ScoutRounds--;
            if(Health==0) { State=Phase.Overrun; return; }
            if(Round==Limit) { State=Phase.Held; return; }
            GiveLoot();
            Round++;
            Begin();
        }

        void GiveLoot()
        {
            if(Round%2==0) {
                var item=(Treasure)(Round/2-1);
                Acquire(item);
                Loot="获得宝物  "+TreasureNames[(int)item];
            } else {
                var kit=(Kit)(Round/2%KitNames.Length);
                Loot=AddKit(kit) ? "获得锦囊  "+KitDescription(kit) : "锦囊袋已满，原锦囊保留";
            }
        }

    }
}
