// Test-only probes compiled into the balance executables, never Unity.
using System;
using System.Linq;
using Shachang;

static class RumorChecks
{
    static void Check(bool ok,string message)
    {
        if(!ok) throw new Exception(message);
    }

    static Battle Start(int seed)
    {
        var c=new Campaign(seed,Campaign.Version,0,StarterSet.Shield);
        if(c.Council) Check(c.Decide(2) && c.Continue(),"council");
        Check(c.Enter(0),"enter");
        return c.Fight;
    }

    internal static void Run(bool variant)
    {
        var g=Start(8);
        Check(g.Routed && g.Center.SpreadingRumor && g.Morale==0,"seed 8 initial intent");
        Check(g.Play(g.Hand.IndexOf(Card.ShieldStrike),g.Center),"attack");
        g.EndRound();
        Check(g.Morale==-1 && g.PreviewAttack(Card.ShieldStrike,g.Center)==0,"rumor");
        for(int r=2;r<=3;r++) {
            if(variant) Check(g.Round==r && g.Center.Attacking && g.Morale==-1,"shared lockout");
            g.EndRound();
        }
        Check(g.Round==4 && (variant ? g.Morale==0 && g.PreviewAttack(Card.ShieldStrike,g.Center)>0 : g.Morale<0),"turn four");
        if(!variant) return;
        g=Start(8);
        g.Center.Doubt=true;
        g.EndRound();
        Check(g.Morale==0 && g.Center.SpreadingRumor,"doubt did not start cooldown");
        g.EndRound();
        g.Hand.Add(Card.Thunder);
        Check(g.Play(g.Hand.Count-1),"extra turn");
        g.EndRound();
        Check(g.IsExtraTurn && g.Round==3 && g.Morale==-1,"extra turn does not tick cooldown");
        g.EndRound();
        Check(g.Round==4 && g.Morale==-1,"two normal rounds");
        g.EndRound();
        Check(g.Round==5 && g.Morale==0,"expiry after extra turn");
        int tested=0,casts=0,recasts=0;
        for(int seed=0;seed<800 && tested<40;seed++) {
            var c=new Campaign(seed,Campaign.Version,0,StarterSet.Shield);
            var b=new Battle(seed,Campaign.Version,new RunRandom(seed),new System.Text.StringBuilder(),Room.Skirmish,2,c);
            if(!b.Routed || b.Enemies.Count(e=>e.Alive)<2) continue;
            int release=0;
            for(int r=1;r<=8 && b.State==Phase.Command;r++) {
                int count=b.Enemies.Count(e=>e.SpreadingRumor);
                Check(b.Morale==(r<release?-1:0) && count<=(r<release?0:1),"multi rumor");
                Check(b.Enemies.Where(e=>e.Alive).All(e=>e.Attacking || e.SpreadingRumor),"no skipped actions");
                if(count==1) { if(release>0) recasts++; casts++; release=r+3; }
                b.EndRound();
            }
            tested++;
        }
        Check(tested>=10 && recasts>0,"multi coverage");
        Console.WriteLine("PASS seed 8, expiry, doubt, extra turn, multi="+tested+", casts="+casts+", recasts="+recasts);
    }
}
