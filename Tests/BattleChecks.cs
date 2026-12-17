using System;
using Shachang;
using static Shachang.Card;

static class BattleChecks
{
    static int checks;
    static void Check(bool ok,string note)
    {
        checks++;
        if(!ok) throw new Exception(note);
    }

    static void Play(Battle game,Card card,Enemy target=null)
    {
        while(game.Grain<game.Cost(card)) {
            if(game.Grain==0) { Check(game.AddKit(Kit.Rations) && game.UseKit(game.Bag.Count-1),"Refuel"); continue; }
            game.Hand.Add(Supply);
            Check(game.Play(game.Hand.Count-1),"Supply");
        }
        game.Hand.Add(card);
        if(Battle.NeedsTarget(card) && target==null) target=game.Center.Alive?game.Center:game.Boss;
        Check(game.Play(game.Hand.Count-1,target),card.ToString());
    }

    static void Next(Battle game)
    {
        game.EndRound();
    }

    static void Piles()
    {
        var g=new Battle(1);
        Check(g.Health==20 && g.Grain==3 && g.Hand.Count==5 && g.Deck.Count==5 && g.Discard.Count==0,"Opening");
        Check(g.Play(3) && g.Distance==1 && g.Play(3,g.Center) && g.Distance==0 && g.Center.Health==3,"Retreat + charge");
        Check(!g.Play(0,g.Center) && g.Grain==0 && g.Hand.Count==3 && g.Discard.Count==2,"Cannot overspend");
        g.DiscardAt(0);
        g.Deck.RemoveRange(2,3);
        g.Hand.Clear();
        g.Draw(5);
        Check(g.Hand.Count==5 && g.Deck.Count==0 && g.Discard.Count==0,"2 + reshuffle + 3");
        g.Draw(5);
        Check(g.Hand.Count==5,"Empty draw");
        g=new Battle(10);
        g.Deck.Clear();
        g.Discard.Add(Thunder);
        Play(g,Draw);
        Check(g.Hand.Count==6 && g.Hand[5]==Thunder && g.Discard[0]==Draw,"No self draw");
        g=new Battle(11);
        Play(g,Supply);
        Check(g.Grain==4,"Excess grain");
        Play(g,Draw);
        Check(g.Hand.Count==7 && g.Deck.Count==3,"Draw two");
        Check(g.Commit(0,g.Center) && !g.Commit(1),"Pending lock");
        g.EndRound();
        g.Resolve(); g.Resolve();
        Check(g.Round==1 && g.Center.Health==4,"Resolve once");
    }

    static void Riders()
    {
        var g=new Battle(2);
        g.Center.Health=0;
        Play(g,Wind); Play(g,Dust);
        Check(g.Distance==4 && g.Exhausted.Contains(Dust),"Wind applied once");
        Play(g,Cavalry); Play(g,Tiger); Play(g,Cavalry);
        Check(g.Riders[0].Life==3 && g.Riders[1].Life==1,"Upgrade");
        Play(g,Elite);
        Check(g.Boss.Health==24,"Only tiger attacks twice");
        Play(g,MassCharge);
        Check(g.Distance==0 && g.LastRiderDamage==12 && g.Boss.Health==0 && g.State==Phase.Held,"All riders before reset");
        g=new Battle(3);
        Play(g,Cavalry); Play(g,Cavalry); Play(g,Tiger);
        var second=g.Riders[1];
        Play(g,Cavalry); Play(g,Cavalry);
        Check(g.Riders.Count==3 && g.Riders[0]==second && !g.Riders[1].Elite,"Replace oldest");
        Play(g,Retreat); Play(g,Thunder);
        Next(g);
        Check(g.LastRiderDamage==4 && g.Health==20 && !g.GainedDistance,"Start attacks");
        int hit=g.Incoming;
        Play(g,Guard);
        Next(g);
        int left=0;
        foreach(var rider in g.Riders) left+=rider.Life;
        Check(left==6-hit && g.Health==20,"Guard before riders");
        g=new Battle(4);
        Play(g,Cavalry);
        hit=g.Incoming;
        Next(g);
        Check(g.Riders.Count==0 && g.Health==21-hit,"Overflow");
    }

    static void Effects()
    {
        var g=new Battle(5);
        g.Center.Health=0;
        Play(g,Counter); Play(g,Retreat); Play(g,Charge); Play(g,Counter);
        Check(g.Boss.Health==33,"Counter after spending distance");
        g=new Battle(6);
        Play(g,Drum); Play(g,FirstDrum);
        Check(g.Morale==2 && g.Deck[g.Deck.Count-1]==SecondDrum,"First drum");
        Next(g);
        Check(g.Morale==1 && g.Hand[0]==SecondDrum,"Timed stack");
        int hit=g.Incoming-g.Boss.Damage;
        Check(g.Play(0,g.Boss) && g.Boss.Morale==-2 && g.Incoming==hit && g.Center.Morale==0,"Second drum");
        Next(g);
        Check(g.Morale==0 && g.Hand[0]==ThirdDrum && g.Play(0) && g.Morale==5 && g.Incoming==0,"Third drum");
        Check(g.Exhausted.Count==3 && !g.Discard.Contains(FirstDrum),"Exhaust");
        Next(g); Check(g.Morale==5 && g.Boss.Morale==-5 && g.Center.Morale==-5,"Second turn");
        Next(g); Check(g.Morale==1 && g.Boss.Morale==0 && g.Center.Morale==0 && g.Treasures.Contains(Treasure.Bow),"Expiration preserves bow");
        g=new Battle(7);
        Play(g,Scout);
        string intent=g.Boss.Intent;
        int forecast=g.Boss.Forecast;
        Play(g,Doubt,g.Boss); Play(g,Thunder);
        hit=g.Incoming;
        Next(g);
        Check(g.Round==1 && g.IsExtraTurn && g.Grain==3 && g.Hand.Count==5 && g.Boss.Doubt && g.ScoutRounds==3,"Extra");
        Next(g);
        Check(g.Round==2 && g.Health==20-hit && !g.Boss.Doubt && g.Boss.Intent==intent && g.Boss.Forecast==forecast && g.ScoutRounds==2,"Doubt delays intent");
        hit+=g.Incoming;
        Next(g);
        Check(g.Health==20-hit && g.ScoutRounds==1,"Delayed action");
        Next(g);
        Check(g.ScoutRounds==0,"Scout expiration");
        g=new Battle(8);
        g.ChangeMorale(-4); g.ChangeFormationBonus(-2);
        Play(g,Strike); Play(g,Guard);
        Check(g.Center.Health==6 && g.Guard==0,"No negative damage");
        g.ChangeMorale(5); g.ChangeFormationBonus(4);
        Play(g,Strike); Play(g,Guard);
        Check(g.Center.Health==3 && g.Guard==3,"Positive modifiers");
    }

    static void Inventory()
    {
        var g=new Battle(9);
        Check(g.Bag.Count==1 && g.Bag[0]==Kit.BrickForJade,"Starting kit");
        Check(!g.UseKit(0) && !g.UseKit(0,5) && g.Hand.Count==5 && g.Bag.Count==1,"Missing or invalid discard");
        Check(g.UseKit(0,2) && g.Bag.Count==0 && g.Hand.Count==7 && g.Deck.Count==2 &&
            g.Discard.Count==1 && g.Discard[0]==Cavalry && g.Grain==3 && g.Riders.Count==0,"Discard without playing, draw three");
        Check(g.AddKit(Kit.Rations) && g.AddKit(Kit.Smoke) && g.AddKit(Kit.Medicine) && !g.AddKit(Kit.Rations),"Bag limit");
        Check(g.UseKit(0) && g.Grain==4 && g.UseKit(0) && g.Distance==1,"Consume");
        int hit=g.Incoming;
        g.EndRound();
        Check(g.Bag.Count==2 && g.Hand.Count==5 && g.State==Phase.Command && g.Health==20-hit,"Rewards");
        Check(g.UseKit(0) && g.Health==Math.Min(20,23-hit),"Healing");
        g.Acquire(Treasure.Seal); g.Acquire(Treasure.Bow); g.Acquire(Treasure.Saddle);
        Next(g);
        Check(g.Treasures.Count==3 && g.Morale==1 && g.Guard==2 && g.FormationBonus==1,"Treasure passive");
        Check(Battle.TreasureNames[(int)Treasure.Seal].Contains("阵势 +1"),"Seal grants formation bonus");
    }

    static void Exchange()
    {
        var g=new Battle(22);
        g.Hand.Clear();
        Check(!g.UseKit(0,0) && g.Bag.Count==1 && g.Deck.Count==5,"No hand, no consumption");
        g.Hand.Add(Dust);
        g.Deck.Clear();
        g.Deck.Add(Guard);
        g.Discard.Add(Thunder);
        Check(g.UseKit(0,0) && g.Hand.Count==3 && g.Hand[0]==Guard && g.Hand.Contains(Thunder)
            && g.Hand.Contains(Dust) && g.Distance==0 && g.Exhausted.Count==0 && g.Discard.Count==0,
            "Discard first, reshuffle, finish draw; no exhaust");
        Check(!g.UseKit(0,0),"Single use");
        g=new Battle(23);
        Check(g.Commit(0,g.Center) && !g.UseKit(0,0),"Pending hit locks kit");
        g.Resolve();
        Check(g.Play(g.Hand.IndexOf(Guard)) && g.Grain==1,"One grain left");
        Check(g.Play(g.Hand.IndexOf(Cavalry)) && g.Grain==0 && g.Riders.Count==1,"One grain summons a squad");
        g.Hand.Add(Thunder);
        Check(g.UseKit(0,g.Hand.IndexOf(Thunder)) && g.Grain==0 && g.ExtraTurns==0 && g.Discard.Contains(Thunder),"Discard unaffordable card");
        g=new Battle(24);
        g.EndRound();
        Check(g.State==Phase.Command && g.Bag.Count==2 && g.Hand.Count==5,"Auto refill without reward screen");
    }

    static void Targets()
    {
        var g=new Battle(20);
        var left=g.Enemies[(int)Slot.Left];
        var right=g.Enemies[(int)Slot.Right];
        Check(g.Enemies.Count==4 && g.Center.Alive && g.Boss.Health==40,"Enemy formation");
        Check(!g.Commit(0) && !g.Commit(0,g.Boss) && !g.Commit(0,new Battle(20).Center)
            && g.Grain==3 && g.Hand.Count==5 && g.Pending==null,"No invalid commit");
        foreach(Card card in new[]{Strike,Counter,Charge,Elite,MassCharge}) {
            Check(!g.CanTarget(card,g.Boss) && g.CanTarget(card,left) && g.CanTarget(card,right)
                && !g.CanTarget(card,null),"Attack selection "+card);
        }
        int before=g.Incoming;
        int leftDamage=left.Damage;
        Play(g,Strike,left);
        Check(left.Health==2 && right.Health==4 && g.Center.Health==6 && g.Boss.Health==40,"One target");
        Play(g,Strike,left);
        Check(!g.CanTarget(Strike,left) && !g.CanTarget(Strike,g.Boss) && g.Incoming==before-leftDamage,"Flank loss");
        Play(g,Cavalry); Play(g,Dust); Play(g,MassCharge,g.Center);
        Check(!g.Center.Alive && g.Boss.Health==40 && right.Health==4 && g.State==Phase.Command,"No spill on kill");
        Check(g.CanTarget(Charge,g.Boss) && !g.CanTarget(Strike,g.Center),"Open lane");
        Play(g,Strike,g.Boss);
        Check(g.Boss.Health==38 && right.Health==4,"Boss reachable with flank");
        g=new Battle(21);
        Play(g,Cavalry); Play(g,Cavalry); Play(g,Cavalry); Play(g,Retreat); Play(g,Thunder);
        Next(g);
        Check(g.Center.Health==5 && g.Enemies[1].Health==3 && g.Enemies[2].Health==3 && g.Boss.Health==40,"Opening lanes");
        g.Enemies[1].Health=0;
        Play(g,Thunder); Next(g);
        Check(g.Center.Health==3 && g.Boss.Health==40,"Auto attack respects center");
    }

    static string Snapshot(Battle b)
    {
        var value=b.ReplayCode+"/"+b.State+"/"+b.Health+"/"+b.Round+"/"+b.Distance+"/"+b.Grain+"/"+b.Guard+
            "/"+string.Join(",",b.Hand)+"/"+string.Join(",",b.Deck)+"/"+string.Join(",",b.Discard)+
            "/"+string.Join(",",b.Bag)+"/"+string.Join(",",b.Treasures)+"/"+string.Join(",",b.Exhausted)+
            $"/{b.Morale},{b.FormationBonus},{b.Wind},{b.ScoutRounds},{b.ExtraTurns},{b.IsExtraTurn},{b.GainedDistance}";
        foreach(var e in b.Enemies) value+=$"/{e.Health},{e.Power},{e.Forecast},{e.Morale},{e.Doubt}";
        foreach(var r in b.Riders) value+=$"/{r.Life},{r.Elite}";
        return value;
    }

    static void Reproducibility()
    {
        var rng=new RunRandom(123456);
        foreach(int expected in new[]{773634,867319,703105,425066,318417,81709})
            Check(rng.Next(1000000)==expected,"SC1 random sequence");
        Check(RunAction.TryRead("SC1-2147483647-P00E0X",out int maximum,out var commands) &&
            maximum==int.MaxValue && commands.Length==2,"Maximum seed");
        var full=new Battle(999);
        full.Deck.Add(Thunder);
        full.Draw(30);
        Check(full.Hand.Count==10 && full.Deck.Count==1,"Draw only to the hand limit");
        Card untouched=full.Deck[0];
        full.Draw(1);
        Check(full.Deck[0]==untouched,"Full hand does not consume the next card");
        Check(full.UseKit(0,9) && full.Hand.Count==10 && full.Hand[9]==untouched,"Discard opens one space");
        var test=new Battle(0);
        test.Draw(5);
        test.Discard.Add(Wind);
        test.Draw(3);
        Check(test.Discard.Count==1 && test.Deck.Count==0,"No shuffle while full");
        Check(RunAction.TryRead("SC2-0-P2XP1XP1X",out _,out _) && !RunAction.TryRead("SC1-0-P2XP1XP1X",out _,out _),
            "Only SC2 can summon, defend and retreat with three grain");
        Check(!RunAction.TryRead("SC1-0-P03",out _,out _) && !RunAction.TryRead("SC3-0-E0X",out _,out _)
            && !RunAction.TryRead("SC1-1-K09",out _,out _),"Reject illegal, unknown and stale codes");
        Check(RunAction.TryRead("0",out int zero,out var blank) && zero==0 && blank.Length==0,"Seed zero");
        for(int seed=0;seed<32;seed++) {
            var a=new Battle(seed);
            var states=new System.Collections.Generic.Queue<string>();
            states.Enqueue(Snapshot(a));
            a.UseKit(0,1);
            states.Enqueue(Snapshot(a));
            Check(a.Play(a.Hand.IndexOf(Strike),a.Center),"Initial attack");
            states.Enqueue(Snapshot(a));
            for(int i=0;i<Battle.Limit && a.State==Phase.Command;i++) {
                foreach(var card in new[]{Retreat,Cavalry,Guard}) {
                    int index=a.Hand.IndexOf(card);
                    if(index>=0 && a.Blocked(index)==null) {
                        Check(a.Play(index),"Play in recorded run");
                        states.Enqueue(Snapshot(a));
                    }
                }
                a.EndRound();
                states.Enqueue(Snapshot(a));
                Check(a.Hand.Count+a.Deck.Count+a.Discard.Count==10,"No mid-combat cards added");
            }
            Check(RunAction.TryRead(a.ReplayCode,out int restored,out var actions),"Valid transcript");
            var b=new Battle(restored);
            Check(Snapshot(b)==states.Dequeue(),"Same starting state");
            foreach(var action in actions) {
                if(action.Kind=='K') b.UseKit(action.Index,action.Pick);
                if(action.Kind=='P') b.Play(action.Index,action.Pick<0?null:b.Enemies[action.Pick]);
                if(action.Kind=='E') b.EndRound();
                Check(Snapshot(b)==states.Dequeue(),"Replay mismatch at "+b.ReplayCode);
            }
            Check(states.Count==0 && Snapshot(a)==Snapshot(b) && a.State!=Phase.Command,
                "Replay must reproduce the whole battle");
        }
    }

    static void Main()
    {
        Piles(); Riders(); Effects(); Inventory(); Exchange(); Targets(); Reproducibility();
        for(int seed=0;seed<100;seed++) {
            var g=new Battle(seed);
            for(int i=0;i<8 && g.State==Phase.Command;i++) {
                Check(g.Hand.Count==5 && g.Grain==3,"Turn start");
                if(seed%2==0) Play(g,Doubt);
                Next(g);
            }
            Check(g.State==Phase.Overrun || (g.State==Phase.Held && g.Round==8),"Terminal");
        }
        Console.WriteLine("PASS "+checks+" checks");
    }
}
