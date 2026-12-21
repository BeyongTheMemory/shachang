// Offline design study. Compile with Battle.cs and Campaign.cs. SC68 reproduces the storyboard.
using System;
using Shachang;

static class RouteStudy
{
    // A candidate path carries the positions of its marks and its room columns.
    // State = early skirmish (0..1) + 2*mysteries (0..2) + 6*elites (0..2).
    struct Plan { public int Score, Rows, Columns; }
    static readonly Plan[,,] best = new Plan[2,4,19];
    static readonly int[,,] counts = new int[2,4,7];
    static readonly double[,,] chance = new double[2,4,7];
    static int Column(Plan p, int row) => (p.Columns >> (2*(row-1))) & 3;
    static bool Marked(Plan p, int row) => (p.Rows & (1<<row))!=0;
    static int Advance(int state, int row, Room room)
    {
        if(row<2 || state==18) return -1;
        if(row>=12) return state==17 && room==Room.Skirmish ? 18 : -1;
        if(room==Room.Skirmish && row<=6 && state%2==0) return state+1;
        if(room==Room.Mystery && state/2%3<2) return state+2;
        if(room==Room.Elite && row>=5 && state/6<2) return state+6;
        return -1;
    }
    static bool Rest(Room t) => t==Room.Training || t==Room.Quartermaster;
    static bool Search(RouteMap map, out Plan plan)
    {
        Array.Clear(best,0,best.Length);
        best[0,0,0].Score=1;
        for(int r=1;r<=14;r++) {
            int b=r%2, a=1-b;
            for(int j=0;j<4;j++) for(int k=0;k<19;k++) best[b,j,k]=default;
            for(int i=0;i<map.Width(r-1);i++) {
                bool fork=false;
                for(int j=0;j<map.Width(r);j++)
                    if(map.Linked(r-1,i,j) && Rest(map.At(r,j))) fork=true;
                for(int j=0;j<map.Width(r);j++) {
                    if(!map.Linked(r-1,i,j)) continue;
                    Room t=map.At(r,j);
                    for(int k=0;k<19;k++) {
                        Plan p=best[a,i,k];
                        if(p.Score==0) continue;
                        p.Columns|=j<<(2*(r-1));
                        if(Rest(t)) p.Score++;
                        if(p.Score>best[b,j,k].Score) best[b,j,k]=p;
                        int next=Advance(k,r,t);
                        if(next<0) continue;
                        p.Rows|=1<<r;
                        if(fork) p.Score+=16;
                        if(p.Score>best[b,j,next].Score) best[b,j,next]=p;
                    }
                }
            }
        }
        plan=default;
        for(int j=0;j<map.Width(14);j++) if(best[0,j,18].Score>plan.Score) plan=best[0,j,18];
        return plan.Score>=17;
    }
    // Independently count all paths and weight routes by uniform choice at each fork.
    static bool Check(RouteMap m, Plan p, out int all, out int full, out double prob, out double mean)
    {
        Array.Clear(counts,0,counts.Length);
        Array.Clear(chance,0,chance.Length);
        counts[0,0,0]=1; chance[0,0,0]=1;
        int prev=0, state=0;
        for(int r=1;r<=14;r++) {
            int b=r%2,a=1-b,c=Column(p,r);
            if(!m.Linked(r-1,prev,c)) throw new Exception("disconnected");
            if(Marked(p,r)) state=Advance(state,r,m.At(r,c));
            if(state<0) throw new Exception("wrong type");
            prev=c;
            for(int j=0;j<4;j++) for(int k=0;k<=6;k++) {
                counts[b,j,k]=0; chance[b,j,k]=0;
            }
            for(int i=0;i<m.Width(r-1);i++) {
                int n=0;
                for(int j=0;j<m.Width(r);j++) if(m.Linked(r-1,i,j)) n++;
                for(int j=0;j<m.Width(r);j++) if(m.Linked(r-1,i,j)) {
                    int hit=Marked(p,r) && j==c ? 1 : 0;
                    for(int k=0;k+hit<=6;k++) {
                        counts[b,j,k+hit]+=counts[a,i,k];
                        chance[b,j,k+hit]+=chance[a,i,k]/n;
                    }
                }
            }
        }
        int none=0;
        all=full=0; prob=mean=0;
        for(int j=0;j<m.Width(14);j++) {
            full+=counts[0,j,6]; none+=counts[0,j,0]; prob+=chance[0,j,6];
            for(int k=0;k<=6;k++) {
                all+=counts[0,j,k]; mean+=k*chance[0,j,k];
            }
        }
        if(state!=18 || full==0) throw new Exception("no full route");
        return none>0;
    }
    static void Print(RouteMap m, Plan p)
    {
        for(int r=1;r<=14;r++) {
            Console.Write("{0,2} ",r);
            for(int j=0;j<m.Width(r);j++) {
                bool on=Column(p,r)==j;
                Console.Write("{0}{1}>",on?(Marked(p,r)?"*":"+"):".","?CSBQ"[(int)m.At(r,j)]);
                for(int k=0;k<m.Width(r+1);k++) if(m.Linked(r,j,k)) Console.Write(k+1);
                Console.Write(" ");
            }
            Console.WriteLine();
        }
    }
    static void Main(string[] args)
    {
        int samples=args.Length==0?1000:int.Parse(args[0]);
        string version=args.Length>1?args[1]:"SC70";
        if(version!="SC68" && version!="SC70" && version!=Campaign.Version)
            throw new ArgumentException("Use SC68, SC70 or "+Campaign.Version);
        for(int act=1;act<=3;act++) {
            // Reference only. Production should freeze these template rooms and edges.
            var template=new RouteMap(new RunRandom(version=="SC68"?0:(act-1)*10000),version,act);
            if(!Search(template,out var tpl) || !Check(template,tpl,out _,out _,out _,out _))
                throw new Exception("invalid template for "+version+" act "+act);
            int first=0, fallback=0, tries=0, multi=0; long paths=0;
            double randomFull=0, mean=0;
            for(int seed=0;seed<samples;seed++) {
                var rng=new RunRandom((act-1)*10000+seed);
                for(int attempt=1;attempt<=13;attempt++) {
                    bool backup=attempt==13;
                    if(backup) fallback++;
                    else tries++;
                    var map=backup ? template : new RouteMap(rng,version,act);
                    Plan p;
                    int all,full;
                    double prob,avg;
                    if(!Search(map,out p) || !Check(map,p,out all,out full,out prob,out avg)) {
                        if(backup) throw new Exception("replace backup");
                        continue;
                    }
                    if(seed==0) { Console.WriteLine($"act={act} attempt={attempt} paths={all} full={full}"); Print(map,p); }
                    if(attempt==1) first++;
                    if(full>1) multi++;
                    paths+=all; randomFull+=prob; mean+=avg;
                    break;
                }
            }
            Console.WriteLine($"act={act} n={samples} first={first} tries={tries} backup={fallback} multi={multi} paths={paths} equal-exit full={randomFull/samples:P3} mean={mean/samples:F3}");
        }
    }
}
