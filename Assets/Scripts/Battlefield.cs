using System.Collections.Generic;
using UnityEngine;

namespace Shachang
{
    internal sealed class Battlefield : MonoBehaviour
    {
        const int Layer=31;
        public const float Contact=.83f, Duration=1.98f;
        public bool Moving { get; private set; }
        public bool EnemyTurn { get; private set; }
        public float TimeInAction { get; private set; }
        public float ImpactAge => Moving ? TimeInAction-Contact : -1;
        public RenderTexture Image => eye.targetTexture;
        // Reserve headroom for overhead plates even on a 16:9 phone.
        float Extra => fieldHeight-640;
        internal float PlayerY => (613+.85f*Extra)/fieldHeight;
        float RiderY => (479+.59f*Extra)/fieldHeight;
        float WingY => (528+.73f*Extra)/fieldHeight;
        internal float EnemyLine => (329+.28f*Extra)/fieldHeight;
        const float FormSeconds=.44f;
        const float RideSeconds=1.15f;
        internal const float RideContact=.48f;
        internal const int SquadSize=6;
        // Lock the point of contact before damage can remove the front rider.
        public float TargetY { get; private set; }
        public float TargetX { get; private set; }
        public Vector2 EnemyFeet(Slot slot)
        {
            switch(slot) {
                case Slot.Left: return new Vector2(141,226+.24f*Extra);
                case Slot.Right: return new Vector2(579,226+.24f*Extra);
                case Slot.Boss: return new Vector2(360,164+.12f*Extra);
                default: return new Vector2(360,EnemyLine*fieldHeight);
            }
        }
        public float AdvanceFraction => Progress(TimeInAction);
        internal Vector2 PlayerFeet => player.Feet;
        internal int VisibleAllies => troops.FindAll(f=>!f.Red && f.Scale>0).Count;
        internal float UnitScale => Mathf.Clamp(.85f+Extra*.00087f,.85f,1.06f);

        enum Rank { Center, Wing, General, Cavalry }
        sealed class Fighter
        {
            public Rank Rank;
            public Slot Unit;
            public bool Red, Mirrored;
            public float X, Y, Delay, Beat, Scale, Flash;
            public int File, Member;
            public Vector2 Feet;
            public TroopMesh.Frame Frame;
        }

        // One battle unit and one label per squad. Only the renderer expands it
        // into two staggered ranks of mounted soldiers.
        readonly List<Fighter> troops=new List<Fighter>(22+Battle.FormationSize*SquadSize);
        readonly Vector2[] squadFeet=new Vector2[Battle.FormationSize];
        internal Vector2 SquadFeet(int file) => squadFeet[file];
        // Home positions drive movement. Labels use the actual pose, including
        // the charge, staggered infantry steps, recoil and return.
        readonly Vector2[] enemyPositions=new Vector2[4];
        readonly Vector2[] squadPositions=new Vector2[Battle.FormationSize];
        readonly float[] squadTravel=new float[Battle.FormationSize];
        internal Vector2 EnemyPosition(Slot slot) => enemyPositions[(int)slot];
        internal Vector2 SquadPosition(int file) => squadPositions[file];
        internal float SquadTravel(int file) => squadTravel[file];
        static readonly int[] RunCycle={1,2,3,2};
        static readonly int[] IdleCycle={0,1,2,1};
        Fighter player;
        Battle battle;
        // Bars and sprites share the pre-hit lineup until lost HP drains.
        internal readonly List<Rider> HitSquads=new List<Rider>(Battle.FormationSize);
        internal IReadOnlyList<Rider> Squads => HitSquads.Count>0?HitSquads:battle?.Riders;
        readonly bool[] attacking=new bool[4];
        Slot aimed;
        Card? attack;
        float riderTime;
        public bool Riding => riderTime>0;
        public bool Withdrawing => !Riding && !holdLine && wingAdvance>0;
        static float RiderX(int file) => file==0?360:file==1?179:541;
        Camera eye;
        TroopMesh sprites;
        float clock, fieldHeight, brace, wingAdvance;
        bool delivered, holdLine;
        const float FallDuration=1.02f;
        readonly float[] fallStart=new float[4];
        public bool Falling {
            get {
                foreach(float start in fallStart)
                    if(start<float.PositiveInfinity && clock-start<FallDuration) return true;
                return false;
            }
        }
        internal bool ShowingDefeat(Slot slot) {
            float age=clock-fallStart[(int)slot];
            return age>=0 && age<FallDuration;
        }

        void ScheduleDefeats(float delay)
        {
            foreach(var enemy in battle.Enemies) {
                int id=(int)enemy.Slot;
                if(!enemy.Alive && float.IsPositiveInfinity(fallStart[id])) fallStart[id]=clock+delay;
            }
        }

        public void Setup(Camera main)
        {
            main.cullingMask &= ~(1<<Layer);
            eye=new GameObject("Formation camera").AddComponent<Camera>();
            eye.transform.SetParent(transform,false);
            eye.orthographic=true;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=Color.clear;
            eye.cullingMask=1<<Layer;
            eye.depth=main.depth-1;
            eye.allowHDR=false;
            eye.allowMSAA=false;
            gameObject.layer=Layer;
            AddEnemyGroup(Slot.Center,Rank.Center,4,2);
            AddEnemyGroup(Slot.Left,Rank.Wing,3,2);
            AddEnemyGroup(Slot.Right,Rank.Wing,3,2);
            AddEnemyGroup(Slot.Boss,Rank.General,1,1);
            player=new Fighter { Rank=Rank.General, X=360 };
            troops.Add(player);
            for(int file=0;file<Battle.FormationSize;file++)
                for(int member=0;member<SquadSize;member++)
                    troops.Add(new Fighter { Rank=Rank.Cavalry, File=file, Member=member });
            sprites=new TroopMesh(gameObject,troops.Count);
            Resize(700);
        }

        public void Resize(float h)
        {
            int pixels=Mathf.RoundToInt(h);
            if(eye.targetTexture && eye.targetTexture.height==pixels) return;
            ReleaseImage();
            fieldHeight=pixels;
            eye.targetTexture=new RenderTexture(720,pixels,0,RenderTextureFormat.ARGB32)
                {name="Jieting troops",useMipMap=false};
            eye.aspect=720f/pixels;
            eye.orthographicSize=pixels*.5f;
            eye.transform.localPosition=new Vector3(360,-pixels*.5f,-10);
            Pose();
        }

        void ReleaseImage()
        {
            var old=eye.targetTexture;
            if(!old) return;
            eye.targetTexture=null;
            old.Release();
            Destroy(old);
        }

        void OnDestroy()
        {
            if(eye) ReleaseImage();
            sprites?.Release();
        }

        void AddEnemyGroup(Slot slot,Rank rank,int columns,int rows)
        {
            for(int row=0;row<rows;row++) for(int file=0;file<columns;file++) {
                float spacing=rank==Rank.Center?39:43;
                var f=new Fighter {
                    Red=true, Rank=rank, File=file, Unit=slot,
                    X=(file-(columns-1)*.5f)*spacing+row*8,
                    Y=-row*29,
                    Beat=troops.Count*1.73f, Delay=row*.05f+Mathf.Abs(file-1)*.012f,
                    Mirrored=slot==Slot.Right
                };
                troops.Add(f);
            }
        }

        public void ResetFormation(Battle game)
        {
            battle=game;
            HitSquads.Clear();
            riderTime=0;
            Moving=holdLine=false;
            for(int i=0;i<fallStart.Length;i++) fallStart[i]=float.PositiveInfinity;
            wingAdvance=brace=TimeInAction=0;
            Pose();
        }

        // Expiring guard at impact does not release the line. The next turn
        // decides where the surviving wings go after any opening attack.
        public void BeginTurn(bool guarding,bool openingAttack)
        {
            holdLine=guarding;
            riderTime=openingAttack ? RideSeconds : 0;
            if(openingAttack) ScheduleDefeats(RideContact);
            if(!holdLine && Squads.Count<2) wingAdvance=0;
        }

        public void March(bool enemy, Card? card=null)
        {
            attack=card;
            EnemyTurn=enemy;
            aimed=battle.PendingTarget?.Slot ?? Slot.Center;
            foreach(var unit in battle.Enemies) attacking[(int)unit.Slot]=unit.Attacking;
            TargetX=enemy ? 360 : EnemyFeet(aimed).x;
            TargetY=enemy ? (Squads.Count>0 ? RiderY : PlayerY) - 74*UnitScale/fieldHeight
                : EnemyFeet(aimed).y/fieldHeight;
            TimeInAction=0;
            Moving=true;
            delivered=false;
        }

        public void Defend()
        {
            holdLine=true;
            brace=.60f;
        }

        public void ShowImpact()
        {
            ScheduleDefeats(0);
            Pose();
        }

        // Resolve once on crossing the contact frame, even with variable frame times.
        public bool Step(float dt)
        {
            clock+=dt;
            // Only the part of this frame after the cavalry ride may move the line.
            float formationTime=Mathf.Max(0,dt-riderTime);
            riderTime=Mathf.Max(0,riderTime-dt);
            wingAdvance=Mathf.MoveTowards(wingAdvance,holdLine?1:0,formationTime/FormSeconds);
            brace=Mathf.Max(0,brace-dt);
            if(Moving) TimeInAction+=dt;
            bool contact=Moving && !delivered && TimeInAction>=Contact;
            if(contact) delivered=true;
            if(TimeInAction>=Duration) Moving=false;
            Pose();
            return contact;
        }

        static float Progress(float t)
        {
            return Mathf.SmoothStep(0,1,t/.79f)-Mathf.SmoothStep(0,1,(t-1.1f)/.76f);
        }

        static int Footstep(float distance,float offset)
        {
            // Pace follows distance rather than elapsed frames, also on tall screens.
            return RunCycle[Mathf.FloorToInt(distance/17f+offset)%RunCycle.Length];
        }

        int FlankPose(Fighter f)
        {
            if(Moving && EnemyTurn && attacking[(int)f.Unit]) {
                float signal=Mathf.Min(TimeInAction-f.Delay,Duration-TimeInAction+f.Delay);
                return Mathf.Clamp(Mathf.FloorToInt(signal*5),0,3);
            }
            return Mathf.Sin(clock*1.4f+f.Beat)>.70f?1:0;
        }

        void CenterPose(Fighter f)
        {
            float t=TimeInAction-f.Delay;
            float age=t-Contact;
            int pose=0;
            bool returning=false;
            if(Moving && EnemyTurn && attacking[(int)f.Unit]) {
                float distance=fieldHeight*(TargetY-EnemyLine);
                float progress=Progress(t);
                float lunge=Mathf.Clamp01(1-Mathf.Abs(age)/.13f);
                f.Feet.y+=progress*distance+10*lunge;
                if(t>=.03f && t<.69f) {
                    pose=Footstep(progress*distance,f.Beat);
                } else if(t>=.69f && t<1.04f) {
                    pose=4;
                } else if(t>=1.04f && t<1.90f) {
                    returning=true;
                    if(t>1.12f && t<1.79f) pose=Footstep((1-progress)*distance,f.Beat);
                }
            } else if(Moving && !EnemyTurn && aimed==f.Unit && age>=0) {
                float recoil=Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.39f));
                f.Feet.y-=recoil*12;
                f.Flash=Mathf.Clamp01(1-age/.16f);
                if(age<.28f) pose=5;
            }
            f.Frame=TroopMesh.Infantry(true,returning,pose);
        }

        void GeneralPose(Fighter f)
        {
            float phase=clock*3.1f+f.Beat;
            if(f==player) {
                if(Moving && !EnemyTurn && attack!=Card.Elite) {
                    float t=AdvanceFraction;
                    float stride=t*(fieldHeight*(PlayerY-TargetY)-98*UnitScale);
                    float lunge=Mathf.Clamp01(1-Mathf.Abs(ImpactAge)/.13f);
                    phase+=stride/24;
                    f.Feet.y-=stride+10*lunge+5*Mathf.Abs(Mathf.Sin(stride/16))*t;
                    // Leave a lane for the summoned cavalry during a joint charge.
                    f.Feet.x=Mathf.Lerp(360,TargetX,t);
                    if(Squads.Count>0) {
                        float bend=TargetX>360?1:-1;
                        float lane=attack==Card.MassCharge ? Mathf.SmoothStep(0,1,t/.42f) : Mathf.Sin(Mathf.PI*t);
                        f.Feet.x+=bend*88*lane;
                    }
                } else if(Moving && EnemyTurn && ImpactAge>=0 && TargetY>RiderY) {
                    f.Feet.y+=14*Mathf.Sin(Mathf.PI*Mathf.Clamp01(ImpactAge/.36f));
                    f.Flash=Mathf.Clamp01(1-ImpactAge/.18f);
                } else if(brace>0) {
                    f.Feet.y-=8*Mathf.Sin(brace/.6f*Mathf.PI);
                    f.Flash=brace/.6f;
                }
            }
            f.Frame=TroopMesh.Rider(f.Red,IdleCycle[Mathf.FloorToInt(phase)%4]);
        }

        void PositionSquads()
        {
            for(int file=0;file<squadFeet.Length;file++) {
                float line=file==0 ? RiderY : Mathf.SmoothStep(WingY,RiderY,wingAdvance);
                squadFeet[file]=new Vector2(RiderX(file),line*fieldHeight);
                squadPositions[file]=squadFeet[file];
                squadTravel[file]=0;
            }
        }

        void CavalryPose(Fighter f)
        {
            if(Squads==null || f.File>=Squads.Count) { f.Scale=0; return; }
            bool elite=Squads[f.File].Elite;
            int column=f.Member%3-1, row=f.Member/3;
            float scale=UnitScale;
            f.Scale=scale*.745f;
            f.Feet=squadFeet[f.File];
            float phase=(f.Member*3+f.File)%5*.2f;
            int frame=0;
            if(f.File!=0 && wingAdvance>0 && wingAdvance<1)
                frame=1+((int)(wingAdvance*5+phase)%2);
            if((Riding && battle.OpeningTargets[f.File].HasValue) || (Moving && !EnemyTurn &&
                (attack==Card.MassCharge || (attack==Card.Elite && elite)))) {
                float t=(Riding ? RideSeconds-riderTime : TimeInAction)-row*.045f-phase*.025f;
                float travel=Riding ? Mathf.SmoothStep(0,1,t/.45f)-Mathf.SmoothStep(0,1,(t-.64f)/.44f)
                    : Progress(t);
                if(travel>0) frame=travel>.94f ? 3 : 1+((int)(t*10+phase)%2);
                Slot slot=Riding ? battle.OpeningTargets[f.File].Value : aimed;
                Vector2 goal=EnemyFeet(slot);
                float offset=RiderX(f.File)-360;
                if(!Riding || slot!=(Slot)f.File) goal.x+=offset*.43f;
                goal.y+=98*scale+(f.File!=0 && !Riding ? 32 : 0);
                f.Feet=Vector2.Lerp(f.Feet,goal,travel);
                if(f.Member==1) {
                    squadPositions[f.File]=f.Feet;
                    squadTravel[f.File]=travel;
                }
            }
            f.Feet.x+=(column*41+(row==0?-5:5))*scale;
            f.Feet.y-=(row==0?40:0)*scale;
            f.Frame=TroopMesh.Cavalry(elite,frame);
        }

        void DefeatPose(Fighter f,float age)
        {
            // The group falls in short waves. Each frame has a ground pivot.
            float t=age-f.Delay;
            if(age>=FallDuration) { f.Scale=0; return; }
            int row=f.Rank==Rank.General ? 2 : f.Rank==Rank.Center ? 0 : 1;
            int frame=t<.13f ? 0 : t<.26f ? 1 : t<.41f ? 2 : 3;
            f.Frame=TroopMesh.Defeat(row,frame);
            f.Flash=Mathf.Clamp01(1-age/.14f);
            f.Feet.y-=Mathf.SmoothStep(0,12,t/.31f);
            f.Feet.x+=(f.Mirrored?-1:1)*Mathf.SmoothStep(0,9,t/.42f);
        }

        void Pose()
        {
            PositionSquads();
            player.Y=PlayerY;
            foreach(var f in troops) {
                f.Feet=new Vector2(f.X,f.Y*fieldHeight);
                f.Scale=UnitScale;
                f.Flash=0;
                if(f.Red) {
                    f.Feet=EnemyFeet(f.Unit)+new Vector2(f.X,f.Y)*UnitScale;
                    if(battle!=null && !battle.Enemies[(int)f.Unit].Alive && clock>=fallStart[(int)f.Unit]) {
                        DefeatPose(f,clock-fallStart[(int)f.Unit]);
                        continue;
                    }
                    if(f.Rank!=Rank.Center && Moving) {
                        if(EnemyTurn && attacking[(int)f.Unit]) {
                            // Wings converge from either side. The protected boss commands from behind.
                            float advance=AdvanceFraction;
                            if(f.Unit==Slot.Boss && battle.Center.Alive)
                                f.Feet.y+=advance*5;
                            else {
                                float x=f.Unit==Slot.Boss ? 360 : f.Unit==Slot.Left ? 170 : 550;
                                f.Feet.x=Mathf.Lerp(f.Feet.x,x+f.X*UnitScale,advance);
                                f.Feet.y=Mathf.Lerp(f.Feet.y,fieldHeight*TargetY+f.Y*UnitScale,advance);
                            }
                        } else if(!EnemyTurn && aimed==f.Unit && ImpactAge>=0) {
                            f.Feet.y-=12*Mathf.Sin(Mathf.PI*Mathf.Clamp01(ImpactAge/.4f));
                            f.Flash=Mathf.Clamp01(1-ImpactAge/.16f);
                        }
                    }
                }
                switch(f.Rank) {
                    case Rank.General:
                        GeneralPose(f);
                        break;
                    case Rank.Cavalry:
                        CavalryPose(f);
                        break;
                    case Rank.Center:
                        CenterPose(f);
                        break;
                    default:
                        f.Frame=TroopMesh.Flank(2,FlankPose(f));
                        break;
                }
            }
            // Track the middle soldier of the leading rank, excluding his
            // fixed file offset. This works even while the mesh is depth-sorted.
            foreach(var f in troops)
                if(f.Red && f.Y==0 && (f.Rank==Rank.General || f.File==1))
                    enemyPositions[(int)f.Unit]=f.Feet-new Vector2(f.X*UnitScale,0);
            // Draw silhouettes on the ground first. Overlapping soldiers are
            // ordered by their current feet, including during the return run.
            troops.Sort(DepthOrder);
            foreach(var f in troops) sprites.Draw(f.Frame,f.Feet,f.Scale,f.Mirrored,true);
            sprites.Ring(player.Feet,63*UnitScale);
            foreach(var f in troops) sprites.Draw(f.Frame,f.Feet,f.Scale,f.Mirrored,false,f.Flash);
            sprites.Flush();
        }

        static int DepthOrder(Fighter a,Fighter b)
        {
            int order=a.Feet.y.CompareTo(b.Feet.y);
            return order!=0?order:a.Feet.x.CompareTo(b.Feet.x);
        }
    }
}
