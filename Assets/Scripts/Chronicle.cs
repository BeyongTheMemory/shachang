using System;
using System.Collections.Generic;
using Annal=Shachang.Campaign.Annal;

namespace Shachang
{
    // No Unity dependencies here. The same data is rebuilt by verified local replays.
    [Serializable]
    internal sealed class Chronicle
    {
        [Serializable]
        internal sealed class Entry
        {
            public int run,seed;
            public Annal page;
            public string replay;
            public int Key => page.chapter*10+page.ending;
            public int Stamp => run*4+page.act;
            public bool Won => page.ending>=0;
        }
        [Serializable]
        internal sealed class Count
        {
            public int key,total,jobs;
            public bool unread;
        }
        public int version,serial,legacy,tracked=-1;
        public List<Entry> pages=new List<Entry>();
        public List<Count> counts=new List<Count>();
        public int[] visits=new int[12],entered=new int[12],echoCounts=new int[15];
        internal void UpgradeLetters()
        {
            if(echoCounts?.Length==14) System.Array.Resize(ref echoCounts,15);
        }
        public int memorialRun;
        public string memorialChoice,memorialResult;
        public bool Valid => version==1 && pages!=null && counts!=null && visits?.Length==12 && entered?.Length==12 &&
            echoCounts?.Length==15 && pages.TrueForAll(e=>e?.page!=null && e.page.chapter>=0 && e.page.chapter<12 &&
                e.page.ending>=-1 && e.page.ending<ChronicleText.Chapters[e.page.chapter].Ends.Length &&
                e.page.job>=0 && e.page.job<4 && e.page.echo>=0 && e.page.echo<=14) && counts.TrueForAll(x=>x!=null) &&
            pages.TrueForAll(e=>Stat(e.Key)!=null) && counts.TrueForAll(x=>First(x.key)!=null);
        public Count Stat(int key) => counts.Find(x=>x.key==key);
        public Entry First(int key) => pages.Find(x=>x.Key==key);
        public Entry Latest(int key) => pages.FindLast(x=>x.Key==key);
        public Entry Recent(int chapter) => pages.FindLast(x=>x.page.chapter==chapter);
        public Entry Best(int key)
        {
            Entry best=null;
            foreach(var e in pages) if(e.Key==key && (best==null || e.page.hp>best.page.hp ||
                (e.page.hp==best.page.hp && e.page.round<best.page.round))) best=e;
            return best;
        }
        public int Collected(int chapter=-1) => counts.FindAll(s=>s.key%10!=9 && s.key>=0 && (chapter<0 || s.key/10==chapter)).Count;
        public bool Unread(int chapter=-1) => counts.Exists(x=>x.unread && (chapter<0 || x.key/10==chapter));
        public string When(Entry e) => e.run==0?"旧成就":e.run<=legacy?"旧战报 "+e.run:"第 "+e.run+" 次轮回";
        public void Prove(int key)
        {
            if(Stat(key)!=null) return;
            counts.Add(new Count{key=key});
            pages.Insert(0,new Entry{page=new Annal{chapter=key/10,ending=key%10}});
        }
        public int Begin() { version=1; return ++serial; }

        void Add(Campaign run,int id,Annal a,bool old)
        {
            if(a==null) return;
            int k=a.chapter*10+a.ending;
            var entry=Latest(k);
            if(entry==null || entry.run!=id) {
                var s=Stat(k);
                if(s==null) {
                    s=new Count{key=k,unread=!old && a.ending>=0};
                    counts.Add(s);
                }
                s.total++;
                s.jobs|=1<<a.job;
                var copy=a.Copy();
                copy.echo=0;
                entry=new Entry{run=id,seed=run.Seed,page=copy};
                if(a.prefix>0 && a.prefix<=RunAction.MaxCodeLength) {
                    string code=run.ReplayCode;
                    int end=code.Length-run.HistoryLength+a.prefix;
                    if(end>0 && end<=RunAction.MaxCodeLength && end<=code.Length)
                        entry.replay=code.Substring(0,end);
                }
                pages.Add(entry);
                if(tracked==k) tracked=-1;
                // Bound the collection by endings, not by hours played.
                var first=pages.Find(x=>x.Key==k && x.run>0);
                var best=Best(k);
                var story=pages.FindLast(x=>x.Key==k && x.page.echo!=0);
                pages.RemoveAll(x=>x.Key==k && x!=entry && x!=first && x!=best && x!=story);
                int budget=160*1024;
                for(int i=pages.Count-1;i>=0;i--) {
                    var row=pages[i];
                    if(row.replay==null) continue;
                    if(row.replay.Length>budget) row.replay=null;
                    else budget-=row.replay.Length;
                }
            }
            if(a.echo>0 && entry.page.echo==0) {
                entry.page=a.Copy();
                echoCounts[a.echo]++;
            }
        }

        public void Observe(Campaign run,int id,bool old=false)
        {
            if(id<=0) return;
            void Enter(int c) {
                if(c>=0 && entered[c]!=id) { entered[c]=id; visits[c]++; }
            }
            foreach(var a in run.Past) { Enter(a.chapter); Add(run,id,a,old); }
            Enter(run.BookChapter);
            if(run.Past.Count==0 || run.Past[run.Past.Count-1].act!=run.Act) Add(run,id,run.ReadOutcome(),old);
            if(!string.IsNullOrEmpty(run.MemorialChoice) && id!=memorialRun) {
                memorialRun=id;
                memorialChoice=run.MemorialChoice;
                memorialResult=run.MemorialResult;
                echoCounts[13]++;
            }
        }
    }
}
