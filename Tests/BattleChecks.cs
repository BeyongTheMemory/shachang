using System;
using Shachang;
using Army=Shachang.Encounter;
using static Shachang.Card;

static class BattleChecks
{
    // Golden damage, scripted routes and replay codes below were recorded before SC54.
    const string PreviousCampaign="SC53", PreviousSingle="SC50S";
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
        if(Battle.NeedsTarget(card,game.RulesVersion) && target==null) target=game.Center.Alive?game.Center:game.Boss;
        Check(game.Play(game.Hand.Count-1,target),card.ToString());
    }

    static void Next(Battle game)
    {
        game.EndRound();
    }

    static void StarterComposition()
    {
        var opening=new[]{Strike,Guard,Cavalry,Retreat,Charge};
        foreach(int seed in new[]{0,3,int.MaxValue}) {
            var run=new Campaign(seed,PreviousCampaign);
            if(run.Council) Check(run.Decide(2) && run.Continue(),"Opening council");
            Check(run.Deck.Count==13 && run.Enter(0),"Start with thirteen cards");
            foreach(var g in new[]{run.Fight,new Battle(seed,PreviousSingle)}) {
                Check(string.Join(",",g.Hand)==string.Join(",",opening) && g.Deck.Count==8,"Opening five plus eight spares");
                Check(Copies(g,Strike)==4 && Copies(g,Guard)==4 && Copies(g,Cavalry)==2 &&
                    Copies(g,Retreat)==2 && Copies(g,Charge)==1,"Four strikes, four guards, two riders, two retreats, one charge");
                g.EndRound();
                Check(g.Hand.Count==5 && g.Deck.Count==3 && !g.Hand.Contains(Charge) && g.Discard.Contains(Charge) &&
                    RunAction.TryRead(g.ReplayCode,out _,out _),"No second charge until reshuffle");
            }
            var old=new Campaign(seed,"SC44");
            Check(old.Deck.Count==10 && old.Enter(0),"Legacy deck size");
            foreach(var g in new[]{old.Fight,new Battle(seed,"SC33S")}) {
                Check(g.Deck.Count==5 && g.Hand.Count==5,"Legacy hand and pile");
                foreach(var card in opening) Check(Copies(g,card)==2,"Two legacy copies");
                g.EndRound();
                Check(RunAction.TryRead(g.ReplayCode,out _,out _),"Legacy replay remains valid");
            }
        }
        var camp=FollowLeftPath(7,1,"SC46");
        WinFight(camp.Fight,true);
        Check(camp.Continue(1) && camp.Enter(0) && camp.Deck.Count==14 && camp.Train(13) &&
            string.Join(",",camp.Deck)==string.Join(",",Battle.StarterDeck()) &&
            RunAction.TryRead(camp.ReplayCode,out _,out _),"Train the new fourteenth card and replay");
    }

    static void Piles()
    {
        var g=new Battle(1,PreviousSingle);
        Check(g.Health==20 && g.Grain==3 && g.Hand.Count==5 && g.Deck.Count==8 && g.Discard.Count==0,"Opening");
        Check(g.Play(3) && g.Distance==1 && g.Play(3,g.Center) && g.Distance==0 && g.Center.Health==3,"Retreat + charge");
        Check(!g.Play(0,g.Center) && g.Grain==0 && g.Hand.Count==3 && g.Discard.Count==2,"Cannot overspend");
        g.DiscardAt(0);
        g.Deck.RemoveRange(2,g.Deck.Count-2);
        g.Hand.Clear();
        g.Draw(5);
        Check(g.Hand.Count==5 && g.Deck.Count==0 && g.Discard.Count==0,"2 + reshuffle + 3");
        g.Draw(5);
        Check(g.Hand.Count==5,"Empty draw");
        g=new Battle(10,PreviousSingle);
        g.Deck.Clear();
        g.Discard.Add(Thunder);
        Play(g,Draw);
        Check(g.Hand.Count==6 && g.Hand[5]==Thunder && g.Discard[0]==Draw,"No self draw");
        g=new Battle(11,PreviousSingle);
        Play(g,Supply);
        Check(g.Grain==4,"Excess grain");
        Play(g,Draw);
        Check(g.Hand.Count==7 && g.Deck.Count==6,"Draw two");
        Check(g.Commit(0,g.Center) && !g.Commit(1),"Pending lock");
        g.EndRound();
        g.Resolve(); g.Resolve();
        Check(g.Round==1 && g.Center.Health==4,"Resolve once");
    }

    static void Riders()
    {
        var g=new Battle(2,PreviousSingle);
        Play(g,Retreat); Play(g,Cavalry);
        Check(g.PreviewAttack(Elite,g.Center)==2,"Ordinary cavalry previews both hits");
        Play(g,Elite);
        Check(g.Center.Health==4 && g.RiderImpacts[(int)Slot.Center].Hits==2,"Ordinary cavalry strikes twice");

        g=new Battle(7,PreviousSingle);
        g.Riders.Add(new Rider { Elite=true, Life=3 });
        g.Center.Guard=3;
        Play(g,Retreat);
        Play(g,Elite);
        var contact=g.RiderImpacts[(int)Slot.Center];
        Check(contact.Hits==2 && contact.Blocked==3 && contact.Lost==1 && g.LastRiderDamage==4,
            "First strike absorbed, second breaks through");
        foreach(var foe in g.Enemies) foe.Doubt=true;
        g.ChangeMorale(-2);
        g.EndRound();
        contact=g.RiderImpacts[(int)Slot.Center];
        Check(contact.Hits==0 && contact.Blocked==0 && contact.Lost==0 && g.LastRiderDamage==0,
            "Zero damage clears old impact data without a phantom hit");

        foreach(var rules in new[]{PreviousCampaign,"SC31","SC30"}) {
            g=new Battle(2,rules);
            g.Center.Health=0;
            Play(g,Retreat);
            g.Riders.Add(new Rider());
            g.Riders.Add(new Rider { Elite=true, Life=3 });
            Play(g,Cavalry);
            int expected=rules=="SC30" ? 4 : rules=="SC31" ? 6 : 8;
            Check(g.PreviewAttack(Elite,g.Boss)==expected,"Mixed cavalry preview by replay version");
            Play(g,Elite);
            Check(g.Boss.Health==40-expected && g.LastRiderDamage==expected &&
                g.RiderImpacts[(int)Slot.Boss].Hits==expected-2,"Mixed cavalry by replay version");
        }

        foreach(var rules in new[]{PreviousCampaign,"SC31"}) {
            g=new Battle(2,rules);
            Play(g,Retreat); Play(g,Cavalry);
            int recruitDamage=rules=="SC31" ? 0 : 1;
            Check(g.Riders[0].JustSummoned && g.RiderStrikes(g.Riders[0],null)==0 &&
                g.PreviewAttack(MassCharge,g.Center)==3+recruitDamage,"Fresh squad previews only ordered attacks");
            Play(g,MassCharge,g.Center);
            Check(g.Center.Health==3-recruitDamage && g.LastRiderDamage==recruitDamage &&
                g.Distance==0 && g.Exhausted.Contains(MassCharge),"Charge includes recruits before clearing distance");
        }

        g=new Battle(2,PreviousCampaign);
        Play(g,Retreat); Play(g,Cavalry); Play(g,Tiger);
        Check(g.PreviewAttack(Elite,g.Center)==4,"Freshly upgraded squad previews two double-strength hits");
        Play(g,Elite,g.Center);
        Check(g.Center.Health==2 && g.RiderImpacts[(int)Slot.Center].Hits==2 && g.Riders[0].JustSummoned,
            "Orders do not clear summon state");
        Play(g,Thunder);
        Next(g);
        Check(!g.Riders[0].JustSummoned && g.LastRiderDamage==2 && !g.Center.Alive,
            "One automatic attack at the next opening");

        g=new Battle(2,"SC26S");
        g.Center.Health=0;
        Play(g,Wind); Play(g,Dust);
        Check(g.Distance==4 && g.Exhausted.Contains(Dust),"Wind applied once");
        Play(g,Cavalry); Play(g,Tiger); Play(g,Cavalry);
        Check(g.Riders[0].Life==3 && g.Riders[1].Life==1,"Upgrade");
        Play(g,Elite);
        Check(g.Boss.Health==24,"SC26S only tiger attacks twice");
        Play(g,MassCharge);
        Check(g.Distance==0 && g.LastRiderDamage==12 && g.Boss.Health==0 && g.State==Phase.Held,"All riders before reset");
        g=new Battle(3,PreviousSingle);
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
        g=new Battle(4,PreviousSingle);
        Play(g,Cavalry);
        hit=g.Incoming;
        Next(g);
        Check(g.Riders.Count==0 && g.Health==21-hit,"Overflow");
    }

    static void Effects()
    {
        var g=new Battle(5,PreviousSingle);
        g.Center.Health=0;
        Play(g,Counter); Play(g,Retreat); Play(g,Charge); Play(g,Counter);
        Check(g.Boss.Health==33,"Counter after spending distance");
        g=new Battle(6,"SC45S");
        Play(g,Drum); Play(g,FirstDrum);
        Check(g.Morale==2 && g.Deck[g.Deck.Count-1]==SecondDrum,"First drum");
        Next(g);
        Check(g.Morale==1 && g.Hand[0]==SecondDrum,"Timed stack");
        Check(!Battle.NeedsTarget(FirstDrum) && !Battle.NeedsTarget(SecondDrum) && !Battle.NeedsTarget(ThirdDrum),
            "No target selection for any drum");
        Check(!g.Play(0,g.Boss) && g.Play(0) && g.Morale==2 && g.BossProtected,"Second drum plays without a target");
        foreach(var enemy in g.Enemies)
            Check(enemy.Morale==-2,"Second drum affects every enemy, including the protected commander");
        var legacy=new Battle(6,"SC32");
        legacy.Hand.Add(SecondDrum);
        int index=legacy.Hand.Count-1;
        int hit=legacy.Incoming-legacy.Boss.Damage;
        Check(!legacy.Play(index) && legacy.Play(index,legacy.Boss) && legacy.Boss.Morale==-2 &&
            legacy.Incoming==hit && legacy.Center.Morale==0,"SC32 retains single-target drums");
        Next(g);
        Check(g.Morale==0 && g.Hand[0]==ThirdDrum && g.Play(0) && g.Morale==5 && g.Incoming==0,"Third drum");
        Check(g.Exhausted.Count==3 && !g.Discard.Contains(FirstDrum),"Exhaust");
        Next(g); Check(g.Morale==5 && g.Boss.Morale==-5 && g.Center.Morale==-5,"Second turn");
        g.Acquire(Treasure.Bow);
        Next(g); Check(g.Morale==1 && g.Boss.Morale==0 && g.Center.Morale==0 && g.Treasures.Contains(Treasure.Bow),"Expiration preserves bow");
        g=new Battle(7,PreviousSingle);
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
        g=new Battle(8,PreviousSingle);
        g.ChangeMorale(-4); g.ChangeFormationBonus(-2);
        Play(g,Strike); Play(g,Guard);
        Check(g.Center.Health==6 && g.Guard==0,"No negative damage");
        g.ChangeMorale(5); g.ChangeFormationBonus(4);
        Play(g,Strike); Play(g,Guard);
        Check(g.Center.Health==3 && g.Guard==3,"Positive modifiers");
    }

    static void Inventory()
    {
        var g=new Battle(9,PreviousSingle);
        Check(g.Bag.Count==0 && g.AddKit(Kit.BrickForJade),"No starting kit");
        Check(!g.UseKit(0) && !g.UseKit(0,5) && g.Hand.Count==5 && g.Bag.Count==1,"Missing or invalid discard");
        Check(g.UseKit(0,2) && g.Bag.Count==0 && g.Hand.Count==7 && g.Deck.Count==5 &&
            g.Discard.Count==1 && g.Discard[0]==Cavalry && g.Grain==3 && g.Riders.Count==0,"Discard without playing, draw three");
        Check(g.AddKit(Kit.Rations) && g.AddKit(Kit.Smoke) && g.AddKit(Kit.Medicine) && !g.AddKit(Kit.Rations),"Bag limit");
        Check(g.UseKit(0) && g.Grain==4 && g.UseKit(0) && g.Distance==1,"Consume");
        int hit=g.Incoming;
        g.EndRound();
        Check(g.Bag.Count==1 && g.Hand.Count==5 && g.State==Phase.Command && g.Health==20-hit,"Rewards");
        Check(g.UseKit(0) && g.Health==Math.Min(20,23-hit),"Healing");
        g.Acquire(Treasure.Seal); g.Acquire(Treasure.Bow); g.Acquire(Treasure.Saddle);
        Next(g);
        Check(g.Treasures.Count==3 && g.Morale==1 && g.Guard==0 && g.Distance==2 && g.FormationBonus==1,"Treasure passive");
        Check(Battle.TreasureNames[(int)Treasure.Seal].Contains("阵势 +1"),"Seal grants formation bonus");
    }

    static void Saddle()
    {
        var run=FollowLeftPath(574,7,"SC21");
        Check(run.Shopping && run.Buy(2) && run.Continue() && run.Enter(0),"Buy saddle and reach battle");
        var g=run.Fight;
        Check(g.Distance==1 && g.CounterBase==3 && g.ChargeBase==3 && g.Guard==0 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"First turn starts with distance, no guard");

        g=new Battle(9,PreviousSingle);
        g.Acquire(Treasure.Saddle);
        g.Acquire(Treasure.Saddle);
        g.ChangeFormationBonus(5);
        Play(g,Cavalry);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Guard==0 && g.Distance==1 && g.LastRiderDamage==1 &&
            g.Center.Health==5,"Single saddle triggers before automatic cavalry on extra turn");
        Play(g,Wind);
        Play(g,Thunder);
        g.EndRound();
        Check(g.Distance==3 && g.LastRiderDamage==3 && g.Guard==0 && g.GainedDistance,
            "Wind boosts saddle, distance accumulates and formation does not affect it");

        foreach(string version in new[]{"SC20","SC21"}) {
            run=FollowLeftPath(1,1,version);
            g=run.Fight;
            for(int i=0;i<6;i++) g.EndRound();
            bool current=version=="SC21";
            Check(g.Round==7 && g.Treasures.Contains(Treasure.Saddle) &&
                g.Guard==(current?0:g.GuardValue) && g.Distance==(current?1:0) &&
                g.Loot.Contains(current?"距离":"防御") && RunAction.TryRead(run.ReplayCode,out _,out _),
                "Round six drop matches the replay version");
        }
    }

    static void OpeningTreasures()
    {
        var g=new Battle(0,PreviousSingle);
        foreach(var item in new[]{Treasure.VanguardDrum,Treasure.FormationChart,Treasure.Bow,Treasure.Seal}) {
            g.Acquire(item);
            g.Acquire(item);
        }
        Check(g.Morale==2 && g.Damage(2)==4 && g.GuardValue==3,"Stack opening and permanent bonuses once");
        Play(g,Thunder);
        Next(g);
        Check(g.IsExtraTurn && g.Morale==1 && g.GuardValue==2,"Extra turn keeps only permanent bonuses");
        Next(g);
        Check(g.Round==2 && g.Morale==1 && g.GuardValue==2,"Opening passives expire once");

        var fast=new Battle(0,PreviousSingle);
        g=new Battle(0,PreviousSingle);
        foreach(var fight in new[]{fast,g}) {
            fight.Acquire(Treasure.Caltrops);
            fight.Acquire(Treasure.FormationChart);
            fight.Acquire(Treasure.HeartMirror);
            Play(fight,Guard);
            Check(fight.Guard==2,"Caltrops wait for turn end");
        }
        Check(g.DeployCaltrops() && !g.DeployCaltrops() && g.Guard==7,"Five fixed guard, once");
        g.ResolveContact();
        Check(g.Guard==6 && g.MirrorReady,"A fully blocked hit preserves the mirror");
        while(g.BetweenAttacks) g.ResolveContact();
        Next(fast);
        Check(Snapshot(g)==Snapshot(fast) && g.Health==20 && g.MirrorReady && g.Guard==0 &&
            !g.DeployCaltrops(),"Animated and instant guard expire identically");

        g=PackElite(1,"SC17");
        g.Acquire(Treasure.HeartMirror);
        Play(g,Guard);
        Play(g,Cavalry);
        g.ResolveContact();
        Check(g.MirrorReady && g.NextAttacker.HitDamage==3,"Rally does not consume the mirror");
        g.ResolveContact();
        Check(!g.MirrorReady && g.Guard==0 && g.Health==20 && g.Riders.Count==1,
            "First blade spends guard then mirror, protecting riders");
        g.ResolveContact();
        Check(g.Health==18 && g.Riders.Count==0 && g.Report.Contains("护心镜免疫 2"),"Second blade lands normally");

        g=TigerRoom().Fight;
        g.Acquire(Treasure.HeartMirror);
        Next(g);
        Check(g.Health==20 && !g.MirrorReady && Copies(g,Wound)==0,"Immune hits do not wound");
        Next(g);
        Check(g.Health<20 && Copies(g,Wound)==2,"Mirror is spent for this fight");

        var run=FollowLeftPath(1303,2,"SC41");
        Check(run.Shopping && run.Stock[0].Equipment==Treasure.VanguardDrum && run.Stock[0].Price==40 &&
            run.Stock[1].Equipment==Treasure.HeartMirror && run.Stock[1].Price==120 &&
            run.Stock[2].Equipment==Treasure.Caltrops && run.Stock[2].Price==60 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"SC41 shop and replay");
        var old=FollowLeftPath(1303,2,"SC40");
        foreach(var offer in old.Stock)
            Check(!offer.Equipment.HasValue || offer.Equipment.Value<Treasure.FeatherFan,"Original SC40 shop pool");
        run=FollowLeftPath(550,6,"SC41");
        int mapBonus=run.GuardBonus;
        Check(run.Shopping && run.Stock[0].Equipment==Treasure.FormationChart && run.Stock[0].Price==30 &&
            run.Buy(0) && !run.Buy(0) && run.Continue() && run.Enter(0) &&
            run.Fight.FormationBonus==mapBonus+1 && RunAction.TryRead(run.ReplayCode,out _,out _),
            "Buy the chart once and equip it next battle");
        run=FollowLeftPath(13,3,"SC41");
        WinFight(run.Fight,true);
        Check(run.DroppedTreasures.Count==2 && run.Owns(Treasure.Caltrops) && run.Owns(Treasure.FormationChart) &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Caltrops and chart drop together");
        run=FollowLeftPath(990,4,"SC41");
        Check(run.Owns(Treasure.VanguardDrum) && run.Fight.Morale==1 && run.Fight.MirrorReady,
            "Drum and mirror apply after a double drop");
        Next(run.Fight);
        Check(!run.Fight.MirrorReady && run.Fight.Morale==0,"Opening effects consumed");
        WinFight(run.Fight,true);
        Check(run.Continue() && run.Enter(0) && run.Fight.MirrorReady && run.Fight.Morale==1 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Next encounter refreshes both treasures");
    }

    static void NewTreasures()
    {
        var old=FollowLeftPath(8,10,"SC4");
        for(int i=6;i<9;i++)
            Check(!old.ShowOffer(i) && !old.Buy(i) && !RunAction.TryRead(old.ReplayCode+"B"+i+"X",out _,out _),
                "Old shops cannot sell new treasures");
        var run=FollowLeftPath(1014,6,"SC23");
        Check(run.Shopping && run.Owns(Treasure.SupplyCart) && run.Owns(Treasure.CommandFlag) &&
            !run.ShowOffer(6) && run.ShowOffer(7) && !run.ShowOffer(8) && run.Buy(7) && !run.ShowOffer(7) &&
            run.Continue() && run.Enter(0),"Drop two opening items and buy the third");
        var g=run.Fight;
        Check(g.Grain==5 && g.Hand.Count==7 && g.Deck.Count==3 && g.Hand[0]==Strike && g.Hand[4]==Charge,
            "Keep normal opening cards and draw two extras");
        Check(g.Play(1) && g.Play(1) && g.Play(1) && g.Play(2) && g.Grain==1 && g.FifthCardFree &&
            g.Cost(Charge)==0 && g.BaseCost(Charge)==2,"Fifth play is free");
        Check(!g.Commit(1) && g.FifthCardFree && g.Commit(1,g.Center) && g.Grain==1 &&
            !g.FifthCardFree && g.Cost(Charge)==2 && !g.Commit(0,g.Center),"Single discount at valid commit");
        g.Resolve();
        Check(g.Blocked(1)=="粮草不足" && g.Play(0,g.FrontTarget) && g.Grain==0 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Sixth play costs grain and replays");
        run=FollowLeftPath(1014,6,"SC23");
        Check(run.Buy(7) && run.Continue() && run.Enter(0),"Reopen equipped battle");
        g=run.Fight;
        Check(g.Play(1) && g.Play(1) && g.Play(1) && g.Play(1,g.Center) && g.Grain==0 &&
            g.FifthCardFree && g.AddKit(Kit.BrickForJade) && g.UseKit(0,0) && g.FifthCardFree,
            "Kit, discard and draw do not consume the discount");
        g.Hand.Add(Wound);
        Check(!g.Play(g.Hand.Count-1) && g.FifthCardFree,"Unplayable cards remain blocked");
        Play(g,Thunder);
        Next(g);
        Check(g.Round==1 && g.IsExtraTurn && g.Grain==3 && g.Hand.Count==5 && g.CardsPlayedThisTurn==0 &&
            g.Cost(Thunder)==3,"Extra turn resets plays without repeating opening bonuses");
        Play(g,Supply);
        Play(g,Guard);
        Play(g,Retreat);
        Play(g,Guard);
        Check(g.FifthCardFree,"Fifth card is free on extra turns");
        Next(g);
        Check(!g.IsExtraTurn && g.Round==2 && g.CardsPlayedThisTurn==0 && g.Grain==3 &&
            g.Hand.Count==5 && !g.FifthCardFree,"Unused discount expires at turn end");
    }

    static void Exchange()
    {
        var g=new Battle(22,PreviousSingle);
        g.AddKit(Kit.BrickForJade);
        g.Hand.Clear();
        Check(!g.UseKit(0,0) && g.Bag.Count==1 && g.Deck.Count==8,"No hand, no consumption");
        g.Hand.Add(Dust);
        g.Deck.Clear();
        g.Deck.Add(Guard);
        g.Discard.Add(Thunder);
        Check(g.UseKit(0,0) && g.Hand.Count==3 && g.Hand[0]==Guard && g.Hand.Contains(Thunder)
            && g.Hand.Contains(Dust) && g.Distance==0 && g.Exhausted.Count==0 && g.Discard.Count==0,
            "Discard first, reshuffle, finish draw; no exhaust");
        Check(!g.UseKit(0,0),"Single use");
        g=new Battle(23,PreviousSingle);
        g.AddKit(Kit.BrickForJade);
        Check(g.Commit(0,g.Center) && !g.UseKit(0,0),"Pending hit locks kit");
        g.Resolve();
        Check(g.Play(g.Hand.IndexOf(Guard)) && g.Grain==1,"One grain left");
        Check(g.Play(g.Hand.IndexOf(Cavalry)) && g.Grain==0 && g.Riders.Count==1,"One grain summons a squad");
        g.Hand.Add(Thunder);
        Check(g.UseKit(0,g.Hand.IndexOf(Thunder)) && g.Grain==0 && g.ExtraTurns==0 && g.Discard.Contains(Thunder),"Discard unaffordable card");
        g=new Battle(24,PreviousSingle);
        g.EndRound();
        Check(g.State==Phase.Command && g.Bag.Count==0 && g.Hand.Count==5,"Round end gives no kits");
    }

    static void Targets()
    {
        var g=new Battle(20,PreviousSingle);
        var left=g.Enemies[(int)Slot.Left];
        var right=g.Enemies[(int)Slot.Right];
        Check(g.Enemies.Count==4 && g.Center.Alive && g.Boss.Health==40,"Enemy formation");
        Check(!g.Commit(0) && !g.Commit(0,g.Boss) && !g.Commit(0,new Battle(20,PreviousSingle).Center)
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
        g=new Battle(21,PreviousSingle);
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
            $"/{b.Morale},{b.FormationBonus},{b.Wind},{b.ScoutRounds},{b.ExtraTurns},{b.IsExtraTurn},{b.GainedDistance},{b.Stunned}"+
            $"/{b.ChargedThisTurn},{b.SpentDistanceThisTurn},{b.PlunderedThisTurn},{b.ForagedThisTurn},{b.MirrorReady}";
        foreach(var e in b.Enemies) value+=$"/{e.Health},{e.Power},{e.Forecast},{e.Morale},{e.Doubt},{e.JustSummoned},{e.Called},{e.Summoning}";
        foreach(var r in b.Riders) value+=$"/{r.Life},{r.Elite},{r.JustSummoned}";
        return value;
    }

    static void EnemySequence()
    {
        var g=new Battle(11,PreviousSingle);
        Check(g.Play(g.Hand.IndexOf(Guard)) && g.Play(g.Hand.IndexOf(Cavalry)),"Guard and rider");
        Check(g.NextAttacker.Slot==Slot.Left,"Left flank goes first");
        g.ResolveContact();
        Check(g.Round==1 && g.Guard==0 && g.Riders.Count==1 && g.NextAttacker==g.Center,"Guard takes the first hit");
        Check(!g.Play(0,g.Center) && !g.UseKit(0,0),"No orders between contacts");
        g.ResolveContact();
        Check(g.Riders.Count==0 && g.Health==20 && g.NextAttacker.Slot==Slot.Right,"Center takes out the rider");
        g.ResolveContact();
        Check(g.Health==19 && g.Round==1 && g.NextAttacker==g.Boss,"Right hits hero before commander");
        g.ResolveContact();
        Check(g.Round==2 && g.Health==18 && !g.BetweenAttacks && g.Hand.Count==5,"Boss finishes round once");
        var control=new Battle(11,PreviousSingle);
        control.Play(control.Hand.IndexOf(Guard));
        control.Play(control.Hand.IndexOf(Cavalry));
        control.EndRound();
        Check(Snapshot(control)==Snapshot(g) && RunAction.TryRead(g.ReplayCode,out _,out _),"Instant and animated rounds agree");
        g=new Battle(0,PreviousSingle);
        g.Enemies[(int)Slot.Left].Health=0;
        g.Center.Doubt=true;
        Check(g.NextAttacker==g.Boss,"Skip dead, doubtful and preparing ranks");
        g=new Battle(11,PreviousSingle);
        g.Enemies[(int)Slot.Left].Morale=20;
        g.ResolveContact();
        Check(g.Health==0 && g.State==Phase.Overrun && !g.EnemyActs && !g.BetweenAttacks,"Lethal hit ends the sequence");
    }

    static void Reproducibility()
    {
        var rng=new RunRandom(123456);
        foreach(int expected in new[]{773634,867319,703105,425066,318417,81709})
            Check(rng.Next(1000000)==expected,"SC1 random sequence");
        Check(RunAction.TryRead("SC1-2147483647-P00E0X",out int maximum,out var commands) &&
            maximum==int.MaxValue && commands.Length==2,"Maximum seed");
        var full=new Battle(999,PreviousSingle);
        full.Deck.Add(Thunder);
        full.Draw(30);
        Check(full.Hand.Count==10 && full.Deck.Count==4,"Draw only to the hand limit");
        Card untouched=full.Deck[full.Deck.Count-1];
        full.Draw(1);
        Check(full.Deck.Count==4 && full.Deck[full.Deck.Count-1]==untouched,"Full hand does not consume the next card");
        Check(full.AddKit(Kit.BrickForJade) && full.UseKit(0,9) && full.Hand.Count==10 && full.Hand[9]==untouched,"Discard opens one space");
        var test=new Battle(0,PreviousSingle);
        test.Draw(5);
        test.Deck.Clear();
        test.Discard.Add(Wind);
        test.Draw(3);
        Check(test.Discard.Count==1 && test.Deck.Count==0,"No shuffle while full");
        Check(RunAction.TryRead("SC2-0-P2XP1XP1X",out _,out _) && !RunAction.TryRead("SC1-0-P2XP1XP1X",out _,out _),
            "Only SC2 can summon, defend and retreat with three grain");
        Check(!RunAction.TryRead("SC1-0-P03",out _,out _) && !RunAction.TryRead("SC3-0-E0X",out _,out _)
            && !RunAction.TryRead("SC1-1-K09",out _,out _),"Reject illegal, unknown and stale codes");
        Check(RunAction.TryRead("0",out int zero,out var blank) && zero==0 && blank.Length==0,"Seed zero");
        for(int seed=0;seed<32;seed++) {
            var a=new Battle(seed,seed%2==0?PreviousSingle:"SC21S");
            var states=new System.Collections.Generic.Queue<string>();
            states.Enqueue(Snapshot(a));
            if(a.UseKit(0,1)) states.Enqueue(Snapshot(a));
            Check(a.Play(a.Hand.IndexOf(Strike),a.Center),"Initial attack");
            states.Enqueue(Snapshot(a));
            for(int i=0;i<60 && a.State==Phase.Command;i++) {
                foreach(var card in new[]{Retreat,Cavalry,Guard}) {
                    int index=a.Hand.IndexOf(card);
                    if(index>=0 && a.Blocked(index)==null) {
                        Check(a.Play(index),"Play in recorded run");
                        states.Enqueue(Snapshot(a));
                    }
                }
                a.EndRound();
                states.Enqueue(Snapshot(a));
                Check(a.Hand.Count+a.Deck.Count+a.Discard.Count==Battle.StarterDeck(a.RulesVersion).Count,"No mid-combat cards added");
            }
            Check(RunAction.TryRead(a.ReplayCode,out int restored,out var actions),"Valid transcript");
            var b=new Battle(restored,a.RulesVersion);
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

    static void CheckRoutes(RouteMap map)
    {
        Check(map.Width(0)==1 && map.At(0,0)==Room.Start,"One camp");
        Check(map.Width(map.BossRow)==1 && map.At(map.BossRow,0)==Room.Boss,"One boss");
        // Count all suffixes bottom-up. Every edge consumes exactly one step.
        int[] ways={1};
        var maxima=new int[4,5];
        for(int row=map.BossRow-1;row>=0;row--) {
            int[] counts=new int[map.Width(row)];
            var next=new int[4,5];
            bool[] inbound=new bool[ways.Length];
            int last=0;
            for(int from=0;from<counts.Length;from++) {
                if(row>0) Check(map.At(row,from)<Room.Boss,"No earlier boss");
                for(int to=0;to<ways.Length;to++) {
                    if(!map.Linked(row,from,to)) continue;
                    Check(to>=last,"No crossing paths");
                    last=to;
                    inbound[to]=true;
                    counts[from]+=ways[to];
                    for(int t=0;t<5;t++) next[from,t]=Math.Max(next[from,t],maxima[to,t]);
                }
                if(row>0 && !map.IsExtra(row)) next[from,(int)map.At(row,from)]++;
                Check(counts[from]>0,"No dead ends");
            }
            Check(Array.TrueForAll(inbound,b=>b),"All rooms reachable");
            ways=counts;
            maxima=next;
        }
        Check(ways[0]>=3,"Multiple routes");
        Check(maxima[0,(int)Room.Quartermaster]<=3 && maxima[0,(int)Room.Training]<=3 &&
            maxima[0,(int)Room.Mystery]<=5 && maxima[0,(int)Room.Elite]<=5,"Limits include diagonal routes");
    }

    static Enemy BanditTarget(Battle g)
    {
        foreach(var enemy in g.Enemies) if(enemy.Alive && enemy!=g.Boss) return enemy;
        return g.Boss;
    }

    // Exercise progression with legal kills, including a charged finishing blow
    // against Lian Po without provoking his axe while building distance.
    static void WinFight(Battle g,bool useKits=false)
    {
        PlayFight(g,useKits);
        Check(g.State==Phase.Held,"Defeat target "+g.Seed+" "+g.Objective+" "+g.Round);
    }

    static void PlayFight(Battle g,bool useKits)
    {
        for(int turn=0;turn<80 && g.State==Phase.Command;turn++) {
            if(useKits && g.MissingLife>=Battle.MedicineHealing(g.RulesVersion)) g.UseKit(g.Bag.IndexOf(Kit.Medicine));
            if(g.Hand.Contains(Flood)) g.Play(g.Hand.IndexOf(Flood));
            if(g.LiMu && g.AmbushNow) g.Play(g.Hand.IndexOf(Rescue));
            if(g.State!=Phase.Command) break;
            if(g.GuardingPass) {
                foreach(var slot in new[]{Slot.Left,Slot.Right,Slot.Center}) {
                    var unit=g.Enemies[(int)slot];
                    while(unit.Alive && g.Play(g.Hand.IndexOf(Strike),unit)) {}
                    if(unit.Alive && g.Distance>0) g.Play(g.Hand.IndexOf(Charge),unit);
                }
                while(g.Play(g.Hand.IndexOf(Guard))) {}
                while(g.Play(g.Hand.IndexOf(Cavalry))) {}
                while(g.Play(g.Hand.IndexOf(Retreat))) {}
            } else if(g.Tumu) {
                while(g.Play(g.Hand.IndexOf(Retreat))) {}
                if(g.DefendingArmy) {
                    foreach(int i in new[]{1,2,0}) if(g.Aid(i)) break;
                }
                while(g.Play(g.Hand.IndexOf(Cavalry))) {}
                while(g.Play(g.Hand.IndexOf(Strike),g.FrontTarget)) {}
                if(g.Distance>0) g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
                while(g.Play(g.Hand.IndexOf(Guard))) {}
            } else if(g.Mobei) {
                while(g.Play(g.Hand.IndexOf(Retreat))) {}
                if(g.Distance>0 && (g.Damage(g.ChargeBase)>=g.FrontTarget.Health || g.Flight>=14))
                    g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
                while(g.Play(g.Hand.IndexOf(Cavalry))) {}
                while(g.Play(g.Hand.IndexOf(Strike),g.FrontTarget)) {}
                if(!g.GuardLocked) while(g.Play(g.Hand.IndexOf(Guard))) {}
            } else if(g.ZhaoScouts) {
                g.Play(g.Hand.IndexOf(Strike),g.FrontTarget);
                if(g.Distance>0) g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
                g.Play(g.Hand.IndexOf(Retreat));
                g.Play(g.Hand.IndexOf(Cavalry));
            } else if((g.ZhaoVanguard || g.Routed) && Campaign.HasExpandedDeck(g.RulesVersion)) {
                // Only one charge per cycle. Use the extra strikes between charges.
                while(g.Play(g.Hand.IndexOf(Retreat))) {}
                if(g.Damage(g.ChargeBase)>=g.FrontTarget.Health)
                    g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
                while(g.State==Phase.Command && g.Play(g.Hand.IndexOf(Strike),g.FrontTarget)) {}
                while(g.Play(g.Hand.IndexOf(Cavalry))) {}
                while(g.Play(g.Hand.IndexOf(Guard))) {}
            } else if(g.ZhaoVanguard || g.Routed) {
                g.Play(g.Hand.IndexOf(Retreat));
                g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
            } else if(g.Marauders && g.EnforceEnemyHealthFloor && g.Damage(g.StrikePower)<3*g.Scale) {
                // Wound the wings and build distance. Guard a rider while the enemy
                // replaces one wing, then finish both survivors after the opening hit.
                var left=g.Enemies[1];
                var right=g.Enemies[2];
                var weak=left.Health<right.Health?left:right;
                var strong=weak==left?right:left;
                if(!g.FullRanks) {
                    int survivors=0;
                    foreach(var unit in g.Enemies) {
                        if(unit.Alive && unit.Health<=g.Damage(g.StrikePower)) g.Play(g.Hand.IndexOf(Strike),unit);
                        if(unit.Alive) survivors++;
                    }
                    if(g.Distance>0 && survivors==1) g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
                    g.Play(g.Hand.IndexOf(Retreat));
                } else if(strong.Health<=g.Damage(g.StrikePower) && g.Distance>=3
                    && g.Hand.Contains(Guard) && g.Hand.Contains(Cavalry)) {
                    g.Play(g.Hand.IndexOf(Strike),weak);
                } else {
                    if(strong.Health>g.Damage(g.StrikePower)) g.Play(g.Hand.IndexOf(Strike),strong);
                    g.Play(g.Hand.IndexOf(Retreat));
                }
                while(g.Play(g.Hand.IndexOf(Guard))) {}
                while(g.Play(g.Hand.IndexOf(Cavalry))) {}
            } else if(g.Marauders) {
                // Use two attacks in one round to outpace reinforcements.
                while(g.Play(g.Hand.IndexOf(Strike),g.FrontTarget)) {}
                if(g.Distance>0) g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
                g.Play(g.Hand.IndexOf(Retreat));
                g.Play(g.Hand.IndexOf(Guard));
                g.Play(g.Hand.IndexOf(Cavalry));
            } else if(!g.LegacyLoot && g.Bandits && !g.Leaderless) {
                if(useKits && g.Round==1) g.UseKit(g.Bag.IndexOf(Kit.Smoke));
                if(g.HasBanditFollowers && BanditTarget(g).Health>g.Damage(g.StrikePower)) {
                    g.Play(g.Hand.IndexOf(Retreat));
                    g.Play(g.Hand.IndexOf(Charge),BanditTarget(g));
                }
                if(!g.HasBanditFollowers && g.Damage(g.ChargeBase)>=g.Boss.Health)
                    g.Play(g.Hand.IndexOf(Charge),g.Boss);
                g.Play(g.Hand.IndexOf(Strike),BanditTarget(g));
                g.Play(g.Hand.IndexOf(Retreat));
                g.Play(g.Hand.IndexOf(Guard));
            } else if(g.Bandits && g.DistanceSaddle && !g.Leaderless && !g.HasBanditFollowers) {
                // Build toward a lethal charge instead of relying on passive guard.
                g.Play(g.Hand.IndexOf(Guard));
                if(g.Damage(g.ChargeBase)>=g.Boss.Health) g.Play(g.Hand.IndexOf(Charge),g.Boss);
                g.Play(g.Hand.IndexOf(Retreat));
                g.Play(g.Hand.IndexOf(Strike),g.Boss);
            } else if(!g.LegacyLoot && g.Boss.IsBeast) {
                if(g.Damage(g.ChargeBase)>=g.Boss.Health) g.Play(g.Hand.IndexOf(Charge),g.Boss);
                g.Play(g.Hand.IndexOf(Guard));
                g.Play(g.Hand.IndexOf(Cavalry));
                g.Play(g.Hand.IndexOf(Retreat));
                g.Play(g.Hand.IndexOf(Strike),g.Boss);
            } else if(!g.LegacyLoot && g.Boss.MaxHealth==40*g.Scale && !g.Boss.ScorchedEarth) {
                while(g.Play(g.Hand.IndexOf(Fury))) {}
                var target=g.Enemies[1].Alive?g.Enemies[1]:g.Enemies[2].Alive?g.Enemies[2]:g.FrontTarget;
                if(g.FrontTarget==g.Boss && g.Damage(g.ChargeBase)>=g.Boss.Health)
                    g.Play(g.Hand.IndexOf(Charge),g.Boss);
                g.Play(g.Hand.IndexOf(Guard));
                g.Play(g.Hand.IndexOf(Retreat));
                if(target!=g.Boss) g.Play(g.Hand.IndexOf(Strike),target);
                g.Play(g.Hand.IndexOf(Cavalry));
            } else if(g.Boss.ScorchedEarth) {
                var target=g.FrontTarget;
                if(g.Damage(g.ChargeBase)>=target.Health+target.Guard)
                    g.Play(g.Hand.IndexOf(Charge),target);
                g.Play(g.Hand.IndexOf(Guard));
                while(g.Play(g.Hand.IndexOf(Retreat))) {}
                g.Play(g.Hand.IndexOf(Guard));
            } else {
                g.Play(g.Hand.IndexOf(Guard));
                if(!g.Bandits && !g.Leaderless) g.Play(g.Hand.IndexOf(Retreat));
                g.Play(g.Hand.IndexOf(Strike),g.Bandits?BanditTarget(g):g.FrontTarget);
                g.Play(g.Hand.IndexOf(Cavalry));
                if(g.Distance>=2) g.Play(g.Hand.IndexOf(Charge),g.FrontTarget);
            }
            g.EndRound();
        }
        Check(g.State==Phase.Escaped || g.State==Phase.Overrun || (g.State==Phase.Held && (g.Leaderless ? !g.FrontTarget.Alive : !g.Boss.Alive || (g.DefendingCamp && g.Round==8) || (g.GuardingPass && g.Round==6))),"Legal battle outcome "+g.Seed+" "+g.Objective);
    }

    static Campaign FollowLeftPath(int seed,int step,string version=PreviousCampaign,bool allowDefeat=false)
    {
        var run=new Campaign(seed,version);
        if(run.Council) Check(run.Decide(2) && run.Continue(),"Resolve opening council");
        for(int row=1;row<=step;row++) {
            Check(run.Enter(0),"Leftmost path");
            if(row==step) break;
            if(run.Decision!=XiangfanEvent.None) Check(run.Decide(1),"Resolve hidden council");
            if(run.AwaitingCamp) Check(run.Rest(),"Rest on leftmost path");
            if(run.Fight!=null) {
                PlayFight(run.Fight,true);
                if(allowDefeat && run.Fight.State!=Phase.Held) return null;
            }
            Check(run.Continue(),"Continue on leftmost path "+seed);
        }
        return run;
    }

    static void TurnInGoods()
    {
        const string shop="SC55-154-Q1XR0XP1XP2XP03E0XP4XP0XP03E0XP0XP3XP03C0XR0XP3XP30E0XP43P1XP1XE0XP03P3XP1XE0XP2XP0XE0XP43C0XR0XP1XP1XP1XE0XP1XP1XP03E0XP2XP0XP03E0XP0XP03E0XC0XR0XP3XP30C0XR0X";
        var run=RoadRun(shop);
        int earned=run.TotalEarned;
        Check(run.Shopping && run.Merit==140 && run.InventoryCount==5 && run.PurchaseBlocked(3)=="已装满","Full bag");
        Check(new Offer(Kit.Rations,19).TurnInValue==5 && new Offer(Treasure.Seal,51).TurnInValue==15,
            "Truncate per item before adding");
        Check(!run.TurnIn(-1) && !run.TurnIn(5) && run.ReplayCode==shop && !RunAction.TryRead(shop+"Y0X",out _,out _)
            && !RunAction.TryRead(shop+"Y99",out _,out _),"Invalid turn-ins cannot change the run");
        Check(run.CarriedOffer(3).Equipment==Treasure.HorseArmor && run.TurnIn(3) && run.Merit==164 &&
            !run.Owns(Treasure.HorseArmor) && run.Owns(Treasure.CommandFlag),"Remove one treasure and its effect");
        Check(run.TurnIn(2) && run.Merit==170 && run.Supplies.Count==2 && run.TotalEarned==earned &&
            run.ReplayCode==shop+"Y03Y02","One free slot and no ranking points");
        Check(run.Buy(3) && run.Merit==150 && run.Supplies.Count==3,"Reuse the slot without leaving");
        var restored=RoadRun(run.ReplayCode);
        Check(restored.Merit==run.Merit && restored.TotalEarned==earned && restored.Supplies[2]==run.Supplies[2] &&
            restored.Equipment.Count==1 && restored.Equipment[0]==Treasure.CommandFlag,"Replay restores equipment and kits");
        Check(run.TurnIn(0) && run.TurnIn(0) && run.Buy(3) && run.Supplies[0]==run.Supplies[1] &&
            run.TurnIn(1) && run.Supplies.Count==1 && run.Supplies[0]==run.Stock[3].Consumable,"Duplicate kits are separate");
        Check(run.Continue() && !run.TurnIn(0) && !RunAction.TryRead(run.ReplayCode+"Y00",out _,out _),"No turn-in outside shop");
        Console.WriteLine("PASS turn-in, exchange and replay");
    }

    static void Quartermaster()
    {
        var quick=new Campaign(31,"SC4");
        Check(quick.Enter(0) && quick.Current==Room.Skirmish,"Small encounter");
        var first=quick.Fight;
        for(int turn=0;turn<2;turn++) {
            Check(first.Play(first.Hand.IndexOf(Retreat)) && first.Play(first.Hand.IndexOf(Charge),first.Boss),
                "Defeat scout by charging");
            first.EndRound();
        }
        Check(!first.Boss.Alive && quick.Merit==20 && quick.Continue() && quick.Merit==20,"Early victory paid once");
        Check(quick.TotalEarned==20,"Ranking counts an early victory once");
        var lost=new Campaign(5,"SC4");
        for(int step=1;step<=9;step++) {
            Check(lost.Enter(0),"Follow path to elite");
            if(step==9) while(lost.Fight.State==Phase.Command && lost.Fight.Round<50) lost.Fight.EndRound();
            else if(lost.Fight!=null) WinFight(lost.Fight);
            if(step<9) Check(lost.Continue(),"Reach elite");
        }
        Check(lost.Current==Room.Elite && lost.Fight.State==Phase.Overrun && lost.Reward==0 &&
            lost.Merit==190 && !lost.Continue(),"No reward on defeat");
        var empty=FollowLeftPath(18,1,"SC5");
        string original=empty.ReplayCode;
        Check(empty.Shopping && empty.Merit==0 && !empty.Buy(3) && !empty.Buy(-1) && !empty.Buy(6) &&
            empty.ReplayCode==original,"Insufficient funds and invalid stock");
        Check(!RunAction.TryRead(original+"B3X",out _,out _) && !RunAction.TryRead(original+"B0X",out _,out _),
            "Reject unaffordable replay");
        Check(empty.Continue() && !empty.Shopping && !empty.Buy(3),"Leave without buying");
        var old=FollowLeftPath(8,10,"SC3");
        Check(old.Merit==0 && !old.Shopping && old.EventText!=null && !old.Buy(0) &&
            RunAction.TryRead(old.ReplayCode,out _,out _,out var version) && version=="SC3","SC3 keeps support room");

        var run=FollowLeftPath(1024,10,"SC6");
        Check(run.Shopping && run.Merit==190 && run.Buy(0) && run.Merit==140,"Equipment purchase");
        Check(run.TotalEarned==190,"Shopping changes funds but not earned merit");
        original=run.ReplayCode;
        Check(!run.Buy(0) && run.Merit==140 && original==run.ReplayCode &&
            !RunAction.TryRead(original+"B0X",out _,out _),"Reject duplicate equipment");
        Check(run.Buy(3) && run.Buy(5) && run.Merit==100 && !run.Buy(4) && run.Merit==100,
            "Two purchased kits reserve the starter slot");
        Check(run.Buy(2) && run.Merit==0 && run.Continue() && !run.Buy(1),"Exact payment");
        Check(run.TotalEarned==190,"Leaving the shop preserves the ranking score");
        Check(run.Enter(0),"Reach another battle");
        var fight=run.Fight;
        Check(fight.Treasures.Count==2 && fight.Guard==fight.GuardValue && fight.Guard>=2,"Saddle on first turn");
        Check(fight.Bag.Count==3 && fight.UseKit(2,0) && run.Supplies.Count==2,"Starter is temporary");
        Check(fight.UseKit(1) && fight.Distance==1 && run.Supplies.Count==1,"Spend second purchased kit");
        fight.EndRound();
        Check(fight.Bag[1]==Kit.Rations && fight.UseKit(1) && run.Supplies.Count==1,
            "Spending a matching battle drop preserves purchased kit");
        WinFight(fight);
        Check(run.Continue() && run.Enter(0) && run.Fight.Bag[0]==Kit.Rations && run.Fight.Treasures.Count==2,
            "Unused supplies and equipment carry forward");
        Check(run.Fight.UseKit(0) && run.Supplies.Count==0 && RunAction.TryRead(run.ReplayCode,out _,out _),
            "Consume final kit and validate history");
        var bow=FollowLeftPath(31,5,"SC4");
        Check(bow.Buy(1) && bow.Merit==10 && bow.Continue() && bow.Enter(0) &&
            bow.Fight.Treasures.Contains(Treasure.Bow) && bow.Fight.Morale>=1,"Bow equips automatically");
    }

    static Campaign AtDecision()
    {
        var run=FollowLeftPath(15,14,"SC10");
        Check(run.Shopping && run.Buy(0) && run.Buy(1) && run.Buy(2) && run.Buy(5),"Three treasures and smoke");
        for(int row=15;row<=16;row++) {
            Check(run.Continue() && run.Enter(0),"Reach Changping decision");
            if(run.Fight!=null) WinFight(run.Fight);
        }
        Check(run.AwaitingDecision && run.Merit<200 && run.Equipment.Count==3,"Decision with limited funds");
        return run;
    }

    static void Changping()
    {
        var run=AtDecision();
        string log=run.ReplayCode;
        Check(!run.Continue() && !run.Decide(0) && !run.Decide(3) && run.ReplayCode==log,"No skipping or invalid choice");
        foreach(string suffix in new[]{"C0X","H0X","H10","H3X","H1XH2X","H2XH1X","H1XR0X"})
            Check(!RunAction.TryRead(log+suffix,out _,out _),"Illegal history action "+suffix);
        Check(run.Decide(1) && run.Merit==0 && run.Equipment.Count==0 && run.Supplies.Count==1 &&
            !run.Decide(2),"Remove up to three treasures only once");
        var again=AtDecision();
        Check(again.Decide(1) && again.EventText==run.EventText,"Seeded loss order");
        Check(run.Continue() && run.Enter(0) && run.Fight.Boss.Name=="赵括" && run.Fight.Treasures.Count==0 &&
            run.Fight.Bag[0]==Kit.Smoke && RunAction.TryRead(run.ReplayCode,out _,out _),"Zhao Kuo without equipment");
        Check(!run.Fight.Boss.ScorchedEarth && run.Fight.Boss.Attacking,"Zhao Kuo keeps his intent");
        var decline=AtDecision();
        int merit=decline.Merit;
        Check(decline.Decide(2) && decline.Merit==merit && decline.Equipment.Count==3 && decline.Continue() &&
            decline.Enter(0) && decline.Fight.Boss.Name=="廉颇" && decline.Fight.Treasures.Count==3 &&
            RunAction.TryRead(decline.ReplayCode,out _,out _),"Lian Po with full inventory");
    }

    static Battle LianPo()
    {
        var run=AtDecision();
        Check(run.Decide(2) && run.Continue() && run.Enter(0),"Decline and fight");
        return run.Fight;
    }

    static void Fortification()
    {
        var g=LianPo();
        Check(g.Boss.Fortifying && g.Boss.ScorchedEarth && !g.Boss.Attacking && g.Boss.Morale==10 &&
            g.Boss.Damage==0 && g.Boss.AttackDamage==10+g.Boss.Power && !g.Hand.Contains(Qingye),"Starts seated");
        Check(!g.Play(0,g.Boss) && g.Boss.Fortifying,"Protected boss unaffected");
        Next(g);
        foreach(var e in g.Enemies) Check(e.Guard==5,"Defend all living allies");
        Check(g.Boss.Morale==20 && !g.Hand.Contains(Qingye) && !g.Deck.Contains(Qingye),"Guards do not inflict Qingye");
        Play(g,Strike,g.Center);
        Check(g.Center.Health==6 && g.Center.Guard<5 && g.Boss.Fortifying,"Guards hit independently");
        Next(g);
        Check(g.Center.Guard==5 && g.Boss.Guard==5 && g.Boss.Morale==30,"Refresh guard, stack morale");
        Play(g,Thunder);
        Next(g);
        Check(g.Boss.Morale==30 && g.Boss.Guard==5 && g.IsExtraTurn,"No extra enemy tick");
        Play(g,Doubt,g.Boss);
        Next(g);
        Check(g.Boss.Guard==0 && g.Center.Guard==0 && g.Boss.Morale==40 && g.Boss.Fortifying,"Doubt skips defense");
        Next(g);
        g.Center.Health=0;
        g.ChangeMorale(-g.Morale);
        Play(g,Charge,g.Boss);
        Check(g.Boss.Fortifying,"Zero damage does not provoke");
        Play(g,Strike,g.Boss);
        Check(g.Boss.Health==40 && g.Boss.Guard==3 && g.Boss.Attacking,"Blocked blow provokes");
        Next(g);
        Check(g.State==Phase.Overrun && g.Boss.Guard==0 && NoTemporaryCards(g),"Remove Qingye on lethal axe wound");

        g=LianPo();
        Check(g.UseKit(0) && g.Play(g.Hand.IndexOf(Retreat)) &&
            g.Play(g.Hand.IndexOf(Charge),g.Center) && !g.Center.Alive,"Break through center");
        Next(g);
        Check(g.Play(g.Hand.IndexOf(Strike),g.Boss) && g.Boss.Attacking &&
            g.Play(g.Hand.IndexOf(Guard)) && g.Play(g.Hand.IndexOf(Cavalry)),"Provoke then brace");
        Next(g);
        Check(g.State==Phase.Command && g.Health<20 && g.Deck.Count==1 &&
            g.Boss.Attacking && g.Boss.Morale==30 && g.Boss.Guard==0,"Axe triggers and draws next hand");
        if(!g.Hand.Contains(Qingye))
            Check(g.Grain==3 && g.UseKit(g.Bag.IndexOf(Kit.BrickForJade),0),"Draw remaining Qingye");
        Check(g.Hand.Contains(Qingye) && g.Grain==2,"Drawing Qingye reserves one grain");
        Check(g.Play(g.Hand.IndexOf(Qingye)) && g.Grain==1 && g.Discard.Contains(Qingye) && RunAction.TryRead(g.ReplayCode,out _,out _),
            "Play Qingye, release reservation, replay");
        g.Hand.Add(Qingye);
        g.Hand.Add(Qingye);
        Check(g.Grain==0 && !g.Play(g.Hand.Count-1),"Stack, clamp, reject overspending");
        g.DiscardAt(g.Hand.Count-1);
        Check(g.Grain==0,"One remaining card");
        g.DiscardAt(g.Hand.Count-1);
        Check(g.Grain==1,"Discard releases grain");

        g=LianPo();
        g.Center.Health=0;
        Play(g,Strike,g.Boss);
        g.ChangeFormationBonus(40);
        Play(g,Guard);
        Next(g);
        Check(g.Health==20 && !g.Hand.Contains(Qingye) && !g.Deck.Contains(Qingye) && g.Boss.Attacking,"Fully blocked axe");
        g.ChangeFormationBonus(-40);
        g.Riders.Add(new Rider { Life=90 });
        Next(g);
        Next(g);
        Check(g.Health==20 && !g.Hand.Contains(Qingye) && !g.Deck.Contains(Qingye) && g.Riders[0].Life<90,"Cavalry absorbs axe");
        g=LianPo();
        g.Center.Health=0;
        Play(g,Cavalry);
        Play(g,Guard);
        Next(g);
        Check(g.Boss.Attacking && g.Boss.Guard<5 && g.Boss.Health==40,"Opening cavalry provokes through guard");
    }

    static bool NoTemporaryCards(Battle g)
    {
        foreach(var pile in new[]{g.Hand,g.Deck,g.Discard,g.Exhausted})
            if(pile.Exists(card=>Battle.Cards[(int)card].Temporary)) return false;
        return true;
    }

    static void TemporaryCards()
    {
        var card=Battle.Cards[(int)Qingye];
        Check(card.Temporary && !card.Exhaust && !Battle.Cards[(int)Dust].Temporary,"Temporary differs from exhaust");
        var g=new Battle(15,PreviousSingle);
        g.Deck.Clear();
        Play(g,Qingye);
        g.Draw(1);
        Check(g.Hand.Contains(Qingye) && g.Discard.Count==0 && g.Grain==0,"Temporary cards can cycle within combat");

        g=LianPo();
        g.Center.Health=0;
        g.Boss.Health=1;
        g.Hand.Add(Qingye);
        g.Deck.Add(Qingye);
        g.Deck.Add(Qingye);
        g.Discard.Add(Qingye);
        g.Exhausted.Add(Dust);
        g.Exhausted.Add(Qingye);
        Check(g.Play(g.Hand.IndexOf(Strike),g.Boss) && g.State==Phase.Held && NoTemporaryCards(g),
            "Direct victory clears all copies from all zones");
        Check(g.Hand.Count==4 && g.Deck.Count==5 && g.Discard.Count==1 && g.Discard[0]==Strike &&
            g.Exhausted.Count==1 && g.Exhausted[0]==Dust,"Keep ordinary cards, including the finishing blow");

        g=LianPo();
        g.Center.Health=0;
        g.Boss.Health=1;
        g.Boss.Fortifying=false;
        g.Boss.Doubt=true;
        g.Riders.Add(new Rider { Life=5 });
        g.Hand.Add(Qingye);
        Next(g);
        Check(g.State==Phase.Held && g.LastRiderDamage==1 && NoTemporaryCards(g),"Opening cavalry victory cleanup");

        var run=FollowLeftPath(3,16,"SC33");
        Check(run.Decide(2) && run.Continue() && run.Enter(0),"Enter Lian Po fight");
        g=run.Fight;
        g.Hand.Add(Qingye);
        Next(g);
        Check(!NoTemporaryCards(g),"Round end keeps temporary cards");
        while(g.Round<=8 && g.State==Phase.Command) { Play(g,Guard); Next(g); }
        Check(g.State==Phase.Command && g.Boss.Alive && !NoTemporaryCards(g) && !run.Continue(),
            "Temporary cards stay through round eight");
        WinFight(g);
        Check(NoTemporaryCards(g),"Defeating Lian Po removes temporary cards");
        Check(run.Continue() && run.Council && run.Decide(2) && run.Continue(),"Proceed through council");
        while(run.Fight==null) {
            Check(run.Enter(0),"Follow the next route");
            if(run.Fight==null) Check(run.Continue(),"Pass noncombat room");
        }
        Check(NoTemporaryCards(run.Fight) && run.Fight.Grain==Battle.MaxGrain,"Next room starts clean");
    }

    static void QingyePlacement()
    {
        int fortSeed=-1;
        var seen=new bool[Battle.StarterDeck().Count-Battle.HandSize+1];
        // Q1X changes elite reward draws. The ninth distinct insertion slot occurs at seed 6273.
        for(int seed=0,samples=0;seed<8192 && samples<128;seed++) {
            var run=FollowLeftPath(seed,16,allowDefeat:true);
            // Survive the axe with the normal starting draw pile. A lethal hit clears temporary cards.
            if(run==null || !run.Changping || run.Health<20 || run.Owns(Treasure.SixTeachings)) continue;
            samples++;
            Check(run.Decide(2) && run.Continue() && run.Enter(0),"Enter Changping for insertion check");
            var g=run.Fight;
            g.Center.Health=0;
            Play(g,Strike,g.Boss);
            var before=g.Deck.ToArray();
            bool mirror=g.MirrorReady;
            Next(g);
            if(mirror && g.Health==20) {
                Check(!g.MirrorReady && Copies(g,Qingye)==0,"An immune axe hit never adds Qingye");
                continue;
            }
            fortSeed=seed;
            // Draw pops from the end. Reconstruct the pile immediately after insertion.
            var after=new System.Collections.Generic.List<Card>(g.Deck);
            for(int i=g.Hand.Count-1;i>=0;i--) after.Add(g.Hand[i]);
            int slot=after.IndexOf(Qingye);
            Check(slot>=0 && after.Count==before.Length+1,"Insert exactly one Qingye");
            seen[slot]=true;
            after.RemoveAt(slot);
            Check(string.Join(",",after)==string.Join(",",before),"Do not reshuffle existing cards");
        }
        Check(Array.TrueForAll(seen,found=>found),"Every slot including both ends is reachable");
        foreach(string version in new[]{"SC9",PreviousCampaign}) {
            var run=FollowLeftPath(version=="SC9"?15:fortSeed,16,version);
            Check(run.Decide(2) && run.Continue() && run.Enter(0),"Load fortification rules");
            var g=run.Fight;
            g.Center.Health=0;
            Play(g,Strike,g.Boss);
            if(version==PreviousCampaign) g.Deck.Clear();
            Next(g);
            Check(g.Hand[0]==Qingye,"SC9 keeps top placement and empty piles have only one slot");
        }
    }

    static void MysteryRooms()
    {
        int small=0, elite=0, events=0;
        for(int roll=0;roll<10;roll++) {
            switch(Campaign.MysteryOutcome(roll)) {
                case Room.Skirmish: small++; break;
                case Room.Elite: elite++; break;
                case Room.Mystery: events++; break;
            }
        }
        Check(small==3 && elite==3 && events==4,"Exact mystery weights");
        const string route="R0XP3XP33E0XP0XP03C0XR0X";
        Check(RunAction.TryRead("SC7-16-"+route+"C0X",out _,out _) &&
            !RunAction.TryRead("SC8-16-"+route+"C0X",out _,out _),"SC7 mystery bonus and SC8 mandatory fight");
        var legacy=FollowLeftPath(19,2,"SC7");
        Check(legacy.Changping && legacy.Current==Room.Mystery && legacy.Fight==null &&
            legacy.GuardBonus+legacy.AttackBonus==1,"Legacy mystery keeps its random bonus");
    }

    static Battle PackElite(int seed,string version="SC11")
    {
        var c=new Campaign(seed,version);
        Check(c.Enter(0),"Opening battle");
        var first=c.Fight;
        for(int i=0;i<3 && first.State==Phase.Command;i++) {
            if(first.Bandits) first.Play(first.Hand.IndexOf(Strike),first.FrontTarget);
            else {
                first.Play(first.Hand.IndexOf(Retreat));
                first.Play(first.Hand.IndexOf(Charge),first.FrontTarget);
            }
            first.EndRound();
        }
        Check(c.Continue() && c.Enter(0) && c.Current==Room.Elite && (version=="SC11"?c.Fight.WolfPack:c.Fight.Bandits),"Elite pack");
        return c.Fight;
    }

    static int WolfCount(Battle g)
    {
        int count=0;
        foreach(var e in g.Enemies) if(e.Alive && e!=g.Boss) {
            Check(e.IsWolf && e.Attacking && e.Power==1,"Every small wolf attacks");
            count++;
        }
        return count;
    }

    static void Wolves()
    {
        foreach(int seed in new[]{2,12}) {
            var run=FollowLeftPath(seed,1,"SC11");
            var g=run.Fight;
            int count=seed==2?3:2;
            Check(g.Leaderless && !g.Boss.Alive && g.Center.Alive && WolfCount(g)==count &&
                g.Incoming==count && !g.CanTarget(Strike,g.Boss),"Skirmish pack without a king");
            g.EndRound();
            Check(g.Health==20-count && WolfCount(g)==count && !g.SummonedSlot.HasValue,"No skirmish summon");
            g.ChangeMorale(10);
            for(int i=0;i<count;i++) {
                Check(g.State==Phase.Command && g.FrontTarget.Alive,"Surviving wolves keep fighting");
                Play(g,Strike,g.FrontTarget);
            }
            Check(g.State==Phase.Held && run.Reward==20,"Last wolf wins the skirmish");
            Check(!FollowLeftPath(seed,1,"SC10").Fight.WolfPack,"Old replays have no wolves");
        }
        foreach(int seed in new[]{14,34,66}) {
            var g=PackElite(seed);
            int count=seed==14?2:1;
            Check(g.Center.Alive && WolfCount(g)==count && g.Boss.Summoning &&
                !g.Boss.Attacking && g.Incoming==count && !g.CanTarget(Strike,g.Boss),"King starts protected");
            for(int i=0;i<count;i++) {
                Check(g.NextAttacker!=g.Boss,"Pack precedes king");
                g.ResolveContact();
            }
            Check(g.NextAttacker==g.Boss && g.Health==20-count,"Last to act");
            g.ResolveContact();
            Check(g.SummonedSlot.HasValue && g.Health==20-count && WolfCount(g)==count+1 &&
                g.Boss.Attacking && g.Incoming==count+3 && g.Round==2,"One summon, no immediate bite");
            g.EndRound();
            Check(!g.SummonedSlot.HasValue && g.Health==17-count*2 && WolfCount(g)==count+1 &&
                RunAction.TryRead(g.ReplayCode,out _,out _),"Second round attack and replay");
        }
        var pack=PackElite(66);
        var old=pack.Center;
        pack.ChangeMorale(20);
        Play(pack,Strike,old);
        Check(pack.CanTarget(Strike,pack.Boss) && pack.NextAttacker==pack.Boss,"Clear center before howl");
        pack.EndRound();
        Check(pack.SummonedSlot==Slot.Center && pack.Center!=old && pack.Center.Alive &&
            !pack.CanTarget(Strike,pack.Boss) && !pack.CanTarget(Strike,old),"New center restores protection");
        Play(pack,Strike,pack.Center);
        Play(pack,Strike,pack.Boss);
        Check(pack.State==Phase.Held,"Kill the king");
        pack=PackElite(14);
        Play(pack,Doubt,pack.Boss);
        pack.EndRound();
        Check(WolfCount(pack)==2 && pack.Boss.Summoning,"Doubt delays the howl");
        pack.EndRound();
        Check(WolfCount(pack)==3 && pack.Boss.Attacking,"Howl resumes once");
    }

    static Campaign TigerRoom(string version="SC17")
    {
        var run=FollowLeftPath(8,1,version);
        var first=run.Fight;
        for(int i=0;i<3;i++) {
            Check(first.Play(first.Hand.IndexOf(Strike),first.FrontTarget),"Clear bandit");
            first.EndRound();
        }
        Check(run.Continue() && run.Enter(0) && run.Current==Room.Elite,"Reach tiger room");
        return run;
    }

    static void Tigers()
    {
        var run=TigerRoom();
        var g=run.Fight;
        Check(g.Boss.IsTiger && g.Boss.MaxHealth==14 && g.Incoming==2 && g.NextAttacker==g.Boss &&
            g.CanTarget(Strike,g.Boss) && !TigerRoom("SC16").Fight.Boss.IsTiger,"Solo tiger, old roster preserved");
        foreach(var enemy in g.Enemies) Check(enemy.Alive==enemy.IsTiger,"No tiger escorts");
        g.EndRound();
        Check(Copies(g,Wound)==2 && g.Health==18 && g.Morale==-2 && g.Grain==3 &&
            g.Damage(2)==1 && g.Damage(9)==5 && g.Hand[1]==Wound && g.Hand[3]==Wound,"Two wounds on contact");
        string before=Snapshot(g);
        Check(!g.Play(1) && !g.Commit(3,g.Boss) && Snapshot(g)==before &&
            !RunAction.TryRead(g.ReplayCode+"P1X",out _,out _),"Wounds cannot be played");
        Check(g.UseKit(0,1) && g.Morale==-1 && Copies(g,Wound)==2 && g.Damage(9)==7 &&
            RunAction.TryRead(g.ReplayCode,out _,out _),"Discarding a wound releases morale");
        g.DiscardAt(g.Hand.IndexOf(Wound));
        Check(g.Morale==0 && g.Damage(9)==9,"Wounds outside hand do not apply");
        g.EndRound();
        Check(Copies(g,Wound)==4 && g.Health==16,"Repeat injuries add two more copies");

        g=TigerRoom().Fight;
        Play(g,Guard);
        Play(g,Cavalry);
        g.EndRound();
        Check(g.Health==20 && Copies(g,Wound)==0,"Full protection prevents wound cards");
        Play(g,Guard);
        g.EndRound();
        Check(g.Health==19 && Copies(g,Wound)==2,"Partial damage inflicts both wounds");
        g.Boss.Morale=-2;
        Check(g.Boss.AttackDamage==1 && g.Incoming==1 && g.Boss.Intent=="扑咬 1","Enemy preview uses percentage");
        g.EndRound();
        Check(g.Health==18 && Copies(g,Wound)==4,"Enemy reduced hit matches preview");
        g.Boss.Morale=-5;
        g.EndRound();
        Check(g.Health==18 && Copies(g,Wound)==4,"Zero damage cannot inflict wounds");

        var positions=new System.Collections.Generic.HashSet<int>();
        for(int seed=0;seed<1500;seed++) {
            g=new Battle(seed,PreviousCampaign,new RunRandom(seed),new System.Text.StringBuilder(),Room.Elite,1);
            Check(!new Battle(seed,PreviousCampaign,new RunRandom(seed),new System.Text.StringBuilder(),
                Room.Skirmish,1).Boss.IsTiger,"Elite only");
            if(!g.Boss.IsTiger) continue;
            string original=string.Join(",",g.Deck);
            g.EndRound();
            var pile=new System.Collections.Generic.List<Card>(g.Deck);
            for(int i=g.Hand.Count-1;i>=0;i--) pile.Add(g.Hand[i]);
            positions.Add(pile.IndexOf(Wound)*10+pile.LastIndexOf(Wound));
            Check(pile.RemoveAll(c=>c==Wound)==2 && string.Join(",",pile)==original,
                "Random insertion preserves existing order");
        }
        Check(positions.Count==45,"All pairs of positions in a ten-card pile");
        run=TigerRoom();
        run.Fight.EndRound();
        WinFight(run.Fight,true);
        Check(NoTemporaryCards(run.Fight) && run.Deck.Count==10 && run.Reward==50 &&
            run.Continue() && RunAction.TryRead(run.ReplayCode,out _,out _),"Temporary cleanup and elite reward");
        g=TigerRoom().Fight;
        g.ChangeFormationBonus(-2);
        while(g.State==Phase.Command) g.EndRound();
        Check(g.State==Phase.Overrun && NoTemporaryCards(g),"Lethal tiger swipe cleans up all wounds");
    }

    static void DamageStatuses()
    {
        var g=new Battle(1,PreviousSingle);
        Check(!g.CanTarget(Weaken,null) && !g.CanTarget(Expose,new Battle(1,PreviousSingle).Center) &&
            g.CanTarget(Weaken,g.Boss) && g.CanTarget(Expose,g.Boss),"Single enemy tactics bypass protection");
        Play(g,Weaken,g.Boss);
        Play(g,Expose,g.Center);
        Check(g.Grain==1 && g.Discard.Contains(Weaken) && g.Discard.Contains(Expose) &&
            g.Boss.Damage==1 && g.Center.Damage==1 && g.Damage(3,g.Center)==4 &&
            g.Damage(3,g.Boss)==3,"Each target has its own two-round status");
        Play(g,Expose,g.Center);
        Check(g.Center.Status.ExposedRounds==4 && g.Damage(2,g.Center)==3,"Extend, never multiply twice");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Boss.Status.WeakenedRounds==2 && g.Center.Status.ExposedRounds==4,
            "Extra turns preserve durations");
        int incoming=g.Incoming;
        g.EndRound();
        Check(g.Health==20-incoming && g.Boss.Status.WeakenedRounds==1 && g.Center.Status.ExposedRounds==3,
            "Forecast matches actual hits and round ticks once");
        g.EndRound();
        Check(g.Boss.Status.WeakenedRounds==0 && g.Boss.Damage==g.Boss.Power &&
            g.Center.Status.ExposedRounds==2,"Independent expiration");

        g=new Battle(42,PreviousSingle);
        g.Status.Weaken(1);
        g.Center.Status.Expose(2);
        Check(g.Damage(3,g.Center)==2 && g.Damage(1,g.Center)==0 && g.Damage(4,g.Center)==3,
            "Combine ratios before rounding down");
        g.ChangeMorale(1);
        Play(g,Fury);
        g.Center.Guard=2;
        Check(g.PreviewAttack(Strike,g.Center)==4 && g.FuryStacks==1,"Morale then fury then modifiers");
        Play(g,Strike,g.Center);
        Check(g.Center.Health==4 && g.Center.Guard==0 && g.FuryStacks==0,"Apply guard last");

        g=PackElite(1,"SC17");
        g.Status.Expose(1);
        g.Center.Status.Weaken(1);
        Check(g.Center.PredictedHit==2 && g.Incoming==4,"Rally before weakness and vulnerability per blade");
        Play(g,Guard);
        Play(g,Cavalry);
        g.EndRound();
        Check(g.Health==18 && g.Riders.Count==0 && g.Incoming==10 && g.Status.ExposedRounds==0,
            "Apply taken multiplier once before guard, cavalry and overflow");

        g=new Battle(2,PreviousSingle);
        g.Riders.Add(new Rider { Life=3, Elite=true });
        Play(g,Retreat);
        Play(g,Expose);
        Play(g,Fury);
        Check(g.PreviewAttack(Elite,g.Center)==9 && g.PreviewAttack(MassCharge,g.Center)==12 &&
            g.FuryStacks==1,"Cavalry previews spend fury only once");
        foreach(var enemy in g.Enemies) enemy.Doubt=true;
        g.EndRound();
        Check(!g.Center.Alive && g.LastRiderDamage==6 && g.FuryStacks==0,"Opening cavalry hits exposed target");

        var shop=FollowLeftPath(19,3,"SC33");
        Check(shop.Stock[8].Tactic==Weaken && shop.Stock[10].Tactic==Expose && shop.Buy(8) && shop.Buy(10) &&
            shop.Deck[10]==Weaken && shop.Deck[11]==Expose && RunAction.TryRead(shop.ReplayCode,out _,out _),
            "Both debuffs purchasable in the same shop");
        var old=FollowLeftPath(180,3,"SC26");
        foreach(var offer in old.Stock)
            Check(offer.Tactic!=Weaken && offer.Tactic!=Expose,"SC26 shop pool");
        var rewards=FollowLeftPath(36,1,"SC26");
        WinFight(rewards.Fight,true);
        Check(!rewards.Fight.LegacyMorale && string.Join(",",rewards.CardRewards)==
            string.Join(",",PriorRewards(36)),"SC26 keeps flat morale and the SC25 reward pool");
        const string hand="SC27-2677-R0XP3XP30C2XR0XP3XP30E0XP0XP12C2XR0XE0X";
        Check(RunAction.TryRead(hand+"P10P10P20",out _,out _) &&
            !RunAction.TryRead(hand+"P1X",out _,out _),"Replay both rewarded tactics and an attack, reject missing target");
    }

    static System.Collections.Generic.IReadOnlyList<Card> PriorRewards(int seed)
    {
        var run=FollowLeftPath(seed,1,"SC25");
        WinFight(run.Fight,true);
        return run.CardRewards;
    }

    static void NegativeMorale()
    {
        var g=new Battle(123,PreviousSingle);
        for(int i=0;i<=7;i++) {
            Check(g.Morale==-i && g.Damage(9)==9-i && g.Damage(2)==Math.Max(0,2-i),
                "Subtract one per wound, even below -5");
            if(i<7) g.Hand.Add(Wound);
        }
        g.ChangeMorale(9);
        Check(g.Morale==2 && g.Damage(9)==11,"Positive morale still adds damage");
        foreach(string rules in new[]{"SC25","SC22S"}) {
            var old=new Battle(1,rules);
            old.ChangeMorale(-2);
            old.Boss.Morale=-2;
            Check(old.Damage(9)==5 && old.Damage(2)==1 && old.Boss.AttackDamage==1 &&
                RunAction.TryRead(old.ReplayCode,out _,out _),"Old replays retain integer fifths");
        }
        g=new Battle(4,PreviousSingle);
        g.ChangeFormationBonus(-2);
        Play(g,Guard);
        Check(g.Guard==0,"Formation cannot cause negative guard");
        g.ChangeFormationBonus(5);
        Play(g,Guard);
        Check(g.Guard==4,"Positive and negative formation cancel point for point");
        g.ChangeFormationBonus(-4);
        Play(g,Guard);
        Check(g.Guard==4 && g.GuardValue==0,"Zero gain preserves existing guard");
        g=new Battle(1,PreviousSingle);
        foreach(var enemy in g.Enemies) enemy.Morale=-2;
        Check(g.Boss.Power==2 && g.Boss.AttackDamage==0 && g.Incoming==0,"Enemy forecast subtracts two");
        g.EndRound();
        Check(g.Health==20,"Enemy contact matches zero forecast");
        g=new Battle(90,PreviousSingle);
        g.Hand.Add(Wound);
        g.Hand.Add(Wound);
        Play(g,Dust);
        g.Center.Guard=3;
        Play(g,Charge,g.Center);
        Check(g.Center.Health==2,"Charge multiplier precedes morale and guard");
        g=new Battle(44,PreviousSingle);
        g.ChangeMorale(-2);
        Play(g,Fury);
        Play(g,Strike,g.Center);
        Check(g.FuryStacks==1 && g.Damage(9)==14,"Morale before fury and zero damage preserves fury");
        g=new Battle(91,PreviousSingle);
        Play(g,Cavalry);
        Play(g,Tiger);
        Play(g,Retreat);
        g.Hand.Add(Wound);
        Play(g,Elite,g.Center);
        Check(g.LastRiderDamage==2 && g.Center.Health==4,"Reduce each elite cavalry hit separately");
        var bandits=FollowLeftPath(21,1,"SC17").Fight;
        foreach(var enemy in bandits.Enemies) enemy.Morale=-1;
        Check(bandits.Incoming==0,"Each one-damage saber floors to zero");
        bandits.EndRound();
        Check(bandits.Health==20,"Zero-damage blades cannot wound");
    }

    static Campaign BearRoom(string version="SC17")
    {
        var run=FollowLeftPath(71,1,version);
        var g=run.Fight;
        Check(g.Play(3) && g.Play(3,g.Boss),"Bear route, charge scout");
        g.EndRound();
        Check(g.Play(0) && g.Play(1,g.Boss) && run.Continue() && run.Enter(0) &&
            run.Current==Room.Elite,"Enter second room");
        return run;
    }

    static void Bears()
    {
        var run=BearRoom();
        var g=run.Fight;
        Check(g.Boss.IsBear && g.Boss.Attacking && g.Boss.Health==16 && g.Incoming==2 &&
            g.NextAttacker==g.Boss && g.CanTarget(Strike,g.Boss),"One bear, immediately targetable");
        foreach(var enemy in g.Enemies) Check(enemy.Alive==enemy.IsBear,"No escort");
        Check(!BearRoom("SC15").Fight.Boss.IsBear,"Legacy roster");
        g.EndRound();
        Check(g.Round==2 && g.State==Phase.Command && g.Health==18 && g.Stunned && g.Hand.Count==5 &&
            g.Grain==3 && !run.Continue(),"Draw a playable kit turn, no automatic pass");
        string before=Snapshot(g);
        for(int i=0;i<g.Hand.Count;i++) {
            bool targeted=Battle.NeedsTarget(g.Hand[i],g.RulesVersion);
            Check(g.Blocked(i)==Battle.StunNotice && !g.Commit(i,targeted?g.Boss:null) &&
                !RunAction.TryRead(g.ReplayCode+"P"+i+(targeted?"3":"X"),out _,out _),"Reject stunned card in play and replay");
        }
        Check(Snapshot(g)==before && g.UseKit(0,0) && g.Hand.Count==7 && g.Stunned &&
            g.UseKit(0) && g.Grain==4 && g.Round==2,"Discard kit and rations still usable");
        foreach(Card c in g.Hand) Check(g.Blocked(g.Hand.IndexOf(c))==Battle.StunNotice,"Kit cannot clear stun");
        g.EndRound();
        Check(!g.Stunned && g.Health==16 && g.Round==3 && g.Blocked(0)==null &&
            RunAction.TryRead(g.ReplayCode,out _,out _),"Second swipe damages without extending stun");
        g.EndRound();
        Check(g.Stunned && g.Round==4 && g.Health==14 && g.UseKit(0) && g.Health==17 && g.Stunned,
            "Stun can recur after a free turn, medicine works");
        g.EndRound();
        Check(!g.Stunned && g.Play(g.Hand.IndexOf(Strike),g.Boss),"Cards resume on recovery");
        g=BearRoom().Fight;
        Play(g,Guard);
        Play(g,Cavalry);
        g.EndRound();
        Check(!g.Stunned && g.Riders.Count==0 && g.Health==20,"Combined protection prevents stun");
        Play(g,Guard);
        g.EndRound();
        Check(g.Stunned && g.Health==19,"One wound is sufficient");
        g=BearRoom().Fight;
        Play(g,Doubt,g.Boss);
        g.EndRound();
        Check(!g.Stunned && g.Health==20 && g.Boss.Attacking,"Doubt cancels the swipe");
        Play(g,Thunder);
        g.EndRound();
        Check(!g.Stunned && g.Health==20 && g.IsExtraTurn,"No stun during bonus turn");
        // Keep the round-six saddle from blocking later hits in this sequence.
        g.ChangeFormationBonus(-2);
        for(int i=0;i<10;i++) {
            g.EndRound();
            Check(g.Health==18-2*i && g.Stunned==(i%2==0),"Alternating stun without a chain");
        }
        Check(g.State==Phase.Overrun && !g.Stunned,"Lethal attack ends the fight");
        run=BearRoom();
        WinFight(run.Fight,true);
        Check(run.Reward==50 && run.Continue() && run.GuardBonus==1 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Bear grants elite reward exactly once");
        for(int i=0;i<100;i++)
            Check(!FollowLeftPath(i,1).Fight.Boss.IsBear,"Never use a giant bear in a skirmish");
    }

    static void Marauders()
    {
        foreach(var vacancy in new[]{Slot.Left,Slot.Center,Slot.Right}) {
            var run=FollowLeftPath(2,1,"SC17");
            var g=run.Fight;
            Check(g.Marauders && g.Leaderless && g.FullRanks && g.Incoming==3 && !g.Boss.Alive,"Three raiders");
            var victim=g.Enemies[(int)vacancy];
            Check(g.Play(0,victim) && !victim.Alive,"Opening kill");
            foreach(var e in g.Enemies) if(e.Alive)
                Check(e.IsMarauder && e.Summoning && !e.Attacking && e.Intent=="召唤流寇","Both anticipate a call");
            var caller=g.NextAttacker;
            Check(caller.Slot==(vacancy==Slot.Left ? Slot.Center : Slot.Left),"First survivor calls");
            g.ResolveContact();
            var recruit=g.Enemies[(int)vacancy];
            Check(g.SummonedSlot==vacancy && recruit!=victim && recruit.JustSummoned && recruit.Health==2 &&
                !recruit.Attacking && !recruit.Summoning && !recruit.Buffing && g.Health==20,"Recruit waits");
            Check(!caller.Attacking && !caller.Summoning && g.NextAttacker.Attacking &&
                g.NextAttacker.Slot==(vacancy==Slot.Right ? Slot.Center : Slot.Right),"Remaining original attacks");
            g.ResolveContact();
            Check(!g.BetweenAttacks && g.Round==2 && g.Health==19 && g.FullRanks && recruit.Attacking &&
                g.Incoming==3 && g.Report.Contains("召来") && !g.CanTarget(Strike,victim),"One hit and no duplicate");
            var fast=FollowLeftPath(2,1,"SC17").Fight;
            fast.Play(0,fast.Enemies[(int)vacancy]);
            fast.EndRound();
            Check(Snapshot(g)==Snapshot(fast) && RunAction.TryRead(run.ReplayCode,out _,out _),"Same replay");
            g.EndRound();
            Check(g.Health==16 && !g.SummonedSlot.HasValue,"All three attack next round");
        }
        var campaign=FollowLeftPath(2,1,"SC17");
        var group=campaign.Fight;
        Play(group,Strike,group.Center);
        Play(group,Strike,group.Enemies[(int)Slot.Right]);
        Play(group,Thunder);
        group.EndRound();
        Check(!group.Center.Alive && !group.SummonedSlot.HasValue,"Extra turn skips summon");
        group.EndRound();
        Check(group.Center.Alive && !group.FullRanks && group.Health==20 && group.Center.Summoning,
            "No chain when one remains");
        group.EndRound();
        Check(group.FullRanks && group.Health==19,"The second original changes intent after a refill");
        Play(group,Strike,group.Center);
        Play(group,Doubt,group.Enemies[(int)Slot.Left]);
        group.EndRound();
        Check(group.FullRanks && group.Health==19,"Doubt leaves only one caller");
        while(group.State==Phase.Command) Play(group,Strike,group.FrontTarget);
        Check(campaign.Reward==20 && group.State==Phase.Held && !group.EnemyActs,"No revival after victory");
        for(int i=0;i<100;i++) {
            var elite=new Battle(i,PreviousCampaign,new RunRandom(i),new System.Text.StringBuilder(),Room.Elite,1);
            Check(!elite.Marauders && !FollowLeftPath(i,1,"SC14").Fight.Marauders,"Small encounters only, legacy rosters");
        }

        var riders=FollowLeftPath(2,1,"SC17").Fight;
        Play(riders,Retreat);
        Play(riders,Cavalry);
        Play(riders,Tiger);
        Play(riders,Elite,riders.Center);
        Check(riders.Center.Health==2 && riders.LastRiderDamage==0,"New cavalry cannot attack immediately");
        Play(riders,MassCharge,riders.Center);
        Check(!riders.Center.Alive && riders.LastRiderDamage==0,"Leader can charge without recruits");
        Play(riders,Retreat);
        riders.EndRound();
        Check(riders.Riders[0].Life==2 && !riders.Riders[0].JustSummoned && riders.LastRiderDamage==2 &&
            !riders.Center.Alive,"Can absorb a hit, then attack at the next opening");
    }

    static void Bandits()
    {
        foreach(int seed in new[]{8,21}) {
            var run=FollowLeftPath(seed,1,"SC17");
            var g=run.Fight;
            int count=seed==8?3:2;
            Check(g.Bandits && g.Leaderless && !g.Boss.Alive && g.Incoming==2*count,"Bandit skirmish");
            foreach(var unit in g.Enemies) if(unit.Alive)
                Check(unit.IsBandit && unit.Attacking && unit.Strikes==2,"Every bandit uses two blades");
            var first=g.NextAttacker;
            Play(g,Guard);
            Play(g,Cavalry);
            g.ResolveContact();
            Check(g.Guard==0 && g.Riders.Count==1 && g.NextAttacker==first && g.BetweenAttacks,"First blade blocked");
            Check(!g.Play(0,g.Center) && !g.UseKit(0,0),"Cannot act between blades");
            g.ResolveContact();
            Check(g.Riders.Count==0 && g.Health==20 && g.NextAttacker!=first,"Second blade hits cavalry");
            while(g.BetweenAttacks) g.ResolveContact();
            Check(g.Health==22-2*count && g.Round==2,"Remaining double hits");
            for(int k=0;k<count;k++) Play(g,Strike,g.FrontTarget);
            Check(g.State==Phase.Held && run.Reward==20,"All bandits cleared");
        }
        foreach(int seed in new[]{1,14,3}) {
            var g=PackElite(seed,"SC17");
            int followers=seed==14?2:1;
            Check(g.Boss.Inspiring && g.Boss.Buffing && !g.Boss.Attacking && g.NextAttacker==g.Boss &&
                g.Incoming==followers*6 && g.Center.PredictedHit==3,"Forecast rally before both blades");
            var code=g.ReplayCode;
            g.ResolveContact();
            Check(g.Health==20 && g.Boss.Morale==2 && g.Center.Morale==2 && g.Center.HitDamage==3 &&
                g.Incoming==6*followers && g.NextAttacker!=g.Boss,"Rally once before attacks");
            for(int i=1;i<=followers*2;i++) {
                g.ResolveContact();
                Check(g.Health==20-3*i,"Separate boosted cuts");
            }
            var fast=PackElite(seed,"SC17");
            fast.EndRound();
            Check(Snapshot(g)==Snapshot(fast) && g.ReplayCode==code+"E0X" && RunAction.TryRead(g.ReplayCode,out _,out _),
                "One end-turn for rally and every blade");
            Check(g.Center.PredictedHit==5 && g.Incoming==followers*10,"Rally stacks on subsequent rounds");
            if(followers==2) {
                Play(g,Strike,g.Center);
                Check(g.Boss.Inspiring && g.CanTarget(Strike,g.Boss),"Flank still enables rally");
            }
            Play(g,Strike,BanditTarget(g));
            Check(!g.Boss.Inspiring && g.Boss.Attacking && g.NextAttacker==g.Boss && g.Incoming==6,"Chief keeps earlier morale");
            g.EndRound();
            Check(g.Health==14-followers*6 && g.Boss.Morale==2,"Chief attacks twice without rallying");
        }
        var pack=PackElite(14,"SC17");
        Play(pack,Doubt,pack.Boss);
        Check(pack.Incoming==4,"Doubt removes predicted rally");
        pack.EndRound();
        Check(pack.Health==16 && pack.Center.Morale==0 && pack.Boss.Buffing,"Doubt skips rally");
        Play(pack,Thunder);
        pack.EndRound();
        Check(pack.Round==2 && pack.Center.Morale==0,"No buffs during extra turns");
        pack.EndRound();
        pack.ResolveContact();
        Check(pack.Center.Morale==4 && pack.Health==4,"Second rally stacks");
        pack.ResolveContact();
        Check(pack.State==Phase.Overrun && !pack.BetweenAttacks && pack.NextAttacker==null,"Stop on lethal first blade");
    }

    static int Copies(Battle g,Card card)
    {
        int count=0;
        foreach(var pile in new[]{g.Deck,g.Discard,g.Hand,g.Exhausted})
            foreach(var c in pile) if(c==card) count++;
        return count;
    }

    static void Thieves()
    {
        var run=FollowLeftPath(72,1,"SC17");
        var g=run.Fight;
        Check(g.ThiefEncounter && g.Center.IsBarricade && !g.Center.Attacking && g.NextAttacker==g.Boss &&
            !g.CanTarget(Strike,g.Boss) && !g.Play(0,g.Boss),"Barricade protects the thief");
        Play(g,Guard);
        g.EndRound();
        Play(g,Cavalry);
        g.EndRound();
        Check(g.Health==20 && !g.StolenCard.HasValue && g.Boss.Attacking,"Guard and riders prevent theft");
        g.Deck.Clear();
        g.Discard.Clear();
        g.EndRound();
        Check(g.Health==19 && !g.StolenCard.HasValue && g.Boss.Attacking,"No theft from hand");
        g.Discard.Add(Tiger);
        g.EndRound();
        Check(g.StolenCard==Tiger && Copies(g,Tiger)==0 && g.Boss.EscapeRounds==3,"Steal only discard before cleanup");
        Play(g,Thunder);
        g.EndRound();
        Check(g.Boss.EscapeRounds==3 && !g.EnemyActs && g.Incoming==0,"Extra turn does not tick escape");

        var seen=new bool[5];
        for(int seed=0;seed<200;seed++) {
            var fight=FollowLeftPath(seed,1,"SC17").Fight;
            if(!fight.ThiefEncounter) continue;
            fight.Deck.Clear();
            fight.Deck.AddRange(new[]{Strike,Guard});
            fight.Discard.AddRange(new[]{Cavalry,Retreat,Charge});
            fight.Hand.Clear();
            fight.Hand.Add(Draw);
            fight.Exhausted.Add(Dust);
            fight.EndRound();
            var taken=fight.StolenCard.Value;
            seen[(int)taken]=true;
            for(int i=0;i<3;i++) {
                Check(Copies(fight,taken)==0 && Copies(fight,Draw)==1 && Copies(fight,Dust)==1 &&
                    fight.Boss.EscapeRounds==3-i && fight.NextAttacker==null,"Stolen card stays out of reshuffles");
                fight.EndRound();
            }
        }
        Check(Array.TrueForAll(seen,x=>x),"All positions in both piles reachable");

        run=FollowLeftPath(72,1,"SC17");
        g=run.Fight;
        g.EndRound();
        Check(g.StolenCard==Guard && Copies(g,Guard)==1 && run.Deck.Count==10,"Withhold exactly one copy");
        for(int i=3;i>0;i--) {
            Check(!run.Continue() && g.Boss.EscapeRounds==i && !g.EnemyActs && g.State==Phase.Command &&
                !RunAction.TryRead(run.ReplayCode+"C0X",out _,out _),"Three full rounds to recover");
            g.EndRound();
        }
        g.EndRound();
        Check(g.State==Phase.Escaped && !g.Boss.Alive && g.Health==19 && run.Reward==0 && run.Deck.Count==9 &&
            run.Continue() && run.Enter(0) && Copies(run.Fight,Guard)==1 && run.Fight.Hand.Count==5 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Getaway removes one copy once, even across rooms");

        run=FollowLeftPath(72,1,"SC17");
        g=run.Fight;
        g.EndRound();
        for(int i=0;i<2;i++) {
            Check(g.Play(g.Hand.IndexOf(Retreat)) && g.Play(g.Hand.IndexOf(Strike),g.Center),"Break roadblock");
            g.EndRound();
        }
        Check(!g.Center.Alive && g.Boss.EscapeRounds==1 && g.Play(g.Hand.IndexOf(Charge),g.Boss) &&
            g.State==Phase.Held && run.Reward==20 && Copies(g,Guard)==1 && run.Continue() && run.Enter(0) &&
            Copies(run.Fight,Guard)==2 && RunAction.TryRead(run.ReplayCode,out _,out _),"Recover on last turn");
        Check(!FollowLeftPath(1,1,"SC13").Fight.ThiefEncounter,"No thief in old replays");
    }

    static void BuffPriority()
    {
        var run=FollowLeftPath(3,16,"SC46");
        Check(run.Decide(2) && run.Continue() && run.Enter(0),"New Changping battle");
        var g=run.Fight;
        Check(g.Boss.Fortifying && g.NextAttacker==g.Boss,"Fortify before attacking");
        int hp=g.Health;
        g.ResolveContact();
        Check(g.Health==hp && g.Center.Guard==5 && g.NextAttacker!=g.Boss,"Protection active before first attack");
        g.EndRound();
        Check(g.Center.Guard==5 && RunAction.TryRead(run.ReplayCode,out _,out _),"No duplicate fortification");
        // Exercise multiple simultaneous support actions, including non-commanders.
        g=FollowLeftPath(8,1,"SC17").Fight;
        foreach(var e in g.Enemies) if(e.Alive) e.Fortifying=true;
        foreach(var slot in new[]{Slot.Left,Slot.Center,Slot.Right}) {
            Check(g.NextAttacker.Slot==slot && g.NextAttacker.Buffing,"Left-to-right support actions");
            g.ResolveContact();
        }
        Check(g.Round==2 && g.Health==20 && g.Center.Guard==15,"Buff users do not also attack");
        g=PackElite(14,"SC17");
        g.Center.Fortifying=true;
        Check(g.NextAttacker==g.Boss,"Chief buffs before supporting ranks");
        g.ResolveContact();
        Check(g.NextAttacker==g.Center,"Remaining support before any attack");
        g.ResolveContact();
        Check(g.NextAttacker.Attacking && g.Health==20 && g.Boss.Guard==5,"Attack phase follows buffs");
    }

    static Battle RebelRoom(Rebel role,string version="SC82")
    {
        foreach(string line in System.IO.File.ReadAllLines("Tests/Rebels.txt")) {
            string[] entry=line.Split(' ');
            if(entry[0]!=role.ToString()) continue;
            entry[1]=entry[1].Replace("SC82-",version+"-");
            Check(RunAction.TryRead(entry[1],out _,out _,out _,out _,out var run) &&
                run.ReplayCode==entry[1] && run.Fight.RebelLeader==role && run.Fight.Special==Army.None,
                "Replay real campaign to "+role);
            return run.Fight;
        }
        throw new Exception("Missing rebel fixture "+role);
    }

    static void RebelChecks()
    {
        Check(Campaign.HasRebels("SC82") && !Campaign.HasRebels("SC81"),"Replay boundary");
        for(int roll=0;roll<100;roll++) {
            Check(SkirmishPools.PickRebel(1,7,4,true,-1,roll)==Rebel.None &&
                  SkirmishPools.PickRebel(1,9,2,true,-1,roll)==Rebel.None &&
                  SkirmishPools.PickRebel(1,12,4,false,-1,roll)==Rebel.None &&
                  SkirmishPools.PickRebel(3,12,4,true,6,roll)==Rebel.None,"Early, elite and repeat protection");
            Check(SkirmishPools.PickRebel(1,8,3,true,-1,roll)==(roll<5?Rebel.Drummer:Rebel.None) &&
                  SkirmishPools.PickRebel(2,7,0,false,-1,roll)==(roll<5?Rebel.Brute:Rebel.None) &&
                  SkirmishPools.PickRebel(2,8,0,false,-1,roll)==(roll>=5?Rebel.None:roll<3?Rebel.Brute:Rebel.Shield) &&
                  SkirmishPools.PickRebel(3,1,1,true,-1,roll)==(roll>=5?Rebel.None:roll<2?Rebel.Drummer:Rebel.Breaker),"Common pool weights");
        }
        var g=RebelRoom(Rebel.Drummer);
        var blade=g.Enemies[1];
        Check(g.Center.Health==40 && blade.Health==30 && g.Incoming==20,"Drummer plus blade");
        Next(g);
        Check(g.Center.DrumReady && g.Incoming==10 && g.NextAttacker==blade,"Drum after advertised blade");
        g.ResolveContact();
        Check(g.Center.Morale==0 && g.NextAttacker==g.Center && g.Health==70,"No early buff");
        g.ResolveContact();
        Check(g.Round==3 && g.Incoming==40 && g.Center.Morale==1 && blade.Morale==1,"Buff only once");
        g=RebelRoom(Rebel.Drummer);
        Next(g);
        g.Center.Doubt=true;
        Next(g);
        Check(g.Center.DrumReady && g.Center.Morale==0,"Doubt delays drum");
        blade=g.Enemies[1];
        blade.Health=0;
        Check(g.Center.Intent=="鼓舞落空" && g.Incoming==0,"No surprise swing");
        Next(g);
        Check(g.Center.Damage==10 && g.Center.Morale==0,"Alone, no rally");
        g=RebelRoom(Rebel.Breaker);
        Check(g.Center.Health==50 && g.Center.Damage==20 && !g.Center.Piercing,"Breaker");
        Next(g);
        Play(g,ShieldGuard);
        Play(g,ShieldGuard);
        Check(g.Center.Piercing && g.Center.Damage==30 && g.Blockable(g.Center)==20,"Pierce included in damage");
        int hp=g.Health;
        Next(g);
        Check(g.Health==hp-10 && !g.Center.Piercing,"10 leaks through");
        RebelEliteChecks("SC82",120,120,20,30,0);
        RebelEliteChecks("SC83",200,180,30,50,30);
        Console.WriteLine("PASS SC82/83 rebel formations, attacks, heavy interruption, opening guard and replay compatibility");
    }

    static void RebelEliteChecks(string version,int bruteHp,int shieldHp,int first,int second,int opening)
    {
        var g=RebelRoom(Rebel.Brute,version);
        Check(g.Boss.Health==bruteHp && g.Incoming==first && g.Boss.Forecast==0 &&
              g.RebelRule.Contains("攻击 "+first+"、蓄力"),"Brute opening and guide "+version);
        Next(g);
        Check(g.Boss.WindingUp && g.Incoming==0,"Wind up");
        Play(g,ShieldStrike,g.Boss);
        Next(g);
        Check(g.Boss.HeavySwing && g.Incoming==80 && g.Boss.BreakRemaining==30,"No preloading interruption");
        g.Boss.Health-=29;
        g.Boss.Doubt=true;
        Next(g);
        Check(g.Boss.HeavySwing && g.Boss.BreakRemaining==1,"Doubt retains progress");
        // The campaign hand may contain morale penalties. Isolate the 1 HP boundary.
        g.ChangeMorale(-g.Morale);
        g.Boss.Guard=10;
        Play(g,ShieldStrike,g.Boss);
        Check(g.Boss.HeavySwing,"Armor is not lost HP");
        g.ChangeMorale(-g.Morale);
        g.Boss.Guard=9;
        Play(g,ShieldStrike,g.Boss);
        Check(!g.Boss.HeavySwing && g.Incoming==20,"Interrupt at 30");
        Next(g);
        Check(g.Boss.Intent=="喘息" && g.Incoming==0,"Rest after interrupt");
        Next(g);
        Check(g.Incoming==first,"Next cycle");
        g=RebelRoom(Rebel.Brute,version);
        Next(g); Next(g);
        // The SC83 opening pushes this fixture to half life on the heavy hit.
        // Isolate thorns from the extra 100 damage of the Raven Whistle.
        g.Treasures.Remove(Treasure.RavenWhistle);
        // Enough thorns to reach the threshold only after the heavy blow lands.
        Play(g,ShieldSpikes); Play(g,ShieldSpikes); Play(g,ShieldSpikes);
        int expected=g.Health-Math.Max(0,80-g.Guard);
        Next(g);
        Check(g.Health==expected && g.Boss.Health==bruteHp-30 && g.Boss.Intent=="喘息","No retrospective heavy cancel");
        g=RebelRoom(Rebel.Shield,version);
        Check(g.Boss.Health==shieldHp && g.Boss.Guard==opening && g.Incoming==first &&
              g.RebelRule.Contains("攻击 "+second+"、架盾") && g.RebelRule.Contains("开局防御")== (opening>0),"Shield opening and guide");
        if(opening>0) {
            g.ChangeMorale(-g.Morale);
            Play(g,ShieldStrike,g.Boss);
            Check(g.Boss.Health==shieldHp && g.Boss.Guard==opening-10,"Opening armor absorbs hit");
            Play(g,Thunder);
            Next(g);
            Check(g.Boss.Guard==opening-10 && g.IsExtraTurn && g.Incoming==first,"Opening guard does not refill");
        }
        Next(g);
        Check(g.Boss.Bracing && g.Boss.Guard==0 && g.Incoming==0 && g.Boss.Forecast==second,"Window before brace");
        Next(g);
        Check(g.Boss.Guard==30 && g.Boss.Damage==second,"Guard active");
        Play(g,Thunder);
        Next(g);
        Check(g.IsExtraTurn && g.Boss.Guard==30 && g.Round==3,"Bonus turn preserves shield");
        Next(g);
        Check(g.Boss.Guard==0 && g.Boss.Bracing,"Guard expires");
        Next(g);
        Check(g.Boss.Guard==30 && g.Incoming==first,"Shield cycle repeats");
        if(opening>0) {
            g=RebelRoom(Rebel.Shield,version);
            g.Boss.Doubt=true;
            Next(g);
            Check(g.Boss.Guard==0 && g.Incoming==first,"Doubt delays attack, not armor expiry");
        }
    }

    static void SkirmishBalance()
    {
        foreach(string version in new[]{"SC79","SC80","SC81"}) {
            bool modern=version!="SC79";
            var c=new Campaign(8,version,0,StarterSet.Shield);
            if(c.Council) Check(c.Decide(2) && c.Continue(),"council");
            Check(c.Enter(0) && c.Fight.Center.SpreadingRumor,"seed 8 rumor");
            var g=c.Fight;
            Check(g.Play(g.Hand.IndexOf(ShieldStrike),g.Center),"starter attack");
            int forecast=g.Center.Forecast;
            g.EndRound();
            Check(g.Morale==-1 && g.PreviewAttack(ShieldStrike,g.Center)==0,"morale penalty");
            if(modern) {
                Check(g.RumorRoundsLeft==2 && forecast==30 && g.Incoming==30 && g.Center.Forecast==40,"shared cooldown forecast");
                g.Hand.Add(Thunder);
                Check(g.Play(g.Hand.Count-1),"bonus turn");
                g.EndRound();
                Check(g.IsExtraTurn && g.RumorRoundsLeft==2 && g.Incoming==30,"bonus turn preserves countdown");
            }
            g.EndRound();
            if(modern) Check(g.RumorRoundsLeft==1 && g.Incoming==40,"last forced attack");
            g.EndRound();
            Check(g.Round==4 && (modern ? g.Morale==0 : g.Morale<0),"versioned morale recovery");
            var archer=new Campaign(8,version,0,StarterSet.Archer);
            if(archer.Council) Check(archer.Decide(2) && archer.Continue(),"archer council");
            Check(archer.Enter(0),"archer opening");
            g=archer.Fight;
            int close=version=="SC81"?15:modern?20:10, block=modern?20:10;
            Check(g.BowDamage==30 && g.GuardValue==10 && g.BowGuardValue==block &&
                archer.CardDetails(BowStrike).Detail.Contains(close+" 点伤害") &&
                archer.CardDetails(BowGuard).Detail.Contains(block+" 点防御"),"versioned bow values");
            g.Center.Health=100;
            Play(g,BowStrike,g.Center);
            Check(g.Distance==2 && g.BowDamage==close && g.PreviewAttack(BowStrike,g.Center)==close,"close preview");
            Play(g,BowStrike,g.Center);
            Play(g,BowGuard);
            Check(g.Center.Health==70-close && g.Guard==block,"bow resolution");
            if(version=="SC81") {
                Play(g,Precision);
                Check(g.Distance==1 && g.PreviewAttack(BowStrike,g.Center)==22,"precision rounds down");
                Play(g,BowStrike,g.Center);
                Check(g.Center.Health==33 && g.Distance==0 && g.PreviewAttack(BowStrike,g.Center)==15,"point blank");
                g.ChangeMorale(-1);
                Check(g.PreviewAttack(BowStrike,g.Center)==5,"morale applies to 15 points");
            }
            bool marauder=false,pair=false;
            for(int seed=0;seed<500 && !(marauder && pair);seed++) {
                var run=new Campaign(seed,version,0,StarterSet.Shield);
                g=new Battle(seed,version,new RunRandom(seed),new System.Text.StringBuilder(),Room.Skirmish,2,run);
                if(g.Marauders && !marauder) {
                    marauder=true;
                    for(int i=0;i<4;i++) {
                        g.Center.Health=0;
                        g.EndRound();
                        Check(g.MarauderReserves==(modern?Math.Max(0,2-i):-1),"shared reserve count");
                        Check(g.FullRanks==(!modern || i<3),"reserve depletion");
                    }
                } else if(g.Routed && g.Center.Alive && (g.Enemies[1].Alive || g.Enemies[2].Alive) && !pair) {
                    pair=true;
                    for(int r=0;r<4;r++) {
                        int spells=0;
                        foreach(var e in g.Enemies) if(e.SpreadingRumor) spells++;
                        if(modern) Check(spells<=(g.RumorRoundsLeft>0?0:1) && g.Incoming==(2-spells)*10,"shared intent");
                        g.EndRound();
                    }
                }
            }
            Check(pair && marauder,"coverage");
            CheckOpeningVictory(version);
        }
        Console.WriteLine("PASS SC81 close bow, precision, SC80 skirmishes and SC79/80 replay compatibility");
    }

    static void RoutedSoldiers()
    {
        var run=FollowLeftPath(35,1,"SC19");
        var g=run.Fight;
        var left=g.Enemies[(int)Slot.Left];
        Check(g.Routed && g.Leaderless && g.Center.Attacking && left.SpreadingRumor &&
            left.Damage==0 && g.NextAttacker==left && g.Incoming==1,"Mixed intents from left to right");
        Check(g.Play(g.Hand.IndexOf(Guard)) && g.Guard==1,"Guard before rumor");
        g.ResolveContact();
        Check(g.Morale==-1 && g.Guard==1 && g.Health==20 && g.NextAttacker==g.Center,
            "Rumor bypasses guard without consuming it");
        g.ResolveContact();
        Check(g.Health==20 && g.Morale==-1 && g.Damage(2)==1 && g.Round==2 &&
            g.Incoming==2 && RunAction.TryRead(run.ReplayCode,out _,out _),"Blocked attack, fresh intents and replay");
        g=FollowLeftPath(72,1,"SC19").Fight;
        Check(g.Incoming==0 && g.EnemyActs && g.Center.SpreadingRumor && g.Center.Forecast==1,
            "Rumors are actions even without attack damage");
        g.EndRound();
        Check(g.Morale==-2 && g.Health==20 && g.Incoming==2 && g.Damage(3)==1,"Independent rumors stack");
        g.EndRound();
        Check(g.Health==18 && g.Morale==-2,"Two attacks and persistent penalty");
        g=FollowLeftPath(52,1,"SC19").Fight;
        Check(g.Center.SpreadingRumor && g.Center.Forecast==1 && !g.Enemies[(int)Slot.Left].Alive &&
            !g.Enemies[(int)Slot.Right].Alive,"Single soldier with next attack");
        Play(g,Doubt,g.Center);
        g.EndRound();
        Check(g.Center.SpreadingRumor && g.Morale==0 && g.Center.Forecast==1,"Doubt delays the rumor");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Center.SpreadingRumor && g.Morale==0,"Bonus turn preserves rumor");
        g.EndRound();
        Check(g.Morale==-1 && g.Center.Attacking && g.Incoming==1,"Attack follows delayed rumor");
        run=FollowLeftPath(35,1,"SC19");
        g=run.Fight;
        Check(g.Play(g.Hand.IndexOf(Retreat)) && g.Play(g.Hand.IndexOf(Charge),g.Enemies[(int)Slot.Left]),
            "Eliminate the rumor source before it acts");
        g.EndRound();
        Check(g.Morale==0 && g.Health==19,"Only surviving attacker acts");
        WinFight(g);
        Check(run.Reward==20 && RunAction.TryRead(run.ReplayCode,out _,out _),"Normal skirmish victory");
        for(int seed=0;seed<300;seed++) {
            Check(!FollowLeftPath(seed,1,"SC18").Fight.Routed,"No routed soldiers on previous replays");
        }
    }

    static void ScoutLeak()
    {
        int outcomes=0;
        foreach(string line in System.IO.File.ReadAllLines("Tests/ScoutLeak.txt")) {
            var pair=line.Split(' ');
            string key=pair[0];
            var run=RoadRun(pair[1]);
            var f=run.Fight;
            if(key.StartsWith("turn")) {
                int round=key[4]-'0';
                Check(f.ScoutPursuit && f.Round==round && f.ScoutTurnsLeft==4-round &&
                    f.ScoutFlightPending==(round==3) && f.Center.Guard==(round==2?10:0) &&
                    f.Incoming==0 && run.Reward==0 && run.CardRewards.Count==0,"Three full turns "+key);
            } else if(key.StartsWith("map")) {
                Check(run.OnMap && run.ScoutPenaltyBattles==key[3]-'0',"Map duration "+key);
            } else if(key.StartsWith("next")) {
                int n=key[4]-'0';
                Check(f.ScoutPenalty==(n>0) && f.FormationBonus==(n>0?-1:0) &&
                    run.ScoutPenaltyBattles==Math.Max(0,n-1),"Penalty only on subsequent fights "+key);
            } else {
                int teams=key[0]-'0',kills=key[2]-'0',escaped=teams-kills;
                int merit=kills==teams ? (teams==3?30:25) : kills*10;
                Check(f.ScoutPursuit && f.ScoutTeams==teams && f.ScoutKills==kills && f.ScoutEscapes==escaped &&
                    f.State==(escaped==0 ? Phase.Held : Phase.Escaped) && run.ScoutPenaltyBattles==escaped,
                    "Escape count determines duration "+key);
                Check(run.Reward==merit && run.Merit==merit && run.CardRewards.Count==(kills>0 ? 4 : 0) &&
                    (kills>=2 || !run.DroppedKit.HasValue) && (escaped==0 || f.Report.Contains("军机泄露")),"Scout spoils "+key);
                CheckDrops(run);
                int size=run.Deck.Count;
                Check(!run.Continue(kills==0?1:5) && run.Continue(kills==0?0:1) &&
                    run.Deck.Count==size+(kills==0?0:1) && run.Merit==merit && run.Reward==0 && !run.Continue(),
                    "Bank once, no extra reward "+key);
                Check(RoadRun(run.ReplayCode).ScoutPenaltyBattles==escaped,"Replay after settlement "+key);
                outcomes++;
            }
        }
        Check(outcomes==7,"Both sizes and every kill count");
        var kit=RoadRun("SC68-148-Q1XR0XP3XP30E0XP11P31E0XE0X");
        Check(kit.Fight.ScoutKills==2 && kit.Fight.ScoutEscapes==1 && kit.DroppedKit.HasValue,"Two kills allow a kit");
        var delayed=RoadRun("SC68-38-Q1XR0XE0XE0X");
        var battle=delayed.Fight;
        battle.Center.Doubt=true;
        battle.EndRound();
        Check(battle.State==Phase.Command && battle.ScoutEscapes==2 && battle.Center.Fleeing &&
            delayed.CardRewards.Count==0 && delayed.ScoutPenaltyBattles==0,"Wait for the delayed center");
        battle.Hand.Clear(); battle.Hand.Add(Strike); battle.Hand.Add(Strike);
        Check(battle.Play(0,battle.Center) && battle.Play(0,battle.Center) && battle.State==Phase.Escaped &&
            delayed.Reward==10 && delayed.ScoutPenaltyBattles==2,"Killing the last scout cannot erase previous leaks");
        var extra=RoadRun("SC68-38-Q1XR0X");
        battle=extra.Fight;
        battle.Hand.Clear(); battle.Hand.Add(Thunder);
        Check(battle.Play(0),"Scout extra turn");
        battle.EndRound();
        Check(battle.Round==1 && battle.ScoutTurnsLeft==3 && !battle.Center.Defended,"Extra turn does not advance escape");
        battle.Center.Doubt=true;
        for(int i=0;i<3;i++) battle.EndRound();
        Check(battle.ScoutEscapes==2 && battle.Center.Fleeing,"Missed guard delays one team");
        battle.EndRound();
        Check(battle.ScoutEscapes==3 && extra.ScoutPenaltyBattles==3 && extra.Reward==0,"Cumulative escape count");
        var old=RoadRun("SC67-2-Q1XR0XE0XE0X");
        Check(old.Fight.State==Phase.Escaped && old.Fight.ScoutTeams==2 && old.ScoutPenaltyBattles==3 &&
            old.Reward==0,"Preserve pre-SC68 two-turn escape and fixed penalty");
        var repeat=RoadRun("SC68-38-Q1XR0XE0XE0XE0XC0XR0X");
        repeat.ScoutsEscaped(1);
        Check(repeat.ScoutPenaltyBattles==2,"Do not shorten an existing penalty");
        repeat.ScoutsEscaped(3);
        Check(repeat.ScoutPenaltyBattles==3,"Refresh instead of adding durations");
        foreach(string line in System.IO.File.ReadAllLines("Tests/ScoutLeakRoutes.txt")) {
            var pair=line.Split(' ');
            string code=pair[1];
            if(pair[0]=="carry") {
                var before=RoadRun(code.Substring(0,code.LastIndexOf('R')));
                var after=RoadRun(code);
                Check(before.Act==2 && before.ScoutPenaltyBattles>0 && after.Fight.ScoutPenalty &&
                    after.ScoutPenaltyBattles==before.ScoutPenaltyBattles-1,"Carry leak through boss and council");
            } else if(pair[0]=="hidden") {
                var hidden=RoadRun(code);
                Check(hidden.Fight.ScoutPenalty && hidden.Map.At(hidden.Row,hidden.Column(hidden.Row))==Room.Mystery,
                    "Hidden fight consumes one battle");
            } else {
                // Skip the scout room itself. Check each subsequent room through the first unaffected fight.
                int n=int.Parse(pair[0].Substring("expires".Length)),fights=0,rooms=0;
                for(int pos=code.IndexOf('R',code.IndexOf('R')+3);pos>=0;pos=code.IndexOf('R',pos+3)) {
                    var step=RoadRun(code.Substring(0,pos+3));
                    if(step.Fight!=null) {
                        Check(step.Fight.ScoutPenalty==(fights<n),"Only the next "+n+" fights lose formation");
                        fights++;
                    } else rooms++;
                    Check(step.ScoutPenaltyBattles==Math.Max(0,n-fights),"Only combat advances the leak");
                }
                Check(fights==n+1 && rooms>0,"Test through expiry "+n);
            }
        }
        CheckOpeningVictory("SC68");
        Console.WriteLine("PASS SC68 scout escape timing, seven results, rewards, formation, delayed teams, legacy and victory");
    }

    static void ZhaoEncounters()
    {
        for(int seed=0;seed<500;seed++) {
            var c=new Campaign(seed,"SC46");
            int rooms=0;
            for(int row=1;row<=c.Map.BossRow;row++)
                for(int col=0;col<c.Map.Width(row);col++) if(c.ScoutRoom(row,col)) {
                    Check(c.Map.At(row,col)==Room.Skirmish,"Only marked small rooms reserved for scouts");
                    rooms++;
                }
            Check(rooms==(c.Changping?2:0),"Only Changping reserves two scout rooms");
            Check(c.Enter(0) && c.ScoutRoom(1,0)==c.Fight.ZhaoScouts,"Assigned room matches actual roster");
            if(c.Fight.ZhaoTroops) {
                int n=0;
                foreach(var unit in c.Fight.Enemies) if(unit.Alive) n++;
                Check(c.Fight.Center.Alive && c.Fight.Leaderless && (n==2 || n==3),"Two or three squads");
                if(c.Fight.ZhaoScouts) {
                    PlayFight(c.Fight,false);
                    Check(c.Fight.State==Phase.Escaped && c.Reward==0 && c.ScoutPenaltyBattles==3,
                        "Surviving scouts flee after the second round");
                    var old=FollowLeftPath(seed,1,"SC37");
                    WinFight(old.Fight);
                    Check(old.Reward==20 && old.ScoutPenaltyBattles==0,"Legacy scouts still award full reward");
                } else WinFight(c.Fight);
            }
        }
        var run=FollowLeftPath(20,1,"SC18");
        var g=run.Fight;
        Check(g.ZhaoScouts && !g.FullRanks && g.Play(0,g.Center),"Kill one of two scouts");
        g.EndRound();
        Check(g.Round==2 && g.FrontTarget.Fleeing && g.FrontTarget.Guard==1 &&
            g.Loot==null && !run.Continue(),"Full second turn available, no loot");
        g.EndRound();
        Check(g.State==Phase.Escaped && run.Merit==0 && run.ScoutPenaltyBattles==3 && run.Continue(),
            "One escaped squad denies the reward");
        Check(run.Enter(0) && run.Current==Room.Training && run.ScoutPenaltyBattles==3 && run.Continue(),
            "Training cannot consume the penalty");
        for(int battles=0;battles<4;) {
            int guard=run.GuardBonus;
            Check(run.Enter(0),"Continue after an escape");
            if(run.Fight!=null) {
                Check(run.Fight.FormationBonus==guard-(battles<3?1:0) && run.Fight.ScoutPenalty==(battles<3),
                    "Exactly three fights, additive with elite bonus");
                battles++;
                WinFight(run.Fight,true);
            }
            Check(run.ScoutPenaltyBattles==Math.Max(0,3-battles) && run.Continue(),"Penalty countdown");
        }
        Check(RunAction.TryRead(run.ReplayCode,out _,out _),"Replay across penalty expiration");
        run=FollowLeftPath(63,1,"SC18");
        for(int room=1;room<=2;room++) {
            Check(run.Fight.ZhaoScouts && run.Fight.FormationBonus==1-room,"Adjacent scouts");
            run.Fight.EndRound();
            run.Fight.EndRound();
            Check(run.ScoutPenaltyBattles==3 && run.Continue() && run.Enter(0),"Escapes refresh duration");
        }
        Check(run.Fight==null || run.Fight.FormationBonus==-1,"No double penalty");
        run=FollowLeftPath(68,1,"SC18");
        run.Fight.EndRound();
        run.Fight.EndRound();
        Check(run.Continue() && run.Enter(0) && run.Map.At(2,0)==Room.Mystery &&
            run.Current==Room.Skirmish && run.Fight.FormationBonus==-1 && run.ScoutPenaltyBattles==2,
            "A mystery fight consumes one penalty");
        run=FollowLeftPath(81,14,"SC18");
        int merit=run.Merit;
        run.Fight.EndRound();
        run.Fight.EndRound();
        Check(run.Merit==merit && run.Continue() && run.Enter(0) && run.Continue() && run.Enter(0) &&
            run.Decide(1) && run.Continue() && run.ScoutPenaltyBattles==3,"Barracks and story preserve all three");
        Check(run.Enter(0) && run.Fight.FormationBonus==-1 && run.Fight.Morale>=1,"Boss counts as first fight");
        WinFight(run.Fight,true);
        Check(run.Continue() && run.Act==2 && run.ScoutPenaltyBattles==2,"Penalty carries across acts");
        do {
            Check(run.Enter(0) && (run.Fight!=null || run.Continue()),"Reach second act battle");
        } while(run.Fight==null);
        Check(run.Fight.FormationBonus==-1 && run.ScoutPenaltyBattles==1 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Replay with penalty after act transition");

        g=FollowLeftPath(8,1,"SC18").Fight;
        Play(g,Thunder);
        g.EndRound();
        Check(g.Round==1 && g.Center.Guard==0,"No scout action during bonus turns");
        g.EndRound();
        Check(g.Center.Guard==1 && g.Round==2,"Defend only once");
        g=FollowLeftPath(2,1,"SC18").Fight;
        Check(g.ZhaoVanguard && !g.FullRanks && g.Play(3),"Player retreat");
        g.EndRound();
        Check(g.Distance==1 && g.Center.ChargeDistance==2 && g.Incoming==0,"Independent cavalry distance");
        g.EndRound();
        Check(g.Center.ChargeDistance==4 && g.Incoming==16,"Two charges at eight each");
        g.EndRound();
        Check(g.Health==4 && g.Round==4 && g.Center.ChargeDistance==0 && g.Incoming==0 &&
            RunAction.TryRead(g.ReplayCode,out _,out _),"Charge and restart");
        g.EndRound();
        g.EndRound();
        Check(g.Incoming==16,"Repeat charge after two preparations");
        g=FollowLeftPath(6,1,"SC18").Fight;
        Play(g,Doubt,g.Center);
        g.EndRound();
        g.EndRound();
        Check(g.Center.ChargeDistance==2 && g.Incoming==16,"Doubt delays only one squad");
        g.EndRound();
        Check(g.Health==4 && g.Center.Attacking && g.Incoming==8,"Staggered attacks");
    }

    static void KillRequired()
    {
        foreach(string version in new[]{PreviousCampaign,"SC21","SC12","SC11","SC8"}) {
            foreach(var room in new[]{Room.Skirmish,Room.Elite,Room.Boss}) {
                for(int seed=0;seed<18;seed++) {
                    var g=new Battle(seed,version,new RunRandom(seed),new System.Text.StringBuilder(),room,1);
                    g.ChangeFormationBonus(200);
                    for(int turn=1;turn<=24;turn++) {
                        Play(g,Guard);
                        g.EndRound();
                        Check(g.State==Phase.Command && g.Round==turn+1 && g.FrontTarget.Alive,
                            "No survival wins in "+room);
                    }
                    Check(g.LegacyLoot ? g.Treasures.Count==3 && g.Bag.Count==Battle.BagCapacity :
                        g.Treasures.Count==0 && g.Bag.Count==0 && string.IsNullOrEmpty(g.Loot),
                        "Only legacy battles receive scheduled items");
                    g.ChangeMorale(100);
                    while(g.State==Phase.Command) Play(g,Strike,g.FrontTarget);
                    Check(g.State==Phase.Held,"Defeat target after 24 rounds");
                }
            }
        }
        var c=new Campaign(11,"SC17");
        Check(c.Enter(0) && c.Fight.Boss.Name=="斥候","First scout");
        for(int i=0;i<12;i++) {
            c.Fight.EndRound();
            Check(c.Merit==0 && c.Reward==0 && !c.Continue() && !c.Complete,"Cannot wait for room rewards");
        }
        string log=c.ReplayCode;
        Check(RunAction.TryRead(log,out _,out _) && !RunAction.TryRead(log+"C0X",out _,out _),
            "Unfinished battle replays but cannot continue");
        WinFight(c.Fight);
        Check(c.Reward==20 && c.Continue() && c.Merit==20 && RunAction.TryRead(c.ReplayCode,out _,out _),
            "Cash out only after a kill");
        Check(!RunAction.TryRead("SC12-8-R0XE0XE0XE0XC0XR0X",out _,out _),"Legacy survival clear cannot bypass a battle");
        Check(RunAction.TryRead("SC13-70-R0XP3XP33E0XP1XP03C0XR0X",out _,out _) &&
            RunAction.TryRead("SC13-22-R0XP00E0XP41E0XP42C0XR0X",out _,out _),"New bandit and wolf replays");
    }

    static void PaperStrategyReward()
    {
        var current=FollowLeftPath(259,16,"SC29");
        var prior=FollowLeftPath(259,16,"SC28");
        foreach(var run in new[]{current,prior}) {
            Check(run.Decide(1) && run.Continue() && run.Enter(0),"Accept the stratagem");
            WinFight(run.Fight,true);
            Check(run.CardRewards.Count==4 && !run.Fight.LegacyMorale,"Zhao Kuo victory");
        }
        Check(current.CardRewards[0]==PaperStrategy && prior.CardRewards[0]!=PaperStrategy,
            "Paper Strategy reserved for new campaigns");
        for(int i=1;i<4;i++) Check(current.CardRewards[i]==prior.CardRewards[i] &&
            current.CardRewards[i]!=PaperStrategy,"Other slots preserved");
        Check(prior.Continue() && prior.Deck.Count==10 && RunAction.TryRead(prior.ReplayCode,out _,out _),
            "Previous version and skip");
        Check(current.Continue(1) && current.Deck[10]==PaperStrategy && current.Decide(2) &&
            current.Continue() && current.Enter(0),"Bring the reward into Jieting");
        var g=current.Fight;
        g.EndRound();
        int hp=g.Health;
        Check(g.Hand[4]==PaperStrategy && g.Incoming==2 && !g.Play(4,g.Boss) && g.Play(4) &&
            g.Hand.Count==6 && g.Grain==2 && g.Morale==3 && g.Damage(2)==5 && g.Incoming==3 &&
            g.Status.ExposedRounds==1 && g.Exhausted.Contains(PaperStrategy) &&
            !g.Discard.Contains(PaperStrategy),"Draw, morale, risk and exhaust");
        g.EndRound();
        Check(g.Health==hp-3 && g.Morale==0 && g.Status.ExposedRounds==0 &&
            RunAction.TryRead(current.ReplayCode,out _,out _),"Resolve the counterattack, expire and replay");
        g=new Battle(1,PreviousSingle);
        while(g.Hand.Count<Battle.HandLimit-1) g.Hand.Add(Strike);
        g.Hand.Add(PaperStrategy);
        Check(g.Play(g.Hand.Count-1) && g.Hand.Count==Battle.HandLimit,"Draw within the hand limit");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Morale==0 && g.Status.ExposedRounds==1,"Only morale ends on a bonus turn");
    }

    static void StrongholdReward()
    {
        var current=FollowLeftPath(36,16,"SC28");
        var prior=FollowLeftPath(36,16,"SC27");
        foreach(var run in new[]{current,prior}) {
            Check(run.Decide(2) && run.Continue() && run.Enter(0),"Refuse the stratagem");
            WinFight(run.Fight,true);
            Check(run.CardRewards.Count==4 && !run.Fight.LegacyMorale,"Keep four slots and flat morale");
        }
        Check(current.CardRewards[0]==Stronghold && prior.CardRewards[0]!=Stronghold,"Exclusive first slot");
        for(int i=1;i<4;i++) Check(current.CardRewards[i]!=Stronghold &&
            current.CardRewards[i]==prior.CardRewards[i],"Keep remaining rewards");
        Check(current.Continue(1) && current.Deck[10]==Stronghold && current.Decide(2) &&
            current.Continue() && current.Enter(0) && current.Continue() && current.Enter(0),"Take into Jieting");
        var g=current.Fight;
        g.EndRound();
        int index=g.Hand.IndexOf(Stronghold);
        Check(index>=0 && !g.Play(index,g.Center) && g.Play(index) && g.Grain==1 &&
            g.Guard==5 && g.Exhausted.Contains(Stronghold) && !g.Discard.Contains(Stronghold),"Once per fight");
        foreach(var enemy in g.Enemies) Check(enemy.Status.WeakenedRounds==(enemy.Alive?1:0),"All living enemies");
        var health=g.Health;
        g.EndRound();
        Check(g.Health==health && g.Guard==0 && g.Center.Status.WeakenedRounds==0 &&
            RunAction.TryRead(current.ReplayCode,out _,out _),"Guard, expiry and replay");
        g=new Battle(1,PreviousSingle);
        g.ChangeFormationBonus(2);
        Play(g,Weaken,g.Boss);
        g.Center.Health=0;
        Play(g,Stronghold);
        Check(g.Guard==7 && g.Center.Status.WeakenedRounds==0 && g.Boss.Status.WeakenedRounds==3,
            "Formation adds once, extend weakness and skip defeated units");
    }

    // Each bit in reachable is one possible set of previously visited events.
    // Propagate every set, including those obtained by switching lanes mid-route.
    static void CheckXiangfanRoutes(RouteMap map)
    {
        var reachable=new int[RouteMap.MaxRow+1,RouteMap.Columns];
        reachable[0,0]=1;
        for(int row=0;row<map.BossRow;row++)
            for(int col=0;col<map.Width(row);col++)
                for(int next=0;next<map.Width(row+1);next++) {
                    if(!map.Linked(row,col,next)) continue;
                    var story=map.EventAt(row+1,next);
                    int bit=story==XiangfanEvent.None?0:1<<((int)story-1);
                    if(bit!=0) Check(row+1<RouteMap.Steps && map.At(row+1,next)==Room.Mystery,"Ordinary question mark");
                    for(int mask=0;mask<8;mask++) if((reachable[row,col]&(1<<mask))!=0) {
                        Check((mask&bit)==0,"No duplicate event on any route");
                        reachable[row+1,next]|=1<<(mask|bit);
                    }
                }
        int paths=reachable[map.BossRow,0];
        int pairs=(1<<3)|(1<<5)|(1<<6);
        Check((paths&~(pairs|(1<<7)))==0 && (paths&pairs)!=0 && (paths&(1<<7))!=0,
            "All routes include two or three distinct events, both lengths reachable");
    }

    static void XiangfanOrders()
    {
        for(int seed=0;seed<1000;seed++)
            CheckXiangfanRoutes(new RouteMap(new RunRandom(seed),PreviousCampaign,1+seed%2,true));
        for(int mask=0;mask<8;mask++) {
            var run=new Campaign(28,"SC43");
            int seen=0, correct=0;
            for(int row=1;row<=16;row++) {
                Check(run.Enter(row==1?2:row==2?1:0),"Enter story fixture");
                if(row==16) break;
                if(run.Decision!=XiangfanEvent.None) {
                    int bit=1<<((int)run.Decision-1);
                    bool right=(mask&bit)!=0;
                    if(right) correct++;
                    int choice=run.Decision==XiangfanEvent.Garrison?2:1;
                    int merit=run.Merit, equipment=run.Equipment.Count, supplies=run.Supplies.Count;
                    Check((seen&bit)==0 && run.AwaitingDecision && !run.Continue() && !run.Decide(0) &&
                        !RunAction.TryRead(run.ReplayCode+"C0X",out _,out _),"No skipping or invalid answer");
                    seen|=bit;
                    Check(run.Decide(right?choice:3-choice) && !run.Decide(choice) && run.EventText!=null &&
                        run.Merit==merit && run.Equipment.Count==equipment && run.Supplies.Count==supplies &&
                        run.Deck.Count==10,"One decision without direct rewards or costs");
                }
                if(run.Fight!=null) WinFight(run.Fight,true);
                Check(run.Continue(),"Leave event");
            }
            Check(seen==7 && run.FightingXuHuang==(correct>=2) && run.Fight.Boss.Name==(correct>=2?"徐晃":"吕蒙"),
                "Any two or three correct answers open the double battle");
            if(correct>=2) {
                WinFight(run.Fight,true);
                Check(run.ClearedActs==0 && run.BossWins==0,"Xu Huang alone does not clear Xiangfan");
                Check(!run.EarnsFlood && !run.Complete && !run.Continue(1) && run.Deck.Count==10 &&
                    run.CardRewards.Count==0 && !run.Enter(0) && run.Continue(),"No reward for Xu Huang");
                Check(!run.OnMap && run.Act==1 && run.Step==15 && run.Fight.Boss.Name=="吕蒙" &&
                    run.Fight.Health==20 && run.Fight.Round==1 && !run.Continue(),
                    "Continue directly to Lu Meng on same node");
            }
            if(mask==3) {
                string luMeng=run.ReplayCode;
                while(run.Fight.State==Phase.Command) run.Fight.EndRound();
                Check(BattleReview.TryRestart(run,out var second,out _) && second.ReplayCode==luMeng &&
                    second.Fight.Boss.Name=="吕蒙","Replay starts after Xu Huang");
                Check(run.Fight.State==Phase.Overrun && !run.Continue() && run.Deck.Count==10 &&
                    !run.EarnsFlood && RunAction.TryRead(run.ReplayCode,out _,out _),"No reward on second loss");
                continue;
            }
            WinFight(run.Fight,true);
            run.VictoryRewards();
            Check(run.ClearedActs==1 && run.BossWins==1,"Lu Meng clears Xiangfan before leaving the boss room");
            Check(run.CardRewards.Count==0 && run.Deck.Count==(correct>=2?11:10) &&
                (correct<2 || run.Deck[10]==Flood) && !run.Continue(1) && run.Continue() && run.Council &&
                RunAction.TryRead(run.ReplayCode,out _,out _),"Only double victory awards Flood, once");
            Check(run.ClearedActs==1,"Advancing to the next council does not double count");
        }
    }

    static void FloodReward()
    {
        var g=new Battle(17,PreviousSingle);
        g.ChangeMorale(5);
        g.Status.Weaken(1);
        Play(g,Fury);
        foreach(var enemy in g.Enemies) enemy.Health=10;
        g.Boss.Guard=2;
        g.Boss.Status.Expose(1);
        int exhaustFlights=0;
        g.CardsGeneratedOrExhausted+=(card,destination,count)=>{
            if(card==Flood && destination==Battle.CardDestination.Exhausted) exhaustFlights+=count;
        };
        g.Hand.Add(Flood);
        int index=g.Hand.Count-1;
        Check(g.BossProtected && !g.Play(index,g.Boss) && g.Play(index) && g.Grain==0 &&
            g.Exhausted.Contains(Flood) && g.FuryStacks==1,"Untargeted, fixed damage, exhaust once");
        Check(g.Center.Health==3 && g.Enemies[1].Health==3 && g.Enemies[2].Health==3 &&
            g.Boss.Health==5 && g.Boss.Guard==0,"Flood reaches protected boss and respects guard");
        Check(exhaustFlights==1 && !g.Discard.Contains(Flood),"Flood flies to exhaust exactly once");
        while(g.Hand.Count>0) g.DiscardAt(0);
        g.Draw(Battle.HandLimit);
        Check(g.Hand.Count==Battle.HandLimit && g.Discard.Count==0 && Copies(g,Flood)==1 &&
            g.Exhausted.Contains(Flood),"Flood stays exhausted through a reshuffle");
        g=new Battle(17,PreviousSingle);
        g.Boss.Health=7;
        Play(g,Flood);
        Check(g.State==Phase.Held && g.Enemies[1].Health==0 && g.Enemies[2].Health==0 &&
            !g.Center.Alive && !g.Boss.Alive,"All hits resolve before victory");
        var run=FollowLeftPath(17,16,"SC34");
        Check(run.Xiangfan && run.Fight.Boss.Name=="吕蒙","Reach Xiangfan boss");
        while(run.Fight.State==Phase.Command) run.Fight.EndRound();
        Check(run.Fight.State==Phase.Overrun && run.Deck.Count==10 && run.CardRewards.Count==0,
            "No Flood on defeat");
    }

    static void CardRewards()
    {
        var seen=new bool[Battle.Cards.Length];
        for(int seed=0;seed<250;seed++) {
            var c=FollowLeftPath(seed,1,"SC46");
            Check(c.CardRewards.Count==0 && !c.Continue(1),"No reward before victory");
            if(c.Fight.ZhaoScouts) {
                PlayFight(c.Fight,true);
                Check(c.Fight.State==Phase.Escaped && c.CardRewards.Count==0,"No reward for escaped scouts");
                continue;
            }
            WinFight(c.Fight,true);
            var options=c.CardRewards;
            Check(options.Count==4 && c.Deck.Count==13 && c.Merit==20,"Four optional rewards");
            for(int i=0;i<options.Count;i++) {
                var tactic=Battle.Cards[(int)options[i]];
                Check(!tactic.Temporary && !tactic.Unplayable && Battle.RankOf(options[i])!=CardRank.Tian,
                    "Only playable persistent cards outside campaign-specific rewards");
                for(int j=0;j<i;j++) Check(options[i]!=options[j],"Four distinct choices");
                seen[(int)options[i]]=true;
            }
            var duplicate=FollowLeftPath(seed,1,"SC46");
            WinFight(duplicate.Fight,true);
            string pending=c.ReplayCode;
            Check(!c.Continue(-1) && !c.Continue(5) && c.ReplayCode==pending &&
                c.CardRewards==options && string.Join(",",options)==string.Join(",",duplicate.CardRewards),
                "Stable choices on invalid selection and replay");
            int choice=seed%4+1;
            Card picked=options[choice-1];
            Check(c.Continue(choice) && c.Deck.Count==14 && c.Deck[13]==picked && c.CardRewards.Count==0 &&
                !c.Continue(1) && c.Merit==20,"Take exactly one, including duplicates");
            Check(duplicate.Continue() && duplicate.Deck.Count==13 && duplicate.Merit==20,"Optional skip");
            Check(RunAction.TryRead(c.ReplayCode,out _,out _) && RunAction.TryRead(duplicate.ReplayCode,out _,out _) &&
                !RunAction.TryRead(pending+"C5X",out _,out _) && !RunAction.TryRead(pending+"C10",out _,out _) &&
                !RunAction.TryRead(c.ReplayCode+"C1X",out _,out _),"Validate reward code and reject double claims");
            do {
                Check(c.Enter(0),"Advance after card choice");
                if(c.AwaitingCamp) Check(!c.Continue() && c.Rest(),"Resolve camp before proceeding");
                if(c.AwaitingDecision) Check(!c.Continue() && c.Decide(1),"Resolve order before proceeding");
                if(c.Fight==null) Check(!c.Continue(1) && c.Continue(),"Cannot take cards from events or shops");
            } while(c.Fight==null);
            Check(c.Fight.Hand.Count==5 && c.Fight.Deck.Count==9 && c.Fight.Deck.Contains(picked) &&
                Copies(c.Fight,picked)==Battle.StarterDeck().FindAll(card=>card==picked).Count+1,"Reward shuffled with spares");
            Check(RunAction.TryRead(c.ReplayCode,out _,out _),"Next battle replays");
        }
        for(int i=0;i<seen.Length;i++)
            Check(seen[i]==((Card)i<=Recruit && !Battle.Cards[i].Temporary && !Battle.Cards[i].Unplayable && (Card)i!=Fury &&
                (Card)i!=Stronghold && (Card)i!=PaperStrategy && (Card)i!=Flood && (Card)i!=SecondDrum && (Card)i!=ThirdDrum),"Every eligible SC46 card obtainable");

        var old=FollowLeftPath(34,1,"SC19");
        WinFight(old.Fight);
        Check(old.CardRewards.Count==0 && !old.Continue(1) && old.Continue(),"Legacy settlements");
        var escaped=FollowLeftPath(8,1,"SC33");
        escaped.Fight.EndRound();
        escaped.Fight.EndRound();
        Check(escaped.Fight.State==Phase.Escaped && !escaped.DroppedKit.HasValue && escaped.DroppedTreasures.Count==0 && escaped.CardRewards.Count==0 &&
            !escaped.Continue(1) && escaped.Continue(),"No reward when scouts escape");
        var thief=FollowLeftPath(3,1,"SC33");
        for(int i=0;i<4;i++) thief.Fight.EndRound();
        Check(thief.Fight.State==Phase.Escaped && !thief.DroppedKit.HasValue && thief.DroppedTreasures.Count==0 && thief.CardRewards.Count==0 && thief.Deck.Count==9 &&
            !thief.Continue(2) && thief.Continue(),"No reward when thief escapes");
        var lost=FollowLeftPath(0,1,"SC33");
        for(int i=0;i<3;i++) lost.Fight.EndRound();
        Check(lost.Fight.State==Phase.Overrun && lost.CardRewards.Count==0 && !lost.Continue(2),"No reward on defeat");

        var boss=FollowLeftPath(3,16,"SC46");
        Check(boss.Decide(1) && boss.Continue() && boss.Enter(0),"Enter Changping boss");
        WinFight(boss.Fight,true);
        foreach(var option in boss.CardRewards) Check(option!=Stronghold,"No stronghold for Zhao Kuo");
        var reward=boss.CardRewards[3];
        Check(boss.Health<20 && boss.Continue(4) && boss.Act==2 && boss.Health==20 && boss.Deck[13]==reward &&
            RunAction.TryRead(boss.ReplayCode,out _,out _),"Carry boss reward across acts");
    }

    static void CheckDrops(Campaign run)
    {
        var g=run.Fight;
        int count=run.DroppedTreasures.Count;
        Check(count<=(run.Current==Room.Elite?2:g.HuanSurvived || g.SealedSummit || (g.Sortie && !g.Withdrew)?1:0) && run.Equipment.Count==g.Treasures.Count+count,
            "Elite drops and survivor reward");
        foreach(var item in run.DroppedTreasures)
            Check(!g.Treasures.Contains(item) && run.Owns(item),"New treasure only");
        for(int i=0;i<run.Equipment.Count;i++)
            for(int j=0;j<i;j++) Check(run.Equipment[i]!=run.Equipment[j],"No duplicate treasures");
        bool kit=run.DroppedKit.HasValue;
        Check((!kit || run.Current==Room.Skirmish || run.Current==Room.Elite) &&
            run.KitOverflow==(kit && g.Bag.Count==Battle.BagCapacity),"Only encounters, overflow iff full");
        int carried=g.Bag.Count+(kit && !run.KitOverflow?1:0);
        Check(run.Supplies.Count==carried && (carried==g.Bag.Count || run.Supplies[carried-1]==run.DroppedKit),
            "Dropped kit takes an empty slot");
        for(int i=0;i<g.Bag.Count;i++) Check(g.Bag[i]==run.Supplies[i],"Preserve unused kits");
        run.VictoryRewards();
        Check(run.Equipment.Count==g.Treasures.Count+count && run.Supplies.Count==carried &&
            run.DroppedTreasures.Count==count,"Single settlement");
    }

    static void EliteTreasure()
    {
        var codes=System.IO.File.ReadAllLines("Tests/EliteTreasure.txt");
        var old=RoadRun(codes[0].Replace("SC86-","SC85-"));
        var win=RoadRun(codes[0]);
        Check(old.DroppedTreasures.Count==0 && win.DroppedTreasures.Count==1 &&
            win.DroppedTreasures[0]==Treasure.CommandFlag && win.DroppedKit.HasValue && old.DroppedKit.HasValue,
            "First marked elite converts a miss without changing whether a kit drops");
        CheckDrops(win);
        Check(win.Continue() && RoadRun(win.ReplayCode).Owns(Treasure.CommandFlag),"Carry the guaranteed treasure");

        // Replay each entrance independently, including a hidden elite before
        // the first marked one in act two and a double drop in act three.
        string code=codes[1];
        int acts=0;
        bool hiddenMiss=false, laterMiss=false, doubleDrop=false;
        for(int i=code.IndexOf('R');i>=0;i=code.IndexOf('R',i+3)) {
            var c=RoadRun(code.Substring(0,i));
            int col=code[i+1]-'0', row=c.Row+1;
            bool marked=c.Map.At(row,col)==Room.Elite;
            bool first=marked && c.Act>acts;
            Check(c.GuaranteesTreasure(row,col)==first,"Only first marked node promises treasure");
            Check(c.Enter(col),"Enter replay node");
            if(c.Current!=Room.Elite) continue;
            var result=RoadRun(code.Substring(0,code.IndexOf('C',i)));
            int drops=result.DroppedTreasures.Count;
            CheckDrops(result);
            if(first) {
                Check(c.Act==acts+1 && drops>=1,"Marked elite guarantee resets each act");
                acts++;
                doubleDrop|=drops==2;
            } else if(!marked && c.Act>acts) hiddenMiss|=drops==0;
            else if(marked) laterMiss|=drops==0;
        }
        Check(acts==3 && hiddenMiss && laterMiss && doubleDrop && RoadRun(code).Complete,
            "Three guarantees, hidden encounter, later miss and second treasure");
        Console.WriteLine("PASS first marked elite treasure and SC85 replay compatibility");
    }

    static void DropRates()
    {
        int[] second={8,10,15};
        for(int act=1;act<=3;act++) {
            Check(Campaign.TreasureChance(act)==55+5*act && Campaign.SecondTreasureChance(act)==second[act-1] &&
                Campaign.KitChance(Room.Elite,act)==45+5*act && Campaign.KitChance(Room.Skirmish,act)==25+5*act &&
                Campaign.KitChance(Room.Boss,act)==0,"Drop rates for act "+act);
        }
        var run=FollowLeftPath(3906,2,"SC22");
        WinFight(run.Fight,true);
        Check(run.DroppedTreasures.Count==2 && run.Owns(Treasure.Bow) && run.Owns(Treasure.Saddle) &&
            run.DroppedKit==Kit.Rations && run.Continue(1) && run.Enter(0) && run.Shopping,"Double drop plus kit");
        Check(!run.ShowOffer(1) && !run.ShowOffer(2) && !run.Buy(1) && !run.Buy(2) && run.ShowOffer(0) &&
            run.Buy(0) && !run.ShowOffer(0) && !run.Buy(0) && run.Merit==20,"Shop excludes held treasures");
        Check(run.Continue() && run.Enter(0) && run.Fight.Bag.Count==1 && run.Fight.UseKit(0) &&
            run.Supplies.Count==0 && RunAction.TryRead(run.ReplayCode,out _,out _),"Replay using dropped kit");
    }

    static void CheckShop(Campaign run)
    {
        var treasures=new System.Collections.Generic.HashSet<Treasure>();
        var kits=new System.Collections.Generic.HashSet<Kit>();
        var cards=new System.Collections.Generic.HashSet<Card>();
        foreach(var offer in run.Stock) {
            if(offer.Equipment.HasValue) {
                var item=offer.Equipment.Value;
                Check(item!=Treasure.FeatherFan && item!=Treasure.RavenWhistle && !run.Owns(item) && treasures.Add(item),"Distinct unowned treasures");
            } else if(offer.Consumable.HasValue) Check(kits.Add(offer.Consumable.Value),"Distinct kits");
            else {
                var card=offer.Tactic.Value;
                if(Battle.RankOf(card)==CardRank.Tian)
                    Check(Campaign.HasTianRewards(run.RulesVersion) && (Campaign.TianBit(card)&Campaign.TianMaskFor(run.RulesVersion))==0,"No boss unlocks in shops");
                int price=!Campaign.HasRankedCards(run.RulesVersion) ? 30 :
                    Battle.RankOf(card)==CardRank.Tian ? 120 : Battle.RankOf(card)==CardRank.Huang ? 15 : Battle.RankOf(card)==CardRank.Di ? 60 : 30;
                Check(offer.Price==price,"Price by card rank and replay version");
                var spec=Battle.Cards[(int)card];
                if(Campaign.HasArmyDrums(run.RulesVersion) || run.RulesVersion=="SC32" || run.RulesVersion=="SC31" || run.RulesVersion=="SC30")
                    Check(card!=SecondDrum && card!=ThirdDrum,"Follow-up drums cannot be bought");
                Check((Campaign.HasTianRewards(run.RulesVersion) || card!=Fury) && card!=Stronghold && card!=PaperStrategy && card!=Flood && !spec.Temporary && !spec.Unplayable && cards.Add(card),"Distinct permanent cards");
            }
        }
        Check(cards.Count==5 && kits.Count==3 && treasures.Count==Math.Min(3,(run.CavalryArts ? 18 : Campaign.HasOpeningTreasures(run.RulesVersion)?10:6)-run.LosableCount+(run.Owns(Treasure.FeatherFan)?1:0)),"Shop offer counts");
    }

    static void NewKits()
    {
        bool duplicate=false;
        var results=new System.Collections.Generic.HashSet<Kit>();
        for(int seed=0;seed<150;seed++) {
            var roll=new Battle(seed,PreviousSingle);
            Check(roll.AddKit(Kit.Windfall) && roll.UseKit(0) && roll.Bag.Count==2 &&
                !roll.Bag.Contains(Kit.Windfall),"Windfall cannot produce itself");
            duplicate|=roll.Bag[0]==roll.Bag[1];
            foreach(var item in roll.Bag) results.Add(item);
        }
        Check(duplicate && results.Count==8,"All eight other kits and duplicate outcomes");
        var g=new Battle(45,PreviousSingle);
        g.AddKit(Kit.Medicine); g.AddKit(Kit.Windfall); g.AddKit(Kit.Medicine);
        Check(g.UseKit(1) && g.Bag.Count==3 && g.Bag[0]==Kit.Medicine && g.Bag[1]==Kit.Medicine &&
            g.KitResult.Contains("袋满"),"Full bag consumes first and preserves both existing copies");

        g=new Battle(46,PreviousSingle);
        g.AddKit(Kit.LastStand); g.AddKit(Kit.LastStand); g.AddKit(Kit.Prepared);
        g.Acquire(Treasure.Seal);
        Check(g.UseKit(0) && g.Hand.Count==8 && g.Morale==3 && g.Grain==6,"Last stand");
        Check(g.UseKit(0) && g.Hand.Count==10 && g.Morale==6 && g.Grain==9 && g.NextGrainPenalty==2,"Stack and respect hand limit");
        Check(g.UseKit(0) && g.FormationBonus==6 && g.Guard==0 && g.Play(1) && g.Guard==7,"Prepared boosts formation, not raw guard");
        Play(g,Thunder);
        Next(g);
        Check(g.IsExtraTurn && g.Grain==1 && g.Morale==0 && g.FormationBonus==1 && g.GuardValue==2,"Apply penalty on extra turn");
        Next(g);
        Check(g.Grain==3 && g.Morale==0 && g.NextGrainPenalty==0,"Single penalty turn");

        g=new Battle(47,PreviousSingle);
        g.AddKit(Kit.Retain);
        var opening=g.Hand.ToArray();
        Check(g.UseKit(0) && g.RetainHand,"Retain enabled");
        Next(g);
        Check(!g.RetainHand && g.Hand.Count==10 && g.Discard.Count==0,"Keep hand and draw to cap");
        for(int i=0;i<opening.Length;i++) Check(g.Hand[i]==opening[i],"Preserve hand order");
        Next(g);
        Check(g.Hand.Count==5,"Discard as usual after retention");

        g=new Battle(48,PreviousSingle);
        g.AddKit(Kit.Feint);
        Check(!g.Play(0,g.Boss) && g.UseKit(0) && g.Play(0,g.Boss) && g.Center.Health==6 &&
            g.Boss.Health==38 && g.CanTarget(Charge,g.Boss),"Bypass for the whole turn");
        Next(g);
        Check(g.BossProtected && !g.CanTarget(Strike,g.Boss) && g.CanTarget(Doubt,g.Boss),"Restore protection");

        var c=FollowLeftPath(43,4,"SC33");
        Check(c.Shopping && c.Stock[3].Consumable==Kit.Windfall && c.Buy(3) && c.Continue() &&
            c.Enter(0) && c.Continue() && c.Enter(0) && c.Fight.UseKit(1) &&
            string.Join(",",c.Supplies)=="Retain,Rations,Feint" && c.Fight.UseKit(2) &&
            c.Supplies.Count==2 && RunAction.TryRead(c.ReplayCode,out _,out _),"Carry and replay generated kits");
        var oldShop=FollowLeftPath(6158,3,"SC29");
        Check(oldShop.Stock[9].Tactic==SecondDrum,"Preserve the SC29 shop order");
        c=FollowLeftPath(6158,3,"SC33");
        Check(c.Stock[8].Tactic==FirstDrum,"First Drum remains in the shop");
        CheckShop(c);
        Check(c.Stock.Count==11 && c.Buy(10) && c.Deck[10]==c.Stock[10].Tactic && !c.Buy(10) &&
            c.ReplayCode.EndsWith("BAX") && c.Buy(4) && c.Buy(4) && c.Supplies[1]==c.Supplies[2] &&
            c.Merit==0 && c.Continue() && c.Enter(0) && c.Fight.Deck.Contains(c.Deck[10]) &&
            RunAction.TryRead(c.ReplayCode,out _,out _),"Eleventh stock slot, duplicate kits, deck and replay");
    }

    static void CampChoices()
    {
        var run=FollowLeftPath(55,2,"SC44");
        string start=run.ReplayCode;
        Check(run.AwaitingCamp && run.Health==15 && run.AttackBonus==0 && !run.Continue() &&
            !run.Train(-1) && !run.Train(run.Deck.Count) && !run.Decide(1) && run.ReplayCode==start,
            "Mandatory choice, no automatic morale or invalid training");
        foreach(string invalid in new[]{"C0X","S1X","S00","T0X","T10","T99","T00S0X","S0XT00","T00T00","S0XS0X"})
            Check(!RunAction.TryRead(start+invalid,out _,out _),"Reject camp command "+invalid);
        Check(run.Rest() && run.Health==19 && !run.Train(0) && !run.Rest() && run.Deck.Count==10 &&
            run.Continue() && !run.Rest() && run.Enter(0) && run.Fight.Health==19 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Rest heals four once and carries to the next fight");
        foreach(int seed in new[]{107,249}) {
            run=FollowLeftPath(seed,2,"SC44");
            Check(run.Health==(seed==107?20:19) && run.Rest() && run.Health==20 && run.Continue(),"Cap healing at full");
        }
        run=FollowLeftPath(55,2,"SC44");
        var order=run.DeckDisplayOrder();
        Check(order[0]==0 && order[1]==5 && run.Train(order[1]) && run.ReplayCode==start+"T05" &&
            run.Deck[0]==Strike && run.Deck[5]==Guard && RunAction.TryRead(run.ReplayCode,out _,out _),
            "Second displayed strike removes the second copy by original slot");
        run=FollowLeftPath(55,2,"SC44");
        Check(run.Train(0) && run.Deck.Count==9 && run.Deck[0]==Guard && run.Deck[4]==Strike &&
            !run.Train(0) && !run.Rest() && run.Continue() && !run.Train(0) && run.Enter(0) &&
            run.Fight.Health==15 && Copies(run.Fight,Strike)==1 && RunAction.TryRead(run.ReplayCode,out _,out _),
            "Remove only the selected starter copy and keep wounds");
        run=FollowLeftPath(107,1,"SC44");
        WinFight(run.Fight,true);
        Check(run.Continue(1) && run.Enter(0) && run.Deck.Count==11 && run.Train(10) &&
            run.ReplayCode.EndsWith("T10") && string.Join(",",run.Deck)==string.Join(",",Battle.StarterDeck("SC44")) &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Training can remove a reward beyond the first ten slots");
        run=FollowLeftPath(55,2,"SC43");
        Check(!run.AwaitingCamp && !run.Train(0) && !run.Rest() && run.AttackBonus==1 &&
            run.Continue() && run.Enter(0) && run.Fight.Health==20 && run.Fight.Morale==1 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Legacy barracks and full health");
    }

    static void Campaigns()
    {
        foreach(var code in new[]{"SC3-0-R9X","SC3-0-C0X","SC3-0-R00","SC3-0-R0XR0X","SC2-0-R0X","SC99-0-","SC8-0-H1X","SC7-0-H1X","SC6-0-H2X","SC5-0-B0X","SC4-0-B0X","SC4-0-R0XB0X","SC3-0-B0X"})
            Check(!RunAction.TryRead(code,out _,out _),"Reject "+code);
        var legacy=FollowLeftPath(8,10,"SC4");
        Check(legacy.Merit==190 && legacy.Shopping && legacy.Buy(0) &&
            RunAction.TryRead(legacy.ReplayCode,out _,out _,out var old) && old=="SC4","Prior shop layout");
        Check(RunAction.TryRead("SC5-854-R0XC0X",out _,out _) &&
            !RunAction.TryRead("SC6-854-R0XC0X",out _,out _),"Old training opening, new mandatory fight");
        CheckThreeActs("SC24");
        CheckThreeActs("SC25");
        CheckThreeActs("SC26");
        CheckThreeActs("SC27");
        CheckThreeActs("SC28");
        CheckThreeActs("SC29");
        CheckThreeActs("SC30");
        CheckThreeActs("SC31");
        CheckThreeActs("SC32");
        CheckThreeActs("SC33");
        CheckThreeActs("SC34");
        CheckThreeActs("SC35");
        CheckThreeActs("SC36");
        CheckThreeActs("SC37");
        CheckThreeActs("SC38");
        CheckThreeActs("SC39");
        CheckThreeActs("SC40");
        CheckThreeActs("SC41");
        CheckThreeActs("SC42");
        CheckThreeActs("SC43");
        CheckThreeActs("SC44");
        CheckThreeActs("SC46");
        CheckThreeActs("SC47");
        CheckThreeActs("SC48");
        CheckThreeActs("SC49");
        CheckThreeActs("SC50");
        CheckThreeActs(PreviousCampaign);
    }

    static int Risk(Room room) => room==Room.Elite ? 4 : room==Room.Skirmish ? 3 :
        room==Room.Mystery ? 2 : room==Room.Quartermaster ? 1 : 0;

    static void CheckThreeActs(string rules,int sampleSize=0)
    {
        bool stories=Campaign.HasStoryChapters(rules);
        var routedSeen=new bool[Campaign.Acts+1,2];
        bool mysteryRouted=false;
        var seen=new bool[Campaign.Acts+1,15,5];
        var loss=PackElite(14,"SC17");
        loss.EndRound();
        loss.EndRound();
        Check(loss.State==Phase.Overrun && RunAction.TryRead(loss.ReplayCode,out _,out _) &&
            !RunAction.TryRead(loss.ReplayCode+"C0X",out _,out _),"Defeat cannot be bypassed in replay");
        var selections=new System.Collections.Generic.HashSet<int>();
        var drawn=new System.Collections.Generic.HashSet<string>();
        int completed=0, secondAct=0, thirdAct=0;
        // This route skips all card rewards. More scouts now escape before the deck can clear them.
        // Carrying damage between rooms makes the starter-only route much harder.
        // One charge per deck means the starter-only route needs more seeds to reach 1,000 victories.
        int attempts=Campaign.HasShopUnlocks(rules) || rules=="SC48" || rules=="SC47"?140000:Campaign.HasExpandedDeck(rules)?64000:Campaign.HasCampChoices(rules)?24000:
            Campaign.HasEnemyHealthFloor(rules)?4000:3000;
        for(int k=0;sampleSize>0 ? k<sampleSize : k<attempts && completed<1000;k++) {
            int seed=k==0?int.MaxValue:k-1;
            var run=new Campaign(seed,rules);
            // Check draws before fighting. Conditioning on wins excludes rare losses
            // such as hard consecutive bosses after the northern expedition.
            if((Campaign.HasProfessions(rules) || rules=="SC51" || rules=="SC50") && k<3000) {
                drawn.Add(string.Join(",",run.Chapters));
                Check(!(run.Chapters[1]==Campaign.Chapter.Tumu && run.Chapters[2]==Campaign.Chapter.Bitiguan),"No two Ming chapters");
                if(run.Chapters[2]==Campaign.Chapter.Bitiguan) Check(Campaign.HasProfessions(rules) || rules=="SC51","New chapter from SC51");
            }
            int merit=0, lastChapter=0, selected=0, rooms=0, deckSize=run.Deck.Count;
            bool firstOrdinaryMystery=true;
            for(int act=1;act<=3 && run.Fight?.State!=Phase.Overrun && run.Fight?.State!=Phase.Escaped;act++) {
                string lastSmall=null,lastElite=null;
                if(stories) {
                    int chapter=run.Changping?1:run.Yian?2:run.Mobei || run.Wujiang?3:run.Xiangfan || run.Yiling?4:run.Jieting?5:run.Tongguan || run.Yongwang?6:run.NorthernExpedition?7:run.Tumu?8:run.Bitiguan?9:0;
                    if(!Campaign.HasProfessions(rules) && rules!="SC51" && rules!="SC50" && chapter>6) chapter--;
                    Check(chapter>lastChapter,"Three distinct chapters in chronological order");
                    lastChapter=chapter;
                    selected=selected*10+chapter;
                }
                if(run.Jieting)
                    Check(run.Council && !run.Enter(0) && !run.Continue() && run.Decide(2) && run.Continue(),"Council before route");
                Check(run.Act==act && run.Step==0 && run.OnMap,"New act");
                CheckRoutes(run.Map);
                int barracks=RouteMap.Steps;
                bool storyRoom=run.Yiling || run.Yongwang || run.Wujiang || run.Bitiguan || run.Tongguan || run.Tumu || run.Mobei || run.Yian || run.Changping || run.Jieting || run.NorthernExpedition;
                rooms+=run.Map.BossRow;
                Check(run.Map.BossRow==(storyRoom?17:16),"All regular rooms, extras, then boss");
                Check(run.Map.Width(barracks)==1 && run.Map.At(barracks,0)==Room.Training,"Mandatory barracks");
                Check(storyRoom ? run.Map.HistoricalRow==16 && run.Map.Width(16)==1 && run.Map.At(16,0)==Room.Mystery :
                    !run.Map.HistoricalRow.HasValue,"Mandatory historical room by version");
                if(act==1) {
                    Check(run.Map.Width(1)==3,"Three openings");
                    for(int col=0;col<3;col++) Check(run.CanEnter(col) && run.Map.At(1,col)==Room.Skirmish,
                        "Every first-act opening is a skirmish");
                }
                for(int r=1;r<=14;r++)
                    for(int col=0;col<run.Map.Width(r);col++) seen[act,r,(int)run.Map.At(r,col)]=true;
                if(act==2) secondAct++;
                if(act==3) thirdAct++;
                int bossRow=run.Map.BossRow;
                int orders=0;
                bool doubleBattle=run.Xiangfan && Campaign.HasXiangfanEvents(rules) && seed%2==0;
                for(int row=1;row<=bossRow;row++) {
                    Check(!run.Continue() && !run.Enter(-1) && !run.Enter(4),"Reject invalid moves");
                    int pick=-1;
                    for(int i=0;i<run.Map.Width(row);i++) {
                        if(!run.CanEnter(i)) Check(!run.Enter(i),"Reject disconnected room");
                        else if(Campaign.HasShopUnlocks(rules)) {
                            // Avoid optional elites on the starter-deck route. Lower scores are preferable.
                            if(pick<0 || Risk(run.Map.At(row,i))<Risk(run.Map.At(row,pick))) pick=i;
                        } else if(pick<0 || (seed+row+i)%3==0) pick=i;
                    }
                    int attack=run.AttackBonus, guard=run.GuardBonus, hp=run.Health;
                    bool leaked=run.ScoutPenaltyBattles>0;
                    int provision=run.ProvisionBattles>0?1:0;
                    Room marker=run.Map.At(row,pick);
                    Room priorRoom=run.Current;
                    Check(run.Enter(pick) && run.Row==row && !run.Enter(pick),"Enter once");
                    Check(run.Step==(row==bossRow?15:Math.Min(row,14)),"No step charged for extra rooms");
                    var fight=run.Fight;
                    Check(run.Map.At(row,pick)==marker,"Map markers stay unchanged");
                    if(Campaign.HasEncounterPacing(rules)) {
                        if(marker==Room.Mystery && !run.HistoricalEvent && run.CurrentRescue==YilingTeam.None && firstOrdinaryMystery) {
                            Check(run.AwaitingVisit,"First regular mystery must be an event");
                            firstOrdinaryMystery=false;
                        }
                        Check(act>1 || row>4 || run.Current!=Room.Elite,"No hidden or visible early elite");
                        if(act==1 && Campaign.HasRouteChoices(rules) && run.Current==Room.Elite)
                            Check(run.Map.CanAvoidElite(row,pick) && (priorRoom!=Room.Elite || marker==Room.Elite),
                                "No surprise or forced consecutive elite");
                        if(run.Current==Room.Skirmish) {
                            string key=EncounterKey(fight);
                            Check(key!=lastSmall,"Consecutive skirmish "+key);
                            lastSmall=key;
                        } else if(run.Current==Room.Elite) {
                            string key=EncounterKey(fight);
                            Check(key!=lastElite,"Consecutive elite "+key);
                            lastElite=key;
                        }
                    }
                    if(marker==Room.Mystery && !run.HistoricalEvent)
                        Check(run.Current==Room.Mystery ? fight==null : fight!=null &&
                            (run.Current==Room.Skirmish || run.Current==Room.Elite),"Mystery resolves in place");
                    else Check(run.Current==marker,"Fixed rooms never reroll");
                    Check(run.Merit==merit && run.Reward==0,"No funds on entry");
                    if(run.Shopping) {
                        CheckShop(run);
                        Check(run.AttackBonus==attack && run.GuardBonus==guard && !run.OnMap,"Shop preserves boosts");
                    } else if(run.Decision!=XiangfanEvent.None) {
                        int answer=run.Decision==XiangfanEvent.Garrison?2:1;
                        Check(run.Xiangfan && fight==null && run.Decide(doubleBattle?answer:3-answer) &&
                            run.AttackBonus==attack && run.GuardBonus==guard,"Hidden order preserves bonuses");
                        orders++;
                    } else if(run.Bitiguan && row==16) {
                        Check(run.Decide(2),"Escort with infantry");
                    } else if(run.Tongguan && row==16) {
                        Check(run.Decide(1),"Hold Tongguan");
                    } else if(run.Tumu && row==16) {
                        Check(run.Decide(1),"Guard the emperor");
                    } else if((run.Yiling || run.Yongwang) && row==16) {
                        Check(run.HistoricalEvent && !run.AwaitingDecision && !run.Decide(1),"No decision at the river");
                    } else if(run.Wujiang && row==16) {
                        Check(run.Decide(1),"Fight beside Xiang Yu");
                    } else if(run.Mobei && row==16) {
                        Check(run.Decide(1),"Ride ahead of the column");
                        merit+=100;
                    } else if(run.Yian && row==16) {
                        int order=seed%3+1;
                        if(order==2 && merit<Campaign.UniteCost) {
                            string before=run.ReplayCode;
                            Check(!run.Decide(2) && run.ReplayCode==before && run.AwaitingDecision,"Cannot afford to unite");
                            order=3;
                        }
                        Check(run.Decide(order),"Choose Yian route");
                        merit+=order==3?100:order==2?-Campaign.UniteCost:0;
                    } else if(run.Changping && row==16) {
                        bool accept=seed%2==0;
                        Check(run.AwaitingDecision && (Campaign.HasCampChoices(rules)?attack==0:attack>=1) && run.Decide(accept?1:2) &&
                            run.AttackBonus==attack && run.GuardBonus==guard,"Preserve barracks bonus");
                        if(accept) merit=Math.Max(0,merit-200);
                    } else if(storyRoom && row==16) {
                        bool keepsWhistle=run.Owns(Treasure.RavenWhistle);
                        Check(run.HistoricalEvent && !run.Continue() && run.Decide(2) && !run.Decide(1),"City or resist");
                        if(run.NorthernExpedition) {
                            merit=0;
                            deckSize+=3;
                            Check(run.LosableCount==0 && run.Owns(Treasure.RavenWhistle)==keepsWhistle && run.Deck.Count==deckSize,"Resist clears ordinary inventory, adds three cards");
                        }
                    } else if(run.Current==Room.Mystery) {
                        if(run.AwaitingVisit) {
                            var kind=run.Visit.Kind;
                            int index=kind==Campaign.RoadKind.Fire ? 2 : kind==Campaign.RoadKind.Station ? 1 :
                                kind==Campaign.RoadKind.Tomb || kind==Campaign.RoadKind.Doctor ||
                                kind==Campaign.RoadKind.EmptySeat || kind==Campaign.RoadKind.Rearguard ? 0 : run.Visit.Options.Count-1;
                            Check(!run.Continue() && run.ChooseVisit(index) && !run.AwaitingVisit,"Resolve road event");
                            if(run.PairedRescues && (kind==Campaign.RoadKind.YilingSupply || kind==Campaign.RoadKind.YilingBoats)) merit+=30;
                            if(kind==Campaign.RoadKind.Baidi && run.YilingEnding=="六旗破吴") merit+=50;
                            if(kind==Campaign.RoadKind.Jiangdong) merit+=100; // Borrow provisions.
                        }
                        Check(run.EventText!=null && run.AttackBonus==attack && run.GuardBonus==guard,"Preserve battle boosts");
                    } else if(run.AwaitingCamp) {
                        int health=run.Health;
                        Check(!run.Continue() && run.Rest() && run.Health==Math.Min(health+run.HealthLimit/5,run.HealthLimit) &&
                            run.AttackBonus==attack && run.GuardBonus==guard,"Rest once without a boost");
                    } else if(fight==null) {
                        Check(run.EventText!=null && run.AttackBonus+run.GuardBonus==attack+guard+1,"Room bonus");
                    } else {
                        if(fight.Routed) {
                            int count=0;
                            foreach(var unit in fight.Enemies) if(unit.Alive) {
                                count++;
                                Check(unit.IsRouted && (unit.Attacking!=unit.SpreadingRumor),"Exactly one intent");
                            }
                            Check(run.Current==Room.Skirmish && fight.Leaderless && fight.Center.Alive &&
                                (count==1 || count==2),"One or two routed soldiers in skirmishes only");
                            routedSeen[act,count-1]=true;
                            mysteryRouted|=marker==Room.Mystery;
                        }
                        Check(!fight.ZhaoTroops || (run.Changping && run.Current==Room.Skirmish),"Changping skirmishes only");
                        Check(fight.Health==hp && !run.Continue() && fight.Morale==attack+(fight.EmperorPresent?2:0)-(fight.DefendingCamp?(Campaign.HasSc84Balance(rules)?1:3):0)+(run.Owns(Treasure.Bow)?1:0)+(run.Owns(Treasure.VanguardDrum)?1:0) &&
                            fight.ScoutPenalty==leaked && fight.FormationBonus==guard+run.PermanentFormation-(leaked?1:0)+(run.Owns(Treasure.Seal)?1:0)+(run.Owns(Treasure.FormationChart)?1:0) &&
                            fight.Distance==(run.Owns(Treasure.Saddle)?1:0)+(fight.GuardLocked?3:fight.LegacyBiti?1:0)+
                                (run.Owns(Treasure.RedHare) && (run.Owns(Treasure.Saddle) || fight.GuardLocked) ? 3 : 0) &&
                            fight.Bag.Count==run.Supplies.Count &&
                            fight.Grain==(run.Owns(Treasure.SupplyCart)?5:3)+provision &&
                            fight.Hand.Count==(run.Owns(Treasure.SixTeachings)?7:5),"Opening equipment and bonuses");
                        if(row==bossRow && run.Wujiang) Check(fight.Wujiang && fight.Leaderless && fight.Center.Name=="夺舟校尉" && run.BossName=="灌婴","Two-stage boss");
                        else if(row==bossRow) Check(fight.Boss.Name==(run.Yiling?"陆逊":run.Yongwang?"永王李璘":run.Bitiguan?"小早川隆景":run.Tongguan?"崔乾祐":run.Tumu?"也先":run.Mobei?"左贤王":run.Yian?"李牧":run.Changping?(seed%2==0?"赵括":"廉颇"):run.Xiangfan?(doubleBattle?"徐晃":"吕蒙"):run.Jieting?"张郃":run.NorthernExpedition?"金兀术":act==2?"副将":"张郃"),"Act boss");
                        if(row==bossRow && run.Xiangfan && Campaign.HasXiangfanEvents(rules))
                            Check(orders>=2 && orders<=3,"Hidden decisions on played route");
                        PlayFight(fight,true);
                        if(row==bossRow && doubleBattle && fight.State==Phase.Held) {
                            Check(run.Deck.Count==deckSize && run.Continue() && run.Fight.Boss.Name=="吕蒙" &&
                                !run.OnMap && run.Row==bossRow && run.Fight.Health==(Campaign.HasCampChoices(rules)?fight.Health:20),
                                "Second battle stays on the boss step with versioned health");
                            fight=run.Fight;
                            PlayFight(fight,true);
                        }
                        if(fight.EarnsRewards) CheckDrops(run);
                        if(!fight.EarnsRewards) {
                            Check(!run.Continue(1) && (fight.State==Phase.Escaped || !run.Continue()) && run.Reward==0 && run.CardRewards.Count==0 &&
                                run.DroppedTreasures.Count==0 && !run.DroppedKit.HasValue &&
                                RunAction.TryRead(run.ReplayCode,out _,out _),"Replay defeat without loot");
                            break;
                        }
                    }
                    int reward=run.Current==Room.Skirmish?20:run.Current==Room.Elite || ((fight?.DefendingCamp==true || fight?.GuardingPass==true) && !fight.Boss.Alive)?50:0;
                    if(fight!=null) {
                        if(fight.ScoutPursuit) reward=fight.ScoutEscapes==0 ? (fight.ScoutTeams==3 ? 30 : 25) : fight.ScoutKills*10;
                        if(fight.Special==Shachang.Encounter.Chieftain || fight.RescuedMing) reward+=20;
                        if(fight.SuppliesTaken && fight.Round>4) reward-=10;
                    }
                    merit+=reward;
                    Check(run.Merit==merit && run.Reward==reward,"Victory reward at settlement");
                    bool end=act==3 && row==bossRow;
                    bool wasElite=run.Current==Room.Elite;
                    Check(run.Complete==end && run.CardRewards.Count==(fight==null || ((run.Yiling && ((end && !run.SevenChargesReward) || fight.Withdrew) || run.Yongwang || run.Bitiguan || run.Tumu || run.Jieting || run.Xiangfan || (run.Tongguan && end)) && row==bossRow)?0:wasElite && fight.Treasures.Contains(Treasure.Warrant)?5:4),"Only eligible victories offer cards");
                    foreach(var card in run.CardRewards) {
                        Check(card!=Flood,"No random Flood reward without a prior unlock");
                        if(Campaign.HasTianRewards(rules) && run.Current!=Room.Boss)
                            Check(Battle.RankOf(card)!=CardRank.Tian,"No random Tian cards before the boss");
                    }
                    if(run.Xiangfan && row==bossRow && (doubleBattle || rules=="SC34")) {
                        deckSize++;
                        Check(run.Deck.Count==deckSize && run.Deck[deckSize-1]==Flood && !run.Continue(1),
                            "Defeating Lu Meng adds exactly one permanent card, even on repeated settlement");
                    }
                    if(run.Changping && row==bossRow) {
                        var first=run.CardRewards[0];
                        bool paperStrategy=Campaign.HasArmyDrums(rules) || rules=="SC32" || rules=="SC31" || rules=="SC30" || rules=="SC29";
                        Check((first==PaperStrategy)==(paperStrategy && run.StratagemAccepted==true) &&
                            (first==Stronghold)==((paperStrategy || rules=="SC28") && run.StratagemAccepted==false),
                            "Exclusive rewards follow the chosen commander and replay version");
                    }
                    if(end && run.CardRewards.Count==0) {
                        Check((run.Yiling || run.Yongwang || run.Bitiguan || run.Tumu || run.Jieting || run.Xiangfan || run.Tongguan) && !run.Continue() && !run.Continue(1),"Final story chapter ends without a reward prompt");
                        continue;
                    }
                    int choice=end ? k%5 : 0;
                    if(run.SkipBonus && choice==0) merit+=10;
                    Check(run.Continue(choice),"Continue after reward");
                    if(run.AwaitingVisit) {
                        Check(Campaign.HasRelics(rules) && marker==Room.Mystery && wasElite &&
                            run.Visit.Kind==Campaign.RoadKind.Oath && run.Visit.Find.HasValue &&
                            run.Merit==merit && run.GuardBonus==1 && run.ChooseVisit(1) && run.Continue(),
                            "Hidden elite vow after banking, decline");
                    }
                    Check(run.Complete==end && run.OnMap==(!end && !run.Council) && run.CardRewards.Count==0 &&
                        run.Deck.Count==deckSize+(choice==0?0:1),"Skip or take final card without starting a fourth act");
                    Check(run.DroppedTreasures.Count==0 && !run.DroppedKit.HasValue && !run.KitOverflow,"Clear drop display");
                    if(wasElite) Check(run.GuardBonus==1,"Elite reward includes formation");
                    Check(!run.Continue() && run.Merit==merit,"No double payment");
                }
            }
            if(run.Fight?.State==Phase.Overrun || run.Fight?.State==Phase.Escaped) continue;
            completed++;
            if(selections.Add(selected) && Campaign.HasProfessions(rules)) Console.WriteLine($"Route {selected} at seed {seed} ({completed})");
            Check(!run.Enter(0) && RunAction.TryRead(run.ReplayCode,out int parsed,out var actions,out string version)
                && parsed==seed && version==rules && Array.FindAll(actions,a=>a.Kind=='R').Length==rooms,"Three-act replay");
        }
        if(sampleSize>0) {
            Console.WriteLine($"{rules} starts={sampleSize} act2={secondAct} act3={thirdAct} wins={completed}");
            // Keep the benchmark unconditioned. The starter-only bot can lose all 1,000 runs.
            // Verify an additional complete run separately, without counting it in the sample.
            if(Campaign.HasRandomOpening(rules)) {
                CheckOpeningVictory(rules);
            } else Check(completed>0,"At least one complete campaign replay");
            return;
        }
        if(Campaign.HasProfessions(rules) || rules=="SC51") Check(drawn.Count==(Campaign.HasYiling(rules)?152:Campaign.HasYongwang(rules)?120:rules=="SC72"?88:63) &&
            selections.Contains(139) && selections.Contains(479),
            "All chapter draws and Bitiguan victories after early and late eras");
        else if(rules=="SC50") Check(drawn.Count==44,"All 44 era combinations");
        else if(rules=="SC49") Check(selections.SetEquals(new[]{134,135,136,146,156,234,235,236,246,256,346,356,
            137,147,157,167,237,247,257,267,347,357,367,467,567}),"All twenty-five era combinations");
        else if(rules=="SC48") Check(selections.SetEquals(new[]{134,135,136,146,156,234,235,236,246,256,346,356}),"All twelve era combinations");
        else if(rules=="SC47") Check(selections.SetEquals(new[]{146,156,246,256}),"One chapter per era");
        else if(Campaign.HasRandomChapters(rules))
            Check(selections.SetEquals(new[]{145,146,156,456}),"All four chronological selections reached");
        else if(stories) Check(selections.SetEquals(new[]{156}),"Legacy campaigns retain their original chapters");
        Check(completed==1000,"One thousand complete three-act replays, plus losses: "+completed);
        Check(mysteryRouted,"Mystery skirmishes allow routed soldiers");
        for(int act=1;act<=Campaign.Acts;act++)
            Check(routedSeen[act,0] && routedSeen[act,1],"Both routed formations in each act");
        for(int act=1;act<=Campaign.Acts;act++)
            for(int r=act==1?2:1;r<=14;r++)
                for(int i=0;i<5;i++) Check(seen[act,r,i],"All five types on random rows");
    }

    static Campaign ReachDefense(bool support,int seed)
    {
        var run=FollowLeftPath(seed,16,"SC33");
        Check(run.Decide(1) && run.Continue() && run.Enter(0),"Changping to council");
        WinFight(run.Fight,true);
        int choice=0;
        if(support)
            for(int i=0;i<run.CardRewards.Count;i++)
                if(run.CardRewards[i]>Charge) { choice=i+1; break; }
        Check(run.Continue(choice) && run.Council && !run.CanEnter(0) && !run.Continue(),"Council is mandatory");
        Check(run.Decide(support?1:2) && !run.Decide(1) && run.Owns(Treasure.FeatherFan)==support &&
            run.Continue() && run.Step==0,"Council fan and no step");
        for(int row=1;row<=16;row++) {
            Check(run.Enter(0),"March to defense");
            if(run.HistoricalEvent) break;
            if(run.Fight!=null) WinFight(run.Fight,true);
            Check(run.Continue(),"Continue to defense");
        }
        Check(run.Jieting && run.AwaitingDecision && !run.Continue(),"Stop at defense");
        return run;
    }

    static void History()
    {
        var run=ReachDefense(true,3);
        int merit=run.Merit, equipment=run.Equipment.Count, attack=run.AttackBonus;
        string pending=run.ReplayCode;
        Check(!run.Decide(2) && run.ReplayCode==pending && !RunAction.TryRead(pending+"H2X",out _,out _),
            "Support locks out the city even in replays");
        Check(run.Decide(1) && run.Continue() && run.Enter(0),"Take summit");
        var g=run.Fight;
        Check(g.CutOff && g.Morale==attack+(run.Owns(Treasure.Bow)?1:0)+(run.Owns(Treasure.VanguardDrum)?1:0)-5 &&
            g.Grain==(run.Owns(Treasure.SupplyCart)?3:1),"Cut off modifiers combine with opening bonuses");
        for(int round=1;round<=8;round++) {
            Check(g.Round==round && g.State==Phase.Command && (round==1 || g.TurnGrain==1),"No early retreat");
            while(g.Play(g.Hand.IndexOf(Guard))) {}
            while(g.Play(g.Hand.IndexOf(Cavalry))) {}
            g.EndRound();
        }
        Check(g.HeldSummit && g.Health>0 && g.Round==8 && g.Boss.Alive && run.CardRewards.Count==0 &&
            run.Reward==0 && run.Merit==merit && run.DroppedTreasures.Count==0 && !run.DroppedKit.HasValue,
            "Survival is not a kill or a reward");
        run.VictoryRewards();
        Check(run.Equipment.Count==equipment-1 && run.Deck.Count==10 && run.Deck[9]==Charge &&
            !run.Continue(1) && run.Continue() && run.NorthernExpedition &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Pay exactly once and proceed");
        // With no eligible item or card there is no fallback loss.
        var bare=ReachDefense(false,2);
        Check(bare.Decide(1) && bare.Continue() && bare.Enter(0),"Dissent can also choose summit");
        g=bare.Fight;
        Check(bare.Equipment.Count==0 && bare.Deck.Count==10,"Empty candidate pools");
        for(int round=1;round<=8;round++) {
            foreach(var enemy in g.Enemies) enemy.Doubt=true;
            if(round==8) {
                Play(g,Thunder);
                g.EndRound();
                Check(g.Round==8 && g.State==Phase.Command && g.IsExtraTurn,"Extra player action cannot end siege");
                foreach(var enemy in g.Enemies) enemy.Doubt=true;
            }
            g.EndRound();
        }
        Check(g.HeldSummit && bare.Deck.Count==10 && bare.Equipment.Count==0,"Starter cards protected");
        var lost=ReachDefense(true,3);
        Check(lost.Decide(1) && lost.Continue() && lost.Enter(0),"Reach lethal siege");
        g=lost.Fight;
        for(int round=1;round<=7;round++) {
            foreach(var enemy in g.Enemies) enemy.Doubt=true;
            g.EndRound();
        }
        g.Boss.Morale=100;
        g.EndRound();
        Check(g.State==Phase.Overrun && !lost.Continue() && lost.Equipment.Count==equipment && lost.Deck.Count==11,
            "Last attack beats survival, no retreat cost");

        foreach(int decision in new[]{1,2}) {
            run=ReachDefense(false,7);
            Check(run.Decide(2) && run.Continue() && run.Enter(0),"Choose city");
            g=run.Fight;
            Check(g.ZhangHe && !g.CutOff && g.Boss.Name=="张郃" && g.Enemies[1].Name=="虎豹骑","City army");
            WinFight(g,true);
            Check(!g.Boss.Alive && run.CardRewards.Count==0 && run.Continue(),"No placeholder rewards for Zhang He");
            for(int row=1;row<=16;row++) {
                Check(run.Enter(0),"Advance north");
                if(run.HistoricalEvent) break;
                if(run.Fight!=null) WinFight(run.Fight,true);
                Check(run.Continue(),"Continue north");
            }
            merit=run.Merit;
            equipment=run.Equipment.Count;
            int kits=run.Supplies.Count;
            Check(merit>0 && equipment>0 && run.Decide(decision) && !run.Decide(1) &&
                run.Supplies.Count==kits && run.Continue(),"Resolve edict once, preserve kits");
            if(decision==1) {
                Check(run.Complete && run.ClearedActs==Campaign.Acts && run.Recalled && run.Fight==null && !run.Enter(0) && !run.Continue() &&
                    run.Merit==merit && run.Equipment.Count==equipment && run.Deck.Count==10 &&
                    !RunAction.TryRead(run.ReplayCode+"R0X",out _,out _),"Skip boss and close timeline");
            } else {
                Check(run.Merit==0 && run.Equipment.Count==0 && run.Deck.Count==13 &&
                    run.Enter(0) && run.Fight.Boss.Name=="金兀术" && Copies(run.Fight,Fury)==3,"Resist and face Jin");
            }
            Check(RunAction.TryRead(run.ReplayCode,out _,out _),"Edict replays");
        }

        g=new Battle(3,PreviousSingle);
        Play(g,Fury);
        Play(g,Fury);
        Play(g,Charge,g.Center);
        Check(g.FuryStacks==2 && g.Damage(2)==8 && g.Damage(2)==8,"Zero damage and previews preserve fury");
        g.EndRound();
        g.ChangeMorale(1);
        Play(g,Fury);
        Check(g.Damage(2)==24,"Three stacks multiply after morale across turns");
        Play(g,Strike,g.Center);
        Check(!g.Center.Alive && g.FuryStacks==0 && g.Damage(2)==3,"Consume once");
        g=new Battle(4,PreviousSingle);
        g.Riders.Add(new Rider { Life=3, Elite=true });
        Play(g,Retreat);
        Play(g,Fury);
        Play(g,Elite,g.Center);
        Check(g.Center.Health==0 && g.LastRiderDamage==6 && g.FuryStacks==0,"Elite attacks use fury once");
        g=new Battle(2,PreviousSingle);
        Play(g,Retreat);
        Play(g,Cavalry);
        Play(g,Fury);
        foreach(var enemy in g.Enemies) enemy.Doubt=true;
        g.EndRound();
        Check(g.FuryStacks==0 && g.LastRiderDamage==2,"Opening cavalry can consume fury");
    }

    static void ChangpingBalance()
    {
        foreach(string plan in new[]{"pass", "guard", "guard + cavalry + strike"}) {
            int wins=0, provoked=0, axeWins=0, drew=0;
            for(int seed=0,samples=0;samples<1000;seed++) {
                var run=FollowLeftPath(seed,16,allowDefeat:true);
                if(run==null || !run.Changping) continue;
                samples++;
                Check(run.Decide(2) && run.Continue() && run.Enter(0),"Decline and fight");
                var g=run.Fight;
                bool seen=false;
                while(g.State==Phase.Command && g.Round<=100) {
                    seen|=g.Hand.Contains(Qingye);
                    if(plan!="pass") g.Play(g.Hand.IndexOf(Guard));
                    if(plan=="guard + cavalry + strike") {
                        g.Play(g.Hand.IndexOf(Cavalry));
                        g.Play(g.Hand.IndexOf(Strike),g.Center.Alive?g.Center:g.Boss);
                    }
                    g.EndRound();
                }
                if(seen) drew++;
                if(g.State==Phase.Held) wins++;
                if(!g.Boss.Fortifying) {
                    provoked++;
                    if(g.State==Phase.Held) axeWins++;
                }
            }
            Console.WriteLine($"{plan}: {wins}/1000 wins, {provoked} provoked ({axeWins} wins), {drew} drew Qingye");
        }
    }

    static void LeadChargeChecks()
    {
        var g=new Battle(2,PreviousCampaign);
        g.Center.Health=0;
        g.Hand.Add(LeadCharge);
        Check(!Battle.NeedsTarget(LeadCharge) && g.Play(g.Hand.Count-1) && g.Grain==1 &&
            g.Morale==2 && g.Damage(2)==4 && g.Discard.Contains(LeadCharge),"Lead Charge grants morale for two grain");
        g.Hand.Add(LeadCharge);
        Check(!g.Play(g.Hand.Count-1) && g.Morale==2,"Cannot afford a second Lead Charge");
        Play(g,Cavalry);
        Play(g,Elite);
        Check(g.LastRiderDamage==4 && g.Boss.Morale==0,"Both rider hits benefit without affecting opponents");
        Next(g);
        Check(g.Morale==0,"Lead Charge expires before the next turn");
        g=new Battle(3,PreviousSingle);
        Play(g,Drum); Play(g,LeadCharge); Play(g,LeadCharge);
        Check(g.Morale==5,"Lead Charge stacks with itself and Drum");
        Play(g,Thunder); Next(g);
        Check(g.IsExtraTurn && g.Morale==1,"Only Drum survives into the extra turn");
        Check(RunAction.TryRead("SC36-337-R0XP3XP30C3XR0XE0XP4X",out _,out _),"Replay picking and playing Lead Charge");
        var old=FollowLeftPath(28,1,"SC35");
        WinFight(old.Fight);
        Check(string.Join(",",old.CardRewards)=="Cavalry,Draw,Scout,Thunder","SC35 keeps the original reward pool");
    }

    static void LongRaidChecks()
    {
        var g=new Battle(2,PreviousCampaign);
        Play(g,Wind);
        Play(g,LongRaid);
        Check(!Battle.NeedsTarget(LongRaid) && g.Distance==0 && !g.GainedDistance && g.CounterBase==1 &&
            g.Grain==1 && g.Discard.Contains(LongRaid),"Zero distance stays zero, no wind or counter trigger");
        Play(g,Retreat); Next(g);
        Check(g.Distance==2 && !g.GainedDistance && g.DistanceAfterGain(g.Distance)==5,"Preview one wind bonus");
        Play(g,LongRaid);
        Check(g.Distance==5 && g.GainedDistance && g.CounterBase==3,"Raid triggers Counter and Wind once");
        g=new Battle(3,PreviousCampaign);
        Play(g,Dust); Play(g,LongRaid);
        Check(g.Distance==6 && g.Grain==1 && g.PreviewAttack(Charge,g.Center)==18,"Double current distance");
        Play(g,Cavalry);
        Check(g.PreviewAttack(MassCharge,g.Center)==24,"Raid boosts both charge and cavalry");
        Play(g,Charge);
        Check(g.Distance==0 && !g.Center.Alive,"Charge spends doubled distance");
        g=new Battle(4,PreviousCampaign);
        Play(g,Retreat);
        for(int i=0;i<32;i++) Play(g,LongRaid);
        g.ChangeMorale(2);
        Play(g,Cavalry); Play(g,Tiger);
        Check(g.Distance==int.MaxValue && g.PreviewAttack(Charge,g.Center)==int.MaxValue &&
            g.PreviewAttack(Elite,g.Center)==int.MaxValue,"Repeated raids cannot overflow damage or distance");
        Check(RunAction.TryRead("SC37-467-R0XP3XP30C4XR0XE0XP3XP0X",out _,out _),"Raid reward, draw and replay");
    }

    static void HandValues()
    {
        void Sources(Battle.HandValue value,int expected,params (string name,int delta)[] rows) {
            Check(value.Value==expected && value.Changes.Count==rows.Length,"Source total "+value.Stat+" "+value.Value);
            int sum=value.Basis;
            for(int i=0;i<rows.Length;i++) {
                Check(rows[i]==value.Changes[i],"Source "+i+" "+value.Changes[i]+" expected "+rows[i]);
                sum+=rows[i].delta;
            }
            Check(sum==expected,"Source sum "+value.Stat);
        }
        var g=new Battle(1);
        g.Acquire(Treasure.RedHare);
        var distance=new Battle.HandValue("距离",1);
        Check(g.DistanceAfterGain(1,distance)==4 && g.Distance==0,"Read-only gain");
        Sources(distance,4,("赤兔马",3));
        Play(g,Wind);
        distance=new Battle.HandValue("距离",1);
        Check(g.DistanceAfterGain(1,distance)==5,"Stacked gain");
        Sources(distance,5,("其疾如风",1),("赤兔马",3));
        Play(g,Retreat);
        distance=new Battle.HandValue("距离",1);
        Check(g.Distance==5 && g.DistanceAfterGain(1,distance)==7,"One-time gain shared across cards");
        Sources(distance,2,("其疾如风",1));
        g.ChangeFormationBonus(-3);
        Sources(g.ExplainHandValue(Guard,"防御",20,g.GuardValue),0,("阵势",-20));
        g.ChangeMorale(1);
        Play(g,Fury);
        g.Status.Weaken(1);
        Sources(g.ExplainHandValue(Counter,"伤害",20,g.Damage(g.CounterBase)),60,
            ("回马枪",30),("士气",10),("怒发冲冠",60),("力竭",-60));
        g.SwordHits(SwordStrike,null,out int first,out int later);
        Sources(g.ExplainHandValue(SwordStrike,"首击伤害",10,first),16,("士气",5),("力竭",-7),("怒发冲冠",8));
        Sources(g.ExplainHandValue(SwordStrike,"后续伤害",10,later,first),7,("士气",5),("力竭",-8));
        var run=new Campaign(1,Campaign.Version,0,StarterSet.Archer);
        Check(run.Enter(0),"Bow preview");
        g=run.Fight;
        g.Acquire(Treasure.ThumbRing);
        Play(g,CarvedBow);
        var power=new Battle.HandValue("弓力",3);
        Check(g.PowerAfterGain(3,power)==8 && g.BowPower==0,"Preview does not consume ring");
        Sources(power,8,("扳指",1),("力挽雕弓",4));
        Play(g,DrawString);
        power=new Battle.HandValue("弓力",3);
        Check(g.PowerAfterGain(3,power)==10 && g.BowPower==8,"Power limit");
        Sources(power,2,("力挽雕弓",3),("弓力上限",-4));
        Sources(g.ExplainHandValue(CloudPiercer,"伤害",30,g.ArrowDamage(CloudPiercer)),190,("弓力",160));
        Console.WriteLine("PASS hand value sources, shared gains, bow limit, defense floor and multi-hit rounding");
    }

    static void CardBonuses()
    {
        var g=new Battle(1,PreviousSingle);
        g.ChangeMorale(2);
        Check(g.Damage(g.CounterBase)==3 && !g.BonusActive(Counter),"Morale alone cannot trigger Counter");
        g.ChangeMorale(-3);
        Play(g,Retreat);
        Check(g.BonusActive(Counter) && g.CounterBase==3 && g.Damage(g.CounterBase)==2,
            "Counter bonus is independent of final damage");
        Play(g,Charge);
        Check(g.Distance==0 && g.BonusActive(Counter),"Spending distance preserves the bonus");
        Next(g);
        Check(!g.BonusActive(Counter),"Bonus clears on the next turn");
        g=new Battle(1,PreviousSingle);
        Play(g,Wind);
        Check(g.BonusActive(Retreat) && g.BonusActive(Dust) && !g.BonusActive(LongRaid) &&
            !g.BonusActive(Strike),"Only cards receiving an actual wind bonus");
        g.AddKit(Kit.Smoke);
        g.UseKit(0);
        Check(g.BonusActive(LongRaid) && g.BonusActive(Counter),"Kit activates hand bonuses");
        Play(g,Thunder);
        Next(g);
        Check(!g.BonusActive(Counter) && g.BonusActive(LongRaid),"Extra turn resets only turn bonuses");
        g.Acquire(Treasure.Saddle);
        Next(g);
        Check(g.BonusActive(Counter),"Saddle activates newly drawn cards");
        Check(RunAction.TryRead("SC37-259-R0XP3XP30C2XR0XE0XP1XP30",out _,out _),"Replay a triggered Counter");
    }

    static void EnemyHealthFloor()
    {
        for(int act=1;act<=Campaign.Acts;act++)
            foreach(var room in new[]{Room.Skirmish,Room.Elite,Room.Boss})
                for(int seed=0;seed<100;seed++) {
                    // Compare against the same shuffle length to isolate the original health change.
                    var fight=new Battle(seed,"SC44",new RunRandom(seed),new System.Text.StringBuilder(),room,act);
                    var current=new Battle(seed,Campaign.Version,new RunRandom(seed),new System.Text.StringBuilder(),room,act);
                    foreach(var unit in current.Enemies) if(unit.Alive)
                        Check(unit.Health>Battle.StrikeDamage,"Minimum health after the expanded starter shuffle");
                    var old=new Battle(seed,"SC37",new RunRandom(seed),new System.Text.StringBuilder(),room,act);
                    foreach(var unit in fight.Enemies) {
                        var prior=old.Enemies[(int)unit.Slot];
                        int hp=prior.Alive?Math.Max(prior.MaxHealth,3):0;
                        Check(unit.Name==prior.Name && unit.Health==hp && unit.MaxHealth==hp,
                            "Keep formation, empty slots and existing higher HP");
                    }
                }
        foreach(int seed in new[]{0,1,10,69}) {
            var battle=FollowLeftPath(seed,1,"SC44").Fight;
            var old=FollowLeftPath(seed,1,"SC37").Fight;
            Check(battle.Marauders || battle.Bandits || battle.ZhaoScouts,"Low-health encounter fixture");
            foreach(var enemy in battle.Enemies) if(enemy.Alive)
                Check(enemy.Health==enemy.MaxHealth && enemy.Health>battle.Damage(battle.StrikePower),
                    "Every opening squad survives one unboosted Strike");
            Check(battle.Play(0,battle.Center) && battle.Center.Health==1 && battle.Center.MaxHealth==3,
                "The minimum applies at spawn only");
            Check(old.Play(0,old.Center) && !old.Center.Alive,"SC37 keeps its original deaths");
        }
        var run=FollowLeftPath(0,1,"SC44");
        var g=run.Fight;
        var first=g.Center;
        Check(g.Play(3) && g.Play(3,first) && !first.Alive,"Retreat and Charge can still kill");
        g.EndRound();
        Check(g.Center!=first && g.Center.Health==3 && g.Center.MaxHealth==3 &&
            RunAction.TryRead(run.ReplayCode,out _,out _),"Reinforcements use the same minimum");
        g.ChangeMorale(1);
        Check(g.Play(g.Hand.IndexOf(Strike),g.Center) && !g.Center.Alive,"Boosted Strike still kills");
    }

    static void CavalrySupport()
    {
        foreach(var card in new[]{CavalryCover,GrainRaid,Courier}) {
            var info=Battle.Cards[(int)card];
            Check(!Battle.NeedsTarget(card) && info.Cost==(card==GrainRaid?0:1) &&
                info.Exhaust==(card==GrainRaid) && !info.Temporary,"Cavalry support cost and lifetime");
        }
        var g=new Battle(62,PreviousCampaign);
        Check(g.CoverGuard==0 && g.RaidGrain==1 && g.CourierDraw==1,"Unboosted support previews");
        g.ChangeFormationBonus(1);
        Play(g,Dust);
        Play(g,LongRaid);
        Play(g,CavalryCover);
        Check(g.Distance==6 && g.Guard==7 && g.Grain==0 && g.Discard.Contains(CavalryCover),
            "Cover scales with distance and formation, keeps distance");
        Next(g);
        Check(g.Distance==6 && g.Guard==0 && !g.BonusActive(GrainRaid),"Only distance persists");
        g.ChangeFormationBonus(-9);
        Play(g,CavalryCover);
        Check(g.Guard==0 && g.Distance==6,"Negative formation cannot remove guard");

        g=new Battle(63,PreviousCampaign);
        Play(g,GrainRaid);
        Check(g.Grain==4 && g.Exhausted.Contains(GrainRaid) && !g.Discard.Contains(GrainRaid),
            "Free raid adds one beyond starting grain and exhausts");
        g=new Battle(64,PreviousCampaign);
        Play(g,Retreat); Play(g,Charge);
        Check(g.Distance==0 && g.Grain==0 && g.BonusActive(GrainRaid),"Gain survives spending distance");
        Play(g,GrainRaid);
        Check(g.Grain==2 && g.Exhausted.Count==1,"Raid at zero grain awards two once");
        g.Draw(Battle.HandLimit);
        Check(!g.Hand.Contains(GrainRaid) && !g.Deck.Contains(GrainRaid),"No exhausted raid on redraw");

        g=new Battle(65,PreviousCampaign);
        Play(g,Courier);
        Check(g.Hand.Count==6 && g.Grain==2 && g.Discard.Contains(Courier),"Draw one without riders");
        Play(g,Cavalry);
        Check(g.BonusActive(Courier) && g.CourierDraw==3,"Fresh cavalry enable Courier");
        Play(g,Courier);
        Check(g.Hand.Count==9 && g.Grain==0,"Draw three immediately");
        g=new Battle(66,PreviousCampaign);
        Play(g,Cavalry); Play(g,Tiger); Play(g,Cavalry);
        Check(g.Riders[0].Elite && g.CourierDraw==3,"Multiple and upgraded squads still give three");
        g.Draw(Battle.HandLimit-1-g.Hand.Count);
        Play(g,Courier);
        Check(g.Hand.Count==Battle.HandLimit,"Courier respects hand limit");
        foreach(var code in new[]{"SC39-5-R0XP3XP30C4XR0XE0XP2XP2X","SC39-5-R0XP3XP30C3XR0XE0XP0XP2X",
            "SC39-567-R0XP3XP30C2XR0XE0XP1XP3X"})
            Check(RunAction.TryRead(code,out _,out _),"Replay support card choice and play");
    }

    static void ChargeSupport()
    {
        foreach(var card in new[]{ReformRanks,Plunder,Regroup}) {
            var info=Battle.Cards[(int)card];
            Check(!Battle.NeedsTarget(card) && info.Cost==(card==Plunder?0:1) &&
                !info.Exhaust && !info.Temporary,"Reusable charge support");
        }
        var g=new Battle(1,PreviousCampaign);
        g.ChangeFormationBonus(1);
        Play(g,ReformRanks);
        Check(g.Guard==3 && g.Distance==0 && !g.GainedDistance,"Reform without charging only guards");
        foreach(var attack in new[]{Charge,MassCharge}) {
            g=new Battle(2,PreviousCampaign);
            Play(g,attack);
            Check(g.BonusActive(ReformRanks) && !g.BonusActive(Plunder),"Zero distance only enables reform");
            g.Hand.Add(Plunder);
            Check(!g.Play(g.Hand.Count-1),"Cannot plunder after a zero-distance charge");
            Play(g,ReformRanks);
            Check(g.Guard==2 && g.Distance==1 && !g.BonusActive(Plunder),"New distance cannot enable plunder retroactively");

            g=new Battle(3,PreviousCampaign);
            Play(g,Wind);
            Play(g,Retreat);
            Next(g);
            Check(!g.GainedDistance && g.Distance==2,"Carry distance into charge turn");
            Play(g,attack);
            Check(g.BonusActive(Plunder) && g.ReformDistance==2 && g.CounterBase==1,"Charge unlocks both effects");
            Play(g,ReformRanks);
            Check(g.Grain==0 && g.Guard==2 && g.Distance==2 && g.CounterBase==3 && g.RaidGrain==2,
                "Wind doubles reform gain and triggers other distance bonuses");
            Play(g,Plunder);
            Check(g.Grain==2 && g.Discard.Contains(Plunder) && !g.BonusActive(Plunder),"Plunder once from zero grain");
            Play(g,Charge,g.Enemies[1]);
            g.Hand.Add(Plunder);
            var before=Snapshot(g);
            Check(!g.Play(g.Hand.Count-1) && Snapshot(g)==before,"Another charge cannot bypass the shared cap");
            Play(g,Thunder);
            Next(g);
            Check(g.IsExtraTurn && !g.ChargedThisTurn && !g.PlunderedThisTurn && !g.SpentDistanceThisTurn &&
                !g.BonusActive(Plunder),"Extra turn resets both the trigger and the limit");
            Play(g,Retreat); Play(g,Charge,g.Enemies[2]); Play(g,Plunder);
            Check(g.Grain==2,"Plunder again on a new turn");
            Next(g);
            Check(!g.ChargedThisTurn && !g.PlunderedThisTurn && !g.SpentDistanceThisTurn,"Normal turn reset");
        }
        g=new Battle(4,PreviousCampaign);
        Check(!g.BonusActive(Regroup),"No retreat to recover");
        Play(g,Regroup);
        Check(g.Hand.Count==7 && g.Discard.Contains(Regroup),"Still draw two without a Retreat");
        g=new Battle(5,PreviousCampaign);
        g.Deck.Clear();
        g.Discard.AddRange(new[]{Strike,Retreat,Guard});
        Check(g.BonusActive(Regroup),"Retreat in discard enables recovery");
        Play(g,Regroup);
        Check(g.Hand.Count==8 && g.Hand[5]==Retreat && g.Deck.Count==0 && g.Discard.Count==1 &&
            g.Discard[0]==Regroup,"Retrieve before shuffling and drawing two");
        g=new Battle(6,PreviousCampaign);
        g.Discard.AddRange(new[]{Retreat,Retreat});
        while(g.Hand.Count<Battle.HandLimit-1) g.Hand.Add(Strike);
        Play(g,Regroup);
        Check(g.Hand.Count==Battle.HandLimit && g.Hand[9]==Retreat && g.Deck.Count==8 &&
            g.Discard.Count==2 && g.Discard[0]==Retreat,"Last hand slot reserved for one Retreat");
        foreach(var code in new[]{"SC40-357-R0XP3XP30C3XR0XP3XE0XP20P2X","SC40-1074-R0XP3XP30C3XR0XE0XP2XP10P1X",
            "SC40-457-R0XP3XP30C4XR0XE0XP2XP2X"})
            Check(RunAction.TryRead(code,out _,out _),"Replay charge support with reward and play");
        Check(!RunAction.TryRead("SC40-1074-R0XP3XP30C3XR0XE0XP3X",out _,out _),"Reject premature plunder in replay");
    }

    static void DistanceTools()
    {
        foreach(var card in new[]{ReinIn,TravelLight,SpurOn}) {
            var info=Battle.Cards[(int)card];
            Check(!Battle.NeedsTarget(card) && info.Cost==(card==ReinIn?1:0) &&
                !info.Temporary && !info.Exhaust,"Reusable distance conversion");
            var battle=new Battle(1,PreviousCampaign);
            battle.Hand.Add(card);
            string before=Snapshot(battle);
            Check(battle.Blocked(5)!=null && !battle.Play(5) && before==Snapshot(battle),
                "Zero distance blocks without spending resources or writing history");
        }
        var g=new Battle(2,PreviousCampaign);
        Play(g,Retreat);
        Check(g.ReinGuard==3 && g.DistanceCost(ReinIn)==1,"One distance preview");
        Play(g,ReinIn);
        Check(g.Guard==3 && g.Distance==0 && g.Grain==1 && g.Discard.Contains(ReinIn),"Convert one to guard");
        g=new Battle(3,PreviousCampaign);
        g.ChangeFormationBonus(1);
        Play(g,Dust);
        Check(g.ReinGuard==7 && g.DistanceCost(ReinIn)==2,"Apply formation once");
        Play(g,ReinIn);
        Check(g.Guard==7 && g.Distance==1 && g.GainedDistance && !g.BonusActive(Plunder),
            "Keep excess distance, preserve gain, do not trigger charge bonuses");
        g=new Battle(4,PreviousCampaign);
        Play(g,Retreat);
        g.Hand.Add(TravelLight);
        Check(!g.Play(5) && g.Distance==1 && g.Grain==2,"Travel Light needs two distance");
        Play(g,LongRaid);
        Play(g,Guard);
        Check(g.Grain==0 && g.Play(5) && g.Grain==2 && g.Distance==0 && g.Discard.Contains(TravelLight),
            "Gain two from zero grain");
        g=new Battle(5,PreviousCampaign);
        Play(g,Dust);
        Next(g);
        Play(g,TravelLight);
        Check(g.Grain==5 && g.Distance==1 && !g.GainedDistance && !g.ChargedThisTurn,
            "Stored distance grants grain without gain or charge");
        Play(g,SpurOn);
        Check(g.Hand.Count==7 && g.Grain==5 && g.Distance==0 && g.Discard.Contains(SpurOn),"Draw two for one distance");
        g=new Battle(6,PreviousCampaign);
        Play(g,Retreat);
        while(g.Hand.Count<Battle.HandLimit-1) g.Hand.Add(Strike);
        Play(g,SpurOn);
        Check(g.Hand.Count==Battle.HandLimit && g.Distance==0,"Spur On respects hand cap");
        foreach(var code in new[]{"SC42-25-R0XP3XP30C3XR0XP3XE0XP4XP2X","SC42-533-R0XP3XP30C2XR0XP3XE0XP3XP3X",
            "SC42-533-R0XP3XP30C1XR0XE0XP3XP3X"})
            Check(RunAction.TryRead(code,out _,out _),"Replay distance card selection and use");
        Check(!RunAction.TryRead("SC42-533-R0XP3XP30C2XR0XP3XE0XP4X",out _,out _),"Reject insufficient distance");
    }

    static void RiderSupport()
    {
        foreach(var card in new[]{MountedGuard,Forage,Recruit}) {
            var info=Battle.Cards[(int)card];
            Check(!Battle.NeedsTarget(card) && info.Cost==(card==Forage?0:1) &&
                !info.Temporary && !info.Exhaust,"Reusable rider support");
        }
        var g=new Battle(1,PreviousCampaign);
        Check(!g.BonusActive(MountedGuard) && g.MountedGuardValue==2 && g.BonusActive(Recruit),"Empty field");
        g.Hand.Add(Forage);
        string before=Snapshot(g);
        Check(!g.BonusActive(Forage) && !g.Play(5) && Snapshot(g)==before,"Cannot waste forage on empty field");
        Play(g,MountedGuard);
        Check(g.Guard==2 && g.Grain==2,"Base guard without riders");
        Play(g,Recruit);
        Check(g.Hand.Count==8 && g.Riders.Count==1 && g.Riders[0].JustSummoned &&
            !g.Riders[0].Elite && g.Riders[0].Life==1 && g.Discard.Contains(Recruit),"Recruit draws and summons a normal squad");
        Check(!g.BonusActive(Recruit) && g.BonusActive(MountedGuard) && g.BonusActive(Forage) &&
            g.CourierDraw==3 && g.MountedGuardValue==3,"Recruits count immediately");
        Play(g,MountedGuard);
        Check(g.Guard==5 && g.Grain==0 && g.Play(5) && g.Grain==1 && g.Discard.Contains(Forage),
            "New recruit gives guard and grain even from zero");
        g.Hand.Add(Forage);
        before=Snapshot(g);
        Check(!g.BonusActive(Forage) && !g.Play(g.Hand.Count-1) && Snapshot(g)==before,"Same-name forage shares one use");
        Play(g,Thunder);
        Next(g);
        Check(g.IsExtraTurn && !g.ForagedThisTurn && g.BonusActive(Forage),"Reset forage in extra turn");
        Play(g,Forage);
        Check(g.Grain==4,"Bonus grain can exceed three");
        Next(g);
        Check(!g.ForagedThisTurn,"Reset forage in normal turn");

        g=new Battle(2,PreviousCampaign);
        Play(g,Cavalry); Play(g,Tiger); Play(g,Cavalry); Play(g,Cavalry);
        var first=g.Riders[0];
        Check(first.Elite && g.Riders.Count==3 && !g.BonusActive(Recruit),"Mixed full formation");
        int grain=g.Grain;
        Play(g,Forage);
        Check(g.Grain==grain+3 && g.MountedGuardValue==5,"Each squad counts once including elite");
        g.ChangeFormationBonus(1);
        Play(g,MountedGuard);
        Check(g.Guard==6,"Formation bonus applied once");
        g.ChangeFormationBonus(-6);
        Check(g.MountedGuardValue==0 && !g.BonusActive(MountedGuard),"No glow for zero guard");
        int hand=g.Hand.Count;
        Play(g,Recruit);
        Check(g.Hand.Count==hand+2 && g.Riders.Count==3 && g.Riders[0]==first,"Draw without replacing the oldest squad");

        g=new Battle(3,PreviousCampaign);
        g.Draw(Battle.HandLimit-1-g.Hand.Count);
        Play(g,Recruit);
        Check(g.Hand.Count==Battle.HandLimit && g.Riders.Count==1,"Hand cap does not block recruitment");
        foreach(var code in new[]{"SC43-457-R0XP3XP30C2XR0XE0XP1XP2X","SC43-563-R0XP3XP30C2XR0XE0XP1XP1X",
            "SC43-1634-R0XP3XP30C2XR0XE0XP4X","SC43-1634-R0XP3XP30C2XR0XE0XP0XP3X"})
            Check(RunAction.TryRead(code,out _,out _),"Replay rider support reward and play");
        Check(!RunAction.TryRead("SC43-563-R0XP3XP30C2XR0XE0XP2X",out _,out _),"Reject forage without riders");
    }

    static void RankedRewards()
    {
        var counts=new int[4];
        for(int roll=0;roll<100;roll++) counts[(int)Campaign.RewardRank(roll)]++;
        Check(string.Join(",",counts)=="15,65,20,0","Exact rank weights for each reward slot");
        foreach(string version in new[]{"SC45","SC46"}) {
            var run=FollowLeftPath(3,1,version);
            Check(run.Fight.Play(3) && run.Fight.Play(3,run.Fight.Center),"Seed 3 opening victory");
            string expected=version=="SC45" ? "SpurOn,Courier,LongRaid,Dust" : "Dust,GrainRaid,MountedGuard,CavalryCover";
            Check(string.Join(",",run.CardRewards)==expected,"Fixed reward pool and order "+version);
            Check(run.Continue() && run.Enter(0) && run.Shopping && run.Merit==20,"Reach first shop");
            CheckShop(run);
            string code=run.ReplayCode;
            if(version=="SC45") {
                Check(run.Stock[6].Tactic==Forage && !run.Buy(8) && !RunAction.TryRead(code+"B8X",out _,out _),
                    "Legacy flat prices and stock preserved");
                continue;
            }
            Check(!run.Buy(6) && !run.Buy(7) && run.ReplayCode==code && run.Merit==20 &&
                !RunAction.TryRead(code+"B7X",out _,out _),"Insufficient merit does not consume a purchase");
            Check(run.Buy(8) && run.Merit==5 && run.Deck[13]==Cavalry && run.PurchaseBlocked(8)=="已兑换" &&
                RunAction.TryRead(run.ReplayCode,out _,out _),"Buy a 15 merit card and replay");
        }
        foreach(int slot in new[]{6,7,8}) {
            var run=FollowLeftPath(135,5,"SC46");
            int price=new[]{15,30,60}[slot-6];
            Check(run.Shopping && run.Merit==60 && run.Stock[slot].Price==price && run.Buy(slot) &&
                run.Merit==60-price && run.Deck[13]==run.Stock[slot].Tactic && !run.Buy(slot) &&
                RunAction.TryRead(run.ReplayCode,out _,out _),"Purchase, limit and replay at price "+price);
        }
        var legacy=FollowLeftPath(135,5,"SC45");
        Check(legacy.Stock[8].Tactic==Plunder && legacy.Buy(8) && legacy.Merit==30 &&
            RunAction.TryRead(legacy.ReplayCode,out _,out _),"Legacy high rank still costs 30");
    }

    static void CardLabels()
    {
        foreach(var version in new[]{Campaign.Version,PreviousCampaign}) {
            int unit=Battle.ExpandedStats(version)?Battle.Unit:1;
            var rein=Battle.CardInfo(ReinIn,version);
            Check(rein.Detail.Contains($"距离 −1，防御 +{3*unit}") && rein.Detail.Contains($"距离 −2，防御 +{6*unit}"),
                "Show both guard exchanges with replay scale "+version);
            Check(Battle.CardInfo(CloudPiercer,version).Text.Contains("弓力伤害翻倍") &&
                Battle.CardInfo(FlankingRide,version).Text.Contains("合计最多 +3") &&
                Battle.CardInfo(BambooBreak,version).Text.Contains("多攻击1次"),"Clarify multiplier, cap and extra hit");
            foreach(var id in new[]{SwordCall,FillQuiver,Restock})
                Check(Battle.CardInfo(id,version).Text.Contains("最多2张"),"Fetch is limited by pile and hand on "+id);
        }
        foreach(var id in new[]{SwordCall,FillQuiver,Restock}) {
            var g=new Battle(1,Campaign.Version);
            Play(g,Dust);
            g.Discard.Clear();
            g.Deck.Clear();
            g.Hand.Clear();
            g.Hand.Add(id);
            var source=id==Restock?g.Discard:g.Deck;
            source.Add(Guard);
            Check(g.PreviewFetchCount(id)==0,"No eligible cards for "+id);
            source.AddRange(new[]{Strike,SwordStrike});
            Check(g.PreviewFetchCount(id)==(id==SwordCall?1:2),"Count eligible cards for "+id);
            source.Add(SwordStrike);
            while(g.Hand.Count<Battle.HandLimit) g.Hand.Add(Guard);
            string before=Snapshot(g);
            Check(g.PreviewFetchCount(id)==1 && g.PreviewDrawCount(3)==1 && Snapshot(g)==before,
                "Preview reserves only the played slot and leaves both piles untouched "+id);
            Check(g.Play(0) && g.Hand.Count==Battle.HandLimit &&
                (id==SwordCall?g.Hand[Battle.HandLimit-1]==SwordStrike:Battle.IsAttack(g.Hand[Battle.HandLimit-1])),
                "Fetch matches the one open slot on "+id);
        }
        Check(Tactic.AbilityLabel=="战法" && Tactic.AbilityRule=="【战法】打出后，效果持续至本场战斗结束。","Shared battle-long card label and rule");
        foreach(var id in new[]{WindRider, Comeback, SwordChime, SwiftWind, Flow, StandFirm, IronWall, HoldGround, Wind})
            Check(Battle.IsAbility(id),"Battle-long ability "+id);
        foreach(var id in new[]{Dust, Charge, SwordWind, FlowingSword, ChaseWind, Roam, Scout, ShieldSummon, Unyielding})
            Check(!Battle.IsAbility(id),"Limited duration, summon or one-shot card "+id);
        foreach(var id in new[]{Comeback,Plunder}) {
            string effect=id==Comeback ? "距离 +2" : "粮草 +2";
            string condition=id==Comeback ? "每回合首次减少距离" : "减少距离后可用";
            Check(Battle.Cards[(int)id].Text==$"{effect}\n{Battle.ChargeCardLabel}\n{condition}","Effect before charge requirement on "+id);
        }
        foreach(var version in new[]{Campaign.Version,PreviousCampaign,"SC30"}) {
            foreach(var id in new[]{Expose,Weaken,FindGap,Doubt,InsightStrike,FeignRetreat}) {
                var move=Battle.CardInfo(id,version);
                var effect=id==Doubt?"狐疑一轮":id==Weaken?"力竭两轮":id==FeignRetreat?"力竭一轮":
                    id==FindGap?"破绽一轮":"破绽两轮";
                Check(Battle.NeedsTarget(id,version) && move.Text.EndsWith("指定单个敌人\n"+effect) &&
                    move.Detail.Contains("指定单个敌人") && move.Detail.Contains(effect),"Single enemy status "+id+" "+version);
            }
            Check(Battle.CardInfo(Stronghold,version).Text.EndsWith("敌人全体\n力竭一轮") &&
                Battle.CardInfo(PaperStrategy,version).Text.EndsWith("自身\n破绽一轮") &&
                Battle.CardInfo(Intimidate,version).Text.StartsWith("攻击者\n下轮力竭"),"Status recipients "+version);
            var penalty=Battle.CardInfo(SecondDrum,version).Text;
            Check(penalty.Contains("我方全体") && penalty.Contains(Battle.NeedsTarget(SecondDrum,version) ?
                "指定单个敌人":"敌人全体"),"Drum target follows replay rules "+version);
        }
        foreach(var id in new[]{Regroup,ReformShields}) {
            var move=Battle.Cards[(int)id];
            var target=Battle.Cards[(int)(id==Regroup ? Retreat : ShieldGuard)].Name;
            int draw=id==Regroup ? 2 : 1;
            Check(move.Text==$"抽{draw}张牌\n并从弃牌堆取回【{target}】" &&
                move.Detail.Contains($"若弃牌堆有【{target}】") && move.Detail.Contains($"抽{draw}张牌"),
                "Identify the optional discard recovery and unconditional draw on "+id);
        }
        foreach(var id in new[]{HoldBreath,StandStill}) {
            var move=Battle.Cards[(int)id];
            Check(move.Text.Contains("若本回合未打出攻击牌\n则在回合结束时") &&
                move.Detail.Contains("若本回合未打出攻击牌，则在回合结束时"),"No-attack condition before result on "+id);
        }
        Check(Battle.Cards[(int)HoldBreath].Text.StartsWith("弓力 +2\n") &&
            Battle.Cards[(int)HoldBreath].Text.EndsWith("再获得 2 点弓力"),"Both bow power gains on Hold Breath");
        Check(Battle.TreasureEffect(Treasure.TigerBow,Campaign.Version).StartsWith("若本回合未打出攻击牌，则在回合结束时"),
            "Same condition for Tiger Bow");
        var wind=Battle.Cards[(int)WindRider];
        Check(wind.Text=="抽1张牌\n粮草 +1\n距离每变化 3 次" && wind.Detail.Contains("距离每变化 3 次") &&
            wind.Detail.Contains("跨回合") &&
            wind.Detail.Contains("每回合最多触发 3 次") && !wind.Detail.Contains("机动"),"Distance changes on Wind Rider");
        Check(Battle.Cards[(int)TenBlades].Name=="剑落星沉" &&
            Battle.Cards[(int)TenSteps].Name=="十步杀一人","Distinct sword finishers");
        foreach(Card id in Enum.GetValues(typeof(Card))) {
            foreach(string version in new[]{Campaign.Version, PreviousCampaign, "SC30"}) {
                var move=Battle.CardInfo(id,version);
                Check(move.Name.Contains("冲锋")==Battle.IsCharge(id),"Charge name and effect disagree: "+id+" "+version);
            }
        }
        foreach(Card id in new[]{ReformRanks, Plunder, RestHorse, ReadyCharge, CheckReins, SwallowSpear,
            ReturnCharge, Comeback, SevenCharges, Outflank, Overrun, ChargeRecruit})
            foreach(string version in new[]{Campaign.Version, PreviousCampaign, "SC30"}) {
                var move=Battle.CardInfo(id,version);
                Check(move.Text.Contains(Battle.ChargeCardLabel) && move.Detail.Contains(Battle.ChargeCardLabel),
                    "Spell out charge card names on face and detail of "+id+" "+version);
                Check(move.Text.Split('\n').Length<=4,"Charge face fits four lines "+id);
            }
        foreach(var item in new[]{Treasure.ChampionSeal,Treasure.Reins,Treasure.SilverStirrup})
            Check(Battle.TreasureEffect(item,Campaign.Version).Contains(Battle.ChargeCardLabel),"Charge name on "+item);
        // Check the entire catalog, including generated cards and historical replay text.
        var labels=new[]{"流派","奔袭流","铁骑流","回马流","游骑流","破阵流","孤骑流","养兵流","疾剑流","拔剑流","身法流","御剑流","刺客流",
            "骑兵通用","弓手通用","剑士通用","盾兵通用"};
        var cards=new System.Collections.Generic.List<Tactic>(Battle.Cards) {
            Battle.LegacyShieldSummon, Battle.CardInfo(Elite,"SC30"),
            Battle.CardInfo(FirstDrum,"SC49"), Battle.CardInfo(SecondDrum,"SC49"),
            Battle.CardInfo(SecondDrum,"SC32")
        };
        foreach(var version in new[]{Campaign.Version,"SC97",PreviousCampaign}) {
            int unit=Battle.ExpandedStats(version)?Battle.Unit:1;
            foreach(var id in new[]{Counter,TurningShot}) {
                var move=Battle.CardInfo(id,version);
                string condition=id==Counter ? "若本回合增加过距离" : "若本回合减少过距离";
                string increase="则伤害 +"+(id==Counter && version!=Campaign.Version?2:3)*unit;
                Check(move.Text.EndsWith(condition+"\n"+increase) && move.Detail.Contains(condition+"，"+increase),
                    "Numeric distance bonus on "+id+" "+version);
            }
            foreach(var id in new[]{SwordStrike,InsightStrike}) {
                var detail=Battle.CardInfo(id,version).Detail;
                Check(detail.Contains("连击 2 次") && detail.Contains($"每次造成 {unit} 点伤害") &&
                    (id==SwordStrike ? !detail.Contains("奇数") : detail.Contains("随后使该敌人破绽两轮")),"Standalone sword damage "+id+" "+version);
            }
        }
        foreach(var version in new[]{Campaign.Version,PreviousCampaign,"SC30"}) {
            var charge=Battle.CardInfo(MassCharge,version);
            int power=Battle.ExpandedStats(version)?30:3;
            foreach(var id in new[]{Charge,LightCharge,MassCharge,ThousandRide,SweepCharge,Decapitate}) {
                int unit=Battle.ExpandedStats(version)?Battle.Unit:1;
                int multiplier=id==ThousandRide?5:id==LightCharge||id==SweepCharge?2:3;
                var move=Battle.CardInfo(id,version);
                string formula=$"伤害：距离 × {multiplier*unit}"+(id==Decapitate?$" + {8*unit}":"");
                Check(move.Text.Contains(formula) && move.Detail.Contains(formula) &&
                    move.Text.Contains("距离清零") && move.Detail.Contains("距离清零"),
                    "Charge formula and cost "+id+" "+version);
                if(id==ThousandRide) Check(move.Text.Contains("至少 10") && move.Text.Contains("+"+15*unit),
                    "Thousand Ride threshold and bonus "+version);
            }
            Check(charge.Detail.Contains($"主将伤害：距离 × {power}") && charge.Detail.Split('×').Length==2 &&
                charge.Detail.Contains("1 次") && charge.Detail.Contains("距离清零") &&
                !charge.Detail.Contains("普通骑兵") && !charge.Detail.Contains("虎豹骑"),"Only the commander supplies a damage formula on MassCharge");
            foreach(var id in new[]{Elite,RaidSquad,IronTorrent,ShieldAdvance,ShieldCrash}) {
                var order=Battle.CardInfo(id,version);
                Check(!order.Detail.Contains("伤害") && !order.Text.Contains("伤害") &&
                    order.Detail.Contains(id==Elite || id==RaidSquad ? "2 次" : "1 次"),"Order describes attacks without unit stats "+id);
            }
        }
        foreach(var id in new[]{CartShield,ShieldSummon,ShieldReinforcements,StandFirm,RetreatGuard,Bulwark,LivingWall})
            Check(Battle.Cards[(int)id].Detail.Contains("不受阵势影响"),"Fixed guard "+id);
        Check(Battle.Cards[(int)Redirect].Detail.Contains("不受士气影响") &&
            Battle.Cards[(int)United].Detail.Contains("阵势 +2") && Battle.Cards[(int)Drum].Detail.Contains("士气增加 1"),
            "Keep exceptions and explicit stat changes");
        void CheckDuration(string copy,string source) {
            string rest=copy.Replace("本局游戏","").Replace("本场战斗","");
            foreach(var alias in new[]{"本局","本场","本战","整场","全战","本轮","当回合","当前回合","本次战斗"})
                Check(!rest.Contains(alias),"Nonstandard effect duration "+alias+" on "+source);
        }
        Check(Battle.Cards[(int)FieldRations].Detail.Contains("本回合粮草 +1") &&
            Battle.Cards[(int)United].Detail.Contains("本场战斗阵势 +2") &&
            Battle.TreasureEffect(Treasure.LastStandFlag,Campaign.Version).Contains("本局游戏生命上限"),"Turn, battle and run durations");
        foreach(string version in new[]{Campaign.Version,"SC30"}) {
            foreach(Treasure item in Enum.GetValues(typeof(Treasure)))
                CheckDuration(Battle.TreasureEffect(item,version),item.ToString());
            foreach(Kit kit in Enum.GetValues(typeof(Kit)))
                CheckDuration(Battle.KitEffect(kit,version),kit.ToString());
        }
        foreach(var card in cards) {
            string copy=card.Text+card.Detail;
            Check(!System.Text.RegularExpressions.Regex.IsMatch(copy,@"消耗\s*\d+\s*点?(距离|防御|弓力|生命|粮草)") &&
                !copy.Contains("优先消耗"),"Use signed resource changes on "+card.Name);
            CheckDuration(copy,card.Name);
            Check(!System.Text.RegularExpressions.Regex.IsMatch(copy,@"抽(?:到)?(?=\s*[0-9一两二三四五六七八九十])(?![0-9]+张牌)"),
                "Write the full draw count on "+card.Name);
            Check(!copy.Contains("增距") && !copy.Contains("减距") &&
                !copy.Replace("消耗距离","").Contains("耗距"),"Spell out distance changes on "+card.Name);
            Check(!copy.Contains("刚召唤") && !copy.Contains("包括后续召唤") && !copy.Contains("包括额外回合") &&
                !copy.Contains("含额外回合") && !copy.Contains("额外回合也生效"),"Redundant scope note on "+card.Name);
            foreach(var phrase in new[]{"受阵势加成","受士气加成","受阵势影响","受士气影响","受一次阵势加成","按「","参照「"})
                Check(!copy.Replace("不受","").Contains(phrase),"Redundant modifier or indirect description on "+card.Name);
            foreach(var label in labels)
                Check(!card.Name.Contains(label) && !card.Text.Contains(label) && !card.Detail.Contains(label),
                    "School label "+label+" on "+card.Name);
        }
        Console.WriteLine($"PASS card labels for {Battle.Cards.Length} cards and 5 legacy variants");
    }

    static void CardRanks()
    {
        CheckOpeningVictory("SC93");
        foreach(var role in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Archer,StarterSet.Shield,
            StarterSet.InfantryBamboo,StarterSet.ArcherFlow,StarterSet.ShieldManeuvers}) {
            var old=new Campaign(1,"SC92",0,role);
            var now=new Campaign(1,"SC93",0,role);
            var pool=now.RegularCards();
            Check(pool.Remove(DodgeIntent)==(role==StarterSet.Infantry) &&
                pool.Remove(VolleyPower)==(role==StarterSet.Archer) &&
                pool.Remove(BloodRecruit)==(role==StarterSet.Shield) &&
                pool.Remove(HoldGround)==(role==StarterSet.Shield) &&
                System.Linq.Enumerable.SequenceEqual(pool,old.RegularCards()) &&
                System.Linq.Enumerable.SequenceEqual(now.Deck,old.Deck),"SC93 pool "+role);
        }
        int[] counts=new int[4];
        foreach(Card card in Enum.GetValues(typeof(Card))) {
            var rank=Battle.RankOf(card);
            counts[(int)rank]++;
            Check((rank==CardRank.Tian)==(card==ConquerorSpirit || card==Overlord || card==Stronghold || card==PaperStrategy || card==Fury || card==Flood || card==MountedArchery || card==Bulwark ||
                card==Unyielding || card==StandFirm || card==TenBlades || card==SplitSky || card==LeaveNoTrace ||
                card==SwordStorm || card==TenSteps || card==ThousandRide || card==IronTorrent ||
                card==SevenCharges || card==WindRider || card==Overrun || card==Decapitate || card==United || (card>=CarvedBow && card<=SunShot) ||
                (card>=FlyingGeneral && card<=HalberdShot) || (card>=BridgeThree && card<=Recall)),
                "Only campaign-specific cards hold the top rank");
        }
        int starters=0;
        foreach(Card card in Enum.GetValues(typeof(Card))) if(Battle.IsStarter(card)) {
            starters++;
            Check(Battle.RankOf(card)==CardRank.Huang,"All professions start with brass cards");
        }
        foreach(Card card in new[]{Ferry,CartShield,FieldRations,MountainExit,BoatExit})
            Check(!Battle.IsStarter(card) && Battle.RankOf(card)==CardRank.Huang && Battle.Cards[(int)card].Temporary,"Temporary campaign card "+card);
        Check(counts[0]==starters+9 && counts[1]==105 && counts[2]==100 && counts[3]==35 &&
            Battle.Cards.Length==Enum.GetValues(typeof(Card)).Length,"All cards ranked, including Qingye and Wound");
        foreach(Card card in Battle.StarterDeck()) Check(Battle.RankOf(card)==CardRank.Huang,"All starters are brass");
        Check(Battle.RankOf(FirstDrum)==CardRank.Di && Battle.RankOf(SecondDrum)==CardRank.Di &&
            Battle.RankOf(ThirdDrum)==CardRank.Di,"Generated drums retain their rank");
        var g=new Battle(1,PreviousSingle);
        Check(Battle.RankOf(Counter)==CardRank.Xuan && !g.BonusActive(Counter),"Rank before bonus");
        Play(g,Retreat);
        Check(Battle.RankOf(Counter)==CardRank.Xuan && g.BonusActive(Counter),"Rank survives bonus");
    }

    static void InsightChecks()
    {
        Check(RunAction.TryRead("SC52-3-I1XR0X",out _,out _,out _,out _,out var legacy) &&
            legacy.Deck.Count==13 && legacy.Fight.Hand.Count==5 && !legacy.Fight.Hand.Contains(InsightStrike),
            "Original infantry replay keeps five starters");
        var run=new Campaign(1,PreviousCampaign,infantry:true);
        Check(run.Enter(0),"Insight opening");
        var g=run.Fight;
        var target=g.Center;
        Check(g.Cost(InsightStrike)==2 && Battle.IsInfantryExclusive(InsightStrike) &&
            !g.Commit(3) && g.PreviewAttack(InsightStrike,target)==g.PreviewAttack(SwordStrike,target) &&
            target.Status.ExposedRounds==0 && g.Commit(3,target) && g.Grain==1,"Target, price and preview");
        g.ResolveCardContact();
        Check(target.Health==2 && target.Status.ExposedRounds==0 && g.Pending==InsightStrike,"No exposure between blades");
        g.ResolveCardContact();
        Check(target.Health==1 && target.Status.ExposedRounds==2 && g.Discard.Count==1 &&
            g.Discard[0]==InsightStrike && g.PreviewAttack(SwordStrike,target)==3,"Exposure after both hits");
        Check(run.ReplayCode==PreviousCampaign+"-1-IBXR0XP30" &&
            RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var verified) &&
            verified.Fight.Center.Health==1 && verified.Fight.Center.Status.ExposedRounds==2 &&
            verified.Fight.Grain==1,"Replay two hits then expose");
        g.EndRound();
        Check(g.Hand.Count==5 && target.Status.ExposedRounds==1,"Draw five on the next round");
        var replay=new Campaign(1,PreviousCampaign,infantry:true);
        replay.Enter(0);
        g=replay.Fight;
        Check(g.Play(1) && g.Play(0,g.Center) && g.Grain==1 && !g.Play(g.Hand.IndexOf(InsightStrike),g.Center) &&
            g.Center.Status.ExposedRounds==0,"Insufficient grain does not apply exposure");
        foreach(int health in new[]{1,2,10}) {
            g=new Battle(3,PreviousSingle);
            g.Center.Health=health;
            Play(g,InsightStrike);
            Check(g.Center.Health==Math.Max(0,health-2) && g.Center.Status.ExposedRounds==(health>2?2:0),
                "No effect on a defeated unit");
        }
        g=new Battle(3,PreviousSingle);
        g.Center.Health=10;
        g.Center.Status.Expose(1);
        Play(g,InsightStrike);
        Check(g.Center.Health==7 && g.Center.Status.ExposedRounds==3 && g.PreviewAttack(SwordStrike,g.Center)==3,
            "Only old exposure applies to this attack, duration extends without stacking multiplier");
        g=new Battle(3,PreviousSingle);
        g.Center.Guard=2;
        int hp=g.Center.Health;
        Play(g,InsightStrike);
        Check(g.Center.Health==hp && g.Center.Guard==0 && g.Center.Status.ExposedRounds==2,"Apply after a blocked attack");
    }

    static void FervorChecks()
    {
        Check(RunAction.TryRead("SC52-3-I2XR0X",out _,out _,out _,out _,out var legacy) &&
            legacy.Deck.Count==14 && legacy.Fight.Hand.Count==6 && !legacy.Fight.Hand.Contains(Fervor),
            "Insight-only replays keep their six-card opening");
        var run=new Campaign(1,PreviousCampaign,infantry:true);
        Check(run.Enter(0),"Fervor opening");
        var g=run.Fight;
        Check(Battle.IsInfantryExclusive(Fervor) && !Battle.NeedsTarget(Fervor) &&
            g.BaseCost(Fervor)==1 && g.Play(4) && g.Grain==2 && g.Morale==0 && g.NextMoraleBonus==2 &&
            g.Exhausted.Contains(Fervor) && !g.Discard.Contains(Fervor),"Spend one, exhaust and queue morale");
        Check(g.Play(3,g.Center) && g.Grain==0 && g.Center.Health==1 && g.Center.Status.ExposedRounds==2,
            "Fervor does not boost Insight in the same turn");
        g.EndRound();
        Check(g.Deck.Count==2 && g.Discard.Count==4 && g.Hand.TrueForAll(card=>card==SwordStrike || card==SwordGuard),
            "Draw five of the seven remaining basic cards");
        Check(g.Morale==2 && g.NextMoraleBonus==0 && g.Hand.Count==5 && g.PreviewAttack(SwordStrike,g.Center)==6,
            "Active for next turn combined with exposure");
        Check(RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var replay) &&
            replay.Fight.Morale==2 && replay.Fight.Exhausted.Contains(Fervor),"Replay queued morale");
        g.EndRound();
        Check(g.Morale==0 && g.Exhausted.Contains(Fervor) && Copies(g,Fervor)==1,"Expires without returning to draw pile");
        var extra=new Battle(3,PreviousSingle);
        Play(extra,Fervor);
        Play(extra,Thunder);
        extra.EndRound();
        Check(extra.IsExtraTurn && extra.Morale==2 && extra.NextMoraleBonus==0,"An extra turn triggers Fervor");
        extra.EndRound();
        Check(!extra.IsExtraTurn && extra.Morale==0,"No repeat after extra turn");
        const string camp="SC52-12-I6XR0XP4XP00P10E0XP41C3XR2X";
        Check(RunAction.TryRead(camp+"S0XC0XR1X",out _,out _,out _,out _,out var rested) &&
            rested.Fight.Hand.Contains(Fervor) && rested.Fight.NextMoraleBonus==0 &&
            !rested.Fight.Exhausted.Contains(Fervor),"Exhaust lasts only for the current battle");
        foreach(int index in new[]{10,11}) {
            Card removed=index==10 ? InsightStrike : Fervor;
            Card kept=index==10 ? Fervor : InsightStrike;
            Check(RunAction.TryRead(camp+"T"+index+"C0XR1X",out _,out _,out _,out _,out var trained) &&
                Copies(trained.Fight,removed)==0 && trained.Fight.Hand.Count==5 &&
                trained.Fight.Hand[3]==kept,"Training removes only the selected extra starter");
        }
    }

    static void ForestStrikeChecks()
    {
        foreach(Card card in new[]{ForestStrike,FreeForestStrike}) {
            Check(Battle.RankOf(card)==CardRank.Di && Battle.IsInfantryExclusive(card) &&
                !Battle.IsStarter(card) && Battle.NeedsTarget(card) && !Battle.Cards[(int)card].Exhaust &&
                Battle.Cards[(int)card].Temporary==(card==FreeForestStrike),"Forest strike rank, targeting and lifetime");
        }
        const string reward="SC52-9003-I6XR0XP4XP33E0XP03";
        const string ready=reward+"C1XR0XE0X";
        Check(RunAction.TryRead(reward,out _,out _,out _,out _,out var win) && win.CardRewards[0]==ForestStrike &&
            win.Deck.Count==12 && win.Continue(1) && win.Deck[12]==ForestStrike,"Permanent three-grain reward");
        Check(RunAction.TryRead("SC52-21-I6XR0XP4XP00P10E0XP00P01P12C0XR0X",out _,out _,out _,out _,out var shop) &&
            shop.Shopping && System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==ForestStrike && o.Price==60),"Forest shop price");
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out var run),"Draw forest strike on second turn");
        var g=run.Fight;
        int flights=0;
        g.CardsGeneratedOrExhausted+=(card,destination,count)=>{
            Check(card==FreeForestStrike && destination==Battle.CardDestination.Discard && count==1,"One free card flies to discard");
            flights++;
        };
        Check(!g.Commit(3) && g.Hand[3]==ForestStrike && g.PreviewAttack(ForestStrike,g.Boss)==6 &&
            g.Cost(ForestStrike)==3 && g.Cost(FreeForestStrike)==0 && flights==0 && g.Grain==3,"Target and preview do not trigger copies");
        Check(g.Commit(3,g.Boss) && g.Grain==0,"Pay once for two hits");
        g.ResolveCardContact();
        Check(g.Boss.Health==11 && g.Pending==ForestStrike && flights==0 && Copies(g,FreeForestStrike)==0,"First sword hits for three");
        g.ResolveCardContact();
        Check(g.Boss.Health==8 && !g.Pending.HasValue && flights==1 && g.Discard.Contains(ForestStrike) &&
            g.Discard.Contains(FreeForestStrike) && Copies(g,FreeForestStrike)==1 && run.Deck.Count==13,"Second sword then create one copy");
        Check(RunAction.TryRead(ready+"P33E0XE0XE0X",out _,out _,out _,out _,out var redraw),"Replay through reshuffle");
        g=redraw.Fight;
        Check(g.Hand[4]==FreeForestStrike && g.Play(4,g.Boss) && g.Boss.Health==2 && g.Grain==3 &&
            g.Discard.FindAll(c=>c==FreeForestStrike).Count==2 && Copies(g,ForestStrike)==1,"Zero-cost copy creates another");
        Check(g.Play(0,g.Boss) && g.State==Phase.Held && Copies(g,FreeForestStrike)==0 &&
            redraw.Deck.Count==13 && redraw.Deck[12]==ForestStrike,"Temporary copies expire at battle end");
        g=new Battle(3,PreviousSingle);
        g.Center.Health=3;
        Play(g,ForestStrike);
        Check(!g.Center.Alive && g.Discard.Contains(FreeForestStrike) && g.Grain==0,"First sword kill still generates exactly one copy");
        g.Hand.Add(ForestStrike);
        Check(!g.Play(g.Hand.Count-1,g.FrontTarget) && Copies(g,FreeForestStrike)==1,"No copy when grain is insufficient");
        g.ChangeMorale(2);
        g.FrontTarget.Status.Expose(2);
        Check(g.PreviewAttack(FreeForestStrike,g.FrontTarget)==12,"Morale and vulnerability apply once to both swords");
        g.Hand.Add(FreeForestStrike);
        Check(g.Play(g.Hand.Count-1,g.FrontTarget) && g.Grain==0,"Free copy playable even at zero grain");
    }

    static void DismantleChecks()
    {
        var info=Battle.Cards[(int)Dismantle];
        Check(info.Name=="过河拆桥" && info.Cost==1 && !info.Temporary && !info.Exhaust &&
            Battle.RankOf(Dismantle)==CardRank.Xuan && !Battle.NeedsTarget(Dismantle) &&
            !Battle.IsStarter(Dismantle) && !Battle.IsInfantryExclusive(Dismantle) &&
            !Battle.IsCavalryExclusive(Dismantle),"Dismantle is a shared one-grain card");
        for(int n=0;n<=3;n++) {
            var g=new Battle(3,PreviousCampaign);
            g.Hand.Add(Dismantle);
            for(int i=0;i<n;i++) g.Discard.Add(i==0?Wound:Guard);
            var before=string.Join(",",g.Deck);
            int hand=g.Hand.Count-1;
            var flights=new System.Collections.Generic.List<Card>();
            g.CardsGeneratedOrExhausted+=(card,destination,count)=>{
                Check(destination==Battle.CardDestination.Exhausted && count==1,"One flight per removed card");
                flights.Add(card);
            };
            Check(!g.Play(hand,g.Center) && !g.Play(hand,null,0) && g.Grain==3 &&
                g.Discard.Count==n && flights.Count==0,"Dismantle needs neither enemy nor card selection");
            Check(g.Play(hand) && g.Grain==2 && g.Hand.Count==hand && g.CardsPlayedThisTurn==1 &&
                g.Exhausted.Count==n && g.Exhausted.FindAll(c=>c==Guard).Count==Math.Max(0,n-1) &&
                g.Exhausted.Contains(Wound)==(n>0) && string.Join(",",flights)==string.Join(",",g.Exhausted) &&
                string.Join(",",g.Deck)==before && string.Join(",",g.Discard)=="Dismantle",
                "Exhaust the entire small pile, including wounds and duplicate copies");
        }
        foreach(var code in new[]{"SC53-3-I8XR0XP4XP00P10E0XP12C0XR0X","SC53-41-R0XP3XP30E0XP0XP00P03E0XP3XP23P23C0XR0X"})
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var shop) && shop.Shopping &&
                System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==Dismantle && o.Price==30),"Both professions can buy Dismantle");
        foreach(var code in new[]{"SC53-2-I8XR0XP4XP00P10E0XP02C3XR0XE0X","SC53-11-R0XP3XP33E0XP3XP23E0XP4XP03C4XR0XE0X"}) {
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var run),"Take Dismantle as a reward");
            var g=run.Fight;
            int index=g.Hand.IndexOf(Dismantle);
            Check(g.Discard.Count==5 && g.Play(index) && g.Grain==2 &&
                string.Join(",",g.Discard)==(run.Infantry?"SwordGuard,SwordStrike,Dismantle":"Retreat,Cavalry,Dismantle") &&
                string.Join(",",g.Exhausted)==(run.Infantry?"InsightStrike,Fervor,SwordStrike":"Guard,Strike,Charge") &&
                g.NextMoraleBonus==0 && System.Linq.Enumerable.Contains(run.Deck,Dismantle),
                "Random sample without replacement, preserve survivors and do not trigger exhausted cards");
            Check(run.ReplayCode==code+"P"+index+"X" &&
                RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var copy) &&
                string.Join(",",copy.Fight.Discard)==string.Join(",",g.Discard) &&
                string.Join(",",copy.Fight.Exhausted)==string.Join(",",g.Exhausted),"Replay random exhaustion");
            Check(RunAction.TryRead(code.Replace("SC53-","SC52-"),out _,out _,out _,out _,out var old) &&
                !System.Linq.Enumerable.Contains(old.Deck,Dismantle),"SC52 keeps its original rewards");
        }
        Console.WriteLine("PASS Dismantle, small piles, flights, rewards, shops and replay");
    }

    static void LamplightChecks()
    {
        Check(Battle.IsInfantryExclusive(Lamplight) && !Battle.IsStarter(Lamplight) &&
            Battle.RankOf(Lamplight)==CardRank.Di && !Battle.NeedsTarget(Lamplight) &&
            !Battle.Cards[(int)Lamplight].Temporary && !Battle.Cards[(int)Lamplight].Exhaust,"Lamplight rank and lifetime");
        const string reward="SC52-32-I7XR0XP4XP00P10";
        const string ready=reward+"C4XR0XE0X";
        Check(RunAction.TryRead(reward,out _,out _,out _,out _,out var win) && win.Deck.Count==12 &&
            win.CardRewards[3]==Lamplight && win.Continue(4) && win.Deck[12]==Lamplight,"Lamplight reward");
        Check(RunAction.TryRead("SC52-42-I7XR0XP4XP33E0XP03C0XR0X",out _,out _,out _,out _,out var shop) &&
            shop.Shopping && System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==Lamplight && o.Price==60),"Lamplight shop");
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out var run),"Reach Lamplight");
        var g=run.Fight;
        Check(g.Hand[3]==Lamplight && g.Discard[1]==InsightStrike && g.Cost(Lamplight)==1 &&
            !g.Play(3) && !g.Play(3,discardIndex:5) && !g.Play(3,g.Center,1) && !g.Play(1,discardIndex:1) &&
            g.Grain==3 && g.Hand.Count==5 && g.Discard.Count==5 && run.ReplayCode==ready,"Only a valid discard choice can commit");
        Check(g.Play(3,discardIndex:1) && g.Hand.Count==5 && g.Hand[4]==InsightStrike &&
            g.Grain==2 && g.CardsPlayedThisTurn==1 && g.Discard.Count==5 && g.Discard[4]==Lamplight &&
            !g.Discard.Contains(InsightStrike) && run.ReplayCode==ready+"L30001","Move one card and discard Lamplight");
        Check(g.Play(4,g.Center) && g.Grain==0 && RunAction.TryRead(run.ReplayCode,out _,out var actions,out _,out _,out var replay) &&
            actions[actions.Length-2].Kind=='L' && replay.ReplayCode==run.ReplayCode &&
            replay.Fight.Center.Status.ExposedRounds==2,"Replay the pick and immediate play");
        foreach(string bad in new[]{"P3X","L30","L3X001","L3000X","L30005","L39999","L10001","L30001L30001"})
            Check(!RunAction.TryRead(ready+bad,out _,out _),"Reject malformed or invalid choice "+bad);
        g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        g.Hand.Add(Lamplight);
        Check(g.Blocked(0)!=null && !g.Play(0,discardIndex:0) && g.Grain==3,"Empty pile is blocked");
        while(g.Hand.Count<Battle.HandLimit) g.Hand.Add(SwordGuard);
        for(int i=0;i<12;i++) g.Discard.Add(ForestStrike);
        g.Discard[10]=FreeForestStrike;
        Check(g.Play(0,discardIndex:10) && g.Hand.Count==Battle.HandLimit && g.Hand[9]==FreeForestStrike &&
            g.Cost(g.Hand[9])==0 && !g.Discard.Contains(FreeForestStrike) && g.ReplayCode.EndsWith("L00010"),
            "Full hand can retrieve the exact temporary zero-cost copy");
        var full=System.IO.File.ReadAllText("Tests/LamplightReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var complete) && complete.Complete &&
            complete.ReplayCode==full && full.Contains("L10020"),"Three acts with scrollable discard selection");
    }

    static void RelentlessChecks()
    {
        Check(Battle.IsInfantryExclusive(Relentless) && !Battle.IsStarter(Relentless) &&
            Battle.RankOf(Relentless)==CardRank.Xuan && !Battle.NeedsTarget(Relentless) &&
            Battle.Cards[(int)Relentless].Exhaust,"Relentless rank and lifetime");
        const string reward="SC52-163-I8XR0XP4XP33E0XP13";
        Check(RunAction.TryRead(reward,out _,out _,out _,out _,out var win) && win.Deck.Count==12 &&
            win.CardRewards[1]==Relentless && win.Continue(2) && win.Deck[12]==Relentless,"Relentless reward");
        Check(RunAction.TryRead("SC52-73-I8XR0XP4XP00P10C0XR0X",out _,out _,out _,out _,out var shop) &&
            shop.Shopping && System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==Relentless && o.Price==30),"Relentless shop");
        Check(RunAction.TryRead(reward+"C2XR0XE0X",out _,out _,out _,out _,out var run),"Draw Relentless");
        var g=run.Fight;
        Check(g.Hand[0]==Relentless && g.Play(0) && g.Grain==2 && g.Exhausted.Contains(Relentless) &&
            g.PreviewAttack(SwordStrike,g.Boss)==3 && !g.Play(0) && !g.ComboPlayedThisTurn,"Only successful attacks count");
        Check(g.Play(0,g.Boss) && g.Boss.Health==3 && g.PreviewAttack(SwordStrike,g.Boss)==2 &&
            g.Play(1,g.Boss) && g.Boss.Health==1,"First attack gets an extra strike");
        g.EndRound();
        Check(g.SwordHitCount==3 && RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var replay) &&
            replay.Fight.SwordHitCount==3 && replay.Fight.Boss.Health==1,"Refresh and replay");
        g=new Battle(3,PreviousSingle);
        g.Center.Health=30;
        Play(g,Relentless);
        Play(g,SwordGuard);
        Play(g,Supply);
        g.Hand.Add(InsightStrike);
        Check(g.SwordHitCount==3 && g.Commit(g.Hand.Count-1,g.Center),"Guard does not use the boost");
        g.ResolveCardContact();
        g.ResolveCardContact();
        Check(g.Pending==InsightStrike && g.Center.Health==28 && g.Center.Status.ExposedRounds==0,"No premature exposure");
        g.ResolveCardContact();
        Check(g.Center.Health==27 && g.Center.Status.ExposedRounds==2,"Expose once after the third sword");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.SwordHitCount==3,"Extra turns refresh the first combo");
        foreach(var card in new[]{ForestStrike,FreeForestStrike}) {
            g=new Battle(3,PreviousSingle);
            g.Center.Health=30;
            Play(g,Relentless);
            Play(g,card);
            Check(g.Center.Health==21 && Copies(g,FreeForestStrike)==(card==ForestStrike?1:2),"Three forest hits, one new copy");
        }
        g=new Battle(3,PreviousSingle);
        g.Center.Health=30;
        Play(g,SwordStrike);
        Play(g,Relentless);
        Check(g.SwordHitCount==2,"Cannot boost a second combo retroactively");
        g.EndRound();
        Play(g,Relentless);
        Play(g,Fury);
        g.ChangeMorale(1);
        int hp=g.Center.Health;
        Check(g.SwordHitCount==4 && g.PreviewAttack(SwordStrike,g.Center)==7 && g.FuryStacks==1,"Four hits with first-only fury");
        Play(g,SwordStrike);
        Check(g.Center.Health==hp-7 && g.FuryStacks==0,"Extra hits repeat second sword");
        g=new Battle(3,PreviousSingle);
        g.Center.Health=2;
        Play(g,Relentless);
        Play(g,SwordStrike);
        Check(!g.Pending.HasValue && g.PendingSwordHits==0 && g.SwordHitCount==2,"Early kill still uses the boost");
        var full=System.IO.File.ReadAllText("Tests/RelentlessReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var complete) && complete.Complete &&
            complete.ReplayCode==full && System.Linq.Enumerable.Contains(complete.Deck,Relentless),"Three acts with Relentless");
    }

    static void ArrowRainChecks()
    {
        Check(Battle.IsArcherExclusive(ArrowRain) && !Battle.IsStarter(ArrowRain) &&
            Battle.RankOf(ArrowRain)==CardRank.Di && Battle.IsAttack(ArrowRain) &&
            !Battle.NeedsTarget(ArrowRain) && !Battle.Cards[(int)ArrowRain].Exhaust,"Arrow Rain type");
        foreach(int distance in new[]{0,1,2,3,4,5,6,7}) {
            var battle=new Battle(1,PreviousSingle);
            for(int i=0;i<distance;i++) Play(battle,Conceal);
            foreach(var unit in battle.Enemies) unit.Health=20;
            bool boosted=distance>=3 && distance<=5;
            int expected=boosted?5:2;
            Check(battle.BonusActive(ArrowRain)==boosted && battle.BossProtected,"Rain range "+distance);
            foreach(var unit in battle.Enemies)
                Check(battle.PreviewAttack(ArrowRain,unit)==expected,"Rain preview "+unit.Slot);
            Play(battle,ArrowRain);
            foreach(var unit in battle.Enemies) Check(unit.Health==20-expected,"Rain hit "+unit.Slot);
            Check(battle.Distance==distance && battle.Discard.Contains(ArrowRain),"Rain keeps distance");
        }
        var g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        Play(g,Precision);
        Play(g,Fury);
        foreach(var unit in g.Enemies) unit.Health=40;
        g.Center.Guard=2;
        g.Boss.Status.Expose(1);
        Check(g.PreviewAttack(ArrowRain,g.Center)==15 && g.PreviewAttack(ArrowRain,g.Boss)==11 &&
            g.FuryStacks==1 && g.PrecisionReady,"Preview fury and precision without spending either");
        Play(g,ArrowRain);
        Check(g.Center.Health==27 && g.Center.Guard==0 && g.Boss.Health==29 && g.Enemies[1].Health==33 &&
            g.Enemies[2].Health==33 && !g.PrecisionReady && g.FuryStacks==0,"Precision applies to every target");
        const string reward="SC53-52-G2XR0XP3XP00P10E0XP3XP03P03E0XP13P13";
        Check(RunAction.TryRead(reward,out _,out _,out _,out _,out var run) && run.CardRewards[0]==ArrowRain &&
            run.Continue(1) && run.Deck.Count==10 && run.Deck[9]==ArrowRain,"Arrow Rain reward");
        Check(RunAction.TryRead("SC53-3-G2XR0XP3XP00P11E0XP12P12P12C0XR0X",out _,out _,out _,out _,out var shop) &&
            shop.Shopping && System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==ArrowRain && o.Price==60),"Arrow Rain shop");
        const string ready=reward+"C1XR0XE0X";
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out run),"Draw rain after opening");
        g=run.Fight;
        Check(g.Hand[2]==ArrowRain && g.Cost(ArrowRain)==2 && !g.Commit(2,g.Center) &&
            g.Grain==3 && g.Commit(2) && g.Grain==1 && g.Boss.Health==12,"No manual targeting or early hit");
        g.Resolve();
        Check(g.Boss.Health==7 && !g.Center.Alive && !g.Enemies[1].Alive && !g.Enemies[2].Alive &&
            run.ReplayCode==ready+"P2X" && RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var replay) &&
            replay.Fight.Boss.Health==7 && replay.Fight.Distance==3,"All targets hit on replay");
        Check(RunAction.TryRead(reward.Replace("G2X","G1X"),out _,out _,out _,out _,out var old) &&
            !System.Linq.Enumerable.Contains(old.CardRewards,ArrowRain),"Original archer pool");
        var full=System.IO.File.ReadAllText("Tests/ArrowRainReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Complete && won.Archer &&
            won.ReplayCode==full && System.Linq.Enumerable.Contains(won.Deck,ArrowRain),"Arrow Rain three-act replay");
        Console.WriteLine("PASS Arrow Rain, range 0-7, precision, guard, rewards, shop and replays");
    }

    static void MountedArcheryChecks()
    {
        Check(Battle.IsArcherExclusive(MountedArchery) && !Battle.IsStarter(MountedArchery) &&
            Battle.RankOf(MountedArchery)==CardRank.Tian && !Battle.NeedsTarget(MountedArchery) &&
            Battle.Cards[(int)MountedArchery].Exhaust && Battle.Cards[(int)MountedArchery].Cost==2,"Mounted Archery type");
        string victory=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryMountedArchery.txt").Trim();
        Check(RunAction.TryRead(victory,out _,out _,out _,out _,out var run) && run.EarnsMountedArchery &&
            run.Owns(Treasure.RavenWhistle) && run.CardRewards.Count==4 &&
            !System.Linq.Enumerable.Contains(run.CardRewards,MountedArchery),"Li Mu drops extra card alongside whistle and draft");
        run.VictoryRewards();
        Check(System.Linq.Enumerable.Count(run.Deck,c=>c==MountedArchery)==1 && run.Continue() &&
            System.Linq.Enumerable.Contains(run.Deck,MountedArchery),"One copy kept even after skipping");
        Check(RunAction.TryRead(victory.Replace("G3X","G2X"),out _,out _,out _,out _,out var old) &&
            !old.EarnsMountedArchery && !System.Linq.Enumerable.Contains(old.Deck,MountedArchery),"Legacy victory unchanged");
        string orders=victory.Substring(0,victory.LastIndexOf('H'));
        Check(RunAction.TryRead(orders+"H1XC0XR0X",out _,out _,out _,out _,out var camp),"Start as defending archer");
        var guard=camp.Fight;
        guard.ChangeFormationBonus(100);
        for(int i=0;i<8 && guard.State==Phase.Command;i++) { Play(guard,BowGuard); guard.EndRound(); }
        Check(guard.State==Phase.Held && guard.Boss.Alive && camp.EarnedTian==0 && !camp.EarnsMountedArchery &&
            !System.Linq.Enumerable.Contains(camp.Deck,MountedArchery),"Holding eight rounds is not a kill");
        var other=EnterYian(1);
        other.Fight.Boss.Health=1;
        Play(other.Fight,Flood);
        Check(!other.EarnsMountedArchery && !System.Linq.Enumerable.Contains(other.Deck,MountedArchery),"No reward for cavalry");
        string ready=System.IO.File.ReadAllText("Tests/MountedArcheryReady.txt").Trim();
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out var drawn),"Draw Mounted Archery");
        var g=drawn.Fight;
        Check(g.Distance==2 && !g.MountedArcheryActive && g.Hand[2]==MountedArchery &&
            !g.Play(2,g.Boss) && g.Play(2) && g.Grain==1 && g.Exhausted.Contains(MountedArchery) &&
            g.MountedArcheryActive && g.Distance==2,"Only activate on valid play, no immediate reset");
        g.EndRound();
        Check(g.Distance==3 && g.MountedArcheryActive && RunAction.TryRead(drawn.ReplayCode,out _,out _,out _,out _,out var copy) &&
            copy.Fight.Distance==3 && copy.Fight.MountedArcheryActive,"Next turn and replay reset");
        g=new Battle(1,PreviousSingle);
        Play(g,MountedArchery);
        Check(g.Distance==0,"Zero on activation");
        g.EndRound();
        Check(g.Distance==3 && !g.GainedDistance,"Reset is not a distance gain");
        Play(g,Conceal);
        Play(g,Thunder);
        Check(g.Distance==4,"May move normally during turn");
        g.EndRound();
        Check(g.IsExtraTurn && g.Distance==3,"Reduce to three on an extra turn");
        Play(g,BowStrike,g.Center);
        Check(g.Distance==2,"Attack still spends distance");
        g.Acquire(Treasure.Saddle);
        Play(g,Dust);
        g.EndRound();
        Check(g.Distance==3,"Reset after saddle");
        string full=System.IO.File.ReadAllText("Tests/MountedArcheryReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var complete) && complete.Complete && complete.Archer &&
            complete.ReplayCode==full && full.StartsWith(ready+"P2X"),"Mounted Archery three-act replay");
        var next=full.Substring(0,full.IndexOf("R0X",ready.Length,StringComparison.Ordinal)+3);
        Check(RunAction.TryRead(next,out _,out _,out _,out _,out var again) && again.Fight!=null &&
            !again.Fight.MountedArcheryActive && Copies(again.Fight,MountedArchery)==1,"Later battles require reactivation");
        Console.WriteLine("PASS Mounted Archery, exclusive Li Mu reward, normal and extra turns, reactivation and replay");
    }

    static void SnipeChecks()
    {
        Check(Battle.IsArcherExclusive(Snipe) && !Battle.IsStarter(Snipe) && Battle.RankOf(Snipe)==CardRank.Di &&
            Battle.IsAttack(Snipe) && Battle.NeedsTarget(Snipe) && Battle.Cards[(int)Snipe].Cost==3 &&
            !Battle.Cards[(int)Snipe].Exhaust,"Snipe is a reusable archer attack");
        for(int distance=0;distance<=7;distance++) {
            var battle=new Battle(1,PreviousSingle);
            for(int i=0;i<distance;i++) Play(battle,Conceal);
            foreach(var unit in battle.Enemies) unit.Health=20;
            bool boosted=distance>=3 && distance<=5;
            int expected=boosted?6:3;
            Check(battle.BonusActive(Snipe)==boosted && !battle.CanTarget(BowStrike,battle.Boss) &&
                !battle.CanTarget(Snipe,null) && !battle.CanTarget(Snipe,new Battle(1,PreviousSingle).Boss),"Snipe targeting "+distance);
            foreach(var unit in battle.Enemies)
                Check(battle.CanTarget(Snipe,unit) && battle.PreviewAttack(Snipe,unit)==expected,"Snipe preview "+unit.Slot);
            var target=battle.Enemies[distance%4];
            Play(battle,Snipe,target);
            foreach(var unit in battle.Enemies)
                Check(unit.Health==(unit==target?20-expected:20),"Snipe hits only the chosen enemy");
            Check(battle.Distance==distance+1 && battle.GainedDistance && battle.Discard.Contains(Snipe) &&
                !battle.CanTarget(BowStrike,battle.Boss),"Gain distance without removing protection");
        }
        var g=FollowLeftPath(72,1,"SC17").Fight;
        int hp=g.Boss.Health;
        Check(g.Center.IsBarricade && g.BossProtected,"Thief protected by barricade");
        Play(g,Snipe,g.Boss);
        Check(g.Boss.Health==Math.Max(0,hp-3) && g.Center.Alive,"Snipe bypasses barricade");
        g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        Play(g,Precision);
        g.Boss.Health=20;
        g.Boss.Guard=2;
        Check(g.PreviewAttack(Snipe,g.Boss)==9 && g.PrecisionReady,"Precision preview");
        Play(g,Snipe,g.Boss);
        Check(g.Boss.Health==13 && g.Boss.Guard==0 && !g.PrecisionReady,"Snipe respects guard and spends precision");
        const string reward="SC53-78-G4XR0XP3XP00P12";
        Check(RunAction.TryRead(reward,out _,out _,out _,out _,out var run) && run.CardRewards[0]==Snipe,"Snipe reward");
        Check(RunAction.TryRead(reward.Replace("G4X","G3X"),out _,out _,out _,out _,out var old) &&
            !System.Linq.Enumerable.Contains(old.CardRewards,Snipe),"Earlier archer pool");
        Check(RunAction.TryRead("SC53-3-G4XR0XP3XP00P11E0XP12P12P12C4XR0X",out _,out _,out _,out _,out var shop) &&
            shop.Shopping && System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==Snipe && o.Price==60),"Snipe shop");
        const string ready=reward+"C1XR0XE0X";
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out run),"Draw Snipe");
        g=run.Fight;
        Check(g.Hand[2]==Snipe && !g.Commit(2) && g.Grain==3 && g.Commit(2,g.Boss) && g.Grain==0 &&
            g.Boss.Health==12 && g.Distance==3,"Commit only with a target and wait for impact");
        g.Resolve();
        Check(g.Boss.Health==6 && g.Center.Health==3 && g.Distance==4 && run.ReplayCode==ready+"P23" &&
            RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var replay) && replay.Fight.Boss.Health==6 &&
            replay.Fight.Distance==4,"Protected boss replay");
        string full=System.IO.File.ReadAllText("Tests/SnipeReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Complete && won.Archer &&
            won.ReplayCode==full && System.Linq.Enumerable.Contains(won.Deck,Snipe),"Snipe three-act replay");
        Console.WriteLine("PASS Snipe, range 0-7, targeting, barricade, precision, guard, rewards, shop and replays");
    }

    static void ArcherTacticsChecks()
    {
        var cards=new[]{PartingShot,QuickRetreat,CloseShot,LongShot,ChaseWind};
        var shops=new[]{
            "SC53-48-G5XR0XP3XP00C0XR0X",
            "SC53-26-G5XH2XC0XR0XP3XP00P10E0XP13P13P13E0XP1XP13E0XP03P03C0XR0X",
            "SC53-42-G5XR0XP3XP00P11E0XP02P12P12C0XR0X",
            "SC53-121-G5XR0XP3XP00C0XR0X",
            "SC53-21-G5XR0XP3XP00P11C0XR0X"
        };
        for(int i=0;i<cards.Length;i++) {
            var card=cards[i];
            bool attack=card!=QuickRetreat && card!=ChaseWind;
            Check(Battle.IsArcherExclusive(card) && !Battle.IsStarter(card) && Battle.IsAttack(card)==attack &&
                Battle.NeedsTarget(card)==attack && !Battle.Cards[(int)card].Exhaust &&
                Battle.Cards[(int)card].Cost==(card==LongShot?2:1) &&
                Battle.RankOf(card)==(i<3?CardRank.Xuan:CardRank.Di),"Archer tactic "+card);
            Check(RunAction.TryRead(shops[i],out _,out _,out _,out _,out var shop) && shop.Shopping &&
                System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==card && o.Price==(i<3?30:60)),"Shop "+card);
        }
        for(int distance=0;distance<=8;distance++) {
            var b=new Battle(1,PreviousSingle);
            b.Center.Health=60;
            for(int i=0;i<distance;i++) Play(b,Conceal);
            bool close=distance<3;
            Check(b.BonusActive(CloseShot)==close && b.BonusActive(QuickRetreat)==close &&
                b.PreviewAttack(CloseShot,b.Center)==(close?5:2) && !b.CanTarget(CloseShot,b.Boss),"Close preview "+distance);
            Play(b,CloseShot);
            Check(b.Distance==distance && b.Center.Health==(close?55:58),"Close damage "+distance);
            int hand=b.Hand.Count;
            Play(b,QuickRetreat);
            Check(b.Distance==distance+2 && b.Hand.Count==hand+(close?1:0),"Retreat uses starting distance "+distance);
            b=new Battle(1,PreviousSingle);
            b.Center.Health=60;
            for(int i=0;i<distance;i++) Play(b,Conceal);
            if(close) {
                b.Hand.Add(LongShot);
                int grain=b.Grain;
                Check(b.Blocked(b.Hand.Count-1).Contains("距离不足") && !b.Play(b.Hand.Count-1,b.Center) &&
                    b.Distance==distance && b.Grain==grain,"Long shot distance gate "+distance);
            } else {
                Play(b,Precision);
                Check(b.PreviewAttack(LongShot,b.Center)==3*distance && !b.CanTarget(LongShot,b.Boss),"Long preview");
                Play(b,LongShot);
                Check(b.Distance==distance-3 && b.Center.Health==60-3*distance && !b.PrecisionReady,"Long shot before spend");
            }
        }
        var g=new Battle(1,PreviousSingle);
        Play(g,ChaseWind);
        Play(g,QuickRetreat);
        Check(g.Hand.Count==7 && g.Distance==2 && g.WindDrawsLeft==2,"Two points trigger one wind draw plus retreat");
        Play(g,ChaseWind);
        Check(g.WindDrawsLeft==2,"No stacking or refresh");
        g.Center.Guard=2;
        int hp=g.Center.Health;
        Play(g,PartingShot);
        Check(g.Center.Guard==0 && g.Center.Health==hp && g.Distance==3 && g.WindDrawsLeft==1 &&
            g.Hand.Count==8,"Blocked shot still retreats and draws");
        Play(g,Conceal);
        Play(g,Conceal);
        Play(g,ChaseWind);
        Check(g.Hand.Count==9 && g.WindDrawsLeft==0 && g.ChasingWind,"Three actual draws per turn");
        g=new Battle(1,PreviousSingle);
        Play(g,MountedArchery);
        Play(g,ChaseWind);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Distance==3 && !g.ChasingWind && g.WindDrawsLeft==0 &&
            g.Hand.Count==Battle.HandSize,"Wind expires before mounted reset on extra turn");
        Play(g,ChaseWind);
        g.Draw(Battle.HandLimit);
        Check(g.AddKit(Kit.Smoke) && g.UseKit(g.Bag.Count-1) && g.Hand.Count==Battle.HandLimit &&
            g.WindDrawsLeft==3 && g.Distance==4,"Full hand cannot consume a wind draw");
        string code=System.IO.File.ReadAllText("Tests/ArcherTacticsReady.txt").Trim();
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var run),"Wind combo");
        g=run.Fight;
        Check(g.Distance==2 && g.Play(2) && g.Play(1) && g.Distance==4 && g.Hand[4]==PartingShot &&
            g.Commit(4,g.FrontTarget) && g.Distance==4 && g.WindDrawsLeft==2 && g.Hand.Count==4,"Wait for arrow impact");
        g.Resolve();
        Check(g.Grain==0 && g.Distance==5 && g.WindDrawsLeft==1 && g.Hand.Count==5 &&
            RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var replay) &&
            replay.Fight.Distance==5 && replay.Fight.WindDrawsLeft==1 &&
            string.Join(",",replay.Fight.Hand)==string.Join(",",g.Hand),"Replay wind draw order");
        string full=System.IO.File.ReadAllText("Tests/ArcherTacticsReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Complete && !won.Recalled &&
            won.Archer && won.ReplayCode==full,"G5X three-act victory");
        foreach(var card in cards) Check(System.Linq.Enumerable.Contains(won.Deck,card),"Reward "+card);
        Console.WriteLine("PASS archer tactics, distances 0-8, wind draws, shops, combo and complete G5X campaign");
    }

    static void ArcherArtsChecks()
    {
        int[] costs={0,1,1,1,0,1,1,1,1,2,2,1,1,1};
        for(Card card=Lure;card<=Restock;card++) {
            bool aim=card==DoubleShot || card==TurningShot || card==ArmorPiercer || card==LastShot;
            Check(Battle.IsArcherExclusive(card) && !Battle.IsStarter(card) && Battle.Cards[(int)card].Cost==costs[card-Lure] &&
                Battle.Cards[(int)card].Exhaust==(card==Lure) && Battle.RankOf(card)==(card<=LayAmbush?CardRank.Xuan:CardRank.Di) &&
                Battle.IsAttack(card)==(aim || card==HighVolley) && Battle.NeedsTarget(card)==aim,"Archer art "+card);
        }
        foreach(var starter in (StarterSet[])Enum.GetValues(typeof(StarterSet))) {
            var campaign=new Campaign(1,PreviousCampaign,0,starter);
            Check(campaign.Enter(0),"Check starting profession "+starter);
            for(Treasure t=Treasure.EagleEye;t<=Treasure.Quiver;t++) {
                Check(campaign.AvailableTreasure(t)==(starter==StarterSet.Archer || starter==StarterSet.ArcherFlow || starter==StarterSet.ArcherManeuvers || starter==StarterSet.ArcherFire || starter==StarterSet.ArcherArts),"Treasure pools "+starter+" "+t);
                campaign.Fight.Acquire(t);
                Check(campaign.Fight.Treasures.Contains(t)==campaign.Archer,"Equipment profession "+starter+" "+t);
            }
        }
        var acquired=new System.Collections.Generic.HashSet<string>();
        foreach(string line in System.IO.File.ReadAllLines("Tests/ArcherTreasureReplays.txt")) {
            var pair=line.Split(' ');
            bool shop=pair[0].StartsWith("buy");
            var item=(Treasure)Enum.Parse(typeof(Treasure),pair[0].Substring(shop?3:4));
            Check(Battle.IsArcherTreasure(item) && RunAction.TryRead(pair[1],out _,out _,out _,out _,out var c) &&
                c.Archer && c.Owns(item) && !c.AvailableTreasure(item) && c.ReplayCode==pair[1] &&
                (shop ? c.Shopping && System.Linq.Enumerable.Any(c.Stock,o=>o.Equipment==item && o.Price==80) :
                System.Linq.Enumerable.Contains(c.DroppedTreasures,item)) && acquired.Add(pair[0]),"Treasure replay "+pair[0]);
            if(item==Treasure.EagleEye || item==Treasure.Quiver) {
                Check(RunAction.TryRead(pair[1]+"C0XR0X",out _,out _,out _,out _,out var next) &&
                    next.Fight.Treasures.Contains(item),"Equip at the next battle "+pair[0]);
                var battle=next.Fight;
                if(item==Treasure.EagleEye) {
                    Check(battle.Distance==5,"Eagle eye increases opening distance");
                    battle.EndRound();
                    Check(battle.Distance==5,"Eagle eye once per battle");
                } else {
                    Check(battle.Hand.Count==6,"Quiver on opening distance");
                    battle.EndRound();
                    int before=battle.Hand.Count;
                    Play(battle,ChaseWind);
                    Play(battle,Conceal);
                    Check(battle.Hand.Count==before+2 && battle.WindDrawsLeft==2,"Quiver and wind stack");
                    Play(battle,Conceal);
                    Check(battle.Hand.Count==before+3 && battle.WindDrawsLeft==1,"Quiver once per turn");
                }
            }
        }
        Check(acquired.Count==10,"Every archer treasure bought and dropped");
        Check(RunAction.TryRead("SC53-1-G6XR0X",out _,out _,out _,out _,out var archer),"Current archer");
        var g=archer.Fight;
        g.Acquire(Treasure.FeatherBoots);
        Play(g,Lure);
        Check(g.Grain==4 && g.Distance==1 && g.Exhausted.Contains(Lure) && g.LostDistance,"Lure cost and exhaust");
        Play(g,BowStrike);
        Check(g.Distance==2 && g.BootsUsed,"Boots on zero");
        Play(g,Lure);
        Check(g.Distance==0 && !g.CanTarget(DoubleShot,g.Boss),"Boots once and ordinary protection");
        Play(g,Thunder);
        Next(g);
        Check(!g.BootsUsed && !g.LostDistance,"Boots reset on extra turn");
        Play(g,QuickRetreat);
        Play(g,Lure);
        Check(g.BootsUsed && g.Distance==2,"Boots trigger again");
        g=new Battle(1,PreviousSingle);
        g.Center.Health=60;
        g.Hand.Add(FullDraw);
        Check(!g.Play(g.Hand.Count-1) && g.Grain==3 && !g.FullDrawReady,"Insufficient distance");
        Play(g,LastShot);
        g.Hand.Add(LastShot);
        Check(g.Distance==3 && g.Center.Health==53 && !g.Play(g.Hand.Count-1,g.Center),"Last shot only at zero");
        Play(g,DoubleShot);
        Check(g.Distance==1 && g.Center.Health==49 && g.PreviewAttack(TurningShot,g.Center)==5,"Separate arrow contacts");
        Play(g,TurningShot);
        Check(g.Center.Health==44,"Turning shot bonus");
        g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        g.Center.Health=1;
        Play(g,DoubleShot);
        Check(!g.Center.Alive && g.Distance==2 && !g.Pending.HasValue,"Lethal first arrow ends combo");
        g=new Battle(1,PreviousSingle);
        Play(g,RetreatGuard);
        Play(g,Skirmish);
        Check(g.Distance==1 && g.Guard==3,"Skirmish with retreat guard");
        Play(g,QuickRetreat);
        Check(g.Distance==3 && g.Guard==5,"Two points of guard for one retreat");
        Play(g,CoverShot);
        Check(g.Distance==3 && g.Guard==8,"Cover shot preserves distance");
        int hand=g.Hand.Count;
        Play(g,Sidestep);
        Check(g.Distance==4 && g.Hand.Count==hand+1,"Odd sidestep");
        Play(g,Sidestep);
        Check(g.Distance==3 && g.LostDistance && g.Hand.Count==hand+2,"Even sidestep");
        Play(g,LayAmbush);
        Play(g,MountedArchery);
        Play(g,Thunder);
        Next(g);
        Check(g.Distance==6 && g.AmbushDistance==0 && g.RetreatGuardStacks==0,"Ambush follows mounted reset");
        g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        Play(g,Pursuit);
        foreach(var enemy in g.Enemies) enemy.Health=30;
        Play(g,Lure);
        Check(System.Linq.Enumerable.Sum(g.Enemies,e=>e.Health)==118,"One pursuit per point spent");
        Play(g,DoubleShot);
        Check(g.Distance==0 && System.Linq.Enumerable.Sum(g.Enemies,e=>e.Health)==113,"No pursuit below zero");
        g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        Play(g,FullDraw);
        Play(g,Thunder);
        Next(g);
        Check(g.FullDrawReady && g.Distance==1,"Full draw carries over");
        g.Center.Health=40;
        Play(g,Precision);
        Play(g,DoubleShot);
        Check(g.Center.Health==28 && !g.FullDrawReady && !g.PrecisionReady,"Full draw and precision cover both arrows");
        g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        Play(g,Dust);
        foreach(var enemy in g.Enemies) enemy.Health=30;
        g.Center.Guard=6;
        Play(g,ArmorPiercer);
        Check(g.Center.Guard==6 && g.Center.Health==22,"Pierce at six without clearing guard");
        Play(g,BowStrike);
        Play(g,ArmorPiercer);
        Check(g.Center.Guard==0 && g.Center.Health==21,"Regular guard below six");
        Play(g,HighVolley);
        Check(g.Distance==0 && g.Boss.Health==25 && g.Center.Health==16,"Volley hits protected commander before clearing");
        g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        g.Discard.Clear();
        g.Discard.AddRange(new[]{BowStrike,Conceal,HighVolley});
        Play(g,Restock);
        Check(g.Hand.Contains(BowStrike) && g.Hand.Contains(HighVolley) && g.Discard.Contains(Conceal) && g.Distance==1,"Restock only attacks");
        const string ready="SC53-1191-G6XR0XP4XP3XE0XP10P10P13E0XP13P13P13E0XP13P13C3XR0XP3XP00C2XR0XC0XR0XC0XR0XP3XP00P13E0XP4XP10P03P13P0XE0XP03P03P03E0XP03P03C2XR0XP50P03P13E0XP40P03P23E0XP03P03P0XE0XP13P13P13E0XP43C1XR0X";
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out var geared),"Equipped archer replay");
        g=geared.Fight;
        Check(g.Hand.Count==6 && g.Distance==3,"Opening quiver draws exactly one");
        Play(g,Dust);
        Check(g.Hand.Count==6 && g.Distance==6,"No second quiver draw");
        g.Center.Health=50;
        Check(g.PreviewAttack(DoubleShot,g.Center)==9,"Two different range bonuses");
        Play(g,DoubleShot);
        Check(g.Center.Health==41 && g.Distance==4,"Arrow bonuses at six and five");
        string code=System.IO.File.ReadAllText("Tests/ArcherArtsReady.txt").Trim();
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var close),"Close combo replay");
        g=close.Fight;
        Check(g.Play(0,g.Boss) && g.Play(0,g.Boss) && g.Play(2,g.Boss) && g.Boss.Health==24 &&
            g.Distance==3 && g.Grain==0,"14 damage in three grain");
        string full=System.IO.File.ReadAllText("Tests/ArcherArtsReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Complete && won.Archer &&
            !won.Recalled && won.ReplayCode==full,"G6X three-act victory");
        foreach(Card card in System.Enum.GetValues(typeof(Card))) if(card>=Lure && card<=Restock)
            Check(System.Linq.Enumerable.Contains(won.Deck,card),"Draft "+card);
        Console.WriteLine("PASS G6X 14 tactics, exclusive equipment, all drops and purchases, 14 damage combo and three acts");
    }

    static void ArcherTianChecks()
    {
        for(Card c=FlyingGeneral;c<=HalberdShot;c++) {
            var tactic=Battle.Cards[(int)c];
            Check(Battle.IsArcherExclusive(c) && !Battle.IsStarter(c) && Battle.RankOf(c)==CardRank.Tian &&
                tactic.Exhaust && tactic.Cost==(c==HalberdShot?3:2) && Battle.IsAttack(c)==(c==HalberdShot) &&
                Battle.NeedsTarget(c)==(c==HalberdShot),"Archer Tian "+c);
        }
        Check(Battle.Cards[(int)HalberdShot].Name=="辕门射戟","Halberd title");
        for(int distance=0;distance<=8;distance++) {
            var battle=new Battle(1,PreviousSingle);
            Play(battle,MasterArcher);
            for(int i=0;i<distance;i++) Play(battle,Conceal);
            bool boosted=distance>=2 && distance<=6;
            Check(battle.InArrowRange==boosted && battle.ArrowRainBase==(boosted?5:2) &&
                battle.SnipeBase==(boosted?6:3) && battle.BonusActive(Snipe)==boosted &&
                battle.BonusActive(ArrowRain)==boosted,"Expanded range "+distance);
            battle.Boss.Health=100;
            Check(battle.BossProtected && !battle.CanTarget(BowStrike,battle.Boss),"Commander protected");
            foreach(var unit in battle.Enemies)
                Check(battle.CanTarget(HalberdShot,unit) && battle.PreviewAttack(HalberdShot,unit)==6*distance,
                    "Halberd preview "+distance+" "+unit.Slot);
            Play(battle,HalberdShot,battle.Boss);
            Check(battle.Boss.Health==100-6*distance && battle.Distance==0 && battle.Exhausted.Contains(HalberdShot)
                && battle.BossProtected,"Halberd spends distance after damage "+distance);
        }
        var g=FollowLeftPath(72,1,"SC17").Fight;
        g.Boss.Health=100;
        g.Boss.Guard=2;
        Play(g,Dust);
        Play(g,Precision);
        Play(g,HalberdShot,g.Boss);
        Check(g.Center.IsBarricade && g.Center.Alive && g.Boss.Health==75 && !g.PrecisionReady,
            "Precision halberd bypasses barricade but respects guard");

        foreach(var attack in new[]{BowStrike,DoubleShot,LongShot,HighVolley,HalberdShot}) {
            g=new Battle(1,PreviousSingle);
            foreach(var unit in g.Enemies) unit.Health=100;
            Play(g,Dust);
            Play(g,FlyingGeneral);
            int predicted=g.PreviewAttack(attack,g.Center);
            Play(g,attack);
            Check(g.Center.Health==100-predicted && g.Distance==3 && !g.LostDistance && !g.KeepAttackDistance,
                "First attack keeps distance "+attack);
            Play(g,BowStrike);
            Check(g.Distance==2,"Second attack spends distance");
            Play(g,Thunder);
            g.EndRound();
            Check(g.KeepAttackDistance && g.Exhausted.Contains(FlyingGeneral),"Flying General renews on extra turn");
            Play(g,Lure);
            Check(g.Distance==0 && g.KeepAttackDistance,"Non-attack still spends distance");
        }
        g=new Battle(1,PreviousSingle);
        Play(g,Dust);
        Play(g,ArrowRain);
        Play(g,FlyingGeneral);
        Check(!g.KeepAttackDistance,"Earlier attack counts even if it spent no distance");

        g=new Battle(1,PreviousSingle);
        Play(g,Supply);
        Play(g,Supply);
        Play(g,LightningRide);
        Play(g,Unerring);
        int count=g.Hand.Count, grain=g.Grain;
        Play(g,Dust);
        Check(g.Grain==grain && g.Hand.Count==count+2 && g.EnteredRangeThisTurn,"One grain and two draws");
        Play(g,Lure);
        grain=g.Grain;
        Play(g,Dust);
        Check(g.Grain==grain-1 && g.Hand.Count==count+2,"No duplicate rewards on re-entry");
        Play(g,Dust);
        Play(g,Thunder);
        g.EndRound();
        Check(!g.EnteredRangeThisTurn && !g.GainedDistance && g.Distance==7,"Extra turn renews both rewards");
        count=g.Hand.Count;
        Play(g,Lure);
        Check(g.Hand.Count==count+2 && !g.GainedDistance && g.Distance==5,"Enter range from above");
        grain=g.Grain;
        Play(g,Conceal);
        Check(g.Grain==grain,"First increase after re-entry");

        g=new Battle(1,PreviousSingle);
        Play(g,MasterArcher);
        Play(g,Unerring);
        count=g.Hand.Count;
        Play(g,Conceal);
        Play(g,Conceal);
        Check(g.Hand.Count==count+2 && g.Distance==2,"Enter expanded range");
        Play(g,MountedArchery);
        Play(g,LightningRide);
        Play(g,Dust);
        Play(g,Dust);
        g.EndRound();
        Check(g.Distance==3 && g.Hand.Count==Battle.HandSize+2 && !g.GainedDistance && g.EnteredRangeThisTurn &&
            g.Grain==g.TurnGrain,"Mounted reset enters range without gaining distance");

        var run=new Campaign(1,PreviousCampaign,0,StarterSet.Archer);
        Check(run.Enter(0),"Archer Tian equipment test");
        g=run.Fight;
        g.Center.Health=100;
        g.Acquire(Treasure.GooseArrow);
        g.Acquire(Treasure.IronBow);
        Play(g,FlyingGeneral);
        Play(g,Dust);
        Check(g.PreviewAttack(DoubleShot,g.Center)==8,"Both arrow previews use distance six");
        Play(g,DoubleShot);
        Check(g.Center.Health==92 && g.Distance==6,"Both arrows retain the long-range treasure bonus");
        Console.WriteLine("PASS five archer Tian cards, range 0-8, first attack, extra turns, draws and grain");
    }

    static void FieryAssaultChecks()
    {
        var tactic=Battle.Cards[(int)FieryAssault];
        Check(tactic.Name=="侵略如火" && tactic.Cost==2 && tactic.Exhaust && Battle.IsArcherExclusive(FieryAssault) &&
            Battle.RankOf(FieryAssault)==CardRank.Di && !Battle.IsStarter(FieryAssault) && !Battle.IsAttack(FieryAssault),
            "Fiery Assault card");
        var g=new Battle(1,PreviousSingle);
        foreach(var enemy in g.Enemies) enemy.Health=100;
        Play(g,Dust);
        Play(g,QuickRetreat);
        Play(g,FieryAssault);
        Check(g.FieryAssaultActive && g.FieryAssaultBonus==0 && g.Exhausted.Contains(FieryAssault),"Fire activation");
        Play(g,LongShot);
        Check(g.Distance==2 && g.Center.Health==90 && g.FieryAssaultBonus==3,"Spend after long shot");
        g.DoubleShotHits(g.Center,out int first,out int second);
        Check(first==5 && second==6 && g.PreviewAttack(DoubleShot,g.Center)==11 && g.FieryAssaultBonus==3,
            "Second arrow previews first spend without consuming it");
        Play(g,DoubleShot);
        Check(g.Center.Health==79 && g.Distance==0 && g.FieryAssaultBonus==5,"Per-arrow fire");
        Play(g,LastShot);
        Check(g.Distance==3 && g.FieryAssaultBonus==5 && g.Center.Health==67,"Gaining distance preserves fire");
        Play(g,ArrowRain);
        Check(g.Center.Health==57 && g.Boss.Health==90,"Rain deals ten per enemy");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.FieryAssaultActive && g.FieryAssaultBonus==0,"Extra turn resets bonus only");
        Play(g,FieryAssault);
        Play(g,Lure);
        Check(g.Distance==1 && g.FieryAssaultBonus==2,"Non-attack spend and no duplicate multiplier");
        Play(g,DoubleShot);
        Check(g.Distance==0 && g.FieryAssaultBonus==3,"Only one point left to spend");
        g.EndRound();
        Check(g.FieryAssaultActive && g.FieryAssaultBonus==0,"Normal turn clears fire");

        g=new Battle(1,PreviousSingle);
        g.Boss.Health=100;
        Play(g,Dust);
        Play(g,Dust);
        Play(g,FieryAssault);
        Play(g,HalberdShot,g.Boss);
        Check(g.Boss.Health==64 && g.FieryAssaultBonus==6,"Halberd primes later attacks");
        Play(g,MountedArchery);
        Play(g,Dust);
        Play(g,Dust);
        Play(g,Thunder);
        g.EndRound();
        Check(g.Distance==3 && g.FieryAssaultBonus==0,"Mounted reset is not spending");
        Play(g,FlyingGeneral);
        Check(g.PreviewAttack(DoubleShot,g.Center)==4,"Free arrows do not preview fire");
        Play(g,DoubleShot);
        Check(g.Distance==3 && g.FieryAssaultBonus==0,"Flying General preserves distance");
        Play(g,FullDraw);
        Check(g.FieryAssaultBonus==2 && g.PreviewAttack(Snipe,g.Boss)==10,"Fire before multiplier");

        const string reward="SC53-7-G7XR0XP3XP00P11E0XP12P12P12";
        Check(RunAction.TryRead(reward,out _,out _,out _,out _,out var run) && run.CardRewards[1]==FieryAssault &&
            run.Continue(2) && System.Linq.Enumerable.Contains(run.Deck,FieryAssault),"G7X fire reward");
        Check(RunAction.TryRead(reward.Replace("G7X","G6X"),out _,out _,out _,out _,out run) &&
            !System.Linq.Enumerable.Contains(run.CardRewards,FieryAssault),"G6X keeps old rewards");
        Check(RunAction.TryRead("SC53-21-G7XR0XP3XP00P11C0XR0X",out _,out _,out _,out _,out run) && run.Shopping &&
            System.Linq.Enumerable.Any(run.Stock,o=>o.Tactic==FieryAssault && o.Price==60),"G7X fire shop");
        string ready=System.IO.File.ReadAllText("Tests/FieryAssaultReady.txt").Trim();
        Check(RunAction.TryRead(ready+"P3XP00",out _,out _,out _,out _,out run) && run.Fight.FieryAssaultActive &&
            run.Fight.FieryAssaultBonus==1 && run.Fight.Distance==2 && run.Fight.Grain==0,"G7X fire replay");
        Console.WriteLine("PASS G7X Fiery Assault, volley, two arrows, retention, resets, shop, rewards and replay");
    }

    static void StringWindChecks()
    {
        foreach(var role in new[]{StarterSet.Archer,StarterSet.ArcherFlow,StarterSet.Infantry,StarterSet.Cavalry,StarterSet.Shield}) {
            var old=new Campaign(1,"SC91",0,role);
            var now=new Campaign(1,"SC92",0,role);
            var pool=now.RegularCards();
            Check(pool.Remove(StringWind)==(role==StarterSet.Archer) &&
                System.Linq.Enumerable.SequenceEqual(pool,old.RegularCards()) &&
                System.Linq.Enumerable.SequenceEqual(now.Deck,old.Deck),"StringWind pool "+role);
        }
        Check(Battle.RankOf(StringWind)==CardRank.Di && Battle.IsArcherExclusive(StringWind) &&
            !Battle.NeedsTarget(StringWind) && !Battle.IsAttack(StringWind),"StringWind metadata");
        var g=new Battle(1);
        g.Center.Health=1000;
        Play(g,StringWind);
        Check(g.Grain==2 && g.StringWindActive && g.Exhausted.Contains(StringWind),"StringWind cost and exhaust");
        g.Hand.Add(StringWind);
        Check(g.Blocked(g.Hand.Count-1)!=null,"No stacked StringWind");
        Play(g,DrawString);
        g.DoubleShotHits(g.Center,out int first,out int second);
        Check(first==50 && second==20 && g.BowPower==3 && g.Distance==0,"StringWind preview");
        g.Hand.Add(DoubleShot);
        Check(g.Commit(g.Hand.Count-1,g.Center),"Commit double shot");
        g.ResolveCardContact();
        Check(g.Pending.HasValue && g.Distance==0 && g.BowPower==0,"No gain between arrows");
        g.ResolveCardContact();
        Check(!g.Pending.HasValue && g.Distance==1 && g.Center.Health==930,"Gain once after both arrows");
        Play(g,Thunder); Next(g);
        Play(g,DrawString); Play(g,ChaseWind); Play(g,BowStrike);
        Check(g.Distance==1 && g.WindDrawsLeft==2,"Distance spent before gain, triggers ChaseWind next turn");

        g=new Battle(1);
        Play(g,StringWind);
        Play(g,SteadyBreath); Play(g,RelaxString);
        Play(g,SteadyBreath); Play(g,RelaxString);
        Check(g.Distance==0,"Separate spends below three never add up");
        Play(g,DrawString); Play(g,FeintShot);
        Check(g.Distance==0 && g.BowPower==3,"Feint preserves power");
        Play(g,RelaxString);
        Check(g.Distance==1 && g.BowPower==0,"Non-attack release");
        foreach(int amount in new[]{3,5}) {
            g=new Battle(1);
            Play(g,StringWind); Play(g,NockedArrow); Play(g,DrawString);
            if(amount==5) Play(g,SteadyBreath);
            Play(g,BowStrike);
            Check(g.BowPower==amount/2 && g.Distance==(amount==5?1:0),"Actual half cost "+amount);
        }
        g=new Battle(1);
        foreach(var enemy in g.Enemies) enemy.Health=1000;
        Play(g,StringWind); Play(g,DrawString); Play(g,Dust); Play(g,Barrage);
        Check(g.Distance==1 && g.BowPower==0 && g.ArrowsLeft==0,"Gain only after entire barrage");
        Play(g,MoonBow); Play(g,MoonBow); Play(g,SunShot);
        Check(g.Distance==2 && g.BowPower==0,"Full release once for all targets");
        g.Center.Health=1;
        Play(g,DrawString); Play(g,OpportunityShot);
        Check(g.Distance==3 && g.BowPower==3,"Kill refund still counts as a spend");
        Play(g,TwinEagles,g.Enemies[1]);
        Check(g.Distance==4 && g.BowPower==0,"Two targets, one spend");
        var offer=RoadRun("SC92-160-GAXR0XP20");
        Check(offer.CardRewards[0]==StringWind && offer.Continue(1) &&
            System.Linq.Enumerable.Contains(RoadRun(offer.ReplayCode).Deck,StringWind),"StringWind reward replay");
        var shop=RoadRun("SC92-118-GAXR0XP00P3XP1XE0XP01C2XR0XJ00C0XR1XJ00C0XR1X");
        Check(shop.Stock[7].Tactic==StringWind && shop.Stock[7].Price==60 && shop.Buy(7) &&
            System.Linq.Enumerable.Contains(RoadRun(shop.ReplayCode).Deck,StringWind),"StringWind shop replay");
        const string hand="SC92-653-GAXR0XP01P10P10C1XR1XK0XP00P02P12C2XR1XP02P20E0XP00C2XR2X";
        Check(RoadRun(hand).Fight.Hand[0]==StringWind,"StringWind in hand");
        var shot=RoadRun(hand+"P0XP1XP20").Fight;
        Check(shot.StringWindActive && shot.BowPower==0 && shot.StringWindGain==1 && shot.Distance==3,
            "StringWind restores attack distance on replay");
    }

    static void BowPowerChecks()
    {
        foreach(bool attackAfter in new[]{false,true}) {
            var quietTurn=new Battle(1);
            Play(quietTurn,HoldBreath);
            Check(quietTurn.BowPower==2,"Hold Breath grants the first two power immediately");
            if(attackAfter) Play(quietTurn,FeintShot);
            Check(quietTurn.BowPower==2 && quietTurn.BonusActive(HoldBreath)==!attackAfter,
                "A later attack cancels only the end-of-turn bonus");
            Play(quietTurn,Thunder);
            quietTurn.EndRound();
            Check(quietTurn.BowPower==(attackAfter?2:4),"Check the entire turn for Hold Breath");
        }
        StringWindChecks();
        const string combo="SC93-161-GAXR0XP00P2XP2XE0XP21C4XR1XP00C3XR0XJ01C0XR0XK0XK0XK0X";
        var volleyHand=RoadRun(combo).Fight.Hand;
        Check(volleyHand[1]==VolleyPower && volleyHand[3]==DoubleShot &&
            RoadRun(combo+"P1XP20").Fight.BowPower==1,"SC93 volley replay");
        var volley=new Battle(1);
        foreach(var enemy in volley.Enemies) enemy.Health=1000;
        Play(volley,VolleyPower); Play(volley,StringWind); Play(volley,DrawString);
        Play(volley,DoubleShot);
        Check(volley.BowPower==1 && volley.Distance==1,"Second arrow builds power for next card");
        Play(volley,Dust); Play(volley,Dust); Play(volley,Barrage);
        Check(volley.BowPower==3 && volley.Distance==0,"Volley capped at three before bonuses");
        Play(volley,CarvedBow); Play(volley,Dust); Play(volley,Barrage);
        Check(volley.BowPower==4 && volley.Distance==1,"Volley gain doubled after paying for attack");
        volley.Center.Health=1;
        Play(volley,DoubleShot);
        Check(volley.BowPower==0 && volley.Distance==1,"No power for a cancelled second arrow");
        Play(volley,TwinEagles,volley.Enemies[1]);
        Check(volley.BowPower==0,"Copied damage is not another arrow");
        volley.Hand.Add(VolleyPower);
        Check(volley.Blocked(volley.Hand.Count-1)!=null && volley.Exhausted.Contains(VolleyPower),"One volley power");
        int[] costs={1,0,1,1,1,0,1,2,1,2,1,2,2,2,0,1,1,2,3,2,3};
        for(Card card=DrawString;card<=SunShot;card++) {
            var info=Battle.Cards[(int)card];
            bool single=card==FeintShot || card==CloudPiercer || card==TwinEagles || card==OpportunityShot || card==HeartShot;
            Check(Battle.IsArcherExclusive(card) && !Battle.IsStarter(card) && info.Cost==costs[card-DrawString] &&
                Battle.RankOf(card)==(card<=FeintShot?CardRank.Xuan:card<=OpportunityShot?CardRank.Di:CardRank.Tian) &&
                Battle.IsAttack(card)==(single || card==SunShot) && Battle.NeedsTarget(card)==single,"Bow card "+card);
        }
        foreach(var set in new[]{StarterSet.Archer,StarterSet.ArcherFlow,StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Shield}) {
            var c=new Campaign(1,set==StarterSet.ArcherFlow?"SC98":Campaign.Version,0,set,
                startingWins:set==StarterSet.ArcherFlow?0:CardGroup.Limit);
            for(Treasure item=Treasure.DragonString;item<=Treasure.YangBow;item++)
                Check(c.AvailableTreasure(item)==(set==StarterSet.Archer),"Power treasure restriction "+set);
        }
        foreach(var bad in new[]{"SC53-1-GAX","SC55-1-GAX","SC56-1-G:X","SC56-1-GBX","SC56-1-DAX"})
            Check(!RunAction.TryRead(bad,out _,out _),"Reject "+bad);
        var seen=new System.Collections.Generic.HashSet<string>();
        foreach(string row in System.IO.File.ReadAllLines("Tests/BowPowerChecks.txt")) {
            var pair=row.Split(' ');
            string key=pair[0], code=pair[1];
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var c) && c.ReplayCode==code &&
                c.BowPowerEnabled && seen.Add(key),"GAX replay "+key);
            bool drop=key.StartsWith("drop"), equipment=key.StartsWith("treasure");
            if(drop || equipment) {
                var item=(Treasure)Enum.Parse(typeof(Treasure),key.Substring(drop?4:8));
                Check(Battle.IsPowerTreasure(item) && (drop ? System.Linq.Enumerable.Contains(c.DroppedTreasures,item) :
                    System.Linq.Enumerable.Any(c.Stock,o=>o.Equipment==item && o.Price==80)),key);
                if(drop && item==Treasure.SteelBow) {
                    var next=new Battle(1,c.RulesVersion,new RunRandom(1),new System.Text.StringBuilder(),Room.Skirmish,1,c);
                    Check(next.BowPower==3 && next.Distance==3,"Steel bow charges at deployment alongside archer distance");
                }
                continue;
            }
            bool shop=key.StartsWith("shop"), ready=key.StartsWith("ready");
            Card card=(Card)Enum.Parse(typeof(Card),key.Substring(shop?4:ready?5:6));
            Check(card>=DrawString && card<=OpportunityShot,"Only ordinary bow cards "+card);
            if(shop) Check(System.Linq.Enumerable.Any(c.Stock,o=>o.Tactic==card && o.Price==(card<=FeintShot?30:60)),key);
            else if(!ready) Check(System.Linq.Enumerable.Contains(c.CardRewards,card),key);
            else {
                var f=c.Fight;
                Check(f.Play(f.Hand.IndexOf(card),Battle.NeedsTarget(card)?f.FrontTarget:null) &&
                    RunAction.TryRead(c.ReplayCode,out _,out _,out _,out _,out var copy) && copy.ReplayCode==c.ReplayCode &&
                    copy.Fight.BowPower==f.BowPower && copy.Fight.BowLimit==f.BowLimit && copy.Fight.Grain==f.Grain &&
                    copy.Fight.Guard==f.Guard && copy.Fight.Distance==f.Distance &&
                    string.Join(",",copy.Fight.Hand)==string.Join(",",f.Hand),"Play and replay "+key);
            }
        }
        Check(seen.Count==63,"All 17 draft cards and six treasures");
        string full=System.IO.File.ReadAllText("Tests/CloudPiercerReady.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var run) &&
            run.Fight.PreviewAttack(CloudPiercer,run.Fight.FrontTarget)==230 && run.Fight.AtFullTension,"Playable 230 damage");

        var g=new Battle(1);
        g.Center.Health=1000;
        g.Center.Guard=50;
        g.Hand.Add(PullString);
        Check(!g.Play(g.Hand.Count-1),"Pull requires distance");
        Play(g,FallBackDraw);
        Play(g,PullString);
        Play(g,MoonBow);
        Check(g.BowPower==10 && g.Distance==0 && g.Exhausted.Contains(PullString),"Gain, pay distance and cap");
        Play(g,FeintShot);
        Check(g.AtFullTension && g.Center.Guard==30 && g.Center.Health==1000,"Feint preserves power and respects guard");
        Play(g,Precision);
        Check(g.PreviewAttack(CloudPiercer,g.Center)==345 && g.AtFullTension,"Precision multiplies power, preview pure");
        Play(g,CloudPiercer);
        Check(g.Center.Health==655 && g.Center.Guard==30 && g.BowPower==0,"Pierce only at full");
        Play(g,SteadyBreath);
        Play(g,AwaitOpening);
        Check(g.BowPower==2 && g.Guard==40,"Guard without consuming");
        Play(g,HoldBreath);
        Play(g,Thunder);
        g.EndRound();
        Check(g.BowPower==4,"Earlier attacks prevent quiet bonus");
        Play(g,HoldBreath);
        Play(g,StandStill);
        Play(g,Thunder);
        g.EndRound();
        Check(g.BowPower==10 && g.Hand.Count==7,"Quiet bonus and two extra cards");
        Play(g,HeavyBow);
        Check(g.BowLimit==15 && !g.AtFullTension,"Raised limit");
        g.Hand.Clear();
        Play(g,RelaxString);
        Check(g.Hand.Count==5 && g.BowPower==0 && g.Exhausted.Contains(RelaxString),"Release draws one per pair");
        g=new Battle(1);
        Play(g,RestDraw);
        g.EndRound();
        Check(g.BowPower==6,"Save two grain");
        Play(g,SustainedDraw);
        Play(g,Thunder);
        g.EndRound();
        Check(g.BowPower==8,"Gain on extra turn");
        Play(g,CarvedBow);
        Play(g,Nock);
        Check(g.AtFullTension,"Double gain");
        Play(g,NockedArrow);
        Play(g,Thunder);
        g.EndRound();
        g.Center.Health=1000;
        g.Center.Guard=60;
        g.DoubleShotHits(g.Center,out int first,out int second);
        Check(first==120 && second==20,"Double shot previews");
        Play(g,DoubleShot);
        Check(g.Center.Health==880 && g.Center.Guard==40 && g.BowPower==5,"Only first arrow benefits even with retention");
        Play(g,ArrowRain);
        Check(g.BowPower==5,"Volley keeps power");
        Play(g,HeartShot);
        Check(g.Center.Health==730 && g.Center.Guard==20 && g.BowPower==0,"Heart shot uses triple power and ignores guard");

        g=new Battle(1);
        foreach(var enemy in g.Enemies) enemy.Health=1000;
        Play(g,NockedArrow);
        Play(g,DrawString);
        Play(g,Dust);
        Play(g,Barrage);
        int loss=0;
        foreach(var enemy in g.Enemies) loss+=1000-enemy.Health;
        Check(loss==120 && g.Distance==0 && g.BowPower==1 && !g.HalfDrawReady,
            "Three random shots, one power bonus, odd cost rounds up");
        Play(g,BowStrike);
        Check(g.BowPower==0,"Second attack consumes remaining power");
        g=new Battle(1);
        Play(g,NockedArrow);
        Play(g,MoonBow);
        Play(g,FeintShot);
        Check(!g.HalfDrawReady && g.BowPower==6,"Feint counts as first attack without consuming power");
        Play(g,BowStrike);
        Check(g.BowPower==0,"No half-cost after feint");

        g=new Battle(1);
        g.Hand.Add(SunShot);
        Check(!g.Play(g.Hand.Count-1),"Need full tension");
        Play(g,MoonBow);
        Play(g,MoonBow);
        g.Center.Health=600;
        g.Center.Guard=100;
        Play(g,SunShot);
        Check(g.Center.Health==400 && g.Center.Guard==100 && g.BowPower==0,"Sun shot consumes once across targets");
        g=new Battle(1);
        Play(g,DrawString);
        g.Center.Health=1;
        Play(g,OpportunityShot);
        Check(g.BowPower==3,"Refund on kill");
        g.Enemies[1].Health=g.Enemies[2].Health=g.Boss.Health=1000;
        Play(g,TwinEagles,g.Enemies[1]);
        Check(g.BowPower==0 && g.Enemies[1].Health==940 && g.SecondEagleTarget!=g.Enemies[1] &&
            g.SecondEagleTarget.Health==940,"Second eagle copies the empowered hit");

        var owner=new Campaign(1,Campaign.Version,0,StarterSet.Archer);
        Check(owner.Enter(0),"Archer encounter");
        g=owner.Fight;
        g.Acquire(Treasure.DragonString);
        g.Acquire(Treasure.ThumbRing);
        g.Acquire(Treasure.TigerBow);
        g.Acquire(Treasure.EagleArrow);
        g.Acquire(Treasure.YangBow);
        Play(g,DrawString);
        Play(g,DrawString);
        Check(g.BowPower==7 && g.BowLimit==15,"Ring once and dragon string");
        g.EndRound();
        Check(g.BowPower==9,"Tiger bow");
        Play(g,MoonBow);
        Check(g.AtFullTension && g.ArrowDamage(CloudPiercer)==660,"Full Yang bow");
        g.Hand.Clear();
        Play(g,CloudPiercer,g.FrontTarget);
        Check(g.Hand.Count==2 && g.BowPower==0,"Eagle arrow draws");
        Console.WriteLine("PASS GAX 23 bow cards, 6 exclusive treasures, 63 checkpoints, 230 damage and replay");
    }

    static void ArcherFlowChecks()
    {
        int[] costs={0,0,1,1,0,1,1,2,1,1,0,1,2,1};
        for(Card c=Tumble;c<=FillQuiver;c++) {
            var tactic=Battle.Cards[(int)c];
            Check(Battle.IsArcherExclusive(c) && !Battle.IsStarter(c) && tactic.Cost==costs[c-Tumble] &&
                Battle.RankOf(c)==(c<=QuickStep ? CardRank.Xuan : CardRank.Di) &&
                tactic.Exhaust==(c==Tumble || c==LightPack || c==Bide || c==Flow || c==Hare || c==PerfectAim) &&
                Battle.IsAttack(c)==(c==TrialShot) && Battle.NeedsTarget(c)==(c==TrialShot),"Draw tactic "+c);
        }
        var seen=new System.Collections.Generic.HashSet<string>();
        foreach(string line in System.IO.File.ReadAllLines("Tests/ArcherFlowReplays.txt")) {
            var pair=line.Split(' ');
            bool shop=pair[0].StartsWith("shop"), ready=pair[0].StartsWith("ready");
            Card card=(Card)Enum.Parse(typeof(Card),pair[0].Substring(shop?4:ready?5:6));
            Check(card>=Tumble && card<=FillQuiver && seen.Add(pair[0]),"Distinct draw checkpoint");
            Check(RunAction.TryRead(pair[1],out _,out _,out _,out _,out var run) && run.Archer &&
                run.ReplayCode==pair[1],"G9X replay "+pair[0]);
            if(shop) {
                Check(run.Shopping && System.Linq.Enumerable.Any(run.Stock,o=>o.Tactic==card &&
                    o.Price==(card<=QuickStep?30:60)),"Shop "+card);
            } else if(ready) {
                var f=run.Fight;
                int pick=card==ScoutPath?5:card==HoldFire?11:card==FreeStep?0:Battle.RequiresChoice(card)?1:-1;
                Check(f.Play(f.Hand.IndexOf(card),card==TrialShot?f.FrontTarget:null,pick) &&
                    RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var copy) && copy.ReplayCode==run.ReplayCode &&
                    copy.Fight.Distance==f.Distance && copy.Fight.Grain==f.Grain &&
                    string.Join(",",copy.Fight.Hand)==string.Join(",",f.Hand) &&
                    string.Join(",",copy.Fight.Deck)==string.Join(",",f.Deck) &&
                    string.Join(",",copy.Fight.Discard)==string.Join(",",f.Discard),"Play and replay "+card);
            } else {
                Check(System.Linq.Enumerable.Contains(run.CardRewards,card),"Reward "+card);
                Check(RunAction.TryRead(pair[1].Replace("G9X","G8X"),out _,out _,out _,out _,out var old) &&
                    !System.Linq.Enumerable.Any(old.CardRewards,c=>c>=Tumble && c<=FillQuiver),"G8X reward pool");
            }
        }
        Check(seen.Count==42,"Fourteen draw tactics rewarded, stocked and played");
        const string scout="SC53-6-G9XR0XP3XP00C1XR0XE0X";
        foreach(var bad in new[]{"P3X","V30001","V30007","V30009","V3000X","L30005","V90005","V300","V00000"})
            Check(!RunAction.TryRead(scout+bad,out _,out _),"Reject invalid pick "+bad);

        var g=new Battle(1,PreviousSingle);
        g.Hand.Clear();
        g.Deck.Clear();
        g.Hand.Add(ScoutPath);
        g.Deck.Add(TrialShot);
        g.Discard.AddRange(new[]{BowStrike,BowGuard,Conceal,Precision});
        var top=g.ChoiceCards(0);
        Check(top.Count==3 && top[0]==TrialShot && !g.Play(0,discardIndex:7) && g.Grain==3 &&
            g.Deck.Count==1 && g.Discard.Count==4 && g.Hand.Count==1,"Preview and rejection do not commit");
        Check(g.Play(0,discardIndex:5) && g.Hand[0]==top[0] && g.Hand[1]==top[2] &&
            g.Discard[0]==top[1] && g.Deck.Count==2,"Scout across shuffle");
        g.Hand.Clear();
        for(int i=0;i<9;i++) g.Hand.Add(BowGuard);
        g.Hand.Add(ScoutPath);
        Check(!g.Play(9,discardIndex:3) && g.Play(9,discardIndex:2) && g.Hand.Count==10,"Scout respects hand limit");
        g=new Battle(1,PreviousSingle);
        g.Hand.Clear();
        g.Hand.Add(LightPack);
        Check(!g.Play(0,discardIndex:1),"Cannot discard self");
        g.Hand.AddRange(new[]{TrialShot,BowGuard,Conceal});
        Check(g.Play(0,discardIndex:2) && g.Hand.Count==4 && g.Discard[0]==BowGuard && g.Exhausted.Contains(LightPack),"Light pack order");
        g.Hand.Add(HoldFire);
        Check(g.Play(4,discardIndex:0) && g.Hand.Count==4 && g.Distance==0,"Choose none");
        g.Hand.Add(HoldFire);
        Check(g.Play(4,discardIndex:15) && g.Hand.Count==4 && g.Distance==2,"Exchange four");
        g.Hand.Add(FreeStep);
        Check(!g.Play(4,discardIndex:2) && g.Play(4,discardIndex:1) && g.Distance==0 && g.Hand.Count==6,"Advance");

        g=new Battle(1,PreviousSingle);
        g.Hand.Clear();
        for(int i=0;i<24;i++) g.Deck.Add(BowGuard);
        g.Center.Health=50;
        Play(g,Bide);
        Check(g.Hand.Count==2 && g.BonusActive(Bide),"Bide at zero");
        Play(g,Hare);
        g.Hand.Add(Hare);
        Check(g.Hand.Count==5 && g.Distance==3 && !g.Play(4),"Hare needs zero");
        g.Hand.Clear();
        Play(g,Tumble);
        Play(g,Bide);
        Play(g,DoubleBack);
        Check(g.Distance==4 && g.Hand.Count==3 && !g.BonusActive(DoubleBack),"One way movement");
        Play(g,Flow);
        Play(g,BowStrike);
        Check(g.Hand.Count==5 && g.MovedBothWays && g.BonusActive(DoubleBack),"Flow first pair");
        Play(g,DrawBow);
        Play(g,BowStrike);
        Play(g,DoubleBack);
        Check(g.Hand.Count==8,"Flow once and double back draws three");
        Play(g,Thunder);
        g.EndRound();
        g.Hand.Clear();
        g.Center.Health=50;
        Play(g,BowStrike);
        Play(g,ChaseWind);
        g.Hand.Add(QuickStep);
        var choices=g.ChoiceCards(0);
        Check(choices.Count==4 && g.Play(0,discardIndex:8) && g.Hand.Count==3 &&
            g.Discard[g.Discard.Count-2]==choices[3],"Quick step includes wind and reverse-order flow");

        g=new Battle(1,PreviousSingle);
        g.Center.Health=100;
        g.Hand.Clear();
        Play(g,Meteor);
        Play(g,DoubleShot);
        Check(g.Hand.Count==1 && g.MeteorDrawsLeft==2,"Meteor counts cards, not hits");
        Play(g,Meteor);
        int hp=g.Center.Health;
        Play(g,TrialShot);
        Check(g.Center.Health==hp-2 && g.Hand.Count==3,"Trial shot draws plus meteor");
        Play(g,ArrowRain);
        Play(g,BowStrike);
        Check(g.Hand.Count==4 && g.MeteorDrawsLeft==0,"Meteor shared cap including area attacks");
        g.EndRound();
        Check(!g.MeteorActive,"Meteor expires");
        g=new Battle(1,PreviousSingle);
        g.Hand.Clear();
        Play(g,PerfectAim);
        g.Center.Health=g.Enemies[1].Health=1;
        Play(g,ArrowRain);
        Check(g.KilledThisTurn && g.Grain==1 && g.Hand.Count==2,"First kill only on area attack");
        Play(g,Thunder);
        g.EndRound();
        Check(!g.KilledThisTurn && g.PerfectAimActive,"Reset kill on extra turn");
        g.Hand.Clear();
        g.Enemies[2].Health=1;
        Play(g,TrialShot,g.Enemies[2]);
        Check(g.Hand.Count==3 && g.Grain==3,"First kill pays again");
        g=new Battle(1,PreviousSingle);
        g.Hand.Clear();
        g.Deck.Clear();
        g.Deck.AddRange(new[]{BowGuard,TrialShot,Conceal,ArrowRain});
        g.Discard.Add(Snipe);
        Play(g,FillQuiver);
        Check(g.Hand.Count==2 && g.Hand.Contains(ArrowRain) && g.Hand.Contains(TrialShot) &&
            g.Deck.Count==2 && g.Discard.Contains(Snipe),"Take distinct attacks from deck only");
        g=new Battle(1,PreviousSingle);
        g.Hand.Clear();
        for(int i=0;i<9;i++) g.Hand.Add(BowGuard);
        g.Hand.Add(QuickStep);
        Card drawn=g.Deck[g.Deck.Count-1];
        Check(g.Play(9,discardIndex:512) && g.Hand.Count==9 && g.Discard[0]==drawn,"Select tenth visible card");
        const string sequence="Tests/ArcherFlowReady.txt";
        string combo=System.IO.File.ReadAllText(sequence).Trim();
        foreach(string moves in new[]{"P2XP10","P10P1X"}) {
            Check(RunAction.TryRead(combo+moves,out _,out _,out _,out _,out var replay) &&
                replay.Fight.FlowActive && replay.Fight.MovedBothWays && replay.Fight.Distance==2 &&
                replay.Fight.Grain==1 && replay.Fight.Hand.Count==5 &&
                replay.Fight.Center.Health==(moves=="P2XP10"?0:2),"Flow triggers in either order "+moves);
        }
        string full=System.IO.File.ReadAllText("Tests/ArcherFlowReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Archer && won.Complete &&
            !won.Recalled && won.ReplayCode==full &&
            System.Linq.Enumerable.Count(won.Deck,c=>c>=Tumble && c<=FillQuiver)==13,"G9X three-act victory");
        Console.WriteLine("PASS G9X 14 archer draw cards, 42 checkpoints, movement, choices, shuffle, replay and three acts");
    }

    static void ArcherManeuvers()
    {
        int[] costs={0,1,1,0,1,1,2,3,2,1,2,1};
        for(Card c=DrawBow;c<=Stockpile;c++) {
            var tactic=Battle.Cards[(int)c];
            Check(Battle.IsArcherExclusive(c) && !Battle.IsStarter(c) && tactic.Cost==costs[c-DrawBow] &&
                Battle.RankOf(c)==(c<=BreakWind ? CardRank.Xuan : CardRank.Di) &&
                tactic.Exhaust==(c==DrawBow || c==ShedGuard || c==SwiftWind) &&
                Battle.IsAttack(c)==(c==RetreatingShot || c==Barrage || c==Hunt) &&
                Battle.NeedsTarget(c)==(c==RetreatingShot),"Maneuver "+c);
        }
        var seen=new System.Collections.Generic.HashSet<string>();
        foreach(var line in System.IO.File.ReadAllLines("Tests/ArcherManeuverReplays.txt")) {
            var pair=line.Split(' ');
            bool shop=pair[0].StartsWith("shop"), ready=pair[0].StartsWith("ready");
            Card card=(Card)Enum.Parse(typeof(Card),pair[0].Substring(shop?4:ready?5:6));
            Check(card>=DrawBow && card<=Stockpile && seen.Add(pair[0]),"Distinct maneuver checkpoint");
            Check(RunAction.TryRead(pair[1],out _,out _,out _,out _,out var run) && run.Archer &&
                run.ReplayCode==pair[1],"G8X replay "+pair[0]);
            if(shop) {
                Check(run.Shopping && System.Linq.Enumerable.Any(run.Stock,o=>o.Tactic==card &&
                    o.Price==(card<=BreakWind?30:60)),"Shop "+card);
            } else if(ready) {
                var fight=run.Fight;
                Check(fight.Play(fight.Hand.IndexOf(card),Battle.NeedsTarget(card)?fight.FrontTarget:null),"Play "+card);
                Check(RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var copy) &&
                    copy.Fight.Distance==fight.Distance && copy.Fight.Grain==fight.Grain && copy.Fight.Guard==fight.Guard &&
                    string.Join(",",copy.Fight.Hand)==string.Join(",",fight.Hand),"Play and replay "+card);
                for(int i=0;i<4;i++) Check(copy.Fight.Enemies[i].Health==fight.Enemies[i].Health,"Same hits "+card);
            } else {
                Check(System.Linq.Enumerable.Contains(run.CardRewards,card),"Reward "+card);
                Check(RunAction.TryRead(pair[1].Replace("G8X","G7X"),out _,out _,out _,out _,out var old) &&
                    !System.Linq.Enumerable.Any(old.CardRewards,c=>c>=DrawBow && c<=Stockpile),"Old reward pool");
            }
        }
        Check(seen.Count==36,"All twelve maneuvers rewarded, stocked and played");
        var g=new Battle(1,PreviousSingle);
        g.Center.Health=100;
        g.Hand.Add(BreakWind);
        g.Hand.Add(Barrage);
        Check(!g.Play(g.Hand.Count-2) && !g.Play(g.Hand.Count-1) && g.Grain==3,"Need one distance");
        Play(g,SwiftWind);
        Play(g,DrawBow);
        Check(g.Distance==3 && g.Exhausted.Contains(DrawBow) && g.Exhausted.Contains(SwiftWind),"First gain +2");
        Play(g,RetreatingShot);
        Check(g.Distance==3 && g.Center.Health==98,"No retreat at distance three");
        Play(g,RangeGuard);
        Check(g.Distance==1 && g.Guard==6,"Guard before spending");
        Play(g,RetreatingShot);
        Check(g.Distance==3 && g.Center.Health==96,"Retreat from close range");
        Play(g,BowGuard);
        Play(g,ShedGuard);
        Check(g.Distance==6 && g.Guard==0 && g.Exhausted.Contains(ShedGuard),"Odd guard rounds down");
        Play(g,Stockpile);
        Play(g,Stockpile);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && !g.Stockpiling && g.Grain==6 && g.TurnGrain==6,"Reserve cap on extra turn");
        int before=g.Hand.Count;
        Play(g,Calibrate);
        Check(g.Distance==4 && !g.GainedDistance && !g.LostDistance && g.Hand.Count==before+1,"Exact calibration");
        Play(g,DrawBow);
        Check(g.Distance==7,"Swift Wind refreshed on extra turn");
        g.EndRound();
        Check(g.Grain==3,"Grain expires");
        Play(g,Stockpile);
        Play(g,LongShot);
        g.EndRound();
        Check(g.Grain==5,"Reserve uses ending distance");

        g=new Battle(1,PreviousSingle);
        foreach(var unit in g.Enemies) unit.Health=100;
        Play(g,Roam);
        Play(g,Dust);
        Play(g,Dust);
        before=g.Hand.Count;
        Play(g,LongShot);
        Check(g.RoamDrawsLeft==2 && g.Hand.Count==before+1,"Three distance at once draws one");
        Play(g,Roam);
        Play(g,DoubleShot);
        Check(g.RoamDrawsLeft==0 && g.Hand.Count==before+3,"Two arrows draw twice under shared cap");
        Play(g,BreakWind);
        Check(g.Distance==0 && g.Hand.Count==before+5,"Break Wind draws two");
        Play(g,Thunder);
        g.EndRound();
        Check(!g.Roaming,"Roam expires");
        Play(g,FieryAssault);
        Play(g,ArrowMomentum);
        Play(g,Dust);
        int hp=0;
        foreach(var unit in g.Enemies) hp+=unit.Health;
        Play(g,Barrage);
        foreach(var unit in g.Enemies) hp-=unit.Health;
        Check(hp==12 && g.FieryAssaultBonus==3 && g.MomentumBonus==1 && g.Distance==0,
            "Three random arrows deal 3, 4, 5 and count as one card");
        Check(g.PreviewAttack(DoubleShot,g.Center)==12,"Both arrows receive momentum");
        Play(g,DoubleShot);
        Check(g.MomentumBonus==2 && g.PreviewAttack(Hunt,g.Center)==8,"Momentum stacks per card");
        g.EndRound();
        Check(!g.MomentumActive && g.MomentumBonus==0 && g.FieryAssaultBonus==0,"Attack bonuses expire");
        g=new Battle(1,PreviousSingle);
        foreach(var unit in g.Enemies) unit.Health=3;
        g.Boss.Health=100;
        Play(g,Hunt);
        Check(g.Distance==6 && g.Boss.Health==97,"Hunt gains two for each kill and hits protected boss");
        Play(g,FlyingGeneral);
        Play(g,Thunder);
        g.EndRound();
        Play(g,Barrage);
        Check(g.Distance==6 && g.Boss.Health==79 && !g.KeepAttackDistance,"Free barrage retains shot count and distance");
        string code=System.IO.File.ReadAllText("Tests/BarrageReady.txt").Trim();
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var replay),"Barrage opening");
        g=replay.Fight;
        Check(g.Commit(4) && g.ArrowsLeft==3 && g.Grain==0 && g.Distance==3,"Lock arrow count on commit");
        for(int i=0;i<3;i++) {
            Check(g.PendingTarget.Alive,"Arrow targets a living unit");
            g.ResolveCardContact();
            Check(g.ArrowsLeft==2-i && g.Distance==2-i,"Consume one per hit");
        }
        Check(!g.Pending.HasValue && g.Boss.Health==9 && !g.Enemies[0].Alive && !g.Enemies[2].Alive,
            "Retarget after defeat");
        string full=System.IO.File.ReadAllText("Tests/ArcherManeuversReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Complete && won.Archer &&
            !won.Recalled && won.ReplayCode==full,"G8X three-act victory");
        for(Card card=DrawBow;card<=Stockpile;card++)
            Check(System.Linq.Enumerable.Contains(won.Deck,card),"G8X draft "+card);
        Console.WriteLine("PASS G8X twelve archer maneuvers, 36 checkpoints, firing sequence, guard, draws, grain and three acts");
    }

    static void ArcherChecks()
    {
        BowPowerChecks();
        ArcherFlowChecks();
        ArcherManeuvers();
        FieryAssaultChecks();
        ArcherTianChecks();
        ArcherArtsChecks();
        ArcherTacticsChecks();
        SnipeChecks();
        MountedArcheryChecks();
        ArrowRainChecks();
        foreach(string bad in new[]{"SC52-1-G1X","SC52-1-G2X","SC52-1-G3X","SC52-1-G4X","SC52-1-G5X","SC52-1-G6X","SC52-1-G7X","SC52-1-G8X","SC52-1-G9X","SC53-1-G0X","SC53-1-G1XG1X","SC53-1-I8XG1X","SC53-1-G1XD1X"})
            Check(!RunAction.TryRead(bad,out _,out _),"Reject archer header "+bad);
        var run=new Campaign(1,PreviousCampaign,0,StarterSet.Archer);
        Check(run.Enter(0) && run.ReplayCode=="SC53-1-G9XR0X","Archer replay header");
        var g=run.Fight;
        Check(g.Archer && g.Distance==3 && run.Deck.Count==9 && g.Deck.Count==4 &&
            Copies(g,BowStrike)==5 && Copies(g,BowGuard)==2 && Copies(g,Conceal)==1 && Copies(g,Precision)==1 &&
            string.Join(",",g.Hand)=="BowStrike,BowGuard,BowStrike,Conceal,Precision","Archer deck and opening");
        foreach(var c in run.Deck) Check(Battle.IsStarter(c) && Battle.IsArcherExclusive(c) &&
            Battle.RankOf(c)==CardRank.Huang && g.Cost(c)==(c==Precision?2:1),"Archer starter "+c);
        var target=g.FrontTarget;
        int hp=target.Health;
        Check(!g.Play(4,target) && !g.Play(3,target) && !g.Play(0) && g.Grain==3,"Archer targeting");
        Check(g.BonusActive(BowStrike) && g.PreviewAttack(BowStrike,target)==g.PreviewAttack(Strike,target)+1 &&
            g.Play(4) && g.Grain==1 && g.PrecisionReady,"Long shot and precision");
        Check(!g.Play(0) && g.PreviewAttack(BowStrike,target)==4 && g.PreviewAttack(BowStrike,target)==4 &&
            g.Commit(0,target) && g.PrecisionReady && g.Distance==3,"Wait for contact");
        g.Resolve();
        Check(target.Health==Math.Max(0,hp-4) && g.Distance==2 && !g.BonusActive(BowStrike) &&
            !g.PrecisionReady && g.BowDamage==g.StrikePower-1,"Precision on one long shot");
        Check(RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var copy) && copy.Archer &&
            copy.Fight.Distance==2 && !copy.Fight.PrecisionReady && copy.ReplayCode==run.ReplayCode,"Replay precision");
        Check(RunAction.TryRead("SC53-1-U01G1XR0XP4X",out _,out _,out _,out _,out copy) &&
            copy.Archer && copy.Fight.PrecisionReady,"Archer after unlock snapshot");
        g=copy.Fight;
        g.ChangeFormationBonus(2);
        Check(g.Play(1) && g.Guard==g.GuardValue && g.Guard==3 && g.PrecisionReady,"Guard keeps precision");
        g.EndRound();
        Check(!g.PrecisionReady && g.Distance==3,"No precision or opening bonus next round");

        g=new Battle(1,PreviousSingle);
        target=g.Center;
        target.Health=80;
        Play(g,Dust);
        hp=target.Health;
        Play(g,BowStrike,target);
        Check(g.Distance==2 && target.Health==hp-3 && g.PreviewAttack(BowStrike,target)==1,"Use distance before shot");
        Play(g,Precision);
        Play(g,Conceal);
        Check(g.PrecisionReady && g.Distance==3 && g.BonusActive(BowStrike),"Conceal restores long range");
        Play(g,BowStrike,target);
        Check(target.Health==hp-7 && g.Distance==2 && !g.PrecisionReady,"Only next attack amplified");
        for(int i=0;i<3;i++) Play(g,BowStrike,target);
        Check(g.Distance==0 && target.Health==hp-10,"Close shots and distance floor");
        Play(g,Precision);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && !g.PrecisionReady,"Extra turn expires precision");
        Play(g,Conceal);
        Play(g,Precision);
        g.ChangeMorale(-2);
        Play(g,BowStrike,target);
        Check(!g.PrecisionReady && g.Distance==0,"Zero damage still spends shot and precision");
        g.ChangeMorale(2);
        Play(g,Precision);
        hp=target.Health;
        Play(g,Strike,target);
        Check(target.Health==hp-3 && !g.PrecisionReady,"Precision also works with other attack cards");

        int wins=0, shops=0, battles=0;
        for(int seed=0;seed<100;seed++) {
            run=new Campaign(seed,PreviousCampaign,0,StarterSet.Archer);
            if(run.Council) Check(run.Decide(2) && run.Continue(),"Archer council");
            Check(run.Enter(0),"Archer first room");
            g=run.Fight;
            for(int turn=0;turn<15 && g.State==Phase.Command;turn++) {
                g.Play(g.Hand.IndexOf(Conceal));
                while(g.State==Phase.Command && g.Play(g.Hand.IndexOf(BowStrike),g.FrontTarget)) {}
                if(g.State==Phase.Command) g.EndRound();
            }
            Check(RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out copy) && copy.Archer &&
                copy.Fight.Health==g.Health && copy.Fight.Distance==g.Distance &&
                string.Join(",",copy.CardRewards)==string.Join(",",run.CardRewards),"Archer replay "+seed);
            if(g.State!=Phase.Held) continue;
            wins++;
            foreach(var card in run.CardRewards) Check(ArcherPool(card),"Archer reward "+card);
            Check(run.CardRewards.Count==4 && run.Continue(0) && run.Enter(0),"Advance as archer");
            if(run.Fight!=null) {
                battles++;
                Check(run.Fight.Distance==3 && !run.Fight.PrecisionReady,"Distance at next battle");
            }
            if(!run.Shopping) continue;
            shops++;
            foreach(var offer in run.Stock) if(offer.Tactic.HasValue) Check(ArcherPool(offer.Tactic.Value),"Archer shop");
        }
        Check(shops>0 && wins>0 && battles>0,"Archer shops and battles");
        string full=System.IO.File.ReadAllText("Tests/ArcherReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var complete) && complete.Archer &&
            complete.Complete && !complete.Recalled && complete.ReplayCode==full,"Archer three-act replay");
        Console.WriteLine($"PASS archer, {wins} victories, {shops} shops, {battles} second battles");
    }

    static bool ArcherPool(Card card) => !Battle.IsCavalryExclusive(card) && !Battle.IsInfantryExclusive(card) &&
        !Battle.IsShieldExclusive(card) && card!=Conceal && card!=Precision && Battle.RankOf(card)!=CardRank.Tian;

    static Battle ShieldOpening()
    {
        var run=new Campaign(1,PreviousCampaign,0,StarterSet.Shield);
        Check(run.Enter(0) && run.Fight.Center.IsBandit,"Shield test encounter");
        return run.Fight;
    }

    static void ShieldTactics()
    {
        for(Card c=ShieldBash;c<=ShieldAdvance;c++) {
            var tactic=Battle.Cards[(int)c];
            Check(Battle.IsShieldExclusive(c) && !Battle.IsStarter(c) && !Battle.IsCavalryExclusive(c) &&
                !Battle.IsArcherExclusive(c) && !Battle.IsInfantryExclusive(c) &&
                Battle.RankOf(c)==(c>=IronWall ? CardRank.Di : CardRank.Xuan) &&
                tactic.Cost==(c==IronWall ? 2 : 1) && tactic.Exhaust==(c==IronWall) &&
                Battle.NeedsTarget(c)==(c==ShieldBash || c==ShieldAdvance),"Advanced shield metadata "+c);
        }
        var g=ShieldOpening();
        foreach(var card in new[]{ShieldBash,ShieldAdvance,SideBySide}) {
            g.Hand.Add(card);
            Check(!g.Play(g.Hand.Count-1,Battle.NeedsTarget(card)?g.Center:null) && g.Grain==3 &&
                g.ReplayCode=="SC53-1-D8XR0X","Block without guard or squads "+card);
        }
        Play(g,ShieldWall);
        Play(g,ShieldGuard);
        g.Center.Health=10;
        g.Center.Guard=2;
        g.ChangeMorale(3);
        Check(g.Guard==6 && g.PreviewAttack(ShieldBash,g.Center)==6 && g.Guard==6,"Bash preview is fixed");
        Play(g,ShieldBash);
        Check(g.Guard==0 && g.Center.Health==6 && g.Center.Guard==0,"Bash spends guard and respects armor");

        g=ShieldOpening();
        Play(g,ShieldSpikes);
        Check(g.Guard==2 && g.Spikes==1,"Spikes grants guard");
        g.ResolveContact();
        Check(g.Health==20 && g.Center.Health==2 && g.LastRetaliation==1 && g.BetweenAttacks,"Blocked first blade retaliates");
        g.EndRound();
        Check(g.Center.Health==1 && g.Enemies[2].Health==1 && g.Health==18 && g.Spikes==0,"Each blade once, reset at turn boundary");
        g=ShieldOpening();
        g.Center.Health=1;
        Play(g,ShieldSpikes);
        g.ResolveContact();
        Check(!g.Center.Alive && g.Guard==1 && g.NextAttacker==g.Enemies[2],"Spikes cancel dead attacker's second blade");
        g.EndRound();
        Check(g.Health==19,"Remaining bandit strikes twice");
        g=ShieldOpening();
        Play(g,ShieldSpikes);
        Play(g,ShieldSpikes);
        Play(g,ShieldSpikes);
        g.EndRound();
        Check(g.State==Phase.Held && g.Health==20 && !g.BetweenAttacks,"Stacked spikes finish encounter during enemy attacks");

        g=ShieldOpening();
        Play(g,Cavalry);
        Check(g.BonusActive(Replenish),"Cavalry is not shield infantry");
        Play(g,Replenish);
        Check(g.ShieldCount==1 && g.Riders[1].Life==3 && !g.BonusActive(Replenish),"Replenish summons first shield squad");
        g.Hand.Add(Replenish);
        Check(!g.Play(g.Hand.Count-1),"Full squads do not waste grain");
        Play(g,ShieldSummon);
        g.Riders[1].Life=1;
        g.Riders[2].Life=2;
        Check(g.ReplenishLife==3,"Healing limited per squad");
        Play(g,Replenish);
        Check(g.Riders[0].Life==1 && g.Riders[1].Life==3 && g.Riders[2].Life==3,"Heal only shield squads");
        g.ChangeFormationBonus(3);
        Play(g,SideBySide);
        Check(g.Guard==7,"Two shields receive formation once");
        g.ChangeMorale(1);
        g.Center.Health=10;
        g.Center.Guard=1;
        Check(g.PreviewAttack(ShieldAdvance,g.Center)==6,"Fresh shield squads only, morale per hit");
        Play(g,ShieldAdvance);
        Check(g.Center.Health==5 && g.RiderImpacts[0].Hits==2,"Shield advance resolves two hits");
        g=ShieldOpening();
        Play(g,IronWall);
        Check(g.Grain==1 && g.FormationBonus==1 && g.Exhausted.Contains(IronWall),"Iron wall immediate and exhausted");
        Play(g,ShieldSpikes);
        Check(g.Guard==3,"Iron wall boosts spikes");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Spikes==0 && g.FormationBonus==1 && g.ShieldGuardValue==4,"Battle formation persists through extra turn");
        g.EndRound();
        Check(g.FormationBonus==1 && ShieldOpening().FormationBonus==0,"Formation ends with the battle");

        string[] codes={
            "SC53-16-D2XR0XP4XP00E0XP20P23P0XE0XP0XP23P0XE0XC3XR0XE0XP0XP00",
            "SC53-4-D2XR0XP4XP03E0XP23P33P0XE0XC1XR0XE0XP4X",
            "SC53-51-D2XR0XP4XP00E0XP00P10P0XE0XP3XP32P1XE0XC2XR0XE0XE0XP4XP0X",
            "SC53-24-D2XR0XP4XP00E0XP20P30P0XE0XP4XP21P0XE0XP02P12P0XE0XC4XR0XE0XP4X",
            "SC53-2-D2XR0XP4XP00E0XP02P32P0XE0XC1XR0XE0XP3X",
            "SC53-91-D2XR0XP4XP00E0XP00P20P0XE0XP3XP00P1XE0XP01P11P0XE0XP0XP10P1XE0XP10P32P0XE0XP2XP02P0XE0XC2XR0XE0XE0XP4XP00"
        };
        for(int i=0;i<codes.Length;i++) {
            var card=ShieldBash+i;
            Check(RunAction.TryRead(codes[i],out _,out _,out _,out _,out var run) && run.Deck[10]==card &&
                run.ReplayCode==codes[i] && (card==IronWall ? run.Fight.Exhausted : run.Fight.Discard).Contains(card),
                "Reward, draw and play "+card);
        }
        const string order="SC53-3-D2XR0XP4XP00E0XP30P33P0XE0XP4XP13P0XE0XC2XR0X";
        Check(RunAction.TryRead(order,out _,out _,out _,out _,out var shop) && shop.Shopping,"D2X stock");
        int seen=0;
        foreach(var offer in shop.Stock) {
            if(offer.Tactic==SideBySide && offer.Price==30) seen++;
            if(offer.Tactic==IronWall && offer.Price==60) seen++;
        }
        Check(seen==2,"Shield tactics use rank prices");
        Check(RunAction.TryRead(order.Replace("D2X","D1X"),out _,out _,out _,out _,out var old) && old.Shopping,"Legacy shop");
        foreach(var offer in old.Stock) if(offer.Tactic.HasValue)
            Check(offer.Tactic<ShieldBash || offer.Tactic>ShieldAdvance,"Legacy shield stock unchanged");
        Console.WriteLine("PASS six advanced shield cards, effects, rewards, prices and legacy stock");
    }

    static void ImmovableChecks()
    {
        var tactic=Battle.Cards[(int)Immovable];
        Check(tactic.Cost==2 && tactic.Exhaust && !tactic.Temporary && Battle.RankOf(Immovable)==CardRank.Di &&
            Battle.IsShieldExclusive(Immovable) && !Battle.IsStarter(Immovable) && !Battle.NeedsTarget(Immovable),
            "Immovable is a two-grain advanced shield tactic");
        const string stock="SC53-12-D3XR0XP4XP00E0XP10P23P0XE0XP0XP13P0XE0XC0XR0X";
        foreach(string version in new[]{"D1X","D2X","D3X"}) {
            string code=stock.Replace("D3X",version);
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var shop) && shop.Shopping && shop.ReplayCode==code,
                "Shield shop replay "+version);
            bool found=false;
            foreach(var offer in shop.Stock) if(offer.Tactic==Immovable) {
                Check(offer.Price==60,"Immovable price");
                found=true;
            }
            Check(found==(version=="D3X"),"Only D3X adds Immovable");
        }
        const string reward="SC53-24-D3XR0XP4XP00E0XP20P30P0XE0XP4XP21P0XE0XP02P12P0XE0X";
        Check(RunAction.TryRead(reward,out _,out _,out _,out _,out var win) && win.CardRewards[1]==Immovable,
            "Immovable reward");
        const string hand=reward+"C2XR0XE0X";
        Check(RunAction.TryRead(hand,out _,out _,out _,out _,out var run) && run.Deck[10]==Immovable &&
            run.Fight.Hand[4]==Immovable,"Draw from the shuffled deck");
        var g=run.Fight;
        Check(!g.Play(4,g.Center) && g.Play(4) && g.ImmovableActive && g.Grain==1 && g.Guard==0 &&
            g.Exhausted.Contains(Immovable),"Exhaust without granting armor");
        Check(g.Play(0) && g.Guard==3,"Three guard before two wolf hits");
        g.EndRound();
        Check(g.Guard==1,"Only unspent armor survives");
        const string before=hand+"P4XP0XE0XP0XP0XP2XE0XP4XP2XP2X";
        Check(RunAction.TryRead(before,out _,out _,out _,out _,out run) && run.Fight.Guard==20,
            "Guard can exceed ten during the turn");
        g=run.Fight;
        g.EndRound();
        Check(g.Guard==10 && g.ImmovableActive && g.Round==5 &&
            RunAction.TryRead(before+"E0X",out _,out _,out _,out _,out var copy) && copy.Fight.Guard==10,
            "Guard cap and replay");
        Play(g,ShieldBash);
        Check(g.Guard==0,"Shield bash spends carried guard");
        g=ShieldOpening();
        Play(g,Immovable);
        Play(g,Immovable);
        g.ChangeFormationBonus(12);
        Play(g,ShieldGuard);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Guard==10,"Extra turn carries guard, duplicate limits do not stack");
        g.EndRound();
        Check(g.Guard==6,"Ordinary turn still retains the remainder");
        g=ShieldOpening();
        Play(g,ShieldWall);
        Play(g,ShieldGuard);
        g.EndRound();
        Check(!g.ImmovableActive && g.Guard==0,"Next battle has no carry without playing the card");
        Console.WriteLine("PASS Immovable, reward, shop, replay, remainder, cap, extra turn and bash");
    }

    static void ShieldPassiveChecks()
    {
        const string code="SC53-1-D4XR0XP4XP3XP1XE0X";
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var run) && run.ReplayCode==code,"Guard replay");
        var g=run.Fight;
        Check(g.Guard==1 && g.ShieldOpeningGuard==1 && g.LastRiderDamage==0 && !g.OpeningTargets[0].HasValue &&
            g.Center.Health==3 && g.Enemies[2].Health==3,"Shield squad guards without attacking");
        foreach(string version in new[]{"D1X","D2X","D3X"}) {
            string legacy=code.Replace("D4X",version);
            Check(RunAction.TryRead(legacy,out _,out _,out _,out _,out var old) && old.ReplayCode==legacy &&
                old.Fight.Guard==0 && old.Fight.LastRiderDamage==2,"Legacy shield attack "+version);
        }
        g=ShieldOpening();
        Play(g,Replenish);
        Play(g,ShieldSummon);
        Check(g.Guard==0,"No guard on summon");
        g.EndRound();
        Check(g.ShieldCount==1 && g.Riders[0].Life==2 && g.Guard==1 && g.LastRiderDamage==0,"Only surviving squads grant guard");
        g.EndRound();
        Check(g.ShieldCount==0 && g.Guard==0,"No guard after the last squad falls");
        g=ShieldOpening();
        Play(g,Replenish);
        Play(g,ShieldSummon);
        Play(g,Cavalry);
        Play(g,Retreat);
        Play(g,Immovable);
        g.ChangeFormationBonus(12);
        Play(g,ShieldGuard);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.FormationBonus==12 && g.Guard==12 && g.ShieldOpeningGuard==2,
            "Two squads add fixed guard after the carry cap on an extra turn");
        Check(!g.OpeningTargets[0].HasValue && !g.OpeningTargets[1].HasValue && g.OpeningTargets[2].HasValue &&
            g.LastRiderDamage==1,"Only cavalry auto-attacks in mixed ranks");
        Console.WriteLine("PASS shield opening guard, casualties, mixed ranks, extra turn, guard cap and legacy attacks");
    }

    static void ShieldArtsChecks()
    {
        string[] codes={
            "SC53-57-D5XR0XP4XP1XP00E0XP20P30C2XR0XP4XP3XP1XE0XP0XP1X",
            "SC53-135-D5XR0XP4XP1XP00E0XP00P30C1XR0XP4XP3XP1XE0XP30",
            "SC53-794-D5XR0XP4XP1XP00E0XP10P30C4XR0XP4XP00E0XP3X",
            "SC53-610-D5XR0XP4XP1XP00E0XP10P20C3XR0XP4XP1XP00E0XP0XP00",
            "SC53-336-D5XR0XP4XP1XP00E0XP30P30C1XR0XP4XP00E0XP2X",
            "SC53-548-D5XR0XP4XP1XP00E0XP20P30C2XR0XP4XP1XP00E0XP30P0XP23E0XP1XP2XP03E0XP03E0XP4XP23P03E0XP13C0XR0XP4XP1XP00E0XP00P3X"
        };
        int[] costs={0,1,1,2,1,2};
        for(int i=0;i<codes.Length;i++) {
            var card=HiddenBlade+i;
            var info=Battle.Cards[(int)card];
            Check(Battle.IsShieldExclusive(card) && !Battle.IsStarter(card) && info.Cost==costs[i] &&
                Battle.RankOf(card)==(i<3?CardRank.Xuan:i<5?CardRank.Di:CardRank.Tian) &&
                Battle.NeedsTarget(card)==(i==1 || i==3) && info.Exhaust==(i>=4),"Shield arts metadata "+card);
            Check(RunAction.TryRead(codes[i],out _,out _,out _,out _,out var campaign) && campaign.ReplayCode==codes[i] &&
                System.Linq.Enumerable.Contains(campaign.Deck,card) && (info.Exhaust?campaign.Fight.Exhausted:campaign.Fight.Discard).Contains(card),
                "Acquire, draw and play "+card);
        }
        const string elite="SC53-280-D5XR0XP4XP1XP00E0XP10P30C3XR0XP4XP1XP03E0XP23P0XP23E0XP1XP1XP03E0XP03P13P13E0XP13P13P13";
        const string second="SC53-1300-D5XR0XP4XP1XP00E0XP00P00C1XR0XS0XC0XR0XP4XP1XP03E0XP03P0XP03E0XP43P0XP03E0XP0XP1XP03E0XP1XP33C0XR0XP4XP1XP03E0XP1XP23E0XP03P03E0XP03P33E0XP0XP33";
        Check(RunAction.TryRead(elite,out _,out _,out _,out _,out var first) && first.EarnedBulwark &&
            first.CardRewards.Count==4 && System.Linq.Enumerable.Count(first.Deck,c=>c==Bulwark)==1,"First elite grants a separate card");
        Check(RunAction.TryRead(second,out _,out _,out _,out _,out var later) && !later.EarnedBulwark &&
            later.CardRewards.Count==4 && System.Linq.Enumerable.Count(later.Deck,c=>c==Bulwark)==1,"Once per run");
        Check(RunAction.TryRead("SC53-44-D4XR0XP4XP00E0XP10P20E0XC0XR0XP4XP1XP03E0XP1XP03P13E0XP1XP1XP13E0XP23P23E0XP0XP03E0XP13P33E0XP1XP13E0XP03P23E0XP1XP13E0XP03",out _,out _,out _,out _,out var old) &&
            old.Current==Room.Elite && old.Fight.State==Phase.Held && !old.EarnedBulwark && !System.Linq.Enumerable.Contains(old.Deck,Bulwark),"D4X has no elite bonus");
        Check(RunAction.TryRead("SC53-1104-D5XR0XP4XP1XP00E0XP10P10C0XR0X",out _,out _,out _,out _,out var shop) &&
            System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==Brotherhood && o.Price==60),"Shield arts in store");

        var g=ShieldOpening();
        foreach(var card in new[]{HiddenBlade,GuardAssault}) {
            g.Hand.Add(card);
            Check(!g.Play(g.Hand.Count-1,card==GuardAssault?g.Center:null) && g.Grain==3,"Requires guard "+card);
        }
        Play(g,ShieldGuard);
        int hand=g.Hand.Count;
        Play(g,HiddenBlade);
        Check(g.Guard==1 && g.Grain==2 && g.Hand.Count==hand+2 && !g.Play(g.Hand.IndexOf(HiddenBlade)),"Spend two guard once");
        g=ShieldOpening();
        g.Center.Health=20;
        Check(!g.BonusActive(CoveredStrike) && g.PreviewAttack(CoveredStrike,g.Center)==2,"Base covered strike");
        Play(g,Cavalry);
        Play(g,CoveredStrike);
        Check(g.Center.Health==18,"Cavalry does not grant cover");
        Play(g,ShieldSummon);
        g.ChangeMorale(1);
        Check(g.BonusActive(CoveredStrike) && g.PreviewAttack(CoveredStrike,g.Center)==5,"Cover plus morale");
        Play(g,CoveredStrike);
        Check(g.Center.Health==13,"Fresh shields grant cover");
        g=ShieldOpening();
        g.Deck.Clear();
        g.Discard.Add(ShieldGuard);
        g.Discard.Add(ShieldStrike);
        Play(g,ReformShields);
        Check(g.Hand.Count==7 && g.Hand[5]==ShieldGuard && g.Hand[6]==ShieldStrike,"Recover before shuffling");
        g=ShieldOpening();
        Play(g,ReformShields);
        Check(g.Hand.Count==6,"Draw with nothing to recover");
        g.Discard.Add(ShieldGuard);
        while(g.Hand.Count<Battle.HandLimit-1) g.Hand.Add(ShieldStrike);
        int deck=g.Deck.Count;
        Play(g,ReformShields);
        Check(g.Hand.Count==Battle.HandLimit && g.Hand[9]==ShieldGuard && g.Deck.Count==deck,"Recovery takes last hand slot");
        g=ShieldOpening();
        g.Center.Health=15;
        g.Center.Guard=2;
        g.ChangeMorale(4);
        Play(g,ShieldGuard);
        Check(g.PreviewAttack(GuardAssault,g.Center)==3,"Guard assault ignores morale");
        Play(g,GuardAssault);
        Check(g.Guard==3 && g.Center.Health==14 && g.Center.Guard==0,"Fixed hit without spending guard");
        g=ShieldOpening();
        Play(g,Brotherhood);
        Play(g,Cavalry);
        Play(g,ShieldSummon);
        Play(g,ShieldSummon);
        Play(g,ShieldSummon);
        Play(g,ShieldSummon);
        Check(g.Morale==0,"Displacing squads does not count as a death");
        g.Riders[0].Life=g.Riders[1].Life=1;
        g.EndRound();
        Check(g.ShieldCount==1 && g.Morale==4,"Two casualties, two morale triggers");
        g=ShieldOpening();
        Play(g,Brotherhood);
        Play(g,Brotherhood);
        Play(g,Cavalry);
        Play(g,ShieldSummon);
        g.EndRound();
        Check(g.Morale==4 && g.Riders.Count==0,"Stacks only trigger for fallen shield squads");
        g=ShieldOpening();
        Play(g,Bulwark);
        Play(g,Replenish);
        Play(g,ShieldSummon);
        Check(g.Guard==0 && g.BulwarkActive && g.Exhausted.Contains(Bulwark),"Bulwark waits for turn start");
        Play(g,Immovable);
        g.ChangeFormationBonus(12);
        Play(g,ShieldGuard);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Guard==16 && g.ShieldOpeningGuard==6 && g.LastRiderDamage==0,"Carry, then three per squad");
        g.EndRound();
        Check(g.Guard==16 && !ShieldOpening().BulwarkActive && ShieldOpening().ShieldMoraleOnDeath==0,"Battle effects reset");
        string full=System.IO.File.ReadAllText("Tests/ShieldArtsReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Complete && !won.Recalled &&
            won.Starters==StarterSet.ShieldArts && won.ReplayCode==full && System.Linq.Enumerable.Count(won.Deck,c=>c==Bulwark)==1,
            "D5X three-act victory with first elite reward");
        Console.WriteLine("PASS six shield arts, reward and shop replays, casualty morale, guard use and draw limits");
    }

    static void ShieldCounterChecks()
    {
        string[] codes={
            "SC53-898-D6XR0XP4XP1XP00E0XP00P30C4XR0XP4XP3XP1XE0XP0XP2XP00E0XP0XE0X",
            "SC53-2153-D6XR0XP4XP1XP00E0XP00P00C1XR0XP4XP1XP03E0XP0XP0XE0X",
            "SC53-2179-D6XR0XP4XP1XP00E0XP20P30C3XR0XP4XP1XP03E0XP0XP2XE0X"
        };
        for(int i=0;i<codes.Length;i++) {
            var card=Parry+i;
            var info=Battle.Cards[(int)card];
            Check(Battle.IsShieldExclusive(card) && !Battle.IsStarter(card) && !Battle.NeedsTarget(card) &&
                Battle.RankOf(card)==(card==Parry?CardRank.Xuan:CardRank.Di) &&
                info.Cost==(card==PatientDefense?2:1) && info.Exhaust==(card==PatientDefense),"Counter metadata "+card);
            Check(RunAction.TryRead(codes[i],out _,out _,out _,out _,out var run) && run.ReplayCode==codes[i] &&
                System.Linq.Enumerable.Contains(run.Deck,card) && run.Fight.MoralePerBlock==(i==2?1:0) &&
                run.Fight.ParryStacks==0 && !run.Fight.RedirectActive,"Counter reward and replay "+card);
        }
        Check(RunAction.TryRead("SC53-886-D6XR0XP4XP00E0XP00P10E0XC0XR0XC0XR0X",out _,out _,out _,out _,out var rare) &&
            System.Linq.Enumerable.Count(rare.Stock,o=>(o.Tactic==PatientDefense || o.Tactic==Redirect) && o.Price==60)==2,"Rare counters");
        Check(RunAction.TryRead("SC53-1743-D6XR0XP4XP1XP00E0XP30P30C0XR0X",out _,out _,out _,out _,out var shop) &&
            System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==Parry && o.Price==30),"Parry stock");

        var g=ShieldOpening();
        g.Center.Health=20;
        g.Center.Morale=2;
        Play(g,ShieldWall);
        Play(g,Parry);
        Play(g,Redirect);
        Play(g,PatientDefense);
        Check(g.Guard==6 && g.Exhausted.Contains(PatientDefense),"Formation and exhaust");
        g.ResolveContact();
        Check(g.Guard==3 && g.LastRetaliation==3 && g.Center.Health==17 && g.Morale==1,
            "Block 3, parry 2 plus half rounded down, then morale");
        g.ResolveContact();
        Check(g.Guard==0 && g.LastRetaliation==4 && g.Center.Health==13 && g.Morale==2,
            "Exact second block uses the morale from the first, with independent rounding");
        g.EndRound();
        Check(g.Health==18 && g.Morale==2 && g.MoralePerBlock==1 && g.ParryStacks==0 && !g.RedirectActive,
            "Unblocked attacks earn nothing and temporary effects expire");
        Play(g,ShieldGuard);
        g.ResolveContact();
        Check(g.LastBlockMorale==1 && g.Morale==3 && g.LastRetaliation==0,"Patient defense persists without dealing damage");

        g=ShieldOpening();
        Play(g,ShieldGuard);
        Play(g,Redirect);
        g.Hand.Add(Redirect);
        Check(!g.Play(g.Hand.Count-1) && g.Grain==1,"Reflection cannot stack to 100 percent");
        g.ChangeMorale(10);
        g.Center.Morale=1;
        g.ResolveContact();
        Check(g.LastRetaliation==1 && g.Guard==1,"Half damage ignores morale");
        g.ResolveContact();
        Check(g.LastRetaliation==0 && g.Health==19,"Partial block does not reflect");

        g=ShieldOpening();
        Play(g,PatientDefense);
        Play(g,Redirect);
        Play(g,ShieldGuard);
        g.Center.Morale=-1;
        g.ResolveContact();
        Check(g.LastBlockMorale==0 && g.Guard==3,"Zero incoming is not a block");
        g.Center.Morale=0;
        g.ResolveContact();
        Check(g.Morale==1 && g.LastRetaliation==0,"One damage rounds to zero but still grants morale");
        foreach(bool mirror in new[]{false,true}) {
            g=ShieldOpening();
            if(mirror) g.Acquire(Treasure.HeartMirror);
            else Play(g,ShieldSummon);
            g.Center.Morale=3;
            Play(g,Parry);
            Play(g,PatientDefense);
            Play(g,Redirect);
            g.ResolveContact();
            Check(g.Health==20 && g.Guard==0 && g.Morale==0 && g.LastRetaliation==0,
                "Troops and mirror cannot complete a partial block");
        }
        g=ShieldOpening();
        Play(g,Parry);
        Play(g,ShieldSpikes);
        g.ResolveContact();
        Check(!g.Center.Alive && g.LastRetaliation==3 && g.NextAttacker==g.Enemies[2],"Spikes and parry cancel second blade");
        g.EndRound();
        Check(g.State==Phase.Held && g.Health==20,"Counter kills final attacker");
        g=ShieldOpening();
        Play(g,Parry);
        Play(g,PatientDefense);
        Play(g,Redirect);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.ParryStacks==0 && !g.RedirectActive && g.Morale==0 && g.MoralePerBlock==1 &&
            ShieldOpening().MoralePerBlock==0,"Extra turn expires one-turn counters and new battle resets morale effect");
        string full=System.IO.File.ReadAllText("Tests/ShieldCountersReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var victory) && victory.Complete && !victory.Recalled &&
            victory.Starters==StarterSet.ShieldCounters && victory.ReplayCode==full,"D6X three-act victory");
        foreach(var card in new[]{Parry,Redirect,PatientDefense})
            Check(System.Linq.Enumerable.Contains(victory.Deck,card),"Counter deck "+card);
        Console.WriteLine("PASS perfect blocks, reflection, morale, multi-hit ordering, rewards and D6X replay");
    }

    static void ShieldManeuverChecks()
    {
        string[] rewards={
            "SC53-1692-D7XR0XP4XP1XP00E0XP00P30C3XR0XP4XP3XP1XE0XP1X",
            "SC53-1104-D7XR0XP4XP1XP00E0XP10P10C1XR0XC0XR0XP4XP3XP1XE0XP0XP2X",
            "SC53-537-D7XH2XC0XR0XP4XP1XP00E0XP20P20C1XR0XP4XP3XP1XE0XP2X",
            "SC53-981-D7XR0XP4XP1XP00E0XP00P20C4XR0XP4XP1XP00E0XP3X",
            "SC53-2241-D7XR0XP4XP1XP00E0XP10P20C1XR0XP4XP00E0XP3XP2X",
            "SC53-296-D7XR0XP4XP1XP00E0XP00P10C2XR0XP4XP1XP00E0XP0XP1XP2X"
        };
        string[] shops={
            "SC53-1226-D7XR0XP4XP1XP00E0XP30P30C4XR0X",
            "SC53-1104-D7XR0XP4XP1XP00E0XP10P10C1XR0X",
            "SC53-1532-D7XR0XP4XP00E0XP30P30E0XC0XR0X",
            "SC53-334-D7XR0XP4XP1XP00E0XP00P30C1XR0X"
        };
        int[] costs={1,1,2,2,0,1};
        string full=System.IO.File.ReadAllText("Tests/ShieldManeuversReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Starters==StarterSet.ShieldManeuvers &&
            won.Complete && !won.Recalled && won.Act==3 && won.ReplayCode==full,"D7X three-act victory");
        int found=0;
        foreach(string code in shops) {
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var run) && run.Shopping,"D7X shop");
            foreach(var offer in run.Stock) if(offer.Tactic>=ReadMoves && offer.Tactic<=BreakRanks) {
                Card card=offer.Tactic.Value;
                Check(offer.Price==(Battle.RankOf(card)==CardRank.Xuan ? 30 : 60),"Rank price "+card);
                found|=1<<(card-ReadMoves);
            }
        }
        Check(found==63,"All six in stock");
        for(int i=0;i<costs.Length;i++) {
            Card card=ReadMoves+i;
            var info=Battle.Cards[(int)card];
            Check(Battle.IsShieldExclusive(card) && !Battle.IsStarter(card) && !Battle.IsCavalryExclusive(card) &&
                !Battle.IsArcherExclusive(card) && !Battle.IsInfantryExclusive(card) && !Battle.NeedsTarget(card) &&
                info.Cost==costs[i] && !info.Exhaust && Battle.IsAttack(card)==(i==3 || i==5) &&
                Battle.RankOf(card)==(i==1 || i==3 || i==5 ? CardRank.Di : CardRank.Xuan),"Maneuver metadata "+card);
            Check(RunAction.TryRead(rewards[i],out _,out _,out _,out _,out var run) && run.ReplayCode==rewards[i] &&
                run.Fight.Discard.Contains(card) && System.Linq.Enumerable.Contains(won.Deck,card),"Maneuver reward and play "+card);
        }
        var g=ShieldOpening();
        foreach(var card in new[]{ShieldCrash,ShedArmor,BreakRanks}) {
            g.Hand.Add(card);
            Check(!g.Play(g.Hand.Count-1) && g.Grain==3 && g.ReplayCode=="SC53-1-D8XR0X","Block without resources "+card);
        }
        Play(g,ShieldWall);
        Play(g,ReadMoves);
        Play(g,Intimidate);
        g.Hand.Add(Intimidate);
        Check(g.Guard==6 && !g.Play(g.Hand.Count-1),"Formation bonus and duplicate intimidation");
        g.ResolveContact();
        Check(g.LastBlockDraw && g.LastIntimidated && g.NextBlockDraw==1 && g.Center.Status.WeakenedRounds==0,
            "Defer weakness until the next round");
        g.ResolveContact();
        Check(g.LastBlockDraw && !g.LastIntimidated && g.Guard==4 && g.NextBlockDraw==2,"Two full blades");
        g.EndRound();
        Check(g.Hand.Count==7 && g.NextBlockDraw==0 && !g.IntimidateActive && !g.ReadMovesActive &&
            g.Center.Status.WeakenedRounds==1 && g.Enemies[2].Status.WeakenedRounds==1 && g.Center.HitDamage==0,
            "Four blocks draw only two, weaken both attackers once");
        g.EndRound();
        Check(g.Hand.Count==5 && g.Center.Status.WeakenedRounds==0 && g.Enemies[2].Status.WeakenedRounds==0,"One round only");
        g=ShieldOpening();
        g.Center.Morale=3;
        Play(g,ReadMoves);
        Play(g,Intimidate);
        g.EndRound();
        Check(g.Hand.Count==5 && g.Center.Status.WeakenedRounds==0,"Partial block gives neither draw nor weakness");
        g=ShieldOpening();
        Play(g,ReadMoves);
        Play(g,Intimidate);
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && !g.ReadMovesActive && !g.IntimidateActive && g.Hand.Count==5,"No free effects on extra turn");

        g=ShieldOpening();
        Play(g,ShieldReinforcements);
        Check(g.ShieldCount==2 && g.Grain==1 && g.Riders.TrueForAll(r=>r.Life==3 && r.Shield),"Two fresh squads");
        Play(g,ShieldGuard);
        g.EndRound();
        Check(g.ShieldCount==2 && g.Guard==2 && g.LastRiderDamage==0,"Reinforcements defend passively");
        var oldest=g.Riders[0];
        Play(g,ShieldReinforcements);
        Check(g.ShieldCount==3 && !g.Riders.Contains(oldest),"Replace oldest at capacity");
        g=new Battle(1,PreviousSingle);
        Play(g,Cavalry);
        Play(g,ShieldReinforcements);
        g.ChangeMorale(1);
        Play(g,Fury);
        foreach(var enemy in g.Enemies) { enemy.Health=30; enemy.Guard=1; }
        Check(g.BossProtected && g.PreviewAttack(ShieldCrash,g.Center)==9 && g.PreviewAttack(ShieldCrash,g.Boss)==6 &&
            g.FuryStacks==1,"Only shields charge, including fresh squads, fury only on first contact");
        Play(g,ShieldCrash);
        foreach(var enemy in g.Enemies) Check(enemy.Guard==0 && enemy.Health==(enemy==g.Center?22:25) &&
            g.RiderImpacts[(int)enemy.Slot].Hits==2,"Two shield hits per enemy "+enemy.Slot);
        Check(g.LastRiderDamage==27 && g.FuryStacks==0,"Consistent total shield damage");

        g=ShieldOpening();
        Play(g,ShieldGuard);
        Play(g,ShedArmor);
        Check(g.Guard==0 && g.Grain==3,"Trade three guard for one grain");
        Play(g,ShieldGuard);
        g.ChangeMorale(5);
        Play(g,Fury);
        g.Center.Guard=1;
        Check(g.PreviewAttack(BreakRanks,g.Center)==1,"Odd guard rounded down");
        Play(g,BreakRanks);
        Check(g.Guard==0 && g.Center.Guard==0 && g.Center.Health==3 && g.Enemies[2].Health==2 && g.FuryStacks==1,
            "Break ranks spends all guard, respects armor and ignores morale and fury");
        Console.WriteLine("PASS six shield maneuvers, shops, rewards, delayed draws, weakness, area attacks and D7X victory");
    }

    static void ShieldSummitChecks()
    {
        var codes=System.IO.File.ReadAllLines("Tests/ShieldSummit.txt");
        foreach(string code in new[]{codes[1],codes[2]}) {
            var current=RoadRun(code);
            var legacy=RoadRun(code.Replace("SC76-","SC75-"));
            Check(Battle.IsResolveTactic(current.Deck[current.Deck.Count-1]) && !current.HasUnyielding &&
                legacy.HasUnyielding && legacy.Deck.Count==current.Deck.Count+1,"Only legacy drafts and purchases grant Unyielding");
            for(Card card=BitterRuse;card<=DesperateCounter;card++)
                Check(!current.GrantsUnyielding(card),"No bonus preview for "+card);
        }
        string summit=codes[0];
        var run=RoadRun(summit.Substring(0,summit.Length-3));
        var g=run.Fight;
        Check(g.CutOff && g.Round==8 && g.State==Phase.Command && !run.HasUnyielding,"No reward before the eighth enemy turn");
        var original=run.Deck[run.Deck.Count-1];
        int count=run.Deck.Count;
        g.EndRound();
        run.VictoryRewards();
        Check(g.HeldSummit && run.ReplayCode==summit && run.LostCard==original && run.Deck.Count==count-1 &&
            !run.HasUnyielding && run.CardRewards.Count==4 && run.CardRewards[0]==Unyielding &&
            new System.Collections.Generic.HashSet<Card>(run.CardRewards).Count==4 && run.EventText.Contains("可选「不屈」"),
            "Pay the retreat cost once and offer Unyielding without adding it");
        for(int choice=0;choice<=4;choice++) {
            var replay=RoadRun(summit);
            Check(System.Linq.Enumerable.SequenceEqual(replay.CardRewards,run.CardRewards) &&
                replay.Continue(choice) && replay.HasUnyielding==(choice==1) &&
                replay.Deck.Count==count-(choice==0?1:0) &&
                (choice==0 || replay.Deck[count-1]==run.CardRewards[choice-1]) &&
                System.Linq.Enumerable.SequenceEqual(RoadRun(replay.ReplayCode).Deck,replay.Deck),
                "Summit skip and individual picks replay independently "+choice);
        }
        string start=summit.Substring(0,summit.LastIndexOf("H1XC0XR0X",StringComparison.Ordinal));
        foreach(int choice in new[]{1,2}) {
            var kill=RoadRun(start+"H"+choice+"XC0XR0X");
            kill.Fight.Center.Health=0;
            kill.Fight.Boss.Health=1;
            Play(kill.Fight,Flood);
            Check(kill.Fight.State==Phase.Held && kill.CardRewards.Count==0 && !kill.HasUnyielding,
                "Killing Zhang He does not offer Unyielding");
        }
        var loss=RoadRun(summit.Substring(0,summit.Length-3));
        loss.Fight.Boss.Morale=100;
        loss.Fight.EndRound();
        Check(loss.Fight.State==Phase.Overrun && loss.CardRewards.Count==0 && !loss.HasUnyielding,
            "Lethal eighth turn gives no reward");
        CheckOpeningVictory("SC76");
        Console.WriteLine("PASS SC76 shield summit, retreat losses, defeat, kills and SC75 bonus compatibility");
    }

    static void ShieldResolveChecks()
    {
        string full=System.IO.File.ReadAllText("Tests/ShieldResolveReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Starters==StarterSet.Shield &&
            won.Complete && !won.Recalled && won.ReplayCode==full && won.Act==3,"D8X three acts");
        int[] costs={0,0,0,1,2,1,2,1,1,2};
        for(int i=0;i<costs.Length;i++) {
            Card card=BitterRuse+i;
            var info=Battle.Cards[(int)card];
            Check(Battle.IsShieldExclusive(card) && !Battle.IsStarter(card) && !Battle.IsArcherExclusive(card) &&
                !Battle.IsCavalryExclusive(card) && !Battle.IsInfantryExclusive(card) &&
                info.Cost==costs[i] && info.Exhaust==(i>=4 && i!=7) &&
                Battle.RankOf(card)==(i<4?CardRank.Xuan:i<8?CardRank.Di:CardRank.Tian) &&
                Battle.NeedsTarget(card)==(card==DefyDeath) && System.Linq.Enumerable.Count(won.Deck,x=>x==card)==1,
                "Resolve price, rank, target and one copy in winning deck "+card);
        }
        Check(RunAction.TryRead("SC53-57-D8XR0XP4XP1XP00E0XP20P30C2XR0X",out _,out _,out _,out _,out var first) &&
            first.HasUnyielding && first.Fight.Hand.Count==5 && first.Fight.Hand[0]==Unyielding &&
            !first.Fight.UnyieldingReady && first.Fight.Hand.Contains(ShieldSummon),"Free core in opening hand, must play it");
        Check(RunAction.TryRead("SC53-74-D8XR0XP4XP1XP00E0XP20P20C0XR0XS0XC0XR0XS0XC0XR0XP4XP1XP00E0XP0XP10P20E0XP1XP1XP01E0XP01P11E0XP2XP02E0XP32P32C0XR0X",out _,out _,out _,out _,out var shop) && !shop.HasUnyielding,
            "First resolve tactic from quartermaster");
        int item=0;
        while(item<shop.Stock.Count && shop.Stock[item].Tactic!=BurnBlood) item++;
        int merit=shop.Merit;
        Check(shop.GrantsUnyielding(BurnBlood) && shop.Buy(item) && shop.Merit==merit-30 && shop.HasUnyielding &&
            !shop.GrantsUnyielding(BitterRuse) && RunAction.TryRead(shop.ReplayCode,out _,out _,out _,out _,out var purchase) &&
            purchase.HasUnyielding && purchase.ReplayCode==shop.ReplayCode,"Shop grants core once and replays");

        var g=ShieldOpening();
        Play(g,ShieldSummon);
        Play(g,ShieldGuard);
        g.Acquire(Treasure.HeartMirror);
        Play(g,BurnBlood);
        Check(g.Health==18 && g.Guard==3 && g.Riders[0].Life==3 && g.MirrorReady &&
            g.Grain==1 && g.BloodFree && g.Cost(IronWall)==0,"Life cost bypasses all defense and grants no grain");
        int strike=g.Hand.IndexOf(ShieldStrike);
        Check(!g.Play(strike) && g.BloodFree && g.Grain==1,"Invalid target does not consume free card");
        Play(g,IronWall);
        Check(!g.BloodFree && g.Grain==1 && g.Cost(IronWall)==2 && g.FormationBonus==1,"Free applies once");
        Play(g,BurnBlood);
        Play(g,BitterRuse);
        Check(g.Health==15 && !g.BloodFree && g.Grain==1 && g.Hand.Count==7,"Natural zero consumes free and draws two");
        Play(g,BurnBlood);
        g.EndRound();
        Check(!g.BloodFree && g.Cost(ShieldGuard)==1,"Unused free expires");

        g=ShieldOpening();
        Play(g,BloodValor);
        Play(g,LivingWall);
        Play(g,BurnBlood);
        Check(g.Grain==0 && g.Health==18 && g.Guard==4 && g.Morale==1,"One loss event but two lost HP");
        Play(g,ShieldWall);
        Play(g,BloodShield);
        Check(g.Health==17 && g.Guard==14 && g.Morale==2 && g.Grain==0,"Only card guard receives formation");
        g=ShieldOpening();
        Play(g,BloodValor);
        Play(g,LivingWall);
        g.Center.Morale=1;
        g.ResolveContact();
        Check(g.Health==18 && g.Guard==4 && g.Morale==1,"Enemy hit also triggers passives");
        g.ResolveContact();
        Check(g.Health==18 && g.Guard==2 && g.Morale==1,"Guarded hit is not a loss");

        g=ShieldOpening();
        Play(g,StandFirm);
        Play(g,Unyielding);
        for(int i=0;i<5;i++) Play(g,BurnBlood);
        Check(g.Health==10 && g.Morale==1 && g.FormationBonus==1 && g.BonusActive(BackToWater) &&
            g.BackToWaterGuard==9 && !g.BonusActive(DesperateCounter),"Stand Firm half health");
        Check(g.AddKit(Kit.Medicine) && g.UseKit(g.Bag.Count-1) && g.Health==13 && g.FormationBonus==0 &&
            g.Morale==1 && g.BackToWaterGuard==3,"Healing removes only crossed thresholds");
        for(int i=0;i<4;i++) Play(g,BurnBlood);
        Check(g.Health==5 && g.DesperatePower==5 && g.BonusActive(DesperateCounter),"Desperate threshold");
        Play(g,BurnBlood);
        Play(g,BurnBlood);
        Check(g.Health==1 && !g.Revived && g.PreviewAttack(DefyDeath,g.Center)==19,"Nineteen fixed damage at one HP");
        Play(g,BurnBlood);
        Check(g.Health==1 && g.Revived && !g.UnyieldingReady && g.RevivalProtection && g.BloodFree,"Lethal cost revives");
        foreach(var card in new[]{Unyielding,BloodShield,BurnBlood,BitterRuse}) {
            g.Hand.Add(card);
            Check(!g.Play(g.Hand.Count-1) && g.BloodFree && g.Health==1,"No second revival or lethal payments "+card);
        }
        g.EndRound();
        Check(g.State==Phase.Command && g.Health==1 && !g.RevivalProtection && g.Guard==5 && g.TurnGrain==4 &&
            g.Morale==1 && g.FormationBonus==1,"Revival protects the round and one-HP stand opens the next");
        g.Center.Health=30;
        Play(g,DesperateCounter);
        g.ResolveContact();
        Check(g.LastRetaliation==6 && g.Center.Health==24,"Low-life counter plus morale");
        g.EndRound();
        Check(g.DesperateCounters==0,"Desperate counter expires");
        Play(g,DefyDeath);
        Check(g.Center.Health==0 && g.Exhausted.Contains(DefyDeath),"Missing health attack exhausts");

        g=ShieldOpening();
        for(int i=0;i<9;i++) Play(g,BurnBlood);
        g.Hand.Add(BurnBlood);
        Check(!g.Play(g.Hand.Count-1) && g.Health==2 && !g.Revived,"Unarmed lethal cost blocked");
        Play(g,Unyielding);
        g.Center.Morale=2;
        g.ResolveContact();
        Check(g.Health==1 && g.RevivalProtection && g.Revived && g.BetweenAttacks,"Revive on first blade");
        g.EndRound();
        Check(g.Health==1 && g.State==Phase.Command && !g.RevivalProtection,"Survive other blades only this turn");
        g.EndRound();
        Check(g.State==Phase.Overrun && g.Health==0,"No second revival");
        Check(RunAction.TryRead("SC53-1487-D8XR0XP4XP1XP00E0XP10P30C2XR0XP0XP3XP2XE0XP2XP1XP2XP00E0XP0XP0XP0XE0X",out _,out _,out _,out _,out var saved) &&
            saved.Fight.Health==1 && saved.Fight.Revived && !saved.Fight.RevivalProtection,"Real enemy revival replay");
        Console.WriteLine("PASS D8X resolve, life costs, free card, revive once, scaling, elite, shop and three acts");
    }

    static void ShieldChecks()
    {
        ShieldSummitChecks();
        const string blood="SC93-274-D8XR0XP2XP00P00E0XP30C2XR0XJ01C0XR0X";
        const string hold="SC93-40-D8XR0XP0XP0XP0XE0XP0XP00P00E0XP00C4XR0X";
        var recruited=RoadRun(blood+"P4X").Fight;
        Check(RoadRun(blood).Fight.Hand[4]==BloodRecruit && recruited.Health==90 && recruited.ShieldCount==1 &&
            recruited.Grain==3,"SC93 zero-cost recruit replay");
        var reinforced=RoadRun(hold+"P0XP0XP0XE0X").Fight;
        Check(RoadRun(hold).Fight.Hand[0]==HoldGround && reinforced.ShieldCount==1 &&
            reinforced.ShieldOpeningGuard==10,"SC93 first full block and opening guard replay");
        var recruit=new Battle(1);
        Play(recruit,BloodValor); Play(recruit,LivingWall);
        int life=recruit.Health, guard=recruit.Guard, morale=recruit.Morale;
        Play(recruit,BloodRecruit);
        Check(recruit.Health==life-10 && recruit.ShieldCount==1 && recruit.Riders[0].Life==30 &&
            recruit.Guard==guard+20 && recruit.Morale==morale+1 && recruit.Discard.Contains(BloodRecruit),
            "BloodRecruit pays once through guard and triggers both loss rewards");
        for(int i=0;i<8;i++) Play(recruit,BloodRecruit);
        recruit.Hand.Add(BloodRecruit);
        Check(recruit.Health==10 && recruit.Blocked(recruit.Hand.Count-1)!=null &&
            recruit.ShieldCount==recruit.RiderCapacity,"Lethal recruitment blocked");
        Play(recruit,Unyielding); Play(recruit,BloodRecruit);
        Check(recruit.Health==1 && recruit.Revived,"Unyielding works with BloodRecruit");
        var line=ShieldOpening();
        Play(line,HoldGround); Play(line,ReadMoves);
        line.Hand.Add(HoldGround);
        Check(line.Blocked(line.Hand.Count-1)!=null && line.Exhausted.Contains(HoldGround),"No duplicate HoldGround");
        line.ResolveContact();
        Check(line.ShieldCount==1 && line.HoldGroundUsed && line.LastBlockDraw,"First full block summons");
        line.ResolveContact();
        Check(line.ShieldCount==1 && line.LastBlockDraw,"Only one summon even with multiple blocks");
        line.EndRound();
        Check(!line.HoldGroundUsed && line.HoldGroundActive,"HoldGround resets");
        line=ShieldOpening();
        Play(line,HoldGround); Play(line,ReadMoves);
        while(line.Riders.Count<line.RiderCapacity) Play(line,ShieldSummon);
        var oldest=line.Riders[0];
        line.ResolveContact();
        Check(line.HoldGroundUsed && line.Riders[0]==oldest,"HoldGround never replaces a full formation");
        line=ShieldOpening();
        Play(line,HoldGround); Play(line,ShieldSummon); Play(line,ReadMoves);
        line.Center.Morale=3;
        line.ResolveContact();
        Check(!line.HoldGroundUsed && line.ShieldCount==1,"Troop absorption is not a perfect block");
        ShieldResolveChecks();
        ShieldManeuverChecks();
        ShieldCounterChecks();
        ShieldArtsChecks();
        ShieldPassiveChecks();
        ImmovableChecks();
        ShieldTactics();
        string full=System.IO.File.ReadAllText("Tests/ShieldReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Shield && won.Complete &&
            !won.Recalled && won.Act==3 && won.ReplayCode==full,"Three-act shield replay");
        foreach(string bad in new[]{"SC52-1-D1X","SC53-1-D9X","SC52-1-D8X","SC52-1-D7X","SC52-1-D6X","SC52-1-D5X","SC52-1-D4X","SC52-1-D3X","SC53-1-D3XD2X","SC52-1-D2X","SC53-1-D1XD2X","SC53-1-D2XD1X","SC53-1-D1XD1X","SC53-1-I8XD1X","SC53-1-D1XI8X"})
            Check(!RunAction.TryRead(bad,out _,out _),"Reject shield header "+bad);
        var run=new Campaign(1,PreviousCampaign,0,StarterSet.Shield);
        Check(run.Enter(0) && run.ReplayCode=="SC53-1-D8XR0X","Shield replay header");
        var g=run.Fight;
        Check(g.Shield && !g.Infantry && g.Deck.Count==5 && run.Deck.Count==10 &&
            Copies(g,ShieldStrike)==3 && Copies(g,ShieldGuard)==5 && Copies(g,ShieldWall)==1 && Copies(g,ShieldSummon)==1 &&
            string.Join(",",g.Hand)=="ShieldStrike,ShieldGuard,ShieldGuard,ShieldWall,ShieldSummon","Shield opening");
        foreach(var c in run.Deck) Check(Battle.RankOf(c)==CardRank.Huang && Battle.IsShieldExclusive(c) &&
            Battle.IsStarter(c) && Battle.Cards[(int)c].Cost==1,"Shield starter "+c);
        var target=g.FrontTarget;
        int hp=target.Health;
        Check(!g.Play(0) && !g.Play(3,target) && !g.Play(4,target) && g.Grain==3,"Shield targeting");
        Check(g.PreviewAttack(ShieldStrike,target)==g.PreviewAttack(Strike,target)-1 &&
            g.Play(0,target) && target.Health==hp-1 && g.Grain==2,"Single shield strike");
        Check(g.ShieldGuardValue==g.GuardValue+2 && g.Play(0) && g.Guard==3 &&
            g.Play(1) && g.Guard==3 && g.ShieldGuardValue==6,"Wall only affects later guard");
        Check(RunAction.TryRead("SC53-1-D1XR0XP4XP3XP1X",out _,out _,out _,out _,out var played),"Summon and wall");
        g=played.Fight;
        Check(g.Riders.Count==1 && g.Riders[0].Shield && g.Riders[0].Life==3 && g.CavalryCount==0 &&
            g.RiderStrikes(g.Riders[0],Elite)==0 && g.LastRiderDamage==0 && g.Guard==6,"Summon blocks immediately");
        g.EndRound();
        Check(g.FormationBonus==0 && g.ShieldGuardValue==3 && g.LastRiderDamage==2,"Shield turn reset and opening strike");
        Check(RunAction.TryRead(played.ReplayCode,out _,out _,out _,out _,out var copy) && copy.Shield &&
            copy.Fight.LastRiderDamage==2 && copy.ReplayCode==played.ReplayCode,"Replay squad opening");
        g.ChangeFormationBonus(-5);
        Check(g.ShieldGuardValue==0,"Shield guard floor");
        var first=g.Riders[0];
        for(int i=0;i<3;i++) Play(g,ShieldSummon);
        Check(g.Riders.Count==3 && !g.Riders.Contains(first),"Replace oldest squad");
        int wins=0, shops=0, intercepts=0;
        for(int seed=0;seed<200;seed++) {
            run=new Campaign(seed,PreviousCampaign,0,StarterSet.Shield);
            if(run.Council) Check(run.Decide(2) && run.Continue(),"Shield council");
            Check(run.Enter(0),"Shield first room");
            g=run.Fight;
            for(int turn=0;turn<15 && g.State==Phase.Command;turn++) {
                g.Play(g.Hand.IndexOf(ShieldSummon));
                while(g.State==Phase.Command && g.Play(g.Hand.IndexOf(ShieldStrike),g.FrontTarget)) {}
                if(turn>0) g.Play(g.Hand.IndexOf(ShieldGuard));
                if(g.State==Phase.Command) g.EndRound();
                if(turn==0 && g.Riders.Count>0 && g.Riders[0].Life<3 && g.Health==20) intercepts++;
            }
            Check(RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out copy) && copy.Shield &&
                copy.Fight.Health==g.Health && copy.Fight.Riders.Count==g.Riders.Count &&
                string.Join(",",copy.CardRewards)==string.Join(",",run.CardRewards),"Shield replay "+seed);
            if(g.State!=Phase.Held) continue;
            wins++;
            foreach(var card in run.CardRewards) Check(ShieldPool(card),"Shield reward "+card);
            Check(run.CardRewards.Count==4 && run.Continue(1) && run.Enter(0),"Advance as shield");
            if(!run.Shopping) continue;
            shops++;
            foreach(var offer in run.Stock) if(offer.Tactic.HasValue) Check(ShieldPool(offer.Tactic.Value),"Shield shop");
        }
        Check(shops>0 && wins>0 && intercepts>0,"Shield shop, victory and interception");
        Console.WriteLine($"PASS shield, {wins} victories, {shops} shops, {intercepts} partial interceptions");
    }

    static bool ShieldPool(Card card) => !Battle.IsArcherExclusive(card) && !Battle.IsCavalryExclusive(card) && !Battle.IsInfantryExclusive(card) &&
        card!=ShieldWall && card!=ShieldSummon && Battle.RankOf(card)!=CardRank.Tian;

    static void SwordWaveChecks()
    {
        Check(Battle.IsInfantryExclusive(SwordWave) && Battle.IsSwordAttack(SwordWave) &&
            Battle.RankOf(SwordWave)==CardRank.Xuan && Battle.NeedsTarget(SwordWave) &&
            !Battle.IsStarter(SwordWave) && !Battle.Cards[(int)SwordWave].Exhaust,"Sword Wave is an advanced combo");
        const string award="SC53-4450-I9XR0XP4XP30E0XP10P13P0XE0XP03";
        Check(RunAction.TryRead(award,out _,out _,out _,out _,out var win) &&
            win.CardRewards[0]==SwordWave && win.Deck.Count==12 && win.Continue(1) && win.Deck[12]==SwordWave,"Sword Wave reward");
        Check(RunAction.TryRead("SC53-21-I9XR0XP4XP00P10E0XP00P01P12C1XR0X",out _,out _,out _,out _,out var shop) &&
            shop.Shopping && System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==SwordWave && o.Price==30),"Sword Wave shop");
        const string ready=award+"C1XR0XE0X";
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out var run),"Draw Sword Wave");
        var g=run.Fight;
        Check(g.Hand[3]==SwordWave && g.BaseCost(SwordWave)==1 && g.PreviewAttack(SwordWave,g.Boss)==4 &&
            !g.Commit(3) && !g.BonusActive(SwordWave) && g.Cost(SwordWave)==1,"Preview and invalid target cannot discount");
        Check(g.Commit(3,g.Boss) && g.Grain==2,"First wave pays before counting as a combo");
        g.ResolveCardContact();
        Check(g.Pending==SwordWave && g.Boss.Health==12,"First wave strike");
        g.ResolveCardContact();
        Check(g.Boss.Health==10 && g.Discard.Contains(SwordWave) && g.Cost(SwordWave)==0 &&
            g.BonusActive(SwordWave) && g.BaseCost(SwordWave)==1,"Second wave strike and discount");
        Check(RunAction.TryRead(ready+"P13P0XP2X",out _,out _,out _,out _,out var free),"Play combo then two guards");
        g=free.Fight;
        Check(g.Grain==0 && g.Hand[1]==SwordWave && g.Play(1,g.Boss) && g.Grain==0 && g.Boss.Health==8 &&
            RunAction.TryRead(g.ReplayCode,out _,out _,out _,out _,out var replay) && replay.Fight.Boss.Health==8,
            "Play at zero grain and replay");
        g.EndRound();
        Check(g.Cost(SwordWave)==1 && !g.BonusActive(SwordWave),"Discount ends with the turn");
        foreach(Card opener in new[]{SwordStrike,InsightStrike,ForestStrike,FreeForestStrike,SwordWave,BambooBreak}) {
            g=new Battle(3,PreviousSingle);
            g.Center.Health=40;
            Play(g,opener);
            int grain=g.Grain;
            g.Deck.Add(SwordWave);
            g.Draw(1);
            Check(g.Hand[g.Hand.Count-1]==SwordWave && g.Play(g.Hand.Count-1,g.Center) &&
                g.Grain==grain && g.Cost(SwordWave)==0,"Any previous combo discounts a later draw: "+opener);
        }
        g=new Battle(3,PreviousSingle);
        g.Center.Health=30;
        Play(g,Relentless);
        Play(g,SwordGuard);
        Check(g.Cost(SwordWave)==1 && g.PreviewAttack(SwordWave,g.Center)==6,"Non-combo cards leave the cost unchanged");
        Play(g,SwordWave);
        Check(g.Grain==0 && g.Center.Health==24,"Relentless gives three two-point hits");
        Play(g,SwordWave);
        Check(g.Center.Health==20 && g.Grain==0,"A second wave is free and hits twice");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Cost(SwordWave)==1 && g.SwordHitCount==3,"Extra turn starts fresh");
        g=new Battle(3,PreviousSingle);
        Play(g,SwordGuard);
        Play(g,SwordGuard);
        Play(g,SwordGuard);
        g.Hand.Add(SwordWave);
        Check(!g.Play(g.Hand.Count-1,g.Center) && !g.ComboPlayedThisTurn,"Without a combo zero grain blocks the card");
        string full=System.IO.File.ReadAllText("Tests/SwordWaveReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var complete) && complete.Complete &&
            complete.ReplayCode==full && System.Linq.Enumerable.Contains(complete.Deck,SwordWave),
            "Three acts with paid and free Sword Waves");
    }

    static void BambooBreakChecks()
    {
        Check(Battle.RankOf(BambooBreak)==CardRank.Di && Battle.IsInfantryExclusive(BambooBreak) &&
            Battle.IsSwordAttack(BambooBreak) && Battle.NeedsTarget(BambooBreak) && !Battle.IsStarter(BambooBreak) &&
            !Battle.Cards[(int)BambooBreak].Exhaust,"Bamboo Break is an advanced sword combo");
        const string award="SC53-906-IAXR0XP4XP00P10E0XP01P02";
        Check(RunAction.TryRead(award,out _,out _,out _,out _,out var run) && run.CardRewards[0]==BambooBreak &&
            run.Deck.Count==12 && run.Continue(1) && run.Deck[12]==BambooBreak,"Bamboo Break first reward");
        Check(RunAction.TryRead("SC53-42-IAXR0XP4XP33E0XP03C0XR0X",out _,out _,out _,out _,out var shop) &&
            shop.Shopping && System.Linq.Enumerable.Any(shop.Stock,o=>o.Tactic==BambooBreak && o.Price==60),"Bamboo Break shop");
        Check(!RunAction.TryRead("SC52-1-IAX",out _,out _) && !RunAction.TryRead("SC53-1-I:X",out _,out _) &&
            !RunAction.TryRead("SC53-1-ICX",out _,out _),"Reject unsupported sword revisions");
        const string ready=award+"C1XR0XE0X";
        Check(RunAction.TryRead(ready,out _,out _,out _,out _,out var replay),"Bamboo Break draw");
        var g=replay.Fight;
        Check(g.Hand[3]==BambooBreak && g.Cost(BambooBreak)==2 && g.PreviewAttack(BambooBreak,g.Boss)==3 &&
            !g.Commit(3) && !g.BonusActive(BambooBreak) && g.CombosThisTurn==0,"Invalid play and preview do not add combos");
        Check(g.Play(2,g.Boss) && g.Boss.Health==12 && g.BonusActive(BambooBreak) &&
            g.PreviewAttack(BambooBreak,g.Boss)==4 && g.Commit(2,g.Boss) && g.Grain==0,"Pay two for four blades");
        for(int i=1;i<=4;i++) {
            g.ResolveCardContact();
            Check(g.Boss.Health==12-i && g.PendingSwordHits==4-i && g.Pending.HasValue==(i!=4),"Fixed count at contact "+i);
        }
        Check(g.CombosThisTurn==2 && g.Discard.FindAll(c=>c==BambooBreak).Count==1 &&
            RunAction.TryRead(ready+"P23P23",out _,out _,out _,out _,out var copy) &&
            copy.Fight.Boss.Health==8 && copy.Fight.CombosThisTurn==2,"Discard once and replay both combos");
        g.EndRound();
        Check(g.CombosThisTurn==0 && g.SwordHitsFor(BambooBreak)==3,"Reset every round");

        g=new Battle(3,PreviousSingle);
        g.Center.Health=50;
        Play(g,Relentless);
        Check(g.SwordHitsFor(BambooBreak)==4 && !g.BonusActive(BambooBreak),"Relentless is not a combo");
        Play(g,BambooBreak);
        Check(g.Center.Health==46 && g.CombosThisTurn==1 && g.SwordHitsFor(BambooBreak)==4,"First combo boost only once");
        Play(g,SwordWave);
        Play(g,FreeForestStrike);
        Check(g.CombosThisTurn==3 && g.SwordHitsFor(BambooBreak)==6 && g.SwordHitsFor(SwordStrike)==2,
            "Count each prior combo once, including free plays");
        Play(g,SwordGuard);
        int hp=g.Center.Health;
        Play(g,BambooBreak);
        Check(g.Center.Health==hp-6 && g.CombosThisTurn==4,"Six blades despite intervening non-combo cards");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.CombosThisTurn==0 && g.SwordHitsFor(BambooBreak)==4,"Extra turn resets combo count");
        g=new Battle(3,PreviousSingle);
        g.Center.Health=1;
        int boss=g.Boss.Health;
        Play(g,BambooBreak);
        Check(!g.Pending.HasValue && g.PendingSwordHits==0 && g.Boss.Health==boss && g.Grain==1 &&
            g.CombosThisTurn==1,"Lethal first blade stops without retargeting");
    }

    static void SwordTrainingChecks()
    {
        foreach(var role in new[]{StarterSet.Infantry,StarterSet.InfantryBamboo,StarterSet.Cavalry,StarterSet.Shield,StarterSet.Archer}) {
            var old=new Campaign(1,"SC90",0,role);
            var now=new Campaign(1,"SC91",0,role);
            var pool=now.RegularCards();
            Check(pool.Remove(SwordTraining)==(role==StarterSet.Infantry) &&
                System.Linq.Enumerable.SequenceEqual(pool,old.RegularCards()) &&
                System.Linq.Enumerable.SequenceEqual(now.Deck,old.Deck),"SwordTraining pool "+role);
        }
        Check(Battle.RankOf(SwordTraining)==CardRank.Di && Battle.IsInfantryExclusive(SwordTraining) &&
            !Battle.NeedsTarget(SwordTraining) && !Battle.IsAttack(SwordTraining),"SwordTraining metadata");
        var g=new Battle(3);
        g.Center.Health=500;
        Play(g,Swallow);
        Play(g,SwordTraining);
        Check(g.Grain==2 && g.TrainingHits==0 && g.SwordTrainingActive && g.Exhausted.Contains(SwordTraining),"No retroactive hits");
        g.Hand.Add(SwordTraining);
        Check(g.Blocked(g.Hand.Count-1)!=null,"No stacking");
        Play(g,Swallow);
        Check(g.TrainingHits==2 && g.SwordIntent==0,"Two contacts");
        Play(g,Thunder); Next(g);
        Check(g.TrainingHits==2 && g.TrainingRewards==0,"Partial progress across turns");
        g.Hand.Add(Swallow);
        int hp=g.Center.Health;
        Check(g.PreviewAttack(Swallow,g.Center)==20 && g.TrainingHits==2 && g.Commit(g.Hand.Count-1,g.Center),"Preview is pure");
        g.ResolveCardContact();
        Check(g.Pending.HasValue && g.SwordIntent==0 && g.Center.Health==hp-10,"Do not spend new intent inside a combo");
        g.ResolveCardContact();
        Check(!g.Pending.HasValue && g.SwordIntent==1 && g.TrainingHits==1 && g.Center.Health==hp-20,"Gain on final contact");
        Check(g.PreviewAttack(ThroatCut,g.Center)==60,"Next sword doubles new intent");
        Play(g,ThroatCut);
        Check(g.SwordIntent==0 && g.TrainingHits==2,"Single sword spends intent and counts");
        g.Center.Health=1;
        Play(g,Swallow);
        Check(g.TrainingHits==0 && g.SwordIntent==1,"Lethal first blade ends the card early");

        g=new Battle(2);
        g.Center.Health=500;
        Play(g,SwordTraining); Play(g,TenBlades);
        for(int i=0;i<6;i++) Play(g,Swallow);
        Check(g.TrainingRewards==3 && g.TrainingHits==0 && g.BladeCount==2,"Stop at three payouts");
        Play(g,Thunder); Next(g);
        Play(g,Swallow);
        Check(g.TrainingRewards==0 && g.TrainingHits==2,"Cap resets on extra turn");

        g=new Battle(1);
        g.Center.Guard=200;
        Play(g,SwordTraining);
        for(int i=0;i<4;i++) Play(g,Relentless);
        Play(g,Swallow);
        Check(g.SwordIntent==2 && g.TrainingHits==0 && g.Center.Guard==140,"Six guarded hits give two intent");
        g=new Battle(4);
        g.Center.Health=10;
        Play(g,SwordTraining); Play(g,LotusSong);
        Check(!g.Center.Alive && g.TrainingHits==1 && g.SwordIntent==1,"Retarget keeps contact count");
        g=Encounter(Room.Elite,b=>b.Boss.Order==EnemyOrder.Hide);
        Next(g);
        Play(g,SwordTraining); Play(g,Swallow,g.Boss);
        Check(g.TrainingHits==1 && !g.Boss.Evading,"Ignore dodged contact");
        var offer=RoadRun("SC91-158-IBXR0XP20P00");
        Check(offer.CardRewards[1]==SwordTraining && offer.Continue(2) &&
            System.Linq.Enumerable.Contains(RoadRun(offer.ReplayCode).Deck,SwordTraining),"Training reward replay");
        var shop=RoadRun("SC91-424-IBXR0XP0XP30E0XP00C2XR0XJ01C0XR1XJ01C0XR1X");
        Check(shop.Stock[9].Tactic==SwordTraining && shop.Stock[9].Price==60 && shop.Buy(9) &&
            System.Linq.Enumerable.Contains(RoadRun(shop.ReplayCode).Deck,SwordTraining),"Training shop replay");
        const string hand="SC91-172-IBXR0XP4XP20P20C3XR0X";
        Check(RoadRun(hand).Fight.Hand[3]==SwordTraining,"Training in hand");
        var replay=RoadRun(hand+"P3XP3XP00E0XP32").Fight;
        Check(replay.SwordTrainingActive && replay.SwordIntent==1 && replay.TrainingHits==1 &&
            replay.TrainingRewards==1,"Carry hits and gain intent on replay");
        Console.WriteLine("PASS SC91 training, deferred intent, extra turns, hit cap, guards and evasion");
    }

    static void SwordSchoolChecks()
    {
        SwordTrainingChecks();
        const string evasive="SC93-93-IBXR0XP20P20C1XR0X";
        Check(RoadRun(evasive).Fight.Hand[0]==DodgeIntent &&
            RoadRun(evasive+"P0XE0X").Fight.SwordIntent==1,"SC93 dodge replay");
        var dodge=ShieldOpening();
        Play(dodge,DodgeIntent);
        Check(dodge.SwordIntent==0 && dodge.Dodges==1 && dodge.Exhausted.Contains(DodgeIntent),"Dodge first, gain intent on success");
        dodge.Hand.Add(DodgeIntent);
        Check(dodge.Blocked(dodge.Hand.Count-1)!=null,"No duplicate dodge");
        Play(dodge,Wandering); Play(dodge,LeaveNoTrace);
        dodge.ResolveContact();
        Check(dodge.SwordIntent==1 && dodge.DodgeDraw==1,"Dodge rewards coexist");
        dodge.EndRound();
        Check(dodge.SwordIntent==2 && dodge.DodgeRewards==0,"Two intent cap and reset");
        Play(dodge,SnowStep); dodge.ResolveContact();
        Check(dodge.SwordIntent==3,"More intent next turn");
        var found=new System.Collections.Generic.HashSet<Card>();
        foreach(var row in System.IO.File.ReadAllLines("Tests/SwordSchools.txt")) {
            var fields=row.Split(' ');
            var card=(Card)Enum.Parse(typeof(Card),fields[0]);
            Check(found.Add(card) && Battle.IsSwordSchool(card)==(card!=LeaveNoTrace) && Battle.IsInfantryExclusive(card)==(card!=LeaveNoTrace) &&
                !Battle.IsStarter(card) && !Battle.IsArcherExclusive(card) && !Battle.IsShieldExclusive(card),"Sword school "+card);
            Check(RunAction.TryRead(fields[1],out _,out _,out _,out _,out var campaign) && campaign.Infantry &&
                campaign.Fight.Hand.Contains(card) && campaign.ReplayCode==fields[1],"Earn and draw "+card);
            var fight=campaign.Fight;
            if(card==FlowingSword) {
                Check(fight.Blocked(0)!=null,"Need two combos");
                PlayFromHand(fight,SwordStrike);
                PlayFromHand(fight,SwordStrike);
            }
            if(card==SwallowReturn) PlayFromHand(fight,SwordStrike);
            if(card==Shift) { PlayFromHand(fight,SwordGuard); PlayFromHand(fight,SwordGuard); }
            if(card==BrushOff) {
                Check(fight.Blocked(fight.Hand.IndexOf(card))!=null,"Kill first");
                Check(fight.Play(2,fight.Center),"Kill to unlock Brush Off");
            }
            int slot=fight.Hand.IndexOf(card);
            if(card==FocusSword)
                Check(!fight.Play(slot) && !fight.Play(slot,null,3) && fight.Play(slot,null,1),"Exactly one other card");
            else PlayFromHand(fight,card);
            Check(RunAction.TryRead(campaign.ReplayCode,out _,out _,out _,out _,out var copy) &&
                copy.ReplayCode==campaign.ReplayCode && copy.Fight.Grain==fight.Grain &&
                string.Join(",",copy.Fight.Hand)==string.Join(",",fight.Hand) &&
                string.Join(",",copy.Fight.Discard)==string.Join(",",fight.Discard) &&
                copy.Fight.SwordIntent==fight.SwordIntent && copy.Fight.Dodges==fight.Dodges,"Replay "+card);
            for(int i=0;i<fight.Hand.Count;i++) Check(fight.CostAt(i)==copy.Fight.CostAt(i),"Copy cost "+card);
            foreach(var enemy in fight.Enemies) Check(copy.Fight.Enemies[(int)enemy.Slot].Health==enemy.Health,"Target "+card);
        }
        Check(found.Count==36,"Every sword school card has a real campaign replay");
        const string secondElite="SC53-3-IBXR0XP4XP00P10E0XP12C0XR1XP4XP00P10E0XP10P13P23E0XP23P23C1XR1XP4XP00P10E0XP00P0XP0XE0XP00P41P42C0XR1XC0XR1XP4XP33E0XE0XP13P33P0XE0XE0XP33P13";
        Check(RunAction.TryRead(secondElite,out _,out _,out _,out _,out var pair) &&
            !pair.KnightErrant && pair.Current==Room.Elite && pair.CardRewards.Count==4 &&
            pair.Continue(1) && pair.KnightErrant,"Collect both signature cards from elite rewards");

        Battle bandits=null;
        for(int seed=0;seed<50 && bandits==null;seed++) {
            var run=new Campaign(seed,PreviousCampaign,infantry:true);
            if(run.Enter(0) && run.Fight?.Bandits==true && run.Fight.Leaderless) bandits=run.Fight;
        }
        Check(bandits!=null,"Bandit skirmish for evasion");
        Play(bandits,SnowStep);
        var firstAttacker=bandits.NextAttacker;
        bandits.ResolveContact();
        Check(bandits.LastDodged && bandits.Dodges==0 && bandits.Health==20 &&
            bandits.NextAttacker==firstAttacker,"One dodge avoids only the first blade");
        bandits.ResolveContact();
        Check(!bandits.LastDodged && bandits.Health==19,"Second blade hits");


        var g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        g.Center.Health=80;
        Play(g,SwordChime);
        Play(g,TenBlades);
        for(int i=0;i<5;i++) Play(g,Swallow);
        Check(g.ChimeCount==2 && g.BladeCount==0 && g.Center.Health==60 && g.Hand.Count==1,
            "Three combo cards draw once, ten hits deal ten extra damage");
        Play(g,ChaseMoon);
        Check(g.Hand.Count==3 && g.ChimeCount==0,"Previous combo and chime draws");
        Play(g,FlowingSword);
        Check(g.Hand.Count==5,"Two more cards after combos");

        g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        g.Center.Health=60;
        Play(g,TemperSword);
        Play(g,HiddenSword);
        g.Hand.Add(SwordGuard);
        g.Hand.Add(FocusSword);
        Check(g.Play(1,null,1) && g.SwordIntent==7 && g.Guard==2,"Build seven intent");
        g.EndRound();
        Check(g.SwordIntent==7 && g.PreviewAttack(SplitSky,g.Center)==29 &&
            g.PreviewAttack(ThroatCut,g.Center)==18 && g.PreviewAttack(SwordStrike,g.Center)==9,"Keep intent across turns");
        Play(g,SplitSky);
        Check(g.Center.Health==31 && g.SwordIntent==0,"Spend intent once");
        g.Center.Guard=8;
        Play(g,Rainbow);
        Check(g.Center.Health==25 && g.Center.Guard==8,"Bypass guard without removing it");

        g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        g.Center.Health=40;
        Play(g,Wandering);
        Play(g,SwordGuard);
        Play(g,SwallowTurn);
        Check(g.Dodges==1,"Turn after a defense");
        Play(g,HiddenSword);
        Play(g,Shift);
        Check(g.Dodges==2 && g.Guard==1,"Trade guard for evasion");
        Play(g,RippleStep);
        Check(g.Dodges==4 && g.Hand.Count==1,"Two more dodges and draw");
        Play(g,LeaveNoTrace);
        int hp=g.Health;
        g.EndRound();
        Check(g.Health==hp && g.Hand.Count>5 && g.Dodges==0 && !g.DodgeAll && g.Grain==4,"Dodge phase, draw and grain");

        g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        g.Center.Health=80;
        g.Hand.Add(InsightStrike);
        g.Deck.Add(SwordGuard);
        g.Deck.Add(InsightStrike);
        Play(g,SwordWind);
        Check(g.CostAt(0)==2 && g.CostAt(1)==1 && g.CostAt(2)==1,"Only drawn combos discounted");
        g.DiscardAt(0);
        Check(g.CostAt(0)==1 && g.CostAt(1)==1,"Individual discounts move with the card");
        Play(g,SwordControl);
        g.Hand.Add(Lamplight);
        Check(g.Play(g.Hand.Count-1,null,0) && g.CostAt(2)==1,"Retrieved copy discounted");
        Play(g,SwordStrike);
        Play(g,SwallowReturn);
        Check(g.Hand[g.Hand.Count-1]==SwordStrike && g.CostAt(g.Hand.Count-1)==0 && !g.CanReturnAttack,"Last attack retrieved once");
        Play(g,FlyingSword);
        Check(g.Deck[0]==FlyingSword && !g.CanReturnAttack,"Flying sword to bottom");
        g.Discard.Clear();
        g.Discard.Add(SwordWave);
        Play(g,BackEdge);
        Check(g.Deck[g.Deck.Count-1]==SwordWave && g.DiscardAttacks==1,"Return attack to top");
        g.Deck.Clear();
        g.Deck.AddRange(new[]{SwordGuard,SwordWave,Swallow});
        int hand=g.Hand.Count;
        Play(g,SwordCall);
        Check(g.Hand.Count==hand+2 && g.Deck.Count==1 && g.Deck[0]==SwordGuard,"Fetch only combos");

        g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        g.Center.Health=20;
        Play(g,FindGap);
        Check(g.PreviewAttack(PierceHeart,g.Center)==6,"Pierce base then exposure");
        Play(g,PierceHeart);
        Check(g.Center.Health==14 && g.CanTarget(ShadowStrike,g.Boss) && g.CanTarget(TenSteps,g.Boss),"Two bypass attacks");
        g.Center.Health=2;
        int before=g.Grain;
        Play(g,FatalCut);
        Check(g.Grain==before,"Refund on kill");
        Play(g,BrushOff);
        Check(g.Hand.Count==2 && g.Dodges==1,"Escape after a kill");

        g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        g.Center.Health=1;
        g.Hand.Add(TenSteps);
        Play(g,TenSteps);
        Check(g.CostAt(0)==2 && g.CostAt(1)==0 && g.Grain==1,"Only killing copy is free");
        Check(g.Play(1,g.Boss) && g.Grain==1,"Free follow-up");
        g=new Battle(3,PreviousSingle);
        g.Hand.Clear();
        Play(g,Breeze);
        Check(g.Hand.Count==2,"Breeze draw with empty hand");
        Play(g,DrinkAlone);
        Check(g.Hand.Count==3,"Discard and draw one extra");
        Play(g,SwordUnity);
        Check(g.Cost(ThroatCut)==1 && g.Cost(HiddenSword)==1,"Discount attacks only");
        Play(g,SwordStrike);
        Play(g,Sheathe);
        Check(g.Guard==1 && g.Hand.Count==4 && g.Cost(ThroatCut)==2,"Sheathe draw after attack");
        Play(g,SwordCourage);
        Check(g.Morale==2,"Courage morale");
        Console.WriteLine("PASS all 36 sword school rewards, combos, intent, evasion, retrieval, kill chains and replays");
    }

    static void PlayFromHand(Battle g,Card card)
    {
        int index=g.Hand.IndexOf(card);
        Check(index>=0 && g.Play(index,Battle.NeedsTarget(card) ? g.FrontTarget : null),
            "Play from hand "+card+" "+g.ReplayCode+" "+g.Blocked(index));
    }

    static void InfantryChecks()
    {
        SwordSchoolChecks();
        BambooBreakChecks();
        SwordWaveChecks();
        RelentlessChecks();
        LamplightChecks();
        ForestStrikeChecks();
        FervorChecks();
        InsightChecks();
        Check(!RunAction.TryRead("SC51-3-I1X",out _,out _) && !RunAction.TryRead("SC52-3-I1XI1X",out _,out _) &&
            !RunAction.TryRead("SC52-3-I9X",out _,out _) && !RunAction.TryRead("SC52-3-I1XI2X",out _,out _),"Reject unsupported or duplicate profession");
        Check(RunAction.TryRead("SC52-3-",out _,out _,out _,out _,out var original) && !original.Infantry,
            "Existing campaigns remain cavalry");
        string full=System.IO.File.ReadAllText("Tests/InfantryReplay.txt").Trim();
        Check(RunAction.TryRead(full,out _,out _,out _,out _,out var won) && won.Infantry &&
            won.Complete && won.Tumu && won.Fight.Infantry && won.ReplayCode==full,
            "Three-act infantry replay through Changping, Northern Expedition and Tumu");
        string current=System.IO.File.ReadAllText("Tests/InsightReplay.txt").Trim();
        Check(RunAction.TryRead(current,out _,out _,out _,out _,out var updated) && updated.Complete &&
            updated.Infantry && updated.Fight.Infantry && updated.Starters==StarterSet.InfantryInsight && updated.ReplayCode==current,
            "Six-card opening through Mobei, Northern Expedition and Tumu");
        string seven=System.IO.File.ReadAllText("Tests/FervorReplay.txt").Trim();
        Check(RunAction.TryRead(seven,out _,out _,out _,out _,out var latest) && latest.Complete &&
            latest.Starters==StarterSet.InfantryFervor && latest.ReplayCode==seven,
            "Seven-card opening through Jieting, Tongguan and Bitiguan");
        Check(RunAction.TryRead("SC52-3-I3XR0X",out _,out _,out _,out _,out var previous) &&
            previous.Deck.Count==15 && previous.Fight.Hand.Count==7 && previous.Fight.Deck.Count==8 &&
            Copies(previous.Fight,SwordStrike)==7 && Copies(previous.Fight,SwordGuard)==6,
            "Earlier seven-card openings keep the original fifteen-card deck");
        string twelve=System.IO.File.ReadAllText("Tests/Infantry12Replay.txt").Trim();
        Check(RunAction.TryRead(twelve,out _,out _,out _,out _,out var compact) && compact.Complete &&
            compact.Starters==StarterSet.InfantryTwelve && compact.ReplayCode==twelve,
            "Twelve-card starting deck through Mobei, Jieting and Northern Expedition");
        string forest=System.IO.File.ReadAllText("Tests/ForestReplay.txt").Trim();
        Check(RunAction.TryRead(forest,out _,out _,out _,out _,out var advanced) && advanced.Complete &&
            advanced.Starters==StarterSet.InfantryFive && advanced.ReplayCode==forest &&
            System.Linq.Enumerable.Contains(advanced.Deck,ForestStrike) &&
            !System.Linq.Enumerable.Contains(advanced.Deck,FreeForestStrike),"Forest deck and copies across all three acts");
        int shops=0, victories=0;
        for(int seed=0;seed<500;seed++) {
            var run=new Campaign(seed,PreviousCampaign,shopUnlocks:seed%2,infantry:true);
            Check(string.Join(",",run.Chapters)==string.Join(",",new Campaign(seed,PreviousCampaign).Chapters),"Selection preserves route RNG");
            if(run.Council) Check(run.Decide(2) && run.Continue(),"Infantry council");
            Check(run.Enter(0) && run.Fight.Infantry,"Infantry battle");
            var fight=run.Fight;
            Check(Copies(fight,SwordStrike)==5 && Copies(fight,SwordGuard)==5 && Copies(fight,InsightStrike)==1 &&
                fight.Deck.Count==7 && run.Deck.Count==12 && Copies(fight,Fervor)==1 &&
                string.Join(",",fight.Hand)=="SwordStrike,SwordGuard,SwordStrike,InsightStrike,Fervor","Infantry opening");
            Check(fight.Play(1) && fight.Guard==fight.GuardValue && fight.Grain==2,"One grain guard");
            for(int i=0;i<8 && fight.State==Phase.Command;i++) {
                fight.Play(fight.Hand.IndexOf(InsightStrike),fight.FrontTarget);
                while(fight.State==Phase.Command && fight.Play(fight.Hand.IndexOf(SwordStrike),fight.FrontTarget)) {}
                if(fight.State==Phase.Command) fight.EndRound();
            }
            Check(RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var copy) &&
                copy.Infantry && copy.ReplayCode==run.ReplayCode && copy.Fight.Health==fight.Health &&
                string.Join(",",copy.CardRewards)==string.Join(",",run.CardRewards),"Infantry replay");
            if(fight.State!=Phase.Held) continue;
            victories++;
            var set=new System.Collections.Generic.HashSet<Card>();
            foreach(var card in run.CardRewards) Check(!Battle.IsCavalryExclusive(card) &&
                card!=InsightStrike && card!=Fervor && card!=FreeForestStrike && set.Add(card),"Unique infantry rewards without starter-only cards");
            Check(set.Count==4 && run.Continue(1) && run.Enter(0),"Four rewards and advance");
            if(!run.Shopping) continue;
            shops++;
            foreach(var offer in run.Stock) if(offer.Tactic.HasValue)
                Check(!Battle.IsCavalryExclusive(offer.Tactic.Value) && offer.Tactic!=InsightStrike && offer.Tactic!=Fervor && offer.Tactic!=FreeForestStrike,
                    "No cavalry or starter-only stock");
        }
        Check(shops>0 && victories>0,"Infantry reached shops and victories");
        for(int morale=-3;morale<=6;morale++) {
            var g=new Battle(3,PreviousSingle);
            var target=g.Center;
            target.Health=30;
            target.Guard=1;
            g.ChangeMorale(morale);
            int total=g.PreviewAttack(Strike,target);
            Check(g.PreviewAttack(SwordStrike,target)==total,"Same total as cavalry");
            g.Hand.Add(SwordStrike);
            Check(g.Commit(g.Hand.Count-1,target),"Commit swords");
            g.ResolveCardContact();
            Check(g.Pending==SwordStrike && target.Health+target.Guard==31-(total+1)/2 &&
                g.Discard.Count==0 && !g.Play(1),"First hit rounds up, command still pending");
            g.ResolveCardContact();
            Check(target.Health+target.Guard==31-total && g.Grain==2 && g.Discard.Count==1 && !g.Pending.HasValue,
                "Two contacts, one payment and discard");
            g.ChangeFormationBonus(morale);
            Play(g,SwordGuard);
            Check(g.Guard==g.GuardValue,"Infantry guard uses formation");
        }
        for(int flags=0;flags<4;flags++) {
            var clash=new Battle(3,PreviousSingle);
            if((flags&1)!=0) clash.Status.Weaken(1);
            if((flags&2)!=0) clash.Center.Status.Expose(1);
            clash.Center.Health=10;
            int expected=clash.PreviewAttack(Strike,clash.Center);
            Check(clash.PreviewAttack(SwordStrike,clash.Center)==expected,"Single rounding for both swords");
            Play(clash,SwordStrike,clash.Center);
            Check(clash.Center.Health==10-expected,"Status preview matches two-hit resolution");
        }
        var fury=new Battle(4,PreviousSingle);
        fury.Center.Health=6;
        Play(fury,Fury);
        Check(fury.PreviewAttack(SwordStrike,fury.Center)==3 && fury.FuryStacks==1,"Preview first sword only");
        Play(fury,SwordStrike);
        Check(fury.FuryStacks==0 && fury.Center.Health==3,"Fury consumed once");
        fury.Center.Health=1;
        int boss=fury.Boss.Health;
        fury.Hand.Add(SwordStrike);
        Check(fury.Commit(fury.Hand.Count-1,fury.Center),"Lethal slash");
        fury.ResolveCardContact();
        Check(!fury.Pending.HasValue && !fury.Center.Alive && fury.Boss.Health==boss,"No second swing or retarget");
        Console.WriteLine($"PASS infantry, {victories} victories, {shops} shops");
    }

    static void CavalryBridges()
    {
        foreach(var role in new[]{StarterSet.Cavalry,StarterSet.LegacyCavalry,StarterSet.Infantry,StarterSet.Shield,StarterSet.Archer}) {
            var expected=new Campaign(1,"SC89",0,role).RegularCards();
            if(role==StarterSet.Cavalry) {
                Check(expected.Count==64 && !expected.Contains(ChargeRecruit) && !expected.Contains(FlankingRide),"SC89 pool");
                expected.Add(ChargeRecruit);
                expected.Add(FlankingRide);
            }
            Check(System.Linq.Enumerable.SequenceEqual(expected,new Campaign(1,"SC90",0,role).RegularCards()),"SC90 pool "+role);
        }
        foreach(Card k in new[]{ChargeRecruit,FlankingRide})
            Check(Battle.IsCavalryExclusive(k) && Battle.RankOf(k)==CardRank.Xuan && !Battle.NeedsTarget(k) &&
                Battle.Cards[(int)k].Cost==1 && !Battle.IsCharge(k),"Bridge metadata "+k);
        var g=new Battle(2);
        Check(!g.BonusActive(ChargeRecruit) && !g.BonusActive(FlankingRide),"No opening bonus");
        Play(g,ChargeRecruit);
        Check(g.CavalryCount==1 && g.Distance==0 && g.Grain==2 && g.Exhausted.Contains(ChargeRecruit),"Plain recruit");
        g=new Battle(2);
        g.Center.Health=30;
        g.Acquire(Treasure.TigerTally);
        Play(g,Retreat); Play(g,Charge);
        g.Hand.Add(ChargeRecruit);
        int slot=g.Hand.Count-1;
        Check(g.Grain==0 && g.ChargeKillThisTurn && g.CostAt(slot)==0 && g.Blocked(slot)==null &&
            g.BonusActive(ChargeRecruit) && g.Play(slot),"Charge kill pays for recruitment");
        Check(g.Riders.Count==1 && g.Riders[0].Elite && g.Distance==1 && g.BonusActive(FlankingRide),"Tiger Tally then distance");
        Play(g,Thunder); Next(g);
        Check(!g.ChargeKillThisTurn && !g.ChargedThisTurn && g.Cost(ChargeRecruit)==1,"Extra turn clears discount");
        g=new Battle(3);
        g.Center.Health=40;
        Play(g,Enlist); Play(g,Retreat); Play(g,MassCharge);
        Check(!g.Center.Alive && g.KilledThisTurn && !g.ChargeKillThisTurn && g.Cost(ChargeRecruit)==1,"Squad kill is not commander kill");
        Play(g,ChargeRecruit);
        Check(g.CavalryCount==2 && g.Distance==1,"Nonlethal charge still earns distance");
        g=new Battle(3);
        g.Center.Health=20;
        Play(g,Strike); Play(g,Charge,g.Enemies[1]);
        Check(g.KilledThisTurn && !g.ChargeKillThisTurn && g.BonusActive(ChargeRecruit) && g.Cost(ChargeRecruit)==1,"Unrelated kill and zero charge");
        g.Enemies[1].Health=20;
        Play(g,Whip); Play(g,SweepCharge);
        Check(g.Cost(ChargeRecruit)==0,"Sweep earns discount after earlier unrelated kill");
        g=new Battle(1);
        g.Acquire(Treasure.ShortBow);
        foreach(var enemy in g.Enemies) enemy.Health=40;
        Play(g,Retreat); Play(g,Charge);
        Check(g.KilledThisTurn && !g.ChargeKillThisTurn && g.Cost(ChargeRecruit)==1,"Short bow kill is not a charge kill");
        g=new Battle(1);
        Play(g,Overrun); Play(g,Dust); Play(g,Charge);
        Check(g.ChargeKillThisTurn && g.Cost(ChargeRecruit)==0,"Commander overrun");
        g=new Battle(1);
        g.Acquire(Treasure.ChampionSeal);
        g.Center.Health=30;
        Play(g,Retreat); Play(g,Charge); Play(g,ChargeRecruit);
        Check(!g.SpentDistanceThisTurn && g.ChargeKillThisTurn && g.Distance==2,"Preserved distance still counts");
        for(int n=0;n<=3;n++) {
            g=new Battle(3);
            for(int i=0;i<n;i++) Play(g,Enlist);
            Check(g.FlankingGain==Math.Min(3,1+n) && g.BonusActive(FlankingRide)==(n>0),"Preview "+n);
            Play(g,FlankingRide);
            Check(g.Distance==Math.Min(3,1+n) && g.MovesThisTurn==1 && g.Discard.Contains(FlankingRide),"One gain "+n);
        }
        var first=g.Riders[0];
        Play(g,ChargeRecruit);
        Check(g.Riders.Count==3 && !g.Riders.Contains(first),"Replace oldest");
        g=new Battle(3);
        g.Acquire(Treasure.RedHare);
        Play(g,Wind); Play(g,Enlist); Play(g,Enlist); Play(g,FlankingRide);
        Check(g.Distance==7 && g.MovesThisTurn==1,"Wind and Red Hare outside base cap");
        var rewards=RoadRun("SC90-777-Q1XR0XP3XP00");
        Check(rewards.CardRewards[1]==ChargeRecruit && rewards.CardRewards[3]==FlankingRide,"Both cards offered");
        var shop=RoadRun("SC90-424-Q1XR0XP0XP2XP00E0XP20C1XR0XJ00C0XR1XJ00C0XR1X");
        Check(shop.Stock[8].Tactic==ChargeRecruit && shop.Stock[8].Price==30 && shop.Buy(8) &&
            System.Linq.Enumerable.Contains(RoadRun(shop.ReplayCode).Deck,ChargeRecruit),"Recruit shop replay");
        shop=RoadRun("SC90-456-Q1XR0XP2XP2XP10E0XP10P1XP1XE0XC3XR0XJ00C0XR0XJ01C0XR0X");
        Check(shop.Stock[10].Tactic==FlankingRide && shop.Stock[10].Price==30 && shop.Buy(10) &&
            System.Linq.Enumerable.Contains(RoadRun(shop.ReplayCode).Deck,FlankingRide),"Flank shop replay");
        var run=RoadRun("SC90-312-Q1XH2XC0XR0XP4XP3XP10E0XP00P3XP01E0XC1XR0XJ00C0XR0XP3XP30");
        g=run.Fight;
        Check(g.Grain==0 && g.Hand[1]==ChargeRecruit && g.Play(1) &&
            RoadRun(run.ReplayCode).Fight.Exhausted.Contains(ChargeRecruit),"Zero grain takeover and replay");
        run=RoadRun("SC90-165-Q1XR0XP2XP00P00C4XR0XP0XP1X");
        g=run.Fight;
        Check(g.Distance==1 && g.CavalryCount==1 && g.Hand[1]==FlankingRide && g.Play(1) &&
            RoadRun(run.ReplayCode).Fight.Distance==3,"Flank takeover and replay");
        Console.WriteLine("PASS SC90 bridge cards, pool isolation, charge attribution, costs, turns and maneuver");
    }

    static void CavalrySchoolChecks()
    {
        CavalryBridges();
        var earned=new System.Collections.Generic.HashSet<Card>();
        foreach(string line in System.IO.File.ReadAllLines("Tests/CavalrySchools.txt")) {
            var fields=line.Split(' ');
            var c=(Card)Enum.Parse(typeof(Card),fields[0]);
            int slot=(c-Whip)%6;
            Check(earned.Add(c) && Battle.IsCavalrySchool(c) && Battle.IsCavalryExclusive(c) &&
                Battle.RankOf(c)==(slot<3 ? CardRank.Xuan : slot<5 ? CardRank.Di : CardRank.Tian),"Cavalry rank "+c);
            Check(RunAction.TryRead(fields[1],out _,out _,out _,out _,out var run) && run.CavalryArts &&
                run.ReplayCode==fields[1] && run.Fight.Hand.Contains(c),"Acquire and draw "+c);
        }
        Check(earned.Count==36 && new Campaign(1,PreviousCampaign).ReplayCode=="SC53-1-Q1X","Cavalry deck");
        Check(RunAction.TryRead("SC53-1-U01Q1XR0X",out _,out _,out _,out _,out var loaded) && loaded.CavalryArts &&
            !RunAction.TryRead("SC52-1-Q1X",out _,out _) && !RunAction.TryRead("SC53-1-Q2X",out _,out _),"Cavalry revision");
        Check(RunAction.TryRead("SC53-1-R0X",out _,out _,out _,out _,out var old) && !old.CavalryArts &&
            old.ReplayCode=="SC53-1-R0X","Unmarked cavalry stays legacy");
        for(Treasure item=Treasure.RedHare;item<=Treasure.Wuzhui;item++) {
            Check(!old.AvailableTreasure(item) && loaded.AvailableTreasure(item),"Loot revision "+item);
            foreach(var set in new[]{StarterSet.Infantry,StarterSet.Shield,StarterSet.Archer}) {
                var nonRider=new Campaign(1,PreviousCampaign,0,set);
                Check(nonRider.Enter(0) && !nonRider.AvailableTreasure(item),"No cross-class drops");
                nonRider.Fight.Acquire(item);
                Check(!nonRider.Fight.Treasures.Contains(item),"No cross-class equipment");
            }
        }
        foreach(Card c in Enum.GetValues(typeof(Card))) {
            bool charge=c==Charge || c==MassCharge || c==LightCharge || c==SweepCharge || c==ThousandRide || c==Decapitate;
            Check(Battle.IsCharge(c)==charge,"Charge keyword "+c);
            if(!charge) continue;
            var b=new Battle(1,PreviousSingle);
            Play(b,Dust);
            Play(b,c);
            Check(b.ChargeCount==1 && b.Distance==0 && b.SpentDistanceThisTurn && b.MovesThisTurn==2,"Spend once "+c);
        }
        var g=new Battle(3,PreviousSingle);
        g.Center.Health=500;
        g.Center.Status.Expose(2);
        g.ChangeMorale(2);
        Play(g,Dust); Play(g,Dust); Play(g,Dust); Play(g,Whip); Play(g,Fury);
        Check(g.PreviewAttack(ThousandRide,g.Center)==201,"Full base, morale, fury, exposure");
        Play(g,ThousandRide);
        Check(g.Center.Health==299 && g.FuryStacks==0 && g.Exhausted.Contains(ThousandRide),"No fixed finisher");
        g=new Battle(2,PreviousSingle);
        Play(g,FineSteed); Play(g,RestHorse); Play(g,NightRide);
        Check(g.Guard==3 && g.Distance==2,"Rest and ride");
        Play(g,Thunder); Next(g);
        Check(g.Distance==5 && g.Hand.Count==4,"Next turn gain and draw penalty");
        g=new Battle(1,PreviousSingle);
        g.Deck.Add(LightCharge);
        Play(g,ReadyCharge);
        Check(g.CostAt(g.Hand.Count-1)==0 && g.CostAt(4)==2,"Discount only retrieved charge");
        g.Acquire(Treasure.ChampionSeal);
        g.Acquire(Treasure.Reins);
        Play(g,SevenCharges); Play(g,Comeback); Play(g,Whip);
        Play(g,LightCharge);
        Check(g.Distance==1 && g.ChargedThisTurn && !g.SpentDistanceThisTurn && g.MovesThisTurn==1 &&
            g.Hand[g.Hand.Count-1]==LightCharge && g.CostAt(g.Hand.Count-1)==0,"Seal, reins and no false spend");
        g.Hand.Clear();
        Play(g,Charge);
        Check(g.ChargeCount==2 && g.Distance==2 && g.Guard==4 && g.Grain>=2,"Second charge refund and comeback");
        Play(g,ReturnCharge);
        Check(g.Hand[g.Hand.Count-1]==Charge && g.CostAt(g.Hand.Count-1)==0,"Free charge from discard");
        Play(g,CheckReins); Play(g,SwallowSpear);
        Check(g.Distance==5,"Reins and spear");
        g=new Battle(3,PreviousSingle);
        g.Acquire(Treasure.HorseArmor); g.Acquire(Treasure.TigerTally);
        Play(g,Enlist); Play(g,Barding);
        Check(g.Riders[0].Elite && g.Riders[0].Life==5,"First rider armor");
        g.Riders[0].Life=2;
        Play(g,RegimentalRest); Play(g,Veterans); Play(g,RaidSquad);
        Check(g.Guard==1 && g.Riders[0].Life==4 && g.Riders[1].Life==2 && !g.Riders[1].Elite &&
            g.Center.Health==4,"Only recruit strikes twice at zero range");
        Play(g,IronTorrent);
        Check(g.CavalryCount==3 && g.Riders.TrueForAll(r=>r.Elite) && g.Center.Health==1,"Full formation attacks");
        Play(g,DismissRiders);
        Check(g.Lone && g.Grain>=3,"Dismissal and lone state");
        g=new Battle(3,PreviousSingle);
        g.Enemies[1].Health=g.Enemies[2].Health=0;
        g.Center.Health=100; g.Center.Guard=1;
        g.Center.Status.Expose(3); g.Status.Weaken(3); g.ChangeMorale(5);
        Play(g,Fury); Play(g,Harass); Play(g,Outflank); Play(g,WindRider);
        g.Acquire(Treasure.ShortBow);
        Play(g,Dust); Play(g,TravelLight);
        Check(g.Center.Health==92 && g.Center.Guard==0 && g.FuryStacks==1 && g.WindProgress==2,"Fixed raids after guard");
        Play(g,FeignRetreat);
        Check(g.Center.Health==90 && g.Center.Status.WeakenedRounds==1 && g.WindRewards==1,"Maneuver counts events");
        Play(g,Sling); Play(g,RideShoot);
        Check(g.Distance==0 && g.FuryStacks==0 && g.WindProgress==2,"Sling and parting shots");
        for(int i=0;i<7;i++) Play(g,Whip);
        Check(g.WindRewards==3 && g.WindProgress==0,"Three payouts maximum");
        g=new Battle(3,PreviousSingle);
        Play(g,WindRider); Play(g,Dust); Play(g,Thunder); Next(g);
        Check(g.WindProgress==1 && g.MovesThisTurn==0,"Carry partial progress");
        g.Center.Health=20;
        Play(g,LoneStand);
        Check(g.PreviewAttack(RideShoot,g.Center)==9,"Only the first arrow gets the solo bonus");
        Play(g,RideShoot);
        Check(g.Center.Health==11 && g.Distance==0,"One solo bonus for multiple hits");
        g=new Battle(1,PreviousSingle);
        Play(g,Overrun); Play(g,Breakthrough); Play(g,Dust); Play(g,Dust);
        g.Center.Guard=1; g.Enemies[1].Guard=1;
        g.Enemies[2].Status.Expose(1);
        Play(g,Charge);
        Check(!g.HasBanditFollowers && g.Boss.Health==38 && g.Distance==2,"Spill through guard, deferred distance");
        Play(g,ExploitWin);
        g=new Battle(2,PreviousSingle);
        g.Acquire(Treasure.ArmyLance);
        g.Center.Guard=5;
        Play(g,PiercingLance);
        Check(g.Center.Guard==0 && g.Center.Health==3,"Disarm before damage");
        Play(g,Trample);
        Check(g.Distance==2 && g.Hand.Count==6,"Trample and lance");
        g=new Battle(1,PreviousSingle);
        g.Acquire(Treasure.Dilu); g.Acquire(Treasure.RedHare);
        Play(g,UnityRide); Play(g,Thunder); Next(g);
        Check(g.Guard==2 && g.Distance==4 && g.Hand.Count==6,"Lone opening and first gain");
        Play(g,LoneGuard); Play(g,LoneStrike);
        Check(g.Guard==7 && !g.Center.Alive,"Solo attack and defense");
        g=new Battle(1,PreviousSingle);
        Play(g,Decapitate,g.Boss);
        Check(g.Center.Alive && g.Boss.Health==32,"Ignore protection");
        g=new Battle(1,PreviousSingle);
        Play(g,Enlist);
        g.Hand.Add(Decapitate);
        Check(g.Blocked(g.Hand.Count-1)!=null,"Squads block decapitation");
        g=new Battle(3,PreviousSingle);
        g.Acquire(Treasure.Wuzhui);
        for(int i=0;i<10 && g.Health>10;i++) Next(g);
        Check(g.Health>0 && g.Distance==3 && g.Grain==5,"Wuzhui carried to next turn");
        const string store="SC53-3-Q1XR0XP3XP30E0XP4XP21P1XE0XP4XP02P12C0XR0X";
        Check(RunAction.TryRead(store,out _,out _,out _,out _,out var shop) && shop.Shopping &&
            shop.Stock[6].Tactic==SweepCharge && shop.Stock[6].Price==60 &&
            shop.Stock[0].Equipment==Treasure.Wuzhui && shop.Stock[0].Price==80,"Cavalry shop stock");
        CheckShop(shop);
        Check(RunAction.TryRead("SC53-7-Q1XR2XP3XP30",out _,out _,out _,out _,out var rewards) &&
            rewards.CardRewards[0]==Outflank && rewards.CardRewards[2]==Whip &&
            rewards.CardRewards[3]==ReturnCharge,"Normal reward pool");
        Console.WriteLine("PASS cavalry school mechanics, 36 earned-card replays and eight treasures");
    }

    static void CavalryTags()
    {
        var basic=Battle.StarterDeck();
        Card[] advanced={ Wind, Dust, Counter, Tiger, Elite, MassCharge, Thunder, LeadCharge, LongRaid,
            CavalryCover, GrainRaid, Courier, ReformRanks, Plunder, Regroup, ReinIn, TravelLight, SpurOn,
            MountedGuard, Forage, Recruit, ChargeRecruit, FlankingRide };
        int count=0;
        foreach(Card card in Enum.GetValues(typeof(Card))) {
            bool tagged=Battle.IsCavalryExclusive(card);
            Check(tagged==(basic.Contains(card) || Array.IndexOf(advanced,card)>=0 || (card>=Whip && card<=Decapitate)),"Cavalry tag: "+card);
            if(tagged) count++;
        }
        Check(count==64,"Five basic and fifty-nine advanced cavalry cards");
    }

    static Campaign EnterYian(int choice)
    {
        var run=FollowLeftPath(90,16,"SC47");
        Check(run.Yian && run.HistoryTitle=="桓齮分兵" && run.Merit==280 && run.AwaitingDecision,"Yian proposal");
        string before=run.ReplayCode;
        Check(!run.Decide(0) && !run.Decide(4) && !run.Continue() && before==run.ReplayCode,"Invalid order");
        Check(run.Decide(choice) && !run.Decide(choice) && run.Continue() && run.Enter(0),"Commit one order");
        Check(run.Merit==(choice==1?280:choice==2?80:380) && run.Fight.LiMu && run.Fight.Boss.Name=="李牧","Route cost and general");
        return run;
    }

    static void Yian()
    {
        var sets=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<1000;i++) {
            var chapters=new Campaign(i,"SC47").Chapters;
            sets.Add(string.Join(",",chapters));
            Check(chapters.Count==3 && chapters[0]<chapters[1] && chapters[1]<chapters[2],"Ordered selection");
        }
        Check(sets.SetEquals(new[]{"Changping,Xiangfan,NorthernExpedition","Changping,Jieting,NorthernExpedition",
            "Yian,Xiangfan,NorthernExpedition","Yian,Jieting,NorthernExpedition"}),"All and only era-compatible draws");
        foreach(int choice in new[]{1,2,3}) {
            foreach(bool protect in new[]{false,true}) {
                var run=EnterYian(choice);
                var b=run.Fight;
                Check(b.HuanLife==(choice==1?0:choice==2?6:4) && b.Riders.Count==(choice==2?2:0),"Branch deployment");
                Check(Copies(b,Rescue)==1 && b.Deck.Contains(Rescue),"One shuffled rescue, outside the opening hand");
                Check(b.DefendingCamp==(choice==1) && b.Status.ExposedRounds==(choice==3?2:0),"Order effects");
                for(int n=0;n<12 && b.State==Phase.Command;n++) {
                    if(protect && b.AmbushNow && b.Hand.Contains(Rescue))
                        Check(b.Play(b.Hand.IndexOf(Rescue)) && b.Rescuing,"Cover the commander");
                    if(protect && choice==2) {
                        // Seed 90 draws Rescue too soon. Break one wing before the third round.
                        while(b.Play(b.Hand.IndexOf(Strike),b.Enemies[1])) {}
                        b.Play(b.Hand.IndexOf(Retreat));
                        if(b.Distance>1) b.Play(b.Hand.IndexOf(Charge),b.Enemies[1]);
                    }
                    while(b.Play(b.Hand.IndexOf(Guard))) {}
                    while(b.Play(b.Hand.IndexOf(Cavalry))) {}
                    b.EndRound();
                    if(choice==1 && b.Round==6) Check(b.HuanLife==6 && b.AmbushNext,"Relief warning");
                }
                Check(b.AllyPresent==protect && RunAction.TryRead(run.ReplayCode,out _,out _),"Survival replay on every branch");
                if(protect || choice==1) Check(b.State==Phase.Held && (choice==1?b.Round==8:!b.Boss.Alive),"Legal win");
                Check(run.Owns(Treasure.RavenWhistle)==protect && !System.Linq.Enumerable.Contains(run.Deck,Rescue),"Optional reward, no temporary card");
                if(protect) {
                    CheckDrops(run);
                    Check(run.Continue() && run.Owns(Treasure.RavenWhistle) && RunAction.TryRead(run.ReplayCode,out _,out _),"Carry whistle");
                }
            }
        }
        var game=EnterYian(2).Fight;
        Check(game.OpeningTargets[0]==Slot.Center && game.OpeningTargets[1]==Slot.Right &&
            game.Enemies[1].Health==8 && game.Enemies[2].Health==7,"Automatic attacks respect the locked file");
        var survivor=game.Riders[1];
        Play(game,Cavalry);
        Check(game.Riders.Count==2 && game.Riders[0]==survivor && game.RiderFile(1)==2 && game.HuanLife==6,"Keep left file locked");
        Play(game,Tiger);
        Play(game,Cavalry);
        Check(game.Riders.Count==2 && game.Riders[0].Elite && !game.Riders[1].Elite && game.HuanLife==6,"Replace cavalry only");
        Play(game,Thunder);
        game.EndRound();
        Check(game.Round==1 && game.Boss.Health==40 && game.HuanLife==6,"No double attack on extra turn");
        game=EnterYian(1).Fight;
        for(int i=0;i<4;i++) { game.ChangeFormationBonus(30); Play(game,Guard); game.EndRound(); }
        for(int i=0;i<3;i++) Play(game,Cavalry);
        survivor=game.Riders[1];
        Play(game,Guard);
        game.EndRound();
        Check(game.AllyPresent && game.Riders.Count==2 && game.Riders[0]==survivor,"Relief at full capacity");
        game.EndRound();
        game.EndRound();
        Check(!game.AllyPresent && game.RiderCapacity==3,"Ally death releases slot");
        game=EnterYian(3).Fight;
        game.EndRound();
        Play(game,Doubt,game.Enemies[1]);
        game.EndRound();
        Check(game.HuanLife==1 && game.HuanDamage==12,"Doubt saves Huan and enables low-life attack");
        game=EnterYian(2).Fight;
        game.EndRound();
        game.EndRound();
        Play(game,Weaken,game.Enemies[1]);
        Check(game.Enemies[1].Damage==1 && game.Enemies[2].Damage==3,"Flank intent includes weakness");
        game.EndRound();
        Check(game.HuanLife==2 && game.HuanDamage==12,"Weaken a single wing to save Huan");
        Check(Battle.CardInfo(Rescue,Campaign.Version).Name=="舍身相护","Rescue display name");
        var rescue=EnterYian(2).Fight;
        rescue.EndRound();
        rescue.EndRound();
        Check(rescue.AmbushNow && rescue.Enemies[1].TargetsHuan && rescue.Enemies[2].TargetsHuan,
            "Both wings target Huan by default");
        int normalIncoming=rescue.Incoming, allyLife=rescue.HuanLife;
        Play(rescue,Rescue);
        Check(rescue.Rescuing && !rescue.Enemies[1].TargetsHuan && !rescue.Enemies[2].TargetsHuan &&
            rescue.Incoming==normalIncoming+rescue.Enemies[1].Damage+rescue.Enemies[2].Damage,
            "Rescue explicitly redirects this ambush to the player");
        rescue.EndRound();
        Check(!rescue.Rescuing && rescue.HuanLife==allyLife,"Rescue expires after the enemy round");
        var quick=EnterYian(1);
        quick.Fight.Boss.Health=1;
        Play(quick.Fight,Flood);
        Check(quick.Reward==50 && quick.Owns(Treasure.RavenWhistle) && quick.Fight.State==Phase.Held,
            "Ending the siege before relief protects the commander and awards merit");
        var g=new Battle(6,PreviousCampaign);
        g.Acquire(Treasure.RavenWhistle);
        for(int n=0;n<10 && !g.WhistleUsed;n++) g.EndRound();
        Check(g.WhistleUsed && g.Boss.Health==30 && g.BossProtected && g.Boss.Status.ExposedRounds==1 &&
            g.Riders.Count==0,"Whistle bypasses center, leaves one useful round of exposure");
        g.EndRound();
        Check(g.Boss.Health==30 && g.Boss.Status.ExposedRounds==0,"Whistle once per battle");
        g=new Battle(6,PreviousCampaign);
        g.Acquire(Treasure.RavenWhistle);
        g.Boss.Health=10;
        for(int n=0;n<10 && g.State==Phase.Command;n++) g.EndRound();
        Check(g.WhistleUsed && !g.Boss.Alive && g.State==Phase.Held && !g.BetweenAttacks,
            "A lethal raid ends the enemy phase at contact");
        Console.WriteLine("PASS Yian, survivor reward, locked ally, whistle, era draws");
    }

    static Campaign EnterMobei(int order)
    {
        var run=FollowLeftPath(12972,16,"SC48");
        int merit=run.Merit;
        Check(run.Mobei && run.AwaitingDecision && run.HistoryTitle=="骠骑问策","Mobei proposal");
        Check(!run.Decide(0) && !run.Decide(4) && !run.Continue(),"Reject invalid order");
        Check(run.Decide(order) && !run.Decide(order) && run.Continue() && run.Enter(0),"Commit one Mobei order");
        var g=run.Fight;
        Check(run.Merit==merit+(order==1?100:0) && g.Mobei && g.Boss.Name=="左贤王" && g.Boss.Health==80 &&
            g.Center.Health==15 && g.Enemies[1].Health==10 && g.Enemies[2].Health==10,"Mobei ranks and pay");
        return run;
    }

    static void Mobei()
    {
        var sets=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<1000;i++) {
            var chapters=new Campaign(i,"SC48").Chapters;
            sets.Add(string.Join(",",chapters));
            Check(chapters.Count==3 && chapters[0]<chapters[1] && chapters[1]<chapters[2] &&
                !(chapters[0]==Campaign.Chapter.Changping && chapters[1]==Campaign.Chapter.Yian) &&
                !(Array.IndexOf(new[]{chapters[0],chapters[1]},Campaign.Chapter.Xiangfan)>=0 &&
                chapters[2]==Campaign.Chapter.Jieting),"SC48 era selection");
        }
        Check(sets.Count==12,"Exactly twelve triples");
        string current=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryMobeiCurrent.txt").Trim();
        Check(RunAction.TryRead(current+"H1XC0XR0X",out _,out _,out _,out _,out var fresh) &&
            fresh.Mobei && !fresh.Fight.Enemies[1].Harassing,"Current Mobei trial");
        int distance=fresh.Fight.Distance;
        fresh.Fight.EndRound();
        Check(fresh.Fight.Distance==distance+(fresh.Owns(Treasure.Saddle)?1:0),"Skirmishers cannot drain distance");
        var g=EnterMobei(1).Fight;
        Check(g.Enemies[1].Harassing,"SC48 retains the original replay rules");
        Check(g.Distance==4 && g.GuardLocked && g.HuoDistance==3 && !g.HuanActs && !g.AmbushNow,"Vanguard with saddle");
        Play(g,Guard);
        Check(g.Guard==0,"Vanguard guard lock");
        Play(g,Thunder);
        g.EndRound();
        Check(g.IsExtraTurn && g.Round==1 && g.Flight==0 && g.HuoDistance==3 && g.Boss.Health==80,"Extra turn does not advance Huo");
        g.EndRound();
        Check(g.Boss.Health==62 && g.Center.Health==15 && g.HuoImpact==18 && g.Flight==2 && g.GuardLocked,"Pierce the guard");
        Play(g,MassCharge);
        Check(g.Flight==0,"Mass charge intercepts");
        g.EndRound();
        Check(!g.GuardLocked && g.GuardValue>0 && g.Flight==2,"Unlock guard");
        Play(g,Charge);
        Check(g.Flight==0,"Charge intercepts");
        g=EnterMobei(3).Fight;
        Check(!g.HuoPresent && g.RiderCapacity==3 && g.Grain==6,"Extra ration and opening cart");
        g.EndRound();
        Check(!g.HuoPresent && g.Grain==4 && g.Boss.Health==80,"Escort still marching");
        g.EndRound();
        Check(g.HuoPresent && g.HuoDistance==3 && g.RiderCapacity==2 && g.Boss.Health==80,"Round three rendezvous");
        for(int i=0;i<3;i++) Play(g,Cavalry);
        Check(g.Riders.Count==2 && g.RiderFile(1)==(int)Slot.Right && g.HuoPresent,"Huo holds left");
        g.EndRound();
        Check(g.Boss.Health==62 && g.HuoImpact==18,"Delayed first strike");

        var win=EnterMobei(2);
        PlayFight(win.Fight,true);
        Check(win.Fight.SealedSummit && win.Fight.Round==6 && win.Owns(Treasure.ChampionSeal) &&
            win.CardRewards.Count==4 && win.DroppedTreasures.Count==1,"Early victory");
        CheckDrops(win);
        Check(win.Continue(1) && win.Act==2 && RunAction.TryRead(win.ReplayCode,out _,out _),"Replay seal and advance");
        var late=EnterMobei(1);
        PlayFight(late.Fight,true);
        Check(late.Fight.Round==7 && late.Fight.State==Phase.Held && late.Fight.RiderCapacity==3 &&
            late.CardRewards.Count==4 && !late.Owns(Treasure.ChampionSeal) && late.Continue() &&
            RunAction.TryRead(late.ReplayCode,out _,out _),"Victory after departure");
        var escaped=EnterMobei(3);
        g=escaped.Fight;
        for(int i=1;i<=8;i++) {
            while(g.Play(g.Hand.IndexOf(Guard))) {}
            g.EndRound();
            Check(g.Flight==2*i,"Escape clock");
        }
        Check(g.State==Phase.Escaped && g.Boss.Escaped && g.Boss.Health==44 && escaped.CardRewards.Count==0 &&
            escaped.DroppedTreasures.Count==0 && !escaped.Continue(1) && escaped.Continue() && escaped.Act==2 &&
            RunAction.TryRead(escaped.ReplayCode,out _,out _),"Escape on round eight and advance without loot");
        foreach(var charge in new[]{Charge,MassCharge}) {
            g=new Battle(45,PreviousSingle);
            g.Acquire(Treasure.ChampionSeal);
            Play(g,Retreat);
            int count=g.Hand.Count;
            Play(g,charge);
            Check(g.ChampionUsed && g.Hand.Count==count+1 && g.Distance==1 && g.ChargedThisTurn &&
                !g.SpentDistanceThisTurn,"Champion seal preserves distance and draws");
            Play(g,Charge);
            Check(g.Distance==0 && g.SpentDistanceThisTurn,"Second charge spends distance");
        }
        Console.WriteLine("PASS Mobei, three orders, combat timing, three outcomes, seal and replay");
    }

    static Campaign TumuStart(int order)
    {
        string code=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryTumu.txt").Trim();
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var run) && run.Tumu && run.AwaitingDecision,"Tumu council");
        Check(!run.Decide(0) && !run.Decide(4) && run.Decide(order) && run.Continue() && run.Enter(0),"Tumu order");
        return run;
    }

    static void BitiguanChecks()
    {
        string code=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryBitiguan.txt").Trim();
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var council) && council.Bitiguan &&
            council.AwaitingDecision && !council.Decide(4) && !council.Continue(),"Bitiguan council");
        Check(council.RulesVersion=="SC52","Original Bitiguan trial");
        string oldCode=code.Replace("SC52-","SC51-");
        Check(RunAction.TryRead(oldCode+"H2XC0XR0XP1XP2XP00E0XP0XP0XP20E0XP3XP3XE0XP0XP13P0XE0XP3XP0XP03E0X",out _,out _,out _,out _,out var legacy) &&
            legacy.Complete && legacy.Fight.LiSaved,"SC51 rescue replay");
        var wins=new[]{
            "H1XC0XR0XP1XP2XP00E0XP0XP0XP23E0XP3XP3XE0XP0XP13P0XE0XP3XP0XP03",
            "H2XC0XR0XP1XP2XP00E0XP0XP0XP20E0XP3XP3XE0XP0XP13P0XP03E0XP3XP0XP03E0XP3XP03P1XE0X",
            "H3XC0XR0XP1XP2XP00E0XP0XP0XP20E0XP3XP3XE0XP0XP13P0XP03"
        };
        for(int i=0;i<3;i++) {
            string order=code+wins[i].Substring(0,9);
            Check(RunAction.TryRead(code+wins[i],out _,out _,out _,out _,out var victory) && victory.Complete &&
                victory.Fight.LiSaved && victory.CardRewards.Count==0,"Rescue and win on each route");
            Check(RunAction.TryRead(order,out _,out _,out _,out _,out var run),"Reach Bitiguan");
            var g=run.Fight;
            Check(g.Distance==0 && g.Guard==(i==1?3:0) && g.Center.Health==new[]{4,12,15}[i] &&
                g.Boss.Health==24 && g.BossProtected && g.Enemies[1].Attacking && !g.Enemies[2].Attacking &&
                g.Enemies[1].Forecast==0 && g.Enemies[2].Forecast==5,"Opening volley independent of orders");
            if(i==0) Check(g.Play(g.Hand.IndexOf(Retreat)),"Build charge");
            string before=g.ReplayCode;
            int hp=g.Health, predicted=g.BitiLoss(Charge,g.Center);
            Check(g.ReplayCode==before && g.Play(g.Hand.IndexOf(Charge),g.Center),"Preview has no side effects");
            Check(g.Distance==0 && g.Enemies[1].Attacking && !g.Enemies[2].Attacking,"Charge cannot switch volleys");
            g.EndRound();
            Check(hp-g.Health==predicted && g.Boss.Power==4,"Damage preview");
            if(i==0) Check(g.LiSaved && g.Distance==0 && g.Grain==5 && g.TurnGrain==5,"Shared ridge supplies");
            Check(RunAction.TryRead(order+"E0XE0X",out _,out _,out _,out _,out var idle),"Reach third round");
            g=idle.Fight;
            Check(g.Round==3 && !g.LiFallen && g.Boss.Health==(i==2?16:24)-(g.WhistleUsed?10:0) && g.Center.Health==new[]{4,12,7}[i],"Cannon at round three");
            g.Hand.Add(Thunder);
            Check(g.Play(g.Hand.IndexOf(Thunder)),"Extra turn");
            g.EndRound();
            Check(g.IsExtraTurn && g.Round==3 && !g.LiFallen && g.Enemies[2].Power==0 && g.Guard==0 && g.Center.Health==new[]{4,12,7}[i],"Extra turn neither fires nor expires rescue");
            g.EndRound();
            Check(g.LiFallen && !g.LiSaved,"Deadline after third regular round");
        }
        Check(RunAction.TryRead(code+"H1XC0XR0X",out _,out _,out _,out _,out var fast),"Cavalry preview");
        var f=fast.Fight;
        f.Hand.Add(Dust);
        Check(f.Play(f.Hand.IndexOf(Dust)) && f.Distance==3 && f.Enemies[1].Power==4 &&
            f.Enemies[2].Power==0,"Changing distance does not change fire");
        f.EndRound();
        Check(f.Round==2 && f.Distance==3 && f.Enemies[1].Power==0 && f.Enemies[2].Power==5 &&
            f.Enemies[1].Forecast==4 && f.Enemies[2].Forecast==0,"Even round at distance three");
        f.Hand.Add(Charge);
        f.Acquire(Treasure.ChampionSeal);
        var right=f.Enemies[(int)Slot.Right];
        Check(f.Play(f.Hand.IndexOf(Charge),right) && f.Distance==3 &&
            !right.Alive && !f.Enemies[(int)Slot.Left].Attacking,"Defeated wing receives no substitute fire");
        Check(RunAction.TryRead(code+"H1XC0XR0X",out _,out _,out _,out _,out var bypass),"Flanking preview");
        f=bypass.Fight;
        f.Bag.Clear();
        f.Boss.Health=1;
        Check(f.AddKit(Kit.Feint) && f.UseKit(0) && f.Play(f.Hand.IndexOf(Strike),f.Boss) &&
            f.Center.Alive && f.LiSaved && bypass.Complete,"Immediate victory before deadline saves Li");
        Check(RunAction.TryRead(code+"H2XC0XR0XE0XE0XE0X",out _,out _,out _,out _,out var late),"Missed rescue");
        f=late.Fight;
        f.Center.Health=1;
        f.Hand.Add(Strike);
        Check(f.Play(f.Hand.IndexOf(Strike),f.Center) && !f.LiSaved && f.LiFallen && f.RidgePending,"Taking road late cannot resurrect Li");
        Console.WriteLine("PASS Bitiguan routes, cannon, rescue, extra turn, preview and replays");
    }

    static void AllyFormationChecks()
    {
        var g=TumuStart(3).Fight;
        Check(g.LeftAlly==BattleAlly.Emperor && g.RightAlly==BattleAlly.None && g.RiderCapacity==2,
            "One ally reserves the left wing");
        g.Riders.Add(new Rider { Life=g.Scale });
        g.Riders.Add(new Rider { Life=g.Scale });
        var newer=g.Riders[1];
        int hp=g.EmperorLife, veteran=g.ZhangLife;
        Check(g.TryDeployAlly(BattleAlly.ZhangFu) && g.AllyCount==2 && g.RiderCapacity==1 &&
            g.Riders.Count==1 && g.Riders[0]==newer && g.RiderFile(0)==(int)Slot.Center,"Reinforcement preserves newest squad");
        Check(!g.TryDeployAlly(BattleAlly.Huo) && !g.TryDeployAlly(BattleAlly.Emperor) &&
            !g.TryDeployAlly(BattleAlly.None),"Reject third, duplicate and empty allies");
        Play(g,Cavalry);
        Check(g.Riders.Count==1 && g.Riders[0]!=newer && g.RiderFile(0)==(int)Slot.Center &&
            g.LeftAlly==BattleAlly.Emperor && g.RightAlly==BattleAlly.ZhangFu &&
            g.EmperorLife==hp && g.ZhangLife==veteran,"Summon replaces only the center squad");
        Play(g,ShieldReinforcements);
        Check(g.Riders.Count==1 && g.Riders[0].Shield && g.AllyCount==2,"Multi-summon cannot overwrite either ally");
        var shield=g.Riders[0];
        g.WithdrawAlly(BattleAlly.Emperor);
        Check(g.LeftAlly==BattleAlly.ZhangFu && g.RiderCapacity==2 && g.Riders[0]==shield &&
            g.RiderFile(1)==(int)Slot.Right,"Remaining ally holds left and releases right");
        g.WithdrawAlly(BattleAlly.ZhangFu);
        Check(g.RiderCapacity==3 && g.RiderFile(1)==(int)Slot.Left && g.RiderFile(2)==(int)Slot.Right,
            "Release both wings");
        Console.WriteLine("PASS locked wings, dual deployment, replacement and release");
    }

    static void TumuChecks()
    {
        Check(TumuLoot.Merge(2,4)==4 && TumuLoot.Merge(6,3)==7 && TumuLoot.Merge(1,6)==7 &&
            TumuLoot.Merge(15,0)==15,"Best rescue level, no combined feat across separate runs");
        Check(!RunAction.TryRead("SC49-53-U09",out _,out _) && !RunAction.TryRead("SC48-1-U01",out _,out _) &&
              !RunAction.TryRead("SC49-1-U03U03",out _,out _) && !RunAction.TryRead("SC49-1-A1X",out _,out _),"Invalid unlock and rescue codes");
        var wins=new[]{
            "H1XC0XR0XP3XP01P1XE0XP1XP01P2XE0XP4XP10P2XE0XP1XP03P0XE0XP13P13P0XE0XP4XP2XP0XE0XP1XP03",
            "H2XC0XR0XP3XA1XP00E0XP1XA2XP00E0XP1XA0XP13E0XP3XP33P0XE0XP4XP03P13E0XP0XP1XP1XE0XP03P13P23E0XP13",
            "H3XC0XR0XP3XA1XP00E0XP1XA2XP00E0XP1XA0XP13E0XP3XP23"
        };
        string code=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryTumu.txt").Trim();
        for(int i=1;i<=3;i++) {
            Check(RunAction.TryRead(code+wins[i-1],out _,out _,out _,out _,out var victory) && victory.Complete &&
                victory.TumuRewards==(i==1?1:i==2?6:15) && victory.DroppedTreasures.Count==0 &&
                victory.Honors==(TumuHonor)(i==1?1:i==2?22:63),"Successful rescue and honors in a legal replay");
            var run=TumuStart(i);
            var g=run.Fight;
            Check(g.Tumu && g.EmperorPresent==(i!=2) && g.ZhangPresent==(i==2) && g.RiderCapacity==2,"Ally");
            Check(!g.Aid(3) && !g.Aid(-1) && !g.Aid(1),"Need valid target and distance");
            PlayFight(g,true);
            Console.WriteLine($"Order {i} {g.State} emperor {g.EmperorLife} veteran {g.ZhangLife} rescued {g.SavedCount} round {g.Round}, HP {g.Health}, boss {g.Boss.Health}, rewards {run.TumuRewards}");
            Check(RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var replay) &&
                replay.TumuRewards==run.TumuRewards && replay.Honors==run.Honors && replay.Fight.Health==g.Health,"Rescue replay");
            Check(run.DroppedTreasures.Count==0 && !run.Owns(Treasure.ImperialToken) && !run.Owns(Treasure.Parasol) &&
                !run.Owns(Treasure.Artillery),"Never equip final rewards");
            if(g.State==Phase.Overrun) Check(run.Honors==0 && run.TumuRewards==0,"No unlock on defeat");
        }
        AllyFormationChecks();
        var army=TumuStart(2).Fight;
        army.ChangeFormationBonus(50);
        for(int i=0;i<15 && army.State==Phase.Command;i++) { Play(army,Guard); army.EndRound(); }
        Check(army.ZhangLife==0 && !army.AllyPresent && army.RiderCapacity==3,"Veteran can fall protecting camps");
        var failed=TumuStart(1);
        for(int i=0;i<4;i++) failed.Fight.EndRound();
        Check(failed.Fight.EmperorLife==0 && !failed.Fight.AllyPresent,"Both flanks capture");
        failed.Fight.Boss.Health=1;
        Play(failed.Fight,Flood);
        Check(failed.Complete && failed.TumuRewards==0 && failed.Honors==TumuHonor.None,"Victory after capture");
        var both=TumuStart(3);
        var b=both.Fight;
        Play(b,Retreat);
        Check(b.Aid(1) && !b.Aid(0) && !RunAction.TryRead(b.ReplayCode+"A0X",out _,out _),"One order per round");
        Play(b,Thunder);
        b.EndRound();
        Check(!b.Aid(2) && b.Round==1,"No repeated aid on an extra turn");
        b.EndRound();
        Check(b.Aid(2),"Horse camp provides distance");
        b.EndRound();
        Check(b.Aid(0),"Third camp");
        b.Center.Health=1;
        Play(b,Strike,b.Center);
        Check(b.ZhangPresent && !b.EmperorPresent && b.Boss.Morale>=10,"Breakout");
        b.Boss.Health=1;
        Play(b,Strike,b.Boss);
        Check(both.TumuRewards==15 && both.Honors==(TumuHonor)63 && both.DroppedTreasures.Count==0,"Perfect final victory");
        // Simulate a later era occupying the final slot using a non-final story map.
        var future=FollowLeftPath(12972,16,"SC48");
        ((System.Collections.Generic.List<Campaign.Chapter>)future.Chapters)[0]=Campaign.Chapter.Tumu;
        Check(future.Decide(3) && future.Continue() && future.Enter(0),"Future era setup");
        var f=future.Fight;
        Play(f,Retreat);
        Check(f.Aid(1),"Future first rescue");
        f.EndRound();
        Check(f.Aid(2),"Future second rescue");
        f.EndRound();
        Check(f.Aid(0),"Future third rescue");
        f.Center.Health=f.Boss.Health=1;
        Play(f,Flood);
        future.VictoryRewards();
        Check(future.DroppedTreasures.Count==3 && future.TumuRewards==15 && future.Continue() && future.Act==2,"Grant once with a following chapter");
        foreach(var item in TumuLoot.Items) Check(future.Owns(item) && TumuLoot.Rank(item)==CardRank.Di,"Carry equipped earth treasure");
        var fight=new Battle(0,PreviousCampaign,new RunRandom(1),new System.Text.StringBuilder(),Room.Boss,2,future);
        Check(fight.Grain>=5 && fight.Hand.Count>=7 && fight.Riders.Count==1 && fight.Riders[0].Life==4 && fight.Guard>=2,"Opening equipment");
        int initial=fight.Grain;
        Play(fight,Strike,fight.Center);
        Check(fight.Grain==initial && !fight.TokenFree,"First card free once");
        Play(fight,Cavalry);
        Check(fight.Riders[1].Life==4,"Full parasol supports reinforcements");
        fight.EndRound();
        int hp=fight.Boss.Health;
        fight.EndRound();
        Check(fight.Round==3 && fight.Boss.Health<=hp-12 && fight.Boss.Status.WeakenedRounds==1,"Artillery volley");
        var seen=new System.Collections.Generic.HashSet<Treasure>();
        for(int seed=0;seed<1500 && seen.Count<3;seed++) {
            var shop=new Campaign(seed,PreviousCampaign,15);
            if(shop.Council || shop.Map.At(2,0)!=Room.Quartermaster || !shop.Enter(0)) continue;
            PlayFight(shop.Fight,true);
            if(!shop.Continue() || !shop.Enter(0)) continue;
            foreach(var offer in shop.Stock) if(offer.Equipment.HasValue && TumuLoot.IsReward(offer.Equipment.Value)) {
                Check(offer.Price==120,"Earth price");
                seen.Add(offer.Equipment.Value);
            }
            Check(RunAction.TryRead(shop.ReplayCode,out _,out _,out _,out var snapshot,out var replay) && snapshot==15,"Snapshot");
            for(int i=0;i<shop.Stock.Count;i++) Check(shop.Stock[i].Equipment==replay.Stock[i].Equipment,"Same shop across profiles");
        }
        Check(seen.Count==3,"All three in shop");
        seen.Clear();
        for(int seed=0;seed<2500 && seen.Count<3;seed++) {
            var shop=new Campaign(seed,PreviousCampaign,15);
            if(shop.Council) continue;
            for(int step=0;step<14;step++) {
                int column=0;
                while(column<4 && !shop.CanEnter(column)) column++;
                if(!shop.Enter(column)) break;
                if(shop.Shopping && shop.Merit>=120) {
                    for(int slot=0;slot<shop.Stock.Count;slot++) {
                        var item=shop.Stock[slot].Equipment;
                        if(!item.HasValue || !TumuLoot.IsReward(item.Value) || seen.Contains(item.Value)) continue;
                        int merit=shop.Merit;
                        Check(shop.Buy(slot) && !shop.Buy(slot) && shop.Merit==merit-120 && shop.Owns(item.Value) &&
                            RunAction.TryRead(shop.ReplayCode,out _,out _,out _,out _,out var bought) && bought.Owns(item.Value),
                            "Pay once and reproduce the purchase");
                        seen.Add(item.Value);
                        break;
                    }
                }
                if(shop.AwaitingCamp) shop.Rest();
                if(shop.AwaitingDecision) shop.Decide(1);
                if(shop.Fight!=null) {
                    PlayFight(shop.Fight,true);
                    foreach(var item in shop.DroppedTreasures) Check(!TumuLoot.IsReward(item),"Never randomly dropped");
                }
                if(!shop.Continue()) break;
            }
        }
        Check(seen.Count==3,"Purchased all three");
        foreach(string file in new[]{"StoryYian","StoryMobei"}) Check(RunAction.TryRead(System.IO.File.ReadAllText(
            "Assets/Resources/Jieting/"+file+".txt").Trim(),out _,out _,out _,out int shopBits) && shopBits==0,"Legacy stock");
        Console.WriteLine("PASS Tumu rewards, replay, camp orders, honor and shop");
    }

    static Campaign PassStart(int order)
    {
        string code=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryTongguan.txt").Trim();
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var run) && run.Tongguan && run.AwaitingDecision,"Tongguan checkpoint");
        Check(!run.Decide(3) && run.Decide(order) && run.Continue() && run.Enter(0),"Pass order");
        return run;
    }

    static void RandomDrums()
    {
        foreach(string version in new[]{"SC50","SC52",PreviousCampaign,PreviousSingle,Campaign.Version,Battle.Version,"SC49","SC45S"}) {
            bool old=version=="SC49" || version=="SC45S";
            foreach(var card in new[]{FirstDrum,SecondDrum}) {
                var follow=card==FirstDrum?SecondDrum:ThirdDrum;
                var positions=new System.Collections.Generic.HashSet<int>();
                for(int seed=0;seed<128;seed++) {
                    var a=new Battle(seed,version);
                    var b=new Battle(seed,version);
                    var original=a.Deck.ToArray();
                    int n=original.Length;
                    Play(a,card);
                    Play(b,card);
                    int pos=a.Deck.IndexOf(follow);
                    Check(pos>=0 && pos<=n && a.Deck.Count==n+1 && b.Deck.IndexOf(follow)==pos &&
                        a.Exhausted.Contains(card) && (!old || pos==n),"Deterministic drum placement "+version);
                    for(int i=0;i<n;i++)
                        Check(a.Deck[i<pos?i:i+1]==original[i],"Drums preserve existing draw order "+version);
                    positions.Add(pos);
                }
                Check(positions.Count==(old?1:9),"Both follow-ups cover every slot including bottom and top "+version);
            }
        }
        const string drumHand="SC51-4-R0XP1XP00P0XE0XP0XP00E0XP0XP02P0XE0XP0XP12C3XR0XE0XE0X";
        Check(RunAction.TryRead(drumHand,out _,out _,out _,out _,out var run) && run.Fight.Hand[0]==FirstDrum,
            "SC51 reward hand with First Drum");
        Check(RunAction.TryRead(drumHand+"P0XE0X",out _,out _,out _,out _,out run) && run.Fight.Hand[4]==SecondDrum,
            "Second Drum drawn fifth");
        Check(RunAction.TryRead(drumHand+"P0XE0XP4XE0X",out _,out _,out _,out _,out run) && run.Fight.Hand[2]==ThirdDrum,
            "Third Drum drawn third");
        Console.WriteLine("PASS drum insertion in all nine slots, SC51 reward replay, old versions still top-deck");
    }

    static void TongguanChecks()
    {
        var run=PassStart(1);
        var g=run.Fight;
        string prior=run.ReplayCode;
        Check(g.GuardingPass && g.Trenches==3 && g.RiderCapacity==0 && !g.Play(g.Hand.IndexOf(Cavalry)) &&
            run.ReplayCode==prior && !g.BonusActive(Recruit),"Protected formation");
        Play(g,Recruit);
        Check(g.Riders.Count==0 && g.Trenches==3,"Recruit cannot replace a trench");
        Check(g.StopsAtTrench(g.Center) && !g.StopsAtTrench(g.Center,3) &&
            g.StopsAtTrench(g.Enemies[(int)Slot.Right],3) && g.Trenches==3,"Guard preview preserves trenches");
        g.Enemies[(int)Slot.Left].Health=0;
        g.Enemies[(int)Slot.Right].Health=0;
        g.Acquire(Treasure.HeartMirror);
        int hp=g.Health;
        g.EndRound();
        Check(g.Health==hp && g.MirrorReady && g.RiderCapacity==1 && g.RiderFile(0)==(int)Slot.Left,"Trench before mirror");
        Play(g,Cavalry);
        var first=g.Riders[0];
        Play(g,Cavalry);
        Check(g.Trenches==2 && g.Riders.Count==1 && first!=g.Riders[0],"Replace a squad only");
        Play(g,Guard);
        g.EndRound();
        Check(g.Health==hp && g.Trenches==1 && g.Riders.Count==1,"Guard before trench, then squad");
        string hold=prior+"P3XP31E0XP2XP11P22E0XP12P1XP1XE0XP0XP0XP02E0XP00P30P0XE0XP4XP0XP0XE0X";
        Check(RunAction.TryRead(hold,out _,out _,out _,out _,out run) && run.Fight.State==Phase.Held &&
            run.Fight.Round==6 && run.Fight.Health==1 && run.Fight.Boss.Alive && run.CardRewards.Count==4,
            "Hold six rounds and replay");
        run=PassStart(1);
        g=run.Fight;
        g.Center.Health=0; g.Boss.Health=1;
        Play(g,Strike);
        Check(run.Reward==50 && !run.Owns(Treasure.GeshuSaber),"Guarding kill");
        run=PassStart(2);
        g=run.Fight;
        Check(g.Sortie && g.RiderCapacity==3 && g.Distance==3 && g.Hand[0]==BridgeThree && g.Hand.Count==6,"Bridge hand");
        g.DiscardAt(0);
        Check(g.Discard.Contains(BridgeThree) && !g.Deck.Contains(BridgeTwo),"Discard does not build");
        Play(g,Charge,g.Center);
        Check(!g.Pursuit && g.Incoming==0 && g.TriggersPursuit(Charge,g.Boss),"Bait gives access");
        Play(g,Charge,g.Boss);
        Check(g.Pursuit && g.Incoming==9,"Pursuit");
        g.EndRound();
        Check(g.Incoming==4 && !g.TriggersPursuit(Charge,g.Boss),"No second ambush");
        run=PassStart(2);
        g=run.Fight;
        g.Acquire(Treasure.ImperialToken);
        g.Deck.Clear();
        foreach(var card in new[]{BridgeThree,BridgeTwo,BridgeOne}) {
            Check(g.Play(g.Hand.IndexOf(card)) && g.Deck.Count==1 && g.Deck[0]==card+1 && g.Exhausted.Contains(card),"Empty pile bridge");
            g.Draw(1);
        }
        Check(g.Grain==0 && g.Play(g.Hand.IndexOf(Recall)) && g.Withdrew && g.Round==1 && g.Health==hp,"Immediate retreat without enemy turn");
        foreach(var card in new[]{BridgeThree,BridgeTwo,BridgeOne,Recall})
            Check(Copies(g,card)==0 && !g.Exhausted.Contains(card),"Clean bridge cards");
        Check(run.CardRewards.Count==0 && run.Continue() && run.Act==2,"No retreat loss or reward");
        run=PassStart(2);
        string code=run.ReplayCode+"P0XE0XP1XP0XE0XP1XP3XE0XP3X";
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var replay) && replay.Fight.Withdrew &&
            replay.Fight.Round==4 && replay.Fight.Health==12 && replay.Continue(),"Real four-round withdrawal");
        string victory=run.ReplayCode+"P3XP3XP2XE0XP13P33P1XE0XK0XK0XK0XK0XK03P13P33P33P5XP0XP0XE0XP4XP2XE0XP13P23E0XP0XP03P03";
        Check(RunAction.TryRead(victory,out _,out _,out _,out _,out run) && run.Fight.State==Phase.Held &&
            !run.Fight.Withdrew && !run.Fight.Boss.Alive,"Real sortie victory with kits");
        Check(run.Owns(Treasure.GeshuSaber) && run.CardRewards.Count==4,"Sortie victory");
        CheckDrops(run);
        g=new Battle(31,PreviousSingle);
        g.Acquire(Treasure.GeshuSaber);
        Play(g,Flood);
        Check(g.SaberUsed && g.Guard==2 && g.Grain==2,"Multi-kill awards once");
        g=new Battle(32,PreviousSingle);
        g.Acquire(Treasure.GeshuSaber);
        g.Center.Health=1;
        Play(g,Strike);
        Check(g.SaberUsed && g.Grain==3 && g.Guard==2,"No mounted unit or charge required");
        Console.WriteLine("PASS Tongguan orders, trenches, bridge, retreat, reward and replay");
    }

    const string YianShop88="SC88-104-Q1XR0XP2XP1XP00E0XP20C4XR0XP0XP00E0XP1XP22C1XR0XP20P30E0XP4XP2XP01E0XP11P0XP1XE0XP02P12C1XR1XP10P10P22E0XP12C1XR1XP4XP1XP2XE0XP00P31E0XP0XP12C2XR1XS0XC0XR2XP2XP30E0XP1XP01P12E0XP02C4XR1X";

    static void ShopRefresh()
    {
        string shop=YianShop88.Replace("SC88","SC89");
        var c=RoadRun(shop);
        var before=c.Stock;
        Check(c.CanRefreshShop && c.RefreshShop() && c.Merit==90 && c.TotalEarned==120 &&
            c.ShopRefreshed && !c.CanRefreshShop && c.ReplayCode==shop+"F0X","Refresh once for 30");
        CheckShop(c);
        foreach(var current in c.Stock) foreach(var old in before)
            Check(!current.Equals(old),"Fresh batch when enough choices remain");
        var after=c.Stock;
        Check(!c.RefreshShop() && c.Stock==after && c.Merit==90 && c.ReplayCode==shop+"F0X",
            "Duplicate refresh has no effect");
        var restored=RoadRun(c.ReplayCode);
        Check(restored.ShopRefreshed && !restored.RefreshShop() && restored.Merit==90 &&
            restored.Stock.Count==after.Count,"Resume used service");
        for(int i=0;i<after.Count;i++) Check(restored.Stock[i].Equals(after[i]),"Restore exact slot");
        Check(c.Buy(3) && c.Merit==70 && c.Continue() && !c.RefreshShop() && c.Enter(2) &&
            RoadRun(c.ReplayCode).Fight.Hand[0]==c.Fight.Hand[0],"Purchase new goods and preserve next battle");
        var exact=RoadRun(shop+"B9XB6X");
        int deck=exact.Deck.Count;
        Check(exact.Merit==30 && exact.RefreshShop() && exact.Merit==0 && exact.Deck.Count==deck &&
            RoadRun(exact.ReplayCode).Merit==0,"Exact balance and prior purchases");
        var poor=RoadRun(shop+"B1X");
        before=poor.Stock;
        Check(!poor.CanRefreshShop && !poor.RefreshShop() && poor.Stock==before && poor.Merit==20 &&
            !poor.ShopRefreshed && poor.TurnIn(0) && poor.RefreshShop() && poor.Merit==20,
            "Insufficient balance preserves refresh until turn-in");
        var next=RoadRun("SC89-32-Q1XR0XP4XP2XP0XE0XP20P1XE0XP2XP1XP1XE0XP4XP0XP22E0XC4XR1XP00P20C2XR1XJ00J13C0XR0XJ00C0XR0XP0XP10P10E0XP0XP00E0XP13P1XP1XE0XP3XP1XP0XE0XP2XP03P03E0XP13C3XR0XK0XP0XP1XP01E0XP01P4XP3XE0XP40P2XP30E0XP1XP2XP02E0XP02C4XR0XP1XP1XP2XE0XP32P0XP0XE0XP3XP31P3XE0XP00P2XP10E0XP10P2XP3XE0XP03P23P2XE0XP43P23C3XR0XF0XC0XR0XS0XC0XR1X");
        Check(!next.ShopRefreshed && next.RefreshShop() && next.Merit==60 &&
            RoadRun(next.ReplayCode).ShopRefreshed,"Next quartermaster has a new allowance");
        foreach(string invalid in new[]{shop+"F0XF0X",shop+"F00",shop+"F1X",shop+"B1XF0X",
            shop+"C0XF0X",YianShop88+"F0X","SC88S-1-F0X"})
            Check(!RunAction.TryRead(invalid,out _,out _),"Reject invalid shop refresh "+invalid);
        Console.WriteLine("PASS shop refresh, price, new stock, limits, next shop, resume and legacy");
    }

    static void Medicine()
    {
        const string shop=YianShop88;
        foreach(string version in new[]{"SC87","SC88"}) {
            bool current=version=="SC88";
            string code=shop.Replace("SC88",version);
            var c=RoadRun(code);
            int price=current?50:20, heal=current?10:30, refund=current?15:6;
            Check(c.Merit==120 && c.Health==40 && c.Stock[5].Consumable==Kit.Medicine &&
                c.Stock[5].Price==price && c.Buy(5) && c.Merit==120-price,"Medicine purchase "+version);
            Check(c.CarriedOffer(0).TurnInValue==refund && c.TurnIn(0) && c.Merit==120-price+refund &&
                c.TotalEarned==120 && RoadRun(c.ReplayCode).Merit==c.Merit,"Medicine turn-in "+version);
            c=RoadRun(code+"B5XC0XR2XK0X");
            Check(c.Health==40+heal && c.Supplies.Count==0 && c.Merit==120-price &&
                Battle.KitEffect(Kit.Medicine,version)==$"恢复 {heal} 生命","Medicine use "+version);
        }
        var poor=RoadRun("SC88-145-Q1XR0XP1XP10P10C3XR1XJ00C0XR1XK0XP1XP2XE0XP40P20P0XE0XP00P2XP21E0XP11C2XR1XJ00C0XR1X");
        Check(poor.Merit==40 && poor.PurchaseBlocked(5)=="军功不足" && !poor.Buy(5) &&
            poor.Merit==40 && poor.Supplies.Count==0,"Cannot buy medicine for 40");
        var g=new Battle(1);
        Check(g.AddKit(Kit.Medicine) && g.UseKit(0) && g.Health==g.HealthLimit,"Medicine cannot overheal");
        Console.WriteLine("PASS medicine cost, turn-in, healing and replay compatibility");
    }

    static void CardBalance98()
    {
        foreach(string version in new[]{"SC97","SC96S",Campaign.Version,Battle.Version}) {
            bool revised=version==Campaign.Version || version==Battle.Version;
            Battle Open(StarterSet role) {
                if(version.EndsWith("S")) return new Battle(1,version);
                var c=new Campaign(0,version,0,role);
                Check(c.Enter(0),"Open "+role+version);
                return c.Fight;
            }
            var g=Open(StarterSet.Cavalry);
            g.Center.Health=200;
            Check(g.PreviewAttack(Counter,g.Center)==(revised?20:10),"Counter base "+version);
            Play(g,Retreat);
            Check(g.PreviewAttack(Counter,g.Center)==(revised?50:30),"Counter increased "+version);
            Play(g,Counter);
            Check(g.Center.Health==(revised?150:170),"Counter resolution "+version);
            g=Open(StarterSet.Infantry);
            g.Center.Health=300;
            Play(g,SwordStrike);
            Check(g.Cost(SwordWave)==(revised?1:0) && g.BonusActive(SwordWave)==!revised,
                "One combo, two hits "+version);
            Play(g,SwordGuard);
            Play(g,SwordWave);
            Check(g.Grain==(revised?0:1) && g.CombosThisTurn==2 && g.Cost(SwordWave)==0 &&
                g.BonusActive(SwordWave),"Wave counts as a combo "+version);
            Play(g,SwordWave);
            Check(g.Center.Health==200 && g.Grain==(revised?0:1),"Free third combo "+version);
            Play(g,Thunder);
            g.EndRound();
            Check(g.IsExtraTurn && g.Cost(SwordWave)==1 && !g.BonusActive(SwordWave),"Reset free wave "+version);

            g=Open(StarterSet.Archer);
            int start=g.Distance;
            Play(g,DrawBow);
            Check(g.Distance==start+1 && g.BowPower==(revised?1:0) && g.Grain==3 &&
                g.Exhausted.Contains(DrawBow),"Draw Bow gains and exhaust "+version);
            Play(g,CarvedBow);
            Play(g,DrawBow);
            Check(g.BowPower==(revised?3:0),"Draw Bow respects power doubling "+version);
            if(version.EndsWith("S")) for(int stacks=0;stacks<=3;stacks++) {
                g=new Battle(1,version);
                for(int i=0;i<stacks;i++) { Play(g,Whip); Play(g,Nock); }
                int expected=10*(revised ? Math.Max(2,stacks) : stacks);
                Check(g.CoverShotBase==expected && g.CoverGuard==10*stacks,"Only archer gets distance floor");
                int distance=g.Distance, power=g.BowPower;
                Play(g,CoverShot);
                Check(g.Guard==expected && g.Distance==distance,"Cover Shot retains distance");
                Play(g,AwaitOpening);
                Check(g.Guard==2*expected && g.BowPower==power,"Await Opening retains power");
            }
            g=Open(StarterSet.Archer);
            g.ChangeFormationBonus(1);
            Check(g.PowerGuard==(revised?30:0),"Zero power with formation "+version);
            g.ChangeFormationBonus(-2);
            Check(g.PowerGuard==(revised?10:0),"Guard floor before negative formation "+version);
            g=Open(StarterSet.Shield);
            Play(g,DesperateCounter);
            Check(g.Guard==(revised?20:0) && g.DesperateCounters==1 && g.DesperatePower==20,
                "Desperate Counter guard "+version);
            if(!version.EndsWith("S")) {
                g.ResolveContact();
                Check(g.LastRetaliation==(revised?20:0),"New guard enables full block "+version);
                g=Open(StarterSet.Shield);
                for(int i=0;i<4;i++) Play(g,BurnBlood);
                g.Center.Health=100;
                g.ChangeFormationBonus(1);
                Play(g,DesperateCounter);
                Check(g.Guard==(revised?30:0) && g.DesperatePower==50 && g.BonusActive(DesperateCounter),
                    "Low health counter and formation "+version);
                if(revised) {
                    g.ResolveContact();
                    Check(g.LastRetaliation==50,"Low health full block");
                }
            }
        }
        Console.WriteLine("PASS SC98 six card changes, costs, resource floors and prior rules");
    }

    static void BasicGuard()
    {
        foreach(var version in new[]{"SC95",Campaign.Version})
        foreach(var role in new[]{StarterSet.Cavalry,StarterSet.Infantry}) {
            var run=new Campaign(1,version,0,role);
            var card=role==StarterSet.Cavalry ? Guard : SwordGuard;
            int amount=version=="SC95" ? 10 : 20;
            var face=run.CardDetails(card);
            Check(face.Cost==1 && face.Text==$"获得 {amount} 点\n防御" &&
                face.Detail==$"本回合获得 {amount} 点防御。" && run.Enter(0),"Guard card "+role+version);
            var g=run.Fight;
            Check(g.GuardBase==amount && g.GuardValue==amount && g.Play(g.Hand.IndexOf(card)) &&
                g.Grain==2 && g.Guard==amount && RoadRun(run.ReplayCode).Fight.Guard==amount,"Guard replay "+role+version);
            g.ChangeFormationBonus(1);
            Check(g.GuardValue==amount+10 && g.Play(g.Hand.IndexOf(card)) && g.Guard==2*amount+10,
                "Formation applies once per guard "+role+version);
            g.ChangeFormationBonus(-2);
            Check(g.GuardValue==amount-10 && g.BowGuardValue==10 && g.ShieldGuardValue==20 && g.SheatheGuard==0,
                "Independent guard bases "+role+version);
            g.ChangeFormationBonus(-1);
            Check(g.GuardValue==0,"Guard floor "+role+version);
        }
        foreach(var version in new[]{"SC88S",Battle.Version}) {
            var g=new Battle(1,version);
            int amount=version=="SC88S" ? 10 : 20;
            Check(g.GuardValue==amount && Battle.CardInfo(Guard,version).Detail.Contains(amount+" 点防御") &&
                g.Play(g.Hand.IndexOf(Guard)) && g.Guard==amount && RunAction.TryRead(g.ReplayCode,out _,out _),
                "Single battle guard "+version);
            Play(g,Sheathe);
            Check(g.SheatheGuard==10 && g.Guard==amount+10,"Sheathe remains 10 "+version);
        }
        Console.WriteLine("PASS cavalry and sword guard, formation, card text and legacy replays");
    }

    static void ExpandedStats()
    {
        var g=new Battle(0,"SC54S");
        Check(g.RulesVersion=="SC54S" && g.Health==100 && g.HealthLimit==100 &&
            g.Center.Health==60 && g.Boss.Health==400 && g.Center.Power==10,"New single battle");
        Check(g.GuardValue==10 && g.PreviewAttack(Strike,g.Center)==20 && g.Grain==3,"Opening stats");
        Play(g,Strike);
        Check(g.Center.Health==40 && RunAction.TryRead("SC54S-0-P00",out _,out _),"Strike and single replay");
        g.ChangeMorale(1);
        g.ChangeFormationBonus(1);
        Check(g.PreviewAttack(Strike,g.Center)==30 && g.GuardValue==20,"Ten points per layer");
        g.Center.Status.Expose(1);
        g.Status.Weaken(1);
        Check(g.PreviewAttack(Strike,g.Center)==22,"Combined ratios round once");
        g.Center.Status.Weaken(1);
        Check(g.Center.Damage==5,"Half a basic enemy hit survives truncation");

        g=new Battle(2);
        Play(g,Cavalry);
        Check(g.Riders[0].Life==10,"Recruit health");
        Play(g,Tiger);
        Check(g.Riders[0].Life==30,"Elite health");
        Play(g,Retreat);
        Check(g.Distance==1 && g.PreviewAttack(Charge,g.Center)==30,"Distance is a count");
        Play(g,Charge);
        Check(g.Center.Health==30 && g.Distance==0,"Charge actual damage");

        g=new Battle(1);
        Play(g,TemperSword);
        g.SwordHits(SwordStrike,g.Center,out int first,out int second);
        Check(g.SwordIntent==3 && first==40 && second==10,"Sword intent adds to first blade");
        Play(g,SwordStrike);
        Check(g.Center.Health==10 && g.SwordIntent==0,"Sword preview matches both hits");
        g=new Battle(1);
        Play(g,Precision);
        Check(g.PreviewAttack(BowStrike,g.Center)==15,"Near shot with precision");
        Play(g,BowStrike);
        Check(g.Center.Health==45,"Fractional multiplier applies before rounding");
        Play(g,ShieldGuard);
        Play(g,ShedGuard);
        Check(g.Guard==0 && g.Distance==1,"Exchange 20 guard per distance");

        g=new Battle(1);
        Play(g,LivingWall);
        Play(g,BitterRuse);
        Play(g,BurnBlood);
        Check(g.Health==70 && g.Guard==60 && g.PreviewAttack(DefyDeath,g.Center)==30,
            "Actual life drives conversion exactly once");
        Play(g,BurnBlood);
        Check(g.Health==50 && g.BackToWaterGuard==80 && g.BonusActive(BackToWater),"Half health");
        Check(g.AddKit(Kit.Medicine) && g.UseKit(0) && g.Health==60,"Medicine restores 10");
        g=new Battle(1,"SC84S");
        Play(g,BurnBlood);
        Play(g,BurnBlood);
        Check(g.Health==60 && g.AddKit(Kit.Medicine) && g.UseKit(0) && g.Health==90 &&
            g.AddKit(Kit.Medicine) && g.UseKit(0) && g.Health==100,"SC84S medicine restores 30 and caps at 100");
        g=new Battle(1);
        Play(g,StandFirm);
        for(int i=0;i<8;i++) Play(g,BitterRuse);
        Check(g.Health==20 && g.Morale==1 && g.FormationBonus==1 && g.DesperatePower==50,"Low health thresholds");
        Play(g,Unyielding);
        Play(g,BurnBlood);
        Check(g.Health==1 && g.Revived && g.RevivalProtection,"Revive stays at one");

        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Archer,StarterSet.Shield}) {
            var run=new Campaign(1,Campaign.Version,0,set);
            Check(run.Enter(0) && run.Health==100 && RunAction.TryRead(run.ReplayCode,out _,out _,out _,out _,out var copy) &&
                copy.Starters==set && copy.Health==100 && copy.ReplayCode==run.ReplayCode,"New profession replay "+set);
        }
        const string camp="SC54-13-Q1XH2XC0XR0XP3XP30E0XP0XP01P01E0XP3XP22P1XE0XP42C4XR0X";
        Check(RunAction.TryRead(camp,out _,out _,out _,out _,out var march) && march.Health==70 &&
            march.RestAmount==20 && march.Rest() && march.Health==90 &&
            RunAction.TryRead(march.ReplayCode,out _,out _,out _,out _,out var rested) && rested.Health==90,
            "Damage persists between rooms and rest restores 20 percent");
        const string start="SC54-0-Q1XR0X";
        Check(RunAction.TryRead(start+"P00",out _,out _,out _,out _,out var hit) && hit.Fight.Center.Health==10 &&
            RunAction.TryRead(start+"P3XP30E0X",out _,out _,out _,out _,out var summon) &&
            summon.Fight.Center.Health==30 && summon.Fight.Center.MaxHealth==30,"Enemy floor and reinforcement");
        Check(RunAction.TryRead(start.Replace("SC54","SC53")+"P00",out _,out _,out _,out _,out var legacy) &&
            legacy.Health==20 && legacy.Fight.Center.Health==1 && legacy.Fight.GuardValue==1 &&
            new Battle(0,PreviousSingle).Boss.Health==40,"Old replay and takeover keep old stats");
        Check(Battle.CardInfo(Strike,Campaign.Version).Detail.Contains("20 点") &&
            Battle.CardInfo(Strike,PreviousCampaign).Detail.Contains("2 点") &&
            Battle.CardInfo(StandFirm,Campaign.Version).Detail.Contains("75") &&
            Battle.KitDescription(Kit.Medicine).Contains("10") &&
            Battle.KitDescription(Kit.Medicine,"SC84S").Contains("30") &&
            Battle.KitEffect(Kit.Medicine,"SC53")=="恢复 3 生命","Versioned descriptions");

        // Identical setup and RNG, before taking damage or triggering any threshold.
        for(int seed=0;seed<100;seed++) {
            var modern=new Battle(seed,"SC54S");
            var old=new Battle(seed,PreviousSingle);
            foreach(var e in modern.Enemies) {
                var past=old.Enemies[(int)e.Slot];
                Check(e.Damage==10*past.Damage && e.MaxHealth==10*past.MaxHealth &&
                    e.Forecast==10*past.Forecast,"Enemy intent and forecast");
            }
            if(seed==0) {
                Play(modern,Dust);
                Play(old,Dust);
                foreach(Card card in Enum.GetValues(typeof(Card))) if(Battle.IsAttack(card))
                    Check(modern.PreviewAttack(card,modern.Center)==10*old.PreviewAttack(card,old.Center),"Preview "+card);
            }
            int incoming=modern.Incoming;
            modern.EndRound();
            Check(modern.Health==100-incoming,"Enemy contact matches forecast");
        }
        Console.WriteLine("PASS SC54 stats, costs, ratios, healing, four professions and legacy replays");
    }

    static Campaign RoadRun(string code)
    {
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var run) && run!=null && run.ReplayCode==code,"Replay "+code);
        return run;
    }

    static void CheckRemovalOrder(Campaign run)
    {
        var order=run.DeckDisplayOrder();
        var sorted=new System.Collections.Generic.List<Card>(run.Deck);
        sorted.Sort();
        for(int i=0;i<sorted.Count;i++) {
            int slot=run.Visit.TargetIndex(i);
            var option=run.Visit.Options[slot];
            Check(slot==order[i] && option.Card==sorted[i] && option.Innate==run.IsInnate(slot) &&
                option.Retained==run.IsRetained(slot),"Removal matches deck across pages at "+i);
        }
        Check(run.Visit.Options[run.Visit.TargetIndex(sorted.Count)].Label=="返回","Back stays last");
    }

    static void RoadBranches(Campaign run,int depth=0)
    {
        Check(depth<=7 && !run.Continue() && !run.ChooseVisit(-1) && !run.ChooseVisit(99),"No bypass or illegal target");
        string before=run.ReplayCode;
        for(int i=0;i<run.Visit.Options.Count;i++) {
            var option=run.Visit.Options[i];
            string after=before+"J"+i.ToString("D2");
            if(option.Lock!=null) {
                Check(!run.ChooseVisit(i) && run.ReplayCode==before && !RunAction.TryRead(after,out _,out _),"Locked "+option.Label);
                continue;
            }
            var result=RoadRun(after);
            var again=RoadRun(before);
            Check(again.ChooseVisit(i) && again.ReplayCode==after && again.Health==result.Health &&
                again.EventText==result.EventText && again.Merit==result.Merit && again.HealthLimit==result.HealthLimit &&
                string.Join(",",again.Equipment)==string.Join(",",result.Equipment) &&
                string.Join(",",again.Supplies)==string.Join(",",result.Supplies) &&
                string.Join(",",again.Deck)==string.Join(",",result.Deck),"Takeover "+option.Label);
            if(result.AwaitingVisit) {
                if(option.Label=="返回") Check((!result.Visit.Picking || run.Visit.Kind==Campaign.RoadKind.Rearguard &&
                    result.Visit.Confirmation=="选第一张") && result.Merit==run.Merit,"Back is free");
                else RoadBranches(result,depth+1);
            } else {
                Check(!result.ChooseVisit(i) && result.Continue() && result.Visit==null && !result.ChooseVisit(0),"Resolve once "+option.Label);
                RoadRun(result.ReplayCode);
            }
        }
    }

    static void InnateCards()
    {
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield}) {
            var run=new Campaign(30,"SC67",0,set,false,true);
            Check(!run.GrantInnate(-1) && !run.GrantInnate(run.Deck.Count),"No invalid deck slots");
            for(int i=0;i<5;i++) Check(run.GrantInnate(i) && !run.GrantInnate(i),"Grant once per permanent card");
            Check(!run.GrantInnate(5) && run.InnateCount==5 && !run.IsInnate(5),"No sixth innate");
            var options=new Campaign.RoadVisit(run,Campaign.RoadKind.Memorial).Options;
            Check(options[0].Lock!=null && options[1].Lock==null && options[2].Lock==null,"Full deck locks only letter");
            run.CopyDeckCard(0);
            Check(!run.IsInnate(run.Deck.Count-1) && run.InnateCount==5,"Permanent copy respects cap");
            run.CarryLetter=true;
            var battle=new Battle(30,"SC67",new RunRandom(30),new System.Text.StringBuilder(),Room.Skirmish,1,run);
            Check(battle.Hand.Count==5,"Five guaranteed starters survive an opening penalty");
            for(int i=0;i<5;i++)
                Check(battle.Hand[i]==run.Deck[i] && battle.IsInnate(battle.Hand,i),"Guaranteed marked opening "+set);
            battle.Hand.Add(battle.Hand[0]);
            Check(!battle.IsInnate(battle.Hand,5) && run.InnateCount==5,"Battle copy is temporary");
            battle.DiscardAt(2);
            Check(battle.IsInnate(battle.Discard,0) && battle.IsInnate(battle.Hand,2) && !battle.IsInnate(battle.Hand,4),
                "Marks follow locations, not card names");
            run.RemoveDeckCard(2);
            Check(run.InnateCount==4 && run.IsInnate(3) && !run.IsInnate(4),"Deleting one releases one slot");
            run.CopyDeckCard(0);
            Check(run.IsInnate(run.Deck.Count-1) && run.InnateCount==5,"Permanent duplicate counts separately");
            run.RemoveDeckCard(0);
            Check(run.GrantInnate(5) && !run.GrantInnate(6),"One slot available again");
        }
        var checks=System.IO.File.ReadAllLines("Tests/Memorial.txt");
        var one=RoadRun(checks[0]+"J00J00");
        Check(one.InnateCount==1 && one.IsInnate(0) && one.Deck[0]==one.Deck[5] && !one.IsInnate(5),"Only selected strike");
        one.RemoveDeckCard(0);
        Check(one.InnateCount==0,"No transfer to an identical card");
        CheckOpeningVictory("SC67");
        Console.WriteLine("PASS SC67 five innate slots, assignment, duplicates, deletion, opening, temporary copies and four classes");
    }

    static void Memorial()
    {
        string city=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryCity.txt").Trim();
        string edict=city.Substring(0,city.LastIndexOf('H'));
        var victory=RoadRun(city);
        Check(victory.NorthernVictory && !victory.MemorialUnlocked,"First victory recorded, current run unchanged");
        Check(!RoadRun(edict+"H1XC0X").NorthernVictory && !RoadRun(edict+"H2XC0XR0X").NorthernVictory,
            "No unlock by recall or defiance alone");
        var gifts=System.IO.File.ReadAllLines("Tests/Memorial.txt");
        var menu=RoadRun(gifts[0]);
        RoadBranches(menu);
        Check(menu.Visit.Story.Replace("\n","")=="{玩家}，老夫听说您在别的平行宇宙带领王师北定了中原，这是老夫的一点心意" &&
            menu.Merit==20 && menu.Visit.Options.Count==3,"The elder's three free gifts");
        var letter=RoadRun(gifts[2]);
        var wine=RoadRun(gifts[5]);
        var book=RoadRun(gifts[9]);
        Check(letter.IsInnate(4) && letter.Deck[4]==Charge && letter.Deck.Count==menu.Deck.Count &&
            RoadRun(gifts[3]).MarchEffects.Contains("冲锋") && RoadRun(gifts[4]).Fight.Hand[0]==Charge,
            "Family letter reserves one actual copy");
        Check(book.Deck.Count==menu.Deck.Count+1 && book.Deck[menu.Deck.Count]==Charge && book.InnateCount==0,
            "Book copies one selected card");
        Check(letter.Merit==menu.Merit && wine.Merit==menu.Merit && book.Merit==menu.Merit,"All gifts free");
        var finalHit=RoadRun(gifts[6]);
        Check(finalHit.FamilyWine && finalHit.Health==20 && !finalHit.Fight.WineUsed,"Wine held before lethal damage");
        finalHit.Fight.EndRound();
        Check(finalHit.ReplayCode==gifts[7] && finalHit.Health==31 && !finalHit.FamilyWine && finalHit.Fight.WineUsed &&
            RoadRun(gifts[7]).Health==31,"Wine consumed once on lethal hit");
        for(int i=0;i<5 && finalHit.Fight.State==Phase.Command;i++) finalHit.Fight.EndRound();
        Check(finalHit.Health==0 && finalHit.Fight.State==Phase.Overrun,"Second lethal hit ends run");
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Archer,StarterSet.Shield}) {
            var fresh=RoadRun(new Campaign(30,"SC66",1,set,false,true).ReplayCode);
            Check(fresh.MemorialUnlocked && fresh.ShopUnlocks==1 && !fresh.FamilyWine && fresh.FamilyLetter==null,
                "Only eligibility persists");
            fresh.FamilyLetter=fresh.Deck[0];
            for(int seed=0;seed<10;seed++) {
                var fight=new Battle(seed,"SC66",new RunRandom(seed),new System.Text.StringBuilder(),Room.Skirmish,1,fresh);
                Check(fight.Hand[0]==fresh.Deck[0] && fight.Hand.Count==5 &&
                    fight.Hand.Count+fight.Deck.Count==fresh.Deck.Count,"One reserved slot "+set);
            }
        }
        InnateCards();
        CheckOpeningVictory("SC66");
        Console.WriteLine("PASS SC66 gifts, first draw, one rescue, copy, no fee, four classes, victory replay");
        var codes=System.IO.File.ReadAllLines("Tests/MemorialSC64.txt");
        var run=RoadRun(codes[0]);
        Check(run.MemorialUnlocked && !run.NorthernVictory && run.Visit.Kind==Campaign.RoadKind.Memorial &&
            run.Act==1 && run.Visit.Options.Count==3,"Previous victory enables first chapter memorial");
        RoadBranches(run);
        var ink=RoadRun(codes[1]);
        Check(ink.Deck.Count==run.Deck.Count+1 && ink.Deck[run.Deck.Count]==Fury &&
            ink.Merit==run.Merit && !ink.ProclaimedVictory,"One copy of Fury");
        var report=RoadRun(codes[2]);
        Check(report.ProclaimedVictory && report.Merit==run.Merit && report.Deck.Count==run.Deck.Count,"Proclamation");
        var land=RoadRun(codes[3]);
        Check(land.Merit==run.Merit-40 && land.TotalEarned==run.TotalEarned && land.HealthLimit==run.HealthLimit+8 &&
            land.Health==run.Health+8 && !land.ProclaimedVictory,"Purchase memorial fields");
        var poor=RoadRun(codes[4]);
        Check(poor.Merit<40 && poor.Visit.Options[2].Lock!=null,"Insufficient merit");
        RoadBranches(poor);
        Check(RoadRun(codes[5]).MarchEffects.Contains("北伐捷报") && RoadRun(codes[6]).Fight.Morale==3,"Map and boss");
        var locked=RoadRun(codes[4].Replace("N1X",""));
        Check(locked.Visit?.Kind!=Campaign.RoadKind.Memorial &&
            RoadRun(locked.ReplayCode.Replace("SC64-","SC63-")).Visit?.Kind==locked.Visit?.Kind,"Unchanged when locked");
        foreach(var invalid in new[]{"SC63-11-N1XQ1X","SC64-11-N1XN1XQ1X","SC64-11-Q1XN1X","SC64-11-N2XQ1X"})
            Check(!RunAction.TryRead(invalid,out _,out _),"Invalid snapshot "+invalid);
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Archer,StarterSet.Shield}) {
            var start=new Campaign(11,"SC64",1,set,false,true);
            var copy=RoadRun(start.ReplayCode);
            Check(copy.MemorialUnlocked && copy.ShopUnlocks==1 && copy.Starters==set,"Shop, memorial and class snapshots");
            foreach(var room in new[]{Room.Skirmish,Room.Elite,Room.Boss,Room.Boss}) {
                Func<Campaign,Battle> sample=c=>new Battle(11,"SC64",new RunRandom(11),new System.Text.StringBuilder(),room,1,c);
                copy.ProclaimedVictory=true;
                Check(sample(copy).Morale==sample(start).Morale+(room==Room.Boss?3:0),"Only boss battles "+set);
            }
        }
        CheckOpeningVictory("SC64");
        Console.WriteLine("PASS SC64 memorial, Northern victory, recall, three choices, locks, four classes and legacy replays");
    }

    static void AftermathChecks()
    {
        var paths=System.IO.File.ReadAllLines("Tests/Aftermath.txt");
        var kinds=new[]{Campaign.RoadKind.Jiangdong,Campaign.RoadKind.EmptySeat,Campaign.RoadKind.PoetDream,
            Campaign.RoadKind.RiverLights,Campaign.RoadKind.Baidi,Campaign.RoadKind.Baidi,Campaign.RoadKind.Rearguard};
        for(int i=0;i<kinds.Length;i++) {
            var c=RoadRun(paths[i]);
            Check(c.Act==2 && c.Current==Room.Mystery && !c.HistoricalEvent && c.Visit.Kind==kinds[i] &&
                c.Visit.Options.Count==(i==3?4:3),"Chapter consequence "+kinds[i]);
            foreach(var option in c.Visit.Options) Check(option.Lock==null,"Available "+option.Label);
            RoadBranches(c);
            // After the first eligible room, later decisions can diverge because SC76 skips the pool roll.
            if(c.Row==1) {
                var old=RoadRun(paths[i].Replace("SC77-","SC76-"));
                Check(old.Visit==null || old.Visit.Kind<Campaign.RoadKind.Jiangdong,"No SC77 rolls in an old replay");
            }
        }
        foreach(string line in paths) RoadRun(line);
        Func<int,string,Campaign> at=(n,s)=>RoadRun(paths[n]+s);
        var gift=at(0,"J00");
        Check(gift.Deck[gift.Deck.Count-1]==ConquerorSpirit && Battle.RankOf(ConquerorSpirit)==CardRank.Tian &&
            Battle.Cards[(int)ConquerorSpirit].Exhaust && at(0,"J02").Merit==gift.Merit+100,"Jiangdong gifts");
        var army=at(0,"J01C0XR1XC0XR1X");
        Check(army.JiangdongBattles==2 && army.Fight!=null && (army.Fight.State!=Phase.Held || army.CardRewards.Count>0),
            "Opening kill grants normal rewards, only fights spend the three volleys");
        var seat=at(1,"J00");
        Check(seat.HealthLimit==60 && seat.Health==60 && seat.Owns(Treasure.LegacyOfXiang),"Forty maximum life paid");
        var toast=at(1,"J01");
        Check(toast.Merit==seat.Merit-30 && toast.PermanentMorale==1,"Single toast");
        Check(at(1,"J02J00").Deck.Count==seat.Deck.Count-1,"Free removal");
        CheckRemovalOrder(at(1,"J02"));
        var verse=at(2,"J01J02");
        Check(verse.IsRetained(2) && !verse.IsRetained(0) && !verse.GrantRetain(2),"Poem belongs to one deck slot");
        var night=at(2,"J02");
        Check(night.Health==100 && night.HealthLimit==110 && night.DreamPenalty &&
            at(2,"J00").Owns(Treasure.PoetFlask),"Dream rewards");
        var start=at(2,"J02C0XR0X");
        Check(!start.DreamPenalty && start.Fight.Grain==at(2,"J00C0XR0X").Fight.Grain-1,"One late night");
        var ferry=at(3,"J00");
        Check(ferry.FerryHeals==5 && ferry.Merit==at(3,"").Merit-60,"Five paid repairs");
        var labor=at(3,"J01");
        var distinct=new System.Collections.Generic.HashSet<Card>();
        foreach(var o in labor.Visit.Options)
            Check(o.Card.HasValue && Battle.RankOf(o.Card.Value)==CardRank.Di && distinct.Add(o.Card.Value),"Different earth cards");
        Check(distinct.Count==3 && labor.Health==ferry.Health-10 && at(3,"J03").Health==ferry.Health+10,"Carry supplies or heal");
        var copy=at(3,"J02J00C0XR0X");
        Check(!copy.BoatPenalty && copy.Deck.Count==ferry.Deck.Count+1 &&
            copy.Fight.Hand.Count==at(3,"J00C0XR0X").Fight.Hand.Count-1,"Copy and smaller initial hand");
        foreach(int i in new[]{4,5}) {
            int due=at(i,"").Merit+(i==5?50:0);
            var grain=at(i,"J00");
            var spear=at(i,"J01");
            var tactics=at(i,"J02");
            Check(grain.BaidiBattles==3 && spear.Owns(Treasure.DragonSpear) && tactics.PermanentFormation==2 &&
                grain.Merit==due && spear.Merit==due && tactics.Merit==due,"Baidi bonus requires victory over Lu Xun");
        }
        var fu=at(6,"J00");
        var targets=at(6,"J01");
        CheckRemovalOrder(targets);
        int slot=targets.Visit.TargetIndex(1);
        Check(targets.ChooseVisit(slot) && targets.Visit.Story.Contains("已选第 2 张") &&
            targets.Visit.Options[targets.Visit.TargetIndex(1)].Lock=="已选","Keep first pick in its displayed position");
        CheckRemovalOrder(targets);
        var first=at(6,"J01J00");
        Check(!first.ChooseVisit(0) && first.Merit==fu.Merit && first.Deck.Count==fu.Deck.Count &&
            first.ChooseVisit(first.Deck.Count) && first.Visit.Picking && first.ChooseVisit(first.Deck.Count) &&
            !first.Visit.Picking && first.Merit==fu.Merit && first.Deck.Count==fu.Deck.Count,"Back twice without charge");
        var burial=at(6,"J01J01J00");
        var remnants=at(6,"J02");
        Check(fu.Owns(Treasure.LastBanner) && burial.Merit==fu.Merit-50 && burial.Deck.Count==fu.Deck.Count-2 &&
            remnants.Merit==fu.Merit+80 && remnants.Deck[remnants.Deck.Count-1]==Straggler,"Fu Rong rewards");
        for(int j=0;j<3;j++) {
            var t=new Battle(j,"SC77",new RunRandom(j),new System.Text.StringBuilder(),Room.Elite,2,toast);
            Check(t.Morale==1,"Start at +1 each battle");
        }
        for(int j=0;j<6;j++) {
            var g=new Battle(j,"SC77",new RunRandom(j),new System.Text.StringBuilder(),Room.Elite,2,ferry);
            foreach(var unit in g.Enemies) unit.Health=0;
            Play(g,Guard);
            Check(g.Health==(j<5?85:80) && ferry.FerryHeals==Math.Max(0,4-j),"Five end-of-battle heals "+j);
        }
        AftermathCombat();
        Console.WriteLine("PASS SC77 six consequences, 19 options, retreat and victory, 41 replay pages and SC76 compatibility");
    }

    static void AftermathCombat()
    {
        CardRanks();
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield}) {
            var c=new Campaign(345,"SC77",0,set);
            Check(!c.TianCards(true).Contains(ConquerorSpirit) && !c.TianCards(false).Contains(ConquerorSpirit) &&
                !c.RegularCards().Contains(ConquerorSpirit),"Jiangdong exclusive "+set);
            Check(c.GrantInnate(0) && c.GrantRetain(0),"Stack two keywords");
            c.CopyDeckCard(0);
            Check(c.IsRetained(c.Deck.Count-1) && c.IsInnate(c.Deck.Count-1),"Permanent copy");
            c.RemoveDeckCard(0);
            Check(c.IsRetained(c.Deck.Count-1) && !c.IsRetained(0),"Correct permanent slot after deletion");
            var order=c.DeckDisplayOrder();
            int marked=order.IndexOf(c.Deck.Count-1);
            Check(c.Deck[order[marked+1]]==c.Deck[c.Deck.Count-1] && !c.IsRetained(order[marked+1]),
                "Marked copy appears before its plain duplicate");
            var g=new Battle(4,"SC77",new RunRandom(4),new System.Text.StringBuilder(),Room.Elite,2,c);
            var original=g.Hand[0];
            Check(g.IsRetained(g.Hand,0) && g.IsInnate(g.Hand,0),"Opening marks "+set);
            g.Hand.Add(original);
            Check(!g.IsRetained(g.Hand,g.Hand.Count-1),"Temporary duplicate does not acquire the poem");
            g.EndRound();
            Check(g.Hand[0]==original && g.IsRetained(g.Hand,0),"Poem stays in hand");
            g.DiscardAt(0);
            Check(g.IsRetained(g.Discard,g.Discard.Count-1),"Deliberate discard still works");
            foreach(var item in new[]{Treasure.LegacyOfXiang,Treasure.PoetFlask,Treasure.LastBanner,Treasure.DragonSpear}) {
                g.Acquire(item);
                Check(g.Treasures.Contains(item),"Universal relic "+set);
            }
        }
        var game=new Battle(1,"SC77");
        int before=game.Hand.Count;
        Play(game,ConquerorSpirit);
        Check(game.Grain==2 && game.Morale==5 && game.Hand.Count==before+1 && game.Exhausted.Contains(ConquerorSpirit),"Courage");
        game.EndRound();
        Check(game.Morale==0,"Temporary morale");
        game=new Battle(1,"SC77");
        game.Acquire(Treasure.DragonSpear);
        for(int i=0;i<4;i++) Play(game,Supply);
        game.EndRound();
        Check(game.SpearProgress==4,"Carry across rounds");
        for(int i=5;i<=14;i++) {
            int grain=game.Grain, hand=game.Hand.Count;
            Play(game,Supply);
            Check(game.Grain==grain+(i%7==0?2:1) && game.Hand.Count==hand+(i%7==0?2:0) &&
                game.SpearProgress==i%7,"Every seventh card "+i);
        }
        game=new Battle(1,"SC77");
        game.Acquire(Treasure.PoetFlask);
        game.Acquire(Treasure.CommandFlag);
        for(int i=0;i<4;i++) Play(game,Supply);
        int stock=game.Grain;
        Play(game,Tiger);
        Check(!game.FlaskUsed && game.Grain==stock,"Free play does not trigger the flask");
        Play(game,Tiger);
        Play(game,Tiger);
        Check(game.FlaskUsed && game.Grain==stock-3,"Refund once");
        foreach(int hp in new[]{100,101}) {
            game=new Battle(1,"SC77");
            game.Acquire(Treasure.LegacyOfXiang);
            game.Boss.Health=hp;
            game.Boss.Guard=0;
            foreach(var e in game.Enemies) e.Morale=100;
            game.EndRound();
            Check(game.LegacyUsed && game.Boss.Health==hp-100 && game.Health==(hp==100?1:0) &&
                game.State==(hp==100?Phase.Held:Phase.Overrun),"Only a winning last strike saves the hero "+hp);
        }
        game=new Battle(1,"SC77");
        game.Acquire(Treasure.LastBanner);
        foreach(var e in game.Enemies) e.Morale=1;
        game.EndRound();
        Check(game.BannerUsed && game.Morale==2 && game.Health>0,"The banner shields later hits");
        game.EndRound();
        Check(game.Morale==2,"Only one banner trigger");
        string route=System.IO.File.ReadAllLines("Tests/Aftermath.txt")[5];
        var baidi=RoadRun(route+"J00C0XR0X");
        var control=RoadRun(route+"J02C0XR0X");
        Check(baidi.BaidiBattles==2,"Grain consumed once at battle start");
        for(int turn=1;turn<=3;turn++) {
            Check(baidi.Fight.Round==turn && baidi.Fight.TurnGrain==control.Fight.TurnGrain+(turn<=2?1:0),
                "Baidi stacks with provisions "+turn);
            if(turn<3) { baidi.Fight.EndRound(); control.Fight.EndRound(); }
        }
    }

    static void PriorityConsequences()
    {
        var codes=System.IO.File.ReadAllLines("Tests/PriorityConsequences.txt");
        Func<int,int,Campaign> at=(i,length)=>RoadRun(codes[i].Substring(0,length));
        // Fixed action prefixes stop immediately after entering a room. Rolls use 0..99.
        Check(RoadRun(codes[0]).Visit.Kind==Campaign.RoadKind.Zhao &&
            RoadRun(codes[0].Replace("SC87-","SC86-")).Visit.Kind==Campaign.RoadKind.Tomb,
            "79 opens Zhao only under the new rules");
        Check(at(1,719).Visit.Kind==Campaign.RoadKind.Memorial && at(1,761).Current==Room.Skirmish &&
            RoadRun(codes[1]).Visit.Kind==Campaign.RoadKind.Ferry,
            "80 misses, Memorial can follow and the Ferry remains pending");
        Check(at(2,549).Visit.Kind==Campaign.RoadKind.Smith && at(2,561).Current==Room.Skirmish &&
            at(2,603).Current==Room.Skirmish && RoadRun(codes[2]).Visit.Kind==Campaign.RoadKind.Jiangdong,
            "After a miss and two hidden fights, Jiangdong is guaranteed even with an 88 roll");
        Check(at(3,906).Visit.Kind==Campaign.RoadKind.Tomb && at(3,1278).Current==Room.Skirmish &&
            at(3,1569).Visit.Kind==Campaign.RoadKind.Ferry && RoadRun(codes[3]).Visit.Kind==Campaign.RoadKind.RiverLights,
            "No forced camp visit, older Ferry precedes River Lights across chapters");
        Check(at(4,890).Visit.Kind==Campaign.RoadKind.Zhao && at(4,1085).Visit.Kind==Campaign.RoadKind.Tomb &&
            RoadRun(codes[4]).Visit.Kind==Campaign.RoadKind.EmptySeat,"New outcome gets its own first roll");
        Check(RoadRun(codes[5]).Visit.Kind==Campaign.RoadKind.Letter &&
            RoadRun(codes[5].Replace("SC87-","SC86-")).Visit.Kind==Campaign.RoadKind.Memorial,
            "Local letter precedes unlocked cross-run Memorial");
        Check(at(6,986).Visit.Kind==Campaign.RoadKind.Tomb && at(6,1331).Current==Room.Elite &&
            at(6,1439).Current==Room.Elite && at(6,1517).Current==Room.Skirmish &&
            RoadRun(codes[6]).Visit.Kind==Campaign.RoadKind.Zhao,"Zhao survives chapter transition and hidden elites");
        CheckOpeningVictory("SC87");
        Console.WriteLine("PASS SC87 priority, 79/80 boundary, carry, hidden battles, Memorial and SC86 replays");
    }

    static void Consequences()
    {
        var paths=System.IO.File.ReadAllLines("Tests/Consequences.txt");
        var kinds=new[]{Campaign.RoadKind.Letter,Campaign.RoadKind.Lost,Campaign.RoadKind.Riders,
            Campaign.RoadKind.Ferry,Campaign.RoadKind.Bridge};
        int choices=0;
        for(int i=0;i<kinds.Length;i++) {
            var run=RoadRun(paths[i]);
            Check(run.Visit.Kind==kinds[i] && run.Act>1 && run.Current==Room.Mystery && !run.HistoricalEvent &&
                run.Visit.Origin!=null,"Causal room "+kinds[i]);
            foreach(var option in run.Visit.Options) Check(option.Lock==null,"Available "+option.Label);
            choices+=run.Visit.Options.Count;
            RoadBranches(run);
            var old=RoadRun("SC58"+paths[i].Substring(4));
            Check(old.Visit.Origin==null,"Old rolls unaffected");
        }
        Check(choices==14,"All fourteen options");
        var letter=RoadRun(paths[0]);
        CheckRemovalOrder(RoadRun(paths[0]+"J00"));
        Check(letter.StratagemAccepted==true && letter.ChooseVisit(0) && letter.ChooseVisit(0) &&
            letter.Deck.Count==12 && letter.Merit==30,"Pay after choosing a card");
        Check(RoadRun(paths[5]).Visit.Options[0].Lock!=null && !RoadRun(paths[5]).ChooseVisit(0),"No funds");
        Check(RoadRun(paths[5]+"J02C0XR0X").Fight.Guard==20,"Memorial armor");
        Check(RoadRun(paths[5]+"J01C0XR0X").Fight.Hand.Count==4,"Escorting draws one fewer");
        var delivered=RoadRun(paths[7]);
        int earned=delivered.TotalEarned;
        Check(delivered.Fight.DeliveredLetter && delivered.Merit==240 && delivered.Continue() &&
            delivered.Merit==240 && delivered.TotalEarned==earned && !delivered.CarryLetter,"Letter pays once");
        var item=RoadRun(paths[1]+"J00");
        var book=RoadRun(paths[1]+"J01");
        Check(item.LostItem==Treasure.FeatherFan && item.Owns(item.LostItem.Value) && item.Merit==30 &&
            item.Deck.Count==13 && book.Deck.Count==14 && book.LostCard==book.Deck[13] &&
            book.Merit==50 && !book.Owns(item.LostItem.Value),"Only one recorded loss restored");
        var village=RoadRun(paths[1]+"J02C0XR1X");
        Check(village.VillageBattles==1 && village.Fight.Morale==1,"Village morale");
        var riders=RoadRun(paths[2]+"J00C0XR0X");
        Check(riders.Health==20 && riders.RiderBattles==2 && riders.Fight.Hand.Count==6,"Riders draw");
        var shop=RoadRun(paths[6]+"J00C0XR1X");
        Check(shop.Shopping && shop.RiderBattles==3 && RoadRun(paths[6]).Visit.Options.Count==2,"Shops do not consume and no chart without targets");
        var chart=RoadRun(paths[2]+"J01C0X");
        Check(chart.Revealed(chart.Row+1,0)==Room.Skirmish && chart.Map.At(chart.Row+1,0)==Room.Mystery &&
            chart.Enter(0) && chart.Current==Room.Skirmish && chart.Revealed(chart.Row+1,0)==null &&
            chart.Fight.Hand.Count==5 && chart.Health==30,"Map reveals and consumes only the charted outcome");
        var two=RoadRun(paths[8]+"J01C0X");
        int count=0;
        for(int i=0;i<RouteMap.Columns;i++) {
            Room? shown=two.Revealed(two.Row+1,i);
            if(!shown.HasValue) continue;
            count++;
            Check(two.CanEnter(i) && two.Map.EventAt(two.Row+1,i)==XiangfanEvent.None &&
                RoadRun(two.ReplayCode+"R"+i+"X").Current==shown.Value,"Both charted routes replay");
        }
        Check(count==2,"Two adjacent mysteries revealed");
        var escape=RoadRun(paths[9]);
        Check(escape.Fight.EscortingLetter && !escape.Fight.DeliveredLetter && escape.Fight.State==Phase.Escaped &&
            escape.Merit==90 && escape.Continue() && escape.Merit==90 && !escape.CarryLetter,"No delivery on escape");
        var free=RoadRun(paths[2]+"J02C0XR0X");
        Check(string.Join(",",chart.Fight.Hand)==string.Join(",",free.Fight.Hand) &&
            chart.Fight.Incoming==free.Fight.Incoming,"Chart does not reroll the only mystery");
        var aid=RoadRun(paths[3]+"J00C0XR0X");
        Check(aid.Health==95 && aid.HealthLimit==105 && aid.Fight.HealthLimit==105 &&
            aid.CardDetails(BackToWater).Detail.Contains("52"),"Ferry upper limit and conditional card text");
        var armor=RoadRun(paths[3]+"J01C0XR0X");
        Check(armor.Fight.FerryTurns==1 && armor.Fight.Guard==aid.Fight.Guard+30 && !armor.FerryArmor,"First armor");
        armor.Fight.EndRound();
        Check(armor.Fight.Round==2 && armor.Fight.FerryTurns==0 && armor.Fight.Guard>=30,"Second armor");
        var broken=RoadRun(paths[4]+"J00C0XR0X");
        Check(broken.Fight.Grain==2 && !broken.BreakBridge && RoadRun(paths[4]+"J02C0XR0X").Fight.Grain==3,"Broken bridge grain");
        foreach(var enemy in broken.Fight.Enemies) if(enemy.Alive) Check(enemy.Status.WeakenedRounds==1,"Weaken at entry");
        broken.Fight.EndRound();
        foreach(var enemy in broken.Fight.Enemies) if(enemy.Alive) Check(enemy.Status.WeakenedRounds==0,"Weaken expires");
        var repair=RoadRun(paths[4]+"J01J00");
        Check(repair.Visit.Options.Count==2 && repair.Merit==340 && repair.Owns(Treasure.HeartMirror) &&
            repair.Visit.Options[0].Item!=repair.Visit.Options[1].Item && !repair.ChooseVisit(2),"Bridge locks two items");
        var replacement=repair.Visit.Options[1].Item.Value;
        Check(repair.ChooseVisit(1) && repair.Owns(replacement) && !repair.Owns(Treasure.HeartMirror) &&
            repair.Merit==340 && repair.Equipment.Count==3,"Swap at confirmation");
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Shield,StarterSet.Archer}) {
            var run=new Campaign(57,"SC59",0,set);
            run.RiderBattles=3;
            run.OpeningDraw=1;
            run.NextArmor=30;
            run.FerryArmor=true;
            run.ProvisionBattles=1;
            run.BreakBridge=true;
            Check(run.Enter(0) && run.Fight.Hand.Count==7 && run.Fight.Guard==60 &&
                run.Fight.Grain==3 && run.RiderBattles==2,"Combined start for "+set);
        }
        // Inspect every entry on two complete paths, including the first
        // battle after the buff expires. Non-combat nodes cannot spend charges.
        for(int i=10;i<=11;i++) {
            bool draw=i==10;
            string path=paths[i];
            int battles=0, duration=draw?3:2;
            for(int at=paths[draw?8:1].Length;at+2<path.Length;at+=3) {
                if(path[at]!='R') continue;
                var step=RoadRun(path.Substring(0,at+3));
                if(step.Fight!=null) {
                    int bonus=battles<duration?1:0;
                    Check(draw ? step.Fight.Hand.Count==5+bonus : step.Fight.Morale==bonus,"Timed effect on battle "+(battles+1));
                    battles++;
                }
                Check((draw?step.RiderBattles:step.VillageBattles)==Math.Max(0,duration-battles),"Charge count after room");
            }
            Check(battles==duration+1,"Timed effect expired");
        }
        Console.WriteLine("PASS SC59 five consequences, fourteen choices, chart, equipment, timers, four classes, SC58 replays");
    }

    static void RoadEvents()
    {
        string[] paths=System.IO.File.ReadAllLines("Tests/RoadEvents.txt");
        for(int i=0;i<paths.Length;i++) {
            var run=RoadRun(paths[i]);
            Check(run.Visit!=null && !run.HistoricalEvent && run.Current==Room.Mystery,"Only ordinary question marks");
            if(i<11 || (i>=19 && i<=21)) {
                if(i<11) Check((int)run.Visit.Kind==i,"All eleven road visits in catalog order");
                RoadBranches(run);
            }
        }
        var old=RoadRun(paths[1].Replace("SC55","SC54"));
        Check(old.Visit==null && old.EventText.Contains("一路无事") && old.Health==100 &&
            !RunAction.TryRead(old.ReplayCode+"J00",out _,out _),"SC54 retains neutral room");
        for(int i=0;i<3;i++) {
            var doc=RoadRun(paths[19]+"J0"+i+"C0XR3X");
            Check(doc.Health==20+i*10 && doc.HealthLimit==100-i*10 && doc.Fight.HealthLimit==doc.HealthLimit &&
                doc.CardDetails(BackToWater).Detail.Contains((doc.HealthLimit/2).ToString()),"Medical limit and thresholds");
        }
        var tomb=RoadRun(paths[1]);
        var seen=new System.Collections.Generic.HashSet<Treasure>();
        foreach(int cost in new[]{5,7,10,15,22,33}) {
            int hp=tomb.Health;
            Check(seen.Add(tomb.Visit.Find.Value) && tomb.ChooseVisit(1) && tomb.Health==hp-cost && tomb.Equipment.Count==0,"Deeper without duplicate");
        }
        var last=tomb.Visit.Find.Value;
        Check(tomb.Health==8 && seen.Add(last) && !tomb.ChooseVisit(1) && tomb.ChooseVisit(0) &&
            tomb.Equipment.Count==1 && tomb.Owns(last),"Keep only the last find");
        Check(RoadRun(paths[2]+"J02J00").Merit==130,"Sell one");
        var smith=RoadRun(paths[13]);
        Check(smith.Merit==20 && smith.Visit.Options.Count==3 && smith.Equipment.Count==1,"Commit paid reforge once");
        for(int i=0;i<3;i++) {
            var item=smith.Visit.Options[i].Item.Value;
            Check(!smith.Owns(item) && item!=smith.Visit.Options[(i+1)%3].Item.Value &&
                RoadRun(paths[13]+"J0"+i).Owns(item),"Three distinct replacements");
        }
        var general=RoadRun(paths[3]+"J00");
        CheckRemovalOrder(RoadRun(paths[4]+"J00"));
        Check(general.Deck[14]==Straggler && Battle.RankOf(general.Deck[13])==CardRank.Di,"General recruitment");
        Check(RoadRun(paths[3]+"J02C0XR0X").Fight.Morale==-2,"Next battle penalty");
        Check(RoadRun(paths[4]+"J00J10").Deck.Count==12 && RoadRun(paths[4]+"J02J11").Deck.Count==14 &&
            RoadRun(paths[4]+"J01").Deck.Count==11,"Deck target above nine and random deletion");
        var fire=RoadRun(paths[5]+"J02");
        Check(fire.ProvisionBattles==3 && RoadRun(paths[5]+"J01").Health==80,"Fire choices");
        var armor=RoadRun(paths[6]+"J01C0XR0X");
        Check(armor.Fight.Guard==30 && armor.NextArmor==0 && armor.Fight.Hand.Count==5,"One fixed guard bonus");
        Check(RoadRun(paths[21]+"J00").Health==100 && RoadRun(paths[6]+"J02").Merit==40,"Medicine and courier");
        var sage=RoadRun(paths[7]+"J02C0XR2X");
        Check(sage.Health==85 && sage.Fight.HealthLimit==85 && sage.Fight.Hand.Count==6,"Opening draw");
        sage=RoadRun(paths[7]+"J00C0XR2X");
        Check(sage.Fight.Morale==2 && sage.Fight.FormationBonus==-1,"Sage tradeoff");
        var ruins=RoadRun(paths[8]+"J00");
        Check(ruins.Deck[13]==Nightmare && ruins.Equipment.Count==1,"Ruins");
        Check(RoadRun(paths[20]+"J00").Supplies.Count==2 && !RunAction.TryRead(paths[9]+"J00",out _,out _),"Two bag slots required");
        var zhao=RoadRun(paths[10]+"J00C0XR0X");
        Check(zhao.Act==2 && zhao.StratagemAccepted==false && zhao.Owns(Treasure.ZhaoToken),"Survivors after Lian Po");
        var g=zhao.Fight;
        g.Hand.Clear();
        g.Deck.Clear();
        g.Deck.Add(Strike); g.Deck.Add(Straggler); g.Deck.Add(Nightmare);
        int morale=g.Morale,guard=g.Guard;
        g.Draw(1);
        Check(g.Health==27 && g.Hand.Count==3 && g.ZhaoTokenUsed && g.Guard==guard+50 &&
            g.Morale==morale-1 && !g.Play(0) && !g.Play(1),"Nightmare, token and straggler");
        g.DiscardAt(1);
        g.Deck.Add(Nightmare); g.Draw(1);
        Check(g.Morale==morale && g.Health==24 && g.Guard==guard+50,"Token once per battle");
        Check(RoadRun(paths[17]).Deck[13]==United && RoadRun(paths[10]+"J02").Health==60,"Special card or heal");
        g=new Battle(1);
        g.Hand.Clear(); g.Hand.Add(United);
        Check(g.Play(0) && g.Guard==30 && g.FormationBonus==2 && g.Exhausted.Contains(United),"United resolves before formation");
        g.Hand.Clear(); g.Hand.Add(QuickStep); g.Deck.Add(Nightmare);
        int life=g.Health;
        Check(g.ChoiceCards(0)[0]==Nightmare && g.Health==life && g.Deck[g.Deck.Count-1]==Nightmare,"Preview is harmless");
        Check(g.Play(0,discardIndex:1) && g.Health==life-3,"Discard does not cancel draw damage");
        Console.WriteLine("PASS SC55 road events, all branches, replays, invalid targets, combat and old versions");
    }

    static Battle Encounter(Room room,Func<Battle,bool> match)
    {
        for(int seed=0;seed<2000;seed++) {
            var fight=new Battle(seed,Campaign.Version,new RunRandom(seed),new System.Text.StringBuilder(),room,1);
            if(match(fight)) return fight;
        }
        throw new Exception("Encounter not found in "+room);
    }

    static void EncounterOrders()
    {
        var g=Encounter(Room.Skirmish,b=>b.Boss.Order==EnemyOrder.WindUp);
        Check(g.Boss.Name=="斥候" && g.Incoming==0 && g.Boss.Forecast==20,"Scout winds up at base ten");
        Play(g,Thunder);
        Next(g);
        Check(g.Round==1 && g.Incoming==0 && g.Boss.Order==EnemyOrder.WindUp,"Extra turn preserves windup");
        Next(g);
        Check(g.Incoming==20 && g.Boss.Order==EnemyOrder.Heavy,"Scout doubled strike");
        Play(g,Doubt,g.Boss);
        Next(g);
        Check(g.Incoming==20 && g.Health==100,"Doubt delays heavy");
        Next(g);
        Check(g.Health==80,"One heavy hit");

        g=Encounter(Room.Elite,b=>b.Boss.IsBear);
        Next(g);
        Check(g.Stunned && g.Health==80 && g.Incoming==0 && g.Boss.Forecast==40,"Bear swipe and preparation");
        Next(g);
        Check(!g.Stunned && g.Incoming==40,"Bear heavy");
        Next(g);
        Check(!g.Stunned && g.Health==40 && g.Boss.Order==EnemyOrder.Rest && g.Incoming==0,"Heavy does not stun");
        Next(g);
        Check(g.Boss.Intent=="熊掌 20","Bear loop");

        g=Encounter(Room.Elite,b=>b.Boss.Order==EnemyOrder.Claw);
        Check(g.Incoming==20 && g.Boss.Strikes==2,"Tiger claws");
        g.ResolveContact();
        Check(g.Health==90 && g.BetweenAttacks,"Claw first contact");
        g.ResolveContact();
        Check(g.Health==80 && Copies(g,Wound)==0 && g.Round==2,"Claws do not wound");
        g=Encounter(Room.Elite,b=>b.Boss.Order==EnemyOrder.Hide);
        Next(g);
        Check(g.Boss.Evading && g.Boss.Order!=EnemyOrder.Hide && g.Health==100,"One dodge after hiding");
        int hp=g.Boss.Health;
        Play(g,Strike,g.Boss);
        Check(!g.Boss.Evading && g.Boss.Health==hp,"First hit evaded");
        Play(g,Strike,g.Boss);
        Check(g.Boss.Health==hp-20,"Only one dodge");

        g=Encounter(Room.Skirmish,b=>b.Center.Order==EnemyOrder.Parry);
        g.Center.Guard=100;
        Play(g,Strike,g.Center);
        Play(g,Strike,g.Center);
        Play(g,Strike,g.Center);
        Check(g.Health==80 && !g.Center.Attacking,"Parry cap and no regular attack");
        Next(g);
        Check(g.Center.Order!=EnemyOrder.Parry,"No consecutive parries");
        g=Encounter(Room.Elite,b=>b.Center.Order==EnemyOrder.Parry);
        g.Center.Morale=8;
        Play(g,Guard);
        Check(g.Guard==20,"Current guard starts at twenty before bandit parry");
        Play(g,Strike,g.Center);
        Check(g.Health==100 && g.Guard==10,"Guard blocks ten even with high bandit morale");

        g=Encounter(Room.Elite,b=>b.Enemies[1].Covering);
        Play(g,Strike,g.Center);
        Check(g.Enemies[1].Health==10 && g.Center.Health==30,"Cover redirects one hit");
        Play(g,Strike,g.Center);
        Play(g,Strike,g.Center);
        Check(!g.Enemies[1].Alive && g.Center.Health==10,"Cover ceases when defeated");
        g=Encounter(Room.Elite,b=>b.Center.Order==EnemyOrder.Brace);
        Next(g);
        Check(g.Center.Guard==20 && g.Center.Order!=EnemyOrder.Brace,"Brace grants guard and cannot repeat");
        Next(g);
        Check(g.Center.Guard==0,"Guard expires");
        g=Encounter(Room.Elite,b=>{
            if(b.Boss.Name!="先锋") return false;
            b.Center.Health=10;
            b.Boss.Health=50;
            return b.Enemies[2].Order==EnemyOrder.Heal;
        });
        Check(g.Enemies[2].HealTarget==g.Center,"Lowest relative life");
        g.Center.Health=30;
        g.Boss.Health=g.Boss.MaxHealth;
        Check(g.Enemies[2].Damage==10,"Fallback attack without injuries");
        g.Boss.Health-=5;
        Next(g);
        Check(g.Boss.Health==g.Boss.MaxHealth && g.Enemies[2].Order!=EnemyOrder.Heal,"Healing capped at maximum");

        g=Encounter(Room.Skirmish,b=>b.WolfPack && b.FullRanks);
        Play(g,Strike,g.Center);
        Play(g,Strike,g.Center);
        Check(g.Incoming==40 && g.Enemies[1].Intent=="扑击 20","Pounce after ally death");
        Next(g);
        Play(g,Strike,g.Enemies[1]);
        Play(g,Strike,g.Enemies[1]);
        Check(g.Enemies[2].Damage==10,"Pounce only once per wolf");
        g=Encounter(Room.Elite,b=>b.WolfPack && !b.Enemies[1].Alive && !b.Enemies[2].Alive);
        Next(g);
        Check(g.Health==90 && g.Incoming==40,"Reinforcement starts next round");
        Next(g);
        Check(g.Boss.Hunting && g.Incoming==40,"Hunt replaces wolf king strike");
        Play(g,Strike,g.Center);
        Play(g,Strike,g.Center);
        Check(g.Incoming==30 && g.Enemies[1].Intent=="扑击 20+10","Only the first hunt strike pounces");
        Next(g);
        Check(g.Health==20 && g.Round==4,"Resolve both hunt contacts");

        foreach(string code in new[]{"SC56-18-Q1XR0X","SC56-4-Q1XR0X","SC56-16-Q1XR0X"}) {
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var first),"Open SC56 encounter");
            var original=first.Fight;
            if(first.Seed==18) Check(original.Boss.Order==EnemyOrder.WindUp,"Scout windup fixture");
            if(first.Seed==4) Check(original.Enemies[(int)Slot.Right].Order==EnemyOrder.Parry,"Bandit parry fixture");
            if(first.Seed==16) Check(original.WolfPack,"Wolf fixture");
            for(int i=0;i<4 && original.State==Phase.Command;i++) {
                foreach(var enemy in original.Enemies) if(enemy.HasOrders) {
                    string forecast=enemy.ForecastText;
                    Check(forecast==enemy.ForecastText,"Read-only forecast");
                }
                original.EndRound();
                Check(RunAction.TryRead(first.ReplayCode,out _,out _,out _,out _,out var replay) &&
                    replay.Fight.Health==original.Health && replay.Fight.Incoming==original.Incoming,"Replay and takeover after scouting");
                foreach(var enemy in original.Enemies)
                    Check(replay.Fight.Enemies[(int)enemy.Slot].Intent==enemy.Intent,"Recorded encounter orders");
            }
        }

        for(int seed=0;seed<300;seed++) foreach(var room in new[]{Room.Skirmish,Room.Elite,Room.Boss}) {
            var old=new Battle(seed,"SC55",new RunRandom(seed),new System.Text.StringBuilder(),room,1);
            // Compare identical shuffle lengths on either side of the encounter-order change.
            var battle=new Battle(seed,"SC56",new RunRandom(seed),new System.Text.StringBuilder(),room,1);
            foreach(var enemy in battle.Enemies) {
                var prior=old.Enemies[(int)enemy.Slot];
                Check(!prior.HasOrders && prior.Name==enemy.Name && prior.Health==enemy.Health,"Legacy formation preserved");
                if(room==Room.Boss || battle.Routed || battle.Marauders || battle.ThiefEncounter || battle.Bandits && enemy==battle.Boss)
                    Check(!enemy.HasOrders && prior.Intent==enemy.Intent,"Only intended roles can roll orders");
            }
            for(int i=0;i<4 && battle.State==Phase.Command;i++) {
                int expected=Math.Max(0,battle.Health-battle.Incoming);
                Next(battle);
                Check(battle.Health==expected,"Intent matches hits "+seed+" "+room+" round "+i);
            }
        }
        Console.WriteLine("PASS SC56 encounter orders, activation, forecasts, damage and legacy boundaries");
    }

    static void CheckOpeningVictory(string rules)
    {
        // Seed 3795 skips optional rewards. Its complete action log works in both pools.
        string code=System.IO.File.ReadAllText("Tests/RandomOpeningReplay.txt").Trim();
        if(Campaign.HasCardProgress(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictory"+rules+".txt").Trim();
        else if(Campaign.HasPairedRescues(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictorySC97.txt").Trim().Replace("SC97-",rules+"-");
        else if(Campaign.HasRelics(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictorySC94.txt").Trim().Replace("SC94-",rules+"-");
        else if(Campaign.HasSchoolBridges(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictorySC93.txt").Trim().Replace("SC93-",rules+"-");
        else if(Campaign.HasPriorityConsequences(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictorySC87.txt").Trim().Replace("SC87-",rules+"-");
        else if(Campaign.HasEliteGuarantee(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictorySC86.txt").Trim();
        else if(Campaign.HasSevenChargesReward(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictorySC78.txt").Trim().Replace("SC78-",rules+"-");
        else if(Campaign.HasYiling(rules)) code=System.IO.File.ReadAllText("Tests/ChapterVictorySC75.txt").Trim().Replace("SC75-",rules+"-");
        else if(rules=="SC74") code=System.IO.File.ReadAllText("Tests/ChapterVictorySC74.txt").Trim();
        else if(rules=="SC73") code=System.IO.File.ReadAllText("Tests/ChapterVictorySC73.txt").Trim();
        else if(rules=="SC72")
            code=System.IO.File.ReadAllText("Tests/ChapterVictorySC72.txt").Trim();
        else if(Campaign.HasRouteChoices(rules))
            code=System.IO.File.ReadAllText("Tests/ChapterVictorySC70.txt").Trim().Replace("SC70-",rules+"-");
        else if(Campaign.HasChapterTiers(rules))
            code=System.IO.File.ReadAllText("Tests/ChapterVictorySC69.txt").Trim().Replace("SC69-",rules+"-");
        else if(Campaign.HasEncounterPacing(rules))
            code=System.IO.File.ReadAllText("Tests/ChapterVictorySC65.txt").Trim().Replace("SC65-",rules+"-");
        else if(Campaign.HasChapterEncounters(rules))
            code=System.IO.File.ReadAllText(Campaign.HasSkirmishPools(rules) ?
                "Tests/ChapterVictorySC62.txt" : "Tests/ChapterVictorySC61.txt").Trim().Replace("SC62-",rules+"-");
        else if(Campaign.OmitsScoutCard(rules)) code=rules+code.Substring(4);
        Check(RunAction.TryRead(code,out _,out _,out _,out _,out var victory) &&
            victory.Complete && victory.RulesVersion==rules && victory.ReplayCode==code,rules+" three-act replay");
    }

    static void BenefitTracking()
    {
        int total=0;
        foreach(Card card in Enum.GetValues(typeof(Card))) {
            if(!Battle.IsAbility(card)) continue;
            var battle=new Battle(2);
            Play(battle,card);
            Check(battle.TacticCount==1 && battle.PlayedTactic(0)==(card,1),"Resolved tactic "+card);
            total++;
        }
        Check(total==45 && !Battle.IsAbility(Scout),"All professions plus event tactics");
        var game=new Battle(3);
        game.Hand.Add(LoneStand);
        Check(game.Commit(game.Hand.Count-1) && game.TacticCount==0,"No icon before resolution");
        game.Resolve();
        Play(game,UnityRide);
        Play(game,LoneStand);
        Check(game.TacticCount==2 && game.TacticPlays==3 && game.LastTacticIndex==0 &&
            game.PlayedTactic(0)==(LoneStand,2) && game.PlayedTactic(1)==(UnityRide,1) && game.SoloBonus==60,"Stable order and total bonus");
        game.Riders.Add(new Rider{Life=10});
        Check(game.SoloBonus==0 && game.TacticCount==2,"Inactive tactics remain visible");
        game.Riders.Clear();
        Next(game);
        Check(game.SoloBonus==60 && game.TacticCount==2 && new Battle(3).TacticCount==0,"Battle lifetime");
        Console.WriteLine("PASS "+total+" tactics, contact, stacks and battle lifetime");
    }

    static void ScoutRemoval()
    {
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Shield,StarterSet.Archer}) {
            var live=new Campaign(1,Campaign.Version,0,set);
            Check(!live.RegularCards().Contains(Scout) && !System.Linq.Enumerable.Contains(live.Deck,Scout),"No Scout in current "+set);
            var before=new Campaign(1,"SC57",0,set).RegularCards();
            var now=new Campaign(1,"SC89",0,set);
            var cards=now.RegularCards();
            Check(before.Remove(Scout) && !cards.Contains(Scout) && !System.Linq.Enumerable.Contains(now.Deck,Scout)
                && System.Linq.Enumerable.SequenceEqual(before,cards),"Only Scout leaves the shared pool for "+set);
            if(set==StarterSet.Archer) Check(cards.Contains(ScoutPath),"Keep the separate archer draw tactic");
        }
        CheckOpeningVictory("SC57");
        CheckOpeningVictory("SC58");
        Console.WriteLine("PASS Scout removal across all four professions and SC57/58 replays");
    }

    static void CheckPoolFormation(Campaign run)
    {
        var f=run.Fight;
        int n=run.SkirmishesThisAct, count=0;
        foreach(var unit in f.Enemies) if(unit.Alive) count++;
        var expected=n<=2 ? SkirmishTier.Easy : n<=4 || run.Row<8 ? SkirmishTier.Standard : SkirmishTier.Advanced;
        Check(run.Act==1 && run.Current==Room.Skirmish && n>0 && run.CurrentSkirmishTier==expected,
            "Tier of actual small battle "+n+" at "+run.Row);
        if(f.TutorialWolf) {
            Check(n==1 && count==1 && f.Center.Health==30,"Tutorial counts as one ordinary battle");
        } else if(f.ZhaoVanguard) {
            Check(run.Changping && run.Row>=5 && n>=3 && count==(expected==SkirmishTier.Standard ? 2 : 3),
                "Vanguard timing and strength");
        } else if(f.Special==Shachang.Encounter.None) {
            bool valid=expected==SkirmishTier.Easy ? (f.Routed && count==1 || f.WolfPack && count==2) :
                expected==SkirmishTier.Standard ? ((f.Routed || f.Bandits) && count==2 || f.WolfPack && (count==2 || count==3)) :
                (f.Routed && count==2 || f.WolfPack && count==3 || f.Bandits && (count==2 || count==3) ||
                    f.Marauders && count==3 || f.ThiefEncounter && count==2 && f.Center.Health==40 && f.Boss.Health==60);
            Check(valid,"Common formation "+run.ReplayCode);
        }
    }

    static Campaign CheckRoomCounts(string code)
    {
        // Inspect actual R actions, including question marks after they resolve.
        // The expected count must not come from the tier picker under test.
        int act=0,count=0;
        bool seenSpecial=false;
        Campaign run=null;
        for(int pos=code.IndexOf('R');pos>=0;pos=code.IndexOf('R',pos+3)) {
            run=RoadRun(code.Substring(0,pos+3));
            if(act!=run.Act) { act=run.Act; count=0; seenSpecial=false; }
            if(run.Current==Room.Skirmish) {
                count++;
                seenSpecial|=run.Fight.Special!=Army.None;
                Check(count<3 || seenSpecial,"Chapter skirmish guaranteed by the third visit");
            }
            Check(run.SkirmishesThisAct==count,"Only small battles increment the per-act counter");
            if(act==1 && run.Current==Room.Skirmish) CheckPoolFormation(run);
            else Check(run.CurrentSkirmishTier==SkirmishTier.None,"No tier for other rooms and later acts");
        }
        return run;
    }

    static void CheckChapterPoolVisits()
    {
        // Replay the path up to every chapter formation, including the three
        // later-only chapters. An elite must never advance the small-battle tier.
        var small=new System.Collections.Generic.HashSet<Army> {
            Army.ZhaoScout,Army.ZhaoCharge,Army.Border,Army.ZhaoAmbush,Army.Nomad,Army.HorseBow,
            Army.Cao,Army.Navy,Army.WeiScout,Army.Supplies,Army.Decoy,Army.Mountain,
            Army.Jin,Army.Archers,Army.Oirat,Army.Raiders,Army.Spears,Army.Guns,Army.FerryScout,Army.MarshRiders,Army.RiverPatrol,Army.RiverChain,Army.WuChase,Army.Torch
        };
        var seen=new System.Collections.Generic.HashSet<Army>();
        foreach(var line in System.IO.File.ReadAllLines("Tests/ChapterEncounters.txt")) {
            var pair=line.Split(' ');
            var run=CheckRoomCounts(pair[1]);
            var army=run.Fight.Special;
            Check(army!=Army.None && army.ToString()==pair[0] && seen.Add(army),"Chapter pool replay "+pair[0]);
            Check(run.Current==(small.Contains(army) ? Room.Skirmish : Room.Elite),"Room type for "+army);
            if(army==Army.Navy) Check(run.Xiangfan && run.Row>=8,"Navy only from step eight in Xiangfan");
        }
        Check(seen.Count==Enum.GetValues(typeof(Army)).Length-1,"Every chapter army has a pool replay");
        Console.WriteLine($"PASS {small.Count} chapter skirmishes and {seen.Count-small.Count} elites counted separately");
    }

    static void CheckCharges(string code,int wing,bool delay)
    {
        var f=RoadRun(code).Fight;
        Check(f.StaggeredCharges && f.FullRanks==(wing==0),"Vanguard formation");
        f.Bag.Clear();
        for(int turn=1;turn<=8;turn++) {
            if(turn==3 && delay) f.Center.Doubt=true;
            int offset=turn-(delay ? 4 : 3);
            int slot=offset<0 ? -1 : offset%3==0 ? 0 : wing==0 ? offset%3 : offset%3==1 ? wing : -1;
            int incoming=slot<0 ? 0 : 80;
            Check(f.Round==turn && f.Incoming==incoming,"Vanguard damage forecast at "+turn+" "+code);
            for(int i=0;i<3;i++) {
                var e=f.Enemies[i];
                Check(e.Attacking==(i==slot),"One scheduled charge");
                if(i==slot) Check(e.ChargeDistance==4 && e.Intent.Contains("本轮冲锋 80"),"Charge intent");
                if(turn==2 && e.Alive) Check(e.ChargeDistance==(i==0 ? 2 : 0),"Stagger setup");
            }
            if(turn==1) {
                f.Hand.Clear(); f.Hand.Add(Thunder);
                Check(f.Play(0),"Extra turn");
                f.EndRound();
                Check(f.Round==1 && f.Center.ChargeDistance==0 && f.Center.ChargeRound==3,"No extra enemy action");
            }
            if(incoming>0) {
                for(int i=0;i<2;i++) Check(f.AddKit(Kit.Prepared) && f.UseKit(0),"Protect charge test");
                f.Hand.Clear(); f.Hand.Add(Guard);
                Check(f.Play(0) && f.Guard>=80,"Block charge");
            }
            int life=f.Health,contacts=0;
            do {
                if(f.NextAttacker?.Attacking==true) {
                    Check((int)f.NextAttacker.Slot==slot,"Forecast matches attacker");
                    contacts++;
                }
                f.ResolveContact();
            } while(f.BetweenAttacks);
            Check(f.Health==life && contacts==(slot<0 ? 0 : 1),"No unseen hits or double charges");
        }
    }

    static string EncounterKey(Battle f) => f.Special!=Army.None ? f.Special.ToString() :
        f.WolfPack || f.Boss.IsWolf ? "wolf" : f.Bandits ? "bandit" : f.ThiefEncounter ? "thief" :
        f.Routed ? "routed" : f.Marauders ? "marauder" : f.Boss.IsTiger ? "tiger" : f.Boss.IsBear ? "bear" : "other";

    static void EncounterPacing()
    {
        var openings=new System.Collections.Generic.HashSet<Campaign.Chapter>();
        int branches=0,elites=0;
        for(int seed=0;seed<10000;seed++) {
            var r=new Campaign(seed,"SC65");
            openings.Add(r.Chapters[0]);
            var map=r.Map;
            if(seed<500) CheckRoutes(map);
            if(r.Xiangfan) CheckXiangfanRoutes(map);
            for(int row=1;row<RouteMap.Steps;row++) {
                if(row<=4 && map.Width(row)==4) branches++;
                for(int col=0;col<map.Width(row);col++) {
                    if(row==1) Check(map.At(row,col)==Room.Skirmish,"Keep all entrances");
                    if(map.At(row,col)!=Room.Elite) continue;
                    Check(row>=5,"Early elite "+seed);
                    if(row==5) elites++;
                }
            }
        }
        Check(openings.Count==6 && branches>0 && elites>0,"All openings, branches and row five");
        foreach(int act in new[]{1,2,3}) foreach(int row in new[]{2,4,5,14}) {
            int small=0,elite=0;
            for(int roll=0;roll<100;roll++) {
                var outcome=Campaign.MysteryOutcome(act,row,roll);
                if(outcome==Room.Skirmish) small++;
                if(outcome==Room.Elite) elite++;
            }
            Check(small==35 && elite==(act==1 ? (row<=4 ? 0 : 10) : act==2 ? 15 : 20),"Mystery percentages");
        }
        // Interleave the two types. A special encounter resets the exclusion
        // only for its own type. No drawing until an acceptable result is found.
        int checksByType=0;
        foreach(Campaign.Chapter chapter in Enum.GetValues(typeof(Campaign.Chapter))) {
            var run=new Campaign(23,"SC65");
            ((System.Collections.Generic.List<Campaign.Chapter>)run.Chapters)[0]=chapter;
            var random=new RunRandom(137);
            string[] last=new string[2];
            for(int i=0;i<400;i++) {
                int type=i%2;
                var f=new Battle(23,"SC65",random,new System.Text.StringBuilder(),type==0 ? Room.Skirmish : Room.Elite,1,run);
                string key=EncounterKey(f);
                Check(key!=last[type],"Repeated "+key+" in "+chapter);
                last[type]=key;
                checksByType++;
            }
        }
        int commonAfterTutorial=0;
        for(int seed=0;seed<128;seed++) {
            var run=new Campaign(seed,"SC65",0,StarterSet.Cavalry,true);
            if(run.Council) Check(run.Decide(2) && run.Continue(),"Resolve council");
            Check(run.Enter(0) && run.Fight.Play(3) && run.Fight.Play(3,run.Fight.Center) && run.Continue(),"Tutorial");
            for(int col=0;col<run.Map.Width(2);col++) {
                if(!run.CanEnter(col) || run.Map.At(2,col)!=Room.Skirmish) continue;
                Check(run.Enter(col) && !run.Fight.WolfPack,"No wolves immediately after tutorial");
                if(run.Fight.Special==Army.None) {
                    Check(run.Fight.Routed,"Only routed soldiers remain in the easy pool");
                    commonAfterTutorial++;
                }
                break;
            }
        }
        Check(commonAfterTutorial>0,"Tested common skirmishes after tutorial");
        var rng=new RunRandom(38);
        foreach(var tier in new[]{SkirmishTier.Easy,SkirmishTier.Standard,SkirmishTier.Advanced}) {
            int prior=0;
            for(int i=0;i<3000;i++) {
                var draw=SkirmishPools.Draw(tier,rng,prior);
                Check(draw.group!=prior,"Repeated common group across different unit counts");
                prior=draw.group;
            }
        }
        var cases=new System.Collections.Generic.Dictionary<string,string>();
        foreach(var line in System.IO.File.ReadAllLines("Tests/EncounterPacing.txt")) {
            var pair=line.Split(' ');
            cases.Add(pair[0],pair[1]);
            var run=RoadRun(pair[1]);
            switch(pair[0]) {
                case "firstHint": case "laterHint":
                    string hint=run.MysteryHint;
                    Check(run.OnMap && hint.Contains(pair[0]=="firstHint"?"首次":"10%") && run.MysteryHint==hint,"Map preview");
                    break;
                case "story": Check(run.AwaitingDecision && run.Xiangfan,"Story is not an ordinary mystery"); break;
                case "firstMystery1": case "firstMystery2": case "earlyMysteryMystery":
                    Check(run.AwaitingVisit && run.Act==(pair[0]=="firstMystery2"?2:1),"Guaranteed event or early event"); break;
                case "earlyMysterySkirmish": Check(run.Current==Room.Skirmish && run.Row<5,"Second mystery small fight"); break;
                case "elite5": Check(run.Current==Room.Elite && run.Row==5,"First possible elite"); break;
                case "hidden1": case "hidden2":
                    Check(run.Map.At(run.Row,run.Column(run.Row))==Room.Mystery && run.Current==Room.Elite,"Later hidden elite"); break;
                case "chargeRound3": Check(run.Fight.Incoming==80,"Preview one charge"); break;
            }
        }
        CheckCharges(cases["wingL"],1,false);
        CheckCharges(cases["wingR"],2,false);
        CheckCharges(cases["charge-Advanced"],0,false);
        CheckCharges(cases["charge-Advanced"],0,true);
        var broken=RoadRun(cases["chargeRound3"]).Fight;
        broken.Center.Health=0;
        Check(broken.Incoming==0 && broken.Enemies[1].Forecast==80,"Killing center does not advance wings");
        var victory=System.IO.File.ReadAllText("Tests/ChapterVictorySC65.txt").Trim();
        Check(RoadRun(victory).Complete && CheckRoomCounts(victory).Act==3,"SC65 victory");
        CheckOpeningVictory("SC64");
        Console.WriteLine($"PASS 10000 maps, {branches} early forks, {elites} step-five elites, {checksByType} mixed fights, {cases.Count} replays, charges and victory");
    }

    static bool CampAfter(RouteMap map,int row,int col,int steps)
    {
        if(steps==0) return false;
        for(int j=0;j<map.Width(row+1);j++) if(map.Linked(row,col,j) &&
            (map.At(row+1,j)==Room.Training || CampAfter(map,row+1,j,steps-1))) return true;
        return false;
    }

    static void RouteChoices()
    {
        const int samples=3000;
        int prior=0, permutations=0;
        for(int act=1;act<=3;act++) {
            int elites=0, recovery=0, oldElite=0, oldRecovery=0, changes=0, earliest=0;
            var orders=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<samples;seed++) {
                int initial=elites;
                bool story=seed%3==0;
                var map=new RouteMap(new RunRandom(seed),"SC70",act,story);
                var old=new RouteMap(new RunRandom(seed),"SC69",act,story);
                CheckRoutes(map);
                if(story) CheckXiangfanRoutes(map);
                Check(map.Width(1)==3 && map.Entrance(0)!=map.Entrance(1) &&
                    map.Entrance(1)!=map.Entrance(2) && map.Entrance(0)!=map.Entrance(2),"Three different lanes");
                orders.Add(map.Entrance(0).ToString()+map.Entrance(1));
                // Carry the intersection of decision bands seen on EVERY path to
                // this node, including branches that change lanes on their way.
                var covered=new int[RouteMap.Steps+1,RouteMap.Columns];
                for(int r=1;r<=RouteMap.Steps;r++) for(int c=0;c<map.Width(r);c++) covered[r,c]=3;
                for(int r=1;r<RouteMap.Steps;r++) {
                    for(int c=0;c<old.Width(r);c++) if(old.At(r,c)==Room.Elite) {
                        oldElite++;
                        if(CampAfter(old,r,c,2)) oldRecovery++;
                    }
                    for(int c=0;c<map.Width(r);c++) {
                        var type=map.At(r,c);
                        if(act==1) {
                            Check(r>1 || type==Room.Skirmish,"Keep opening skirmishes");
                            Check(r>=4 || type!=Room.Quartermaster,"No early shops");
                            Check(r>=5 || type!=Room.Elite,"No early elites");
                            if(r==4 && type==Room.Quartermaster) earliest++;
                        }
                        if(type==Room.Elite) {
                            elites++;
                            if(CampAfter(map,r,c,2)) recovery++;
                            Check(act!=1 || map.CanAvoidElite(r,c),"No forced elite chain");
                        }
                        int mask=0, options=0, special=0;
                        for(int j=0;j<map.Width(r+1);j++) if(map.Linked(r,c,j)) {
                            var next=map.At(r+1,j);
                            Check(type!=next || type!=Room.Training && type!=Room.Quartermaster,"No repeated support");
                            int bit=1<<(int)next;
                            Check((mask&bit)==0,"No duplicate exits from a room");
                            mask|=bit;
                            options++;
                            if(next==Room.Training || next==Room.Quartermaster || next==Room.Elite) special++;
                        }
                        if(options>1) changes++;
                        int bands=covered[r,c];
                        if(special>=2) bands|=r>=4 && r<=6?1:r>=8 && r<=10?2:0;
                        for(int j=0;j<map.Width(r+1);j++) if(map.Linked(r,c,j)) covered[r+1,j]&=bands;
                    }
                }
                Check(covered[RouteMap.Steps,0]==3,"Both decision bands on all routes");
                Check(elites-initial==3*act+3,"Elite density per map");
            }
            Check(orders.Count==6 && (act>1 || earliest>0),"Random order and fourth-step shops");
            Check(elites>prior && (long)recovery*oldElite>(long)oldRecovery*elites,"More elites per act and better access to camps");
            prior=elites;
            permutations+=orders.Count;
            Console.WriteLine($"Act {act}: {samples} maps, {elites} elite nodes, camp in 2 steps {recovery*100.0/elites:F1}% (SC69 {oldRecovery*100.0/oldElite:F1}%), {changes} forks, {earliest} step-four shops");
        }
        foreach(string line in System.IO.File.ReadAllLines("Tests/RouteMysteriesSC70.txt")) {
            var pair=line.Split(' ');
            var r=RoadRun(pair[1].Substring(0,pair[1].Length-3));
            int col=pair[1][pair[1].Length-2]-'0';
            bool normal=pair[0]=="normal";
            Check(r.Act==1 && r.Row>=4 && r.Map.At(r.Row+1,col)==Room.Mystery &&
                r.MysteryHint.Contains(normal?"大战 10%":"大战 0%"),"Correct hidden odds "+pair[0]);
            if(pair[0]=="before") Check(!r.Map.CanAvoidElite(r.Row+1,col),"Only elite exits");
            if(pair[0]=="after") Check(r.Current==Room.Elite,"After a resolved elite");
            Check(r.Enter(col) && (r.Current==Room.Elite)==normal && r.ReplayCode==pair[1],
                "Hidden elite protection and ordinary risk "+pair[0]);
        }
        CheckOpeningVictory("SC70");
        Console.WriteLine($"PASS SC70 {samples*3} maps, {permutations} lane permutations, all paths and victory");
    }

    static void BattleReviews()
    {
        int count=0,acts=0;
        foreach(var job in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Shield,StarterSet.Archer}) {
            int before=count;
            for(int seed=0;seed<50 && count-before<5;seed++) {
                var r=new Campaign(seed,"SC69",15,job,seed==0 && job==StarterSet.Cavalry,true);
                if(r.Council) { r.Decide(2); r.Continue(); }
                if(!r.Enter(0) || r.Fight==null) continue;
                string start=r.ReplayCode;
                Check(!BattleReview.TryOpen(BattleReview.Pack(start),out _),"No live run as review");
                string hand=string.Join(",",r.Fight.Hand), deck=string.Join(",",r.Fight.Deck);
                for(int i=0;i<30 && r.Fight.State==Phase.Command;i++) r.Fight.EndRound();
                if(r.Fight.State!=Phase.Overrun) continue;
                string token=BattleReview.Pack(r.ReplayCode);
                Check(BattleReview.TryOpen(token,out var result) && result.ReplayCode==r.ReplayCode &&
                    result.Fight.FatalSource!=null && result.Fight.LifeLost>=result.Fight.FatalLoss &&
                    result.Fight.FatalLoss>0,"Valid defeat and fatal loss");
                Check(BattleReview.TryRestart(result,out var fresh,out var actions) &&
                    fresh.ReplayCode==start && string.Join(",",fresh.Fight.Hand)==hand &&
                    string.Join(",",fresh.Fight.Deck)==deck && fresh.Profession==r.Profession &&
                    fresh.TutorialRun==r.TutorialRun && fresh.MemorialUnlocked && fresh.ShopUnlocks==15,
                    "Resume only same battle, loadout, deck order and opening");
                foreach(var a in actions) { Check(a.Kind=='E',"Only final battle"); fresh.Fight.EndRound(); }
                Check(fresh.ReplayCode==r.ReplayCode && fresh.Fight.FatalSource==result.Fight.FatalSource &&
                    fresh.Fight.State==Phase.Overrun,"Replay defeat");
                Check(!BattleReview.TryOpen(token.Substring(0,token.Length-1),out _) &&
                    !BattleReview.TryOpen(token+".",out _) && !BattleReview.TryOpen(token+"!",out _),"Truncated and malformed");
                count++;
            }
            Check(count-before==5,"All professions");
        }
        string victory=System.IO.File.ReadAllText("Tests/ChapterVictorySC69.txt").Trim();
        var bear=RoadRun(victory.Substring(0,153));
        for(int i=0;i<7;i++) bear.Fight.EndRound();
        Check(bear.Fight.LifeLost==90 && bear.Fight.FatalLoss==30 && bear.Fight.FatalDamage==40,
            "Overkill vs life lost "+bear.Fight.FatalDamage);
        Check(BattleReview.Pack(bear.ReplayCode)=="BR1_SC69-399-.Q1XzPGyKFyAGAyADFyFPyKI3zFByFBFyPRAyUH3z.J013z3z.J033zKEyyyyyyy",
            "Keep BR1 links stable");
        Check(!BattleReview.TryOpen(BattleReview.Pack(victory),out _) &&
            !BattleReview.TryOpen("BR1_SC69-1-"+new string('A',6000),out _) &&
            !BattleReview.TryOpen("BR1_SC999-1-A",out _),"Reject wins, expansion overflow, versions");
        for(int i=9;i<victory.Length;i+=3) {
            if(victory[i]!='R') continue;
            string prefix=victory.Substring(0,i+3);
            var run=RoadRun(prefix);
            if(run.Fight==null) continue;
            int life=run.Health;
            for(int n=0;n<30 && run.Fight.State==Phase.Command;n++) run.Fight.EndRound();
            if(run.Fight.State!=Phase.Overrun) continue;
            string token=BattleReview.Pack(run.ReplayCode);
            Check(token.Length<=BattleReview.CardLimit && BattleReview.TryOpen(token,out var original) &&
                BattleReview.TryRestart(original,out var start,out _) && start.ReplayCode==prefix &&
                start.Health==life && start.Step==run.Step && start.Act==run.Act,"Late battle restored");
            acts|=1<<(run.Act-1);
            count++;
        }
        Check(acts==7,"All acts");
        Console.WriteLine("PASS battle review: "+count+" defeats, 4 professions, 3 acts and malformed codes");
    }

    static void ChapterTiers()
    {
        int maps=0, battles=0;
        foreach(string line in System.IO.File.ReadAllLines("Tests/ChapterTiers.txt")) {
            var pair=line.Split(' ');
            var key=pair[0].Split('-');
            string code=pair[1];
            var r=RoadRun(code);
            var f=r.Fight;
            if(key[0]=="map") {
                var before=RoadRun(code.Substring(0,code.Length-3));
                int col=r.Column(r.Row);
                var enemy=before.PursuitAt(r.Row,col);
                Check(enemy.ToString()==key[1] && before.PursuitAt(r.Row,col)==enemy,"Stable forecast "+line);
                if(key.Length==3 && key[2]=="ZhaoScout")
                    Check(!before.HasPursuitMarkers && r.Map.At(r.Row,col)==Room.Skirmish && f.ZhaoScouts,
                        "Changping scouts share the skirmish icon and legend");
                else Check(enemy==Army.None ? r.Map.At(r.Row,col)==Room.Mystery &&
                    (f.ZhaoScouts || f.Special==Army.Nomad || f.Special==Army.WeiScout) :
                    r.Map.At(r.Row,col)==Room.Skirmish && enemy==f.Special,"Keep hidden pursuit secret "+line);
                Check(before.Enter(col) && before.Fight.Special==f.Special && before.ReplayCode==code &&
                    before.SkirmishesThisAct==r.SkirmishesThisAct && before.Fight.ScoutTeams==f.ScoutTeams &&
                    string.Join(",",before.Fight.Hand)==string.Join(",",f.Hand),"Forecast never consumes a draw "+line);
                maps++;
                continue;
            }
            Check(r.Act==int.Parse(key[0]) && f.Special.ToString()==key[1] &&
                r.CurrentSkirmishTier.ToString()==key[2],"Recorded chapter and tier "+line);
            if(r.Act==1) CheckPoolFormation(r);
            else Check(r.CurrentSkirmishTier==SkirmishTier.None,"No tier after first chapter");
            bool easy=key[2]=="Easy";
            if(f.ZhaoScouts) Check(f.ScoutTeams==int.Parse(key[3]),"Scout team size "+line);
            if(f.Special==Army.ZhaoAmbush || f.Special==Army.Mountain) {
                if(f.Round==1) {
                    Check(f.EncounterHint.Contains(easy?"翼有伏兵":"两翼有伏兵"),"Ambush hint");
                    f.EndRound();
                }
                Check(f.Round==2 && f.Center.Alive && (easy ? f.Enemies[1].Alive!=f.Enemies[2].Alive :
                    f.FullRanks),"Correct number of reinforcements "+line);
                if(key.Length==4) {
                    int wing=key[3]=="L"?1:2;
                    Check(f.Enemies[wing].Alive,"Correct ambush side");
                    var early=RoadRun(code.Substring(0,code.Length-3)).Fight;
                    Check(early.EncounterHint.Contains(wing==1?"左翼":"右翼"),"Correct side forecast");
                    early.ChangeMorale(10);
                    early.Hand.Clear(); early.Hand.Add(Strike);
                    Check(early.Play(0,early.Center) && early.Enemies[wing].JustSummoned &&
                        !early.Enemies[3-wing].Alive && early.Incoming==0,"Early single wing waits");
                    early.EndRound();
                    Check(early.Enemies[wing].Alive && !early.Enemies[3-wing].Alive,"No second reveal");
                }
            }
            if(f.Special==Army.WeiScout || f.Special==Army.Nomad) {
                bool wei=f.Special==Army.WeiScout;
                int last=(wei?2:3)+(easy?1:0);
                if(key.Length==4) {
                    Check(key[3]=="wait" ? f.Round==last-1 && f.Center.Intent=="准备撤离" && f.Incoming==0 :
                        f.Round==last && f.Center.Intent.StartsWith(wei?"逃跑":"射后撤"),"Intent matches timing");
                }
                // Isolate the escape timer when a recorded route arrives at low health.
                if(f.Health<=60) foreach(var unit in f.Enemies) unit.Morale=-10;
                for(int turn=f.Round;turn<last;turn++) {
                    f.EndRound();
                    Check(f.State==Phase.Command && f.Round==turn+1,"Pursuit still active "+line);
                }
                f.EndRound();
                Check(f.State==Phase.Escaped && r.Reward==0 && r.GrainRaid==wei,"Correct withdrawal "+line);
            }
            battles++;
        }
        Check(maps==4 && battles>=25,"Pursuit map and tier fixtures");
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Shield,StarterSet.Archer}) {
            for(int seed=0;seed<256;seed++) {
                var run=new Campaign(seed,"SC69",0,set);
                if(run.Council) Check(run.Decide(2) && run.Continue(),"Council before preview");
                int column=seed%3;
                var prediction=run.PursuitAt(1,column);
                Check(run.PursuitAt(2,0)==Army.None && run.SkirmishesThisAct==0 && run.Enter(column),"Only next reachable row");
                var f=run.Fight;
                Check(prediction==(f.Special==Army.WeiScout || f.Special==Army.Nomad ?
                    f.Special : Army.None),"Preview on all four professions");
                var old=RoadRun(run.ReplayCode.Replace("SC69-","SC68-")).Fight;
                Check(f.Special==old.Special && string.Join(",",old.Hand)==string.Join(",",f.Hand),"Keep chapter odds and hand");
                if(f.ZhaoScouts) Check(f.ScoutTeams==2,"Easy scouts never start as three");
            }
        }
        Check(RoadRun("SC68-38-Q1XR0X").Fight.ScoutTeams==3 && RoadRun("SC69-38-Q1XR0X").Fight.ScoutTeams==2,
            "Version-specific first skirmish");
        var tutorial=new Campaign(38,"SC69",0,StarterSet.Cavalry,true);
        Check(tutorial.PursuitAt(1,0)==Army.None && tutorial.Enter(0) && tutorial.Fight.TutorialWolf,"No tutorial pursuit");
        CheckOpeningVictory("SC69");
        Console.WriteLine($"PASS SC69 {maps} map forecasts, {battles} chapter checkpoints, 1024 openings and victory");
    }

    static void FirstActPools()
    {
        CheckChapterPoolVisits();
        // The campaign picker takes the chapter-specific share before rolling these weights.
        foreach(var tier in new[]{SkirmishTier.Easy,SkirmishTier.Standard,SkirmishTier.Advanced}) {
            var counts=new int[6];
            int three=0;
            var random=new RunRandom(61);
            for(int i=0;i<60000;i++) {
                var pick=SkirmishPools.Draw(tier,random);
                counts[pick.group]++;
                if(pick.count==3 && pick.group==(tier==SkirmishTier.Standard ? 0 : 2)) three++;
            }
            int[] weights=tier==SkirmishTier.Easy ? new[]{35,0,0,0,0,35} :
                tier==SkirmishTier.Standard ? new[]{30,0,25,0,0,20} : new[]{20,0,20,15,15,10};
            int total=System.Linq.Enumerable.Sum(weights);
            for(int i=0;i<6;i++) Check(weights[i]==0 ? counts[i]==0 : Math.Abs(counts[i]-60000*weights[i]/total)<600,
                "Relative weights "+tier+" group "+i);
            if(tier!=SkirmishTier.Easy) Check(Math.Abs(three*2-counts[tier==SkirmishTier.Standard?0:2])<600,"Two or three equally likely");
        }
        var combinations=new System.Collections.Generic.HashSet<string>();
        var first=new System.Collections.Generic.HashSet<Campaign.Chapter>();
        for(int seed=0;seed<1000;seed++) {
            var run=new Campaign(seed,Campaign.Version);
            combinations.Add(string.Join(",",run.Chapters));
            first.Add(run.Chapters[0]);
            if(run.Council) Check(run.Decide(2) && run.Continue(),"Resolve council without a skirmish");
            Check(run.SkirmishesThisAct==0 && run.Enter(seed%3) && run.SkirmishesThisAct==1,"First encounter count");
            CheckPoolFormation(run);
            // SC65 changes map draws before the first shuffle. Compare the two
            // versions on the same map-generation rules for the SC62 boundary.
            var old=new Campaign(seed,"SC64");
            if(old.Council) Check(old.Decide(2) && old.Continue(),"Legacy council");
            Check(old.Enter(seed%3),"Legacy first encounter");
            var beforeMapChange=RoadRun(old.ReplayCode);
            var previous=RoadRun(old.ReplayCode.Replace("SC64-","SC61-"));
            Check(previous.CurrentSkirmishTier==SkirmishTier.None &&
                string.Join(",",previous.Fight.Hand)==string.Join(",",beforeMapChange.Fight.Hand),"Keep pre-pool initial shuffle");
            Check(previous.Fight.Special==Shachang.Encounter.ZhaoCharge ? beforeMapChange.Fight.ZhaoScouts :
                previous.Fight.Special==beforeMapChange.Fight.Special,"Preserve chapter-specific draw except early charges");
        }
        Check(combinations.Count==(Campaign.HasYiling(Campaign.Version)?152:120),"All campaign combinations");
        var changping=new Campaign(1,"SC71");
        Check(changping.Changping && changping.Enter(0),"Changping repeat check");
        for(int i=0;i<5;i++)
            Check(changping.PickEncounter(true,20,false)!=Shachang.Encounter.ZhaoCharge,
                "A forced or repeated special cannot bring a vanguard into the first four rows");
        var coverage=new System.Collections.Generic.HashSet<string>();
        bool early=false,late=false,mystery=false,standardCharge=false,advancedCharge=false;
        var tutorial=CheckRoomCounts("SC62-20-Q2XR0XP3XP30C1XR0X");
        Check(tutorial.SkirmishesThisAct==2 && !tutorial.Fight.TutorialWolf,"One tutorial, then second skirmish");
        Check(CheckRoomCounts(System.IO.File.ReadAllText("Tests/ChapterVictorySC62.txt").Trim()).Act==3,
            "Per-act reset in a recorded victory");
        foreach(var code in System.IO.File.ReadAllLines("Tests/SkirmishPools.txt")) {
            var r=CheckRoomCounts(code);
            if(r.Fight.Special==Shachang.Encounter.None) coverage.Add(r.Chapters[0]+"/"+r.CurrentSkirmishTier);
            early|=r.Row==7 && r.SkirmishesThisAct==5;
            late|=r.Row==8 && r.SkirmishesThisAct==2;
            mystery|=r.Map.At(r.Row,r.Column(r.Row))==Room.Mystery;
            standardCharge|=r.Fight.ZhaoVanguard && r.CurrentSkirmishTier==SkirmishTier.Standard;
            advancedCharge|=r.Fight.ZhaoVanguard && r.CurrentSkirmishTier==SkirmishTier.Advanced;
        }
        foreach(var chapter in first)
            foreach(var tier in new[]{SkirmishTier.Easy,SkirmishTier.Standard,SkirmishTier.Advanced})
                Check(coverage.Contains(chapter+"/"+tier),"Missing opening chapter "+chapter+" "+tier);
        Check(early && late && mystery && standardCharge && advancedCharge,"Visit and map gates, mysteries and Zhao cavalry");
        Console.WriteLine($"PASS {combinations.Count} campaigns, {first.Count} opening chapters, {coverage.Count} chapter/tier pairs");
    }

    static void TutorialWolf()
    {
        int battles=0,changping=0,councils=0;
        for(int i=0;i<=128;i++) for(int col=0;col<3;col++) {
            int seed=i==128 ? int.MaxValue : i;
            var run=new Campaign(seed,Campaign.Version,0,StarterSet.Cavalry,true);
            if(run.Council) {
                councils++;
                Check(run.Decide(2) && run.Continue(),"Council before tutorial wolf");
            }
            if(run.Changping) {
                changping++;
                int scouts=0;
                for(int row=1;row<RouteMap.Steps;row++)
                    for(int c=0;c<run.Map.Width(row);c++) if(run.ScoutRoom(row,c)) {
                        Check(row>1 && run.Map.At(row,c)==Room.Skirmish,"Keep scouts off the tutorial row");
                        scouts++;
                    }
                Check(scouts==(run.ChapterEncounters?0:2),"SC61 draws scouts by visit, earlier rules reserve rooms");
            }
            Check(run.Enter(col),"Tutorial entrance "+col);
            var fight=run.Fight;
            Check(fight.TutorialWolf && fight.Center.IsWolf && fight.Center.Name=="野狼" &&
                fight.Center.Health==30 && fight.Center.MaxHealth==30 && fight.Incoming==10 &&
                !fight.CanAmbush && !fight.Boss.Alive && !fight.ZhaoTroops,"One wolf in the center");
            Check(string.Join(",",fight.Hand)=="Strike,Guard,Cavalry,Retreat,Charge" &&
                fight.Play(3) && fight.Play(3,fight.Center) && fight.State==Phase.Held &&
                run.Reward==20 && run.CardRewards.Count==4,"Retreat and charge for a regular skirmish reward");
            var replay=RoadRun(run.ReplayCode);
            Check(replay.Fight.TutorialWolf && replay.Fight.State==Phase.Held &&
                string.Join(",",replay.CardRewards)==string.Join(",",run.CardRewards),"Replay wolf victory");
            battles++;
        }
        Check(changping>0 && councils>0,"Cover Changping and Jieting");
        foreach(var version in new[]{"SC57","SC58","SC59"}) {
            var old=RoadRun(version+"-20-Q2XR0X").Fight;
            Check(old.Routed && !old.TutorialWolf,"Keep recorded tutorial enemy "+version);
        }
        var slow=RoadRun("SC60-20-Q2XR0X").Fight;
        int health=slow.Health;
        for(int turn=1;turn<=3;turn++) {
            slow.EndRound();
            Check(slow.Health==health-10*turn && slow.Incoming==10 && !slow.CanAmbush,"Solo wolf attacks once");
        }
        Console.WriteLine($"PASS {battles} tutorial wolf entrances including {changping} Changping and {councils} council, rewards and replays");
    }

    static void FirstMarch(int seed)
    {
        bool EnterRight(Campaign run) {
            int col=run.Map.Width(run.Row+1)-1;
            while(col>=0 && !run.CanEnter(col)) col--;
            return col>=0 && run.Enter(col);
        }
        var opening=new Campaign(seed);
        Check(EnterRight(opening),"Guided approach");
        var first=opening.Fight;
        Check(first.Grain==3 && first.Play(first.Hand.IndexOf(Retreat)) && first.Grain==2 &&
            first.Discard.Count==1 && first.Play(first.Hand.IndexOf(Charge),first.Center) &&
            first.Grain==0 && first.State==Phase.Held,"First march costs and discard");
        for(int pick=1;pick<=opening.CardRewards.Count;pick++) {
            var run=RoadRun(opening.ReplayCode);
            Check(run.Continue(pick) && EnterRight(run),"Reward and second skirmish "+pick);
            var g=run.Fight;
            Check(g.Incoming==20 && g.Play(g.Hand.IndexOf(Guard)) && g.Guard==g.Incoming &&
                g.Play(g.Hand.IndexOf(Retreat)) && g.Play(g.Hand.IndexOf(Cavalry)) && g.Grain==0 &&
                g.Discard.Count==3 && g.Deck.Count==9,"Playable defense after reward "+pick);
            g.EndRound();
            Check(g.Riders.Count==1 && g.LastRiderDamage==10 && g.Grain==3 && g.Discard.Count==5 && g.Deck.Count==4 && g.Hand.Count==5,
                "Second turn replenishment "+pick);
            Check(g.Hand.Contains(opening.CardRewards[pick-1]) && g.Play(g.Hand.IndexOf(Strike),g.Center) &&
                g.Play(g.Hand.IndexOf(Charge),g.Enemies[(int)Slot.Right]) && run.Continue() &&
                EnterRight(run) && run.AwaitingCamp,"Guided camp");
            int health=run.Health, cards=run.Deck.Count;
            var rested=RoadRun(run.ReplayCode);
            Check(rested.Rest() && rested.Health==health && rested.Continue(),"Rest at full health");
            Check(run.LeaveCamp() && !run.LeaveCamp() && run.Continue() && EnterRight(run) &&
                run.Shopping && run.Continue(),"Pass through camp and merchant");
            var replay=RoadRun(run.ReplayCode);
            Check(replay.Health==health && replay.Deck.Count==cards && replay.Row==4 && replay.OnMap,
                "Leaving camp preserves deck and health through replay");
        }
    }

    static void OpeningWorld()
    {
        string line=System.IO.File.ReadAllText("Assets/Resources/Jieting/OpeningWorlds.txt").Trim();
        Check(int.TryParse(line,out int seed) && seed>=0,"One opening world number");
        var run=new Campaign(seed);
        Check(run.Changping && run.Chapters[1]==Campaign.Chapter.Xiangfan,"Opening chapters "+line);
        FirstMarch(seed);
        for(int row=1;row<=2;row++)
            for(int i=0;i<run.Map.Width(row);i++)
                Check(run.Map.At(row,i)==Room.Skirmish,"Two opening skirmishes "+line);
        for(int col=0;col<run.Map.Width(1);col++) {
            var c=new Campaign(seed);
            Check(c.Enter(col) && !c.TutorialRun && c.ReplayCode==Campaign.Version+"-"+line+"-Q1XR"+col+"X",
                "Ordinary cavalry opening "+line);
            var g=c.Fight;
            Check(g.Routed && g.Hand.Contains(Retreat) && g.Hand.Contains(Charge) &&
                g.Play(g.Hand.IndexOf(Retreat)) && g.Play(g.Hand.IndexOf(Charge),g.Center) &&
                g.State==Phase.Held,"Natural first-turn charge "+line);
            for(int pick=0;pick<=c.CardRewards.Count;pick++) {
                var after=RoadRun(c.ReplayCode);
                Check(after.Continue(pick),"Opening reward "+line);
                for(int j=0;j<after.Map.Width(2);j++)
                    if(after.CanEnter(j)) Check(after.PursuitAt(2,j)==Army.None,"No immediate pursuit "+line);
            }
        }
    }

    static void RandomOpenings()
    {
        OpeningWorld();
        const string fixedHand="Strike,Guard,Cavalry,Retreat,Charge";
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield}) {
            var hands=new System.Collections.Generic.HashSet<string>();
            for(int seed=0;seed<64;seed++) {
                var run=new Campaign(seed,Campaign.Version,0,set);
                if(run.Council) Check(run.Decide(2) && run.Continue(),"Resolve opening council");
                Check(run.Enter(0),"Ordinary first battle");
                var fight=run.Fight;
                string hand=string.Join(",",fight.Hand);
                var prior=new Campaign(seed,"SC60",0,set);
                if(prior.Council) Check(prior.Decide(2) && prior.Continue(),"Original tutorial council");
                Check(prior.Enter(0),"Original tutorial opener");
                var previous=RoadRun(prior.ReplayCode.Replace("SC60-","SC59-")).Fight;
                var legacy=RoadRun(prior.ReplayCode).Fight;
                Check(!fight.TutorialWolf && string.Join(",",legacy.Hand)==string.Join(",",previous.Hand) &&
                    legacy.Incoming==previous.Incoming,"SC60 ordinary opener unchanged "+set);
                foreach(var enemy in legacy.Enemies) {
                    var old=previous.Enemies[(int)enemy.Slot];
                    Check(enemy.Name==old.Name && enemy.Health==old.Health,"Ordinary formation unchanged "+set);
                }
                hands.Add(hand);
                Check(fight.Hand.Count==5 && fight.Deck.Count+5==run.Deck.Count,"Draw five from current deck");
                var replay=RoadRun(run.ReplayCode);
                Check(!replay.TutorialRun && string.Join(",",replay.Fight.Hand)==hand &&
                    string.Join(",",replay.Fight.Deck)==string.Join(",",fight.Deck),"Reproduce full shuffle "+set);
                // Independently check the shuffle, including a removed starter and a new card.
                var deck=(System.Collections.Generic.List<Card>)run.Deck;
                deck.RemoveAt(0);
                deck.Add(set==StarterSet.Shield ? Unyielding : Draw);
                var expected=deck.ToArray();
                var rng=new RunRandom(seed);
                for(int i=expected.Length-1;i>0;i--) {
                    int j=rng.Next(i+1);
                    var tmp=expected[j]; expected[j]=expected[i]; expected[i]=tmp;
                }
                var next=new Battle(seed,Campaign.Version,new RunRandom(seed),new System.Text.StringBuilder(),Room.Elite,1,run);
                for(int i=0;i<5;i++) Check(next.Hand[i]==expected[expected.Length-1-i],"No reserved slot "+set);
                for(int i=0;i<next.Deck.Count;i++) Check(next.Deck[i]==expected[i],"Draw pile order "+set);
            }
            Check(hands.Count>10,"Different first hands "+set);
        }
        int secondBattles=0,newInHand=0;
        for(int seed=0;seed<64;seed++) {
            var run=new Campaign(seed,Campaign.Version,0,StarterSet.Cavalry,true);
            if(run.Council) Check(run.Decide(2) && run.Continue(),"Council before tutorial");
            Check(run.Enter(0) && run.TutorialOpening && string.Join(",",run.Fight.Hand)==fixedHand &&
                RoadRun(run.ReplayCode).TutorialOpening,"Tutorial first battle only");
            PlayFight(run.Fight,true);
            if(run.Fight.State!=Phase.Held) continue;
            int reward=0;
            while(reward<run.CardRewards.Count && Battle.IsStarter(run.CardRewards[reward])) reward++;
            if(reward==run.CardRewards.Count) continue;
            Card picked=run.CardRewards[reward];
            Check(run.Continue(reward+1),"Take new card");
            for(int col=0;col<run.Map.Width(2);col++) {
                if(!run.CanEnter(col) || run.Map.At(2,col)!=Room.Skirmish) continue;
                Check(run.Enter(col) && !run.TutorialOpening && !run.Fight.TutorialWolf &&
                    Copies(run.Fight,picked)==1,"Tutorial has ended");
                secondBattles++;
                if(run.Fight.Hand.Contains(picked)) newInHand++;
                var replay=RoadRun(run.ReplayCode);
                Check(replay.TutorialRun && !replay.TutorialOpening &&
                    string.Join(",",replay.Fight.Hand)==string.Join(",",run.Fight.Hand),"Tutorial replay into second fight");
                break;
            }
        }
        Check(newInHand>0 && newInHand<secondBattles,"Reward can enter the next opening hand");
        Check(string.Join(",",RoadRun("SC56-6-Q1XR0XP3XP30E0XP01P01P22E0XP1XP32C2XR0X").Fight.Hand)==fixedHand &&
            !RunAction.TryRead("SC56-6-Q2XR0X",out _,out _),"Previous campaign replay retains its opener");
        Check(string.Join(",",new Battle(0,"SC54S").Hand)==fixedHand &&
            string.Join(",",new Battle(0).Hand)!=string.Join(",",new Battle(1).Hand) &&
            RunAction.TryRead(new Battle(0).ReplayCode+"E0X",out _,out _),"Standalone battle shuffle");
        Console.WriteLine($"PASS four professions, first tutorial only, {newInHand}/{secondBattles} next hands with reward, replays");
    }

    static void ChapterFights()
    {
        // Scripted practice hands isolate the opposition. Campaign replays below
        // exercise real draws and room traversal without any test modifications.
        var fights=new System.Collections.Generic.Dictionary<Army,Battle>();
        foreach(Campaign.Chapter chapter in Enum.GetValues(typeof(Campaign.Chapter))) {
            // The artificial row 0 is below SC62's gate for Zhao cavalry.
            var run=new Campaign(17,chapter==Campaign.Chapter.Changping?"SC61":Campaign.Version);
            ((System.Collections.Generic.List<Campaign.Chapter>)run.Chapters)[0]=chapter;
            Check(run.PickEncounter(true,90,false)==Army.None && run.PickEncounter(false,90,false)==Army.None &&
                run.PickEncounter(true,90,false)==Army.None && run.PickEncounter(false,90,false)!=Army.None &&
                run.PickEncounter(true,90,false)!=Army.None,"Independent small and elite guarantees "+chapter);
            var previous=Army.None;
            for(int i=0;i<80;i++) {
                var room=i<40 ? Room.Skirmish : Room.Elite;
                var fight=new Battle(i,run.RulesVersion,new RunRandom(i),new System.Text.StringBuilder(),room,1,run);
                var army=fight.Special;
                Check(army==Army.None || army!=previous,"No consecutive army "+army);
                previous=army;
                if(army==Army.None) continue;
                Check((room==Room.Skirmish || army==Army.Dongcheng)==fight.Leaderless,"Victory condition "+army);
                if(fight.ScriptedEncounter) Check(fight.EncounterName.Length>0 && fight.EncounterRule.Length>0,"Help "+army);
                if(chapter==Campaign.Chapter.Xiangfan) Check(army==Army.Cao || army==Army.Reinforcements,"Early Cao army");
                foreach(var enemy in fight.Enemies) if(enemy.Alive)
                    Check(enemy.Intent.Length>0 && enemy.Forecast>=0,"Intent "+army);
                fights[army]=fight;
            }
        }
        bool held=false, moved=false, relieved=false, aid=false;
        for(int seed=0;seed<800 && !(held && moved && relieved && aid);seed++) {
            var run=new Campaign(seed);
            if(!run.Xiangfan) continue;
            for(int row=1;row<=14;row++) {
                Check(run.Enter(0),"Xiangfan left path");
                if(run.AwaitingDecision) {
                    Check(run.Decide(run.Decision==XiangfanEvent.Garrison && seed%2==0 ? 2 : 1),"Orders");
                } else if(run.AwaitingCamp) run.Rest();
                else if(run.AwaitingVisit) break;
                if(run.Fight!=null) {
                    var f=run.Fight;
                    if(f.Special==Army.Reinforcements && run.RequestedAid) {
                        Check(f.Riders.Count==1,"Shangyong riders");
                        aid=true;
                    }
                    if(f.Special==Army.Navy || f.Special==Army.Disguise) {
                        Check(row>=8 && f.Incoming==0,"Concealed until second round");
                        fights[f.Special]=f;
                        f.EndRound();
                        if(f.Special==Army.Disguise && run.ReplacedCommanders) {
                            Check(!f.Enemies[1].Attacking && !f.Enemies[2].Attacking,"Replacement cancels flank surprise");
                            relieved=true;
                        }
                        if(run.GarrisonHeld.HasValue) {
                            Check(f.Center.Power==(run.GarrisonHeld.Value?10:30),"Garrison changes surprise");
                            held|=run.GarrisonHeld.Value;
                            moved|=!run.GarrisonHeld.Value;
                        }
                    }
                    f.ChangeMorale(100);
                    while(f.State==Phase.Command && f.Grain>0) {
                        f.Hand.Clear(); f.Hand.Add(Strike);
                        Check(f.Play(0,f.FrontTarget),"Advance to next encounter");
                    }
                    if(f.State!=Phase.Held) break;
                }
                if(!run.Continue()) break;
            }
        }
        Check(held && moved && relieved && aid,"All Xiangfan orders");
        Check(fights.Count==Enum.GetValues(typeof(Army)).Length-1,"Every chapter formation");
        var g=fights[Army.Cao];
        g.EndRound(); Check(g.Center.Guard==10 && g.Incoming==40,"Shield then attack");
        g=fights[Army.Guns];
        Check(g.Incoming==0,"Reload"); g.EndRound(); Check(g.Incoming==60,"Volley");
        g=fights[Army.Samurai];
        Check(g.Enemies[1].Attacking && !g.Enemies[2].Attacking,"Left gun");
        g.EndRound(); Check(!g.Enemies[1].Attacking && g.Enemies[2].Attacking,"Right gun");
        g=fights[Army.Supplies];
        g.EndRound(); g.EndRound(); Check(g.Grain==2,"Grain loss capped");
        g.EndRound(); Check(g.Grain==3,"Grain returns");
        g=fights[Army.WeiScout];
        g.EndRound(); g.EndRound(); Check(g.State==Phase.Escaped,"Wei scout escape");
        g=fights[Army.Nomad];
        g.EndRound(); g.EndRound(); g.EndRound(); Check(g.State==Phase.Escaped,"Nomad withdrawal");
        g=fights[Army.Chieftain];
        for(int i=0;i<6;i++) {
            foreach(var unit in g.Enemies) if(unit!=g.Boss) unit.Doubt=true;
            g.EndRound();
        }
        Check(g.State==Phase.Escaped && g.Boss.Escaped,"Chieftain escape");
        g=fights[Army.ZhaoAmbush];
        Check(!g.FullRanks,"Hidden wings");
        g.EndRound(); Check(g.FullRanks && g.Incoming==30,"Round two wings");
        g=fights[Army.Mountain];
        g.ChangeMorale(10); g.Hand.Clear(); g.Hand.Add(Strike);
        Check(g.Play(0,g.Center) && g.State==Phase.Command && g.Enemies[1].JustSummoned && g.Incoming==0,"Early reveal");
        g.EndRound(); g.EndRound(); Check(g.Status.ExposedRounds==1,"Mountain exposure");
        foreach(var kind in new[]{Army.Yanmen,Army.Reinforcements}) {
            g=fights[kind];
            g.Enemies[1].Health=0;
            for(int i=0;i<(kind==Army.Yanmen?3:2);i++) {
                foreach(var unit in g.Enemies) if(unit!=g.Boss) unit.Doubt=true;
                g.EndRound();
            }
            Check(g.Enemies[1].Health==30,"Replenish "+kind);
        }
        foreach(var kind in new[]{Army.HorseBow,Army.Archers,Army.Spears,Army.Decoy}) {
            g=fights[kind]; g.Hand.Clear(); g.Hand.Add(Strike);
            if(kind==Army.Decoy) g.ChangeMorale(2);
            Check(g.Play(0,g.Center),"Contact "+kind);
            if(kind==Army.Spears || kind==Army.Decoy) Check(g.Health==90,"Reaction "+kind);
            else Check(!g.Center.Attacking,"Interrupted "+kind);
        }
        g=fights[Army.Armor];
        Check(g.Center.Health==50 && g.Center.Guard==40 && g.PreviewAttack(Strike,g.Center)==20,"Iron armor leaves small hits intact");
        for(int i=0;i<100;i++) Check(g.AddKit(Kit.Smoke) && g.UseKit(0),"Build charge distance");
        g.Hand.Clear(); g.Hand.Add(Charge);
        Check(g.Distance==100 && g.PreviewAttack(Charge,g.Center)==30 && g.PreviewAttack(Charge,g.Enemies[1])==3000 &&
            g.Play(0,g.Center) && g.Center.Guard==10 && g.Center.Health==50 && g.Distance==0,"Cap before guard and consume full distance");
        g.EndRound();
        foreach(var kind in new[]{Army.Armor,Army.Siege}) {
            g=fights[kind]; g.Hand.Clear(); g.Hand.Add(Strike); g.Hand.Add(Strike);
            g.ChangeMorale(10);
            Check(g.Play(0,g.Enemies[1]) && g.Play(0,g.Enemies[2]),"Break wings "+kind);
            Check(kind==Army.Siege ? g.RescuedMing && g.EncounterMerit==20 :
                g.Center.Guard==0 && g.Center.Status.ExposedRounds==2,"Breakthrough "+kind);
        }
        g=fights[Army.Armor];
        g.EndRound();
        for(int i=0;i<100;i++) { g.AddKit(Kit.Smoke); g.UseKit(0); }
        g.Hand.Clear(); g.Hand.Add(Charge);
        Check(g.Center.Status.ExposedRounds==1 && g.PreviewAttack(DoubleShot,g.Center)==60 &&
            g.PreviewAttack(Charge,g.Center)==30 && g.Play(0,g.Center) && g.Center.Health==20,
            "Distance 100 still capped after breaking both wings, double shot caps each arrow");
        var seen=new System.Collections.Generic.HashSet<Army>();
        foreach(var entry in System.IO.File.ReadAllLines("Tests/ChapterEncounters.txt")) {
            var pair=entry.Split(' ');
            var run=RoadRun(pair[1]);
            var battle=run.Fight;
            Check(battle.State==Phase.Command && pair[0]==battle.Special.ToString() && seen.Add(battle.Special),
                "Chapter encounter replay "+pair[0]);
            if(battle.Special==Army.Armor) {
                var old=RoadRun(pair[1].Replace("SC63-","SC62-")).Fight;
                Check(old.Damage(3000,old.Center)>30 && battle.Damage(3000,battle.Center)==30,"Cap version boundary");
                battle.Hand.Clear(); battle.Hand.Add(Flood);
                Check(battle.Play(0) && battle.Center.Health==50 && battle.Center.Guard==0,"Fixed damage cap before guard, wings fall");
            }
        }
        Check(seen.Count==fights.Count,"All formations reachable in real replays");
        foreach(string version in new[]{"SC60","SC61","SC62","SC63"}) CheckOpeningVictory(version);
        Console.WriteLine($"PASS {seen.Count} chapter formations, guarantees, Xiangfan decisions, relief, escape and full replays");
    }

    static void FinalBossChecks()
    {
        string code=System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryFinal.txt").Trim();
        var gate=RoadRun(code.Substring(0,code.Length-3));
        int bank=gate.TotalEarned;
        Check(gate.Complete && gate.FinalReady && gate.EnterFinal() && gate.TotalEarned==bank &&
              gate.ReplayCode==code && !gate.EnterFinal() && !gate.Continue(),"One final encounter per clear");
        Check(!RunAction.TryRead("SC71-1-Q1XZ0X",out _,out _) &&
              !RunAction.TryRead(code+"Z0X",out _,out _) &&
              !RunAction.TryRead(code.Replace("SC71-","SC70-"),out _,out _),"No early or legacy entry");
        var g=gate.Fight;
        Check(g.FinalBoss && g.Health==g.HealthLimit && !g.BossProtected && g.RiderCapacity==3 &&
              g.Boss.Name=="？" && !g.Bitiguan && !g.JinGeneral && !g.ZhangHe,"Standalone final formation");
        int attack=g.Hand.IndexOf(Strike),power=g.PreviewAttack(Strike,g.Boss);
        Check(g.Play(attack,g.Boss) && g.FinalDamage==power && g.Boss.Alive,"No score cap at enemy HP");
        for(int i=0;i<10 && g.State==Phase.Command;i++) Next(g);
        var restored=RoadRun(gate.ReplayCode);
        Check(g.State==Phase.Overrun && restored.Fight.FinalDamage==g.FinalDamage &&
              restored.Fight.State==Phase.Overrun && restored.Complete && restored.ClearedActs==3,"Replay defeat preserves clear");

        g=RoadRun(code).Fight;
        Play(g,Thunder);
        Next(g);
        Check(g.Round==1 && g.Incoming==100 && g.IsExtraTurn,"Extra turn preserves intent");
        Play(g,Unyielding);
        for(int i=1;i<=7;i++) {
            Check(g.Round==i && g.Boss.Damage==(100<<(i-1)),"Doubling round "+i);
            g.Boss.Doubt=true;
            Next(g);
        }
        g.Riders.Clear();
        for(int i=0;i<3;i++) g.Riders.Add(new Rider { Life=50 });
        Play(g,Guard);
        g.Acquire(Treasure.HeartMirror);
        g.Boss.Doubt=true;
        Check(g.Executing && g.EnemyActs && g.Guard>0,"Judgment ignores missed turn");
        Next(g);
        Check(g.Round==9 && g.Revived && g.Health==1 && g.MirrorReady && g.Riders.Count==3,"One final reprieve");
        long before=g.FinalDamage;
        Play(g,Strike,g.Boss);
        Check(g.FinalDamage>before,"Last turn still scores");
        g.Boss.Doubt=true;
        Next(g);
        Check(g.State==Phase.Overrun && g.Round==9 && g.Health==0 && g.MirrorReady,"Ninth judgment is final");
        var run=RoadRun(code);
        g=run.Fight;
        run.FamilyWine=true;
        for(int i=0;i<7;i++){g.Boss.Doubt=true;Next(g);}
        Next(g);
        Check(g.Round==9 && g.WineUsed && g.Health==31,"Wine can save on eight");
        g.Hand.Add(Unyielding);
        Check(!g.Play(g.Hand.Count-1),"Cannot stack revivals");
        run.FamilyWine=true;
        Next(g);
        Check(g.Health==0 && g.State==Phase.Overrun,"No escape via wine");
        run=RoadRun(code);
        g=run.Fight;
        Play(g,Unyielding);
        run.FamilyWine=true;
        for(int i=1;i<8;i++){
            if(!g.Revived) g.Riders.Clear();
            else g.Boss.Doubt=true;
            Next(g);
        }
        Check(g.Round==8 && g.Revived && !g.WineReady,"Prior revival uses allowance");
        Next(g);
        Check(g.State==Phase.Overrun && g.Round==8,"No second save");
        g=RoadRun(code).Fight;
        Play(g,Overrun);
        Play(g,Retreat);
        int charge=g.PreviewAttack(Charge,g.Boss);
        before=g.FinalDamage;
        Play(g,Charge,g.Boss);
        Check(g.FinalDamage-before==charge && g.Boss.Alive,"No overrun spill back onto immortal boss");
        g=RoadRun(code).Fight;
        g.Riders.Clear();
        for(int i=0;i<3;i++) g.Riders.Add(new Rider { Life=50 });
        g.Boss.Doubt=true;
        before=g.FinalDamage;
        Next(g);
        Check(g.FinalDamage-before==g.LastRiderDamage && g.LastRiderDamage>0,"All three squads contribute");
        g=RoadRun(code).Fight;
        Play(g,ShieldSpikes);
        before=g.FinalDamage;
        Next(g);
        Check(g.LastRetaliation==10 && g.FinalDamage-before==10+(g.WhistleUsed?100:0),$"Retaliation and whistle count once {g.LastRetaliation} {g.FinalDamage-before} {g.WhistleUsed}");
        g=RoadRun(code).Fight;
        Play(g,Guard);
        g.Boss.Guard=5;
        power=g.PreviewAttack(Strike,g.Boss);
        Play(g,Strike,g.Boss);
        Check(g.Boss.Guard==0 && g.FinalDamage==power-5,"Only post-defense damage counts");
        Console.WriteLine("PASS SC71 final boss, scoring, formation, lethal rules and replay");
    }

    static void YongwangChecks()
    {
        var codes=new System.Collections.Generic.Dictionary<string,string>();
        foreach(var line in System.IO.File.ReadAllLines("Tests/Yongwang.txt")) {
            var pair=line.Split(' ');
            codes.Add(pair[0],pair[1]);
            var c=RoadRun(pair[1]);
            Check(c.Yongwang && c.ReplayCode==pair[1],"Replay "+pair[0]);
            if(pair[0]=="FirstBoat")
                Check(c.Fight.Boats==1 && c.Fight.Enemies[1].Health==20 && c.Fight.Center.Health==120 &&
                    c.Fight.Enemies[2].Health==90 && c.Fight.Boss.Health==360,"Full line stops first cut");
            if(pair[0]=="SwordWin")
                Check(c.Infantry && c.Fight.State==Phase.Held && c.Fight.Boats==3 &&
                    System.Linq.Enumerable.Contains(c.Deck,TenSteps) && System.Linq.Enumerable.Contains(c.Deck,LeaveNoTrace) &&
                    c.FerryPrize=="十步杀一人、千里不留行","Sword victory grants both poems");
            if(pair[0].StartsWith("End")) {
                int count=pair[0][3]-'0';
                Check(c.Fight.State==Phase.Held && c.Fight.Boats==count && c.Fight.Boss.Health==0 &&
                    !c.Fight.Hand.Contains(Ferry) && !c.Fight.Deck.Contains(Ferry) && !c.Fight.Discard.Contains(Ferry) &&
                    !c.Fight.Exhausted.Contains(Ferry) && !System.Linq.Enumerable.Contains(c.Deck,Ferry),"Actual boat count "+count);
                Check(!System.Linq.Enumerable.Contains(c.Deck,TenSteps) &&
                    System.Linq.Enumerable.Contains(c.Deck,LeaveNoTrace)==(count==3),"Cavalry rewards "+count);
            }
        }
        CheckOpeningVictory("SC72");
        CheckOpeningVictory("SC73");
        Check(!Battle.IsInfantryExclusive(LeaveNoTrace) && Battle.RankOf(LeaveNoTrace)==CardRank.Tian &&
            Battle.IsInfantryExclusive(TenSteps) && Battle.RankOf(TenSteps)==CardRank.Tian,"Tian eligibility");
        var t=Battle.Cards[(int)Ferry];
        Check(t.Cost==2 && t.Exhaust && t.Retain && t.Temporary && !Battle.NeedsTarget(Ferry),"Ferry keywords");
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Shield,StarterSet.Archer}) {
            bool sword=set==StarterSet.Infantry, drew=false, missed=false;
            int poems=Campaign.TianBit(TenSteps)|Campaign.TianBit(LeaveNoTrace);
            var current=new Campaign(525,Campaign.Version,0,set,tianUnlocks:poems);
            var pool=current.TianCards(false);
            Check(pool.Contains(LeaveNoTrace) && pool.Contains(TenSteps)==sword,"Unlocked poem pool "+set);
            for(int i=0;i<80;i++) {
                var run=new Campaign(525,"SC73",0,set);
                Check(run.Yongwang && !System.Linq.Enumerable.Contains(run.Chapters,Campaign.Chapter.Tongguan),"Era conflict");
                var g=new Battle(i,run.RulesVersion,new RunRandom(i),new System.Text.StringBuilder(),Room.Boss,1,run);
                typeof(Campaign).GetProperty("Fight").SetValue(run,g,null);
                Check(g.Yongwang && g.LeftAlly==BattleAlly.LiBai && g.RiderCapacity==2 && g.Hand.Count==5 &&
                    g.Hand.FindAll(x=>x==Ferry).Count+g.Deck.FindAll(x=>x==Ferry).Count==3,"Three shuffled ferries");
                drew|=g.Hand.Contains(Ferry); missed|=!g.Hand.Contains(Ferry);
                if(i>4)continue;
                if(i==0) {
                    g.Hand.Clear();g.Hand.Add(Ferry);g.Hand.Add(Ferry);
                    g.EndRound();
                    Check(g.Hand[0]==Ferry && g.Hand[1]==Ferry && g.Play(0) && g.Boats==1 && g.Grain==1 &&
                        g.Enemies[1].Health==20 && g.Center.Health==120 && g.Enemies[2].Health==90 &&
                        g.Boss.Health==360 && g.Exhausted.Contains(Ferry) && !g.Play(0),"Retain, pay two, stop at full left");
                    g.EndRound();
                    Check(g.Play(0) && g.Boats==2 && !g.DodgeAll,"Second boat");
                    g.EndRound();
                    int hp=g.Health;
                    Play(g,Ferry);
                    Check(g.DodgeAll && g.Boats==3,"Third boat");
                    g.EndRound();
                    Check(g.Health==hp && !g.DodgeAll && g.State==Phase.Command,"Cover lasts one turn without winning");
                } else {
                    int boats=i-1;
                    if(boats>0) {
                        foreach(var e in g.Enemies) if(e!=g.Boss) e.Health=80;
                        if(boats==1)g.Boss.Health=80;
                        Play(g,Ferry);
                        Check(!g.Center.Alive && !g.Enemies[1].Alive && !g.Enemies[2].Alive &&
                            g.Boss.Health==(boats==1?0:280),"Four swords after preparation");
                        for(int k=1;k<boats;k++) {g.EndRound();Play(g,Ferry);}
                    }
                    if(g.State==Phase.Command){g.Center.Health=0;g.Boss.Health=1;Play(g,Strike,g.Boss);}
                    Check(g.State==Phase.Held && g.Boats==boats,"Victory does not launch boats");
                    Check(run.EarnedTian==((sword && boats>0?16:0) | (boats==3?32:0)),"Separate poem unlocks");
                    Check((run.FerryPrize?.Contains("十步杀一人")==true)==(sword && boats>0) &&
                        (run.FerryPrize?.Contains("千里不留行")==true)==(boats==3),"Poems "+set+" "+boats);
                }
            }
            Check(drew && missed,"Not guaranteed in opening hand");
        }
        Console.WriteLine("PASS Yongwang four classes, shuffled and retained ferries, 80 damage, cover, endings, SC72/73 replays");
    }

    static void WujiangChecks()
    {
        var routes=new System.Collections.Generic.Dictionary<string,string>();
        foreach(string line in System.IO.File.ReadAllLines("Tests/Wujiang.txt")) {
            var row=line.Split(' ');
            routes.Add(row[0],row[1]);
            Check(RoadRun(row[1]).Wujiang,"Wujiang checkpoint "+row[0]);
        }
        var draws=new System.Collections.Generic.HashSet<string>();
        for(int i=0;i<3000;i++) {
            var run=new Campaign(i,"SC72");
            draws.Add(string.Join(",",run.Chapters));
            Check(!System.Linq.Enumerable.Contains(run.Chapters,Campaign.Chapter.Wujiang) ||
                !System.Linq.Enumerable.Contains(run.Chapters,Campaign.Chapter.Mobei),"At most one Han chapter");
        }
        Check(draws.Count==88,"All SC72 draws");
        var order=RoadRun(routes["Decision"]);
        Check(order.AwaitingDecision && !order.Decide(3) && order.Decide(1) && !order.Decide(2),"Two mutually exclusive orders");
        foreach(string ending in new[]{"East","Empty","Seat"}) {
            var run=RoadRun(routes[ending]);
            var f=run.Fight;
            Check(f.State==Phase.Held && !f.Boss.Alive && f.XiangFell==(ending=="Empty") &&
                f.XiangPresent==(ending!="Empty") && f.ReturnOrder==(ending!="East"),"Ending "+ending);
            Check(!System.Linq.Enumerable.Contains(run.Deck,Overlord) && run.Continue() && !run.Continue() &&
                run.Act==2 && RoadRun(run.ReplayCode).Act==2,"One settlement");
        }
        foreach(string name in new[]{"Early1","Early2"}) {
            var f=RoadRun(routes[name]).Fight;
            Check(f.FerryTaken && f.Round==f.ArrivalRound && f.Round<=4 && f.Boss.MaxHealth==240 &&
                !f.BossProtected && f.Enemies[1].MaxHealth==60 && !f.Enemies[2].Alive,"Open flank "+name);
            foreach(var e in f.Enemies) if(e.Alive) Check(e.Doubt && e.Status.ExposedRounds==1,"First turn effects");
            f.EndRound();
            Check(!f.Boss.Doubt && f.Boss.Status.ExposedRounds==0 && f.Boss.PursuitTurn==0 && f.Boss.Power==0,"Doubt delays setup");
        }
        foreach(string name in new[]{"Late1","Late2"}) {
            var f=RoadRun(routes[name]).Fight;
            Check(!f.FerryTaken && f.ArrivalRound==4 && f.BossProtected && f.XiangPresent &&
                !f.CanTarget(Overlord,f.Boss) && f.Boss.MaxHealth==240 && f.FerryRemainder>0,"Reinforcements "+name);
            foreach(var e in f.Enemies) Check(!e.Doubt && e.Status.ExposedRounds==0 && e.PursuitTurn==0,"Fresh army");
        }
        var g=RoadRun(routes["Boss1"]).Fight;
        Check(g.XiangLife==60 && g.RiderCapacity==2 && g.Cost(Overlord)==0 && Copies(g,Overlord)==1,"Xiang Yu joins");
        g.EndRound();
        Check(g.XiangLife==50 && g.Enemies[1].TargetsXiang,"Left rider targets ally");
        g=RoadRun(routes["Boss1"]).Fight;
        for(int i=1;i<3 && !g.Hand.Contains(Overlord);i++) g.EndRound();
        Check(g.Hand.Contains(Overlord),"First fifteen");
        int grain=g.Grain;
        Check(g.Play(g.Hand.IndexOf(Overlord),g.Center) && g.Grain==grain && g.Center.Health<=20 &&
            g.Exhausted.Contains(Overlord) && Copies(g,Overlord)==1,"Single use attack");
        for(int round=1;round<=3;round++) {
            g=RoadRun(routes["Boss2"]).Fight;
            while(g.Round<round) {
                foreach(var enemy in g.Enemies) enemy.Doubt=true;
                g.EndRound();
            }
            g.Enemies[1].Health=g.Enemies[2].Health=0;
            g.Center.Health=1;
            Play(g,Strike,g.Center);
            Check(g.FerryTaken && g.ArrivalRound==round+1 && g.Round==round+1 && g.Boss.Doubt &&
                g.Boss.Status.ExposedRounds==1 && g.XiangPresent && g.State==Phase.Command,"Clear on round "+round);
        }
        g=RoadRun(routes["Boss2"]).Fight;
        Play(g,Cavalry); Play(g,Cavalry); Play(g,Cavalry);
        var middle=g.Riders[1];
        var right=g.Riders[2];
        g.Enemies[1].Health=g.Enemies[2].Health=0;
        g.Center.Health=1;
        g.EndRound();
        Check(g.XiangPresent && g.Riders.Count==2 && g.Riders[0]==middle && g.Riders[1]==right &&
            g.RiderFile(0)==0 && g.RiderFile(1)==2,"Ally takes left, preserves right and newest two");
        Play(g,Cavalry);
        Check(g.Riders[0]==right && g.RiderFile(0)==2 && g.RiderFile(1)==0,"Replace only the oldest squad");
        g.EndRound(); g.EndRound();
        Check(g.XiangFell && g.RiderFile(0)==2 && g.RiderFile(1)==0,"Keep files when left opens");
        if(g.State==Phase.Command) {
            Play(g,Cavalry);
            Check(g.RiderFile(2)==1,"Use newly vacant left file");
        }
        var origin=RoadRun(routes["Boss2"]);
        var second=RoadRun(routes["Second"]);
        Check(second.Act==2 && second.Fight.Enemies[1].Health==80 && second.Fight.Enemies[2].Health==80,"Second act wings");
        for(int hp=1;hp<=260;hp++) {
            var campaign=hp<=220?origin:second;
            g=new Battle(campaign.Seed,Campaign.Version,new RunRandom(campaign.Seed),new System.Text.StringBuilder(),Room.Boss,campaign.Act,campaign);
            Check(!g.XiangPresent && Copies(g,Overlord)==0 && g.RiderCapacity==3,"Three free files");
            for(int i=0;i<3;i++) {
                g.Bag.Add(Kit.Prepared);
                Check(g.UseKit(g.Bag.Count-1),"Protect the test army from the scout penalty");
                Play(g,Guard);
                if(i<2) g.EndRound();
            }
            var old=g.Center;
            old.Health=Math.Min(hp,100);
            g.Enemies[1].Health=Math.Max(0,Math.Min(hp-100,g.Enemies[1].MaxHealth));
            g.Enemies[2].Health=Math.Max(0,hp-100-g.Enemies[1].Health);
            old.Status.Expose(4);
            old.Doubt=true;
            g.EndRound();
            Check(g.Round==4 && g.FerryRemainder==hp && !g.FerryTaken && old!=g.Center &&
                g.Center.Status.ExposedRounds==0 && g.Boss.Health==(campaign.Act==1?240:300) && !g.Boss.Doubt,$"New formation {hp} R{g.Round} HP {g.Health} rem {g.FerryRemainder} boss {g.Boss.Health}");
            int j=0;
            foreach(int slot in new[]{1,0,2}) {
                var e=g.Enemies[slot];
                Check(e.Health==e.MaxHealth && e.Health==80+(hp+2-j++)/3,"Exact shares "+hp);
            }
            Play(g,Thunder);
            g.EndRound();
            Check(g.Round==4 && g.XiangPresent && g.IsExtraTurn,"Extra turn does not advance charge");
            g.EndRound();
            Check(g.Round==5 && g.XiangPresent && !g.XiangFell,"Second full round");
            int before=hp==260?300:hp;
            g.Boss.Health=before;
            g.EndRound();
            Check(g.Round==6 && g.XiangFell && g.ChargeBefore==before && g.Boss.Health==(before<100?1:20) &&
                !g.XiangPresent && g.RiderCapacity==3 && g.BossProtected && !g.CanTarget(Strike,g.Boss),
                "Charge leaves guards intact "+hp);
        }
        foreach(string line in System.IO.File.ReadAllLines("Tests/ChapterEncounters.txt")) {
            var row=line.Split(' ');
            if(!row[1].StartsWith("SC72-")) continue;
            g=RoadRun(row[1]).Fight;
            int deadline=g.RiverLimit;
            for(int i=0;i<deadline;i++) { Check(!g.PursuersHere,"No early arrivals"); foreach(var enemy in g.Enemies) enemy.Doubt=true; g.EndRound(); }
            Check(g.ArrivalRound==deadline+1 && g.Enemies[g.Special==Army.Dongcheng?3:g.Special==Army.MarshRiders?2:0].Alive,
                "Reinforcement "+row[0]);
        }
        Console.WriteLine("PASS SC72 Wujiang formations, 80 base, charge threshold, two orders, three endings and replay");
    }

    static void SevenChargesChecks()
    {
        const string version="SC78";
        int bit=Campaign.TianBit(SevenCharges);
        Check(bit==64 && Campaign.TianMaskFor(version)==127,"Append the seventh unlock");
        for(int bits=0;bits<128;bits++) {
            var run=new Campaign(9,version,15,StarterSet.Cavalry,memorialUnlocked:true,tianUnlocks:bits);
            var copy=RoadRun(run.ReplayCode);
            Check(copy.TianUnlocks==bits && copy.EarnedTian==0 && copy.MemorialUnlocked &&
                copy.TianCards(false).Contains(SevenCharges)==((bits&bit)!=0) && !copy.TianCards(true).Contains(SevenCharges),
                "Seven charges snapshot "+bits);
        }
        foreach(string header in new[]{"W00","WC8","WD0","Wa0","W1A","W01W02"})
            Check(!RunAction.TryRead(version+"-9-"+header+"Q1X",out _,out _),"Reject header "+header);
        foreach(string old in new[]{"SC74","SC75","SC76","SC77"}) {
            var legacy=new Campaign(9,old);
            Check(legacy.TianCards(true).Contains(SevenCharges) && legacy.TianCards(false).Contains(SevenCharges)
                && !RunAction.TryRead(old+"-9-W64Q1X",out _,out _),"Legacy cavalry pool "+old);
        }
        var codes=new System.Collections.Generic.Dictionary<string,string>();
        foreach(var line in System.IO.File.ReadAllLines("Tests/SevenCharges.txt")) {
            var pair=line.Split(' ');
            codes.Add(pair[0],pair[1]);
        }
        var repeat=RoadRun(codes["Bonus"]);
        Check(repeat.TianUnlocks==bit && repeat.SevenChargesReward && repeat.CardRewards[0]==SevenCharges &&
            repeat.CardRewards[1]==Overrun && repeat.Continue(2) && System.Linq.Enumerable.Contains(repeat.Deck,Overrun) &&
            !System.Linq.Enumerable.Contains(repeat.Deck,SevenCharges),"A second Tian card can be chosen instead");
        var later=RoadRun(codes["Later"]);
        var locked=RoadRun(codes["Later"].Replace("-W64","-"));
        Check(later.TianUnlocks==bit && !later.SevenChargesReward && later.CardRewards[0]==SevenCharges &&
            later.EarnedTian==0 && !System.Linq.Enumerable.Contains(locked.CardRewards,SevenCharges),
            "Only a later unlocked run can draw Seven Charges at an unrelated boss");
        string code=codes["Win"];
        var prior=RoadRun(code.Replace("SC78-","SC75-"));
        Check(prior.EarnedTian==bit && !prior.SevenChargesReward &&
            string.Join(",",prior.CardRewards)=="Enlist,Courier,Retreat,Strike","Verified old win retains its original draft");
        foreach(string label in new[]{"Withdraw","Five","Count6"}) {
            var other=RoadRun(codes[label]);
            Check(other.EarnedTian==0 && !other.SevenChargesReward &&
                !System.Linq.Enumerable.Contains(other.CardRewards,SevenCharges),"No unlock for "+label);
        }
        foreach(int pick in new[]{0,1,2}) {
            var win=RoadRun(code);
            Check(win.YilingEnding=="六旗破吴" && win.SevenChargesReward && win.EarnedTian==bit &&
                win.CardRewards.Count==4 && win.CardRewards[0]==SevenCharges &&
                !win.TianCards(false).Contains(SevenCharges) && !System.Linq.Enumerable.Contains(win.Deck,SevenCharges),
                "First victory unlocks before choosing");
            Check(win.Continue(pick) && !win.Continue(1),"One decision per draft");
            var replay=RoadRun(win.ReplayCode);
            Check(replay.EarnedTian==bit && System.Linq.Enumerable.Count(replay.Deck,x=>x==SevenCharges)==(pick==1?1:0),
                "Only chosen cards join the deck "+pick);
        }
        var save=typeof(Campaign).GetMethod("RescueTeam",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        for(int act=1;act<=3;act++) {
            int seed=0;
            while(new Campaign(seed,version).Chapters[act-1]!=Campaign.Chapter.Yiling) seed++;
            foreach(var set in new[]{StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield,StarterSet.Cavalry}) {
                bool rider=set==StarterSet.Cavalry;
                var c=new Campaign(seed,version,0,set,tianUnlocks:127);
                typeof(Campaign).GetProperty("Act").SetValue(c,act,null);
                typeof(Campaign).GetProperty("Current").SetValue(c,Room.Boss,null);
                typeof(Campaign).GetProperty("Row").SetValue(c,c.Map.BossRow,null);
                typeof(Campaign).GetProperty("OnMap").SetValue(c,false,null);
                for(int t=1;t<=6;t++) save.Invoke(c,new object[]{(YilingTeam)t});
                var g=new Battle(seed,version,new RunRandom(seed),new System.Text.StringBuilder(),Room.Boss,act,c);
                typeof(Campaign).GetProperty("Fight").SetValue(c,g,null);
                g.Center.Health=0;
                g.Boss.Health=1;
                Play(g,Strike,g.Boss);
                Check(c.YilingEnding=="六旗破吴" && c.SevenChargesReward==rider && c.EarnedTian==(rider?bit:0) &&
                    c.CardRewards.Count==(act==3 && !rider?0:4) &&
                    System.Linq.Enumerable.Count(c.CardRewards,x=>x==SevenCharges)==(rider?1:0),"Six banners "+act+" "+set);
                if(rider) {
                    Check(c.CardRewards[0]==SevenCharges && !c.FinalReady && !c.EnterFinal(),"Fixed first choice before final");
                    Check(c.Continue(1) && System.Linq.Enumerable.Contains(c.Deck,SevenCharges),"Take fixed card "+act);
                }
                if(act==3) Check(c.FinalReady && c.EnterFinal() && !c.EnterFinal(),"Enter final once");
            }
        }
        Console.WriteLine("PASS Seven Charges, four professions, all acts, first and repeat wins, skip, unlocks and replay");
    }

    static void ChapterCardChecks()
    {
        var wins=new System.Collections.Generic.Dictionary<Card,string>();
        foreach(string line in System.IO.File.ReadAllLines("Tests/ChapterCards.txt")) {
            var fields=line.Split(' ');
            var card=(Card)Enum.Parse(typeof(Card),fields[0]);
            wins.Add(card,fields[1]);
            int bit=Campaign.TianBit(card);
            var win=RoadRun(fields[1]);
            Check(win.ChapterCard==card && win.CardRewards.Count==4 && win.CardRewards[0]==card &&
                System.Linq.Enumerable.Count(win.CardRewards,x=>x==card)==1 && (win.EarnedTian&bit)!=0 &&
                !win.TianCards(false).Contains(card) && !win.TianCards(true).Contains(card) &&
                !System.Linq.Enumerable.Contains(win.Deck,card),"Fixed chapter pick "+card);
            var old=new Campaign(9,"SC78",0,win.Starters);
            var next=new Campaign(9,"SC79",0,win.Starters,tianUnlocks:bit);
            Check(old.TianCards(true).Contains(card) && !next.TianCards(true).Contains(card) &&
                RoadRun(next.ReplayCode).TianCards(false).Contains(card),"Unlock and shop eligibility "+card);
            foreach(int pick in new[]{0,1,2}) {
                var result=RoadRun(fields[1]+"C"+pick+"X");
                Check((result.EarnedTian&bit)!=0 && System.Linq.Enumerable.Count(result.Deck,x=>x==card)==(pick==1?1:0)
                    && (!win.Complete || result.FinalReady),"Take, pass or skip "+card+" "+pick);
            }
        }
        Check(wins.Count==8,"Eight chapter cards");
        foreach(var card in new[]{ThousandRide,Overrun,SplitSky,Unerring}) {
            string code=wins[card];
            var other=RoadRun(code.Substring(0,code.LastIndexOf('H'))+
                (card==ThousandRide?"H2X":"H1X")+"C0XR0X");
            other.Fight.Boss.Health=1;
            if(card==SplitSky) other.Fight.Center.Health=500;
            Play(other.Fight,Flood);
            Check(other.Fight.State==Phase.Held && !other.ChapterCard.HasValue &&
                (other.EarnedTian&Campaign.TianBit(card))==0,"Wrong order or untouched armor "+card);
        }
        string tumu=wins[Unerring];
        var lostZhang=RoadRun(tumu.Substring(0,tumu.LastIndexOf('H'))+"H3XC0XR0X");
        typeof(Battle).GetProperty("ZhangLife").SetValue(lostZhang.Fight,0,null);
        lostZhang.Fight.Boss.Health=1;
        Play(lostZhang.Fight,Flood);
        Check(lostZhang.Fight.State==Phase.Held && !lostZhang.ChapterCard.HasValue,"Zhang Fu must survive");
        foreach(string line in System.IO.File.ReadAllLines("Tests/Wujiang.txt")) {
            if(!line.StartsWith("Empty ")) continue;
            var empty=RoadRun(line.Split(' ')[1]);
            Check((empty.VerifiedTian&Campaign.TianBit(Decapitate))==0,"No retroactive award if Xiang fell");
        }
        var archer=RoadRun(wins[MasterArcher]);
        Check(archer.Fight.Round<8 && archer.Fight.HuanSurvived && archer.EarnsMountedArchery &&
            archer.Owns(Treasure.RavenWhistle) && System.Linq.Enumerable.Contains(archer.Deck,MountedArchery),
            "Early Li Mu kill grants whistle and mounted archery alongside optional master archer");
        string orders=wins[MasterArcher].Substring(0,wins[MasterArcher].LastIndexOf('H'));
        var camp=RoadRun(orders+"H1XC0XR0X");
        for(int i=0;i<8;i++) {
            foreach(var enemy in camp.Fight.Enemies) enemy.Doubt=true;
            camp.Fight.EndRound();
        }
        Check(camp.Fight.Boss.Alive && camp.ChapterCard==MasterArcher && !camp.EarnsMountedArchery,
            "Holding with Huan alive offers Master Archer without Mounted Archery");
        var fallen=RoadRun(orders+"H3XC0XR0X");
        typeof(Battle).GetProperty("HuanLife").SetValue(fallen.Fight,0,null);
        fallen.Fight.Boss.Health=1;
        Play(fallen.Fight,Flood);
        Check(fallen.EarnsMountedArchery && !fallen.ChapterCard.HasValue && !fallen.Owns(Treasure.RavenWhistle),
            "A fallen Huan prevents Master Archer even on a kill");
        var oldWin=RoadRun(System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryMountedArchery.txt").Trim());
        Check(oldWin.VerifiedTian==(Campaign.TianBit(MountedArchery)|Campaign.TianBit(MasterArcher)) &&
            !oldWin.ChapterCard.HasValue,"Verified legacy outcomes do not change old drafts");
        Check(RoadRun(wins[ThousandRide]).Owns(Treasure.ChampionSeal),"Champion seal retained");
        var retreat=RoadRun(System.IO.File.ReadAllLines("Tests/ShieldSummit.txt")[0].Replace("SC76-","SC79-"));
        Check(retreat.Fight.HeldSummit && !retreat.ChapterCard.HasValue && retreat.CardRewards[0]==Unyielding &&
            (retreat.EarnedTian&Campaign.TianBit(StandFirm))==0,"Summit survival keeps its separate draft");
        Console.WriteLine("PASS eight chapter cards, first picks, skip, unlock, shops, old wins and Huan outcomes");
    }

    static void TianRewards()
    {
        ChapterCardChecks();
        SevenChargesChecks();
        CheckOpeningVictory("SC74");
        CheckOpeningVictory("SC78");
        CheckOpeningVictory("SC79");
        foreach(string header in new[]{"W00000","W32768","W00A01","W01","W00001W00002"})
            Check(!RunAction.TryRead("SC79-9-"+header+"Q1X",out _,out _),"Reject chapter snapshot "+header);
        foreach(string invalid in new[]{"SC73-9-W01Q1X","SC74-9-W00Q1X","SC74-9-W64Q1X",
            "SC74-9-WA1Q1X","SC74-9-W01W02Q1X","SC74-9-Q1XW01"})
            Check(!RunAction.TryRead(invalid,out _,out _),"Reject invalid unlock "+invalid);
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield}) {
            var fresh=new Campaign(9,Campaign.Version,0,set,startingWins:CardGroup.Limit);
            var run=new Campaign(9,Campaign.Version,15,set,memorialUnlocked:true,tianUnlocks:Campaign.TianMask,startingWins:CardGroup.Limit);
            var copy=RoadRun(run.ReplayCode);
            Check(copy.TianUnlocks==Campaign.TianMask && copy.EarnedTian==0 && copy.MemorialUnlocked && copy.ShopUnlocks==15 &&
                copy.Profession==set,"Replay uses independent departure snapshots");
            var shop=run.TianCards(true);
            var boss=run.TianCards(false);
            var expected=new System.Collections.Generic.HashSet<Card>{Fury,United};
            if(run.Archer) expected.UnionWith(new[]{FlyingGeneral,LightningRide,HalberdShot,
                CarvedBow,HeartShot,NockedArrow,SunShot});
            else if(run.Shield) expected.Add(Unyielding);
            else if(run.Infantry) expected.UnionWith(new[]{TenBlades,SwordStorm});
            else expected.UnionWith(new[]{IronTorrent,WindRider});
            Check(expected.SetEquals(shop) && expected.SetEquals(fresh.TianCards(true)) &&
                expected.SetEquals(fresh.TianCards(false)) && !run.RegularCards().Exists(c=>Battle.RankOf(c)==CardRank.Tian),
                "Independent shop and ordinary pools "+set);
            expected.UnionWith(new[]{Stronghold,PaperStrategy,Flood,LeaveNoTrace});
            if(run.Archer) expected.UnionWith(new[]{MountedArchery,MasterArcher,Unerring});
            if(run.Shield) expected.UnionWith(new[]{StandFirm,Bulwark});
            if(run.Infantry) expected.UnionWith(new[]{TenSteps,SplitSky});
            if(set==StarterSet.Cavalry) expected.UnionWith(new[]{SevenCharges,ThousandRide,Overrun,Decapitate});
            Check(expected.SetEquals(boss) && expected.SetEquals(copy.TianCards(false)),"Full boss pool "+set);
        }
        var oldWins=new[]{"Stronghold","PaperStrategy","Flood","MountedArchery"};
        for(int i=0;i<oldWins.Length;i++) {
            var victory=RoadRun(System.IO.File.ReadAllText("Assets/Resources/Jieting/Story"+oldWins[i]+".txt").Trim());
            Check(victory.EarnedTian==(1<<i),"Credit actual boss outcome "+oldWins[i]);
        }
        var rows=System.IO.File.ReadAllLines("Tests/TianRewards.txt");
        string code=rows[0].Split(' ')[1];
        var first=RoadRun(code);
        Check(first.EarnedTian==1 && first.TianUnlocks==0 && first.CardRewards[0]==Stronghold &&
            first.CardRewards[1]==Decapitate && first.Continue(0) && !first.TianCards(false).Contains(Stronghold),
            "Skipping the fixed reward still unlocks it for later runs only");
        var next=new Campaign(9,"SC74",0,StarterSet.Cavalry,tianUnlocks:first.EarnedTian);
        Check(next.TianCards(false).Contains(Stronghold) && !next.TianCards(false).Contains(PaperStrategy) &&
            !next.TianCards(true).Contains(Stronghold),"One unlock cannot release another card");
        var later=RoadRun(code.Replace("-Q1X","-W63Q1X"));
        Check(later.CardRewards[0]==Stronghold && later.CardRewards[1]==Flood && later.EarnedTian==1 &&
            later.Continue(2) && System.Linq.Enumerable.Contains(RoadRun(later.ReplayCode).Deck,Flood),
            "Unlocked random card alongside fixed reward, including replay");
        var vendor=RoadRun(rows[1].Split(' ')[1].Replace("-Q1X","-W63Q1X"));
        CheckShop(vendor);
        int slot=0;
        while(slot<vendor.Stock.Count && (!vendor.Stock[slot].Tactic.HasValue ||
            Battle.RankOf(vendor.Stock[slot].Tactic.Value)!=CardRank.Tian)) slot++;
        int merit=vendor.Merit;
        Check(slot<vendor.Stock.Count && vendor.Buy(slot) && vendor.Merit==merit-120 && !vendor.Buy(slot) &&
            System.Linq.Enumerable.Contains(RoadRun(vendor.ReplayCode).Deck,vendor.Stock[slot].Tactic.Value),
            "Quartermaster purchase and replay");
        Console.WriteLine("PASS Tian cards, four professions, boss unlocks, departure snapshots, shops and replays");
    }

    static void YilingMapChecks(RouteMap map)
    {
        int flags=0, seen=0;
        int[] lo=new int[4], hi=new int[4];
        for(int r=1;r<=15;r++) {
            int[] nextLo={99,99,99,99}, nextHi={-99,-99,-99,-99};
            for(int j=0;j<map.Width(r);j++) {
                var team=map.FlagAt(r,j);
                int n=team==YilingTeam.None?0:1;
                if(n==1) { flags++; seen|=1<<(int)team; }
                for(int i=0;i<map.Width(r-1);i++) if(map.Linked(r-1,i,j)) {
                    nextLo[j]=Math.Min(nextLo[j],lo[i]+n);
                    nextHi[j]=Math.Max(nextHi[j],hi[i]+n);
                }
            }
            lo=nextLo; hi=nextHi;
        }
        Check(flags==6 && seen==126 && Array.IndexOf(lo,0)>=0 && Array.IndexOf(hi,6)>=0,"Yiling must allow zero and six rescues");
    }

    // Exercise the battle independently of map reachability. Recorded routes below
    // verify that the map, purchases, two choices and roster actually replay.
    static void YilingBattleMatrix()
    {
        var save=typeof(Campaign).GetMethod("RescueTeam",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int cases=0;
        for(int flags=0;flags<16;flags++) for(int supplies=0;supplies<3;supplies++) for(int boats=0;boats<3;boats++) {
            var c=new Campaign(162,"SC75");
            if((flags&1)!=0) save.Invoke(c,new object[]{YilingTeam.Wounded});
            if((flags&2)!=0) save.Invoke(c,new object[]{YilingTeam.Feng});
            if((flags&4)!=0) save.Invoke(c,new object[]{YilingTeam.Zhang});
            if((flags&8)!=0) save.Invoke(c,new object[]{YilingTeam.Fu});
            if(supplies!=0) save.Invoke(c,new object[]{YilingTeam.Convoy});
            if(boats!=0) save.Invoke(c,new object[]{YilingTeam.Boats});
            typeof(Campaign).GetProperty("GrainChosen",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(c,supplies==2,null);
            typeof(Campaign).GetProperty("WaterChosen",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(c,boats==1,null);
            var g=new Battle(162,"SC75",new RunRandom(162),new System.Text.StringBuilder(),Room.Boss,1,c);
            typeof(Battle).GetProperty("Health").SetValue(g,900,null);
            int locked=c.RescueCount;
            Check(g.Guard==((flags&1)==0?0:10) && g.Incoming==20,"Wounded support");
            g.EndRound();
            Check(g.Incoming==40 && g.Grain==((flags&4)==0?3:4) && g.Hand.Count==(supplies==0?5:6) &&
                (supplies==0 || g.Hand[5]==(supplies==1?CartShield:FieldRations)),"Second-round supplies");
            g.EndRound();
            Check(g.Incoming==20 && g.Guard==((flags&2)==0?0:20) &&
                g.Hand.Count==5+(boats==2?2:0)+(supplies==0?0:1),"Third-round support");
            int wings=(flags+boats+supplies)%5;
            if(wings==0 || wings==1 || wings==4) g.Enemies[1].Health=0;
            if(wings==0 || wings==2 || wings==4) g.Enemies[2].Health=0;
            if(wings==4) g.Boss.Doubt=true;
            g.EndRound();
            Check(g.Enemies[1].Alive==(wings!=4) && g.Enemies[2].Alive==(wings!=4 && wings!=0) &&
                g.Center.Alive && g.Boss.Damage==30,"Reinforce at most one wing, unless controlled");
            Check(g.Guard==((flags&8)==0?0:20) && g.RoadOpen==(boats==1) &&
                g.Hand.Contains(BoatExit)==(boats==1) && c.RescueCount==locked,"No late recruitment");
            g.EndRound();
            Check(g.Hand.FindAll(Battle.IsExit).Count==1 && g.Hand.Contains(boats==1?BoatExit:MountainExit),"Single exit type");
            cases++;
        }
        Check(cases==144,"All supply and roster combinations");
        foreach(bool counter in new[]{true,false}) {
            var c=new Campaign(162,"SC75");
            var g=new Battle(162,"SC75",new RunRandom(162),new System.Text.StringBuilder(),Room.Boss,1,c);
            g.Hand.Add(MountainExit);
            Check(!g.Play(g.Hand.Count-1),"No premature withdrawal");
            g.Hand.Clear();
            g.Center.Health=1;
            Play(g,counter?ShieldSpikes:Cavalry);
            if(!counter) { Play(g,Retreat); Play(g,Guard); Play(g,Guard); }
            Check(!g.RoadOpen,"Center still blocks the road");
            g.EndRound();
            Check(!g.Center.Alive && g.RoadOpen && g.Round==2 && g.Hand.Count==5 && g.Hand[0]==MountainExit,
                "Road before draw, counter="+counter+" enemy HP "+g.Center.Health+" hand "+string.Join(",",g.Hand));
        }
        for(int act=1;act<=3;act++) {
            int seed=0;
            while(new Campaign(seed,"SC75").Chapters[act-1]!=Campaign.Chapter.Yiling) seed++;
            foreach(bool retreat in new[]{true,false}) {
                var c=new Campaign(seed,"SC75");
                typeof(Campaign).GetProperty("Act").SetValue(c,act,null);
                typeof(Campaign).GetProperty("Current").SetValue(c,Room.Boss,null);
                typeof(Campaign).GetProperty("Row").SetValue(c,c.Map.BossRow,null);
                typeof(Campaign).GetProperty("OnMap").SetValue(c,false,null);
                var g=new Battle(seed,"SC75",new RunRandom(seed),new System.Text.StringBuilder(),Room.Boss,act,c);
                typeof(Campaign).GetProperty("Fight").SetValue(c,g,null);
                Check(g.Boss.Health==200+60*act && g.Center.Health==60+20*act && g.Enemies[1].Health==30+10*act,"Act scaling");
                g.Center.Health=0;
                if(retreat) {
                    g.EndRound();
                    Check(g.Hand[0]==MountainExit && g.Play(0),"Exit in each act");
                } else {
                    g.Boss.Health=1;
                    Play(g,Strike,g.Boss);
                }
                Check(g.State==Phase.Held && c.Reward==0 && c.CardRewards.Count==(act==3 || retreat?0:4) &&
                    c.FinalReady==(act==3) && c.Complete==(act==3),"Victory and final chapter gate");
                if(act==3) Check(c.EnterFinal() && !c.EnterFinal(),"One final battle");
                else Check(c.Continue() && c.Act==act+1,"Only advance once");
            }
        }
    }

    static void PairedMapChecks(RouteMap map)
    {
        // Each bit in paths represents one subset of the three stops.
        int[] paths={1,0,0,0};
        int flags=0;
        for(int row=1;row<=RouteMap.Steps;row++) {
            var next=new int[RouteMap.Columns];
            for(int j=0;j<map.Width(row);j++) {
                for(int i=0;i<map.Width(row-1);i++)
                    if(map.Linked(row-1,i,j)) next[j]|=paths[i];
                var flag=map.FlagAt(row,j);
                if(flag==YilingTeam.None) continue;
                Check(flags==0 && flag==YilingTeam.Convoy && row>=2 && row<=5 ||
                      flags==1 && flag==YilingTeam.Boats && row>=7 && row<=10 ||
                      flags==2 && flag==YilingTeam.Fu && row>=12 && row<=14,"Three separate rescue windows");
                Check(map.At(row,j)==(flags==2?Room.Skirmish:Room.Mystery),"Two visits and one skirmish");
                next[j]<<=1<<flags;
                flags++;
            }
            paths=next;
        }
        Check(flags==3 && paths[0]==255,"All eight subsets of the three flags are reachable");
    }

    static void PairedYilingChecks()
    {
        for(int act=1;act<=3;act++) {
            PairedMapChecks(RouteMap.PairedFallback(act));
            for(int seed=0;seed<1000;seed++)
                PairedMapChecks(RouteMap.YilingMap(new RunRandom(seed),Campaign.Version,act));
        }
        foreach(string line in System.IO.File.ReadAllLines("Tests/YilingSC97.txt")) {
            var pair=line.Split(' ');
            var c=RoadRun(pair[1]);
            Check(c.Yiling && c.PairedRescues && !c.WaterChosen && !c.GrainChosen,"Paired rescue replay");
            int hp=c.Health, merit=c.Merit, count=c.RescueCount;
            if(c.AwaitingVisit) {
                foreach(var option in c.Visit.Options)
                    Check(!option.Detail.Contains("轮") && !option.Detail.Contains("陆逊"),"Local rewards only");
                var send=RoadRun(pair[1]);
                Check(send.ChooseVisit(1) && send.Merit==merit+30 && send.Health==hp && send.RescueCount==count+2 &&
                    !send.ChooseVisit(1) && RoadRun(send.ReplayCode).Merit==send.Merit,"Deliver supplies or report once");
            }
            switch(pair[0]) {
                case "Convoy":
                    Check(count==0 && hp<c.HealthLimit && c.ChooseVisit(0) && c.Health==Math.Min(hp+15,c.HealthLimit) &&
                        c.Merit==merit && c.Saved(YilingTeam.Convoy) && c.Saved(YilingTeam.Wounded) && c.RescueCount==2,
                        "Immediate capped healing and two teams");
                    break;
                case "Boats":
                    int cards=c.Deck.Count;
                    Check(count==2 && c.ChooseVisit(0) && c.Health==hp-10 && c.Visit.Picking && c.Visit.Options.Count==3 &&
                        c.RescueCount==2 && !c.Continue(),"Choose a book before leaving");
                    c=RoadRun(c.ReplayCode);
                    foreach(var option in c.Visit.Options)
                        Check(option.Card.HasValue && Battle.RankOf(option.Card.Value)==CardRank.Di,"Purple book");
                    Check(c.ChooseVisit(1) && c.Deck.Count==cards+1 && c.Saved(YilingTeam.Boats) && c.Saved(YilingTeam.Feng) &&
                        c.RescueCount==4 && c.Health==hp-10 && !c.ChooseVisit(0),"Book and two teams, charged once");
                    break;
                case "Fu":
                    Check(c.Current==Room.Skirmish && count==4 && !c.Saved(YilingTeam.Fu) && !c.Saved(YilingTeam.Zhang),
                        "Rearguard must win first");
                    break;
                case "Boss":
                    Check(c.Fight.Yiling && count==6 && c.Saved(YilingTeam.Fu) && c.Saved(YilingTeam.Zhang),"All teams before Lu Xun");
                    break;
                case "Win":
                    Check(c.YilingEnding=="六旗破吴" && c.SevenChargesReward,"Paired rescue achievement");
                    break;
            }
        }
        var save=typeof(Campaign).GetMethod("RescueGroup",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        foreach(var role in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield})
        for(int mask=0;mask<8;mask++) {
            var c=new Campaign(648,Campaign.Version,0,role);
            Check(c.ReachableRescues()==126,"All six names reachable");
            if((mask&1)!=0) save.Invoke(c,new object[]{YilingTeam.Convoy});
            if((mask&2)!=0) save.Invoke(c,new object[]{YilingTeam.Boats});
            if((mask&4)!=0) save.Invoke(c,new object[]{YilingTeam.Fu});
            var g=new Battle(648,Campaign.Version,new RunRandom(648),new System.Text.StringBuilder(),Room.Boss,1,c);
            typeof(Battle).GetProperty("Health").SetValue(g,900,null);
            for(int round=1;round<=5;round++) {
                Check(g.Round==round && g.Hand.Count==5 && g.Guard==0 && g.Grain==3 && !g.Hand.Contains(CartShield) &&
                    !g.Hand.Contains(FieldRations) && !g.Hand.Contains(BoatExit) && g.RoadOpen==(round==5) &&
                    g.Hand.Contains(MountainExit)==(round==5),"Independent escort rules "+role+" "+mask+" "+round);
                if(round<5) g.EndRound();
            }
            Check(g.Hand[0]==MountainExit && g.Play(0) && g.Withdrew,"All rosters can withdraw");
        }
        CheckOpeningVictory("SC97");
        Console.WriteLine("PASS SC97 three optional stops, immediate rewards, six flags and independent escort");
    }

    static void YilingChecks()
    {
        PairedYilingChecks();
        YilingBattleMatrix();
        var codes=new System.Collections.Generic.Dictionary<string,string>();
        foreach(var line in System.IO.File.ReadAllLines("Tests/Yiling.txt")) {
            var pair=line.Split(' ');
            codes.Add(pair[0],pair[1]);
            var c=RoadRun(pair[1]);
            Check(c.Yiling,"Yiling replay "+pair[0]);
            var g=c.Fight;
            switch(pair[0]) {
                case "Convoy": case "Boats":
                    for(int choice=0;choice<2;choice++) {
                        var visit=RoadRun(pair[1]);
                        Check(visit.AwaitingVisit && visit.ChooseVisit(choice) && visit.RescueCount==c.RescueCount+1 &&
                            (pair[0]=="Boats"?visit.WaterChosen==(choice==0):visit.GrainChosen==(choice==1)) &&
                            !visit.ChooseVisit(choice) && RoadRun(visit.ReplayCode).RescueCount==visit.RescueCount,"One rescue per choice");
                    }
                    break;
                case "Council": Check(c.Row==16 && !c.AwaitingDecision && c.RescueCount==0,"No extra council choice"); break;
                case "ShopFork":
                    Check(c.RescueCount==5 && c.Row==13 && c.CanEnter(0) && c.CanEnter(1) &&
                        c.Map.FlagAt(14,0)==YilingTeam.Fu && c.Map.At(14,1)==Room.Quartermaster,"Fu and shop are alternatives");
                    Check(c.Enter(1) && c.Shopping && c.Continue() && !c.Saved(YilingTeam.Fu) &&
                        !c.Enter(1) && (c.ReachableRescues()&(1<<(int)YilingTeam.Fu))==0,"Empty shop visit closes the fork");
                    break;
                case "ShopBoss":
                    Check(c.RescueCount==5 && !c.Saved(YilingTeam.Fu) && c.WaterChosen && g.Yiling,"Shop fork locks roster");
                    foreach(int power in new[]{20,40,20,50}) {
                        Check(g.Incoming==power,"Shop does not change enemy orders");
                        if(g.Round<4) g.EndRound();
                    }
                    Check(g.Hand[0]==CartShield && g.Hand[1]==BoatExit && g.Guard==0 && g.Play(1) && c.YilingEnding=="收拢残军" &&
                        c.RescueCount==5 && !c.Saved(YilingTeam.Fu) && !g.Play(0),"No rescue after withdrawal");
                    break;
                case "ShopExit": case "ShopVictory":
                    bool left=pair[0]=="ShopExit";
                    Check(pair[1].StartsWith(codes["ShopBoss"]) && g.Withdrew==left && g.State==Phase.Held &&
                        c.YilingEnding==(left?"收拢残军":"反击马鞍山") && c.RescueCount==5 && !c.Saved(YilingTeam.Fu) &&
                        c.CardRewards.Count==(left?0:4) && !RunAction.TryRead(pair[1]+"P0X",out _,out _),"Both shop outcomes lock the same roster");
                    break;
                case "Count6": Check(c.RescueCount==6 && g.Round==1 && !g.RoadOpen,"Six before battle"); break;
                case "Cart": Check(g.Hand.Contains(CartShield) && g.Round==2,"Cart support"); break;
                case "Opened": Check(g.RoadOpen && !g.Hand.Exists(Battle.IsExit) && !g.Center.Alive,"No mid-turn draw"); break;
                case "Land": case "Boat":
                    Check(g.Hand[0]==(pair[0]=="Land"?MountainExit:BoatExit) && g.Hand.FindAll(Battle.IsExit).Count==1,"Withdrawal ordered before normal draw");
                    break;
                case "火断归途": Check(g.State==Phase.Overrun && c.YilingEnding==null && g.Report.Contains(pair[0]),"Failure awards nothing"); break;
                default:
                    Check(c.YilingEnding==pair[0] && g.State==Phase.Held && c.CardRewards.Count==(g.Withdrew?0:4) &&
                        !g.Hand.Exists(Battle.IsExit),"Unique outcome "+pair[0]);
                    break;
            }
        }
        for(int act=1;act<=3;act++) {
            YilingMapChecks(new RouteMap(act));
            for(int seed=0;seed<100;seed++) YilingMapChecks(RouteMap.YilingMap(new RunRandom(seed),"SC75",act));
        }
        foreach(var set in new[]{StarterSet.Cavalry,StarterSet.Infantry,StarterSet.Archer,StarterSet.Shield}) {
            var c=new Campaign(162,"SC75",0,set);
            var g=new Battle(162,"SC75",new RunRandom(162),new System.Text.StringBuilder(),Room.Boss,1,c);
            Check(g.Yiling && g.LeftAlly==BattleAlly.ZhaoYun && g.RightAlly==BattleAlly.LiuBei &&
                g.RiderCapacity==1 && g.Center.Health==80 && g.Boss.Health==260,"Shared escort formation "+set);
            typeof(Battle).GetProperty("Health").SetValue(g,900,null);
            foreach(int attack in new[]{20,40,20,50,40}) {
                Check(g.Incoming==attack && g.RoadOpen==(g.Round>=5),"Lu Xun round "+g.Round+" power "+g.Incoming);
                if(g.Round<5) g.EndRound();
            }
            Check(g.Hand[0]==MountainExit && g.Hand.Count==5,"Fifth round one plus four");
        }
        foreach(int target in new[]{5,9,10}) {
            var g=RoadRun(codes["Count6"]).Fight;
            typeof(Battle).GetProperty("DodgeDraw").SetValue(g,target-5,null);
            g.EndRound();
            Check(g.Hand.Count==Math.Min(10,target+1) && g.Hand[g.Hand.Count-1]==FieldRations,"Grain reserves a slot "+target);
            g.EndRound();
            Check(g.Hand.FindAll(x=>x==FieldRations).Count==1 && g.Play(g.Hand.IndexOf(FieldRations)) &&
                !g.Discard.Contains(FieldRations),"Retain and exhaust support");
        }
        var extra=RoadRun(codes["Land"]).Fight;
        int before=extra.Round;
        extra.Hand.Clear(); extra.Hand.Add(MountainExit); extra.Hand.Add(Guard);
        typeof(Battle).GetProperty("RetainHand").SetValue(extra,true,null);
        typeof(Battle).GetProperty("ExtraTurns").SetValue(extra,1,null);
        extra.EndRound();
        Check(extra.Round==before && extra.IsExtraTurn && extra.Hand.Count==6 && extra.Hand[0]==Guard &&
            extra.Hand[1]==MountainExit && extra.Hand.FindAll(Battle.IsExit).Count==1,"Retain removes old exit before extra turn");
        var full=RoadRun(codes["Count6"]).Fight;
        full.Hand.Clear();
        while(full.Hand.Count<10) full.Hand.Add(Guard);
        typeof(Battle).GetProperty("RetainHand").SetValue(full,true,null);
        full.EndRound();
        Check(full.Hand.Count==10 && !full.Hand.Contains(FieldRations) && full.Play(0) && full.Hand[9]==FieldRations &&
            full.Play(0) && full.Hand.FindAll(x=>x==FieldRations).Count==1,"Deliver pending support on first free slot");
        var battle=RoadRun(codes["Count6"]).Fight;
        battle.Hand.Clear();
        typeof(Battle).GetField("grain",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(battle,20);
        Play(battle,Cavalry); Play(battle,Cavalry);
        var middle=battle.Riders[0];
        battle.Center.Health=1;
        Play(battle,Strike,battle.Center);
        Check(battle.RoadOpen && battle.RiderCapacity==3 && battle.Riders[0]==middle &&
            battle.RiderFile(0)==0 && !battle.Hand.Exists(Battle.IsExit),"Keep middle through escort");
        Play(battle,Cavalry); Play(battle,Cavalry); Play(battle,Cavalry);
        Check(battle.Riders.Count==3 && battle.RiderFile(0)==1 && battle.RiderFile(1)==2 &&
            battle.RiderFile(2)==0 && !battle.Riders.Contains(middle),"Replace oldest in its file");
        CheckOpeningVictory("SC75");
        Console.WriteLine("PASS Yiling routes, 4 professions, formations, support, withdrawal, 6 endings and campaign replay");
    }

    static Campaign BalanceCase(string key,string version="SC84",int round=1)
    {
        foreach(string line in System.IO.File.ReadLines("Tests/BalanceSC84.txt")) {
            if(!line.StartsWith(key+" ",StringComparison.Ordinal)) continue;
            string code=version+line.Substring(line.IndexOf('-'));
            Check(RunAction.TryRead(code,out _,out _,out _,out _,out var c) && c.ReplayCode==code &&
                c.Fight?.Round==round && c.Act==key[key.Length-1]-'0',"Valid battle prefix "+key);
            return c;
        }
        throw new Exception("Missing case "+key);
    }

    static void Balance84()
    {
        var old=BalanceCase("Fort1","SC83").Fight;
        Check(old.Boss.MaxHealth==400 && old.FortGuard==50 && old.Boss.Morale==10,"SC83 fort");
        var g=BalanceCase("Fort1").Fight;
        Check(g.Boss.MaxHealth==320 && g.FortGuard==30 && g.BossProtected && g.Boss.Fortifying,"Opening fort");
        Next(g);
        foreach(var unit in g.Enemies) Check(unit.Guard==30,"All four units protected");
        g.Center.Health=g.Enemies[1].Health=g.Enemies[2].Health=0;
        Next(g);
        Check(g.LastFortRound && g.Boss.Fortifying && g.Boss.Morale==0,"Third round warning");
        Play(g,Thunder);
        Next(g);
        Check(g.Round==3 && g.IsExtraTurn && g.Boss.Fortifying,"Extra turn does not advance siege");
        Next(g);
        Check(g.Round==4 && !g.Boss.Fortifying && g.Boss.Attacking && g.Boss.Guard==30,"Forced sortie");
        Next(g);
        Check(g.Round==5 && g.Boss.Morale==0 && g.ScheduledMorale(g.Boss,6)==1,"Round five warning");
        Play(g,Doubt,g.Boss);
        Next(g);
        Check(g.Round==6 && g.Boss.Morale==1 && g.Boss.Damage==g.Boss.Power+10,"Growth despite doubt");
        Play(g,Thunder);
        Next(g);
        Check(g.Round==6 && g.Boss.Morale==1,"Growth once per round");
        Play(g,Strike,g.Boss);
        Next(g);
        Check(g.Round==7 && g.Boss.Morale==2 && g.Boss.Damage==g.Boss.Power+20,"Growth despite hit");
        g=BalanceCase("Fort1").Fight;
        g.Center.Health=0;
        Next(g);
        int life=g.Boss.Health;
        g.ChangeMorale(-g.Morale);
        Play(g,Strike,g.Boss);
        Check(g.Boss.Attacking && g.Boss.Health==life && !g.Boss.Fortifying,"Blocked hit provokes early");
        g=BalanceCase("Zhao1").Fight;
        Check(!g.Boss.ScorchedEarth && g.Boss.Attacking && g.ScheduledMorale(g.Boss,6)==0,"Zhao Kuo unchanged");

        g=BalanceCase("Camp1").Fight;
        old=BalanceCase("Camp1","SC83").Fight;
        Check(g.DefendingCamp && g.Morale==old.Morale+2 && g.Guard==old.Guard,"Camp penalty -1");
        // The opening hand and treasures can add their own transient modifiers.
        g.ChangeMorale(4);
        Next(g); Next(old);
        Check(g.Round==2 && g.Morale==old.Morale+6 && g.Guard>=30,"Second camp round");
        Play(g,Thunder); Play(old,Thunder);
        Next(g); Next(old);
        Check(g.Round==2 && g.Morale==old.Morale+6,"Camp extra turn");
        Next(g); Next(old);
        Check(g.Round==3 && g.Morale==old.Morale+7 && g.Guard>=30,"Only camp penalty lifted");
        foreach(var battle in new[]{g,old}) foreach(var foe in battle.Enemies) foe.Doubt=true;
        Next(g); Next(old);
        Check(g.Round==4 && g.Morale==old.Morale+7,"No repeated refund");

        foreach(string key in new[]{"Bear1","Bear2","Bear3","Tiger2","White2","Ford2","Overseer1","Overseer2"}) {
            g=BalanceCase(key).Fight;
            bool second=key.EndsWith("2");
            if(key.StartsWith("Bear") || key.StartsWith("Tiger"))
                Check(g.Boss.IsBeast && g.ScheduledMorale(g.Boss,3)==(second?1:0),"Beast schedule "+key);
            else if(key=="White2") {
                Check(g.Special==Army.Disguise && g.ScheduledMorale(g.Enemies[1],3)==1 &&
                    g.ScheduledMorale(g.Enemies[2],3)==0,"Only one wing");
                g.Enemies[1].Health=0;
                Check(g.ScheduledMorale(g.Enemies[2],3)==1 && g.ScheduledMorale(g.Enemies[2],4)==0,"Surviving wing");
            } else if(key=="Ford2")
                Check(g.Special==Army.FordAmbush && g.EncounterPower(g.Boss,4)==3 && g.EncounterPower(g.Boss,6)==2,"Ford attack");
            else Check(g.Special==Army.Overseer && g.EncounterPower(g.Boss,3)==(second?3:2) &&
                g.EncounterPower(g.Boss,6)==2,"Overseer attack");
        }
        g=BalanceCase("Bear2").Fight;
        Next(g); Next(g);
        Check(g.Round==3 && g.Boss.Morale==1 && g.ScheduledMorale(g.Boss,4)==0,"Beast gains morale once");
        g=BalanceCase("Tumu3").Fight;
        Check(g.Tumu,"Tumu fixture");
        foreach(var foe in g.Enemies) Check(g.ScheduledMorale(foe,3)==1 &&
            g.ScheduledMorale(foe,4)==(foe==g.Boss?1:0) && g.ScheduledMorale(foe,5)==(foe==g.Boss?1:0) &&
            g.ScheduledMorale(foe,6)==0,"Tumu morale");
        for(int act=1;act<=3;act++) {
            g=BalanceCase("Pass"+act).Fight;
            Check(g.GuardingPass && g.PassPower(Slot.Boss,2)==6 && g.PassPower(Slot.Boss,3)==0 &&
                g.PassPower(Slot.Boss,4)==(act==1?6:act==2?8:10) && g.PassPower(Slot.Boss,6)==(act==1?6:act==2?10:12),"Pass "+act);
            if(act==1) continue;
            g=BalanceCase("Yong"+act).Fight;
            Check(g.Yongwang && g.EncounterPower(g.Boss,2)==act+1 && g.EncounterPower(g.Boss,3)==0 &&
                g.EncounterPower(g.Boss,4)==(act==2?3:6),"Fire "+act);
        }
        foreach(string version in new[]{"SC57S","SC83","SC84S","SC84"}) {
            bool modern=version.StartsWith("SC84");
            g=new Battle(6,version);
            var card=Battle.CardInfo(Straggler,version);
            Check(card.Unplayable!=modern && card.Exhaust==modern && card.Cost==(modern?2:0),"Straggler metadata");
            g.Hand.Clear();
            int m=g.Morale;
            int grain=g.Grain;
            g.Hand.Add(Straggler);
            Check(g.Morale==m-1 && g.Play(0)==modern,"Straggler penalty and play");
            if(modern) Check(g.Grain==grain-2 && g.Morale==m && g.Exhausted.Contains(Straggler) &&
                !g.Discard.Contains(Straggler),"Straggler exhausts without extra morale");
            g.Hand.Add(Straggler);
            Check(!g.Play(g.Hand.Count-1),"Insufficient grain or legacy");
            g.DiscardAt(g.Hand.Count-1);
            Check(g.Discard.Contains(Straggler),"Discard still cycles");
            g=new Battle(6,version);
            Play(g,ThirdDrum);
            Check(g.Morale==5 && g.Boss.Morale==-5,"Drum strength");
            Next(g);
            Check(g.Morale==(modern?0:5) && g.Boss.Morale==(modern?0:-5),"Drum duration "+version);
        }
        var stalled=BalanceCase("Stall1",round:81);
        g=stalled.Fight;
        Check(g.Morale==-1 && g.Play(g.Hand.IndexOf(Straggler)) && g.Morale==0 && g.Grain==1 &&
            System.Linq.Enumerable.Contains(stalled.Deck,Straggler),"Seed 3340 pays two grain and keeps the campaign card");
        while(g.State==Phase.Command && g.Round<86) {
            while(g.State==Phase.Command && g.Play(g.Hand.IndexOf(ShieldStrike),g.FrontTarget)) {}
            if(g.State==Phase.Command) Next(g);
        }
        Check(g.State==Phase.Held && g.Round==85 && RunAction.TryRead(stalled.ReplayCode,out _,out _),
            "Seed 3340 finishes the stalled wolf fight");
        Console.WriteLine("PASS SC84 Changping, Yian, elite timing, three bosses, Straggler and drum duration");
    }

    static void Balance101()
    {
        Check(Campaign.FirstMarchWorld==int.Parse(System.IO.File.ReadAllText("Assets/Resources/Jieting/OpeningWorlds.txt")),
            "Guided world matches the versioned encounter");
        const string sixth="SC101-6818947-Q1XR2XP1XP10C3XR2XP3XP0XP0XE0XK0XP00P32C4XR2XS0XC0XR2XB6XC0XR3XP3XP0XP1XE0XP12P30E0XP30P3XE0XC3XR3X";
        var run=RoadRun(sixth);
        var pack=run.Fight;
        Check(run.Row==6 && run.SkirmishesThisAct==4 && pack.LastWolfPounces && pack.Incoming==30 &&
            run.PreviousGroup(true)==0 && pack.Special==Army.None,"Sixth step counts as one wolf encounter");
        for(int i=0;i<3;i++) Check(pack.Enemies[i].IsWolf && pack.Enemies[i].MaxHealth==40,"Forty HP wolf");
        Check(RoadRun(sixth.Replace("SC101","SC100")).Fight.ZhaoVanguard,"Original opening remains a vanguard");
        pack.Center.Health=pack.Enemies[1].Health=1;
        Play(pack,Strike,pack.Center);
        Check(pack.Enemies[1].Damage==10 && pack.Enemies[2].Damage==10,"Two survivors do not pounce");
        Play(pack,Strike,pack.Enemies[1]);
        Check(pack.Enemies[2].Damage==20,"Last wolf pounces");
        Next(pack);
        Check(pack.Enemies[2].Damage==10,"Pounce consumed");

        var random=new RunRandom(101);
        foreach(var tier in new[]{SkirmishTier.Standard,SkirmishTier.Advanced})
            for(int i=0;i<200;i++) {
                var draw=SkirmishPools.Draw(tier,random,i%6,true);
                Check(draw.group!=5 && draw.group!=i%6 && (draw.group!=0 || draw.count==3),"Late pool and repeats");
            }
        Battle Fight(string version,int seed,Room room,int act) =>
            new Battle(1,version,new RunRandom(seed),new System.Text.StringBuilder(),room,act,new Campaign(1,version));
        foreach(int act in new[]{1,2,3}) foreach(var room in new[]{Room.Skirmish,Room.Elite,Room.Boss}) {
            var old=Fight("SC100",0,room,act);
            var current=Fight("SC101",0,room,act);
            foreach(var enemy in current.Enemies) {
                int hp=old.Enemies[(int)enemy.Slot].MaxHealth;
                int percent=act==1 ? 0 : room==Room.Skirmish ? (act==2?20:35) :
                    room==Room.Elite ? (act==2?25:40) : act==3 && enemy==current.Boss ? 20 : 0;
                Check(enemy.MaxHealth==(hp*(100+percent)+50)/100,"SC101 entry HP "+room+" "+act);
            }
            if(act==3 && room==Room.Boss)
                Check(current.ScheduledMorale(current.Boss,3)==1 && current.ScheduledMorale(current.Boss,4)==0 &&
                    current.ScheduledMorale(current.Boss,5)==1,"Third-act commander timing");
        }
        foreach(int seed in new[]{0,2}) {
            var elite=Fight("SC101",seed,Room.Elite,2);
            bool scripted=seed==0;
            Check(elite.EliteDisruption && elite.ScriptedEncounter==scripted,"Second-act elite type");
            void Wait() {
                foreach(var enemy in elite.Enemies) enemy.Doubt=true;
                Next(elite);
            }
            Wait(); Wait();
            Check(elite.Round==3 && elite.Hand.Count==(scripted?4:5) && elite.FormationBonus==(scripted?0:-1) &&
                elite.PlanFor(elite.Boss).Morale==1,"Elite disruption and morale warning");
            Play(elite,Thunder);
            Next(elite);
            Check(elite.IsExtraTurn && elite.Hand.Count==5 && elite.FormationBonus==0 && elite.Boss.Morale==0,
                "Only the normal third turn is disrupted");
            Wait();
            Check(elite.Round==4 && elite.Boss.Morale==1 && elite.FormationBonus==0,"Elite gains morale once");
        }
        CheckOpeningVictory("SC101");
        Console.WriteLine("PASS SC101 guided wolves, encounter pools, health scaling, disruption, morale and replay");
    }

    static void Balance85()
    {
        foreach(string version in new[]{"SC84","SC85"}) {
            bool current=version=="SC85";
            var g=BalanceCase("Rampart1",version).Fight;
            for(int r=1;r<=5;r++) {
                Check(g.Round==r && g.Center.Guard==20 && g.Boss.Guard==10 && g.Boss.Morale==0,"Wall guard "+r);
                Check(g.ScheduledMorale(g.Boss,r+1)==(current && r==5?1:0),"Wall forecast "+r);
                if(r==5) break;
                foreach(var unit in g.Enemies) unit.Doubt=true;
                Next(g);
            }
            if(current) Check(g.EncounterIntent(g.Center)=="下轮停补防","Wall warning");
            Play(g,Thunder);
            Next(g);
            Check(g.Round==5 && g.IsExtraTurn && g.Boss.Morale==0,"Extra turn before breach");
            foreach(var unit in g.Enemies) unit.Doubt=true;
            Next(g);
            Check(g.Round==6 && g.Center.Guard==(current?0:20) && g.Boss.Guard==(current?0:10) &&
                g.Boss.Morale==(current?1:0) && g.Boss.Attacking,"Wall expires and boss still attacks");
            Play(g,Thunder);
            Next(g);
            Check(g.Round==6 && g.Boss.Morale==(current?1:0),"No extra morale");
            Next(g);
            Check(g.Round==7 && g.Boss.Morale==(current?1:0) && g.Center.Guard==(current?0:20),"No repeat");
            g=BalanceCase("Overseer1",version).Fight;
            Check(g.EncounterPower(g.Boss,2)==0 && g.EncounterPower(g.Boss,3)==2,"First act unchanged");
            g=BalanceCase("Overseer2",version).Fight;
            Check(g.EncounterPower(g.Boss,2)==(current?3:0) && g.EncounterPower(g.Boss,3)==3 &&
                g.EncounterPower(g.Boss,4)==0 && g.EncounterPower(g.Boss,6)==2,"Overseer sequence");
            g=BalanceCase("Ford2",version).Fight;
            Check(g.Enemies[1].Damage==(current?20:10) && g.Enemies[2].Damage==(current?20:10) &&
                g.EncounterPower(g.Boss,2)==(current?3:2) && g.EncounterPower(g.Boss,4)==3 &&
                g.EncounterPower(g.Boss,6)==2,"Ford sequence");
            g=BalanceCase("White2",version).Fight;
            var old=BalanceCase("White2").Fight;
            Check(g.EncounterPower(g.Boss,1)==0 && g.EncounterPower(g.Boss,2)==old.EncounterPower(old.Boss,2) && g.EncounterPower(g.Boss,3)==(current?4:1) &&
                g.EncounterPower(g.Boss,4)==1 && g.ScheduledMorale(g.Enemies[1],3)==1,"Disguise sequence");
        }
        var wall=BalanceCase("Rampart1","SC85").Fight;
        for(int r=1;r<5;r++) {
            foreach(var unit in wall.Enemies) unit.Doubt=true;
            Next(wall);
        }
        wall.Center.Health=1;
        wall.ChangeMorale(5);
        Play(wall,Strike,wall.Center);
        Check(!wall.Center.Alive && wall.ScheduledMorale(wall.Boss,6)==0,"Break cancels warning");
        foreach(var unit in wall.Enemies) Check(unit.Guard==0,"Break clears guards");
        Next(wall);
        Check(wall.Round==6 && wall.Boss.Morale==0,"Break prevents growth");
        Console.WriteLine("PASS SC85 wall and second-act elite timing");
    }

    static void IntentIcons()
    {
        var seen=new System.Collections.Generic.HashSet<IntentIcon>();
        var formations=new System.Collections.Generic.HashSet<Army>();
        int rows=0;
        void Inspect(Battle battle) {
            foreach(var e in battle.Enemies) {
                var plan=battle.PlanFor(e);
                if(!e.Alive) {
                    Check(plan.Now.Icon==IntentIcon.None && plan.Next.Icon==IntentIcon.None && plan.Morale==0,"No dead actions");
                    continue;
                }
                rows++;
                foreach(var mark in new[]{plan.Now,plan.Also,plan.Next}) {
                    if(mark.Icon==IntentIcon.None) continue;
                    seen.Add(mark.Icon);
                    foreach(char c in mark.Number) Check("0123456789+−×".Contains(c),"Numeric intent only");
                }
                var attack=plan.Now.Icon==IntentIcon.Attack ? plan.Now : plan.Also;
                Check((attack.Icon==IntentIcon.Attack)==e.Attacking,"Attack matches execution "+e.Intent);
                if(e.Attacking && !battle.Executing) {
                    int other=e.Damage-e.PredictedHit;
                    string expected=e.Strikes==1 ? e.Damage.ToString() : other==e.PredictedHit ?
                        e.PredictedHit+"×2" : e.PredictedHit+"+"+other;
                    Check(attack.Number==expected && attack.Amount==e.PredictedHit &&
                        attack.Second==(e.Strikes==1 ? (int?)null : other),"Damage matches actual strikes "+e.Intent);
                }
                if(e.Doubt && !battle.Executing) Check(plan.Now.Icon==IntentIcon.Wait,"Doubt cancels action");
            }
        }
        foreach(string list in new[]{"ChapterEncounters","BalanceViewsSC84","BalanceViewsSC85","Rebels"}) {
            foreach(string line in System.IO.File.ReadLines("Tests/"+list+".txt")) {
                string code=line.Split(' ')[1];
                var run=RoadRun(code);
                var g=run.Fight;
                if(list=="ChapterEncounters") formations.Add(g.Special);
                for(int i=0;i<5 && g!=null && g.State==Phase.Command;i++) {
                    string before=run.ReplayCode;
                    Inspect(g);
                    Inspect(g);
                    Check(run.ReplayCode==before,"Inspection leaves the replay unchanged");
                    Next(g);
                }
            }
        }
        Check(formations.Count==Enum.GetValues(typeof(Army)).Length-1,"Every chapter formation");
        var pass=PassStart(2).Fight;
        Play(pass,Charge,pass.Center);
        Check(pass.PlanFor(pass.Enemies[1],true).Now.Number=="4" &&
            pass.PlanFor(pass.Enemies[2],true).Now.Number=="5" && pass.Incoming==0,"Preview both wings without committing");
        var fight=Encounter(Room.Elite,b=>b.Boss.Order==EnemyOrder.Claw);
        Check(fight.PlanFor(fight.Boss).Now.Number=="10×2","Claws use the ordinary attack");
        Play(fight,Scout);
        Inspect(fight);
        Check(fight.PlanFor(fight.Boss).Next.Icon!=IntentIcon.None,"Scouted next order");
        fight=Encounter(Room.Elite,b=>b.Enemies[1].Covering);
        Check(fight.PlanFor(fight.Enemies[1]).Now.Icon==IntentIcon.Guard &&
            fight.PlanFor(fight.Center).Also.Icon==IntentIcon.None && fight.PlanFor(fight.Boss).Also.Icon==IntentIcon.None,
            "Cover belongs only to the provider");
        fight=Encounter(Room.Elite,b=>{
            if(b.Boss.Name!="先锋") return false;
            b.Center.Health-=5;
            return b.Enemies[2].Order==EnemyOrder.Heal;
        });
        Inspect(fight);
        var healer=fight.Enemies[2];
        Check(fight.PlanFor(healer).Now.Icon==IntentIcon.Heal && fight.PlanFor(healer).Now.Number=="+5","Actual heal");
        fight.Center.Health=fight.Center.MaxHealth;
        Check(fight.PlanFor(healer).Now.Icon==IntentIcon.Attack,"Invalid heal falls back to attack");
        fight=Encounter(Room.Elite,b=>b.WolfPack && !b.Enemies[1].Alive && !b.Enemies[2].Alive);
        Inspect(fight);
        Next(fight);
        Next(fight);
        Play(fight,Strike,fight.Center);
        Play(fight,Strike,fight.Center);
        Check(fight.PlanFor(fight.Enemies[1]).Now.Number=="20+10","Unequal pack strikes");
        fight=RoadRun(System.IO.File.ReadAllText("Assets/Resources/Jieting/StoryFinal.txt").Trim()).Fight;
        Check(fight.PlanFor(fight.Boss).Now.Number=="100" && fight.PlanFor(fight.Boss).Next.Number=="200","Final forecast");
        for(var icon=IntentIcon.Attack;icon<=IntentIcon.Wait;icon++) Check(seen.Contains(icon),"Missing icon "+icon);
        Console.WriteLine($"PASS {formations.Count} chapter formations, {rows} intent reads, 8 icons and idle");
    }

    static void CardProgress()
    {
        var roll=typeof(Campaign).GetMethod("RollCards",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        foreach(string version in new[]{"SC99","SC102"})
        foreach(var role in new[]{StarterSet.Cavalry,StarterSet.Archer,StarterSet.Infantry,StarterSet.Shield}) {
            var full=new Campaign(1,"SC98",0,role);
            var groups=CardGroup.For(role);
            var expected=new System.Collections.Generic.HashSet<Card>(CardGroup.Shared.Cards);
            for(int wins=0;wins<=6;wins++) {
                int stage=CardGroup.Stage(wins);
                if(CardGroup.Thresholds[stage]==wins)
                    foreach(var card in groups[stage].Cards)
                        Check(expected.Add(card) && CardGroup.WinsFor(card)==wins,"Unique group "+card);
                var c=new Campaign(1,version,0,role,startingWins:wins);
                var copy=RoadRun(c.ReplayCode);
                var regular=c.RegularCards();
                var all=new System.Collections.Generic.HashSet<Card>(regular);
                all.UnionWith(c.TianCards(true));
                Check(all.SetEquals(expected) && System.Linq.Enumerable.SequenceEqual(c.Deck,full.Deck) &&
                    copy.StartingWins==wins && copy.BossWins==0 && copy.NewGroup==null &&
                    System.Linq.Enumerable.SequenceEqual(regular,copy.RegularCards()),"Pool and snapshot "+role+wins);
                Check(regular.FindAll(x=>Battle.RankOf(x)==CardRank.Di).Count>=3,"Event books "+role);
                if(wins==6) Check(System.Linq.Enumerable.SequenceEqual(full.RegularCards(),regular) &&
                    System.Linq.Enumerable.SequenceEqual(full.TianCards(true),c.TianCards(true)),"Full SC98 pool "+role);
                for(int i=0;i<30;i++) foreach(bool shop in new[]{true,false}) {
                    var cards=(Card[])roll.Invoke(c,new object[]{shop});
                    Check(new System.Collections.Generic.HashSet<Card>(cards).Count==cards.Length &&
                        Array.TrueForAll(cards,k=>shop?expected.Contains(k):regular.Contains(k)) && c.BossWins==0,
                        "Only unlocked cards "+role);
                    if(version=="SC102" && !shop)
                        Check(cards.Length==4 && Array.TrueForAll(cards,k=>!System.Linq.Enumerable.Contains(c.Deck,k)),
                            "No starting deck cards in battle rewards "+role+wins);
                }
                // Settle a real Changping combat at each boundary. Keep both
                // possible chapter reward slots free for their existing prizes.
                typeof(Campaign).GetProperty("Current").SetValue(c,Room.Boss,null);
                typeof(Campaign).GetProperty("Row").SetValue(c,c.Map.BossRow,null);
                typeof(Campaign).GetProperty("OnMap").SetValue(c,false,null);
                var g=new Battle(1,version,new RunRandom(1),new System.Text.StringBuilder(),Room.Boss,1,c);
                typeof(Campaign).GetProperty("Fight").SetValue(c,g,null);
                foreach(var unit in g.Enemies) unit.Health=0;
                g.Boss.Health=1;
                Play(g,Strike,g.Boss);
                c.VictoryRewards();
                bool unlock=wins==0 || wins==1 || wins==3 || wins==5;
                Check(c.BossWins==1 && (c.NewGroup!=null)==unlock && c.CardRewards.Count==4,"Boss counted once "+role+wins);
                if(version=="SC102") Check(!System.Linq.Enumerable.Any(c.CardRewards,Battle.IsStarter),"No boss starters "+role+wins);
                if(unlock) Check(System.Linq.Enumerable.Any(c.CardRewards,x=>CardGroup.WinsFor(x)==wins+1 &&
                    Battle.RankOf(x)!=CardRank.Tian),"New regular choice "+role+wins);
                Check(c.Continue() && c.BossWins==1 && c.NewGroup==null,"Skip keeps progress "+role);
            }
        }
        foreach(string bad in new[]{"SC99-1-K00Q1X","SC99-1-K07Q1X","SC99-1-K1XQ1X","SC99-1-K01K02Q1X","SC98-1-K01Q1X"})
            Check(!RunAction.TryRead(bad,out _,out _),"Invalid boss progress "+bad);
        foreach(string row in System.IO.File.ReadAllLines("Tests/Yiling.txt")) {
            var fields=row.Split(' ');
            if(fields[0]!="六旗俱归" && fields[0]!="六旗破吴") continue;
            var old=RoadRun(fields[1]);
            Check(old.BossWins==old.Act-(old.Fight.Withdrew?1:0),"Old victory versus withdrawal "+fields[0]);
        }
        var clear=RoadRun(System.IO.File.ReadAllText("Tests/ChapterVictorySC99.txt").Trim());
        Check(clear.Complete && clear.BossWins==3 && clear.CardWins==3,"Three boss victories");
        CheckOpeningVictory("SC98");
        CheckOpeningVictory("SC100");
        CheckOpeningVictory("SC102");
        Check(RoadRun("SC101-6818947-Q1XR2XP1XP10").CardRewards[0]==Retreat,"Legacy starter reward");
        Console.WriteLine("PASS SC99 and SC102 profession pools, starter exclusion, boss milestones, unlock drafts, skip, withdrawal and replay");
    }

    static void Main(string[] args)
    {
        if(args.Length==0 || Array.IndexOf(args,"--hand-values")>=0) { HandValues(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--card-progress")>=0) { CardProgress(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--intent-icons")>=0) { IntentIcons(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--priority-consequences")>=0) { PriorityConsequences(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--elite-treasure")>=0) {
            EliteTreasure();
            if(args.Length>0) { DropRates(); return; }
        }
        if(args.Length==0 || Array.IndexOf(args,"--balance101")>=0) { Balance101(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--balance85")>=0) { Balance85(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--balance84")>=0) { Balance84(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--rebels")>=0) { RebelChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--skirmish-balance")>=0) { SkirmishBalance(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--aftermath")>=0) { AftermathChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--yiling")>=0) { YilingChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--tian")>=0) { TianRewards(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--yongwang")>=0) { YongwangChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--wujiang")>=0) { WujiangChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--final-boss")>=0) { FinalBossChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--memorial")>=0) { Memorial(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--route-choices")>=0) { RouteChoices(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--battle-review")>=0) { BattleReviews(); if(args.Length>0) { XiangfanOrders(); return; } }
        if(args.Length==0 || Array.IndexOf(args,"--chapter-tiers")>=0) { ChapterTiers(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--scout-leak")>=0) { ScoutLeak(); if(args.Length>0) { ZhaoEncounters(); return; } }
        if(args.Length==0 || Array.IndexOf(args,"--encounter-pacing")>=0) { EncounterPacing(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--chapter-fights")>=0) { ChapterFights(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--skirmish-pools")>=0) { FirstActPools(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--tutorial-wolf")>=0) { TutorialWolf(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--benefits")>=0) { BenefitTracking(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--no-scout")>=0) { ScoutRemoval(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--openings")>=0) { RandomOpenings(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--orders")>=0) { EncounterOrders(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--turn-in")>=0) { TurnInGoods(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--consequences")>=0) { Consequences(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--road")>=0) { RoadEvents(); if(args.Length>0) return; }
        if(Array.IndexOf(args,"--scale-balance")>=0) {
            CheckThreeActs(PreviousCampaign,1000);
            CheckThreeActs("SC54",1000);
            CheckThreeActs(Campaign.Version,1000);
            return;
        }
        if(args.Length==0 || Array.IndexOf(args,"--era")>=0) CheckThreeActs(Campaign.Version,1000);
        if(args.Length==0 || Array.IndexOf(args,"--shop-refresh")>=0) { ShopRefresh(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--medicine")>=0) { Medicine(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--cards98")>=0) { CardBalance98(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--basic-guard")>=0) { BasicGuard(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--scale")>=0) { ExpandedStats(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--cavalry")>=0) { CavalrySchoolChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--card-labels")>=0) { CardLabels(); if(args.Length>0) return; }
        if(Array.IndexOf(args,"--profession")>=0) {
            XiangfanOrders();
            History();
            Console.WriteLine("PASS profession act counts, double battle, transition and recall");
            return;
        }
        if(args.Length==0 || Array.IndexOf(args,"--archer")>=0) { ArcherChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--shield")>=0) { ShieldChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--dismantle")>=0) { DismantleChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--infantry")>=0) { InfantryChecks(); if(args.Length>0) return; }
        if(args.Length==0 || Array.IndexOf(args,"--tongguan")>=0) {
            RandomDrums();
            TongguanChecks();
            if(args.Length>0) return;
        }
        if(Array.IndexOf(args,"--changping-balance")>=0) { ChangpingBalance(); return; }
        if(args.Length==0 || Array.IndexOf(args,"--bitiguan")>=0) { BitiguanChecks(); if(args.Length>0) return; }
        if(Array.IndexOf(args,"--allies")>=0) { AllyFormationChecks(); return; }
        if(Array.IndexOf(args,"--tumu")>=0) { TumuChecks(); return; }
        Mobei();
        if(Array.IndexOf(args,"--mobei")>=0) return;
        Yian();
        if(Array.IndexOf(args,"--yian")>=0) return;
        if(Array.IndexOf(args,"--era48")>=0) { CheckThreeActs("SC48"); Console.WriteLine("PASS 1000 SC48 campaigns"); return; }
        if(Array.IndexOf(args,"--era49")>=0) { CheckThreeActs("SC49"); Console.WriteLine("PASS 1000 SC49 campaigns"); return; }
        if(Array.IndexOf(args,"--era50")>=0) { CheckThreeActs("SC50"); Console.WriteLine("PASS 1000 SC50 campaigns"); return; }
        if(Array.IndexOf(args,"--era51")>=0) { CheckThreeActs("SC51"); Console.WriteLine("PASS 1000 SC51 campaigns"); return; }
        if(Array.IndexOf(args,"--era")>=0) { CheckThreeActs(PreviousCampaign); Console.WriteLine($"PASS 1000 {PreviousCampaign} campaigns"); return; }
        StarterComposition();
        CampChoices();
        OpeningTreasures();
        EnemyHealthFloor();
        CardRanks();
        RankedRewards();
        CavalryTags();
        DistanceTools();
        RiderSupport();
        CavalrySupport();
        ChargeSupport();
        CardBonuses();
        LeadChargeChecks();
        LongRaidChecks();
        DamageStatuses();
        StrongholdReward();
        PaperStrategyReward();
        FloodReward();
        XiangfanOrders();
        History(); Piles(); Riders(); Effects(); Inventory(); Saddle(); NewTreasures(); Exchange(); Targets(); EnemySequence(); Reproducibility(); MysteryRooms(); Wolves(); Bandits(); Tigers(); NegativeMorale(); Bears(); Marauders(); Thieves(); BuffPriority(); RoutedSoldiers(); ZhaoEncounters(); KillRequired(); CardRewards(); DropRates(); NewKits(); Campaigns(); Quartermaster(); Changping(); Fortification(); QingyePlacement(); TemporaryCards();
        for(int seed=0;seed<100;seed++) {
            var g=new Battle(seed,PreviousSingle);
            for(int i=0;i<8 && g.State==Phase.Command;i++) {
                Check(g.Hand.Count==5 && g.Grain==3,"Turn start");
                if(seed%2==0) Play(g,Doubt);
                Next(g);
            }
            Check(g.State==Phase.Overrun || (g.State==Phase.Command && g.Round==9),"Survival never wins");
        }
        Console.WriteLine("PASS "+checks+" checks");
    }
}
