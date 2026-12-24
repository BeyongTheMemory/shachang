using System.Collections.Generic;
using System.Text;

namespace Shachang
{
    // The card carries only the deterministic transcript. Never deserialize a remote save.
    internal static class BattleReview
    {
        internal const string Prefix="BR1_";
        internal const int CardLimit=950;
        const string Alphabet="ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
        // One URL-safe character per common command. A dot escapes a literal triplet
        // (including both halves of variable-length L/V selections).
        const string Common="P0XP00P01P02P03P1XP10P11P12P13P2XP20P21P22P23P3XP30P31P32P33P4XP40P41P42P43"+
            "P5XP50P51P52P53P6XP60P61P62P63P7XP70P71P72P73P8XP80P81P82P83P9XP90P91P92P93"+
            "E0XR0XR1XR2XR3XC0XC1XC2XC3XS0XH0XH1XH2XK0X";

        internal static string Pack(string code)
        {
            int head=code.LastIndexOf('-')+1;
            var result=new StringBuilder(Prefix).Append(code,0,head);
            for(int i=head;i<code.Length;i+=3) {
                int j=0;
                while(j<Common.Length && string.CompareOrdinal(code,i,Common,j,3)!=0) j+=3;
                if(j<Common.Length) result.Append(Alphabet[j/3]);
                else result.Append('.').Append(code,i,3);
            }
            return result.ToString();
        }

        internal static bool TryOpen(string token,out Campaign defeat)
        {
            defeat=null;
            if(token==null || token.Length>RunAction.MaxCodeLength || !token.StartsWith(Prefix,System.StringComparison.Ordinal)) return false;
            int first=token.IndexOf('-',Prefix.Length);
            int second=first<0 ? -1 : token.IndexOf('-',first+1);
            if(second<0 || second>24 || !Campaign.Supports(token.Substring(Prefix.Length,first-Prefix.Length))) return false;
            var code=new StringBuilder(token.Substring(Prefix.Length,second+1-Prefix.Length));
            for(int i=second+1;i<token.Length;i++) {
                int j=Alphabet.IndexOf(token[i]);
                if(j>=0) code.Append(Common,3*j,3);
                else if(token[i]=='.' && i+3<token.Length) {
                    code.Append(token,i+1,3);
                    i+=3;
                } else return false;
                if(code.Length>RunAction.MaxCodeLength) return false;
            }
            string raw=code.ToString();
            if(!RunAction.TryRead(raw,out _,out _,out _,out _,out var run) ||
                run?.Fight?.State!=Phase.Overrun || run.ReplayCode!=raw) return false;
            defeat=run;
            return true;
        }

        internal static bool TryRestart(Campaign defeat,out Campaign start,out RunAction[] moves)
        {
            start=null;
            moves=null;
            if(defeat?.Fight?.State!=Phase.Overrun) return false;
            string raw=defeat.ReplayCode;
            int length=raw.LastIndexOf('-')+1+defeat.BattleStart;
            if(!RunAction.TryRead(raw.Substring(0,length),out _,out var prior,out _,out _,out var opening) ||
                opening?.Fight?.State!=Phase.Command ||
                !RunAction.TryRead(raw,out _,out var all,out _,out _,out var original) ||
                original?.Fight?.State!=Phase.Overrun || original.ReplayCode!=raw) return false;
            moves=new RunAction[all.Length-prior.Length];
            System.Array.Copy(all,prior.Length,moves,0,moves.Length);
            start=opening;
            return true;
        }
    }

    public enum Room { Mystery, Training, Skirmish, Elite, Quartermaster, Boss, Start }

    [System.Flags]
    public enum TumuHonor { None=0, Emperor=1, Army=2, ThreeCamps=4, Both=8, Veteran=16, Perfect=32 }

    // The first shop of a run and all later shops use the same immutable snapshot.
    public static class TumuLoot
    {
        public const int Price=120;
        public static readonly Treasure[] Items={ Treasure.ImperialToken, Treasure.Parasol, Treasure.Artillery };
        public static bool IsReward(Treasure item) => item>=Treasure.ImperialToken && item<=Treasure.Artillery;
        public static CardRank? Rank(Treasure item) => IsReward(item) ? CardRank.Di : (CardRank?)null;
        public static int Level(int snapshot) => (snapshot>>1)&3;
        public static bool Valid(int snapshot) => (snapshot>=0 && snapshot<=7) || snapshot==15;
        public static bool Grants(int snapshot,Treasure item) =>
            item==Treasure.ImperialToken ? (snapshot&1)!=0 :
            item==Treasure.Parasol ? Level(snapshot)>0 : item==Treasure.Artillery && (snapshot&8)!=0;
        public static int Merge(int previous,int earned) =>
            ((previous|earned)&9) | (System.Math.Max(Level(previous),Level(earned))<<1);
        public static int Earned(bool emperor,int camps) =>
            (emperor ? 1 : 0) | (camps<<1) | (emperor && camps==3 ? 8 : 0);
        public static TumuHonor Honors(bool emperor,int camps,bool veteran)
        {
            var result=emperor ? TumuHonor.Emperor : TumuHonor.None;
            if(camps>0) result|=TumuHonor.Army;
            if(camps==3) result|=TumuHonor.ThreeCamps;
            if(veteran) result|=TumuHonor.Veteran;
            if(emperor && camps==3) result|=TumuHonor.Both | (veteran ? TumuHonor.Perfect : 0);
            return result;
        }
    }

    public enum BitiOrder { None, Cavalry, Infantry, Cannon }
    public enum TumuOrder { None, Emperor, Army, Both }
    public enum MobeiOrder { None, Vanguard, March, Escort }
    public enum WujiangOrder { None, Challenge, Return }
    public enum YianOrder { None, GuardCamp, Unite, Follow }

    internal enum Encounter
    {
        None, ZhaoScout, ZhaoCharge, Rampart, Border, ZhaoAmbush, Yanmen,
        Nomad, HorseBow, Chieftain, Cao, Navy, Reinforcements, Disguise,
        WeiScout, Supplies, Tigers, Decoy, Mountain, Yan,
        Jin, Archers, Armor, Oirat, Raiders, Siege, Spears, Guns, Samurai, FerryScout, MarshRiders, Dongcheng, RiverPatrol, RiverChain, FireShip, WuChase, Torch, Overseer, FordAmbush
    }

    public enum XiangfanEvent { None, Garrison, Commanders, Reinforcements }

    // Row 0 is the camp. A bit in exits[row,column] always points one row up.
    internal enum YilingTeam { None, Wounded, Convoy, Boats, Feng, Zhang, Fu }

    public sealed partial class RouteMap
    {
        public const int Steps=15, Columns=4;
        public const int MaxRow=Steps+2;
        readonly int[] widths=new int[MaxRow+1];
        readonly int[,] exits=new int[MaxRow,Columns];
        readonly Room[,] rooms=new Room[MaxRow+1,Columns];
        readonly XiangfanEvent[,] events;
        internal XiangfanEvent EventAt(int row,int column) => events==null ? XiangfanEvent.None : events[row,column];
        public int BossRow { get; }
        public int? HistoricalRow { get; }
        public bool IsExtra(int row) => row>=Steps && row<BossRow;
        public int Width(int row) => widths[row];
        public Room At(int row,int column) => rooms[row,column];
        public bool Linked(int row,int from,int to) =>
            row>=0 && row<BossRow && from>=0 && from<widths[row] && to>=0 && to<widths[row+1] &&
            (exits[row,from] & (1<<to))!=0;

        // Preserve the original draw order of each replay version.
        internal RouteMap(RunRandom random,string version,int act,bool xiangfan=false)
        {
            if(xiangfan && Campaign.HasXiangfanEvents(version))
                events=new XiangfanEvent[MaxRow+1,Columns];
            widths[0]=1;
            rooms[0,0]=Room.Start;
            // Append mandatory nodes after all 14 regular rows. They consume
            // neither a numbered step nor a random room slot.
            int row=Steps;
            bool extraRooms=Campaign.HasExtraRooms(version);
            if(extraRooms) {
                rooms[row++,0]=Room.Training;
                if(!xiangfan && (act==1 || Campaign.HasStoryChapters(version))) {
                    HistoricalRow=row;
                    rooms[row++,0]=Room.Mystery;
                }
            }
            BossRow=row;
            rooms[BossRow,0]=Room.Boss;

            if(Campaign.HasRouteChoices(version)) {
                tendencies=System.Array.ConvertAll(Permutation(random),i=>(Tendency)i);
                Generate(random,act==1,act==1,act);
            } else if(extraRooms || version=="SC6" || version=="SC5")
                Generate(random,version!="SC5" && act==1,act==1 && Campaign.HasEncounterPacing(version));
            else Legacy(random,version=="SC4");
            for(int i=0;i<widths[1];i++) exits[0,0]|=1<<i;

            for(int r=Steps;r<=BossRow;r++) {
                widths[r]=1;
                for(int i=0;i<widths[r-1];i++) exits[r-1,i]=1;
            }
        }

        const int Lanes=3;
        static int Limit(Room type)
        {
            switch(type) {
                case Room.Quartermaster: case Room.Training: return 3;
                case Room.Mystery: case Room.Elite: return 5;
                default: return Steps-1;
            }
        }

        // Rejection sampling makes every feasible count tuple equally likely.
        static Room[] DrawLane(RunRandom random,bool openingSkirmish,int requiredMysteries)
        {
            var lane=new Room[Steps];
            // Reserve the opening fight before sampling and shuffle only the remaining rooms.
            int firstRandom=openingSkirmish?2:1;
            if(openingSkirmish) lane[1]=Room.Skirmish;
            int size;
            do {
                size=firstRandom-1;
                for(Room type=0;type<Room.Boss;type++) {
                    if(type==Room.Skirmish) continue;
                    int min=type==Room.Mystery ? requiredMysteries : 0;
                    int n=min+random.Next(Limit(type)+1-min);
                    if(size+n>=Steps) { size=Steps; break; }
                    for(int i=0;i<n;i++) lane[++size]=type;
                }
            } while(size>=Steps);
            for(int i=size+1;i<Steps;i++) lane[i]=Room.Skirmish;
            for(int i=Steps-1;i>firstRandom;i--) {
                int j=firstRandom+random.Next(i-firstRandom+1);
                Room tmp=lane[i];
                lane[i]=lane[j];
                lane[j]=tmp;
            }
            return lane;
        }

        // The lane was shuffled by DrawLane. Choose distinct story rooms among its
        // question marks, leaving the others available for ordinary mystery rolls.
        static void HideEvents(RunRandom random,Room[] lane,XiangfanEvent[,] hidden,int index,int count)
        {
            var rows=new List<int>();
            for(int r=1;r<Steps;r++) if(lane[r]==Room.Mystery) rows.Add(r);
            var pool=new List<XiangfanEvent> { XiangfanEvent.Garrison, XiangfanEvent.Commanders, XiangfanEvent.Reinforcements };
            for(int i=0;i<count;i++) {
                int row=random.Next(rows.Count), story=random.Next(pool.Count);
                hidden[rows[row],index]=pool[story];
                rows.RemoveAt(row);
                pool.RemoveAt(story);
            }
        }

        // The lane already contains at most five elites. Move each early one
        // into a uniformly chosen free position before hiding stories or linking lanes.
        static void ProtectOpening(RunRandom random,Room[] lane)
        {
            for(int row=2;row<=4;row++) {
                if(lane[row]!=Room.Elite) continue;
                int free=0;
                for(int i=5;i<Steps;i++) if(lane[i]!=Room.Elite) free++;
                int index=random.Next(free);
                for(int i=5;i<Steps;i++) if(lane[i]!=Room.Elite && index--==0) {
                    lane[row]=lane[i];
                    lane[i]=Room.Elite;
                    break;
                }
            }
        }

        internal enum Tendency { Steady, Supply, Assault }
        readonly Tendency[] tendencies;
        internal Tendency Entrance(int column) => tendencies[column];

        static int[] Permutation(RunRandom random)
        {
            int[] values={0,1,2};
            for(int i=2;i>0;i--) {
                int j=random.Next(i+1);
                int t=values[i]; values[i]=values[j]; values[j]=t;
            }
            return values;
        }

        // Each lane owns one distinct row in each decision band. The fourth node
        // offers an alternative to its specialty, so no story room can be skipped.
        sealed class LanePlan
        {
            internal readonly Room[] lane=new Room[Steps], alternatives=new Room[Steps];
            readonly int act,first,second;
            readonly RunRandom random;
            internal LanePlan(RunRandom random,int act,Tendency style,int first,int second,int required)
            {
                this.random=random;
                this.act=act;
                this.first=first;
                this.second=second;
                for(int r=1;r<Steps;r++) lane[r]=Room.Skirmish;
                bool steady=style==Tendency.Steady, supply=style==Tendency.Supply;
                Room specialty=steady ? Room.Training : supply ? Room.Quartermaster : Room.Elite;
                lane[first]=lane[second]=specialty;
                bool flip=random.Next(2)==0;
                alternatives[flip?first:second]=steady ? Room.Quartermaster : Room.Training;
                alternatives[flip?second:first]=steady || supply ? Room.Elite : Room.Quartermaster;

                Place(Room.Elite,steady?act-1:act);
                Place(Room.Training,steady || supply?1:2);
                Place(Room.Quartermaster,1);
                Place(Room.Mystery,System.Math.Max(required,(supply?4:2)+random.Next(2)));
            }

            // Reserve the two split rooms before filling in the rest. A camp
            // within one or two moves after a large encounter gets first pick.
            bool Has(int r,Room type) => r>0 && r<Steps &&
                (lane[r]==type || ((r==first || r==second) && alternatives[r]==type));
            void Place(Room type,int count)
            {
                for(int n=0;n<count;n++) {
                    int pick=0, best=-1, ties=0;
                    for(int r=act==1?2:1;r<Steps;r++) {
                        if(lane[r]!=Room.Skirmish) continue;
                        if(type==Room.Elite && act==1 && (r<5 || Has(r-1,type))) continue;
                        if(type==Room.Quartermaster && act==1 && r<4) continue;
                        if(type==Room.Training && r==Steps-1) continue; // mandatory camp next
                        if(type==Room.Training || type==Room.Quartermaster) {
                            if(Has(r-1,type) || Has(r+1,type)) continue;
                        }
                        int score=0;
                        if(type==Room.Elite) {
                            if(Has(r+1,Room.Training) || Has(r+2,Room.Training)) score++;
                            if(!Has(r-1,type) && !Has(r+1,type)) score+=act==3 ? 1 : 3;
                        }
                        if(type==Room.Training) {
                            if(Has(r-1,Room.Elite)) score+=2;
                            if(Has(r-2,Room.Elite)) score+=2;
                        }
                        if(score>best) { best=score; ties=0; }
                        if(score==best && random.Next(++ties)==0) pick=r;
                    }
                    if(pick==0) break;
                    lane[pick]=type;
                }
            }
        }

        static int Band(int row) => row>=5 && row<=7 ? 0 : row>=9 && row<=11 ? 1 : -1;

        bool CanCross(int[][] bands,int row,int source,int dest,int from,int to)
        {
            // A diagonal must not jump from before one decision to the far
            // side of the neighbouring lane's decision.
            int band=Band(row+1);
            if(band>=0) {
                int offset=row+1-(band==0?5:9);
                if(bands[band][source]>offset && bands[band][dest]<=offset) return false;
            }
            Room target=rooms[row+1,to];
            if((target==Room.Training || target==Room.Quartermaster) && rooms[row,from]==target) return false;
            for(int i=0;i<widths[row+1];i++)
                if(Linked(row,from,i) && rooms[row+1,i]==target) return false;
            return true;
        }

        internal bool CanAvoidElite(int row,int column)
        {
            for(int i=0;i<Width(row+1);i++)
                if(Linked(row,column,i) && At(row+1,i)!=Room.Elite) return true;
            return false;
        }

        void Generate(RunRandom random,bool openingSkirmish,bool protectOpening,int act=0)
        {
            bool planned=tendencies!=null;
            var bands=planned ? new[]{Permutation(random),Permutation(random)} : null;
            var plans=planned ? new LanePlan[Lanes] : null;
            var first=new int[Steps,Lanes+1];
            var lanes=new Room[Lanes][];
            var count=new int[Lanes,(int)Room.Boss];
            var hidden=events==null ? null : new XiangfanEvent[Steps,Lanes];
            int fullLane=events==null ? -1 : random.Next(Lanes);
            for(int lane=0;lane<Lanes;lane++) {
                int required=events==null ? 0 : lane==fullLane ? 3 : 2;
                if(planned) {
                    plans[lane]=new LanePlan(random,act,tendencies[lane],5+bands[0][lane],9+bands[1][lane],required);
                    lanes[lane]=plans[lane].lane;
                } else {
                    lanes[lane]=DrawLane(random,openingSkirmish,required);
                    if(protectOpening) ProtectOpening(random,lanes[lane]);
                }
                if(events!=null) HideEvents(random,lanes[lane],hidden,lane,required);
                for(int row=1;row<Steps;row++) count[lane,(int)lanes[lane][row]]++;
            }

            // A fourth node can split one lane and rejoin it on the next row.
            // Reserve its cost even when a player takes every such detour.
            var choices=new Room[(int)Room.Boss];
            int previous=-1;
            for(int row=1;row<Steps;row++) {
                int split=-1;
                int band=Band(row);
                if(planned && band>=0) split=System.Array.IndexOf(bands[band],row-(band==0?5:9));
                else if(row>1 && row<Steps-1 && random.Next(2)==0) {
                    split=random.Next(previous<0?Lanes:Lanes-1);
                    if(previous>=0 && split>=previous) split++;
                    // Two successive splits of one lane would form a crossing.
                    if(planned && Band(row+1)>=0 && bands[Band(row+1)][split]==0) split=-1;
                }
                int col=0;
                for(int lane=0;lane<Lanes;lane++) {
                    first[row,lane]=col;
                    Room original=lanes[lane][row];
                    if(events!=null) events[row,col]=hidden[row,lane];
                    rooms[row,col++]=original;
                    if(lane!=split || EventAt(row,col-1)!=XiangfanEvent.None) continue;
                    if(planned) {
                        // Away from the two big decisions only offer a small fight
                        // vs. an event. Never add a bypass around a story or a camp.
                        if(band>=0) rooms[row,col++]=plans[lane].alternatives[row];
                        else if(original==Room.Mystery) rooms[row,col++]=Room.Skirmish;
                        else if(original==Room.Skirmish && count[lane,(int)Room.Mystery]<Limit(Room.Mystery)) {
                            rooms[row,col++]=Room.Mystery;
                            count[lane,(int)Room.Mystery]++;
                        }
                        continue;
                    }
                    int n=0;
                    for(Room type=0;type<Room.Boss;type++)
                        if(type!=original && count[lane,(int)type]<Limit(type) &&
                           !(protectOpening && row<=4 && type==Room.Elite)) choices[n++]=type;
                    if(n==0) continue;
                    Room extra=choices[random.Next(n)];
                    count[lane,(int)extra]++;
                    rooms[row,col++]=extra;
                }
                widths[row]=first[row,Lanes]=col;
                previous=split;
            }
            for(int row=1;row<Steps-1;row++)
                for(int lane=0;lane<Lanes;lane++)
                    for(int a=first[row,lane];a<first[row,lane+1];a++)
                        for(int b=first[row+1,lane];b<first[row+1,lane+1];b++)
                            exits[row,a]|=1<<b;

            // Add diagonals from bottom to top. At each boundary all earlier
            // links are in the prefix, and later links have not been added yet.
            // Count non-story rooms as well: at most 12 of the 14 regular steps
            // may lack a decision. Each individual event can occur at most once.
            int counters=events==null ? (int)Room.Boss : StoryOffset+4;
            var suffix=new int[Steps,Columns,counters];
            var prefix=new int[Steps,Columns,counters];
            for(int row=Steps-1;row>0;row--) CountMaxima(suffix,row,-1);
            for(int row=1;row<Steps-1;row++) {
                CountMaxima(prefix,row,1);
                for(int lane=1;lane<Lanes;lane++) {
                    int a=first[row,lane], b=first[row+1,lane];
                    bool right=Fits(prefix,suffix,row,a-1,b) && (!planned || CanCross(bands,row,lane-1,lane,a-1,b));
                    bool left=Fits(prefix,suffix,row,a,b-1) && (!planned || CanCross(bands,row,lane,lane-1,a,b-1));
                    if(right && (!left || random.Next(2)==0)) exits[row,a-1]|=1<<b;
                    else if(left) exits[row,a]|=1<<(b-1);
                }
            }
        }

        const int StoryOffset=(int)Room.Boss;

        // Componentwise maxima, including this node. Maxima for different
        // types need not come from the same path.
        void CountMaxima(int[,,] maxima,int row,int direction)
        {
            int other=row-direction;
            for(int col=0;col<widths[row];col++) {
                for(int i=0;i<widths[other];i++) {
                    if(!(direction>0 ? Linked(other,i,col) : Linked(row,col,i))) continue;
                    for(int t=0;t<maxima.GetLength(2);t++)
                        maxima[row,col,t]=System.Math.Max(maxima[row,col,t],maxima[other,i,t]);
                }
                maxima[row,col,(int)rooms[row,col]]++;
                if(events!=null) maxima[row,col,StoryOffset+(int)events[row,col]]++;
            }
        }

        static bool Fits(int[,,] prefix,int[,,] suffix,int row,int from,int to)
        {
            for(Room type=0;type<Room.Boss;type++)
                if(prefix[row,from,(int)type]+suffix[row+1,to,(int)type]>Limit(type)) return false;
            for(int i=StoryOffset;i<prefix.GetLength(2);i++) {
                int limit=i==StoryOffset ? Steps-1-2 : 1;
                if(prefix[row,from,i]+suffix[row+1,to,i]>limit) return false;
            }
            return true;
        }

        void Legacy(RunRandom random,bool withShops)
        {
            for(int row=1;row<Steps;row++) {
                int count=widths[row]=row==1 || row==Steps-1 ? 3 : 3+random.Next(2);
                var pool=new[]{Room.Skirmish,Room.Training,Room.Mystery,Room.Elite};
                for(int i=0;i<count;i++) {
                    int j=i+random.Next((row==1?3:Columns)-i);
                    rooms[row,i]=pool[j];
                    pool[j]=pool[i];
                }
                // Replace a support room, leaving the original roads and encounters intact.
                if(withShops && (row==5 || row==10 || row==14)) {
                    Room preferred=row==10 ? Room.Mystery : Room.Training;
                    int slot=0;
                    for(int i=0;i<count;i++) {
                        if(rooms[row,i]==Room.Training || rooms[row,i]==Room.Mystery) slot=i;
                        if(rooms[row,i]==preferred) break;
                    }
                    rooms[row,slot]=Room.Quartermaster;
                }
            }
            for(int row=1;row<Steps-1;row++) Connect(row,random);
        }

        // Match adjacent columns. At a change in width each node on the
        // narrower side connects to both neighbours on the wider side.
        void Connect(int row,RunRandom random)
        {
            int a=widths[row], b=widths[row+1];
            for(int i=0;i<a && i<b;i++) {
                exits[row,i]|=1<<i;
                if(a==b && i==a-1) break;
                if(a<b || (a==b && random.Next(2)==0)) exits[row,i]|=1<<(i+1);
                else exits[row,i+1]|=1<<i;
            }
        }
    }

    public readonly struct Offer
    {
        public readonly int Price;
        public readonly Treasure? Equipment;
        public readonly Kit? Consumable;
        public readonly Card? Tactic;
        public Offer(Treasure item,int price) : this() { Equipment=item; Price=price; }
        public Offer(Kit kit,int price) : this() { Consumable=kit; Price=price; }
        public Offer(Card card,int price) : this() { Tactic=card; Price=price; }
        public int TurnInValue => Price*3/10;
    }

    // Values are the infantry starter revisions encoded by I1X through I9X. IAX adds Bamboo Break, IBX adds the five sword schools. D1X preserves the original shield pool, D2X adds six shield tactics, D3X adds Immovable, D4X replaces automatic shield attacks with guard, D5X adds six more shield tactics, D6X adds perfect blocks, D7X adds six shield maneuvers, D8X adds Unyielding. G1X keeps the original archer pool, G2X adds Arrow Rain, G3X awards Mounted Archery after defeating Li Mu, G4X adds Snipe, G5X adds distance tactics, G6X adds the archer treasures and 14 tactics, G7X adds Fiery Assault, G8X adds twelve archer maneuvers, G9X adds fourteen draw cards, GAX adds bow power.
    internal enum StarterSet { Cavalry=0, InfantryOriginal=1, InfantryInsight=2, InfantryFervor=3, InfantryTwelve=4, InfantryForest=5, InfantryFive=6, InfantryLamp=7, InfantryRelentless=8, InfantryWave=9, ShieldOriginal=10, ArcherOriginal=11, ArcherRain=12, ArcherMounted=13, ArcherSnipe=14, ArcherTactics=15, ArcherArts=16, ShieldTactics=17, ShieldImmovable=18, ShieldPassive=19, ShieldArts=20, InfantryBamboo=21, ShieldCounters=22, ArcherFire=23, ArcherManeuvers=24, ShieldManeuvers=25, Shield=26, ArcherFlow=27, Infantry=28, LegacyCavalry=29, Archer=30 }

    // SC99. A card enters every random source at the same time. Chapter awards
    // keep their own unlock flags and never belong to a training group.
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
    internal sealed class CardGroup
    {
        internal readonly string Name;
        internal readonly Card[] Cards;
        CardGroup(string name,params Card[] cards) { Name=name; Cards=cards; }

        internal static readonly int[] Thresholds={0,1,2,4,6};
        internal static int Limit => Thresholds[Thresholds.Length-1];
        internal static readonly CardGroup Shared=new CardGroup("通用牌",
            Card.Drum, Card.Supply, Card.Draw, Card.Weaken,
            Card.Expose, Card.Dismantle, Card.FirstDrum, Card.Doubt,
            Card.Fury, Card.United);
        static readonly CardGroup[] Cavalry={
            new CardGroup("蓄势冲锋",
                Card.Strike, Card.Guard, Card.Cavalry, Card.Retreat,
                Card.Charge, Card.Dust, Card.Counter, Card.CavalryCover,
                Card.MountedGuard, Card.Recruit, Card.Whip, Card.Enlist,
                Card.LightCharge, Card.PiercingLance, Card.Trample, Card.Wind,
                Card.Tiger, Card.Elite, Card.MassCharge, Card.LongRaid,
                Card.FineSteed, Card.SweepCharge),
            new CardGroup("冲锋再战",
                Card.GrainRaid, Card.ReformRanks, Card.Regroup, Card.NightRide,
                Card.CheckReins, Card.SwallowSpear, Card.Plunder, Card.ReadyCharge,
                Card.ReturnCharge, Card.Comeback),
            new CardGroup("骑队合击",
                Card.Courier, Card.Barding, Card.RegimentalRest, Card.ChargeRecruit,
                Card.FlankingRide, Card.Forage, Card.Veterans, Card.RaidSquad,
                Card.IronTorrent),
            new CardGroup("游骑袭扰",
                Card.FeignRetreat, Card.ReinIn, Card.TravelLight, Card.SpurOn,
                Card.Sling, Card.RideShoot, Card.Harass, Card.Outflank,
                Card.WindRider),
            new CardGroup("孤骑破阵",
                Card.RestHorse, Card.ExploitWin, Card.LoneStrike, Card.LoneGuard,
                Card.DismissRiders, Card.LeadCharge, Card.Breakthrough, Card.LoneStand,
                Card.UnityRide, Card.Thunder),
        };
        static readonly CardGroup[] Archer={
            new CardGroup("射程与弓力",
                Card.BowStrike, Card.BowGuard, Card.PartingShot, Card.QuickRetreat,
                Card.CloseShot, Card.Skirmish, Card.DoubleShot, Card.DrawBow,
                Card.Calibrate, Card.Tumble, Card.DrawString, Card.Nock,
                Card.SteadyBreath, Card.ArrowRain, Card.Snipe, Card.LongShot,
                Card.LastShot, Card.CoverShot, Card.MoonBow, Card.CloudPiercer,
                Card.AwaitOpening),
            new CardGroup("进退游击",
                Card.TurningShot, Card.Sidestep, Card.RetreatingShot, Card.BreakWind,
                Card.DoubleBack, Card.Bide, Card.ChaseWind, Card.RetreatGuard,
                Card.Pursuit, Card.Roam, Card.Flow, Card.FreeStep,
                Card.Hare, Card.LightningRide),
            new CardGroup("连珠齐射",
                Card.Lure, Card.LightPack, Card.TrialShot, Card.ScoutPath,
                Card.QuickStep, Card.HighVolley, Card.Restock, Card.FieryAssault,
                Card.Barrage, Card.ArrowMomentum, Card.Meteor, Card.HoldFire,
                Card.FillQuiver, Card.VolleyPower, Card.FlyingGeneral),
            new CardGroup("蓄力满弦",
                Card.FallBackDraw, Card.HoldBreath, Card.PullString, Card.FeintShot,
                Card.RestDraw, Card.SustainedDraw, Card.StandStill, Card.HeavyBow,
                Card.RelaxString, Card.StringWind, Card.CarvedBow, Card.NockedArrow,
                Card.SunShot),
            new CardGroup("远射收割",
                Card.LayAmbush, Card.ShedGuard, Card.FullDraw, Card.ArmorPiercer,
                Card.SwiftWind, Card.RangeGuard, Card.Hunt, Card.Stockpile,
                Card.PerfectAim, Card.TwinEagles, Card.OpportunityShot, Card.HalberdShot,
                Card.HeartShot),
        };
        static readonly CardGroup[] Infantry={
            new CardGroup("连击与剑意",
                Card.SwordStrike, Card.SwordGuard, Card.Relentless, Card.SwordWave,
                Card.Swallow, Card.ChaseMoon, Card.TemperSword, Card.HiddenSword,
                Card.Breeze, Card.SwordCourage, Card.Sheathe, Card.BambooBreak,
                Card.Rainbow, Card.ThroatCut, Card.SwordUnity),
            new CardGroup("连击进阶",
                Card.FlowingSword, Card.FocusSword, Card.SwordCall, Card.SwordWind,
                Card.SwordChime, Card.SwordTraining, Card.TenBlades),
            new CardGroup("闪避反攻",
                Card.SnowStep, Card.SwallowTurn, Card.Shift, Card.RippleStep,
                Card.Wandering, Card.DodgeIntent),
            new CardGroup("破绽追击",
                Card.FindGap, Card.PierceHeart, Card.ShadowStrike, Card.BrushOff,
                Card.FatalCut, Card.LotusSong),
            new CardGroup("弃牌回收",
                Card.BackEdge, Card.FlyingSword, Card.DrinkAlone, Card.Lamplight,
                Card.ForestStrike, Card.SwallowReturn, Card.SwordControl, Card.SwordStorm),
        };
        static readonly CardGroup[] Shield={
            new CardGroup("盾击与反击",
                Card.ShieldStrike, Card.ShieldGuard, Card.ShieldBash, Card.ShieldSpikes,
                Card.SideBySide, Card.Replenish, Card.CoveredStrike, Card.ReformShields,
                Card.Parry, Card.IronWall, Card.ShieldAdvance, Card.GuardAssault,
                Card.Redirect),
            new CardGroup("盾兵合击",
                Card.ShieldReinforcements, Card.Brotherhood, Card.ShieldCrash, Card.HoldGround),
            new CardGroup("格挡反制",
                Card.ReadMoves, Card.Intimidate, Card.PatientDefense, Card.Immovable),
            new CardGroup("背水破阵",
                Card.HiddenBlade, Card.ShedArmor, Card.BreakRanks, Card.BackToWater,
                Card.DesperateCounter),
            new CardGroup("燃血死战",
                Card.BitterRuse, Card.BurnBlood, Card.BloodShield, Card.BloodRecruit,
                Card.BloodValor, Card.LivingWall, Card.DefyDeath, Card.Unyielding),
        };

        internal static CardGroup[] For(StarterSet role)
        {
            switch(role) {
                case StarterSet.Cavalry: return Cavalry;
                case StarterSet.Archer: return Archer;
                case StarterSet.Infantry: return Infantry;
                case StarterSet.Shield: return Shield;
                default: throw new System.ArgumentOutOfRangeException(nameof(role));
            }
        }

        internal static int Stage(int wins)
        {
            int stage=0;
            while(stage+1<Thresholds.Length && wins>=Thresholds[stage+1]) stage++;
            return stage;
        }

        static readonly Dictionary<Card,int> required=Requirements();
        static Dictionary<Card,int> Requirements()
        {
            var map=new Dictionary<Card,int>();
            foreach(var groups in new[]{Cavalry,Archer,Infantry,Shield})
                for(int i=1;i<groups.Length;i++)
                    foreach(var card in groups[i].Cards) map.Add(card,Thresholds[i]);
            return map;
        }
        internal static int WinsFor(Card card) => required.TryGetValue(card,out int wins) ? wins : 0;
    }

    public sealed partial class Campaign
    {
        public const string Version="SC102";
        internal static bool ExcludesStarterRewards(string version) => version==Version;
        internal static bool HasEncounterScaling(string version) => ExcludesStarterRewards(version) || version=="SC101";
        internal static bool HasItemProgress(string version) => HasEncounterScaling(version) || version=="SC100";
        internal static bool HasCardProgress(string version) => HasItemProgress(version) || version=="SC99";
        internal static bool HasCardBalance98(string version) => HasCardProgress(version) || version=="SC98";
        internal static bool HasPairedRescues(string version) => HasCardBalance98(version) || version=="SC97";
        internal static bool HasStrongerGuard(string version) => HasPairedRescues(version) || version=="SC96";
        internal static bool HasCapacity(string version) => HasStrongerGuard(version) || version=="SC95";
        internal static bool HasRelics(string version) => HasCapacity(version) || version=="SC94";
        internal bool Relics => HasRelics(RulesVersion);
        internal static bool HasSchoolBridges(string version) => HasRelics(version) || version=="SC93";
        internal static bool HasStringWind(string version) => HasSchoolBridges(version) || version=="SC92";
        internal static bool HasSwordTraining(string version) => HasStringWind(version) || version=="SC91";
        internal static bool HasCavalryBridges(string version) => HasSwordTraining(version) || version=="SC90";
        internal static bool HasShopRefresh(string version) => HasCavalryBridges(version) || version=="SC89";
        internal static bool HasRepricedMedicine(string version) => HasShopRefresh(version) || version=="SC88";
        internal static bool HasPriorityConsequences(string version) => HasRepricedMedicine(version) || version=="SC87";
        internal static bool HasEliteGuarantee(string version) => HasPriorityConsequences(version) || version=="SC86";
        internal static bool HasSc85Balance(string version) => HasEliteGuarantee(version) || version=="SC85";
        internal static bool HasSc84Balance(string version) => HasSc85Balance(version) || version=="SC84";
        internal static bool HasRebelEliteBalance(string version) => HasSc84Balance(version) || version=="SC83";
        internal static bool HasRebels(string version) => HasRebelEliteBalance(version) || version=="SC82";
        internal static bool HasCloseBow15(string version) => HasRebels(version) || version=="SC81";
        internal static bool HasSkirmishBalance(string version) => HasCloseBow15(version) || version=="SC80";
        internal static bool HasChapterCards(string version) => HasSkirmishBalance(version) || version=="SC79";
        internal static bool HasSevenChargesReward(string version) => HasChapterCards(version) || version=="SC78";
        internal static bool HasAftermath(string version) => HasSevenChargesReward(version) || version=="SC77";
        internal static bool HasSummitReward(string version) => HasAftermath(version) || version=="SC76";
        internal static bool HasYiling(string version) => HasSummitReward(version) || version=="SC75";
        internal static bool HasTianRewards(string version) => HasYiling(version) || version=="SC74";
        internal static bool HasYongwang(string version) => HasTianRewards(version) || version=="SC73";
        internal static bool HasFinalBoss(string version) => HasYongwang(version) || version=="SC72" || version=="SC71";
        internal static bool HasRouteChoices(string version) => HasFinalBoss(version) || version=="SC70";
        internal static bool HasChapterTiers(string version) => HasRouteChoices(version) || version=="SC69";
        internal static bool HasScoutPursuit(string version) => HasChapterTiers(version) || version=="SC68";
        internal static bool HasInnate(string version) => HasScoutPursuit(version) || version=="SC67";
        internal static bool HasMemorialGifts(string version) => HasInnate(version) || version=="SC66";
        internal static bool HasEncounterPacing(string version) => HasMemorialGifts(version) || version=="SC65";
        internal static bool HasMemorial(string version) => HasEncounterPacing(version) || version=="SC64";
        internal static bool HasIronArmor(string version) => HasMemorial(version) || version=="SC63";
        internal static bool HasSkirmishPools(string version) => HasIronArmor(version) || version=="SC62";
        internal static bool HasChapterEncounters(string version) => HasSkirmishPools(version) || version=="SC61";
        internal static bool HasTutorialWolf(string version) => HasChapterEncounters(version) || version=="SC60";
        internal static bool HasConsequences(string version) => HasTutorialWolf(version) || version=="SC59";
        internal static bool OmitsScoutCard(string version) => HasConsequences(version) || version=="SC58";
        internal static bool HasRandomOpening(string version) => OmitsScoutCard(version) || version=="SC57";
        internal static bool HasEncounterOrders(string version) => HasRandomOpening(version) || version=="SC56";
        internal static bool HasRoadEvents(string version) => HasEncounterOrders(version) || version=="SC55";
        internal static bool HasProfessions(string version) => HasRoadEvents(version) || version=="SC54" || version=="SC53";
        internal static StarterSet LatestInfantry(string version) =>
            version=="SC52" ? StarterSet.InfantryRelentless : StarterSet.Infantry;
        internal static bool HasInfantry(string version) => HasProfessions(version) || version=="SC52";
        // Keep the original enemy rules only for recorded campaigns.
        internal static bool LegacyEnemyDistance(string version) =>
            version=="SC48" || version=="SC49" || version=="SC50" || version=="SC51";
        internal static bool HasShopUnlocks(string version) => HasInfantry(version) || version=="SC51" || version=="SC50" || version=="SC49";
        internal static bool HasRankedCards(string version) => HasShopUnlocks(version) || version=="SC48" || version=="SC47" || version=="SC46";
        internal static bool HasExpandedDeck(string version) => HasRankedCards(version) || version=="SC45";
        internal static bool HasCampChoices(string version) => HasExpandedDeck(version) || version=="SC44";
        static bool HasRiderSupport(string version) => HasCampChoices(version) || version=="SC43";
        static bool HasDistanceTools(string version) => HasRiderSupport(version) || version=="SC42";
        internal static bool HasOpeningTreasures(string version) => HasDistanceTools(version) || version=="SC41";
        static bool HasChargeSupport(string version) => HasOpeningTreasures(version) || version=="SC40";
        static bool HasCavalrySupport(string version) => HasChargeSupport(version) || version=="SC39";
        internal static bool HasEnemyHealthFloor(string version) => HasCavalrySupport(version) || version=="SC38";
        internal static bool HasLongRaid(string version) => HasEnemyHealthFloor(version) || version=="SC37";
        internal static bool HasLeadCharge(string version) => HasLongRaid(version) || version=="SC36";
        internal static bool HasXiangfanEvents(string version) => HasLeadCharge(version) || version=="SC35";
        internal static bool HasRandomChapters(string version) => HasXiangfanEvents(version) || version=="SC34";
        internal static bool HasArmyDrums(string version) => HasRandomChapters(version) || version=="SC33";
        internal static bool CanCommandRecruits(string version) => HasArmyDrums(version) || version=="SC32";
        internal static bool HasAllRiders(string version) => CanCommandRecruits(version) || version=="SC31";
        static bool ExcludesFollowUpDrums(string version) => HasAllRiders(version) || version=="SC30";
        static bool HasPaperStrategy(string version) => ExcludesFollowUpDrums(version) || version=="SC29";
        static bool HasStronghold(string version) => HasPaperStrategy(version) || version=="SC28";
        internal static bool HasDebuffCards(string version) => HasStronghold(version) || version=="SC27";
        internal static bool HasStoryChapters(string version) => HasDebuffCards(version) || version=="SC26" || version=="SC25";
        static bool HasRandomShop(string version) => HasStoryChapters(version) || version=="SC24";
        public bool RandomShop => HasRandomShop(RulesVersion);
        static bool HasNewTreasures(string version) => HasRandomShop(version) || version=="SC23";
        internal static bool HasBattleDrops(string version) => HasNewTreasures(version) || version=="SC22";
        internal static bool HasDistanceSaddle(string version) => HasBattleDrops(version) || version=="SC21";
        static bool HasCardRewards(string version) => HasDistanceSaddle(version) || version=="SC20";
        internal static bool HasRouted(string version) => HasCardRewards(version) || version=="SC19";
        internal static bool HasZhao(string version) => HasRouted(version) || version=="SC18";
        internal static bool HasTiger(string version) => HasZhao(version) || version=="SC17";
        internal static bool HasBear(string version) => HasTiger(version) || version=="SC16";
        internal static bool HasMarauders(string version) => HasBear(version) || version=="SC15";
        internal static bool HasBandits(string version) => HasMarauders(version) || version=="SC14" || version=="SC13" || version=="SC12";
        static bool HasFortification(string version) => HasBandits(version) || version=="SC11" || version=="SC10" || version=="SC9";
        static bool RollsMystery(string version) => HasFortification(version) || version=="SC8";
        internal static bool HasExtraRooms(string version) => RollsMystery(version) || version=="SC7";
        public static bool Supports(string version) => HasExtraRooms(version) || version=="SC6" || version=="SC5" || version=="SC4" || version=="SC3";
        public bool HasMysteryRolls => RollsMystery(RulesVersion);
        internal bool FortifiedBoss => HasFortification(RulesVersion) && Changping && StratagemAccepted==false;
        public readonly string RulesVersion;
        public bool HasQuartermasters => RulesVersion!="SC3";
        public int SupplyCapacity => HasBattleDrops(RulesVersion) ? Battle.BagCapacity : Battle.BagCapacity-1;
        // SC100 uses the profession's existing boss wins, including the departure
        // snapshot in the replay. Fixed campaign gifts keep their own conditions.
        internal static int WinsFor(Kit kit)
        {
            switch(kit) {
                case Kit.Rations: case Kit.Medicine: case Kit.Smoke: case Kit.Prepared: return 0;
                case Kit.Feint: return 1;
                case Kit.BrickForJade: return 2;
                case Kit.Retain: case Kit.Windfall: return 4;
                case Kit.LastStand: return 6;
                default: throw new System.ArgumentOutOfRangeException(nameof(kit));
            }
        }

        internal static int WinsFor(Treasure item)
        {
            switch(item) {
                case Treasure.Seal: case Treasure.Bow: case Treasure.Saddle:
                case Treasure.SupplyCart: case Treasure.SixTeachings: case Treasure.VanguardDrum:
                case Treasure.FormationChart: case Treasure.Caltrops:
                case Treasure.RedHare: case Treasure.HorseArmor:
                case Treasure.EagleEye: case Treasure.SteelBow: return 0;

                case Treasure.CommandFlag: case Treasure.HeartMirror: case Treasure.Warrant:
                case Treasure.ArmyLance: case Treasure.Reins:
                case Treasure.GooseArrow: case Treasure.FeatherBoots: case Treasure.Quiver: return 1;

                case Treasure.Wumu: case Treasure.Repeater: case Treasure.HanManual:
                case Treasure.TigerTally: case Treasure.SilverStirrup:
                case Treasure.IronBow: case Treasure.ThumbRing: return 2;

                case Treasure.Sunzi: case Treasure.Yinfu: case Treasure.JadeSeal:
                case Treasure.HeavyArmor: case Treasure.MilitiaRoll:
                case Treasure.ShortBow: case Treasure.Wuzhui:
                case Treasure.DragonString: case Treasure.EagleArrow: case Treasure.TigerBow: return 4;

                case Treasure.BurnBoats: case Treasure.LastStandFlag: case Treasure.ForcedMarch:
                case Treasure.LoneMarch: case Treasure.MeritSeal:
                case Treasure.Dilu: case Treasure.YangBow: return 6;

                // Story rewards are not sold or rolled through the ordinary catalog.
                case Treasure.FeatherFan: case Treasure.RavenWhistle: case Treasure.ChampionSeal:
                case Treasure.ImperialToken: case Treasure.Parasol: case Treasure.Artillery:
                case Treasure.GeshuSaber: case Treasure.ZhaoToken: case Treasure.LegacyOfXiang:
                case Treasure.PoetFlask: case Treasure.DragonSpear: case Treasure.LastBanner: return -1;
                default: throw new System.ArgumentOutOfRangeException(nameof(item));
            }
        }

        internal static bool FitsProfession(Treasure item,StarterSet role)
        {
            if(Battle.IsCavalryTreasure(item) || item==Treasure.SilverStirrup || item==Treasure.LoneMarch)
                return role==StarterSet.Cavalry;
            if(Battle.IsArcherTreasure(item)) return role==StarterSet.Archer;
            if(item==Treasure.HanManual) return role==StarterSet.Cavalry || role==StarterSet.Shield;
            if(item==Treasure.HeavyArmor) return role==StarterSet.Cavalry || role==StarterSet.Archer;
            return true;
        }

        internal bool ItemUnlocked(Treasure item) => !HasItemProgress(RulesVersion) ||
            (FitsProfession(item,Profession) && WinsFor(item)<=CardWins);
        internal bool KitUnlocked(Kit kit) => !HasItemProgress(RulesVersion) || WinsFor(kit)<=CardWins;

        // Preserve enum order and one random draw per kit, even for Windfall.
        internal Kit RollKit(RunRandom stream,bool fromWindfall=false)
        {
            int count=RandomShop ? Battle.KitNames.Length : Battle.OriginalKitCount;
            var pool=new List<Kit>(count);
            for(int i=0;i<count;i++) {
                var kit=(Kit)i;
                if(KitUnlocked(kit) && (!fromWindfall || kit!=Kit.Windfall)) pool.Add(kit);
            }
            return pool[stream.Next(pool.Count)];
        }

        // Drops and random shops share catalog order. The council fan is never in stock.
        internal bool AvailableTreasure(Treasure item) => ItemUnlocked(item) && !Owns(item) && !waitingTreasures.Contains(item) &&
            (item<Treasure.HanManual || (Relics && item<=Treasure.Warrant &&
                (item!=Treasure.HanManual || CavalryArts || Shield) &&
                (item!=Treasure.SilverStirrup || CavalryArts) &&
                (item!=Treasure.HeavyArmor || CavalryArts || Archer))) &&
            (!Battle.IsCavalryTreasure(item) || CavalryArts) &&
            (!Battle.IsArcherTreasure(item) || ArcherRevision>=(Battle.IsPowerTreasure(item)?10:6)) &&
            (HasOpeningTreasures(RulesVersion) || (HasNewTreasures(RulesVersion)
                ? item<Treasure.FeatherFan : (int)item<Battle.OriginalTreasureCount));
        // Keep the first six stock indices stable for older purchase commands.
        static readonly IReadOnlyList<Offer> CurrentCatalog=CreateCatalog(50), LegacyCatalog=CreateCatalog(20);
        IReadOnlyList<Offer> Catalog => HasRepricedMedicine(RulesVersion) ? CurrentCatalog : LegacyCatalog;
        static IReadOnlyList<Offer> CreateCatalog(int medicinePrice) => System.Array.AsReadOnly(new[]{
            new Offer(Treasure.Seal,50), new Offer(Treasure.Bow,80), new Offer(Treasure.Saddle,100),
            new Offer(Kit.Rations,20), new Offer(Kit.Medicine,medicinePrice), new Offer(Kit.Smoke,20),
            new Offer(Treasure.SupplyCart,100), new Offer(Treasure.SixTeachings,100), new Offer(Treasure.CommandFlag,100),
            new Offer(Kit.BrickForJade,20), new Offer(Kit.Windfall,20), new Offer(Kit.LastStand,20),
            new Offer(Kit.Retain,20), new Offer(Kit.Prepared,20), new Offer(Kit.Feint,20),
            new Offer(Treasure.VanguardDrum,40), new Offer(Treasure.FormationChart,30),
            new Offer(Treasure.Caltrops,60), new Offer(Treasure.HeartMirror,120),
            new Offer(Treasure.EagleEye,80), new Offer(Treasure.GooseArrow,80), new Offer(Treasure.FeatherBoots,80),
            new Offer(Treasure.IronBow,80), new Offer(Treasure.Quiver,80),
            new Offer(Treasure.RedHare,80), new Offer(Treasure.HorseArmor,80), new Offer(Treasure.TigerTally,80),
            new Offer(Treasure.Reins,80), new Offer(Treasure.ShortBow,80), new Offer(Treasure.ArmyLance,80),
            new Offer(Treasure.Dilu,80), new Offer(Treasure.Wuzhui,80),
            new Offer(Treasure.DragonString,80), new Offer(Treasure.SteelBow,80), new Offer(Treasure.ThumbRing,80),
            new Offer(Treasure.EagleArrow,80), new Offer(Treasure.TigerBow,80), new Offer(Treasure.YangBow,80),
            new Offer(Treasure.HanManual,80), new Offer(Treasure.SilverStirrup,100),
            new Offer(Treasure.MilitiaRoll,80), new Offer(Treasure.HeavyArmor,80),
            new Offer(Treasure.Repeater,80), new Offer(Treasure.Sunzi,60), new Offer(Treasure.Wumu,80),
            new Offer(Treasure.Yinfu,60), new Offer(Treasure.Warrant,80)
        });
        public const int ShopCardCount=5;
        public const int ShopRefreshPrice=30;
        public bool ShopRefreshed { get; private set; }
        public bool CanRefreshShop => Shopping && HasShopRefresh(RulesVersion) && !ShopRefreshed && balance>=ShopRefreshPrice;

        int ShopCardPrice(Card card)
        {
            if(!HasRankedCards(RulesVersion)) return 30;
            switch(Battle.RankOf(card)) {
                case CardRank.Huang: return 15;
                case CardRank.Xuan: return 30;
                case CardRank.Di: return 60;
                case CardRank.Tian: return 120;
                default: throw new System.InvalidOperationException("Campaign rewards cannot be sold.");
            }
        }
        public IReadOnlyList<Offer> Stock { get; private set; }=System.Array.Empty<Offer>();
        readonly HashSet<Card> soldCards=new HashSet<Card>();
        // A battle plays with a copy of this deck, including duplicates.
        public const int RewardCount=4;
        public IReadOnlyList<Card> CardRewards { get; private set; }=System.Array.Empty<Card>();
        readonly List<Treasure> droppedTreasures=new List<Treasure>(2);
        public IReadOnlyList<Treasure> DroppedTreasures => droppedTreasures;
        public Kit? DroppedKit { get; private set; }
        public bool KitOverflow { get; private set; }
        bool settled;
        bool bulwarkAwarded;
        public bool EarnedBulwark { get; private set; }
        bool unyieldingAwarded,standAwarded;
        public bool EarnedLastStand { get; private set; }
        internal bool HasResolveCards => ShieldRevision>=8;
        internal bool HasUnyielding => HasResolveCards && deck.Contains(Card.Unyielding);
        internal bool SummitOffersUnyielding => Shield && HasSummitReward(RulesVersion);
        internal bool GrantsUnyielding(Card card) => HasResolveCards && !HasSummitReward(RulesVersion) &&
            !unyieldingAwarded && Battle.IsResolveTactic(card);

        // Preserve the one-time bonus and deck order of pre-SC76 replays.
        void TakeCard(Card card)
        {
            deck.Add(card);
            if(card==Card.Unyielding) unyieldingAwarded=true;
            if(!GrantsUnyielding(card)) return;
            deck.Add(Card.Unyielding);
            unyieldingAwarded=true;
        }

        // Stable bit positions in local saves and W headers. Append only.
        static readonly Card[] bossCards={
            Card.Stronghold, Card.PaperStrategy, Card.Flood, Card.MountedArchery,
            Card.TenSteps, Card.LeaveNoTrace, Card.SevenCharges,
            Card.ThousandRide, Card.Bulwark, Card.StandFirm, Card.Overrun,
            Card.SplitSky, Card.Decapitate, Card.MasterArcher, Card.Unerring
        };
        internal static readonly int TianMask=(1<<bossCards.Length)-1;
        internal static int TianMaskFor(string version) => HasChapterCards(version) ? TianMask : HasSevenChargesReward(version) ? 127 :
            HasTianRewards(version) ? 63 : 0;
        internal readonly int StartingWins;
        internal int BossWins { get; private set; }
        internal int CardWins => StartingWins+BossWins;
        internal CardGroup NewGroup { get; private set; }
        bool LockedCard(Card card) => HasCardProgress(RulesVersion) && CardGroup.WinsFor(card)>CardWins;

        internal readonly int TianUnlocks;
        internal int EarnedTian { get; private set; }
        internal static int TianBit(Card card)
        {
            int index=System.Array.IndexOf(bossCards,card);
            return index<0 ? 0 : 1<<index;
        }

        internal static string TianNames(int bits)
        {
            var names=new List<string>();
            foreach(var card in bossCards)
                if((bits&TianBit(card))!=0) names.Add(Battle.Cards[(int)card].Name);
            return string.Join("、",names);
        }

        // Chapter unlocks take effect on departure. Shops never see a boss-specific card.
        internal List<Card> TianCards(bool shop)
        {
            var pool=new List<Card>();
            if(!HasTianRewards(RulesVersion)) return pool;
            for(int i=0;i<Battle.Cards.Length;i++) {
                var card=(Card)i;
                if(card==Card.ConquerorSpirit || Battle.RankOf(card)!=CardRank.Tian || Battle.Cards[i].Temporary || Battle.Cards[i].Unplayable) continue;
                if(LockedCard(card)) continue;
                int bit=TianBit(card)&TianMaskFor(RulesVersion);
                if(bit!=0 && (shop || (TianUnlocks&bit)==0)) continue;
                if((!Archer && Battle.IsArcherExclusive(card)) || (!Shield && Battle.IsShieldExclusive(card)) ||
                   (!Infantry && Battle.IsInfantryExclusive(card)) || (Profession!=StarterSet.Cavalry && Battle.IsCavalryExclusive(card))) continue;
                pool.Add(card);
            }
            return pool;
        }

        public string FerryPrize { get; private set; }
        int ferryMerit;
        void AwardPoem(Card card)
        {
            EarnedTian|=TianBit(card);
            bool duplicate=deck.Contains(card);
            if(duplicate) ferryMerit+=60;
            else TakeCard(card);
            string prize=Battle.Cards[(int)card].Name+(duplicate?"（军功＋60）":"");
            FerryPrize=FerryPrize==null ? prize : FerryPrize+"、"+prize;
        }

        bool EarnsSevenCharges => Fight?.Yiling==true && Profession==StarterSet.Cavalry && YilingEnding=="六旗破吴";
        internal bool SevenChargesReward => HasSevenChargesReward(RulesVersion) && EarnsSevenCharges;

        // Older replays can prove these victories without changing their rewards or random stream.
        int priorChapterWins;
        internal int VerifiedTian => EarnedTian | priorChapterWins;
        internal Card? ChapterCard { get; private set; }

        Card? ChapterWin()
        {
            if(!BossCleared || Fight.Withdrew) return null;
            if(Profession==StarterSet.Cavalry) {
                if(Fight.SealedSummit && MarchOrder==MobeiOrder.Vanguard) return Card.ThousandRide;
                if(Fight.Sortie && !Fight.Boss.Alive) return Card.Overrun;
                if(Fight.ReturnOrder && !Fight.XiangFell && !Fight.Boss.Alive) return Card.Decapitate;
            }
            if(Shield && Fight.ZhangHe && !Fight.Boss.Alive)
                return Fight.CutOff ? Card.StandFirm : Card.Bulwark;
            if(Infantry && Fight.BrokeArmorInTime) return Card.SplitSky;
            if(Archer && Fight.HuanSurvived) return Card.MasterArcher;
            if(Archer && Fight.Tumu && Fight.EmperorSaved && Fight.ZhangLife>0) return Card.Unerring;
            return null;
        }

        internal void VictoryRewards()
        {
            if(!HasCardRewards(RulesVersion) || Fight?.EarnsRewards!=true || settled) return;
            settled=true;
            // A successful defence counts. An escape, recall or the first half
            // of Xiangfan does not. Count before any chapter-specific early return.
            if(BossCleared && !Fight.Withdrew && !Fight.TimedRetreat) {
                BossWins++;
                if(HasCardProgress(RulesVersion)) {
                    int stage=CardGroup.Stage(CardWins);
                    if(CardGroup.Thresholds[stage]==CardWins) NewGroup=CardGroup.For(Profession)[stage];
                }
            }
            ChapterCard=null;
            var prize=ChapterWin();
            if(prize.HasValue) {
                if(HasChapterCards(RulesVersion)) {
                    ChapterCard=prize;
                    EarnedTian|=TianBit(prize.Value);
                } else priorChapterWins|=TianBit(prize.Value);
            }
            if(Yiling && !Fight.FinalBoss) {
                if(Fight.Yiling) {
                    YilingEnding=YilingResult(Fight.Withdrew,false);
                    // Old verified wins count towards journal migration without changing their draft or RNG.
                    if(EarnsSevenCharges)
                        EarnedTian|=TianBit(Card.SevenCharges);
                    if(Fight.Withdrew || (Act==Acts && !SevenChargesReward)) return;
                } else if(Fight.State==Phase.Held) RescueGroup(CurrentRescue);
            }
            if(Fight.TimedRetreat) {
                var targets=equipment.FindAll(Losable);
                if(targets.Count>0) {
                    var paid=targets[random.Next(targets.Count)];
                    equipment.Remove(paid);
                    EventText="逾期班师 · 失去"+Battle.TreasureTitles[(int)paid];
                } else EventText="逾期班师";
                return;
            }
            if(Fight.JinGeneral && !Deadline && Obeyed==false && !Fight.Boss.Alive) NorthernVictory=true;
            // Boss rewards can skip the normal banking step (e.g. Xu Huang).
            if(Fight.DeliveredLetter) { balance+=60; bankedEarnings+=60; }
            if(Fight.Yongwang) {
                if(Infantry && Fight.Boats>0) AwardPoem(Card.TenSteps);
                if(Fight.Boats==Battle.FerryCount) AwardPoem(Card.LeaveNoTrace);
                return;
            }
            if(Fight.Bitiguan && !ChapterCard.HasValue) return;
            if(Fight.Tongguan) {
                if(Fight.Withdrew || (Act==Acts && !ChapterCard.HasValue)) return;
                if(Act<Acts && Fight.Sortie && !Owns(Treasure.GeshuSaber)) {
                    GrantTreasure(Treasure.GeshuSaber,true);
                }
            }
            if(Fight.Tumu) {
                TumuRewards=TumuLoot.Earned(Fight.EmperorSaved,Fight.SavedCount);
                Honors=TumuLoot.Honors(Fight.EmperorSaved,Fight.SavedCount,Fight.ZhangLife>0);
                if(Act<Acts) {
                    foreach(var item in TumuLoot.Items) {
                        if(!TumuLoot.Grants(TumuRewards,item) || Owns(item)) continue;
                        GrantTreasure(item,true);
                    }
                }
                if(!ChapterCard.HasValue) return;
            }
            if(Jieting && Current==Room.Boss && !ChapterCard.HasValue) {
                if(Fight.HeldSummit) SettleSummitRetreat();
                return;
            }
            if(Xiangfan && Current==Room.Boss) {
                if(EarnsFlood && defeatedXuHuang) EarnedTian|=TianBit(Card.Flood);
                if(EarnsFlood) deck.Add(Card.Flood);
                return;
            }
            if(Fight.SealedSummit) {
                GrantTreasure(Treasure.ChampionSeal,true);
            }
            // Award once per run, even if training later removes the card.
            bool legacyElite=Current==Room.Elite && !HasTianRewards(RulesVersion);
            if(HasShieldArts && legacyElite && !bulwarkAwarded) {
                deck.Add(Card.Bulwark);
                bulwarkAwarded=EarnedBulwark=true;
            } else if(HasResolveCards && legacyElite && !standAwarded) {
                deck.Add(Card.StandFirm);
                standAwarded=EarnedLastStand=true;
            }
            if(EarnsMountedArchery) {
                EarnedTian|=TianBit(Card.MountedArchery);
                deck.Add(Card.MountedArchery);
            }
            if(Yian && Current==Room.Boss && Fight.HuanSurvived) {
                GrantTreasure(Treasure.RavenWhistle,true);
            }
            var choices=RollCards(shop:false);
            if(SevenChargesReward) choices[0]=Card.SevenCharges;
            if(ChapterCard.HasValue) choices[0]=ChapterCard.Value;
            if(Changping && Current==Room.Boss && !Fight.Boss.Alive) {
                if(HasStronghold(RulesVersion) && StratagemAccepted==false) {
                    choices[0]=Card.Stronghold;
                    zhaoSurvivors=true;
                }
                if(HasPaperStrategy(RulesVersion) && StratagemAccepted==true) choices[0]=Card.PaperStrategy;
                EarnedTian|=TianBit(choices[0]);
            }
            if(HasTianRewards(RulesVersion) && BossCleared && !Fight.CampsBroken && random.Next(2)==0) {
                var manuals=TianCards(shop:false);
                // Leave the fixed first option in place and avoid duplicating Li Mu's automatic award.
                manuals.Remove(choices[0]);
                if(EarnsMountedArchery) manuals.Remove(Card.MountedArchery);
                if(manuals.Count>0) choices[Changping || SevenChargesReward || ChapterCard.HasValue?1:0]=manuals[random.Next(manuals.Count)];
            }
            if(legacyElite && (CavalryArts || Starters==StarterSet.Infantry || HasYongwang(RulesVersion))) {
                var manuals=new List<Card>();
                if(CavalryArts || Starters==StarterSet.Infantry) {
                    for(Card card=CavalryArts ? Card.Whip : Card.Swallow;card<=(CavalryArts ? Card.Decapitate : Card.SwordUnity);card++)
                        if(Battle.RankOf(card)==CardRank.Tian && !deck.Contains(card)) manuals.Add(card);
                }
                if(HasYongwang(RulesVersion) && Starters!=StarterSet.Infantry && !deck.Contains(Card.LeaveNoTrace))
                    manuals.Add(Card.LeaveNoTrace);
                // Shield and bow have no dedicated manual slot. Match the one-in-five
                // chance of this common card in the original sword pool.
                if(manuals.Count>0 && (CavalryArts || Infantry || random.Next(5)==0))
                    choices[0]=manuals[random.Next(manuals.Count)];
            }
            CardRewards=System.Array.AsReadOnly(choices);
            if(HasBattleDrops(RulesVersion) && (!Fight.ScoutPursuit || Fight.ScoutKills>=2)) RollDrops();
        }

        internal static CardRank RewardRank(int roll)
        {
            if(roll<0 || roll>=100) throw new System.ArgumentOutOfRangeException(nameof(roll));
            if(roll<15) return CardRank.Huang;
            if(roll<80) return CardRank.Xuan;
            return CardRank.Di;
        }

        internal List<Card> RegularCards()
        {
            var pool=new List<Card>();
            // SC20–26 rewards and SC24–26 shops must draw from the original pool.
            int end=HasDebuffCards(RulesVersion) ? (int)Card.Stronghold : (int)Card.Weaken;
            for(int id=0;id<end;id++) {
                // Keep card IDs and the draw order of recorded campaigns intact.
                if(id==(int)Card.Scout && OmitsScoutCard(RulesVersion)) continue;
                // Before SC30 both follow-up cards occupied slots in the replay pool.
                if(ExcludesFollowUpDrums(RulesVersion) && (id==(int)Card.SecondDrum || id==(int)Card.ThirdDrum)) continue;
                var tactic=Battle.Cards[id];
                if(!tactic.Temporary && !tactic.Unplayable) pool.Add((Card)id);
            }
            if(HasLeadCharge(RulesVersion)) pool.Add(Card.LeadCharge);
            if(HasLongRaid(RulesVersion)) pool.Add(Card.LongRaid);
            if(HasCavalrySupport(RulesVersion)) {
                pool.Add(Card.CavalryCover);
                pool.Add(Card.GrainRaid);
                pool.Add(Card.Courier);
            }
            if(HasChargeSupport(RulesVersion)) {
                pool.Add(Card.ReformRanks);
                pool.Add(Card.Plunder);
                pool.Add(Card.Regroup);
            }
            if(HasDistanceTools(RulesVersion)) {
                pool.Add(Card.ReinIn);
                pool.Add(Card.TravelLight);
                pool.Add(Card.SpurOn);
            }
            if(HasRiderSupport(RulesVersion)) {
                pool.Add(Card.MountedGuard);
                pool.Add(Card.Forage);
                pool.Add(Card.Recruit);
            }
            // Campaign-only cards are awarded by their events, never by a shop or random drop.
            pool.RemoveAll(card=>Battle.RankOf(card)==CardRank.Tian);
            if(Infantry || Shield || Archer) pool.RemoveAll(Battle.IsCavalryExclusive);
            if(Archer) {
                pool.Add(Card.BowStrike);
                pool.Add(Card.BowGuard);
                if(ArcherRevision>=2) pool.Add(Card.ArrowRain);
                if(ArcherRevision>=4) pool.Add(Card.Snipe);
                if(ArcherRevision>=5) {
                    pool.Add(Card.PartingShot);
                    pool.Add(Card.QuickRetreat);
                    pool.Add(Card.CloseShot);
                    pool.Add(Card.LongShot);
                    pool.Add(Card.ChaseWind);
                }
                if(ArcherRevision>=6)
                    for(Card card=Card.Lure;card<=Card.Restock;card++) pool.Add(card);
                if(ArcherRevision>=7) pool.Add(Card.FieryAssault);
                if(ArcherRevision>=8)
                    for(Card card=Card.DrawBow;card<=Card.Stockpile;card++) pool.Add(card);
                if(ArcherRevision>=9)
                    for(Card card=Card.Tumble;card<=Card.FillQuiver;card++) pool.Add(card);
                if(ArcherRevision>=10) {
                    for(Card card=Card.DrawString;card<=Card.OpportunityShot;card++) pool.Add(card);
                    if(HasStringWind(RulesVersion)) pool.Add(Card.StringWind);
                    if(HasSchoolBridges(RulesVersion)) pool.Add(Card.VolleyPower);
                }
            }
            if(Shield) {
                pool.Add(Card.ShieldStrike);
                pool.Add(Card.ShieldGuard);
            }
            if(Infantry) {
                pool.Add(Card.SwordStrike);
                pool.Add(Card.SwordGuard);
                if(Starters>=StarterSet.InfantryForest) pool.Add(Card.ForestStrike);
                if(Starters>=StarterSet.InfantryLamp) pool.Add(Card.Lamplight);
                if(Starters>=StarterSet.InfantryRelentless) pool.Add(Card.Relentless);
                if(Starters>=StarterSet.InfantryWave) pool.Add(Card.SwordWave);
                if(Starters>=StarterSet.InfantryBamboo) pool.Add(Card.BambooBreak);
                if(Starters==StarterSet.Infantry) {
                    for(Card card=Card.Swallow;card<=Card.SwordUnity;card++)
                        if(Battle.RankOf(card)!=CardRank.Tian) pool.Add(card);
                    if(HasSwordTraining(RulesVersion)) pool.Add(Card.SwordTraining);
                    if(HasSchoolBridges(RulesVersion)) pool.Add(Card.DodgeIntent);
                }
            }
            if(HasProfessions(RulesVersion)) pool.Add(Card.Dismantle);
            if(CavalryArts) {
                for(Card card=Card.Whip;card<=Card.Decapitate;card++)
                    if(Battle.RankOf(card)!=CardRank.Tian) pool.Add(card);
                if(HasCavalryBridges(RulesVersion)) {
                    pool.Add(Card.ChargeRecruit);
                    pool.Add(Card.FlankingRide);
                }
            }
            if(Shield && Starters!=StarterSet.ShieldOriginal) {
                pool.Add(Card.ShieldBash);
                pool.Add(Card.ShieldSpikes);
                pool.Add(Card.SideBySide);
                pool.Add(Card.Replenish);
                pool.Add(Card.IronWall);
                pool.Add(Card.ShieldAdvance);
                if(ShieldRevision>=3) pool.Add(Card.Immovable);
                if(HasShieldArts) {
                    pool.Add(Card.HiddenBlade);
                    pool.Add(Card.CoveredStrike);
                    pool.Add(Card.ReformShields);
                    pool.Add(Card.GuardAssault);
                    pool.Add(Card.Brotherhood);
                }
                if(ShieldRevision>=6) {
                    pool.Add(Card.Parry);
                    pool.Add(Card.Redirect);
                    pool.Add(Card.PatientDefense);
                }
                if(ShieldRevision>=7) {
                    for(Card card=Card.ReadMoves;card<=Card.BreakRanks;card++) pool.Add(card);
                }
                if(HasResolveCards) {
                    for(Card card=Card.BitterRuse;card<=Card.DesperateCounter;card++) pool.Add(card);
                    if(HasSchoolBridges(RulesVersion)) {
                        pool.Add(Card.BloodRecruit);
                        pool.Add(Card.HoldGround);
                    }
                }
            }
            if(HasCardProgress(RulesVersion)) pool.RemoveAll(LockedCard);
            return pool;
        }

        Card[] RollCards(bool shop)
        {
            var pool=RegularCards();
            if(shop) {
                pool.AddRange(TianCards(shop:true));
                if(ShopRefreshed)
                    foreach(var offer in Stock)
                        if(offer.Tactic.HasValue) pool.Remove(offer.Tactic.Value);
            } else if(ExcludesStarterRewards(RulesVersion)) {
                pool.RemoveAll(Battle.IsStarter);
            }
            bool byRank=!shop && HasRankedCards(RulesVersion);
            var choices=new Card[shop ? ShopCardCount : RewardCount+(Current==Room.Elite && Owns(Treasure.Warrant)?1:0)];
            bool introduce=!shop && NewGroup!=null;
            for(int i=0;i<choices.Length;i++) {
                // Remove only the chosen card so the next slot keeps the same rank odds.
                var candidates=pool;
                if(byRank) {
                    var rank=RewardRank(random.Next(100));
                    candidates=pool.FindAll(card=>Battle.RankOf(card)==rank);
                    // Empty ranks (including Huang from SC102) fall back to Xuan.
                    if(candidates.Count==0) candidates=pool.FindAll(card=>Battle.RankOf(card)==CardRank.Xuan);
                }
                // Slots 0 and 1 can be replaced by chapter prizes. Keep the last
                // slot for a new regular card unless another safe slot has one.
                if(introduce && i==choices.Length-1) {
                    candidates=candidates.FindAll(card=>CardGroup.WinsFor(card)==CardWins);
                    if(candidates.Count==0) candidates=pool.FindAll(card=>CardGroup.WinsFor(card)==CardWins);
                }
                choices[i]=candidates[random.Next(candidates.Count)];
                if(introduce && i>=2 && CardGroup.WinsFor(choices[i])==CardWins) introduce=false;
                pool.Remove(choices[i]);
            }
            return choices;
        }

        internal static int TreasureChance(int act) => 60+5*(act-1);
        internal static int SecondTreasureChance(int act) => act==1 ? 8 : act==2 ? 10 : 15;
        internal static int KitChance(Room room,int act) =>
            room==Room.Elite ? 50+5*(act-1) : room==Room.Skirmish ? 30+5*(act-1) : 0;

        // Only the original map icon counts. A chart can reveal a mystery
        // without turning it into a marked elite. The path resets each act.
        internal bool GuaranteesTreasure(int row,int column)
        {
            if(!HasEliteGuarantee(RulesVersion) || Map.At(row,column)!=Room.Elite) return false;
            for(int i=1;i<row;i++)
                if(Map.At(i,path[i])==Room.Elite) return false;
            for(int i=0;i<Catalog.Count;i++)
                if(Catalog[i].Equipment.HasValue && CanDrop(Catalog[i].Equipment.Value)) return true;
            return false;
        }

        void RollDrops()
        {
            if(Current!=Room.Elite && Current!=Room.Skirmish) return;
            // A vow replaces only the treasure roll. Kits still use the standard chance.
            bool pledged=PrepareOath();
            bool treasure=!pledged && Current==Room.Elite && random.Next(100)<TreasureChance(Act);
            bool kit=random.Next(100)<KitChance(Current,Act);
            if(!pledged && (treasure || (Current==Room.Elite && GuaranteesTreasure(Row,path[Row])))) {
                int count=random.Next(100)<SecondTreasureChance(Act) ? 2 : 1;
                var available=CommonTreasures();
                for(int pick=0;pick<count && available.Count>0;pick++) {
                    int index=random.Next(available.Count);
                    var item=available[index];
                    available.RemoveAt(index);
                    GrantTreasure(item,true);
                }
            }
            if(kit) {
                DroppedKit=RollKit(random);
                KitOverflow=!CarryKit(DroppedKit.Value);
            }
        }

        readonly List<Card> deck;
        public IReadOnlyList<Card> Deck => deck;
        // Keep marked copies first within each card type, without changing gameplay or replay slots.
        internal List<int> DeckDisplayOrder()
        {
            var order=new List<int>(deck.Count);
            for(int i=0;i<deck.Count;i++) order.Add(i);
            order.Sort((a,b)=>{
                int type=((int)deck[a]).CompareTo((int)deck[b]);
                if(type!=0) return type;
                bool markedA=IsInnate(a) || IsRetained(a), markedB=IsInnate(b) || IsRetained(b);
                return markedA==markedB ? a.CompareTo(b) : markedA ? -1 : 1;
            });
            return order;
        }
        public bool KnightErrant => deck.Contains(Card.TenSteps) && deck.Contains(Card.LeaveNoTrace);
        // Only permanent deck slots own the keyword. Temporary battle cards never reserve a slot.
        internal const int InnateLimit=5;
        readonly List<int> innateSlots=new List<int>(InnateLimit);
        internal int InnateCount => innateSlots.Count;
        internal bool IsInnate(int index) => innateSlots.Contains(index);
        internal bool GrantInnate(int index)
        {
            if(!HasInnate(RulesVersion) || index<0 || index>=deck.Count ||
               InnateCount>=InnateLimit || IsInnate(index)) return false;
            innateSlots.Add(index);
            return true;
        }
        readonly List<int> retainedSlots=new List<int>();
        internal bool HasRetained => retainedSlots.Count>0;
        internal bool IsRetained(int index) => retainedSlots.Contains(index);
        internal bool GrantRetain(int index)
        {
            if(!HasAftermath(RulesVersion) || index<0 || index>=deck.Count ||
               IsRetained(index) || Battle.Cards[(int)deck[index]].Retain) return false;
            retainedSlots.Add(index);
            return true;
        }
        internal void CopyDeckCard(int index)
        {
            deck.Add(deck[index]);
            if(IsInnate(index)) GrantInnate(deck.Count-1);
            if(IsRetained(index)) GrantRetain(deck.Count-1);
        }
        internal Card RemoveDeckCard(int index)
        {
            var card=deck[index];
            for(int i=orders.Count-1;i>=0;i--) {
                var mark=orders[i];
                if(mark.slot==index) {
                    if(mark.yinfu) NextArmor+=10;
                    orders.RemoveAt(i);
                } else if(mark.slot>index) mark.slot--;
            }
            deck.RemoveAt(index);
            RemoveSlot(innateSlots,index);
            RemoveSlot(retainedSlots,index);
            return card;
        }
        static void RemoveSlot(List<int> slots,int index)
        {
            slots.Remove(index);
            for(int i=0;i<slots.Count;i++) if(slots[i]>index) slots[i]--;
        }
        internal void LoseCard(Card card,bool innate=false,bool retained=false)
        {
            for(int i=0;i<deck.Count;i++)
                if(deck[i]==card && IsInnate(i)==innate && IsRetained(i)==retained) { RemoveDeckCard(i); return; }
        }

        // SC95. Pending rewards are reconstructed by replay. They never enter battle
        // stats, the merchant inventory or historical checks until explicitly accepted.
        internal const int TreasureLimit=12;
        internal bool LimitedTreasures => HasCapacity(RulesVersion);
        internal bool TreasureFull => LimitedTreasures && equipment.Count>=TreasureLimit;
        internal bool Permanent(Treasure item) => LimitedTreasures &&
            (item>=Treasure.BurnBoats && item<=Treasure.MeritSeal || item==Treasure.ChampionSeal ||
             item==Treasure.RavenWhistle || item==Treasure.LegacyOfXiang);
        internal bool CanRemoveTreasure(int slot) => LimitedTreasures && slot>=0 && slot<equipment.Count && !Permanent(equipment[slot]);
        internal bool HasRemovable => equipment.Exists(item=>!Permanent(item));
        internal bool HasTradeableTreasure {
            get {
                for(int i=supplies.Count;i<InventoryCount;i++) if(CarriedOffer(i).TurnInValue>0) return true;
                return false;
            }
        }

        readonly Queue<Treasure> waitingTreasures=new Queue<Treasure>();
        internal Treasure? PendingTreasure => waitingTreasures.Count==0 ? (Treasure?)null : waitingTreasures.Peek();
        int treasureBatch, giftSlot=-1;
        internal string TreasureProgress => treasureBatch>1 ? $"  ·  {treasureBatch-waitingTreasures.Count+1}/{treasureBatch}" : "";
        internal Treasure? VisitGift(int index)
        {
            if(!AwaitingVisit || Visit.Picking || index<0 || index>=Visit.Options.Count) return null;
            if(Visit.Kind==RoadKind.Oath && index==0) return Visit.Find;
            return Visit.Options[index].Item;
        }

        void GrantTreasure(Treasure item,bool drop=false)
        {
            if(giftSlot>=0) {
                equipment[giftSlot]=item;
                giftSlot=-1;
            } else if(TreasureFull) {
                waitingTreasures.Enqueue(item);
                treasureBatch++;
                return;
            } else equipment.Add(item);
            if(drop) droppedTreasures.Add(item);
        }

        internal bool DiscardTreasure(int slot)
        {
            if(!OnMap || !CanRemoveTreasure(slot) || PendingTreasure.HasValue) return false;
            equipment.RemoveAt(slot);
            history.Append(new RunAction('M',slot/10,slot%10));
            return true;
        }

        // Slots 0..11 replace one item. 12 declines this reward only.
        internal bool ResolveTreasure(int slot)
        {
            if(!TreasureFull || !PendingTreasure.HasValue || (slot!=TreasureLimit && !CanRemoveTreasure(slot))) return false;
            var item=waitingTreasures.Dequeue();
            if(slot!=TreasureLimit) {
                droppedTreasures.Remove(equipment[slot]);
                equipment[slot]=item;
                if(Fight!=null) droppedTreasures.Add(item);
            } else if(EventText!=null) {
                string name=Battle.TreasureTitles[(int)item];
                EventText=EventText.Replace("获得「"+name+"」","放弃「"+name+"」")
                    .Replace("诸葛亮赠你羽扇","未带走羽扇");
            }
            if(Visit!=null && EventText!=null) ArchiveVisit(Visit.Kind,Visit.Decision,EventText);
            history.Append(new RunAction('N',slot/10,slot%10));
            return true;
        }

        // A zero-price story item may be replaceable even though it cannot be sold.
        internal bool ExchangeTreasure(int slot,int stock)
        {
            if(!Shopping || !TreasureFull || !CanRemoveTreasure(slot) || HasTradeableTreasure ||
                stock<0 || stock>=Stock.Count || stock>9 || PurchaseBlocked(stock)!="宝物已满") return false;
            var offer=Stock[stock];
            if(balance<offer.Price || !offer.Equipment.HasValue) return false;
            balance-=offer.Price;
            equipment[slot]=offer.Equipment.Value;
            history.Append(new RunAction('O',slot,stock));
            return true;
        }

        readonly List<Treasure> equipment=new List<Treasure>();
        readonly List<Kit> supplies=new List<Kit>();
        public IReadOnlyList<Treasure> Equipment => equipment;
        public IReadOnlyList<Kit> Supplies => supplies;
        public bool Owns(Treasure item) => equipment.Contains(item);
        static bool Losable(Treasure item) => item!=Treasure.RavenWhistle && item!=Treasure.ChampionSeal;
        public int LosableCount => equipment.FindAll(Losable).Count;
        public bool Shopping => !OnMap && Current==Room.Quartermaster;
        // Include the current victory immediately, then bank it once when leaving the room.
        int balance;
        public int Reward => !HasQuartermasters || Fight?.EarnsRewards!=true ? 0 :
            Fight.Yongwang ? ferryMerit : Fight.ScoutPursuit ? Fight.ScoutMerit :
            Current==Room.Skirmish ? (Owns(Treasure.MeritSeal)?30:20)+Fight.EncounterMerit : Current==Room.Elite ? (Owns(Treasure.MeritSeal)?75:50)+Fight.EncounterMerit : ((Fight.DefendingCamp || Fight.GuardingPass) && !Fight.Boss.Alive) ? 50 : 0;
        public int Merit => balance+Reward;
        int bankedEarnings;
        public int TotalEarned => bankedEarnings+Reward;
        public const int Acts=3;
        public readonly int Seed;
        readonly RunRandom random;
        readonly StringBuilder history=new StringBuilder();
        // Historical order. The route position still determines encounter strength and loot.
        internal enum Chapter { Changping, Yian, Mobei, Xiangfan, Jieting, NorthernExpedition, Tumu, Tongguan, Bitiguan, Wujiang, Yongwang, Yiling }
        internal enum Era { WarringStates, WesternHan, ThreeKingdoms, Tang, SouthernSong, Ming }
        // One chronological catalog. Sample uniformly from valid triples, not from fixed era slots.
        static readonly (Chapter chapter, Era era)[] catalog={
            (Chapter.Changping,Era.WarringStates), (Chapter.Yian,Era.WarringStates),
            (Chapter.Wujiang,Era.WesternHan), (Chapter.Mobei,Era.WesternHan),
            (Chapter.Xiangfan,Era.ThreeKingdoms), (Chapter.Yiling,Era.ThreeKingdoms), (Chapter.Jieting,Era.ThreeKingdoms),
            (Chapter.Tongguan,Era.Tang), (Chapter.Yongwang,Era.Tang), (Chapter.NorthernExpedition,Era.SouthernSong), (Chapter.Tumu,Era.Ming), (Chapter.Bitiguan,Era.Ming)
        };
        static readonly List<Chapter[]> combinations=ValidCombinations();
        static readonly List<Chapter[]> sc74=combinations.FindAll(group=>System.Array.IndexOf(group,Chapter.Yiling)<0);
        static readonly List<Chapter[]> sc72=sc74.FindAll(group=>System.Array.IndexOf(group,Chapter.Yongwang)<0);
        static readonly List<Chapter[]> sc71=sc72.FindAll(group=>System.Array.IndexOf(group,Chapter.Wujiang)<0);
        static readonly List<Chapter[]> sc50=sc71.FindAll(group=>System.Array.IndexOf(group,Chapter.Bitiguan)<0);
        static readonly List<Chapter[]> sc49=sc50.FindAll(group=>System.Array.IndexOf(group,Chapter.Tongguan)<0);
        static readonly List<Chapter[]> sc48=sc49.FindAll(group=>System.Array.IndexOf(group,Chapter.Tumu)<0);
        static readonly List<Chapter[]> sc47=sc48.FindAll(group=>System.Array.IndexOf(group,Chapter.Mobei)<0);
        static List<Chapter[]> ValidCombinations()
        {
            var result=new List<Chapter[]>();
            for(int i=0;i<catalog.Length;i++)
                for(int j=i+1;j<catalog.Length;j++) {
                    if(catalog[i].era==catalog[j].era) continue;
                    for(int k=j+1;k<catalog.Length;k++)
                        if(catalog[k].era!=catalog[i].era && catalog[k].era!=catalog[j].era)
                            result.Add(new[]{catalog[i].chapter,catalog[j].chapter,catalog[k].chapter});
                }
            return result;
        }
        internal IReadOnlyList<Chapter> Chapters => chapters;
        // Pre-SC47 order, including its single random removal.
        readonly List<Chapter> chapters=new List<Chapter> {
            Chapter.Changping, Chapter.Xiangfan, Chapter.Jieting, Chapter.NorthernExpedition
        };
        Chapter CurrentChapter => chapters[Act-1];
        readonly RouteMap[] maps=new RouteMap[Acts];
        readonly int[] path=new int[RouteMap.MaxRow+1];
        public string ReplayCode => $"{RulesVersion}-{Seed}-{history}";
        internal int HistoryLength => history.Length;
        public int Act { get; private set; }=1;
        public RouteMap Map => maps[Act-1];
        public bool Changping => CurrentChapter==Chapter.Changping && Map.HistoricalRow.HasValue;
        public bool Tongguan => CurrentChapter==Chapter.Tongguan;
        public bool? HoldPass { get; private set; }
        public bool Bitiguan => CurrentChapter==Chapter.Bitiguan;
        public BitiOrder Advance { get; private set; }
        public bool Tumu => CurrentChapter==Chapter.Tumu;
        public TumuOrder RescueOrder { get; private set; }
        public bool Yongwang => CurrentChapter==Chapter.Yongwang;
        public bool Wujiang => CurrentChapter==Chapter.Wujiang;
        public WujiangOrder RiverOrder { get; private set; }
        public bool Mobei => CurrentChapter==Chapter.Mobei;
        public MobeiOrder MarchOrder { get; private set; }
        public bool Yian => CurrentChapter==Chapter.Yian;
        public YianOrder Order { get; private set; }
        public const int UniteCost=200;
        internal string CampPenaltyText => HasSc84Balance(RulesVersion) ? "前两轮士气 −1" : "士气 −3";
        public bool Xiangfan => CurrentChapter==Chapter.Xiangfan;
        public bool Jieting => HasStoryChapters(RulesVersion) && CurrentChapter==Chapter.Jieting;
        public bool NorthernExpedition => HasStoryChapters(RulesVersion) && CurrentChapter==Chapter.NorthernExpedition;
        public string ActName => Yiling ? "夷陵之战" : Yongwang ? "永王东征" : Wujiang ? "十面埋伏" : Bitiguan ? "碧蹄馆之战" : Tongguan ? "潼关之战" : Tumu ? "土木堡之变" : Mobei ? "漠北之战" : Yian ? "宜安之战" : Changping ? "长平之战" : Xiangfan ? "襄樊之战" : Jieting ? "街亭" : NorthernExpedition ? "岳飞北伐" : "行军图";
        internal bool ChapterEncounters => HasChapterEncounters(RulesVersion);
        internal bool? GarrisonHeld { get; private set; }
        internal bool ReplacedCommanders { get; private set; }
        internal bool RequestedAid { get; private set; }
        internal bool GrainRaid { get; set; }

        // Track visits on the chosen path, including resolved mysteries. The tutorial
        // counts as a common skirmish. Never consume combat RNG when inspecting a room.
        struct EncounterHistory
        {
            internal int SmallVisits { get; private set; }
            int eliteVisits;
            bool smallSeen, eliteSeen;
            Encounter last, lastSmall, lastElite;
            // Store group + 1 so default history and special encounters exclude nothing.
            int smallGroup, eliteGroup;
            internal int PreviousGroup(bool small) => (small ? smallGroup : eliteGroup)-1;
            internal void RecordGroup(bool small,int group)
            {
                if(small) smallGroup=group+1;
                else eliteGroup=group+1;
            }

            internal void FixedSkirmish()
            {
                SmallVisits++;
                lastSmall=Encounter.None;
            }

            internal Encounter Pick(Chapter chapter,int row,bool small,int roll,bool tutorial,bool firstActPools,bool separate)
            {
                if(separate) {
                    if(small) return Draw(chapter,row,true,roll,tutorial,firstActPools,ref lastSmall);
                    return Draw(chapter,row,false,roll,tutorial,firstActPools,ref lastElite);
                }
                return Draw(chapter,row,small,roll,tutorial,firstActPools,ref last);
            }

            Encounter Draw(Chapter chapter,int row,bool small,int roll,bool tutorial,bool firstActPools,ref Encounter previous)
            {
                bool force=small ? ++SmallVisits>=3 && !smallSeen : ++eliteVisits>=2 && !eliteSeen;
                if(tutorial || (!force && roll>=40)) return previous=Encounter.None;
                var group=chapterArmies[chapter];
                bool late=chapter==Chapter.Xiangfan && row>=8;
                if(chapter==Chapter.Xiangfan && !late)
                    group=(Encounter.Cao,Encounter.Cao,Encounter.Reinforcements);
                // Exclude the vanguard before both the draw and the repeat fallback.
                if(firstActPools && small && chapter==Chapter.Wujiang && SmallVisits<=2) group.second=group.first;
                if(firstActPools && small && chapter==Chapter.Changping && (row<5 || SmallVisits<=2))
                    group.second=group.first;
                var pick=small ? (roll%40<20 ? group.first : group.second) :
                    chapter==Chapter.Yiling && roll%40>=20 ? Encounter.FordAmbush :
                    late ? Encounter.Disguise : group.elite;
                if(pick==previous) {
                    if(small && group.first!=group.second) pick=pick==group.first?group.second:group.first;
                    else if(chapter==Chapter.Yiling && !small) pick=pick==Encounter.Overseer?Encounter.FordAmbush:Encounter.Overseer;
                    else if(!force) return previous=Encounter.None;
                }
                if(small) smallSeen=true;
                else eliteSeen=true;
                return previous=pick;
            }
        }

        static readonly Dictionary<Chapter,(Encounter first,Encounter second,Encounter elite)> chapterArmies=
            new Dictionary<Chapter,(Encounter,Encounter,Encounter)> {
                {Chapter.Changping,(Encounter.ZhaoScout,Encounter.ZhaoCharge,Encounter.Rampart)},
                {Chapter.Yian,(Encounter.Border,Encounter.ZhaoAmbush,Encounter.Yanmen)},
                {Chapter.Wujiang,(Encounter.FerryScout,Encounter.MarshRiders,Encounter.Dongcheng)},
                {Chapter.Mobei,(Encounter.Nomad,Encounter.HorseBow,Encounter.Chieftain)},
                {Chapter.Xiangfan,(Encounter.Cao,Encounter.Navy,Encounter.Reinforcements)},
                {Chapter.Jieting,(Encounter.WeiScout,Encounter.Supplies,Encounter.Tigers)},
                {Chapter.Yiling,(Encounter.WuChase,Encounter.Torch,Encounter.Overseer)},
                {Chapter.Yongwang,(Encounter.RiverPatrol,Encounter.RiverChain,Encounter.FireShip)},
                {Chapter.Tongguan,(Encounter.Decoy,Encounter.Mountain,Encounter.Yan)},
                {Chapter.NorthernExpedition,(Encounter.Jin,Encounter.Archers,Encounter.Armor)},
                {Chapter.Tumu,(Encounter.Oirat,Encounter.Raiders,Encounter.Siege)},
                {Chapter.Bitiguan,(Encounter.Spears,Encounter.Guns,Encounter.Samurai)}
            };
        EncounterHistory encounters;
        bool FirstActPools => Act==1 && HasSkirmishPools(RulesVersion);
        internal int SkirmishesThisAct => encounters.SmallVisits;
        internal SkirmishTier CurrentSkirmishTier => FirstActPools && Current==Room.Skirmish
            ? SkirmishPools.Tier(SkirmishesThisAct,Row) : SkirmishTier.None;
        // The right-hand route of the invitation world. Use recorded state so
        // skipping hints, resuming and replaying give the same sixth encounter.
        internal const int FirstMarchWorld=6818947;
        internal bool FirstMarchWolves => HasEncounterScaling(RulesVersion) && Seed==FirstMarchWorld &&
            Act==1 && Profession==StarterSet.Cavalry && Row==6 && Column(3)==2 && Column(6)==3 &&
            Current==Room.Skirmish;
        internal Encounter PickEncounter(bool small,int roll,bool tutorial)
        {
            if(small && FirstMarchWolves) {
                encounters.FixedSkirmish();
                return Encounter.None;
            }
            return encounters.Pick(CurrentChapter,Row,small,roll,tutorial,FirstActPools,HasEncounterPacing(RulesVersion));
        }
        internal int PreviousGroup(bool small) => HasEncounterPacing(RulesVersion) ? encounters.PreviousGroup(small) : -1;
        internal void RecordGroup(bool small,int group) => encounters.RecordGroup(small,group);

        // All reachable, explicit skirmishes share the next draw. Later rooms depend on
        // what happens en route. Never expose a mystery, even after a chart reveals its type.
        // Changping scouts are a regular skirmish on the map. Their withdrawal
        // timer belongs to the battle and does not change the room type.
        internal bool HasPursuitMarkers => HasChapterTiers(RulesVersion) && (Mobei || Jieting || Wujiang);
        Encounter? nextSmall;
        internal Encounter PursuitAt(int row,int column)
        {
            if(!HasPursuitMarkers || row!=Row+1 || !CanEnter(column) ||
                Map.At(row,column)!=Room.Skirmish || (TutorialRun && Act==1 && row==1))
                return Encounter.None;
            if(!nextSmall.HasValue) {
                var preview=encounters;
                var stream=random.Copy();
                Battle.ShuffleDeck(stream,deck.Count);
                nextSmall=preview.Pick(CurrentChapter,row,true,stream.Next(100),false,FirstActPools,true);
            }
            var enemy=nextSmall.Value;
            return Battle.PursuitRounds(enemy,false)>0 ? enemy : Encounter.None;
        }

        readonly HashSet<int> scoutRooms=new HashSet<int>();
        internal bool ScoutRoom(int row,int column) =>
            Changping && scoutRooms.Contains(row*RouteMap.Columns+column);
        public int ScoutPenaltyBattles { get; private set; }
        internal void ScoutsEscaped(int teams) =>
            ScoutPenaltyBattles=HasScoutPursuit(RulesVersion) ? System.Math.Max(ScoutPenaltyBattles,teams) : 3;
        public bool Council => Jieting && !OnMap && Row==0;
        public XiangfanEvent Decision => Xiangfan && !OnMap ? Map.EventAt(Row,path[Row]) : XiangfanEvent.None;
        public bool HistoricalEvent => !OnMap && !Recalled && (Council || Row==Map.HistoricalRow || Decision!=XiangfanEvent.None);
        internal int DispatchChoice { get; private set; }
        int correctOrders;
        bool defeatedXuHuang;
        bool XuHuangFirst => Xiangfan && correctOrders>=2 && !defeatedXuHuang;
        public bool FightingXuHuang => Current==Room.Boss && XuHuangFirst;
        public bool EarnsMountedArchery => ArcherRevision>=3 && Fight?.LiMu==true &&
            Fight.State==Phase.Held && Fight.Boss.Health==0;
        public bool EarnsFlood => Xiangfan && Current==Room.Boss && Fight?.State==Phase.Held &&
            (defeatedXuHuang || !HasXiangfanEvents(RulesVersion));
        public bool? StratagemAccepted { get; private set; }
        public bool? SupportedMaSu { get; private set; }
        public bool? Summit { get; private set; }
        public bool? Obeyed { get; private set; }
        public bool Recalled { get; private set; }
        public string HistoryTitle => Yiling ? "江边点名" : Yongwang ? "江口军议" : Wujiang ? "乌江劝渡" : Bitiguan ? "王京急报" : Tongguan ? "中使催兵" : Tumu ? "土木惊变" : Mobei ? "骠骑问策" : Yian ? "桓齮分兵" : Decision==XiangfanEvent.Garrison ? "荆州守军" :
            Decision==XiangfanEvent.Commanders ? "临阵换将" :
            Decision==XiangfanEvent.Reinforcements ? "上庸求援" : Council ? "中军议事" : Jieting ? "街亭设防" :
            NorthernExpedition ? "金牌催归" : "范雎献计";
        public bool AwaitingDecision => Yiling ? false : Yongwang ? false : Wujiang ? HistoricalEvent && RiverOrder==WujiangOrder.None : Bitiguan ? HistoricalEvent && Advance==BitiOrder.None : Tongguan ? HistoricalEvent && !HoldPass.HasValue : Tumu ? HistoricalEvent && RescueOrder==TumuOrder.None : Mobei ? HistoricalEvent && MarchOrder==MobeiOrder.None : Yian ? HistoricalEvent && Order==YianOrder.None : Decision!=XiangfanEvent.None ? EventText==null : HistoricalEvent && !(Council ? SupportedMaSu :
            Jieting ? Summit : NorthernExpedition ? Obeyed : StratagemAccepted).HasValue;
        public string BossName => Yiling ? "陆逊" : Yongwang ? "永王李璘" : Wujiang ? "灌婴" : Bitiguan ? "小早川隆景" : Tongguan ? "崔乾祐" : Tumu ? "也先" : Mobei ? "左贤王" : Yian ? "李牧" : Changping ? (StratagemAccepted==true?"赵括":"廉颇") :
            XuHuangFirst ? "徐晃" : Xiangfan ? "吕蒙" : Jieting ? "张郃" : NorthernExpedition ? "金兀术" :
            Act==1?"偏将":Act==2?"副将":"张郃";
        public int StratagemCost => System.Math.Min(balance,200);
        public int TreasureCost => System.Math.Min(equipment.Count,3);
        public int Row { get; private set; }
        public int Step => Row==Map.BossRow ? RouteMap.Steps : System.Math.Min(Row,RouteMap.Steps-1);
        public int Column(int row) => row<=Row ? path[row] : -1;
        // The map keeps its question mark. Only the active room resolves into a fight.
        public Room Current { get; private set; }=Room.Start;
        public Battle Fight { get; private set; }
        public string EventText { get; private set; }
        int marchHealth;
        int Scale => Battle.ExpandedStats(RulesVersion) ? Battle.Unit : 1;
        public int HealthLimit => Battle.PlayerLimit(RulesVersion)-limitLost;
        public int Health => Fight?.Health ?? marchHealth;
        public bool AwaitingCamp => HasCampChoices(RulesVersion) && !OnMap && Current==Room.Training && Visit==null && EventText==null;
        public int RestAmount => System.Math.Min(HealthLimit/5,HealthLimit-Health);
        public int AttackBonus { get; private set; }
        public int GuardBonus { get; private set; }
        bool BossCleared => Current==Room.Boss && !FightingXuHuang && Fight?.State==Phase.Held;
        public bool Complete => FinalStarted || Recalled || (Act==Acts && BossCleared);
        public bool FinalStarted { get; private set; }
        public bool FinalReady => !PendingTreasure.HasValue && HasFinalBoss(RulesVersion) && Complete && !FinalStarted && CardRewards.Count==0;

        // A separate encounter, not another chapter. Bank the last reward before replacing Fight.
        public bool EnterFinal()
        {
            if(!FinalReady) return false;
            ArchiveChapter();
            bankedEarnings+=Reward;
            balance=Merit;
            history.Append(new RunAction('Z',0,-1));
            FinalStarted=true;
            Current=Room.Start;
            EventText=null;
            Fight=null;
            marchHealth=HealthLimit;
            StartFight();
            return true;
        }
        // A finished boss counts on the reward screen and stays counted after Act advances.
        public int ClearedActs => Complete ? Acts : Act-1+(BossCleared?1:0);
        public bool OnMap { get; private set; }=true;
        public bool CanEnter(int column) => OnMap && Map.Linked(Row,path[Row],column);

        public readonly int ShopUnlocks;
        internal readonly StarterSet Starters;
        internal bool CavalryArts => Starters==StarterSet.Cavalry && HasProfessions(RulesVersion);
        internal StarterSet Profession => Archer ? StarterSet.Archer : Shield ? StarterSet.Shield :
            Infantry ? StarterSet.Infantry : StarterSet.Cavalry;
        public bool Infantry => Starters==StarterSet.Infantry || Starters==StarterSet.InfantryBamboo || (Starters>=StarterSet.InfantryOriginal && Starters<=StarterSet.InfantryWave);
        // Replay revisions are interleaved with other professions in StarterSet.
        static readonly StarterSet[] ArcherSets={StarterSet.ArcherOriginal,StarterSet.ArcherRain,
            StarterSet.ArcherMounted,StarterSet.ArcherSnipe,StarterSet.ArcherTactics,StarterSet.ArcherArts,StarterSet.ArcherFire,StarterSet.ArcherManeuvers,StarterSet.ArcherFlow,StarterSet.Archer};
        static readonly StarterSet[] ShieldSets={StarterSet.ShieldOriginal,StarterSet.ShieldTactics,
            StarterSet.ShieldImmovable,StarterSet.ShieldPassive,StarterSet.ShieldArts,StarterSet.ShieldCounters,StarterSet.ShieldManeuvers,StarterSet.Shield};
        internal static bool TryProfessionSet(char profession,char revision,out StarterSet starters)
        {
            var sets=profession=='G' ? ArcherSets : ShieldSets;
            int index=profession=='G' && revision=='A' ? 9 : revision>='1' && revision<='9' ? revision-'1' : -1;
            bool valid=index>=0 && index<sets.Length;
            starters=valid ? sets[index] : StarterSet.Cavalry;
            return valid;
        }
        internal static bool IsShield(StarterSet starters) => System.Array.IndexOf(ShieldSets,starters)>=0;
        readonly int ShieldRevision;
        public bool Shield => ShieldRevision>0;
        internal bool LegacyShieldAttack => Shield && ShieldRevision<4;
        internal bool HasShieldArts => ShieldRevision>=5;
        readonly int ArcherRevision;
        public bool Archer => ArcherRevision>0;
        internal bool BowPowerEnabled => ArcherRevision>=10;
        internal static bool IsArcher(StarterSet starters) => System.Array.IndexOf(ArcherSets,starters)>=0;
        public int TumuRewards { get; private set; }
        public TumuHonor Honors { get; private set; }
        public int ParasolLevel => TumuLoot.Level(TumuLoot.Merge(ShopUnlocks,TumuRewards));

        public Campaign(int seed,string version=Version,int shopUnlocks=0,bool infantry=false)
            : this(seed,version,shopUnlocks,infantry ? LatestInfantry(version) : StarterSet.Cavalry) {}

        internal readonly bool TutorialRun;
        // All three entrances in the first row are battles. The council does not advance Row.
        internal bool TutorialOpening => TutorialRun && Act==1 && Row==1;

        // Fixed at departure. A victory in this run only unlocks future campaigns.
        internal readonly bool MemorialUnlocked;
        internal bool NorthernVictory { get; private set; }

        internal Campaign(int seed,string version,int shopUnlocks,StarterSet starters,bool tutorialRun=false,bool memorialUnlocked=false,int tianUnlocks=0,int startingWins=0)
        {
            if(!Supports(version)) throw new System.ArgumentException(nameof(version));
            if(tutorialRun && (!HasRandomOpening(version) || starters!=StarterSet.Cavalry))
                throw new System.ArgumentException(nameof(tutorialRun));
            TutorialRun=tutorialRun;
            if(!TumuLoot.Valid(shopUnlocks) || (!HasShopUnlocks(version) && shopUnlocks!=0))
                throw new System.ArgumentException(nameof(shopUnlocks));
            ShopUnlocks=shopUnlocks;
            if(shopUnlocks!=0) history.Append("U").Append(shopUnlocks.ToString("D2"));
            if(memorialUnlocked && !HasMemorial(version)) throw new System.ArgumentException(nameof(memorialUnlocked));
            MemorialUnlocked=memorialUnlocked;
            if(MemorialUnlocked) {
                history.Append("N1X");
                if(!HasPriorityConsequences(version)) consequences.Add(RoadKind.Memorial);
            }
            if((tianUnlocks&~TianMaskFor(version))!=0)
                throw new System.ArgumentException(nameof(tianUnlocks));
            TianUnlocks=tianUnlocks;
            if(tianUnlocks!=0) {
                if(HasChapterCards(version)) history.Append('W').Append(tianUnlocks.ToString("D5"));
                else history.Append(new RunAction('W',tianUnlocks/10,tianUnlocks%10));
            }
            if(startingWins<0 || startingWins>CardGroup.Limit || (startingWins!=0 && !HasCardProgress(version)))
                throw new System.ArgumentException(nameof(startingWins));
            StartingWins=startingWins;
            if(startingWins!=0) history.Append('K').Append(startingWins.ToString("D2"));
            RulesVersion=version;
            marchHealth=HealthLimit;
            if(starters==StarterSet.Archer && !HasEncounterOrders(version)) starters=StarterSet.ArcherFlow;
            Starters=starters;
            ShieldRevision=1+System.Array.IndexOf(ShieldSets,starters);
            ArcherRevision=1+System.Array.IndexOf(ArcherSets,starters);
            if(starters!=StarterSet.Cavalry && !(starters==StarterSet.LegacyCavalry && HasProfessions(version)) && !(Infantry && HasInfantry(version) && starters<=LatestInfantry(version)) && !((Shield || Archer) && HasProfessions(version)))
                throw new System.ArgumentException(nameof(starters));
            if(HasCardProgress(version) && starters!=Profession) throw new System.ArgumentException(nameof(starters));
            if(CavalryArts) history.Append(TutorialRun ? "Q2X" : "Q1X");
            if(Shield) history.Append('D').Append(ShieldRevision).Append('X');
            if(Archer) history.Append('G').Append(ArcherRevision==10 ? 'A' : (char)('0'+ArcherRevision)).Append('X');
            if(Infantry) history.Append('I').Append(starters==StarterSet.Infantry ? 'B' : starters==StarterSet.InfantryBamboo ? 'A' : (char)('0'+(int)starters)).Append('X');
            deck=Battle.StarterDeck(version,starters);
            Seed=seed;
            random=new RunRandom(seed);
            // Uniformly remove chapters without disturbing the order of those retained.
            if(HasShopUnlocks(version) || version=="SC48" || version=="SC47") {
                var pool=version=="SC47"?sc47:version=="SC48"?sc48:version=="SC49"?sc49:version=="SC50"?sc50:HasYiling(version)?combinations:HasYongwang(version)?sc74:version=="SC72"?sc72:sc71;
                chapters.Clear();
                chapters.AddRange(pool[random.Next(pool.Count)]);
            } else if(HasRandomChapters(version)) {
                while(chapters.Count>Acts) chapters.RemoveAt(random.Next(chapters.Count));
            } else chapters.Remove(Chapter.Xiangfan);
            // Battle length and route decisions cannot change later maps.
            for(int i=0;i<Acts;i++) maps[i]=chapters[i]==Chapter.Yiling
                ? RouteMap.YilingMap(random,version,i+1)
                : new RouteMap(random,version,i+1,chapters[i]==Chapter.Xiangfan);
            if(Jieting) OnMap=false;
            // Reserve map coordinates once, independently of the route actually taken.
            if(ChapterEncounters || !Changping || !HasZhao(version)) return;
            var candidates=new List<int>();
            // Reserve all entrances for the wolf in the first tutorial battle.
            for(int row=TutorialRun && HasTutorialWolf(version) ? 2 : 1;row<RouteMap.Steps;row++)
                for(int col=0;col<Map.Width(row);col++)
                    if(Map.At(row,col)==Room.Skirmish) candidates.Add(row*RouteMap.Columns+col);
            while(scoutRooms.Count<2 && candidates.Count>0) {
                int index=random.Next(candidates.Count);
                scoutRooms.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
        }

        void OpenShop()
        {
            ShopRefreshed=false;
            soldCards.Clear();
            RollStock();
        }

        public bool RefreshShop()
        {
            if(!CanRefreshShop) return false;
            balance-=ShopRefreshPrice;
            ShopRefreshed=true;
            RollStock();
            history.Append(new RunAction('F',0,-1));
            return true;
        }

        void RollStock()
        {
            var stock=new List<Offer>();
            if(!RandomShop) {
                // Fixed stock and purchase indices from SC4–SC23.
                int count=HasNewTreasures(RulesVersion)?9:6;
                for(int i=0;i<count;i++) stock.Add(Catalog[i]);
            } else {
                var treasures=new List<Offer>();
                var kits=new List<Offer>();
                foreach(var offer in Catalog) {
                    if(offer.Consumable.HasValue) {
                        if(KitUnlocked(offer.Consumable.Value)) kits.Add(offer);
                    }
                    else if(AvailableTreasure(offer.Equipment.Value)) treasures.Add(offer);
                }
                foreach(var item in TumuLoot.Items)
                    if(TumuLoot.Grants(ShopUnlocks,item) && !Owns(item)) treasures.Add(new Offer(item,TumuLoot.Price));
                if(Relics && Changping && !ShopRefreshed) {
                    int book=treasures.FindIndex(x=>x.Equipment==Treasure.Sunzi);
                    if(book>=0) {
                        stock.Add(treasures[book]);
                        treasures.RemoveAt(book);
                    }
                }
                AddOffers(stock,treasures,3-stock.Count);
                AddOffers(stock,kits);
                foreach(var card in RollCards(shop:true)) stock.Add(new Offer(card,ShopCardPrice(card)));
            }
            if(Owns(Treasure.MeritSeal)) for(int i=0;i<stock.Count;i++) {
                var entry=stock[i];
                int price=(13*entry.Price+9)/10;
                stock[i]=entry.Equipment.HasValue ? new Offer(entry.Equipment.Value,price) :
                    entry.Consumable.HasValue ? new Offer(entry.Consumable.Value,price) : new Offer(entry.Tactic.Value,price);
            }
            Stock=stock.AsReadOnly();
        }

        void AddOffers(List<Offer> stock,List<Offer> pool,int count=3)
        {
            // Keep the previous batch only as a fallback for small treasure or kit pools.
            var previous=new List<Offer>();
            if(ShopRefreshed)
                foreach(var offer in Stock) {
                    int old=pool.FindIndex(x=>x.Equipment==offer.Equipment && x.Consumable==offer.Consumable);
                    if(old>=0) { previous.Add(pool[old]); pool.RemoveAt(old); }
                }
            for(int i=0;i<count;i++) {
                if(pool.Count==0) {
                    if(previous.Count==0) break;
                    pool=previous;
                }
                int index=random.Next(pool.Count);
                stock.Add(pool[index]);
                pool.RemoveAt(index);
            }
        }

        public bool ShowOffer(int index)
        {
            if(index<0 || index>=Stock.Count) return false;
            var item=Stock[index].Equipment;
            return !item.HasValue || !HasBattleDrops(RulesVersion) || !Owns(item.Value);
        }

        public string PurchaseBlocked(int index)
        {
            if(!Shopping || index<0 || index>=Stock.Count) return "无法兑换";
            Offer offer=Stock[index];
            if(offer.Tactic.HasValue && soldCards.Contains(offer.Tactic.Value)) return "已兑换";
            if(offer.Equipment.HasValue && Owns(offer.Equipment.Value)) return "已装备";
            if(offer.Equipment.HasValue && TreasureFull) return "宝物已满";
            if(offer.Consumable.HasValue && supplies.Count>=SupplyCapacity) return "已装满";
            return balance<offer.Price ? "军功不足" : null;
        }

        public bool Buy(int index)
        {
            if(PurchaseBlocked(index)!=null) return false;
            Offer offer=Stock[index];
            balance-=offer.Price;
            if(offer.Equipment.HasValue) GrantTreasure(offer.Equipment.Value);
            else if(offer.Consumable.HasValue) CarryKit(offer.Consumable.Value);
            else {
                TakeCard(offer.Tactic.Value);
                soldCards.Add(offer.Tactic.Value);
            }
            history.Append(new RunAction('B',index,-1));
            return true;
        }

        // Slots follow the carried kits, then the equipped treasures. Story-only
        // treasures have no exchange price and stay in the inventory.
        public int InventoryCount => supplies.Count+equipment.Count;
        public Offer CarriedOffer(int slot)
        {
            if(slot<0 || slot>=InventoryCount) return default;
            if(slot<supplies.Count) {
                var kit=supplies[slot];
                foreach(var entry in Catalog) if(entry.Consumable==kit) return entry;
                return new Offer(kit,0);
            }
            var item=equipment[slot-supplies.Count];
            if(Permanent(item)) return new Offer(item,0);
            foreach(var entry in Catalog) if(entry.Equipment==item) return entry;
            return new Offer(item,TumuLoot.IsReward(item)?TumuLoot.Price:0);
        }

        public bool TurnIn(int slot)
        {
            if(!Shopping || slot<0 || slot>99) return false;
            int value=CarriedOffer(slot).TurnInValue;
            if(value<=0) return false;
            if(slot<supplies.Count) supplies.RemoveAt(slot);
            else equipment.RemoveAt(slot-supplies.Count);
            balance+=value;
            history.Append(new RunAction('Y',slot/10,slot%10));
            return true;
        }

        internal bool CarryKit(Kit kit)
        {
            if(supplies.Count>=SupplyCapacity) return false;
            supplies.Add(kit);
            return true;
        }

        // Carried kits precede any temporary kits in legacy battles.
        internal void ConsumeSupply(int index)
        {
            if(index<supplies.Count) supplies.RemoveAt(index);
        }

        // SC55. The visit freezes its choices until a valid command advances it.
        // Menu presentation and replay validation share this exact list.
        internal enum RoadKind { Doctor, Tomb, Smith, General, Swordsman, Fire, Station, Sage, Ruins, Merchant, Zhao, Letter, Lost, Riders, Ferry, Bridge, Memorial, YilingSupply, YilingBoats,
            Jiangdong, EmptySeat, PoetDream, RiverLights, Baidi, Rearguard, Well, Raven, Oath, Designate }
        static readonly int[] roadWeights={15,10,10,10,10,10,10,5,10,10};
        static readonly int[] roadLimits={2,1,2,1,2,1,2,1,1,2,1};
        readonly int[] roadVisits=new int[System.Enum.GetValues(typeof(RoadKind)).Length];
        bool zhaoSurvivors;
        int limitLost;
        internal int PermanentMorale, PermanentFormation, OpeningDraw, ProvisionBattles, NextArmor, NextMorale;
        internal RoadVisit Visit { get; private set; }
        internal bool AwaitingVisit => Visit!=null && EventText==null;
        internal Tactic CardDetails(Card card)
        {
            if(limitLost!=0) {
                if(card==Card.BackToWater) return Battle.BackToWaterInfo(Scale,HealthLimit);
                if(card==Card.DesperateCounter) return Battle.DesperateCounterInfo(Scale,HealthLimit,HasCardBalance98(RulesVersion));
                if(card==Card.StandFirm) return Battle.StandFirmInfo(Scale,HealthLimit);
            }
            return Battle.CardInfo(card,RulesVersion);
        }

        bool CanDrop(Treasure item) => item!=Treasure.MilitiaRoll && item!=Treasure.HeavyArmor && AvailableTreasure(item);

        List<Treasure> CommonTreasures()
        {
            var items=new List<Treasure>();
            foreach(var offer in Catalog)
                if(offer.Equipment.HasValue && CanDrop(offer.Equipment.Value))
                    items.Add(offer.Equipment.Value);
            return items;
        }

        static bool CommonItem(Treasure item)
        {
            foreach(var offer in CurrentCatalog) if(offer.Equipment==item) return true;
            return false;
        }

        // SC59. Remember outcomes on leaving a chapter, even when the reward
        // was declined or a unique card was subsequently removed.
        readonly List<RoadKind> consequences=new List<RoadKind>();
        // A missed roll belongs to that outcome, even if its options temporarily disappear.
        readonly HashSet<RoadKind> missedConsequences=new HashSet<RoadKind>();
        internal Treasure? LostItem { get; private set; }
        internal Card? LostCard { get; private set; }
        bool RecoverableItem => LostItem.HasValue && !Owns(LostItem.Value);
        internal int RiderBattles, VillageBattles;
        internal bool CarryLetter, FerryArmor, BreakBridge;
        internal bool ProclaimedVictory;
        internal Card? FamilyLetter;
        bool lostInnate, lostRetained;
        internal int JiangdongBattles, FerryHeals, BaidiBattles;
        internal bool DreamPenalty, BoatPenalty;
        bool defeatedLuXun;
        internal bool FamilyWine;
        internal int InitialDraw => OpeningDraw+(RiderBattles>0?1:0)-(CarryLetter?1:0)-(BoatPenalty?1:0);
        internal string MarchEffects {
            get {
                var effects=new List<string>();
                if(WellWater) effects.Add("井水 · 下战首轮粮草 +1");
                if(ravenGuard) effects.Add("留守中军 · 下战固定防御 +40，黑骑停袭");
                foreach(var order in orders) {
                    if(!ActiveOrder(order.slot)) {
                        if(order.yinfu) effects.Add("太公阴符 · 起手位已满，下战固定防御 +10");
                        continue;
                    }
                    effects.Add($"{Battle.Cards[(int)deck[order.slot]].Name}【天生-临时】余{order.battles}战");
                }
                if(GrainRaid) effects.Add("魏军报信 · 下战起手粮草 −1");
                if(CarryLetter) effects.Add("家书在途 · 起手 −1，胜后军功 +60");
                if(VillageBattles>0) effects.Add($"守卒 · 士气 +1 余{VillageBattles}战");
                if(RiderBattles>0) effects.Add($"归骑 · 起手 +1 余{RiderBattles}战");
                if(FerryArmor) effects.Add("渡甲 · 前两回合防御各 +30");
                if(BreakBridge) effects.Add("断桥 · 首轮敌军力竭，粮草 −1");
                if(ProclaimedVictory) effects.Add("北伐捷报 · 守关战士气 +3");
                if(FamilyLetter.HasValue && deck.Contains(FamilyLetter.Value))
                    effects.Add("家书 · 起手必有「"+Battle.Cards[(int)FamilyLetter.Value].Name+"」");
                if(InnateCount>0) {
                    var names=new List<string>();
                    foreach(int i in innateSlots) names.Add(Battle.Cards[(int)deck[i]].Name);
                    effects.Add($"天生 {InnateCount}/{InnateLimit} · "+string.Join("、",names));
                }
                if(JiangdongBattles>0) effects.Add($"江东精兵 · 开场全敌伤害 30 余{JiangdongBattles}战");
                if(DreamPenalty) effects.Add("夜谈 · 下战首轮粮草 −1");
                if(BoatPenalty) effects.Add("寻亲 · 下战起手 −1");
                if(FerryHeals>0) effects.Add($"渡口 · 战后恢复 5 余{FerryHeals}战");
                if(BaidiBattles>0) effects.Add($"白帝粮草 · 前两回合 +1 余{BaidiBattles}战");
                if(FamilyWine) effects.Add("家酿【消失】· 可抵一次致命伤");
                return string.Join("　",effects);
            }
        }

        void RememberOutcome()
        {
            if(Relics && Yian && Fight.HuanSurvived && Owns(Treasure.RavenWhistle)) consequences.Add(RoadKind.Raven);
            if(Changping && zhaoSurvivors && HasPriorityConsequences(RulesVersion))
                consequences.Add(RoadKind.Zhao);
            else if(Changping && StratagemAccepted==true && !Fight.Boss.Alive)
                consequences.Add(RoadKind.Letter);
            else if(Jieting && Fight.HeldSummit && (LostItem.HasValue || LostCard.HasValue))
                consequences.Add(RoadKind.Lost);
            else if(Mobei && Fight.State==Phase.Escaped && Fight.Boss.Escaped)
                consequences.Add(RoadKind.Riders);
            else if(Xiangfan && defeatedXuHuang && EarnsFlood && !Fight.Boss.Alive)
                consequences.Add(RoadKind.Ferry);
            else if(Tongguan && Fight.Sortie && Fight.Withdrew)
                consequences.Add(RoadKind.Bridge);
            if(!HasAftermath(RulesVersion)) return;
            if(Fight.Wujiang) consequences.Add(Fight.XiangFell ? RoadKind.EmptySeat : RoadKind.Jiangdong);
            else if(Fight.Yongwang && Fight.Boats>0)
                consequences.Add(Fight.Boats==Battle.FerryCount ? RoadKind.PoetDream : RoadKind.RiverLights);
            else if(Fight.Yiling) {
                if(RescueCount==6) {
                    defeatedLuXun=!Fight.Withdrew && !Fight.Boss.Alive;
                    consequences.Add(RoadKind.Baidi);
                } else if(!Saved(YilingTeam.Fu)) consequences.Add(RoadKind.Rearguard);
            }
        }

        // A chart covers only connected ordinary mysteries on the next row.
        // The column results expire together on entering any room on that row.
        readonly Room?[] chart=new Room?[RouteMap.Columns];
        internal string ChartHint => System.Array.Exists(chart,room=>room.HasValue) ? "舆图已查明前方问号" : null;
        internal Room? Revealed(int row,int column) => row==Row+1 ? chart[column] : null;
        int ChartRooms(bool reveal)
        {
            int next=Row+1, count=0;
            if(next>Map.BossRow || next==Map.HistoricalRow) return 0;
            for(int col=0;col<Map.Width(next);col++) {
                if(!Map.Linked(Row,path[Row],col) || Map.At(next,col)!=Room.Mystery ||
                    Map.EventAt(next,col)!=XiangfanEvent.None || Map.FlagAt(next,col)!=YilingTeam.None) continue;
                count++;
                if(reveal) chart[col]=RollMystery(next,col);
            }
            return count;
        }

        bool Eligible(RoadKind kind)
        {
            if(roadVisits[(int)kind]!=0) return false;
            if(kind==RoadKind.EmptySeat) return HealthLimit>40 || balance>=30 || deck.Count>=2;
            if(kind==RoadKind.RiverLights) return balance>=60 || Health>10 || deck.Count>0 || Health<HealthLimit;
            if(kind==RoadKind.Lost) return RecoverableItem || LostCard.HasValue;
            if(kind==RoadKind.Riders) return Health>10 || ChartRooms(false)>0;
            return true;
        }

        bool TryOpenConsequence()
        {
            if(HasPriorityConsequences(RulesVersion)) {
                // Roll only the oldest eligible outcome per non-combat mystery.
                foreach(var kind in consequences) {
                    if(!Eligible(kind)) continue;
                    if(missedConsequences.Contains(kind) || random.Next(100)<80) {
                        OpenVisit(kind);
                        return true;
                    }
                    missedConsequences.Add(kind);
                    break;
                }
                if(MemorialUnlocked && Eligible(RoadKind.Memorial) && random.Next(100)<25) {
                    OpenVisit(RoadKind.Memorial);
                    return true;
                }
                return false;
            }
            // SC86 and earlier replay Zhao separately, with Memorial in the shared pool.
            if(zhaoSurvivors && roadVisits[(int)RoadKind.Zhao]==0 && random.Next(100)<40) {
                OpenVisit(RoadKind.Zhao);
                return true;
            }
            if(consequences.Count>0) {
                var pool=consequences.FindAll(Eligible);
                if(pool.Count>0 && random.Next(100)<25) {
                    OpenVisit(pool[random.Next(pool.Count)]);
                    return true;
                }
            }
            return false;
        }

        void RollVisit()
        {
            if(TryOpenConsequence()) return;
            int total=0;
            var weights=(int[])roadWeights.Clone();
            for(int i=0;i<weights.Length;i++) {
                if(roadVisits[i]>=roadLimits[i]) { weights[i]=0; continue; }
                switch((RoadKind)i) {
                    case RoadKind.Doctor: if(Health>=HealthLimit) weights[i]=0; break;
                    case RoadKind.Tomb: if(CommonTreasures().Count==0) weights[i]=0; break;
                    case RoadKind.Smith: if(!equipment.Exists(CommonItem)) weights[i]=0; break;
                    case RoadKind.Swordsman:
                        if(deck.Count==0 || (deck.Count<3 && balance<(deck.Count==1?60:40))) weights[i]=0;
                        break;
                    case RoadKind.Merchant:
                        if(balance<20 || (supplies.Count+2>SupplyCapacity && balance<30)) weights[i]=0;
                        break;
                }
                total+=weights[i];
            }
            int well=Relics && ItemUnlocked(Treasure.JadeSeal) && Health>25 && roadVisits[(int)RoadKind.Well]==0 && !Owns(Treasure.JadeSeal) ? 5 : 0;
            if(total+well==0) { EventText="松林里只见一盏孤灯。\n大军沿石阶穿过山道，一路无事。"; return; }
            int roll=random.Next(total+well);
            if(roll>=total) { OpenVisit(RoadKind.Well); return; }
            for(int i=0;i<weights.Length;i++) if((roll-=weights[i])<0) { OpenVisit((RoadKind)i); return; }
        }

        void OpenVisit(RoadKind kind)
        {
            roadVisits[(int)kind]++;
            Visit=new RoadVisit(this,kind);
        }

        internal bool ChooseVisit(int index,int replace=-1)
        {
            if(!AwaitingVisit || index<0 || index>=Visit.Options.Count) return false;
            var option=Visit.Options[index];
            if(option.Lock!=null) return false;
            var gift=VisitGift(index);
            if(replace>=0) {
                if(!TreasureFull || !gift.HasValue || !CanRemoveTreasure(replace) || index>9) return false;
                history.Append(new RunAction('X',replace,index));
                giftSlot=replace;
            } else {
                if(replace!=-1 || (TreasureFull && gift.HasValue)) return false;
                history.Append(new RunAction('J',index/10,index%10));
            }
            if(!Visit.Picking && Visit.Confirmation==null) Visit.Decision=option.Label;
            int before=deck.Count;
            option.Apply();
            if(EventText!=null && !PendingTreasure.HasValue) ArchiveVisit(Visit.Kind,Visit.Decision??option.Label,EventText);
            if(EventText!=null && deck.Count<before) AfterRemoval();
            return true;
        }

        internal sealed partial class RoadVisit
        {
            internal sealed class Option
            {
                internal readonly string Label, Detail, Lock;
                internal readonly bool Innate, Retained;
                internal readonly System.Action Apply;
                internal readonly Card? Card;
                internal readonly Treasure? Item;
                internal Option(string label,string detail,System.Action apply,string reason,Card? card,Treasure? item,bool innate,bool retained)
                { Label=label; Detail=detail; Apply=apply; Lock=reason; Card=card; Item=item; Innate=innate; Retained=retained; }
            }

            readonly Campaign run;
            readonly List<Treasure> loot;
            readonly List<Card> rare, fine;
            readonly List<Option> options=new List<Option>();
            internal IReadOnlyList<Option> Options => options;
            List<int> removalOrder;
            // Options and J actions use original deck slots. Back stays after the last card.
            internal int TargetIndex(int position) =>
                removalOrder!=null && position<removalOrder.Count ? removalOrder[position] : position;
            internal readonly RoadKind Kind;
            internal string Decision;
            internal string Title { get; private set; }
            internal string Origin { get; private set; }
            internal string Confirmation { get; private set; }
            internal string Story { get; private set; }
            internal bool Picking { get; private set; }
            internal Treasure? Find { get; private set; }

            internal RoadVisit(Campaign campaign,YilingTeam flag)
            {
                run=campaign;
                if(run.PairedRescues) {
                    Kind=flag==YilingTeam.Convoy ? RoadKind.YilingSupply : RoadKind.YilingBoats;
                    Origin="夷陵军情";
                    if(flag==YilingTeam.Convoy) {
                        Page("粮车救急","粮队用空车接回了伤兵。车上还剩一袋米。\n民夫：“{玩家}，留给弟兄们，还是交给军需官？”");
                        Add("分给全军",$"立即恢复 {Gain(15)} 点生命",()=>{
                            Heal(15);
                            End(LifeLine);
                        },Gain(15)==0?"生命已满":null);
                        Add("上交余粮","立即获得 30 军功",()=>{ Earn(30); End("军功 +30"); });
                    } else {
                        Page("江上抢书","舟师接回冯习时，岸边的营帐已经起火。\n舟师：“{玩家}，军报在我手里，兵书还在帐中！”");
                        var books=run.RegularCards().FindAll(c=>Battle.RankOf(c)==CardRank.Di);
                        Add("冲入火场","失去 10 点生命，从三张紫框牌中选一张",()=>{
                            run.marchHealth-=10;
                            PickCards(books,LifeLine+"\n选一张牌加入牌库");
                        },Life(10) ?? (books.Count<3?"候选卡牌不足三张":null));
                        Add("先送军报","立即获得 30 军功",()=>{ Earn(30); End("军功 +30"); });
                    }
                    return;
                }
                if(flag==YilingTeam.Convoy) {
                    Kind=RoadKind.YilingSupply;
                    Page("粮队 · 车与粮","民夫：“{玩家}，粮车过不了这道坎。\n人都到了，车和粮怎么用？”");
                    Add("拆车架盾","第 2 轮得车阵，0 费，本回合防御 +20。可保留。",()=>Supply(false));
                    Add("分发军粮","第 2 轮得军粮，0 费，粮草 +1，抽1张牌。可保留。",()=>Supply(true));
                } else {
                    Kind=RoadKind.YilingBoats;
                    Page("舟师 · 江上残灯","舟师：“{玩家}，弟兄们都上岸了。\n剩下几条船，接驾还是运械？”");
                    Add("留舟接驾","对战陆逊时，第 4 轮起手先抽乘舟撤离。",()=>Boats(true));
                    Add("运送军械","陆逊战第 3 轮开始时额外抽2张牌。",()=>Boats(false));
                }
            }
            void Supply(bool grain)
            {
                run.GrainChosen=grain;
                run.RescueTeam(YilingTeam.Convoy);
                End("粮队归队。陆逊战第 2 轮获得「"+(grain?"军粮":"车阵")+"」，占一格手牌。");
            }
            void Boats(bool afloat)
            {
                run.WaterChosen=afloat;
                run.RescueTeam(YilingTeam.Boats);
                End("舟师归队。"+(afloat?"对战陆逊时，第 4 轮起手先抽乘舟撤离。":"第 3 轮额外抽2张牌。"));
            }

            internal RoadVisit(Campaign campaign,RoadKind kind)
            {
                run=campaign;
                Kind=kind;
                loot=run.CommonTreasures();
                var cards=run.RegularCards();
                rare=cards.FindAll(c=>Battle.RankOf(c)==CardRank.Di);
                fine=cards.FindAll(c=>Battle.RankOf(c)==CardRank.Xuan);
                Menu();
            }

            void Add(string label,string detail,System.Action apply,string reason=null,Card? card=null,Treasure? item=null,bool innate=false,bool retained=false)
            {
                if(run.TreasureFull && !run.HasRemovable && reason==null &&
                    (item.HasValue && !Picking || Kind==RoadKind.Oath && options.Count==0))
                    reason="没有可替换的宝物";
                options.Add(new Option(label,detail,apply,reason,card,item,innate,retained));
            }

            void Page(string title,string story)
            {
                Title=title;
                removalOrder=null;
                Confirmation=null;
                Story=story;
                Picking=false;
                options.Clear();
            }

            void End(string result)
            {
                if(run.PairedRescues && (Kind==RoadKind.YilingSupply || Kind==RoadKind.YilingBoats)) {
                    run.RescueGroup(run.CurrentRescue);
                    result=run.RescueLabel(run.CurrentRescue)+"归队。\n"+result;
                }
                run.EventText=result;
                options.Clear();
            }
            void Leave(string label="离开") => Add(label,"保留现有物资，继续行军",()=>End("大军继续赶路。"));
            string Price(int n) => run.balance<n ? "军功不足" : null;
            string Life(int n) => run.Health<=n ? "生命不足，须至少保留 1 点" : null;
            string MissingLoot => run.TreasureFull && !run.HasRemovable?"没有可替换的宝物":loot.Count==0 ? "没有其他可获得的宝物" : null;
            int Gain(int n) => System.Math.Min(n,run.HealthLimit-run.Health);
            void Heal(int n) { run.marchHealth+=Gain(n); }
            string LifeLine => $"我方生命  {run.Health} / {run.HealthLimit}";
            void Earn(int n) { run.balance+=n; run.bankedEarnings+=n; }
            T Take<T>(List<T> pool)
            {
                int i=run.random.Next(pool.Count);
                T value=pool[i];
                pool.RemoveAt(i);
                return value;
            }
            static string Name(Card card) => Battle.Cards[(int)card].Name;
            static string Name(Treasure item) => Battle.TreasureTitles[(int)item];
            string Receive(Card card)
            {
                bool extra=run.GrantsUnyielding(card);
                run.TakeCard(card);
                return "获得「"+Name(card)+"」"+(extra?"和「不屈」":"");
            }
            string Receive(Treasure item) { run.GrantTreasure(item); return "获得「"+Name(item)+"」"; }

            void Menu()
            {
                switch(Kind) {
                    case RoadKind.Well: Well(); break;
                    case RoadKind.Raven: Raven(); break;
                    case RoadKind.Oath: Oath(); break;
                    case RoadKind.Designate: ChooseStarter(false); break;
                    case RoadKind.Doctor:
                        Page("江湖郎中","老郎中放下药篓。\n「{玩家}，药性越烈，伤好得越快，也越伤元气。」");
                        Treatment("温补调养",0);
                        Treatment("猛药疗伤",1);
                        Treatment("以毒攻毒",2);
                        Leave("婉言谢绝");
                        break;
                    case RoadKind.Tomb: Explore(5); break;
                    case RoadKind.Smith:
                        Page("铸剑师","铁匠拨旺炉火。「{玩家}，旧物熔了，还能打件新的。\n您可有舍得割爱的宝物？」");
                        Add("回炉重铸","交出一件宝物，换另一件随机宝物",()=>SelectItem(0),MissingLoot);
                        Add("精挑细选","交出一件宝物和 50 军功，从三件中选一件",()=>SelectItem(1),
                            Price(50) ?? (loot.Count<3?"新宝物不足三件":null));
                        Add("熔铁卖钱","交出一件宝物，获得 60 军功",()=>SelectItem(2));
                        Leave();
                        break;
                    case RoadKind.General:
                        Page("败军之将","残旗下，一名老将带着几名亲兵前来投奔。\n「{玩家}，您若肯收留，我等愿效犬马之劳。」");
                        Add("收编残部","获得随机紫框牌和「溃兵」 · 在手时士气 −1",()=>{
                            string reward=Receive(Take(rare));
                            run.deck.Add(Card.Straggler);
                            End(reward+"\n「溃兵」加入牌库，可在营地移除");
                        },rare.Count==0?"没有可获得的卡牌":null);
                        Add("取其兵书","支付 40 军功，从三张紫框牌中选一张",()=>{
                            run.balance-=40; PickCards(rare,"已支付 40 军功，选一张加入牌库");
                        },Price(40) ?? (rare.Count<3?"候选卡牌不足三张":null));
                        Add("收缴辎重","军功 +40，下一战士气 −2",()=>{ Earn(40); run.NextMorale-=2; End("军功 +40，下一战士气 −2"); });
                        Leave("放其离去");
                        break;
                    case RoadKind.Swordsman:
                        Page("无名剑客","剑客收剑入鞘。\n「{玩家}，您所学甚杂，可愿舍去几招？」");
                        Add("化繁为简","支付 40 军功，永久移除一张自选牌",()=>SelectCard(false),Price(40) ?? (run.deck.Count<2?"须保留一张牌":null));
                        Add("忘却旧招","永久随机移除两张牌，军功 +50",()=>{
                            string a=Name(run.RemoveDeckCard(run.random.Next(run.deck.Count)));
                            string b=Name(run.RemoveDeckCard(run.random.Next(run.deck.Count)));
                            Earn(50); End($"移除「{a}」「{b}」\n军功 +50");
                        },run.deck.Count<3?"移除后须保留一张牌":null);
                        Add("专精一艺","支付 60 军功，复制一张自选牌",()=>SelectCard(true),Price(60));
                        Leave("告辞");
                        break;
                    case RoadKind.Fire:
                        Page("粮仓失火","半夜，粮仓火起。风卷着火星扑向军械库，\n军士们都在等你的命令。");
                        Add("亲自救火","失去 10 生命，军功 +60",()=>{ run.marchHealth-=10; Earn(60); End(LifeLine+"\n军功 +60"); },Life(10));
                        Add("抢救军械","失去 20 生命，获得一件随机宝物",()=>{ run.marchHealth-=20; End(Receive(Take(loot))+"\n"+LifeLine); },Life(20) ?? MissingLoot);
                        Add("抢救粮草","接下来三战首回合粮草 +1",()=>{ run.ProvisionBattles=3; End("粮草已转运。\n接下来三战首回合粮草 +1"); });
                        Add("立即撤离",$"恢复 {Gain(10)} 生命，下一战士气 −2",()=>{ Heal(10); run.NextMorale-=2; End(LifeLine+"\n下一战士气 −2"); });
                        break;
                    case RoadKind.Station:
                        Page("驿站整备","驿丞牵来几匹驮马。「{玩家}，天黑前只够再运一趟，\n先运哪一批？」");
                        Add("运送药材",$"立即恢复 {Gain(10)} 点生命",()=>{ Heal(10); End(LifeLine); },Gain(10)==0?"生命已满":null);
                        Add("运送甲胄","下一战首回合获得 30 点固定防御",()=>{ run.NextArmor+=30; End("甲胄已送达。\n下一战首回合固定防御 +30"); });
                        Add("运送军报","立即获得 20 军功",()=>{ Earn(20); End("军报送达，军功 +20"); });
                        break;
                    case RoadKind.Sage:
                        Page("山中隐士","老人拈起一枚棋子。\n「{玩家}，天下兵法，无非攻守。您以何为重？」");
                        Add("以攻为守","本局游戏士气 +2，阵势 −1",()=>{ run.PermanentMorale+=2; run.PermanentFormation--; End("本局游戏士气 +2，阵势 −1"); });
                        Add("以守为攻","本局游戏阵势 +2，士气 −1",()=>{ run.PermanentFormation+=2; run.PermanentMorale--; End("本局游戏阵势 +2，士气 −1"); });
                        Add("兵贵神速","本局游戏生命上限 −15，每场战斗首回合多抽1张牌",()=>{
                            run.limitLost+=15; run.OpeningDraw++;
                            run.marchHealth=System.Math.Min(run.Health,run.HealthLimit);
                            End(LifeLine+"\n本局游戏每场战斗首回合多抽1张牌");
                        },run.HealthLimit<=15?"生命上限不足":null);
                        Leave("维持原状");
                        break;
                    case RoadKind.Ruins:
                        Page("战场遗骸","荒草之下，断刃与白骨交错。\n一面褪色的军旗仍在风中飘动。");
                        Add("搜寻遗物","获得随机宝物和「梦魇」 · 每次抽到失去 3 生命",()=>{
                            run.deck.Add(Card.Nightmare);
                            End(Receive(Take(loot))+"\n「梦魇」加入牌库，可在营地移除");
                        },MissingLoot);
                        Add("收殓尸骨","失去 10 生命，本局游戏士气 +1",()=>{ run.marchHealth-=10; run.PermanentMorale++; End(LifeLine+"\n本局游戏士气 +1"); },Life(10));
                        Add("拾取兵器","从三张青框牌中选一张",()=>PickCards(fine,"选一张加入牌库"),fine.Count<3?"候选卡牌不足三张":null);
                        Leave("默然离去");
                        break;
                    case RoadKind.Merchant:
                        Page("行脚商人","商人牵着一匹瘦马，行囊已打好包。\n「{玩家}，小本买卖，货物离手，概不退换。」");
                        Add("购买锦盒","支付 20 军功，获得两个随机锦囊",()=>{
                            run.balance-=20;
                            var a=run.RollKit(run.random);
                            var b=run.RollKit(run.random);
                            run.CarryKit(a); run.CarryKit(b);
                            End($"军功 −20\n获得「{Battle.KitNames[(int)a]}」「{Battle.KitNames[(int)b]}」");
                        },Price(20) ?? (run.supplies.Count+2>run.SupplyCapacity?"需要两个锦囊空位":null));
                        Add("购买兵书","支付 30 军功，获得一张随机紫框牌",()=>{ run.balance-=30; End("军功 −30\n"+Receive(Take(rare))); },
                            Price(30) ?? (rare.Count==0?"没有可获得的卡牌":null));
                        Add("购买古物","支付 50 军功，获得一件随机宝物",()=>{ run.balance-=50; End("军功 −50\n"+Receive(Take(loot))); },Price(50) ?? MissingLoot);
                        Leave("继续赶路");
                        break;
                    case RoadKind.Letter:
                        Origin="前缘 · 长平击败赵括";
                        Page("长平家书","驿丞从旧墙中取出一匣赵卒家书。\n「粟熟时我若未归，先借东邻的牛。莫等我。」\n「{玩家}，村子还在。这些信，还送么？」");
                        Add("托驿寻亲","支付 40 军功，自选移除一张牌",()=>SelectCard(false),
                            Price(40) ?? (run.deck.Count<2?"至少保留一张牌":null));
                        Add("护送家书","下一战起手少抽1张牌，击败敌军后军功 +60",()=>{
                            run.CarryLetter=true;
                            End("你把木匣交给亲兵，嘱咐他们沿途护好。\n下一战起手 −1，击败敌军后军功 +60");
                        });
                        Add("立冢留名","下一战首回合获得 20 点固定防御",()=>{
                            run.NextArmor+=20;
                            End("众人照着信封刻下姓名，垒石为冢。\n下一战首回合防御 +20");
                        });
                        break;
                    case RoadKind.Lost: LostMenu(); break;
                    case RoadKind.Riders:
                        Origin="前缘 · 漠北无功而返";
                        Page("漠北归骑","风沙里传来马铃声。骑手展开一张旧图，\n图上还留着你当年追击左贤王的路线。\n「{玩家}，弟兄们困在沙里了，您可肯借我几匹马？」");
                        Add("迎风接应","失去 10 生命，接下来三战起手各多抽1张牌",()=>{
                            run.marchHealth-=10;
                            run.RiderBattles=3;
                            End("归队的骑手自请为斥候，先行探路。\n"+LifeLine+"\n接下来三战起手各多抽1张牌");
                        },Life(10));
                        int rooms=run.ChartRooms(false);
                        if(rooms>0) Add("摊图问路",$"查明下一层可达的 {rooms} 间普通问号房",()=>{
                            run.ChartRooms(true);
                            End($"骑手在羊皮图上添了几处朱记。\n已查明 {rooms} 间问号房，详见行军图。");
                        });
                        Add("燃烽引路","不消耗物资，继续行军",()=>End("夜深时，远处也亮起了一点火光。"));
                        break;
                    case RoadKind.Ferry:
                        Origin="前缘 · 襄樊连胜徐晃、吕蒙";
                        Page("汉水旧渡","渡口挤满百姓，甲车也陷在泥里。船家指着\n石桩的旧水痕。「{玩家}，关将军那年，水就涨到这里。\n潮来前只够渡一趟。先渡哪边？」");
                        Add("先渡百姓",$"本局游戏生命上限 +5，恢复 5 生命  →  {run.Health+5}/{run.HealthLimit+5}",()=>{
                            run.limitLost-=5;
                            Heal(5);
                            End("百姓平安上岸，沿途送来新米和草药。\n"+LifeLine);
                        });
                        Add("先运甲胄","下一战前两个回合开始时各获得 30 点固定防御",()=>{
                            run.FerryArmor=true;
                            End("甲车赶在涨水前过河，前营披挂整齐。\n下一战前两个回合防御各 +30");
                        });
                        break;
                    case RoadKind.Bridge:
                        Origin="前缘 · 潼关鸣金归关";
                        Page("潼关桥匠","追兵将至，还有一辆粮车落在后头。\n「{玩家}，潼关桥法，合时能走千骑，拆时只消一槌。\n您要断了追兵的路，还是带走这些好木头？」");
                        Add("断桥阻敌","下一战首回合粮草 −1，敌军全体力竭一轮",()=>{
                            run.BreakBridge=true;
                            End("桥身坠入河中，最后一辆粮车没能赶上。\n下一战首回合粮草 −1，敌军伤害减半");
                        });
                        Add("拆木修械","免费重铸一件常规宝物，从两件中选一件替换",()=>SelectItem(1),
                            !run.equipment.Exists(CommonItem)?"没有可重铸的常规宝物":loot.Count<2?"新宝物不足两件":null);
                        Add("留桥通行","保留现有装备和粮草",()=>End("渡河的脚步声一直响到天明。"));
                        break;
                    case RoadKind.Jiangdong:
                        Origin="前缘 · 霸王东渡";
                        Page("江东子弟","黑甲骑兵翻身下马，双手奉上一封书信。\n「{玩家}，霸王说，乌江上欠您一条命，\n今日先还些利息。」");
                        Add("请霸王传授武艺","获得「霸王之勇」  1 粮\n本回合士气 +5，抽1张牌【消失】",
                            ()=>End(Receive(Card.ConquerorSpirit)),card:Card.ConquerorSpirit);
                        Add("借江东精兵","接下来 3 战，开场对全敌各造成 30 固定伤害",()=>{
                            run.JiangdongBattles=3;
                            End("「{玩家}，江东子弟，听您调遣！」\n接下来 3 战，开场对全敌各造成 30 固定伤害");
                        });
                        Add("借些钱粮","获得 100 军功",()=>{ Earn(100); End("军功 +100"); });
                        break;
                    case RoadKind.EmptySeat:
                        Origin="前缘 · 乌江空席";
                        Page("乌江空席","店家多摆了一副碗筷。\n「{玩家}，您对面的位置还有人坐吗？」\n你望着窗外的江水，久久没有回答。");
                        int limit=run.HealthLimit-40;
                        Add("「有人的。」",limit>0 ? $"生命上限 −40，得「霸王遗志」\n生命变为 {System.Math.Min(run.Health,limit)} / {limit}" :
                            "生命上限 −40，得「霸王遗志」",()=>{
                            run.limitLost+=40;
                            run.marchHealth=System.Math.Min(run.Health,limit);
                            End(Receive(Treasure.LegacyOfXiang)+"\n"+LifeLine+"\n「生当作人杰，死亦为鬼雄。」");
                        },limit<=0?"生命上限不足 41":null,item:Treasure.LegacyOfXiang);
                        Add("敬霸王一杯","支付 30 军功，本局游戏每场战斗开始时士气 +1",()=>{
                            run.balance-=30;
                            run.PermanentMorale++;
                            End("酒入江中。\n军功 −30，本局游戏每场战斗开始时士气 +1");
                        },Price(30));
                        Add("「撤了吧。」","自选移除一张牌",()=>SelectAftermathCard(),
                            run.deck.Count<2?"须至少保留一张牌":null);
                        break;
                    case RoadKind.PoetDream:
                        Origin="前缘 · 三船尽渡";
                        Page("故人入我梦","梦里，两位故人对坐饮酒。\n李白笑道：「江上那杯酒，今日补上。」\n杜甫提笔道：「且慢，容我先写完这首诗。」");
                        Add("与李白饮酒","得「谪仙酒壶」  每战首次实付\n至少 2 粮出牌，返还 1 粮",
                            ()=>End(Receive(Treasure.PoetFlask)),item:Treasure.PoetFlask);
                        Add("请杜甫题诗","自选一张牌，赋予【保留】回合结束时留在手中",()=>SelectAftermathCard(),
                            run.deck.Count==0?"牌库为空":run.retainedSlots.Count==run.deck.Count?"均已保留":null);
                        Add("与二人畅谈至天明","下战首回合粮草 −1，本局游戏生命上限 +10，恢复 10",()=>{
                            run.DreamPenalty=true;
                            run.limitLost-=10;
                            Heal(10);
                            End("窗纸透白，壶里的酒还温着。\n"+LifeLine+"\n下一战首回合粮草 −1");
                        });
                        break;
                    case RoadKind.RiverLights:
                        Origin="前缘 · 明月照孤舟";
                        Page("江上余灯","渡口还亮着几盏灯，老船夫认出了你。\n「{玩家}，白衣先生后来又往返了好几趟，\n总算把剩下的人都接过来了。」");
                        Add("出资修建渡口","支付 60 军功，接下来 5 战结束各恢复 5 生命",()=>{
                            run.balance-=60;
                            run.FerryHeals=5;
                            End("老船夫把第一块新木板铺上了码头。\n军功 −60，接下来 5 战结束各恢复 5 生命");
                        },Price(60));
                        Add("亲自帮忙搬运","失去 10 生命，从三张地阶牌中选一张",()=>{
                            run.marchHealth-=10;
                            PickCards(rare,LifeLine+"\n选择一张牌加入牌库");
                        },Life(10) ?? (rare.Count<3?"地阶牌不足三张":null));
                        Add("帮忙寻找失散亲人","下一战起手少抽1张牌，免费复制一张牌",()=>SelectAftermathCard(),
                            run.deck.Count==0?"牌库为空":null);
                        Add("留下些干粮",$"立即恢复 {Gain(10)} 点生命",()=>{ Heal(10); End(LifeLine); },
                            Gain(10)==0?"生命已满":null);
                        break;
                    case RoadKind.Baidi:
                        Origin=run.defeatedLuXun?"前缘 · 六旗破吴":"前缘 · 六旗俱归";
                        Page("白帝城点将","赵云递上名册。刘备一个个念过名字，\n合上册子。「{玩家}，一个不少。朕该如何谢你？」"+
                            (run.defeatedLuXun?"\n六旗破吴，任选一项额外获得 50 军功。":""));
                        Add("请陛下拨付军粮","接下来 3 战，前两个我方回合粮草各 +1",()=>{
                            run.BaidiBattles=3;
                            BaidiGift("接下来 3 战，前两个我方回合粮草各 +1");
                        });
                        Add("请子龙传授破阵之法","得「龙胆亮银枪」  每战累计每出\n7 张牌，粮草 +1，抽2张牌",
                            ()=>BaidiGift("子龙笑道：「{玩家}，且看我七进七出！」\n"+Receive(Treasure.DragonSpear)),item:Treasure.DragonSpear);
                        Add("请诸军传授阵法","本局游戏每场战斗开始时阵势 +2",()=>{
                            run.PermanentFormation+=2;
                            BaidiGift("本局游戏每场战斗开始时阵势 +2");
                        });
                        break;
                    case RoadKind.Rearguard:
                        Origin="前缘 · 傅肜断后未归";
                        Page("傅肜断后","伤兵将一面残旗捧过头顶。\n「{玩家}，傅将军要我把旗带回来。他说，汉军只有\n断头将军，没有投降将军。」");
                        Add("接过残旗","得「不倒的军旗」  每战首次降至\n半血或以下，防御 +50，士气 +2",
                            ()=>End(Receive(Treasure.LastBanner)),item:Treasure.LastBanner);
                        Add("厚葬阵亡将士","支付 50 军功，自选移除两张牌",()=>SelectAftermathCard(),
                            Price(50) ?? (run.deck.Count<3?"须至少保留一张牌":null));
                        Add("收编残部","获得 80 军功，牌库加入一张「溃兵」",()=>{
                            Earn(80);
                            End("军功 +80，"+Receive(Card.Straggler));
                        });
                        break;
                    case RoadKind.Memorial:
                        Origin="前缘 · 昔日北伐告捷";
                        if(HasMemorialGifts(run.RulesVersion)) {
                            Page("家祭无忘告乃翁","{玩家}，老夫听说您在别的平行宇宙\n带领王师北定了中原，\n这是老夫的一点心意");
                            string empty=run.deck.Count==0?"牌库为空":null;
                            bool innate=HasInnate(run.RulesVersion);
                            Add("一封家书",innate?"自选一张牌，赋予【天生】必定出现在起手牌":"自选一张牌，本局游戏每场战斗起手必抽，占一个起手位",
                                ()=>SelectGiftCard(false),empty ?? (innate && run.InnateCount>=InnateLimit?"天生牌已达上限 5 张":
                                    innate && run.InnateCount==run.deck.Count?"牌库中的牌均已有天生":null));
                            Add("一坛家酿","抵挡一次致命伤，保留 1 生命并恢复 30 点\n【消失】生效后从本局游戏移除",()=>{
                                run.FamilyWine=true;
                                End("「{玩家}，这坛酒，原是要留到王师回来那天的。」\n抵挡一次致命伤，保留 1 生命再恢复 30\n【消失】生效后从本局游戏移除");
                            });
                            Add("一卷兵书","免费复制牌库中的一张牌，加入本局牌库",()=>SelectGiftCard(true),empty);
                            break;
                        }
                        // Keep the original reward indices for SC64 and SC65 recordings.
                        Page("家祭无忘告乃翁","祠中，白发老人展开父亲留下的诗稿。\n「爹，您临终嘱咐的事，儿没忘。」\n他把捷报念了两遍。第二遍，声音才没抖。");
                        Add("收下遗墨","获得「怒发冲冠」一张，打出后下次伤害翻倍",()=>{
                            End("老人把诗稿交到你手里。\n「{玩家}，爹写这首诗时，手比我还稳。」\n"+Receive(Card.Fury));
                        },card:Card.Fury);
                        Add("传示三军","本局游戏后续每场守关战开始时士气 +3",()=>{
                            run.ProclaimedVictory=true;
                            End("你在营前念完捷报，身后有人轻声跟读。\n本局游戏后续每场守关战开始时士气 +3");
                        });
                        Add("置办祭田","支付 40 军功，本局游戏生命上限 +8，恢复 8 生命",()=>{
                            run.balance-=40;
                            run.limitLost-=8;
                            Heal(8);
                            End("来年家祭，供桌上便有自家田里的新米了。\n军功 −40，生命上限 +8\n"+LifeLine);
                        },Price(40));
                        break;
                    case RoadKind.Zhao:
                        Page("赵国后裔","「{玩家}，长平一役，廉颇虽败，仍收拢残军撤回赵地。\n先祖免遭坑杀，才有今日的我等。请受此礼。」");
                        Add("收下赵氏兵符","每战首次受伤至半血或以下，防御 +50，抽2张牌",()=>End(Receive(Treasure.ZhaoToken)),item:Treasure.ZhaoToken);
                        Add("习得众志成城","1 粮草 · 防御 +30，本场战斗阵势 +2，消失",()=>End(Receive(Card.United)),card:Card.United);
                        Add("心意领了",$"谢绝礼物，恢复 {Gain(30)} 点生命",()=>{ Heal(30); End(LifeLine); });
                        break;
                }
            }

            void LostMenu()
            {
                Origin="前缘 · 街亭守山八轮";
                Page("街亭失物","老人捧出祖上在街亭拾到的军囊。\n囊口那几针，是你亲手缝的。\n「{玩家}，请留些冬衣钱，余下的就赠给守卒吧。」");
                if(run.RecoverableItem) {
                    Treasure item=run.LostItem.Value;
                    string rest=run.LostCard.HasValue ? "，留下「"+Name(run.LostCard.Value)+"」" : "";
                    Add("赎回"+Name(item),"支付 50 军功"+rest,()=>{
                        run.balance-=50;
                        End("你擦去尘土，掌中还是当年的分量。\n军功 −50，"+Receive(item));
                    },Price(50),item:item);
                }
                if(run.LostCard.HasValue) {
                    Card card=run.LostCard.Value;
                    string rest=run.RecoverableItem ? "，留下「"+Name(run.LostItem.Value)+"」" : "";
                    Add("取回"+Name(card),"支付 30 军功"+rest,()=>{
                        run.balance-=30;
                        run.deck.Add(card);
                        if(run.lostInnate) run.GrantInnate(run.deck.Count-1);
                        if(run.lostRetained) run.GrantRetain(run.deck.Count-1);
                        End("缺角的那页还在。你把兵书系回鞍旁。\n军功 −30，取回「"+Name(card)+"」");
                    },Price(30),card:card);
                }
                Add("留赠守卒","放弃全部失物，接下来两战士气各 +1",()=>{
                    run.VillageBattles=2;
                    End("老人将旧军旗交给了守卒。\n接下来两战士气各 +1");
                });
            }

            void Treatment(string label,int risk)
            {
                int loss=run.HealthLimit*risk/10, max=run.HealthLimit-loss;
                int hp=System.Math.Min(max,run.Health+run.HealthLimit*(risk+1)/10);
                string effect=(hp>=run.Health?"恢复 "+(hp-run.Health):"失去 "+(run.Health-hp))+" 生命";
                if(loss>0) effect+="，本局游戏生命上限 −"+loss;
                Add(label,effect+$"  →  {hp}/{max}",()=>{
                    run.limitLost+=loss; run.marchHealth=hp; End(LifeLine);
                });
            }

            void Explore(int cost)
            {
                Page("探宝","山壁崩塌，露出一条幽暗的墓道。");
                Find=Take(loot);
                Add("见好就收","带走「"+Name(Find.Value)+"」",()=>End(Receive(Find.Value)));
                Add("继续深入",$"放弃此宝，失去 {cost} 生命，剩余 {System.Math.Max(0,run.Health-cost)}",
                    ()=>{ run.marchHealth-=cost; Explore(cost*3/2); },Life(cost) ?? MissingLoot);
            }

            void SelectItem(int mode)
            {
                Picking=true;
                bool bridge=Kind==RoadKind.Bridge;
                Story=bridge ? "选一件旧物。确认后须从两件新宝物中选一件替换。" : options[mode].Detail;
                if(bridge) Confirmation="重铸";
                options.Clear();
                foreach(var old in run.equipment) {
                    if(!CommonItem(old)) continue;
                    Add(Name(old),Battle.TreasureEffect(old,run.RulesVersion),()=>{
                        if(mode==1) {
                            if(!bridge) run.balance-=50;
                            Confirmation=null;
                            Story=(bridge?"桥匠已备好军械":"已支付 50 军功")+$"，选一件替换「{Name(old)}」";
                            options.Clear();
                            for(int i=0;i<(bridge?2:3);i++) {
                                var item=Take(loot);
                                Add(Name(item),Battle.TreasureEffect(item,run.RulesVersion),()=>Replace(old,item),item:item);
                            }
                        } else if(mode==0) Replace(old,Take(loot));
                        else { run.equipment.Remove(old); Earn(60); End($"卖出「{Name(old)}」\n军功 +60"); }
                    },item:old);
                }
                Back();
            }

            void Replace(Treasure old,Treasure item)
            {
                run.equipment[run.equipment.IndexOf(old)]=item;
                End($"交出「{Name(old)}」\n获得「{Name(item)}」");
            }

            void BaidiGift(string gift)
            {
                if(run.defeatedLuXun) {
                    Earn(50);
                    gift+="\n六旗破吴，军功 +50";
                }
                End(gift);
            }

            // Both burial targets are chosen before charging or changing the deck.
            void SelectAftermathCard(int first=-1)
            {
                bool burial=Kind==RoadKind.Rearguard, copy=Kind==RoadKind.RiverLights, poem=Kind==RoadKind.PoetDream;
                Picking=true;
                removalOrder=poem || copy ? null : run.DeckDisplayOrder();
                Confirmation=poem?"题诗":copy?"复制":burial && first<0?"选第一张":"移除";
                Story=poem?Tactic.RetainRule:copy?"复制一张牌，下一战起手少抽1张牌":
                    !burial?"选择一张牌移除":first<0?"选择两张牌移除，选完第二张支付 50 军功":
                    $"已选第 {removalOrder.IndexOf(first)+1} 张「{Name(run.deck[first])}」\n再选一张，同时移除并支付 50 军功";
                options.Clear();
                for(int i=0;i<run.deck.Count;i++) {
                    int index=i;
                    Card card=run.deck[i];
                    Add(Name(card),CardPrompt(index,copy),()=>{
                        if(poem) {
                            run.GrantRetain(index);
                            End("杜甫落笔，墨迹未干。\n「"+Name(card)+"」获得【保留】");
                        } else if(copy) {
                            run.CopyDeckCard(index);
                            run.BoatPenalty=true;
                            End("已复制「"+Name(card)+"」\n下一战起手少抽1张牌");
                        } else if(!burial) End("移除「"+Name(run.RemoveDeckCard(index))+"」");
                        else if(first<0) SelectAftermathCard(index);
                        else {
                            string names="「"+Name(run.deck[first])+"」和「"+Name(card)+"」";
                            run.balance-=50;
                            run.RemoveDeckCard(System.Math.Max(first,index));
                            run.RemoveDeckCard(System.Math.Min(first,index));
                            End("军功 −50，移除"+names);
                        }
                    },i==first?"已选":poem && (run.IsRetained(i) || Battle.Cards[(int)card].Retain)?"已有保留":null,
                        card:card,innate:run.IsInnate(i),retained:run.IsRetained(i));
                }
                if(first>=0) Add("返回","重新选择第一张，不消耗军功",()=>SelectAftermathCard());
                else Back();
            }

            void SelectGiftCard(bool copy)
            {
                Picking=true;
                bool innate=HasInnate(run.RulesVersion);
                Confirmation=copy?"复制":innate?"赋予天生":"指定起手";
                Story=options[copy?2:0].Detail;
                if(innate && !copy) Story=$"【天生】必定出现在起手牌\n常驻天生牌 {run.InnateCount}/{InnateLimit} · 占用起手位";
                options.Clear();
                for(int i=0;i<run.deck.Count;i++) {
                    int index=i;
                    var card=run.deck[i];
                    Add(Name(card),CardPrompt(index,copy),()=>{
                        if(copy) {
                            run.CopyDeckCard(index);
                            End("「{玩家}，好兵法，值得再抄一遍。」\n已复制一张「"+Name(card)+"」");
                        } else if(innate) {
                            if(!run.GrantInnate(index)) return;
                            End("「{玩家}，临阵时，先想想这封信。」\n「"+Name(card)+"」获得【天生】\n"+Tactic.InnateRule);
                        } else {
                            run.FamilyLetter=card;
                            End("「{玩家}，临阵时，先想想这封信。」\n每战起手必抽「"+Name(card)+"」");
                        }
                    },!copy && run.IsInnate(index)?"已有天生":null,card:card,innate:run.IsInnate(index),retained:run.IsRetained(index));
                }
                Back();
            }

            string CardPrompt(int index,bool copy)
            {
                string detail=run.CardDetails(run.deck[index]).Detail;
                if(run.IsRetained(index)) detail+="\n"+Tactic.RetainRule;
                if(!run.IsInnate(index)) return detail;
                return detail+"\n【天生】"+Tactic.InnateRule+
                    (copy && run.InnateCount>=InnateLimit?"\n已达上限，副本不带天生":"");
            }

            void SelectCard(bool copy)
            {
                Picking=true;
                removalOrder=copy ? null : run.DeckDisplayOrder();
                Story=options[copy?2:0].Detail;
                if(Kind==RoadKind.Letter) {
                    Story+=$"。\n确认后军功 {run.balance} → {run.balance-40}";
                    Confirmation="移除";
                }
                options.Clear();
                for(int i=0;i<run.deck.Count;i++) {
                    int index=i;
                    var card=run.deck[i];
                    int position=copy ? index : removalOrder.IndexOf(index);
                    Add($"{position+1} · {Name(card)}",CardPrompt(index,copy),()=>{
                        run.balance-=copy?60:40;
                        if(copy) run.CopyDeckCard(index); else run.RemoveDeckCard(index);
                        End((Kind==RoadKind.Letter?"驿卒带走了木匣。\n":"")+(copy?"复制":"移除")+"「"+Name(card)+"」\n军功 −"+(copy?60:40));
                    },card:card,innate:run.IsInnate(index),retained:run.IsRetained(index));
                }
                Back();
            }

            void Back() => Add("返回","重新选择，不消耗军功或物品",Menu);
            void PickCards(List<Card> pool,string prompt)
            {
                Picking=true;
                Story=prompt;
                options.Clear();
                for(int i=0;i<3;i++) {
                    Card card=Take(pool);
                    Add(Name(card),run.CardDetails(card).Detail,()=>End(Receive(card)),card:card);
                }
            }
        }

        internal static Room MysteryOutcome(int roll) =>
            roll<3 ? Room.Skirmish : roll<6 ? Room.Elite : Room.Mystery;

        // Run-wide, unlike the encounter histories. Revealing the next row
        // never spends the guarantee, even when multiple choices are visible.
        bool visitedMystery;
        internal static int HiddenElitePercent(int act,int row) =>
            act==1 ? (row<=4 ? 0 : 10) : act==2 ? 15 : 20;
        internal static Room MysteryOutcome(int act,int row,int roll) =>
            roll<35 ? Room.Skirmish : roll<35+HiddenElitePercent(act,row) ? Room.Elite : Room.Mystery;
        // Current is the previous resolved room until Enter commits the new one.
        bool ProtectMystery(int row,int column) => Act==1 && HasRouteChoices(RulesVersion) &&
            (Current==Room.Elite || !Map.CanAvoidElite(row,column));
        Room RollMystery(int row,int column)
        {
            if(!HasEncounterPacing(RulesVersion)) return MysteryOutcome(random.Next(10));
            if(!visitedMystery) return Room.Mystery;
            Room roll=MysteryOutcome(Act,row,random.Next(100));
            return roll==Room.Elite && ProtectMystery(row,column) ? Room.Mystery : roll;
        }
        // Replay diagnostics only. The map shows confirmed chart results, never the odds.
        internal string MysteryHint {
            get {
                if(!HasEncounterPacing(RulesVersion) || ChartRooms(false)==0) return null;
                if(ChartHint is string revealed) return revealed;
                if(!visitedMystery) return "首次普通问号必遇事件";
                int elite=HiddenElitePercent(Act,Row+1);
                for(int col=0;col<Map.Width(Row+1);col++)
                    if(CanEnter(col) && Map.At(Row+1,col)==Room.Mystery && Map.FlagAt(Row+1,col)==YilingTeam.None && ProtectMystery(Row+1,col)) elite=0;
                return $"问号 · 事件 {65-elite}%  小战 35%  大战 {elite}%";
            }
        }

        public bool Enter(int column)
        {
            if(!CanEnter(column)) return false;
            nextSmall=null;
            OnMap=false;
            path[++Row]=column;
            history.Append(new RunAction('R',column,-1));
            Room entered=Map.At(Row,column);
            if(entered==Room.Mystery && CurrentRescue==YilingTeam.None && !HistoricalEvent && HasMysteryRolls) {
                entered=chart[column] ?? RollMystery(Row,column);
                visitedMystery=true;
            }
            Current=entered;
            if(Yiling && entered==Room.Quartermaster) {
                // A shop elsewhere on this map does not establish that Fu was passed over.
                for(int j=0;j<Map.Width(Row);j++) if(Map.FlagAt(Row,j)==YilingTeam.Fu) passedFu=true;
            }
            System.Array.Clear(chart,0,chart.Length);
            switch(Current) {
                case Room.Quartermaster: OpenShop(); break;
                case Room.Training:
                    if(HasCampChoices(RulesVersion)) break;
                    AttackBonus++;
                    EventText="全军在营房休整，士气大振。\n下一战士气 +1";
                    break;
                case Room.Mystery:
                    if(HistoricalEvent) {
                        if(Yiling) EventText=YilingBrief;
                        else if(Yongwang) EventText="高适：“{玩家}，守住江口，我在对岸接船。\n别忘了把太白也带回来。”";
                        break;
                    }
                    if(CurrentRescue!=YilingTeam.None) {
                        Visit=new RoadVisit(this,CurrentRescue);
                        break;
                    }
                    if(HasRoadEvents(RulesVersion)) { RollVisit(); break; }
                    if(HasMysteryRolls) {
                        EventText="松林里只见一盏孤灯。\n大军沿石阶穿过山道，一路无事。";
                        break;
                    }
                    // SC3–SC7 replays granted one of two bonuses.
                    if(random.Next(2)==0) {
                        GuardBonus++;
                        EventText="山中匠人替全军修补了甲胄。\n下一战阵势 +1";
                    } else {
                        AttackBonus++;
                        EventText="援军带来了前线捷报。\n下一战士气 +1";
                    }
                    break;
                default:
                    StartFight();
                    break;
            }
            return true;
        }

        internal int BattleStart { get; private set; }
        void StartFight()
        {
            BattleStart=history.Length;
            FerryPrize=null;
            ferryMerit=0;
            settled=false;
            NewGroup=null;
            foreach(var order in orders)
                if(order.yinfu && !ActiveOrder(order.slot)) NextArmor+=10;
            bookAtStart=Owns(Treasure.Sunzi);
            Fight=new Battle(Seed,RulesVersion,random,history,Current,Act,this);
            // Opening volleys can finish the encounter before the constructor returns.
            if(HasAftermath(RulesVersion) && Fight.EarnsRewards) VictoryRewards();
            ravenGuard=WellWater=false;
            for(int i=orders.Count-1;i>=0;i--) if(--orders[i].battles<=0) orders.RemoveAt(i);
            GrainRaid=false;
            if(ScoutPenaltyBattles>0) ScoutPenaltyBattles--;
            if(ProvisionBattles>0) ProvisionBattles--;
            if(JiangdongBattles>0) JiangdongBattles--;
            if(BaidiBattles>0) BaidiBattles--;
            DreamPenalty=BoatPenalty=false;
            if(RiderBattles>0) RiderBattles--;
            if(VillageBattles>0) VillageBattles--;
            CarryLetter=FerryArmor=BreakBridge=false;
            NextArmor=NextMorale=0;
            AttackBonus=GuardBonus=0;
        }

        internal bool LeaveCamp()
        {
            if(!HasCapacity(RulesVersion) || !AwaitingCamp || ExtraTraining) return false;
            EventText="离开营地，继续行军。";
            history.Append(new RunAction('S',1,-1));
            return true;
        }

        public bool Rest()
        {
            if(!AwaitingCamp) return false;
            if(ExtraTraining || Owns(Treasure.BurnBoats)) {
                EventText=ExtraTraining ? trainingResult : "焚舟军令在身，继续行军。";
                history.Append(new RunAction('S',0,-1));
                if(ExtraTraining) { ExtraTraining=false; AfterRemoval(); }
                return true;
            }
            int gain=RestAmount;
            marchHealth+=gain;
            EventText=gain==0 ? "休整完毕，生命已满。" : $"休整完毕，恢复 {gain} 点生命。\n我方生命  {Health} / {HealthLimit}";
            history.Append(new RunAction('S',0,-1));
            return true;
        }

        public bool Train(int index)
        {
            if(!AwaitingCamp || index<0 || index>=deck.Count) return false;
            if(ExtraTraining) {
                if(balance<100 || deck.Count<=1) return false;
                balance-=100;
                trainedTwice=true;
                ExtraTraining=false;
            }
            string name=Battle.Cards[(int)deck[index]].Name;
            RemoveDeckCard(index);
            EventText=$"个人训练完毕，已永久移除一张「{name}」。\n牌库剩余 {deck.Count} 张";
            // Two decimal digits identify the exact copy, including cards added after the starters.
            history.Append(new RunAction('T',index/10,index%10));
            if(Owns(Treasure.Wumu) && !trainedTwice && balance>=100 && deck.Count>1) {
                ExtraTraining=true;
                trainingResult=EventText;
                EventText=null;
            } else AfterRemoval();
            return true;
        }

        public bool Decide(int choice)
        {
            if(!AwaitingDecision || choice<1 || choice>DecisionCount || OrderBlocked(choice)!=null) return false;
            if(Yian && choice==2 && balance<UniteCost) return false;
            if(Jieting && !Council && !FanOrder && choice==2 && SupportedMaSu!=false) return false;
            history.Append(new RunAction('H',choice,-1));
            if(FanOrder) {
                Summit=true;
                Relief=choice;
                EventText="据守山顶 · "+FanLabels[choice-1]+"\n"+FanDetails[choice-1];
                return true;
            }
            if(HasThirdOrder && choice==3) {
                if(Changping) {
                    CutSupply=true;
                    StratagemAccepted=false;
                    equipment.Remove(Treasure.Sunzi);
                    balance-=100;
                    EventText="交出孙子兵法，军功 −100。\n第三轮敌军行动前破三营，否则须击败廉颇。";
                } else {
                    Deadline=true;
                    Obeyed=false;
                    equipment.Remove(Treasure.JadeSeal);
                    balance-=80;
                    EventText="交出传国玉玺，军功 −80。\n四轮内击败金兀术，逾期失宝班师。";
                }
                return true;
            }
            if(Wujiang) {
                RiverOrder=(WujiangOrder)choice;
                EventText=RiverOrder==WujiangOrder.Challenge ? "大丈夫当如是！我们一同杀回去！" :
                    "这话，还是我自己去答。你去夺船，给我留个位子。";
                return true;
            }
            if(Bitiguan) {
                Advance=(BitiOrder)choice;
                if(!LegacyEnemyDistance(RulesVersion)) {
                    EventText=Advance==BitiOrder.Cavalry ? $"轻骑先过岭，开战时突袭金甲武士。\n金甲武士受到 {8*Scale} 点固定伤害。" :
                        Advance==BitiOrder.Infantry ? $"步卒列盾，护卫我方主将。\n每个普通轮开始时获得 {3*Scale} 点防御。" :
                        $"炮车随行，金甲武士 {15*Scale} 血。\n第三轮开始炮击全敌，各受 {8*Scale} 点固定伤害。";
                } else EventText=Advance==BitiOrder.Cavalry ? "轻骑先过岭，开战距离 3。\n远坡铁炮瞄准我军，冲锋后当心近田。" :
                    Advance==BitiOrder.Infantry ? $"步卒列盾，开战距离 1。\n每个普通轮开始时获得 {3*Scale} 点防御。" :
                    $"炮车随行，距离 0。金甲武士 {15*Scale} 血。\n第三轮开始炮击全敌，各受 {8*Scale} 点固定伤害。";
                return true;
            }
            if(Tongguan) {
                HoldPass=choice==1;
                EventText=HoldPass.Value ? "三险各挡一击，破除后可召兵。\n守住六轮，或击败崔乾祐。" :
                    "开战距离 +3，起手获得架桥。\n击败崔乾祐或打出鸣金归关撤退。";
                return true;
            }
            if(Tumu) {
                RescueOrder=(TumuOrder)choice;
                EventText=RescueOrder==TumuOrder.Emperor ? "朱祁镇随军。我军每轮士气 +2。\n双翼逢偶数轮围捕，击破敌翼可保天子。" :
                    RescueOrder==TumuOrder.Army ? "张辅为三营挡下致命一击。\n每轮花 1 粮草和 2 距离，点军旗驰援一营。" :
                    "先护驾，同时点军旗驰援。击破中军后，\n天子撤离，张辅入阵，也先补齐两翼。";
                return true;
            }
            if(Mobei) {
                MarchOrder=(MobeiOrder)choice;
                if(MarchOrder==MobeiOrder.Vanguard) {
                    balance+=100;
                    bankedEarnings+=100;
                }
                EventText=MarchOrder==MobeiOrder.Vanguard ? "军功 +100，开局距离 +3。前两轮无法获得防御。\n霍去病与你并骑，第二、四、六轮直击左贤王。" :
                    MarchOrder==MobeiOrder.Escort ? "每回合粮草 +1。第三轮会合，第四、六轮突袭。\n会合时若满员，最早入阵的一队骑兵让位。" :
                    "霍去病与你并骑，第二、四、六轮直击左贤王。\n你每次冲锋可使左贤王的远遁进度减少 2。";
                return true;
            }
            if(Yian) {
                Order=(YianOrder)choice;
                if(Order==YianOrder.Unite) balance-=UniteCost;
                if(Order==YianOrder.Follow) {
                    balance+=100;
                    bankedEarnings+=100;
                }
                EventText=Order==YianOrder.GuardCamp ? $"{CampPenaltyText}，每轮防御 +{3*Scale}。守住八轮或击败李牧。\n第六轮桓齮回援，留意赵军伏兵。" :
                    Order==YianOrder.Unite ? "军功 −200。桓齮率两队骑兵与你合兵。\n李牧已调两翼，第三轮围杀桓齮。" :
                    $"夺得军功 100。回师遇伏，破绽两轮。\n桓齮仅余 {4*Scale} 点生命，第二轮将遭围杀。";
                return true;
            }
            if(Decision!=XiangfanEvent.None) DispatchChoice=choice;
            // Orders affect only subsequent formations. Keep the original boss branch.
            switch(Decision) {
                case XiangfanEvent.Garrison:
                    if(ChapterEncounters) GarrisonHeld=choice==2;
                    if(choice==2) correctOrders++;
                    EventText=choice==1 ? "调令已发，荆州守军北上增援。" : "守军留驻荆州，沿江各哨照常值守。";
                    return true;
                case XiangfanEvent.Commanders:
                    if(ChapterEncounters) ReplacedCommanders=choice==1;
                    if(choice==1) correctOrders++;
                    EventText=choice==1 ? "新将接掌兵符，糜芳、士仁交出防务。" : "糜芳、士仁留任，仍守江陵、公安。";
                    return true;
                case XiangfanEvent.Reinforcements:
                    if(ChapterEncounters) RequestedAid=choice==1;
                    if(choice==1) correctOrders++;
                    EventText=choice==1 ? "使者已赴上庸，催刘封、孟达出兵。" : "前军自行攻樊，未向上庸求援。";
                    return true;
            }
            if(Council) {
                SupportedMaSu=choice==1;
                if(SupportedMaSu.Value) GrantTreasure(Treasure.FeatherFan);
                EventText=SupportedMaSu.Value ? "马谡领命出发，诸葛亮赠你羽扇。\n守关时只能据守山顶。" :
                    "你对任用马谡提出异议。\n抵达街亭时，仍可选择守城。";
                return true;
            }
            if(Jieting) {
                Summit=choice==1;
                EventText=Summit.Value ? "弃城上山，魏军切断水道。\n守住八轮即可撤离。" :
                    "军士退入城中，依城列阵。\n击败张郃方可过关。";
                return true;
            }
            if(NorthernExpedition) {
                Obeyed=choice==1;
                if(Obeyed.Value) EventText="奉旨班师，避开金兀术。\n保留军功、宝物和牌库。";
                else {
                    EventText=$"失去全部军功（{balance}）与宝物（{LosableCount} 件）。\n三张「怒发冲冠」已加入牌库。";
                    equipment.RemoveAll(Losable);
                    balance=0;
                    for(int i=0;i<3;i++) deck.Add(Card.Fury);
                }
                return true;
            }
            StratagemAccepted=choice==1;
            if(choice==2) {
                EventText="未采纳离间计，军功与宝物保留。\n廉颇继续统领赵军。";
                return true;
            }
            int cost=StratagemCost;
            balance-=cost;
            var lost=new string[TreasureCost];
            for(int i=0;i<lost.Length;i++) {
                int index=random.Next(equipment.Count);
                lost[i]=Battle.TreasureTitles[(int)equipment[index]];
                equipment.RemoveAt(index);
            }
            string items=lost.Length==0?"无":string.Join("、",lost);
            EventText=$"赵王改任赵括为将。军功 −{cost}\n失去宝物  {items}";
            return true;
        }

        internal string SummitLosses { get; private set; }
        void SettleSummitRetreat()
        {
            string treasure="无", card="无";
            if(Relief!=3 && LosableCount>0) {
                var items=equipment.FindAll(Losable);
                var lost=items[random.Next(items.Count)];
                if(HasConsequences(RulesVersion)) LostItem=lost;
                treasure=Battle.TreasureTitles[(int)lost];
                equipment.Remove(lost);
            }
            // Protect the five starter tactics. Other copies are sampled by deck slot.
            var candidates=new List<int>();
            for(int i=0;i<deck.Count;i++) if(!Battle.IsStarter(deck[i])) candidates.Add(i);
            if(Relief!=4 && candidates.Count>0) {
                int index=candidates[random.Next(candidates.Count)];
                if(HasConsequences(RulesVersion)) LostCard=deck[index];
                lostInnate=IsInnate(index);
                lostRetained=IsRetained(index);
                card=Battle.Cards[(int)deck[index]].Name;
                RemoveDeckCard(index);
            }
            string result="本场战斗无奖励。";
            if(SummitOffersUnyielding) {
                var choices=RollCards(shop:false);
                choices[0]=Card.Unyielding;
                CardRewards=System.Array.AsReadOnly(choices);
                result="可选「不屈」。";
            }
            SummitLosses=$"失去宝物  {treasure}    失去卡牌  {card}";
            EventText=$"坚守八轮，撤离山顶。{result}\n{SummitLosses}";
        }

        // C0X skips the offer. C1X through C5X take the corresponding card.
        public bool Continue(int cardChoice=0)
        {
            if(PendingTreasure.HasValue || OnMap || AwaitingDecision || AwaitingCamp || AwaitingVisit || (Complete && CardRewards.Count==0) ||
                (Fight!=null && Fight.State!=Phase.Held && Fight.State!=Phase.Escaped) ||
                cardChoice<0 || cardChoice>CardRewards.Count) return false;
            if(Current==Room.Boss || (NorthernExpedition && HistoricalEvent && Obeyed==true)) ArchiveChapter();
            if(cardChoice>0) TakeCard(CardRewards[cardChoice-1]);
            else if(SkipBonus) { balance+=10; skipsPaid++; }
            ChapterCard=null;
            NewGroup=null;
            EarnedBulwark=EarnedLastStand=false;
            CardRewards=System.Array.Empty<Card>();
            droppedTreasures.Clear();
            treasureBatch=0;
            DroppedKit=null;
            KitOverflow=false;
            history.Append(new RunAction('C',cardChoice,-1));
            if(Complete) return true;
            if(Fight!=null && HasCampChoices(RulesVersion)) marchHealth=Fight.Health;
            if(FightingXuHuang) {
                // Same node and replay, fresh battle. Only Lu Meng can end the chapter.
                defeatedXuHuang=true;
                StartFight();
                return true;
            }
            bankedEarnings+=Reward;
            balance=Merit;
            if(Current==Room.Elite && Fight?.State==Phase.Held) GuardBonus++;
            if(Fight!=null && oath.HasValue) {
                // The visit stays on the same tile. Bank the encounter only once.
                Fight=null;
                OpenVisit(RoadKind.Oath);
                oath=null;
                return true;
            }
            bool departing=Current==Room.Boss || (NorthernExpedition && HistoricalEvent && Obeyed==true);
            if(departing && Act==Acts) {
                Recalled=true;
                return true;
            }
            OnMap=true;
            if(departing) {
                if(Current==Room.Boss && HasConsequences(RulesVersion)) RememberOutcome();
                encounters=default;
                skipsPaid=0;
                CutSupply=Deadline=false;
                Relief=0;
                SummitLosses=null;
                trainedTwice=yinfuSpent=false;
                Act++;
                marchHealth=HealthLimit;
                Row=0;
                Current=Room.Start;
                AttackBonus=GuardBonus=0;
                if(Jieting) OnMap=false; // Mandatory opening council, before the first route choice.
            }
            Fight=null;
            Visit=null;
            EventText=null;
            return true;
        }
    }
}

namespace Shachang
{
    public sealed partial class RouteMap
    {
        YilingTeam[,] flags;
        internal YilingTeam FlagAt(int row,int col) => flags==null ? YilingTeam.None : flags[row,col];

        // This search consumes no run randomness. Scan ties in stable row/column order.
        // A candidate path carries the positions of its marks and its room columns.
        // State = early skirmish (0..1) + 2*mysteries (0..2) + 6*elites (0..2).
        struct Plan { public int Score, Rows, Columns; }
        static int PlanColumn(Plan p, int row) => (p.Columns >> (2*(row-1))) & 3;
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
            var best=new Plan[2,Columns,19];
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

        bool SetFlags()
        {
            if(!Search(this,out Plan chosen)) return false;
            flags=new YilingTeam[MaxRow+1,Columns];
            int free=1, mysteries=0, elites=0;
            for(int r=1;r<Steps;r++) {
                if(Marked(chosen,r)) {
                    int col=PlanColumn(chosen,r);
                    flags[r,col]=rooms[r,col]==Room.Mystery ? (++mysteries==1?YilingTeam.Convoy:YilingTeam.Boats)
                        : rooms[r,col]==Room.Elite ? (++elites==1?YilingTeam.Feng:YilingTeam.Zhang)
                        : r<=6?YilingTeam.Wounded:YilingTeam.Fu;
                }
                int next=0;
                for(int j=0;j<widths[r-1];j++) if((free&(1<<j))!=0) next|=exits[r-1,j];
                if(Marked(chosen,r)) next&=~(1<<PlanColumn(chosen,r));
                free=next;
            }
            return free!=0;
        }

        // SC97. Each entry holds the reachable columns for one combination of
        // earlier stops. Only accept a flag if every combination can take or skip it.
        bool PlaceRescues(int row,int[] lanes,int stage)
        {
            int first=stage==0?2:stage==1?7:12;
            int last=stage==0?5:stage==1?10:14;
            Room room=stage==2 ? Room.Skirmish : Room.Mystery;
            for(int r=row+1;r<=last;r++) {
                for(int i=0;i<lanes.Length;i++) {
                    int next=0;
                    for(int j=0;j<widths[r-1];j++)
                        if((lanes[i]&(1<<j))!=0) next|=exits[r-1,j];
                    lanes[i]=next;
                }
                if(r<first) continue;
                for(int col=0;col<widths[r];col++) {
                    if(rooms[r,col]!=room) continue;
                    int bit=1<<col;
                    if(System.Array.Exists(lanes,m=>(m&bit)==0 || m==bit)) continue;
                    if(stage<2) {
                        var branches=new int[lanes.Length+1];
                        for(int i=0;i<lanes.Length;i++) branches[i]=lanes[i]&~bit;
                        // All histories that take this flag now share one column.
                        branches[lanes.Length]=bit;
                        if(!PlaceRescues(r,branches,stage+1)) continue;
                    }
                    if(flags==null) flags=new YilingTeam[MaxRow+1,Columns];
                    flags[r,col]=stage==0 ? YilingTeam.Convoy : stage==1 ? YilingTeam.Boats : YilingTeam.Fu;
                    return true;
                }
            }
            return false;
        }

        internal static RouteMap YilingMap(RunRandom random,string version,int act)
        {
            for(int i=0;i<12;i++) {
                var map=new RouteMap(random,version,act);
                if(Campaign.HasPairedRescues(version) ? map.PlaceRescues(0,new[]{1},0) : map.SetFlags()) return map;
            }
            if(!Campaign.HasPairedRescues(version)) return new RouteMap(act);
            return PairedFallback(act);
        }

        internal static RouteMap PairedFallback(int act)
        {
            // Fixed, tested layouts independent of the run's RNG.
            var map=new RouteMap(new RunRandom(3),"SC97",act);
            if(!map.PlaceRescues(0,new[]{1},0)) throw new System.InvalidOperationException("Invalid paired Yiling route");
            return map;
        }

        // Frozen lanes, rooms, rescue markers (*) and edges (1-based). No second RNG.
        static readonly string[] safeRoutes={
            "201|S1 S23 S3|S12 *S34 ?4|S1 ?1 ?2 S3|?1 *?12 ?34|*?123 Q3 Q34 B4|*B1 Q1 S23 ?34|C12 C2 Q2 C23|B1 S123 Q4|S123 C3 B34 S4|*B1 C1 S12 B34|Q12 C2 Q3 C3|C1 *S23 S34|S1 S23 ?3 S3|S1 S1 ?1",
            "021|?1 Q12 S23|S1 ?2 B23|B12 B23 C4|*?123 S3 ?3 Q4|C1 Q12 *S23 S4|S1 *B12 Q2 B34|*?1 C12 Q23 C3|S123 B3 S4|C1 *B12 S23 ?4|S1 B12 C2 S234|C1 S12 Q23 B3|*S12 C3 ?4|S1 ?12 ?23 ?3|Q1 S1 ?1",
            "012|S1 ?2 S23|S1 S12 B23|S1 *?123 S34|B12 ?3 *S34 B4|C1 Q1 B2 C234|?1 S1234 *B4 Q4|?12 Q2 B2 C3|B12 ?2 *?34|S123 B3 *B4 C4|C1 B12 S23 Q4|S12 Q2 C2 S3|C1 B2 *S3|Q1 C2 B23|?1 Q1 ?1"
        };
        internal RouteMap(int act)
        {
            var lines=safeRoutes[act-1].Split('|');
            tendencies=System.Array.ConvertAll(lines[0].ToCharArray(),x=>(Tendency)(x-'0'));
            widths[0]=1; rooms[0,0]=Room.Start; exits[0,0]=7;
            for(int r=1;r<Steps;r++) {
                foreach(string token in lines[r].Split(' ')) {
                    int col=widths[r]++;
                    string cell=token.TrimStart('*');
                    rooms[r,col]=(Room)"?CSBQ".IndexOf(cell[0]);
                    for(int i=1;i<cell.Length;i++) exits[r,col]|=1<<(cell[i]-'1');
                }
            }
            HistoricalRow=Steps+1; BossRow=Steps+2;
            rooms[Steps,0]=Room.Training; rooms[Steps+1,0]=Room.Mystery; rooms[BossRow,0]=Room.Boss;
            for(int r=Steps;r<=BossRow;r++) { widths[r]=1; exits[r-1,0]=1; }
            if(!SetFlags()) throw new System.InvalidOperationException("Invalid Yiling route");
            for(int r=1;r<Steps;r++) {
                string[] cells=lines[r].Split(' ');
                for(int c=0;c<cells.Length;c++)
                    if((flags[r,c]!=YilingTeam.None)!=(cells[c][0]=='*')) throw new System.InvalidOperationException("Yiling marker");
            }
        }
    }

    public sealed partial class Campaign
    {
        public bool Yiling => CurrentChapter==Chapter.Yiling;
        internal YilingTeam CurrentRescue => Yiling ? Map.FlagAt(Row,path[Row]) : YilingTeam.None;
        internal static readonly string[] RescueNames={"","伤兵","粮队","舟师","冯习","张南","傅肜"};
        internal bool PairedRescues => HasPairedRescues(RulesVersion);
        YilingTeam Companion(YilingTeam flag)
        {
            if(!PairedRescues) return YilingTeam.None;
            switch(flag) {
                case YilingTeam.Convoy: return YilingTeam.Wounded;
                case YilingTeam.Boats: return YilingTeam.Feng;
                case YilingTeam.Fu: return YilingTeam.Zhang;
                default: return YilingTeam.None;
            }
        }
        internal string RescueLabel(YilingTeam flag) => PairedRescues ?
            RescueNames[(int)Companion(flag)]+"、"+RescueNames[(int)flag] : RescueNames[(int)flag];
        void RescueGroup(YilingTeam flag)
        {
            RescueTeam(flag);
            RescueTeam(Companion(flag));
        }
        int rescued;
        public int RescueCount { get; private set; }
        internal bool GrainChosen { get; private set; }
        bool passedFu;
        internal bool WaterChosen { get; private set; }
        public string YilingEnding { get; private set; }
        internal bool Saved(YilingTeam team) => (rescued&(1<<(int)team))!=0;
        void RescueTeam(YilingTeam team)
        {
            if(team==YilingTeam.None|| Saved(team)) return;
            rescued|=1<<(int)team;
            RescueCount++;
        }
        internal int ReachableRescues()
        {
            int possible=0, lanes=1<<path[Row];
            for(int r=Row+1;r<RouteMap.Steps;r++) {
                int next=0;
                for(int i=0;i<Map.Width(r-1);i++) if((lanes&(1<<i))!=0)
                    for(int j=0;j<Map.Width(r);j++) if(Map.Linked(r-1,i,j)) {
                        next|=1<<j;
                        var flag=Map.FlagAt(r,j);
                        possible|=(1<<(int)flag)|(1<<(int)Companion(flag));
                    }
                lanes=next;
            }
            return possible&~1;
        }
        internal int RescueRoll => CurrentRescue==YilingTeam.Zhang|| CurrentRescue==YilingTeam.Fu ? 20 : 0;
        internal string YilingResult(bool withdrew,bool dead) => dead ? "火断归途" :
            !withdrew ? (RescueCount==6?"六旗破吴":"反击马鞍山") :
            RescueCount==6 ? "六旗俱归" : RescueCount>=3 ? "收拢残军" : "夜走白帝";
        internal string TeamSupply(YilingTeam team)
        {
            if(!Saved(team)) return team==YilingTeam.Fu ? "断后未归" : "失联";
            if(PairedRescues) return "已归队";
            switch(team) {
                case YilingTeam.Wounded: return "第 1 轮防御 +10";
                case YilingTeam.Convoy: return "第 2 轮得"+(GrainChosen?"军粮":"车阵");
                case YilingTeam.Boats: return WaterChosen?"第 3 轮末开水路":"第 3 轮额外抽2张牌";
                case YilingTeam.Feng: return "第 3 轮防御 +20";
                case YilingTeam.Zhang: return "第 2 轮粮草 +1";
                default: return "第 4 轮防御 +20";
            }
        }
        internal string YilingBrief => "第 "+(WaterChosen?4:5)+" 轮起手先抽撤离牌。\n提前击破封路盾兵，下次起手就能抽到。";
    }
}

namespace Shachang
{
    // Only observations. They must never change the command stream or use the run RNG.
    // Keep the settled chapters while a replay reconstructs the next map or the final battle.
    public sealed partial class Campaign
    {
        [System.Serializable]
        internal sealed class Annal
        {
            public int chapter,ending,act,step,job,round,hp,limit,flags,boats,orders,forces,prize,merit;
            public bool survived,emperor,withdraw,boat,shop;
            public string lost;
            public int echo;
            public string choice,result;
            public int prefix;
            public Annal Copy() => (Annal)MemberwiseClone();
        }

        internal static readonly Chapter[] BookOrder={Chapter.Changping,Chapter.Yian,Chapter.Wujiang,Chapter.Mobei,
            Chapter.Xiangfan,Chapter.Yiling,Chapter.Jieting,Chapter.Tongguan,Chapter.Yongwang,Chapter.NorthernExpedition,
            Chapter.Tumu,Chapter.Bitiguan};
        internal int BookChapter => ActName=="行军图"?-1:System.Array.IndexOf(BookOrder,CurrentChapter);
        internal readonly List<Annal> Past=new List<Annal>(Acts);
        internal string MemorialChoice,MemorialResult;
        // The index in each chapter is permanent. -1 denotes a defeat, not a collectible.
        internal Annal ReadOutcome()
        {
            if(FinalStarted || BookChapter<0) return null;
            Battle f=Fight;
            bool dead=f?.State==Phase.Overrun;
            bool recall=NorthernExpedition && Obeyed==true && (HistoricalEvent || Recalled);
            if(!dead && !recall && !BossCleared && !(Current==Room.Boss && Mobei && f?.State==Phase.Escaped)) return null;
            int id=-1;
            if(!dead) {
                if(Changping) id=f.CampsBroken?2:StratagemAccepted==true?0:1;
                else if(Yian) id=f.Boss.Alive?0:1;
                else if(Wujiang) id=f.XiangFell?0:1;
                else if(Mobei) id=f.State==Phase.Escaped?0:f.SealedSummit?2:1;
                else if(Xiangfan) id=defeatedXuHuang?1:0;
                else if(Yiling) id=f.Withdrew?(RescueCount==6?2:RescueCount>=3?1:0):RescueCount==6?4:3;
                else if(Jieting) id=f.HeldSummit?0:Summit==true?2:1;
                else if(Tongguan) id=f.GuardingPass?0:f.Withdrew?2:1;
                else if(Yongwang) id=f.Boats==Battle.FerryCount?2:f.Boats==0?0:1;
                else if(NorthernExpedition) id=recall?0:Deadline?(f.TimedRetreat?3:2):1;
                else if(Tumu) id=(Honors&TumuHonor.Perfect)!=0?3:f.EmperorSaved?1:f.SavedCount==3?2:f.SavedCount>0?0:4;
                else if(Bitiguan) id=f.LiSaved?0:1;
            }
            int order=Yian?(int)Order:Wujiang?(int)RiverOrder:Mobei?(int)MarchOrder:Tumu?(int)RescueOrder:
                Bitiguan?(int)Advance:Changping?(CutSupply?3:StratagemAccepted==true?1:2):Tongguan?(HoldPass==true?1:2):
                Jieting?(Summit==true?1:2):NorthernExpedition?(Deadline?3:recall?1:2):Xiangfan?correctOrders:0;
            var a=new Annal {chapter=BookChapter,ending=id,act=Act,step=Step,job=Archer?1:Infantry?2:Shield?3:0,
                hp=Health,limit=HealthLimit,round=f?.Round??0,flags=Yiling?rescued:0,boats=Yongwang?(f?.Boats??0):0,
                forces=f?.Tumu==true?f.SavedCount:0,emperor=f?.EmperorSaved==true,orders=order,merit=Merit,
                survived=f!=null && (Yian?f.HuanSurvived:Tumu?f.ZhangLife>0:Wujiang?!f.XiangFell:f.LiSaved),
                withdraw=f?.Withdrew==true,boat=Yiling && WaterChosen,shop=Yiling && passedFu,prefix=HistoryLength,
                prize=dead?0:EarnedTian & ~(TianUnlocks | earnedBeforeAct)};
            if(Jieting && f?.HeldSummit==true) {
                if(LostItem.HasValue) a.lost=Battle.TreasureTitles[(int)LostItem.Value];
                if(LostCard.HasValue) a.lost+=(a.lost==null?"":"、")+Battle.Cards[(int)LostCard.Value].Name;
            }
            return a;
        }
        int earnedBeforeAct;
        void ArchiveChapter()
        {
            if(Past.Count!=0 && Past[Past.Count-1].act==Act) return;
            var a=ReadOutcome();
            if(a==null || a.ending<0) return;
            Past.Add(a);
            earnedBeforeAct=EarnedTian;
        }

        internal static readonly RoadKind[] EchoKinds={RoadKind.Zhao,RoadKind.Letter,RoadKind.Lost,RoadKind.Riders,
            RoadKind.Ferry,RoadKind.Bridge,RoadKind.Jiangdong,RoadKind.EmptySeat,RoadKind.PoetDream,RoadKind.RiverLights,
            RoadKind.Baidi,RoadKind.Rearguard,RoadKind.Memorial,RoadKind.Raven};
        internal static int EchoOf(Annal a)
        {
            if(a==null || a.ending<0) return 0;
            switch(a.chapter) {
                case 0:return a.ending==1?1:a.ending==0?2:0;
                case 1:return a.survived?14:0;
                case 6:return a.ending==0 && !string.IsNullOrEmpty(a.lost)?3:0;
                case 3:return a.ending==0?4:0;
                case 4:return a.ending==1?5:0;
                case 7:return a.ending==2?6:0;
                case 2:return a.ending==1?7:8;
                case 8:return a.boats==Battle.FerryCount?9:a.boats>0?10:0;
                case 5:return a.ending==2 || a.ending==4?11:(a.flags&(1<<(int)YilingTeam.Fu))==0?12:0;
                case 9:return a.ending==1?13:0;
            }
            return 0;
        }
        void ArchiveVisit(RoadKind kind,string decision,string result)
        {
            int id=System.Array.IndexOf(EchoKinds,kind)+1;
            if(id==0) return;
            if(kind==RoadKind.Memorial) { MemorialChoice=decision; MemorialResult=result; return; }
            foreach(var a in Past) if(EchoOf(a)==id) {
                a.echo=id; a.choice=decision; a.result=result;
                return;
            }
        }
    }
}

namespace Shachang
{
    // SC94. All choices use the existing T/S, J, H and C replay channels.
    public sealed partial class Campaign
    {
        internal int Relief { get; private set; }
        internal bool CutSupply { get; private set; }
        internal bool Deadline { get; private set; }
        internal bool FanOrder => Relics && Jieting && !Council && SupportedMaSu==true && Owns(Treasure.FeatherFan);
        internal bool HasThirdOrder => Relics && (Changping && Owns(Treasure.Sunzi) || NorthernExpedition && Owns(Treasure.JadeSeal));
        int DecisionCount => FanOrder ? 4 : HasThirdOrder || Bitiguan || Tumu || Yian || Mobei ? 3 : 2;
        internal static readonly string[] FanLabels={"送水上山","绕后夹击","先运辎重","先运兵书"};
        internal static readonly string[] FanDetails={
            "起手加「王平送水」 · 0 粮，粮草 +2，固定防御 +30",
            "起手加「两面夹击」 · 0 粮，本回合解除断水减攻，抽1张牌",
            "撤离保住宝物，卡牌照常损失","撤离保住卡牌，宝物照常损失"
        };
        internal string OrderBlocked(int choice)
        {
            if(FanOrder) {
                if(choice==3 && LosableCount==0) return "没有会失去的宝物";
                if(choice==4 && !deck.Exists(c=>!Battle.IsStarter(c))) return "没有会失去的卡牌";
            }
            if(HasThirdOrder && choice==3 && balance<(Changping?100:80)) return $"军功还差 {(Changping?100:80)-balance}";
            return null;
        }

        int skipsPaid;
        bool bookAtStart, trainedTwice, yinfuSpent;
        internal bool ExtraTraining { get; private set; }
        string trainingResult;
        internal bool SkipBonus => bookAtStart && skipsPaid<5 && CardRewards.Count>0 &&
            (Current==Room.Skirmish || Current==Room.Elite) && Fight?.State==Phase.Held;
        internal bool ravenGuard, WellWater;
        Treasure? oath;
        bool PrepareOath()
        {
            if(!Relics || Current!=Room.Elite || Fight?.State!=Phase.Held || Map.At(Row,path[Row])!=Room.Mystery ||
               roadVisits[(int)RoadKind.Oath]>0) return false;
            var candidates=new List<Treasure>();
            for(var t=Treasure.BurnBoats;t<=Treasure.MeritSeal;t++) {
                if(!ItemUnlocked(t) || Owns(t) || (t==Treasure.LoneMarch && !CavalryArts) ||
                    (t==Treasure.LastStandFlag && HealthLimit<=20)) continue;
                candidates.Add(t);
            }
            if(candidates.Count==0) return false;
            oath=candidates[random.Next(candidates.Count)];
            return true;
        }

        // Slot IDs follow permanent deck edits. Battle copies carry their own mark through shuffles.
        sealed class OpeningOrder { internal int slot, battles; internal bool yinfu; }
        readonly List<OpeningOrder> orders=new List<OpeningOrder>();
        internal bool HasOpeningOrders => orders.Count!=0;
        internal bool OrderedSlot(int slot) => orders.Exists(o=>o.slot==slot);
        internal bool ActiveOrder(int slot) {
            if(orders.Count==0) return false;
            int n=InnateCount;
            foreach(var o in orders) {
                if(IsInnate(o.slot)) continue;
                if(++n>InnateLimit) break;
                if(o.slot==slot) return true;
            }
            return false;
        }
        bool CanOrder {
            get {
                int occupied=InnateCount;
                foreach(var order in orders) if(!IsInnate(order.slot)) occupied++;
                return occupied<InnateLimit && deck.Count>occupied;
            }
        }
        void AfterRemoval()
        {
            if(yinfuSpent || !Owns(Treasure.Yinfu)) return;
            yinfuSpent=true;
            if(!CanOrder) {
                NextArmor+=10;
                EventText+="\n太公阴符 · 无可指定的牌，下战固定防御 +10";
                return;
            }
            trainingResult=EventText;
            EventText=null;
            OpenVisit(RoadKind.Designate);
        }

        internal sealed partial class RoadVisit
        {
            void Oath()
            {
                var t=run.oath.Value;
                Page("军中立誓","将士们围在缴来的军资旁，等你发话。\n今日若立下这道军令，往后的仗都要照此行事。");
                Find=t;
                string effect=t==Treasure.LastStandFlag ? $"本局游戏生命上限 {run.HealthLimit} → {run.HealthLimit-20}，失宝不返还" :
                    t==Treasure.LoneMarch ? "禁召普通部队，剧情友军除外" : run.TreasureFull?"需替换一件旧宝物":"接受宝物及其代价，本局游戏不可上缴";
                Add("立誓收下",effect,()=>{
                    if(t==Treasure.LastStandFlag) {
                        run.limitLost+=20;
                        run.marchHealth=System.Math.Min(run.marchHealth,run.HealthLimit);
                    }
                    End(Receive(t)+"\n"+Battle.TreasureEffect(t,run.RulesVersion)+(run.LimitedTreasures?"\n【永久】不可丢弃，不可上缴。":""));
                });
                Add("放弃","放弃这件宝物，保留已结算的战果",()=>End("收兵整队，继续行军。"));
            }
            void Well()
            {
                Page("荒院","荒院里有一口井。士卒放下最后一只木桶，\n绳子一紧，怎么也提不动了。");
                Add("沿井壁下去",$"失去 10 生命 · {run.Health} → {run.Health-10}",()=>{
                    run.marchHealth-=10;
                    Page("井下","木桶解开了，水下的井壁却塌了个洞。\n冷水涌了出来。\n「{玩家}，水够了！拉您上来？」");
                    Add("拉我上去","带水归队，下战首回合粮草 +1",()=>{
                        run.WellWater=true;
                        End("装满水囊，继续行军。\n下战首回合粮草 +1");
                    });
                    Add("潜进洞里",$"再失去 15 生命 · {run.Health} → {run.Health-15}",()=>{
                        run.marchHealth-=15;
                        Title="井中得玺";
                        End("你从淤泥里捞出漆匣。井口火光冲天，\n赤帻汉子俯身拉你。「孙将军，洛阳起火了！」\n醒来手中一方缺角白玉，金补其隅。\n受命于天，既寿永昌。\n"+Receive(Treasure.JadeSeal));
                    },Life(15));
                },Life(10));
                Leave("继续赶路");
            }
            void Raven()
            {
                Origin="前缘 · 宜安救下桓齮";
                Page("隔世回哨","远处有人应了三声短哨。老骑卒道，\n「{玩家}，祖上传下这三声。听见了，便有人要从死地里出来。」");
                Add("派作前哨","指定一张牌，接下来两战获得【天生-临时】",
                    ()=>ChooseStarter(true),run.CanOrder?null:"无可指定的起手位");
                Add("留守中军","下战开场固定防御 +40，该战黑鸦哨不发动半血奇袭",()=>{
                    run.ravenGuard=true;
                    End("旧骑护卫中军。下战固定防御 +40，黑骑停袭一战。");
                },run.Owns(Treasure.RavenWhistle)?null:"未持有黑鸦哨");
                Leave("让他们回家");
            }
            void ChooseStarter(bool scout)
            {
                Page(scout?"派作前哨":"太公阴符",(scout?"接下来两战":"下一战")+"指定一张牌获得【天生-临时】\n占用正常起手位，战后移除词条");
                Picking=true;
                Confirmation="指定";
                removalOrder=run.DeckDisplayOrder();
                for(int i=0;i<run.deck.Count;i++) {
                    int index=i;
                    Card card=run.deck[index];
                    Add(Name(card),CardPrompt(index,false),()=>{
                        run.orders.Add(new OpeningOrder { slot=index, battles=scout?2:1, yinfu=!scout });
                        End("「"+Name(card)+"」"+(scout?"接下来两战":"下战")+"获得【天生-临时】");
                    },run.IsInnate(i) || run.OrderedSlot(i)?"已指定":null,card:card,innate:run.IsInnate(i),retained:run.IsRetained(i));
                }
                if(scout) Back();
                else Add("放弃","本关不再触发，将保留本次删牌结果",()=>End(run.trainingResult));
            }
        }
    }
}
