// Same shield opening as BalanceOpening. Intentionally skip all defenses to
// distinguish a free win from a fight whose damage is blockable by good play.
using System;
using System.Linq;
using Shachang;

static class ShieldPressure
{
    static void Main(string[] args)
    {
        Console.WriteLine("seed,result,rounds,loss");
        for(int seed=0;seed<int.Parse(args[0]);seed++) {
            var c=new Campaign(seed,Campaign.Version,0,StarterSet.Shield);
            if(c.Council && !(c.Decide(2) && c.Continue())) throw new Exception("council");
            if(!c.Enter(0)) throw new Exception("first room");
            var g=c.Fight;
            if(!g.Routed) continue;
            if(g.Enemies.Count(e=>e.Alive)!=1 || !g.Center.Alive || c.Deck.Any(k=>
                k!=Card.ShieldStrike && k!=Card.ShieldGuard && k!=Card.ShieldSummon && k!=Card.ShieldWall))
                throw new Exception("review opening");
            int start=g.Health;
            for(int i=0;i<80 && g.State==Phase.Command;i++) {
                while(g.State==Phase.Command && g.Play(g.Hand.IndexOf(Card.ShieldStrike),g.Center)) {}
                if(g.State==Phase.Command) g.EndRound();
            }
            if(!RunAction.TryRead(c.ReplayCode,out _,out _,out _,out _,out var copy) ||
               copy.Fight.State!=g.State || copy.Fight.Health!=g.Health || copy.Fight.Round!=g.Round)
                throw new Exception("pressure replay "+seed);
            Console.WriteLine($"{seed},{g.State},{g.Round},{start-g.Health}");
        }
    }
}
