// Compile with Battle.cs and Campaign.cs. Enumerate every path on each sampled map.
// Count room types, not their order. Movement is independent of battle outcomes.
using System;
using System.Globalization;
using System.IO;
using Shachang;

static class RouteStats
{
    // Mixed radix key: quartermasters, training, mystery, elite.
    const int Keys=4*4*6*6;
    static readonly int[] delta={6,36,0,1,144};
    static readonly int[] paths=new int[Keys];
    static readonly double[] byExit=new double[Keys], byRoute=new double[Keys];
    static readonly int[] maps=new int[Keys];
    static readonly double[,] floors=new double[15,5];
    static readonly int[,] degrees=new int[15,4];
    static readonly int[,,] targets=new int[15,4,4];
    static readonly int[] radix={6,4,1,6,4};
    static readonly int[,] types=new int[15,4];
    static long total;
    static int noShop,forcedShop;

    static void Walk(int row,int col,int key,double probability)
    {
        if(row==14) {
            paths[key]++;
            byExit[key]+=probability;
            return;
        }
        int n=degrees[row,col];
        for(int i=0;i<n;i++) {
            int next=targets[row,col,i];
            int type=types[row+1,next], step=delta[type];
            if(step!=0 && key/step%radix[type]==radix[type]-1)
                throw new InvalidOperationException("Too many "+(Room)type);
            Walk(row+1,next,key+step,probability/n);
        }
    }

    static void Measure(RouteMap map)
    {
        var mass=new double[15,4];
        mass[0,0]=1;
        for(int r=0;r<14;r++) {
            for(int j=0;j<map.Width(r+1);j++) types[r+1,j]=(int)map.At(r+1,j);
            for(int i=0;i<map.Width(r);i++) {
                int n=0;
                for(int j=0;j<map.Width(r+1);j++)
                    if(map.Linked(r,i,j)) targets[r,i,n++]=j;
                degrees[r,i]=n;
                for(int t=0;t<n;t++) {
                    int j=targets[r,i,t];
                    double p=mass[r,i]/n;
                    mass[r+1,j]+=p;
                    floors[r+1,(int)map.At(r+1,j)]+=p;
                }
            }
        }
        Walk(0,0,0,1);
        int count=0,without=0;
        for(int i=0;i<Keys;i++) {
            count+=paths[i];
            if(i<144) without+=paths[i];
        }
        total+=count;
        if(without==count) noShop++;
        if(without==0) forcedShop++;
        for(int i=0;i<Keys;i++) {
            if(paths[i]==0) continue;
            byRoute[i]+=(double)paths[i]/count;
            maps[i]++;
            paths[i]=0;
        }
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        int seeds=int.Parse(args[0]), samples=seeds*Campaign.Acts;
        for(int seed=0;seed<seeds;seed++) {
            var random=new RunRandom(seed);
            for(int act=1;act<=Campaign.Acts;act++) {
                var map=new RouteMap(random,Campaign.Version,act);
                if(act==1) {
                    for(int i=0;i<map.Width(1);i++)
                        if(map.At(1,i)!=Room.Skirmish) throw new InvalidOperationException("Invalid opening room");
                }
                Measure(map);
            }
        }
        Console.WriteLine($"maps={samples}, paths={total}, no shop on map={noShop}, forced shop={forcedShop}");
        using(var file=new StreamWriter(Path.Combine(args[1],"RouteCombinations.csv"),false,new System.Text.UTF8Encoding(true))) {
            file.WriteLine("军需官,营房,神秘事件,精英,小怪,全胜军功,出口等概率(%),整条路线等概率(%),有此组合的地图占比(%)");
            for(int key=0;key<Keys;key++) {
                int q=key/144,t=key/36%4,m=key/6%6,e=key%6,s=14-q-t-m-e;
                if(s<0) continue;
                file.WriteLine($"{q},{t},{m},{e},{s},{20*s+50*e},{100*byExit[key]/samples:F8},{100*byRoute[key]/samples:F8},{100.0*maps[key]/samples:F6}");
            }
        }
        using(var file=new StreamWriter(Path.Combine(args[1],"RouteFloors.csv"),false,new System.Text.UTF8Encoding(true))) {
            file.WriteLine("层数,军需官(%),营房(%),神秘事件(%),精英(%),小怪(%)");
            for(int r=1;r<=14;r++) {
                file.Write(r);
                foreach(int i in new[]{4,1,0,3,2}) file.Write($",{100*floors[r,i]/samples:F6}");
                file.WriteLine();
            }
        }
    }
}
