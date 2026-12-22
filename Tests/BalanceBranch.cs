using System;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using System.Linq;
using Shachang;

// Optional second pass over the exact same compiled runner. The branch starts
// before the decision, so the cost, treasure rolls and draw RNG remain real.
static class BalanceBranch
{
    delegate string Policy(Battle g,bool careful,HashSet<Card> played);
    delegate Campaign Restore(string replay);
    static void Main(string[] args)
    {
        var engine=typeof(Campaign).Assembly.GetType("Balance",true);
        const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
        var replay=(Restore)Delegate.CreateDelegate(typeof(Restore),engine.GetMethod("Replay",flags));
        var play=(Policy)Delegate.CreateDelegate(typeof(Policy),engine.GetMethod("Fight",flags));
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        Console.WriteLine("role\tpolicy\tseed\tchoice\tstart\tmeritCost\titemsLost\tresult\tend\trounds\treplay");
        bool yian=args.Length>0 && args[0]=="--yian";
        foreach(var dir in args.Skip(yian?1:0)) {
            var target=new Dictionary<string,string>();
            foreach(var line in File.ReadLines(dir+"/fights.tsv").Skip(1)) {
                var row=line.Split('\t');
                if(row[5]=="Boss" && (yian ? row[6]=="李牧" : row[6]=="廉颇" || row[6]=="赵括"))
                    target.Add(row[0]+"-"+row[1],row[14]);
            }
            foreach(var line in File.ReadLines(dir+"/runs.tsv").Skip(1)) {
                var row=line.Split('\t');
                if(!target.TryGetValue(row[0]+"-"+row[1],out var expected)) continue;
                string code=row[6];
                int offset=code.IndexOf('H');
                foreach(int choice in yian ? new[]{1,2,3} : new[]{1,2}) {
                    var c=replay(code.Substring(0,offset));
                    int merit=c.Merit,items=c.Equipment.Count;
                    if(yian && choice==2 && merit<Campaign.UniteCost) continue;
                    if(!(yian ? c.Yian : c.Changping) || !c.AwaitingDecision || !c.Decide(choice) || !c.Continue() || !c.Enter(0))
                        throw new Exception("Review decision prefix "+code);
                    var g=c.Fight;
                    int start=g.Health,paid=merit-c.Merit,lost=items-c.Equipment.Count;
                    string result=play(g,row[0]=="guard",null);
                    if(code[offset+1]-'0'==choice && (result!=expected || !code.StartsWith(c.ReplayCode,StringComparison.Ordinal)))
                        throw new Exception("Factual branch diverged "+code);
                    if(replay(c.ReplayCode).Health!=c.Health) throw new Exception("Branch replay");
                    Console.WriteLine(string.Join("\t",Path.GetFileName(dir),row[0],row[1],yian ? c.Order.ToString() : g.Boss.Name,start,paid,lost,result,g.Health,g.Round,c.ReplayCode));
                }
            }
        }
    }
}
