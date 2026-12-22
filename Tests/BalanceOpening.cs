using System;
using System.Linq;
using Shachang;

// Independent upper bound on direct damage before the first rumor. No scoring
// policy. This certificate applies only to the audited four-card starter kit.
static class BalanceOpening
{
    internal static void Check(int seeds)
    {
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        Console.WriteLine("seed\tcolumn\topening\tenemyHP\trumor\tmaxHit\tremaining\tmorale\tnextHit\tzeroLock\treplay");
        for(int seed=0;seed<seeds;seed++) {
            var initial=new Campaign(seed,Campaign.Version,0,StarterSet.Shield);
            if(initial.Council && !(initial.Decide(2) && initial.Continue())) throw new Exception("council");
            for(int col=0;col<initial.Map.Width(1);col++) {
                if(!initial.CanEnter(col)) continue;
                if(!RunAction.TryRead(initial.ReplayCode,out _,out _,out _,out _,out var c) || !c.Enter(col))
                    throw new Exception(initial.ReplayCode);
                var g=c.Fight;
                if(!g.Routed) continue;
                if(g.Enemies.Count(e=>e.Alive)!=1 || !g.Center.Alive || g.Treasures.Count!=0 || g.Bag.Count!=0 ||
                    g.LegacyShieldAttack || c.Deck.Any(k=>k!=Card.ShieldStrike && k!=Card.ShieldGuard &&
                        k!=Card.ShieldSummon && k!=Card.ShieldWall))
                    throw new Exception("Review shield damage sources "+c.ReplayCode);
                string hand=string.Join(",",g.Hand);
                bool rumor=g.Center.SpreadingRumor;
                int hp=g.Center.Health;
                while(g.State==Phase.Command && g.Play(g.Hand.IndexOf(Card.ShieldStrike),g.Center)) {}
                int remaining=g.Center.Health;
                if(g.State==Phase.Command) g.EndRound();
                int next=g.PreviewAttack(Card.ShieldStrike,g.Center);
                // Temporary morale loss alone cannot certify a permanent lock.
                bool locked=remaining>0 && rumor && next==0 && !g.TimedRumor;
                Console.WriteLine(string.Join("\t",seed,col,hand,hp,rumor?1:0,hp-remaining,remaining,g.Morale,next,locked?1:0,c.ReplayCode));
            }
        }
    }
}
