// Compile alongside the two shipping engines. This file implements decisions and
// measurements only. Even counterfactuals enter the real room before any draw.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Shachang;
using static Shachang.Card;

static class Balance
{
    static readonly StarterSet[] Roles={StarterSet.Cavalry, StarterSet.Archer, StarterSet.Infantry, StarterSet.Shield};
    static readonly Card[] All=(Card[])Enum.GetValues(typeof(Card));
    static string Version=Campaign.Version;
    static void Require(bool ok,string message) { if(!ok) throw new Exception(message); }
    static Campaign Replay(string code)
    {
        Require(RunAction.TryRead(code,out _,out _,out _,out _,out var c) &&
            c!=null && c.ReplayCode==code && c.RulesVersion==Version,"replay mismatch "+code);
        return c;
    }

    static Card[] Pool(StarterSet role)
    {
        var c=new Campaign(0,Version,0,role,tianUnlocks:Campaign.TianMask,
            startingWins:Campaign.HasCardProgress(Version)?CardGroup.Limit:0);
        return c.RegularCards().Concat(c.TianCards(false)).Concat(c.Deck).Distinct().OrderBy(x=>x).ToArray();
    }
    static string Row(params object[] cells) => string.Join("\t",cells);
    static void Audit()
    {
        Require(Battle.Cards.Length==All.Length,"card IDs");
        var pools=Roles.ToDictionary(r=>r,Pool);
        foreach(var role in Roles) {
            var c=new Campaign(12,Version,0,role);
            Require(c.Profession==role && c.Deck.SequenceEqual(Battle.StarterDeck(Version,role)) &&
                Replay(c.ReplayCode).Deck.SequenceEqual(c.Deck),"starter "+role);
            if(c.AwaitingDecision) Require(c.Decide(2) && c.Continue(),"council");
            Require(c.Enter(0),"opening");
            var g=c.Fight;
            Require(g.RulesVersion==Version && g.Scale==Battle.Unit && g.HealthLimit==c.HealthLimit &&
                g.Hand.Concat(g.Deck).OrderBy(x=>x).SequenceEqual(c.Deck.OrderBy(x=>x)) &&
                Replay(c.ReplayCode).Fight.Hand.SequenceEqual(g.Hand),"opening mismatch "+role);
            Console.Error.WriteLine(Row(Version,role,c.HealthLimit,c.Deck.Count,pools[role].Length,string.Join(",",c.Deck)));
        }
        Console.WriteLine("id\tcard\tname\trank\tcost\troles\tstate\tdetail");
        foreach(var k in All) {
            var t=Battle.CardInfo(k,Version);
            Require(t.Equals(Battle.Cards[(int)k]) && t.Name.Length>0,"card mismatch "+k);
            string roles=string.Join(",",Roles.Where(r=>pools[r].Contains(k)));
            string state=t.Temporary?"temporary":t.Unplayable?"unplayable":roles.Length>0?"pool":"outside";
            Console.WriteLine(Row((int)k,k,t.Name,Battle.RankOf(k),t.Cost,roles,state,t.Detail.Replace("\n"," ")));
        }
        var path="Tests/ChapterVictory"+Version+".txt";
        if(!File.Exists(path)) path=Directory.GetFiles("Tests","ChapterVictorySC*.txt").OrderBy(x=>x).Last();
        var fixture=File.ReadAllText(path).Trim();
        Require(Replay(Version+fixture.Substring(fixture.IndexOf('-'))).Complete,"golden replay");
        Console.Error.WriteLine("Victory actions verified under "+Version+" from "+path);
        Console.Error.WriteLine("Encounter IDs "+string.Join(",",Enum.GetNames(typeof(Encounter))));
    }

    // Utility scores are policy preferences, never damage or resource changes.
    static bool Defensive(Card k) => k==Guard || k==BowGuard || k==SwordGuard || k==ShieldGuard;
    static bool skipRecruit, skipFlank, skipTraining, skipStringWind, skipSchoolBridges, skipBloodRecruit, skipHoldGround;
    static int flankDraft=9;
    static bool HasPowerSource(Campaign c) => c.Owns(Treasure.SteelBow) || c.Owns(Treasure.TigerBow) ||
        c.Deck.Any(card=>(card>=DrawString && card<=PullString) || (card>=MoonBow && card<=StandStill));
    static int Draft(Card k,Campaign c=null)
    {
        switch(k) {
            case DodgeIntent: case HoldGround: case BloodRecruit: case VolleyPower:
                if(skipSchoolBridges || (k==BloodRecruit && skipBloodRecruit) || (k==HoldGround && skipHoldGround) ||
                    (c!=null && c.Deck.Contains(k))) return 0;
                if(k==VolleyPower && c!=null && !c.Deck.Contains(DoubleShot) && !c.Deck.Contains(Barrage)) return 0;
                return 9;
            case StringWind:
                return skipStringWind || (c!=null && (c.Deck.Contains(k) || !HasPowerSource(c))) ? 0 : 9;
            case SwordTraining: return skipTraining?0:9;
            case ChargeRecruit: return skipRecruit?0:9;
            case FlankingRide: return skipFlank?0:flankDraft;
            case Flood: case United: case PaperStrategy: case LeaveNoTrace: return 14;
            case ArrowRain: case LastShot: case ShieldSpikes: case GuardAssault:
            case SwordWave: case LoneStrike: case Dust: case Relentless: case Supply: return 12;
            case Drum: case Weaken: case ShieldCrash: case DoubleShot: case Recruit:
            case Swallow: case FlyingSword: case FindGap: case Trample: case ShieldBash:
            case ShieldReinforcements: case SwallowTurn: case Nock: case DrawString: return 10;
            case Dismantle: case Thunder: case Precision: return 0;
        }
        if(Battle.IsStarter(k)) return 1;
        return Battle.RankOf(k)==CardRank.Tian?9:Battle.IsAttack(k)?7:
            Battle.Cards[(int)k].Cost==0?6:Battle.RankOf(k)==CardRank.Di?5:4;
    }
    static int Choice(Battle g,int i)
    {
        Card k=g.Hand[i];
        if(k==Lamplight) return Enumerable.Range(0,g.Discard.Count).OrderByDescending(j=>Draft(g.Discard[j])).First();
        if(!Battle.RequiresChoice(k)) return -1;
        if(k==FreeStep) return 0;
        var cards=g.ChoiceCards(i);
        int count=g.RequiredPicks(k,cards.Count), mask=0;
        foreach(int j in Enumerable.Range(0,cards.Count).OrderBy(j=>(k==ScoutPath?-1:1)*Draft(cards[j]))) {
            if(k==ChangeOrder && !Battle.CanExchange(cards[j])) continue;
            if(count==0 || (count<0 && Draft(cards[j])>1)) break;
            mask|=1<<j;
            count--;
        }
        return mask;
    }
    static int Score(Battle g,int index,Enemy e,int risk,bool careful)
    {
        Card k=g.Hand[index];
        int cost=g.CostAt(index);
        bool danger=risk>0 && !g.GuardLocked;
        if(k==MountainExit || k==BoatExit || k==Recall) return 5000;
        if(k==Supply || k==FieldRations || k==Forage || k==GrainRaid) return 980;
        if(k==Flood || Battle.IsAreaAttack(k)) {
            int total=0;
            foreach(var foe in g.Enemies) if(foe.Alive) total+=Math.Min(foe.Health,g.PreviewAttack(k,foe));
            return total>0?65+total:0;
        }
        if(e!=null && Battle.IsAttack(k)) {
            int hit=g.PreviewAttack(k,e);
            if(hit<=0) return 0;
            bool kill=hit>=e.Health+e.Guard;
            if(kill && (e==g.Boss || g.Enemies.Count(x=>x.Alive)==1)) return 2000-cost;
            int focus=e==g.Boss?42:e==g.Center && !g.Leaderless?29:0;
            if(!g.Leaderless && e!=g.Boss && e!=g.Center && g.BossProtected && !kill) focus-=12;
            return 32+Math.Min(hit,e.Health+e.Guard)/Math.Max(1,cost)+focus+
                (kill?75+Math.Min(50,e.Damage):0)+(cost==0?65:0)+(k==InsightStrike?12:0);
        }
        if(Defensive(k)) return danger?(careful?92:39):g.Shield && (g.Hand.Contains(ShieldBash)||g.Hand.Contains(GuardAssault))?80:0;
        switch(k) {
            case ShieldWall: return danger && g.Grain>=2 && g.Hand.Contains(ShieldGuard)?115:0;
            case ShieldSummon: case Replenish: case ShieldReinforcements: return 110;
            case CartShield: case Stronghold: case LeaveNoTrace: case Redirect:
            case Parry: case MountedGuard: case LoneGuard: case SnowStep: return danger?138:0;
            case Doubt: case Weaken: case FeignRetreat: return e.Damage>0 && !e.Doubt?63+e.Damage:1;
            case FindGap: case Expose: return 62+(e==g.FrontTarget?40:0);
            case Thunder: return 6;
            case Precision: return g.Grain>cost && !g.PrecisionReady?12:0;
            case ChargeRecruit:
                if(g.Riders.Count>=g.RiderCapacity && !g.ChargedThisTurn) return 0;
                if(g.ChargedThisTurn) return cost==0?150:105;
                // Save the last grain for a charge if the commander can earn a free summon.
                return g.Distance>0 && g.Hand.Any(c=>Battle.IsCharge(c))?35:59;
            case DodgeIntent: return risk>0?140:65;
            case VolleyPower: return g.Hand.Contains(DoubleShot) || g.Hand.Contains(Barrage)?130:60;
            case BloodRecruit:
                if(g.Riders.Count>=g.RiderCapacity || g.Health<=2*g.Scale) return 0;
                return danger || g.MoralePerLoss>0 || g.GuardPerLife>0?120:0;
            case HoldGround: return g.Guard>0 || g.Hand.Contains(ShieldGuard)?105:62;
            case StringWind: return g.BowPower>=3?125:65;
            case FlankingRide: return g.FlankingGain>1?109:g.Distance==0?85:48;
            case Cavalry: return g.Distance>0?98:59;
            case Retreat: return g.Distance==0?85:48;
            case Conceal: return g.Distance<3?74:24;
            case Fury: case Drum: case FirstDrum: case SecondDrum: case ThirdDrum: case Fervor:
            case United: case PaperStrategy: case Dust: case Relentless: case DrawString:
            case ShieldSpikes: case Recruit: case SwallowReturn: case SwordTraining: return 125;
            case Tiger: return g.CavalryCount>0?89:0;
            case LongRaid: return g.Distance>0?80:0;
            case Ferry: return 94;
            case Qingye: return 1;
            case SwordStorm: case Barrage: return 87;
        }
        return cost==0?118:Battle.RankOf(k)==CardRank.Tian?88:55+Draft(k);
    }

    static string Fight(Battle g,bool careful,HashSet<Card> played,out int windGains)
    {
        windGains=0;
        for(int t=0;t<80 && g.State==Phase.Command;t++) {
            if(g.MissingLife>=Battle.MedicineUnits*g.Scale) g.UseKit(g.Bag.IndexOf(Kit.Medicine));
            if(t==0) foreach(var kit in new[]{Kit.Windfall,Kit.Smoke,Kit.Rations,Kit.Prepared,Kit.LastStand,Kit.Feint})
                g.UseKit(g.Bag.IndexOf(kit));
            for(int p=0;g.State==Phase.Command;p++) {
                if(p>=64) return "Limit";
                int risk=-g.Guard;
                foreach(var e in g.Enemies) if(e.Alive) risk+=e.Damage;
                int best=0,slot=-1;
                Enemy target=null;
                for(int i=0;i<g.Hand.Count;i++) {
                    if(g.Blocked(i)!=null) continue;
                    Card k=g.Hand[i];
                    if(Battle.NeedsTarget(k,Version)) {
                        foreach(var e in g.Enemies) if(g.CanTarget(k,e)) {
                            int score=Score(g,i,e,risk,careful);
                            if(score>best) { slot=i; best=score; target=e; }
                        }
                    } else {
                        int score=Score(g,i,null,risk,careful);
                        if(score>best) { slot=i; best=score; target=null; }
                    }
                }
                if(slot<0) break;
                Card chosen=g.Hand[slot];
                if(!g.Play(slot,target,Choice(g,slot))) throw new Exception("illegal "+chosen+" "+g.ReplayCode);
                played?.Add(chosen);
                if(g.StringWindGain>0) windGains++;
            }
            if(g.State==Phase.Command) g.EndRound();
        }
        return g.State==Phase.Command?"Limit":g.State.ToString();
    }

    static int Route(Campaign c,int col)
    {
        var room=c.Map.At(c.Row+1,col);
        if(room==Room.Training) return c.RestAmount>0?10:4;
        if(room==Room.Quartermaster) return c.Merit>=80?9:3;
        if(room==Room.Mystery) return c.Seed%3==1?7:4;
        if(room==Room.Elite) return c.Seed%3==2 && c.Health*4>=c.HealthLimit*3?8:1;
        return 5;
    }
    static void Travel(Campaign c)
    {
        if(c.AwaitingDecision) {
            int d=c.Mobei || c.Bitiguan?3:c.Council || c.Decision==XiangfanEvent.Garrison?2:
                c.Jieting || c.Changping || c.NorthernExpedition || c.Wujiang?1+c.Seed%2:1;
            Require(c.Decide(d),"decision");
        }
        for(int n=0;c.AwaitingVisit;n++) {
            Require(n<10,"visit loop "+c.ReplayCode);
            var opts=c.Visit.Options;
            var pick=Enumerable.Range(0,opts.Count).Where(i=>opts[i].Lock==null)
                // In a picker the non-item, non-card option returns to the menu.
                // Scoring it above a basic card loops forever (Cavalry seed 1552).
                .OrderByDescending(i=>opts[i].Item.HasValue?11:opts[i].Card.HasValue?Draft(opts[i].Card.Value,c):
                    c.Visit.Picking?int.MinValue:2).First();
            if(c.TreasureFull && c.VisitGift(pick).HasValue && c.HasRemovable)
                Require(c.ChooseVisit(pick,Enumerable.Range(0,c.Equipment.Count).First(c.CanRemoveTreasure)),"swap gift");
            else Require(c.ChooseVisit(pick),"visit");
        }
        if(c.AwaitingCamp) {
            int remove=Enumerable.Range(0,c.Deck.Count).FirstOrDefault(i=>Battle.Cards[(int)c.Deck[i]].Unplayable);
            if(c.Deck.Count==0 || c.RestAmount>0 || !Battle.Cards[(int)c.Deck[remove]].Unplayable) c.Rest();
            else c.Train(remove);
        }
        if(c.ExtraTraining) c.Rest();
        if(c.AwaitingVisit) Travel(c);
        if(c.Shopping) {
            foreach(int i in Enumerable.Range(0,c.Stock.Count).OrderByDescending(j=>c.Stock[j].Equipment.HasValue?11:
                c.Stock[j].Tactic.HasValue?Draft(c.Stock[j].Tactic.Value,c):0)) {
                var o=c.Stock[i];
                if(o.Tactic==SwordTraining && c.Deck.Contains(SwordTraining)) continue;
                if(o.Equipment.HasValue || o.Consumable==Kit.Medicine ||
                    (o.Tactic.HasValue && Draft(o.Tactic.Value,c)>=8 && Battle.RankOf(o.Tactic.Value)!=CardRank.Tian)) c.Buy(i);
            }
        }
    }
    static int Reward(Campaign c)
    {
        int best=c.Deck.Count>=19?8:4, choice=0;
        for(int i=0;i<c.CardRewards.Count;i++) {
            Card k=c.CardRewards[i];
            if(Battle.RankOf(k)==CardRank.Tian || (k==SwordTraining && c.Deck.Contains(k))) continue;
            int value=Draft(k,c);
            if(value>best) { choice=i+1; best=value; }
        }
        return choice;
    }

    static string EnemyKey(Battle g)
    {
        if(g.Special!=Encounter.None) return g.Special.ToString();
        if(g.WolfPack || g.Boss.IsWolf) return "Wolf";
        if(g.Bandits) return "Bandit";
        if(g.Routed) return "Routed";
        if(g.Marauders) return "Marauder";
        if(g.ThiefEncounter) return "Thief";
        return g.Leaderless?g.Center.Name:g.Boss.Name;
    }
    static string Formation(Battle g) => string.Join("|",g.Enemies.Select(e=>e.Name+":"+e.Health+":"+e.Guard+":"+e.Damage));
    static string Opening(Battle g) => Row(g.Health,g.HealthLimit,g.Round,g.Distance,g.Grain,Formation(g),g.Special,g.Hand.Count);
    static bool Matched(Card[] before,Battle g,Card from,Card to)
    {
        var after=g.Hand.Concat(g.Deck).ToArray();
        if(before.Length!=after.Length) return false;
        int changed=0;
        for(int i=0;i<before.Length;i++) if(before[i]!=after[i]) {
            if(before[i]!=from || after[i]!=to) return false;
            changed++;
        }
        return changed==(from==to?0:1);
    }
    static int SlotFor(Campaign c,bool guard)
    {
        Card basic=Battle.StarterDeck(Version,c.Profession)[guard?1:0];
        for(int i=0;i<c.Deck.Count;i++) if(!c.IsInnate(i) && c.Deck[i]==basic) return i;
        return -1;
    }

    // Reserve at most one pre-entry per seed. Assigning the stratum before combat
    // prevents the earliest rooms from exhausting the entire sample budget.
    static void Run(StarterSet role,int seed,bool careful,StreamWriter runs,StreamWriter fights,
        StreamWriter samples,int[] counts,int quota,StreamWriter bridges)
    {
        var c=new Campaign(seed,Version,0,role);
        var played=new HashSet<Card>();
        string policy=careful?"guard":"rush",prefix=null, sample=null;
        int col=-1, bucket=-1, windGains=0;
        for(int step=0;!c.Complete;step++) {
            Require(step<150,"route loop "+c.ReplayCode);
            if(c.OnMap) {
                col=Enumerable.Range(0,c.Map.Width(c.Row+1)).Where(c.CanEnter).OrderByDescending(i=>Route(c,i)).First();
                prefix=c.ReplayCode;
                Require(c.Enter(col),"enter");
            }
            if(c.Fight==null) Travel(c);
            if(c.Fight!=null) {
                var g=c.Fight;
                int hp=g.Health,deck=c.Deck.Count;
                string enemy=EnemyKey(g), formation=Formation(g);
                string name=g.EncounterName ?? (g.Leaderless?g.Center.Name:g.Boss.Name);
                if(g.ZhangHe) name+=g.CutOff?"·山顶":"·守城";
                int group=c.Current==Room.Boss?2:c.Current==Room.Elite?1:0;
                if(careful && !c.FamilyLetter.HasValue && prefix!=null && (c.Row>=4 || c.Act>1) && counts[group]<quota &&
                    group==(seed/3)%3 && c.Act>=1+(seed/9)%2 && sample==null && SlotFor(c,false)>=0 && SlotFor(c,true)>=0) {
                    sample=Row(group,col,prefix);
                    bucket=group;
                }
                string outcome=Fight(g,careful,played,out int gains);
                windGains+=gains;
                fights.WriteLine(Row(policy,seed,c.Act,c.ActName,c.Row,c.Current,enemy,name,formation,hp,
                    g.Health,g.HealthLimit,g.Round,deck,outcome,g.Withdrew?1:0));
                if(outcome=="Overrun" || outcome=="Limit" || c.Complete) break;
            }
            prefix=null; // A second fight at the same node has no independent Enter.
            while(c.PendingTreasure.HasValue) Require(c.ResolveTreasure(Campaign.TreasureLimit),"decline overflow");
            Require(c.Continue(Reward(c)),"continue "+c.ReplayCode);
        }
        if(sample!=null) { samples.WriteLine(sample); counts[bucket]++; }
        var copy=Replay(c.ReplayCode);
        Require(c.ClearedActs==copy.ClearedActs && c.Health==copy.Health && c.Fight?.State==copy.Fight?.State &&
            c.Deck.SequenceEqual(copy.Deck) && c.Fight?.Round==copy.Fight?.Round,"run mismatch "+c.ReplayCode);
        if(role==StarterSet.Archer) bridges.WriteLine(Row(policy,seed,played.Contains(StringWind)?1:0,windGains,played.Contains(VolleyPower)?1:0));
        else if(role==StarterSet.Infantry) bridges.WriteLine(Row(policy,seed,played.Contains(SwordTraining)?1:0,played.Contains(DodgeIntent)?1:0));
        else if(role==StarterSet.Shield) bridges.WriteLine(Row(policy,seed,played.Contains(BloodRecruit)?1:0,played.Contains(HoldGround)?1:0));
        else bridges.WriteLine(Row(policy,seed,played.Contains(ChargeRecruit)?1:0,played.Contains(FlankingRide)?1:0));
        runs.WriteLine(Row(policy,seed,c.ClearedActs,c.Act,c.Row,c.Complete?"Clear":c.Fight.State==Phase.Command?"Limit":"Overrun",c.ReplayCode));
    }

    static void Pairs(StarterSet role,string dir)
    {
        var pool=Pool(role);
        using(var log=new StreamWriter(dir+"/pairs.tsv")) {
            log.WriteLine("seed\tgroup\tact\trow\tenemy\tremoved\tcard\tplayed\tbase\ttest\thpDelta\troundDelta");
            int index=0;
            foreach(string line in File.ReadLines(dir+"/samples.tsv")) {
                var data=line.Split('\t');
                int col=int.Parse(data[1]);
                var original=Replay(data[2]);
                int slot=SlotFor(original,index++%2==1);
                Card removed=original.Deck[slot];
                Require(original.Profession==role && original.Enter(col),"pair context");
                var b=original.Fight;
                string enemy=EnemyKey(b),opening=Opening(b);
                var order=b.Hand.Concat(b.Deck).ToArray();
                string result=Fight(b,true,null,out _);
                foreach(Card k in pool) {
                    var c=Replay(data[2]);
                    // One controlled intervention, before the real shuffle. No
                    // reward hooks, bonus cards, forced hand or altered enemies.
                    ((List<Card>)c.Deck)[slot]=k;
                    Require(c.Enter(col),"counterfactual");
                    var g=c.Fight;
                    Require(Opening(g)==opening && Matched(order,g,removed,k),
                        "formation drift "+k+" "+data[2]);
                    var played=new HashSet<Card>();
                    string outcome=Fight(g,true,played,out _);
                    if(k==removed) Require(result==outcome && g.Health==b.Health && g.Round==b.Round &&
                        c.ReplayCode==original.ReplayCode,"A/A mismatch");
                    log.WriteLine(Row(c.Seed,data[0],c.Act,c.Row,enemy,removed,k,played.Contains(k)?1:0,
                        result,outcome,g.Health-b.Health,b.Round-g.Round));
                }
            }
        }
    }
    static void Main(string[] args)
    {
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        if(args.Contains("--sc89")) Version="SC89";
        if(args.Contains("--sc90")) Version="SC90";
        if(args.Contains("--sc91")) Version="SC91";
        if(args.Contains("--sc92")) Version="SC92";
        if(args.Contains("--sc98")) Version="SC98";
        if(args.Contains("--sc99")) Version="SC99";
        skipSchoolBridges=args.Contains("--skip-schools");
        skipBloodRecruit=args.Contains("--skip-blood-recruit");
        skipHoldGround=args.Contains("--skip-hold-ground");
        skipStringWind=args.Contains("--skip-string-wind");
        skipTraining=args.Contains("--skip-training");
        if(args[0]=="opening") { BalanceOpening.Check(int.Parse(args[1])); return; }
        if(args[0]=="audit") { Audit(); return; }
        var role=(StarterSet)Enum.Parse(typeof(StarterSet),args[1]);
        string dir=args[2]+"/"+role;
        Directory.CreateDirectory(dir);
        if(args[0]=="pairs") { Pairs(role,dir); return; }
        int n=int.Parse(args[3]),quota=int.Parse(args[4]);
        if(args.Contains("--flank-standard")) flankDraft=7;
        skipRecruit=args.Contains("--skip-bridges") || args.Contains("--skip-recruit");
        skipFlank=args.Contains("--skip-bridges") || args.Contains("--skip-flank");
        using(var runs=new StreamWriter(dir+"/runs.tsv"))
        using(var fights=new StreamWriter(dir+"/fights.tsv"))
        using(var bridges=new StreamWriter(dir+"/bridges.tsv"))
        using(var samples=new StreamWriter(dir+"/samples.tsv")) {
            bridges.WriteLine(role==StarterSet.Archer ? "policy\tseed\tplayedStringWind\twindGains\tplayedVolleyPower" :
                role==StarterSet.Infantry ? "policy\tseed\tplayedTraining\tplayedDodgeIntent" :
                role==StarterSet.Shield ? "policy\tseed\tplayedBloodRecruit\tplayedHoldGround" :
                "policy\tseed\tplayedRecruit\tplayedFlank");
            runs.WriteLine("policy\tseed\tcleared\tact\trow\tresult\treplay");
            fights.WriteLine("policy\tseed\tact\tchapter\trow\troom\tenemy\tname\tformation\tstart\tend\tlimit\trounds\tdeck\tresult\twithdraw");
            int[] counts=new int[3];
            for(int i=0;i<n;i++) foreach(bool careful in new[]{true,false})
                Run(role,i,careful,runs,fights,samples,counts,quota,bridges);
            Console.Error.WriteLine(role+" pairs by room "+string.Join(",",counts));
        }
    }
}
