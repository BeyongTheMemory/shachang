using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using Shachang;

// Compile with Battle.cs, Campaign.cs, Chronicle.cs and ChronicleText.cs from Assets/Scripts.
static class ChronicleChecks
{
    static void Check(bool ok,string msg) { if(!ok) throw new Exception(msg); }
    static void Main()
    {
        Console.OutputEncoding=new System.Text.UTF8Encoding(false);
        var book=new Chronicle();
        var migrated=new Chronicle{version=1};
        migrated.echoCounts=new int[14];
        migrated.echoCounts[13]=1;
        migrated.UpgradeLetters();
        Check(migrated.Valid && migrated.echoCounts[13]==1 && migrated.echoCounts[14]==0,"SC93 letters");
        migrated.Prove(54);
        migrated.Prove(54);
        Check(migrated.Collected()==1 && migrated.First(54).run==0 && !migrated.Unread(),"proof only");
        migrated.legacy=migrated.serial;
        var seen=new HashSet<string>();
        var keys=new HashSet<int>();
        foreach(var file in Directory.GetFiles("Tests","*.txt").OrderBy(x=>x)) {
            foreach(Match m in Regex.Matches(File.ReadAllText(file),@"SC\d+[A-Z]*-\d+-[0-9A-Z]+")) {
                var code=m.Value;
                if(!seen.Add(code) || !RunAction.TryRead(code,out _,out _,out _,out _,out var run) || run==null) continue;
                int id=book.Begin();
                book.Observe(run,id,true);
                if(run.AwaitingVisit && !run.ChooseVisit(0)) run.ChooseVisit(1);
                book.Observe(run,id,true);
                string after=run.ReplayCode;
                int echoes=book.echoCounts.Sum(),total=book.counts.Sum(x=>x.total),visits=book.visits.Sum();
                book.Observe(run,id,true);
                Check(book.Valid && !book.Unread() && after==run.ReplayCode,"invalid or mutated run "+file);
                Check(book.echoCounts.Sum()==echoes && total==book.counts.Sum(x=>x.total) && visits==book.visits.Sum(),"duplicate "+file);
                Check(book.pages.Sum(e=>e.replay?.Length??0)<=160*1024,"replay budget");
                foreach(var e in book.pages.Where(e=>e.run==id)) {
                    if(e.page.echo!=0) Check(!string.IsNullOrEmpty(e.page.choice) && !string.IsNullOrEmpty(e.page.result),"echo detail");
                    if(e.replay==null || !keys.Add(e.Key)) continue;
                    Check(RunAction.TryRead(e.replay,out _,out _,out _,out _,out var play) && play!=null,"replay "+file+" "+e.Key);
                    var page=play.ReadOutcome();
                    Check(page!=null && page.chapter==e.page.chapter && page.ending==e.page.ending,"wrong replay "+file+" "+e.Key);
                }
            }
        }
        Console.WriteLine("Campaigns "+book.serial+" collected "+book.Collected()+" echoes "+string.Join(",",book.echoCounts.Skip(1)));
        var catalog=ChronicleText.Chapters;
        Check(catalog.Length==12 && catalog.Sum(c=>c.Ends.Length)==37,"catalog");
        for(int c=0;c<12;c++) {
            Console.WriteLine(catalog[c].Name+" "+book.Collected(c)+"/"+catalog[c].Ends.Length);
            Check(book.visits[c]>0 && book.Collected(c)>0,"missing chapter "+c);
            for(int j=0;j<catalog[c].Ends.Length;j++) {
                int key=c*10+j;
                Check(book.pages.Count(e=>e.Key==key)<=4,"unbounded history");
                Check(book.Stat(key)!=null && keys.Contains(key),"missing replay "+key);
            }
        }
        Check(book.Valid && book.Collected()==37 && !book.Unread(),"all outcomes");
        Check(book.echoCounts.Skip(1).All(n=>n>0),"all letters");
        for(int i=1;i<=14;i++) if(i!=13) Check(book.pages.Exists(e=>e.page.echo==i),"lost letter "+i);
        Check(book.memorialRun>0 && book.Latest(91)!=null,"missing memorial");
        Check(ChronicleText.Names.Length==15 && ChronicleText.Lives.Length==15 &&
              ChronicleText.Home.Length==15 && ChronicleText.Home.All(ch=>book.Collected(ch)>0),"people");
        var shop=File.ReadLines("Tests/Yiling.txt").First(l=>l.StartsWith("ShopExit ")).Split(' ')[1];
        Check(RunAction.TryRead(shop,out _,out _,out _,out _,out var yiling),"shop fixture");
        migrated.tracked=51;
        migrated.Observe(yiling,migrated.Begin());
        Check(migrated.Unread(5) && migrated.Latest(51).page.shop && migrated.tracked==-1,"new stamp and route");
        for(int j=0;j<10;j++) migrated.Observe(yiling,migrated.Begin());
        Check(migrated.Stat(51).total==11 && migrated.First(51).run==1 && migrated.Latest(51).run==11 &&
            migrated.pages.Count==3 && migrated.Best(51)==migrated.First(51),"first/latest/best");
        // Force eviction even when the fixture transcripts are short.
        foreach(var e in book.pages) e.replay=new string('X',RunAction.MaxCodeLength);
        book.Observe(yiling,book.Begin());
        Check(book.Valid && book.Collected()==37 && book.pages.Exists(e=>e.replay==null) &&
            book.pages.Sum(e=>e.replay?.Length??0)<=160*1024 && !string.IsNullOrEmpty(book.Latest(51).replay),
            "eviction should preserve the collection and the latest replay");
        Console.WriteLine("PASS Chronicle");
    }
}
