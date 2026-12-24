// Compile with the two engines. Setup helpers live only in this test assembly.
using System;
using System.IO;
using System.Linq;
using static Shachang.Treasure;
using static Shachang.Card;
namespace Shachang
{
    public sealed partial class Campaign
    {
        internal void RewardForTest(Treasure item) => GrantTreasure(item,true);
        internal void Equip(params Treasure[] items) => equipment.AddRange(items);
        internal void SetRoom(Room room,int hp=100,int funds=300)
        {
            OnMap=false;
            Visit=null;
            Current=room;
            EventText=null;
            Fight=null;
            marchHealth=Math.Min(hp,HealthLimit);
            balance=funds;
            if(room==Room.Skirmish || room==Room.Elite) StartFight();
        }
        internal void VisitForTest(RoadKind kind)
        {
            SetRoom(Room.Mystery);
            OpenVisit(kind);
        }
        internal void SetFunds(int value) => balance=value;
        internal void ShopForTest()
        {
            SetRoom(Room.Quartermaster);
            OpenShop();
        }
        internal Treasure[] CommonForTest() => CommonTreasures().ToArray();
        internal void WinBossForTest()
        {
            SetRoom(Room.Boss);
            Row=Map.BossRow;
            StartFight();
            Fight.WinForTest();
        }
        internal bool WellForTest()
        {
            SetRoom(Room.Mystery);
            RollVisit();
            return Visit?.Kind==RoadKind.Well;
        }
        internal Treasure? OathForTest()
        {
            for(int r=1;r<Map.BossRow;r++) for(int col=0;col<Map.Width(r);col++) {
                if(Map.At(r,col)!=Room.Mystery) continue;
                Row=r;
                path[r]=col;
                SetRoom(Room.Elite);
                Fight.WinForTest();
                return oath;
            }
            throw new Exception("No mystery room");
        }
        internal void GiveVow(Treasure t)
        {
            oath=t;
            VisitForTest(RoadKind.Oath);
        }
    }
    public sealed partial class Battle
    {
        internal void PrepareCards(int distance,params Card[] cards)
        {
            Hand.Clear();
            Hand.AddRange(cards);
            grain=20;
            Distance=distance;
            Center.Health=900;
            Center.Guard=0;
        }
        internal void RuinCamps()
        {
            foreach(var enemy in Enemies) enemy.Health=enemy==Boss?900:10;
        }
        internal void BlockForTest() { Guard=500; }
        internal void HurtForTest() { Guard=0; LoseLife(Health-1); }
        internal void WinForTest() { Finish(Phase.Held); }
    }
    static class RelicChecks
    {
        static int tests;
        static void Check(bool ok,string message)
        {
            if(!ok) throw new Exception(message);
            tests++;
        }
        static Campaign Run(params Treasure[] items)
        {
            var c=new Campaign(4,Campaign.Version,0,StarterSet.Cavalry);
            c.Equip(items);
            return c;
        }
        static Battle Open(params Treasure[] items)
        {
            var c=Run(items);
            c.SetRoom(Room.Skirmish);
            return c.Fight;
        }
        static Campaign Read(string code)
        {
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var c) && c.ReplayCode==code,"invalid replay "+code);
            return c;
        }
        static void Fixtures()
        {
            var checks=File.ReadLines("Tests/RelicsSC94.txt").Select(s=>s.Split(' ')).ToDictionary(p=>p[0],p=>p[1]);
            Campaign At(string key)=>Read(checks[key]);
            var c=At("wumu");
            int before=c.Merit;
            Check(c.ExtraTraining && c.Train(0) && Read(c.ReplayCode).Merit==before-100,"second train replay");
            c=At("choose");
            Check(c.Visit.Kind==Campaign.RoadKind.Designate && c.ChooseVisit(0) && Read(c.ReplayCode).ActiveOrder(0),"designation replay");
            var temp=At("temporary").Fight;
            Check(Enumerable.Range(0,temp.Hand.Count).Any(i=>temp.IsTempInnate(temp.Hand,i)),"designation in opening");
            c=At("cut");
            c.SetFunds(99);
            Check(!c.Decide(3) && c.Owns(Sunzi) && c.Merit==99,"insufficient funds");
            c.SetFunds(100);
            Check(c.Decide(3) && !c.Owns(Sunzi) && c.Merit==0 && !c.Decide(3),"pay once");
            c=At("cutfight");
            var camp=c.Fight;
            camp.BlockForTest();
            camp.EndRound();
            camp.EndRound();
            camp.EndRound();
            camp.PrepareCards(3,ArrowRain);
            camp.RuinCamps();
            Check(camp.Play(0) && camp.BrokenCount==3 && !camp.CampsBroken && camp.State==Phase.Command,"deadline closed");
            c=At("cutfight");
            camp=c.Fight;
            camp.PrepareCards(3,ArrowRain);
            foreach(var unit in camp.Enemies) unit.Health=1;
            Check(camp.Play(0) && !camp.CampsBroken && !camp.Boss.Alive && c.CardRewards[0]==Stronghold,"kill beats camps");
            c=At("deadline");
            c.SetFunds(79);
            Check(!c.Decide(3) && c.Owns(JadeSeal),"seal insufficient");
            c.SetFunds(80);
            int total=c.Deck.Count;
            Check(c.Decide(3) && c.Merit==0 && !c.Owns(JadeSeal) && c.Deck.Count==total,"seal exact cost");
            c=At("fan");
            c.OpeningDraw=8;
            Check(c.Decide(1) && c.Continue() && c.Enter(0),"full hand summit");
            var full=c.Fight;
            Check(full.Hand.Count==10 && !full.Hand.Contains(WaterRelief),"wait at capacity");
            full.Hand[0]=Guard;
            Check(full.Play(0) && full.Hand.Count==10 && full.Hand.Contains(WaterRelief),"deliver once");
            full.EndRound();
            Check(full.Hand.Count(x=>x==WaterRelief)==1,"unplayed water retained");
            c=At("Oath");
            Check(c.Visit.Kind==Campaign.RoadKind.Oath && c.AwaitingVisit && c.Fight==null && c.Current==Room.Elite &&
                c.Map.At(c.Row,c.Column(c.Row))==Room.Mystery && c.Visit.Options.Count==2 && c.Visit.Find.HasValue,"single vow");
            var vow=c.Visit.Find.Value;
            int paid=c.Merit;
            Check(!c.Owns(vow) && vow!=LoneMarch && c.ChooseVisit(1) && c.Continue() &&
                !c.Owns(vow) && c.Merit==paid && c.GuardBonus==1,"decline keeps rewards");
            c=At("Oath");
            Check(c.Visit.Find==vow && c.ChooseVisit(0) && !c.ChooseVisit(0) && c.Owns(vow) && c.Merit==paid,"accept once");
            Check(Read(c.ReplayCode).Owns(vow),"replay acceptance");
            c=At("Well");
            int hp=c.Health;
            Check(!c.Visit.Find.HasValue && c.ChooseVisit(0) && c.Health==hp-10 && !c.Owns(JadeSeal),"down well");
            var surface=Read(c.ReplayCode);
            Check(surface.ChooseVisit(0) && surface.WellWater && !surface.Owns(JadeSeal),"turn back");
            Check(c.ChooseVisit(1) && c.Health==hp-25 && c.Owns(JadeSeal) && !c.WellWater && Read(c.ReplayCode).Health==hp-25,"seal");
            c=At("jade");
            var g=c.Fight;
            int idx=g.Hand.IndexOf(ChangeOrder), n=g.Hand.Count;
            var card=g.ChoiceCards(idx)[0];
            Check(!g.Play(idx,null,0) && g.Play(idx,null,1) && g.Hand.Count==n-1 && g.Deck[0]==card,"exchange");
            Check(Read(c.ReplayCode).Fight.Hand.SequenceEqual(g.Hand),"exchange replay");
            g=At("jade").Fight;
            g.EndRound();
            Check(!g.Hand.Contains(ChangeOrder) && !g.Discard.Contains(ChangeOrder) && !g.Deck.Contains(ChangeOrder),"expires");
            c=At("fan");
            Check(c.FanOrder && c.Decide(2) && c.Summit==true && c.Continue() && c.Enter(0),"summit only");
            Check(c.ReplayCode==checks["pincer"],"pincer checkpoint");
            g=c.Fight;
            int morale=g.Morale;
            Check(g.Play(g.Hand.IndexOf(Pincer)) && g.Morale==morale+5,"pincer");
            g=At("water").Fight;
            int grain=g.Grain, guard=g.Guard;
            Check(g.Play(g.Hand.IndexOf(WaterRelief)) && g.Guard==guard+30 && g.Grain==grain+2,"water");
            c=At("Raven");
            Check(c.ChooseVisit(0) && c.ChooseVisit(0) && c.HasOpeningOrders,"two openings");
            for(int i=0;i<3;i++) {
                c.SetRoom(Room.Skirmish);
                g=c.Fight;
                Check(Enumerable.Range(0,g.Hand.Count).Count(j=>g.IsTempInnate(g.Hand,j))==(i<2?1:0),"two-battle expiration");
            }
            c=At("defend");
            Check(c.Fight.Guard>=40 && c.Fight.WhistleLocked,"next fight only");
            c.Fight.HurtForTest();
            Check(!c.Fight.WhistleUsed,"no whistle");
            c.SetRoom(Room.Skirmish);
            c.Fight.HurtForTest();
            Check(c.Fight.WhistleUsed,"whistle restored");
            c=At("five");
            Check(c.CardRewards.Distinct().Count()==5 && c.Continue(5) && Read(c.ReplayCode).Deck.SequenceEqual(c.Deck),"fifth card");
            c=At("camps");
            Check(c.Fight.CampsBroken && c.Fight.Boss.Alive && c.CardRewards.Count==4 &&
                c.CardRewards.All(x=>Battle.RankOf(x)!=CardRank.Tian) && c.ReadOutcome().ending==2 && Campaign.EchoOf(c.ReadOutcome())==0,"camps only");
            c=At("late");
            Check(c.Fight.TimedRetreat && c.Fight.Round==4 && c.CardRewards.Count==0 && !c.NorthernVictory && c.ReadOutcome().ending==3,"timeout");
            c=At("early");
            Check(c.Fight.LimitedMarch && !c.Fight.Boss.Alive && c.CardRewards.Count==4 && !c.NorthernVictory && c.ReadOutcome().ending==2,"timely victory");
        }
        static void Training()
        {
            var c=Run(Wumu,Yinfu);
            c.SetRoom(Room.Training);
            int count=c.Deck.Count;
            Check(c.Train(0) && c.ExtraTraining && !c.AwaitingVisit && c.Merit==300,"optional second deletion");
            Check(c.Train(0) && c.AwaitingVisit && c.Deck.Count==count-2 && c.Merit==200,"pay once");
            c.GrantRetain(0);
            Check(c.ChooseVisit(0) && c.InnateCount==0,"temporary only");
            c.SetRoom(Room.Skirmish);
            var g=c.Fight;
            int slot=Enumerable.Range(0,g.Hand.Count).Single(i=>g.IsTempInnate(g.Hand,i));
            Check(g.Hand.Count==5 && g.Hand[slot]==c.Deck[0] && g.IsRetained(g.Hand,slot),"same copy, normal opening");
            c.SetRoom(Room.Training);
            Check(c.IsRetained(0) && c.Train(1) && !c.ExtraTraining && !c.AwaitingVisit,"per act");
            c=Run(Wumu);
            c.SetRoom(Room.Training);
            Check(c.Train(0) && c.Rest() && c.Merit==300,"decline second deletion");
            c.SetRoom(Room.Training);
            Check(c.Train(0) && c.ExtraTraining,"decline saves chance");
            c=Run(Yinfu);
            c.SetRoom(Room.Training);
            Check(c.Train(0) && c.ChooseVisit(0),"designate");
            c.RemoveDeckCard(0);
            c.SetRoom(Room.Skirmish);
            Check(c.Fight.Guard==10 && c.Fight.Hand.Count==5,"removed copy fallback");
            c=Run(BurnBoats);
            c.SetRoom(Room.Training,40);
            Check(c.Rest() && c.Health==40,"leave without healing");
            c.SetRoom(Room.Skirmish);
            Check(c.Fight.Grain==4,"extra grain");
        }
        static void Combat()
        {
            var g=Open(SilverStirrup,ChampionSeal);
            g.PrepareCards(5,Charge,Charge,Charge);
            Check(g.ChargeDistanceSpent==0 && g.Play(0,g.Center) && g.Distance==5,"champion first");
            Check(g.ChargeDistanceSpent==3 && g.Play(0,g.Center) && g.Distance==2 && g.MovesThisTurn==1,"half distance");
            Check(g.ChargeDistanceSpent==2 && g.Play(0,g.Center) && g.Distance==0,"one use");
            g=Open(HanManual,TigerTally);
            g.PrepareCards(3,Cavalry,ShieldSummon);
            Check(g.Play(0) && g.Riders[0].Elite && g.LastRiderDamage>0,"upgraded arrival");
            Check(g.Play(0) && g.Guard==0,"manual spent");
            g=Open(HanManual);
            g.PrepareCards(3,ShieldReinforcements);
            Check(g.Play(0) && g.Guard==10,"only first shield acts");
            g=Open(MilitiaRoll);
            Check(g.Riders.Count==1 && g.Riders[0].JustSummoned && g.ShieldOpeningGuard==0 && g.LastRiderDamage==0,"militia waits");
            g=Open(HeavyArmor,Saddle,RedHare);
            Check(g.Distance==1 && g.MovesThisTurn==1,"armor cap adds no move");
            g.BlockForTest();
            g.EndRound();
            Check(g.Guard==30 && g.Distance==2,"carry once");
            g=Open(Repeater);
            g.PrepareCards(0,Strike,Strike);
            int hp=g.Center.Health;
            Check(g.Play(0,g.Center),"first hit");
            int first=hp-g.Center.Health;
            hp=g.Center.Health;
            Check(g.Play(0,g.Center) && hp-g.Center.Health==first-10,"fixed hit once");
            g=Open(LoneMarch,MilitiaRoll,Parasol);
            Check(g.Riders.Count==0 && g.Distance==1 && g.Hand.Count==6 && g.FormationBonus==-2,"lone opening");
            g.PrepareCards(1,Cavalry,Recruit);
            Check(!g.Play(0) && g.Play(1) && g.Riders.Count==0,"hybrid draw, no summon");
            g=Open(SilverStirrup,Repeater,BurnBoats);
            g.PrepareCards(5,Charge,Strike,Thunder);
            Check(g.Play(0,g.Center) && g.Play(0,g.Center) && g.Play(0),"spend both round effects");
            g.EndRound();
            Check(g.IsExtraTurn && !g.RepeatReady(Strike) && !g.StirrupReady && g.Grain==3,"no extra turn refresh");
            g.EndRound();
            Check(!g.IsExtraTurn && g.RepeatReady(Strike) && g.StirrupReady && g.Grain==4,"normal refresh");
            var c=Run(ForcedMarch,HeartMirror);
            c.SetRoom(Room.Skirmish,4);
            g=c.Fight;
            Check(g.Health==1 && g.MirrorReady && g.Hand.Count==7,"forced loss");
            g.PrepareCards(0,Guard,Guard);
            Check(g.CostAt(0)==0 && g.Play(0) && g.CostAt(0)==1,"first paid discount");
            c=Run();
            c.GiveVow(LastStandFlag);
            Check(c.ChooseVisit(0) && c.HealthLimit==80 && c.Health==80,"flag permanent cost");
            c.SetRoom(Room.Skirmish,32);
            Check(c.Fight.Morale==3,"flag threshold");
            c=Run(Sunzi,MeritSeal);
            for(int i=0;i<6;i++) {
                c.SetRoom(Room.Skirmish);
                c.Fight.WinForTest();
                Check(c.Reward==30 && c.Continue() && c.Merit==(i<5?340:330),"base + skip cap");
            }
            Check(c.TotalEarned==180,"skip excluded from score");
            c=new Campaign(1,Campaign.Version,0,StarterSet.Archer,startingWins:4);
            c.Equip(MeritSeal);
            c.ShopForTest();
            Check(c.Changping && c.Stock[0].Equipment==Sunzi && c.Stock[0].Price==78 && c.Buy(0) && c.Merit==222,"book slot and price");
            Check(!c.TurnIn(c.Supplies.Count) && c.TurnIn(c.Supplies.Count+1) && c.Merit==240,"base resale");
            Check(c.RefreshShop() && c.Merit==210 && c.Stock.Count==11,"normal refresh cost");
            Check(!c.AvailableTreasure(HanManual) && !c.AvailableTreasure(SilverStirrup) && c.AvailableTreasure(HeavyArmor),"archer filter");
            foreach(var role in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Shield,StarterSet.Infantry}) {
                var old=new Campaign(1,"SC93",0,role);
                Check(!old.AvailableTreasure(Sunzi) && !old.RegularCards().Contains(ChangeOrder),"old pool "+role);
            }
        }
        static void Capacity()
        {
            var codes=File.ReadLines("Tests/TreasureCapacitySC95.txt").Select(s=>s.Split(' ')).ToDictionary(p=>p[0],p=>p[1]);
            Campaign At(string key)=>Read(codes[key]);
            void Verify(Campaign run) {
                var copy=Read(run.ReplayCode);
                Check(copy.Equipment.SequenceEqual(run.Equipment) && copy.Equipment.Count<=12 &&
                    copy.PendingTreasure==run.PendingTreasure && copy.Merit==run.Merit && copy.HealthLimit==run.HealthLimit,"capacity restore");
            }
            var c=At("map");
            int money=c.Merit;
            Check(c.TreasureFull && c.OnMap && !c.DiscardTreasure(7) && !c.DiscardTreasure(11) &&
                !c.DiscardTreasure(12) && !c.DiscardTreasure(-1) && c.ReplayCode==codes["map"],"map locks");
            Check(c.Owns(HeavyArmor) && c.DiscardTreasure(9) && c.Merit==money && c.Equipment.Count==11 && !c.Owns(HeavyArmor),"discard free");
            Verify(c);
            var legacy=Read(codes["map"].Replace("SC95-","SC94-"));
            Check(!legacy.DiscardTreasure(0) && !legacy.TreasureFull,"old rules");
            legacy.RewardForTest(JadeSeal);
            Check(legacy.Equipment.Count==13 && !legacy.PendingTreasure.HasValue,"legacy unlimited");
            c.RewardForTest(HeavyArmor);
            Check(c.TreasureFull && !c.PendingTreasure.HasValue,"automatic twelfth");
            c=At("elite");
            Check(!c.DiscardTreasure(0) && c.PendingTreasure==Sunzi && !c.Owns(Sunzi) && !c.SkipBonus &&
                !c.Continue() && !c.ResolveTreasure(6) && !c.ResolveTreasure(-1) && !c.ResolveTreasure(13),"no bypass");
            Check(c.ResolveTreasure(7) && c.Equipment[7]==Sunzi && !c.Owns(MilitiaRoll) && !c.SkipBonus &&
                !c.ResolveTreasure(12) && c.DroppedTreasures.Contains(Sunzi),"replace one");
            Verify(c);
            Check(c.Continue(),"draft after swap");
            Verify(c);
            c=At("double");
            var first=c.PendingTreasure;
            Check(first.HasValue && c.TreasureProgress.Contains("1/2") && c.ResolveTreasure(12) &&
                c.PendingTreasure.HasValue && c.PendingTreasure!=first && !c.Continue(),"drop order");
            Verify(c);
            Check(c.ResolveTreasure(10) && !c.PendingTreasure.HasValue && c.TreasureFull,"second reward");
            Verify(c);
            c=At("oath");
            Check(!c.ChooseVisit(0) && !c.ChooseVisit(0,6) && c.ReplayCode==codes["oath"] && c.Visit.Find==BurnBoats,"no early oath");
            Check(c.ChooseVisit(0,11) && c.Equipment[11]==BurnBoats && c.Permanent(BurnBoats),"vow atomic");
            Verify(c);
            c=At("shop");
            money=c.Merit;
            Check(!c.Buy(0) && !c.DiscardTreasure(0) && !c.ExchangeTreasure(0,0) &&
                !c.TurnIn(c.Supplies.Count+11) && c.Merit==money,"no payment when full");
            var stock=c.Stock[0];
            Check(c.TurnIn(c.Supplies.Count) && c.Buy(0) && c.TreasureFull && c.Stock[0].Equipment==stock.Equipment,"sell then buy");
            Verify(c);
            foreach(var t in new[]{BurnBoats,ForcedMarch,LastStandFlag,LoneMarch,MeritSeal,ChampionSeal,RavenWhistle,LegacyOfXiang})
                Check(c.Permanent(t),"permanent "+t);
            foreach(string suffix in new[]{"M12","N01","M11","X02","O00","N1X"})
                Check(!RunAction.TryRead(codes["map"]+suffix,out _,out _),"invalid "+suffix);
            c=At("map");
            c.GiveVow(LastStandFlag);
            int limit=c.HealthLimit;
            Check(!c.ChooseVisit(0) && c.HealthLimit==limit && c.ChooseVisit(0,1) && c.HealthLimit==limit-20,"delayed life cost");
            c=At("map");
            c.VisitForTest(Campaign.RoadKind.Well);
            int beforeWell=c.Health;
            Check(c.ChooseVisit(0) && c.ChooseVisit(1) && c.PendingTreasure==JadeSeal && !c.Owns(JadeSeal) &&
                !c.Continue() && c.ResolveTreasure(12) && c.Health==beforeWell-25 && !c.Owns(JadeSeal),"exploration cost stays paid");
            c=Run(FeatherFan,JadeSeal,BurnBoats,ForcedMarch,LastStandFlag,LoneMarch,MeritSeal,ChampionSeal,RavenWhistle,LegacyOfXiang,ZhaoToken,DragonSpear);
            c.ShopForTest();
            Check(!c.HasTradeableTreasure && !c.ExchangeTreasure(2,0) && c.ExchangeTreasure(1,0) && c.TreasureFull &&
                c.Merit==300-c.Stock[0].Price,"unpriced swap");
        }

        static void ItemProgress()
        {
            var kits=(Kit[])Enum.GetValues(typeof(Kit));
            var items=(Treasure[])Enum.GetValues(typeof(Treasure));
            int[] sizes={4,5,6,6,8,8,9};
            Check(items.Count(t=>Campaign.WinsFor(t)<0)==12,"story gifts keep their own conditions");
            foreach(var role in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield}) {
                var old=new Campaign(1,"SC99",0,role);
                Check(kits.All(old.KitUnlocked) && old.AvailableTreasure(Sunzi),"legacy item pool");
                for(int wins=0;wins<=CardGroup.Limit;wins++) {
                    var c=new Campaign(1,Campaign.Version,0,role,startingWins:wins);
                    string label=role+" "+wins;
                    var pool=c.CommonForTest();
                    Check(Read(c.ReplayCode).CommonForTest().SequenceEqual(pool),"departure snapshot "+label);
                    Check(pool.SequenceEqual(old.CommonForTest().Where(t=>Campaign.WinsFor(t)<=wins)),"drop pool "+label);
                    if(wins==0) Check(pool.Length==(role==StarterSet.Cavalry || role==StarterSet.Archer?10:8),"starter items "+label);
                    Check(kits.Count(c.KitUnlocked)==sizes[wins],"kit pool "+label);
                    if(CardGroup.Thresholds.Contains(wins)) {
                        int count=items.Count(t=>Campaign.FitsProfession(t,role) && Campaign.WinsFor(t)==wins);
                        Check(count+kits.Count(k=>Campaign.WinsFor(k)==wins)<=15,"unlock panel "+label);
                    }
                    c.ShopForTest();
                    Check(c.Changping && (c.Stock[0].Equipment==Sunzi)==(wins>=4),"book "+label);
                    var first=c.Stock.Where(o=>o.Consumable.HasValue).Select(o=>o.Consumable.Value).ToArray();
                    for(int batch=0;batch<2;batch++) {
                        if(batch==1) Check(c.RefreshShop(),"refresh "+label);
                        var goods=c.Stock.Where(o=>o.Equipment.HasValue).Select(o=>o.Equipment.Value).ToArray();
                        var offered=c.Stock.Where(o=>o.Consumable.HasValue).Select(o=>o.Consumable.Value).ToArray();
                        Check(goods.Distinct().Count()==3 && goods.All(t=>Campaign.WinsFor(t)<=wins && Campaign.FitsProfession(t,role)),"stock "+label);
                        Check(offered.Distinct().Count()==3 && offered.All(c.KitUnlocked),"kits "+label);
                        if(batch==1) Check(first.Intersect(offered).Count()==Math.Max(0,6-sizes[wins]),"refresh repeats "+label);
                    }
                    c.VisitForTest(Campaign.RoadKind.Merchant);
                    Check(c.ChooseVisit(0) && c.Supplies.Count==2 && c.Supplies.All(c.KitUnlocked),"merchant "+label);
                    if(wins<6) {
                        c.WinBossForTest();
                        Check(c.BossWins==1 && kits.Count(c.KitUnlocked)==sizes[wins+1],"same-run unlock "+label);
                    }
                }
                var legacy=new Campaign(1,"SC99",15,role,startingWins:6);
                var full=new Campaign(1,Campaign.Version,15,role,startingWins:6);
                legacy.ShopForTest();
                full.ShopForTest();
                Check(legacy.Stock.SequenceEqual(full.Stock) && legacy.RefreshShop() && full.RefreshShop() &&
                    legacy.Stock.SequenceEqual(full.Stock),"full shop matches SC99 "+role);
                foreach(int wins in new[]{5,6}) {
                    var vow=new Campaign(1,Campaign.Version,0,role,startingWins:wins).OathForTest();
                    Check(vow.HasValue==(wins==6) && (vow!=LoneMarch || role==StarterSet.Cavalry),"vow "+role);
                }
            }
            int wells=0;
            for(int seed=0;seed<160;seed++) {
                var c=new Campaign(seed,Campaign.Version,0,StarterSet.Cavalry,startingWins:3);
                Check(!c.WellForTest(),"early well");
                c=new Campaign(seed,Campaign.Version,0,StarterSet.Cavalry,startingWins:4);
                if(c.WellForTest()) wells++;
                c.CarryKit(Kit.Windfall);
                c.SetRoom(Room.Skirmish);
                Check(c.Fight.UseKit(0) && c.Supplies.Count==2 && c.Supplies.All(k=>k!=Kit.Windfall && k!=Kit.LastStand),"generated kits "+seed);
            }
            Check(wells>0,"well available at four");
        }

        static void Main()
        {
            ItemProgress();
            Capacity();
            Fixtures();
            Training();
            Combat();
            Console.WriteLine("PASS SC94/95/100 "+tests+" assertions");
        }
    }
}
