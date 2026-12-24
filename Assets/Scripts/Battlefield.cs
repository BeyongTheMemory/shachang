using System.Collections.Generic;
using UnityEngine;

namespace Shachang
{
    internal sealed class Battlefield : MonoBehaviour
    {
        const int Layer=31;
        public const float Contact=.83f, Duration=1.98f;
        public bool Moving { get; private set; }
        internal Slot? Attacker { get; private set; }
        public bool EnemyTurn => Attacker.HasValue;
        // Quicker sorties for the ranks, full time for the general's axe poses.
        internal const float BladeInterval=.66f;
        int blades=1;
        internal bool MultiStrike => blades>1;
        internal bool AreaAttack => Moving && !EnemyTurn && Battle.IsAreaAttack(attack);
        internal bool ArrowRain => Moving && !EnemyTurn && Battle.IsVolley(attack);
        internal bool Shooting => ArrowRain || (Moving && !EnemyTurn && Battle.IsBowAttack(attack));
        int areaTargets;
        bool AimedAt(Slot slot) => AreaAttack ? (areaTargets & (1<<(int)slot))!=0 : aimed==slot;
        const float ArrowFlight=.32f;
        bool chargedShot;
        internal bool ChargedShot => Shooting && chargedShot && BladeIndex==0;
        internal bool Releasing => ChargedShot && ImpactAge>=-ArrowFlight;
        internal Vector2 BowShake {
            get {
                if(!ChargedShot || ImpactAge<0 || ImpactAge>.22f) return Vector2.zero;
                float kick=1-ImpactAge/.22f;
                return new Vector2(Mathf.Sin(ImpactAge*138)*5,Mathf.Cos(ImpactAge*112)*7)*kick;
            }
        }
        // Switch sides during the wind-up, without advancing the damage contact early.
        internal int BladeIndex => Mathf.Clamp(Mathf.FloorToInt((TimeInAction-Contact+(attack==Card.DoubleShot || attack==Card.Barrage || EnemyVolley ? .40f : .16f))/BladeInterval),0,blades-1);
        internal bool ReverseBlade => BladeIndex%2==1;
        internal float ActionSpeed => Summoning ? 1 : Buffing || MultiStrike ? 1.5f : !EnemyTurn || Attacker==Slot.Boss ? 1 : 2;
        float ActionDuration => Duration+(blades-1)*BladeInterval;
        internal float ReturnIn => (ActionDuration-TimeInAction)/ActionSpeed;
        public float TimeInAction { get; private set; }
        public float ImpactAge => Moving ? TimeInAction-Contact-BladeIndex*BladeInterval : -1;
        public RenderTexture Image => eye.targetTexture;
        // Reserve headroom for overhead plates even on a 16:9 phone.
        float Extra => fieldHeight-640;
        // Top edge of walkable ground, measured from the top of the arena.
        // Reserve space for the outer horses even after two retreats.
        internal float GroundStart => (battle?.Bitiguan==true ? 150 : battle?.ZhaoVanguard==true ? 154 : HasLianPo ? 204 : 190)+.12f*Extra;
        // Share the extra room between the two armies. The camp order strip
        // can reduce a short phone's arena below the usual 640 units.
        float Shortfall => Mathf.Max(0,-Extra);
        internal float PlayerY => (633+.85f*Extra-.13f*Shortfall)/fieldHeight;
        float BossLine => 216+.12f*Extra-.22f*Shortfall;
        float TrenchY => (529+.60f*Extra-.22f*Shortfall)/fieldHeight;
        float RiderY => Mathf.Min(TrenchY,PlayerY-(CommanderHeight+8)/fieldHeight);
        float MountedTargetY => RiderY-.4f*SoldierHeight(false)/fieldHeight;
        float WingY => (536+.73f*Extra-.09f*Shortfall)/fieldHeight;
        internal bool HasLianPo { get; private set; }
        // Reserve the whole plate above the tallest seated pose, including its border.
        // Keep the chair, the general and all his order frames on one fixed scale.
        internal const float PlateHeight=68, PlateBorder=3, FortPlateTop=6, FortGap=8;
        internal float LianPoScale => CommanderHeight/-TroopMesh.OrderAxe(0).Top;
        internal const float FloodContact=.83f, FloodDuration=1.6f;
        internal float FloodTime { get; private set; }=FloodDuration;
        internal bool ShowingFlood => FloodTime<FloodDuration;
        internal const float StrongholdDuration=1.5f;
        internal float StrongholdTime { get; private set; }=StrongholdDuration;
        internal bool ShowingStronghold => StrongholdTime<StrongholdDuration;
        internal int AxePose { get; private set; }
        internal int OrderPose { get; private set; }
        const float EntryDuration=.60f;
        readonly Dictionary<Rider,float> arrivals=new Dictionary<Rider,float>(Battle.FormationSize);
        readonly float[] entry=new float[Battle.FormationSize];
        internal float EntryRemaining(int file) => entry[file];
        internal bool Forest => battle!=null && (battle.WolfPack || battle.Boss.IsBeast);
        internal bool SingleUnits => battle!=null && (Forest || battle.Bandits || battle.Routed || battle.Marauders || battle.Rebels || battle.ThiefEncounter);
        internal bool Buffing { get; private set; }
        internal bool Preparing { get; private set; }
        internal bool Rumor { get; private set; }
        internal bool Stationary => Summoning || Buffing || Preparing || Rumor;
        internal int VisibleBandits => troops.FindAll(f=>battle.Bandits && (f.Frame.Sheet==TroopMesh.Sheet.QOutlaws || f.Frame.Sheet==TroopMesh.Sheet.EnemyHits) && f.Scale>0).Count;
        internal bool Summoning { get; private set; }
        internal int VisibleWolves => troops.FindAll(f=>battle.WolfPack && (f.Frame.Sheet==TroopMesh.Sheet.QWild || f.Frame.Sheet==TroopMesh.Sheet.EnemyHits) && f.Scale>0).Count;
        bool BossCharging => Moving && !Stationary && Attacker==Slot.Boss;
        bool Swinging => HasLianPo && BossCharging;
        internal float ChargeLane { get; private set; }
        float feintLane;
        bool PassingCenter => Moving && !EnemyTurn && aimed==Slot.Boss && battle.BypassCenter && battle.Center.Alive;
        internal float EnemyLine { get; private set; }
        const float FormSeconds=.44f;
        const float RideSeconds=1.15f;
        internal const float RideContact=.48f;
        internal const int SquadSize=6;
        // Lock the point of contact before damage can remove the front rider.
        public float TargetY { get; private set; }
        public float TargetX { get; private set; }
        // Lock the recipient before impact. An ally can fall or withdraw during resolution.
        bool hitsPlayerSide;
        public Vector2 EnemyFeet(Slot slot)
        {
            if(GunFormation && (slot==Slot.Left || slot==Slot.Right))
                return new Vector2(slot==Slot.Left?126:594,(slot==Slot.Left?269:319)+.25f*Extra);
            if(battle?.Routed==true) {
                // Keep the original spacing after one of a pair falls.
                int side=battle.Enemies[(int)Slot.Left].MaxHealth>0 ? -1 :
                    battle.Enemies[(int)Slot.Right].MaxHealth>0 ? 1 : 0;
                return new Vector2(360+(slot==Slot.Center?-side:side)*141,(slot==Slot.Center?314:284)+.27f*Extra);
            }
            if(battle?.ZhaoTroops==true) {
                float retreat=battle.Enemies[(int)slot].ChargeDistance*13;
                return new Vector2(slot==Slot.Left?141:slot==Slot.Right?579:360,
                    (slot==Slot.Center?352:254)+.27f*Extra-retreat);
            }
            switch(slot) {
                case Slot.Left: return new Vector2(141,(SingleUnits?253:252)+.24f*Extra);
                case Slot.Right: return new Vector2(579,(SingleUnits?253:252)+.24f*Extra);
                case Slot.Boss:
                    if(battle?.FinalBoss==true) return new Vector2(360,FinalFeet);
                    if(battle?.Rebels==true) return new Vector2(360,EnemyLine*fieldHeight);
                    if(battle?.Boss.IsBeast==true) return new Vector2(360,278+.27f*Extra);
                    return new Vector2(360,BossLine-(SingleUnits?10:0));
                default: return new Vector2(360,EnemyLine*fieldHeight);
            }
        }
        public float AdvanceFraction => Progress(MultiStrike ?
            TimeInAction-Mathf.Clamp(TimeInAction-Contact,0,(blades-1)*BladeInterval) : TimeInAction);
        internal Vector2 PlayerFeet => player.Feet;
        internal float PlayerTop => player.Feet.y+player.Frame.Top*player.Scale;
        internal bool FormationMatchesTiers {
            get {
                foreach(var f in troops) {
                    if(f.Scale<=0 || f.Red && (!HumanEnemy(f.Unit) || ShowingDefeat(f.Unit))) continue;
                    float actual=-f.Frame.Top*f.Scale;
                    if(f.Red && f.Rank==Rank.General && HasLianPo) {
                        if(!Mathf.Approximately(f.Scale,LianPoScale)) return false;
                        continue;
                    }
                    bool elite=f.Red ? EliteEnemy(f.Unit) : f.Elite;
                    float ratio=f.Rank==Rank.General ? 1 : elite ? .70f : .65f;
                    if(Mathf.Abs(actual-CommanderHeight*ratio)>.01f) return false;
                }
                return Mathf.Abs(AllySize-CommanderHeight*.8f)<.01f;
            }
        }
        internal bool CommandersLargest {
            get {
                float smallest=-player.Frame.Top*player.Scale, largest=battle.AllyPresent?AllySize:0;
                foreach(var f in troops) {
                    if(f.Scale<=0 || f==player || (f.Red && !battle.Enemies[(int)f.Unit].Alive)) continue;
                    float height=-f.Frame.Top*f.Scale;
                    if(f.Rank==Rank.General) smallest=Mathf.Min(smallest,height);
                    else largest=Mathf.Max(largest,height);
                }
                return smallest>largest;
            }
        }
        internal int ShieldBearersInPose(int pose) => troops.FindAll(f=>f.Rank==Rank.Cavalry && f.Scale>0 &&
            f.Frame.Sheet==TroopMesh.Sheet.Infantry && f.Frame.UV==TroopMesh.ShieldBearer(pose).UV).Count;
        internal int VisibleAllies => troops.FindAll(f=>!f.Red && f.Scale>0).Count;
        internal bool RidersFitFormation => !troops.Exists(f=>f.Rank==Rank.Cavalry && f.Scale>0 &&
            ((f.Frame.Sheet!=TroopMesh.Sheet.Squad && f.Frame.Sheet!=TroopMesh.Sheet.Infantry) ||
             Mathf.Abs(-f.Frame.Top*f.Scale-SoldierHeight(f.Elite))>.01f ||
             f.Feet.x+f.Frame.Left*f.Scale<0 ||
             f.Feet.x+(f.Frame.Left+f.Frame.Width)*f.Scale>720 ||
             f.Feet.y+f.Frame.Top*f.Scale<SquadFeet(f.File).y-SquadHeight(f.Elite)-1));
        internal float LianPoTop {
            get {
                var general=troops.Find(f=>f.Red && f.Unit==Slot.Boss && f.Y==0);
                return general.Feet.y+general.Frame.Top*general.Scale;
            }
        }
        internal bool EnemiesOnGround => !troops.Exists(f=>f.Red && f.Scale>0 && f.Feet.y<GroundStart);
        internal bool ChapterRanksVisible() {
            int shown=0;
            foreach(var f in troops) {
                if(!f.Red || f.Scale<=0) continue;
                if(!sprites.HasChapterFrame(battle,f.Unit,f.Frame)) return false;
                shown|=1<<(int)f.Unit;
            }
            foreach(var enemy in battle.Enemies)
                if(enemy.Alive && (shown & (1<<(int)enemy.Slot))==0) return false;
            return shown!=0;
        }
        internal int VisibleTowerGuards => troops.FindAll(f=>f.Red && f.Rank!=Rank.General && (f.Frame.Sheet==TroopMesh.Sheet.Chibi || f.Frame.Sheet==TroopMesh.Sheet.EnemyHits) && f.Scale>0).Count;
        internal float UnitScale => Mathf.Clamp(.85f+Extra*(Extra<0?.00135f:.00087f),.73f,1.06f);

        enum Rank { Center, Wing, General, Cavalry }
        sealed class Fighter
        {
            public Rank Rank;
            public Slot Unit;
            public bool Red, Mirrored, FlipPose, Elite;
            public float X, Y, Delay, Beat, Scale, Flash, StandingHeight;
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
        readonly Vector2[] squadStarts=new Vector2[Battle.FormationSize];
        readonly Vector2[] squadPositions=new Vector2[Battle.FormationSize];
        readonly float[] squadTravel=new float[Battle.FormationSize];
        internal Vector2 EnemyPosition(Slot slot) => enemyPositions[(int)slot];
        internal Vector2 SquadPosition(int file) => squadPositions[file];
        internal float SquadTravel(int file) => squadTravel[file];
        static readonly int[] RunCycle={1,2,3,2};
        Fighter player;
        Battle battle;
        // Bars and sprites share the pre-hit lineup until lost HP drains.
        internal readonly List<Rider> HitSquads=new List<Rider>(Battle.FormationSize);
        internal IReadOnlyList<Rider> Squads => HitSquads.Count>0?HitSquads:battle?.Riders;
        Slot aimed;
        Card? attack;
        float riderTime;
        public bool Riding => riderTime>0;
        internal float RideImpactAge => RideSeconds-riderTime-RideContact;
        public bool Withdrawing => !Riding && !holdLine && wingAdvance>0;
        static float FileX(int file) => file==0?360:file==1?123:597;
        float RiderX(int index) => FileX((battle?.Wujiang==true || battle?.Yiling==true) && index<HitSquads.Count && HitSquads[index].RiverFile>=0
            ? HitSquads[index].RiverFile : battle?.RiderFile(index) ?? index);
        internal Vector2 AllyFeet(BattleAlly ally) => new Vector2(
            FileX((int)(battle.RightAlly==ally ? Slot.Right : Slot.Left)),AllyLine);
        internal float FinalFeet => Mathf.Min(422,fieldHeight*.46f);
        // Reserved summon columns are in front. Story allies stand beside the hero.
        internal float AllyLine => PlayerY*fieldHeight;
        // One visible height per tier, independent of side, class, room and occupancy.
        // The same viewport must accommodate even the seated commander's raised axe.
        internal float CommanderHeight { get; private set; }
        internal float AllySize => CommanderHeight*.80f;
        internal float SoldierHeight(bool elite) => CommanderHeight*(elite?.70f:.65f);

        internal float EnemyHeight(Slot slot) => slot==Slot.Boss ? CommanderHeight : SoldierHeight(EliteEnemy(slot));
        internal bool HumanEnemy(Slot slot) => !Forest && !(battle.ThiefEncounter && slot==Slot.Center);

        bool EliteEnemy(Slot slot)
        {
            if(battle.Yiling || battle.Special==Encounter.Overseer || battle.Special==Encounter.FordAmbush)
                return slot==Slot.Center;
            if(battle.Yongwang) return slot==Slot.Center;
            if(battle.Wujiang) return slot==Slot.Center || battle.PursuersHere;
            if(slot==Slot.Center)
                return battle.Tumu || battle.Mobei || battle.Bitiguan ||
                    battle.Special==Encounter.Chieftain || battle.Special==Encounter.Samurai ||
                    battle.Special==Encounter.Armor;
            return battle.ZhangHe || battle.Tumu || battle.Special==Encounter.Tigers ||
                battle.Special==Encounter.Yanmen || battle.Special==Encounter.Yan ||
                battle.Special==Encounter.Armor;
        }

        // Frame.Top is relative to the artist's boot/hoof pivot. Do not stretch a
        // fallen frame back to standing height, or treat props and beasts as soldiers.
        void SizeFormation()
        {
            foreach(var f in troops) {
                if(f.Scale<=0 || f.Frame.Top>=0) continue;
                if(f.Red) {
                    if(!HumanEnemy(f.Unit)) continue;
                    if(f.Rank==Rank.General && HasLianPo) continue; // chair and weapon share one scale
                    if(ShowingDefeat(f.Unit)) {
                        // The hit cell has its own boot pivot. For prone cells
                        // preserve the last standing scale and the retreat fade.
                        float reference=f.Frame.Sheet==TroopMesh.Sheet.EnemyHits ? -f.Frame.Top :
                            Mathf.Max(f.StandingHeight,-f.Frame.Top);
                        f.Scale*=EnemyHeight(f.Unit)/(UnitScale*reference);
                        continue;
                    }
                    f.StandingHeight=-f.Frame.Top;
                }
                float height=f.Red ? EnemyHeight(f.Unit) : f==player ? CommanderHeight : SoldierHeight(f.Elite);
                f.Scale=height/-f.Frame.Top;
            }
        }

        float RankSpacing;
        internal float SquadHeight(bool elite) => RankSpacing*UnitScale+SoldierHeight(elite);
        internal bool CompactRiderPlate { get; private set; }
        internal float RiderLabelHeight => CompactRiderPlate ? 20 : 29;
        internal float RiderMeterOffset => CompactRiderPlate ? 12 : 18;
        internal bool CompactCenterPlate { get; private set; }
        void FitSquads()
        {
            float roomAboveSeat=BossLine-FortPlateTop-PlateHeight-FortGap;
            CommanderHeight=Mathf.Min(154*UnitScale,roomAboveSeat*TroopMesh.OrderAxe(0).Top/TroopMesh.OrderAxe(2).Top);
            // Reserve the same overhead space even before the first summon. Fit the
            // two staggered ranks first, then move the opposing center back as needed.
            float enemy=(SingleUnits && !battle.Leaderless?381:394)+.28f*Extra-.32f*Shortfall;
            float room=RiderY*fieldHeight-enemy-SoldierHeight(true);
            CompactRiderPlate=room-32*UnitScale<55;
            float overhead=RiderLabelHeight+RiderMeterOffset+3;
            RankSpacing=Mathf.Clamp((room-overhead)/UnitScale,14,32);
            float center=Mathf.Min(enemy,RiderY*fieldHeight-SquadHeight(true)-overhead);
            EnemyLine=center/fieldHeight;
            CompactCenterPlate=battle!=null && !SingleUnits && !battle.ZhaoTroops &&
                center-EnemyHeight(Slot.Center)-7*UnitScale-BossLine<PlateHeight+6;
        }
        Camera eye;
        TroopMesh sprites;
        float clock, fieldHeight, brace, wingAdvance, retreatTime, rallyTime;
        internal int HeroPose { get; private set; }
        int delivered, initialDistance;
        int counterBlade=-1;
        int dodgeBlade=-1;
        public void Dodge() => dodgeBlade=BladeIndex;
        float DodgeStep => Moving && EnemyTurn && BladeIndex==dodgeBlade && ImpactAge>=0 && ImpactAge<.46f ?
            Mathf.Sin(Mathf.PI*Mathf.Pow(ImpactAge/.46f,.62f)) : 0;

        public void CounterPush()
        {
            counterBlade=delivered-1;
            Pose();
        }
        float ShieldPush => EnemyTurn && counterBlade==BladeIndex && ImpactAge>0 && ImpactAge<.39f ?
            Mathf.Sin(Mathf.PI*ImpactAge/.39f) : 0;
        bool holdLine;
        const float FallDuration=1.02f;
        readonly float[] fallStart=new float[4];
        // Reactions belong to the recipient, not to the attacker's blade clock.
        // A combo may switch targets while the previous soldier is still recovering.
        struct Reaction
        {
            public float Age, Strength, Side;
            public float Duration => Strength<1 ? .16f : Strength>1 ? .32f : .23f;
        }
        readonly Reaction[] reactions=new Reaction[4];

        internal void LandHit(Enemy enemy,int damage,int blocked)
        {
            if(damage<=0 && blocked<=0) return;
            int id=(int)enemy.Slot;
            bool broken=blocked>0 && enemy.Guard==0;
            bool heavy=broken || damage>=3*battle.Scale ||
                damage>0 && Moving && !EnemyTurn && (Battle.IsCharge(attack) || ChargedShot);
            float strength=heavy ? 1.55f : damage>0 ? 1f : .48f;
            ref var hit=ref reactions[id];
            // Keep the strongest of several procs resolved at the same contact.
            if(hit.Age==0 && hit.Strength>=strength) return;
            float side=enemy.Slot==Slot.Left ? -1 : enemy.Slot==Slot.Right ? 1 : ReverseBlade ? -1 : 1;
            hit=new Reaction { Strength=strength, Side=side };
        }

        internal void DeferHit(Slot slot) => reactions[(int)slot]=default;

        internal float ReactionStrength(Slot slot)
        {
            var hit=reactions[(int)slot];
            return hit.Age<0 || hit.Age>=hit.Duration ? 0 : hit.Strength;
        }

        // Special ally cut-ins freeze the march and volley clocks, not the victim.
        internal void StepReactions(float dt,bool redraw=true)
        {
            for(int i=0;i<reactions.Length;i++) reactions[i].Age+=dt;
            if(redraw) Pose();
        }

        internal bool InHitPose(Slot slot) => ReactionStrength(slot)>0;

        internal bool ShowsHitFrame(Slot slot) => troops.Exists(f=>f.Red && f.Unit==slot &&
            f.Scale>0 && sprites.HasHitFrame(battle,slot,f.Frame));

        // Hand off to the first prone/retreat cell of the existing defeat sequence.
        // Units without a prone drawing keep the hit cell until they fade out.
        float HitBeforeDefeat(Slot slot)
        {
            if(battle.Bitiguan || battle.ZhaoTroops && battle.Special==Encounter.None ||
                slot==Slot.Boss && (battle.Tumu || battle.Tongguan)) return FallDuration;
            if(GunFormation || battle.ZhaoTroops) return .12f;
            if(battle.ScriptedEncounter || battle.Wujiang || HasLianPo && slot==Slot.Boss) return .14f;
            if(battle.Rebels) return .15f;
            if(battle.WolfPack) return .18f;
            if(battle.Boss.IsTiger) return .17f;
            if(battle.Boss.IsBear || battle.Routed) return .21f;
            if(battle.Marauders) return .19f;
            return SingleUnits ? .13f : .26f;
        }

        void React(Fighter f)
        {
            if(battle==null) return;
            int id=(int)f.Unit;
            var hit=reactions[id];
            if(hit.Strength==0 || battle.Enemies[id].Escaped) return;
            float lag=f.Rank==Rank.General || SingleUnits || GunFormation || battle.ZhaoTroops ? 0 : f.Delay;
            float age=hit.Age-lag, fall=clock-fallStart[id];
            float cut=fall>=0 ? HitBeforeDefeat(f.Unit) : hit.Duration;
            if(age<0 || (fall>=0 ? fall-lag : age)>=cut) return;

            f.Frame=sprites.Recoil(battle,f.Unit,hit.Strength>1 && age>=.13f);
            f.FlipPose=false;
            f.Flash=Mathf.Max(f.Flash,.68f*Mathf.Clamp01(1-age/.10f)*Mathf.Min(1,hit.Strength));
            if(HasLianPo && f.Unit==Slot.Boss || battle.Enemies[id].IsBarricade ||
                ShieldPush>0 && f.Unit==Attacker) return;
            // Move the whole figure, including its shadow. The drawing keeps its aspect ratio.
            float duration=Mathf.Min(hit.Duration,cut);
            float t=age/duration;
            float push=hit.Strength*Mathf.SmoothStep(.2f,1,t/.25f)*(1-Mathf.SmoothStep(0,1,(t-.3f)/.7f));
            float back=Mathf.Min(12*UnitScale*push,Mathf.Max(0,f.Feet.y-GroundStart));
            var shift=new Vector2(hit.Side*push*5*UnitScale,-back);
            f.Feet+=shift;
            if(SingleUnits || battle.ZhaoTroops && f.File==1 || GunFormation && f.File==0)
                enemyPositions[id]+=shift;
        }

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
                if(enemy.Alive && (battle.Tumu || battle.Wujiang || battle.ScriptedEncounter)) fallStart[id]=float.PositiveInfinity;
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
            FitSquads();
            eye.targetTexture=new RenderTexture(720,pixels,0,RenderTextureFormat.ARGB32)
                {name="Jieting troops",useMipMap=false};
            eye.aspect=720f/pixels;
            eye.orthographicSize=pixels*.5f;
            eye.transform.localPosition=new Vector3(360,-pixels*.5f,-10);
            if(battle!=null) Pose();
        }

        internal void RefreshSheets() => sprites.BindVisible();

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
            if(battle!=null) battle.HitLanded-=LandHit;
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
            if(battle!=null) battle.HitLanded-=LandHit;
            battle=game;
            battle.HitLanded+=LandHit;
            System.Array.Clear(reactions,0,reactions.Length);
            sprites.SetBattleSheets(game);
            HasLianPo=game.Boss.Name=="廉颇";
            FitSquads();
            StrongholdTime=StrongholdDuration;
            FloodTime=FloodDuration;
            AxePose=0;
            HitSquads.Clear();
            arrivals.Clear();
            OrderPose=0;
            riderTime=0;
            Moving=holdLine=false;
            Attacker=null;
            Rumor=Preparing=Summoning=Buffing=false;
            blades=1;
            for(int i=0;i<fallStart.Length;i++)
                fallStart[i]=game.Enemies[i].Alive ? float.PositiveInfinity : float.NegativeInfinity;
            wingAdvance=brace=retreatTime=rallyTime=TimeInAction=0;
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

        public void March(Slot? attacker,Card? card=null)
        {
            brace=retreatTime=0;
            attack=card;
            chargedShot=Battle.UsesPower(card) && battle.AtFullTension;
            dodgeBlade=-1;
            counterBlade=-1;
            areaTargets=0;
            if(Battle.IsAreaAttack(card))
                foreach(var enemy in battle.Enemies) if(enemy.Alive && (card!=Card.SweepCharge || enemy!=battle.Boss)) areaTargets|=1<<(int)enemy.Slot;
            Attacker=attacker;
            Enemy actor=attacker.HasValue ? battle.Enemies[(int)attacker.Value] : null;
            Summoning=actor?.Summoning==true;
            Buffing=actor?.Buffing==true || actor?.DrumReady==true;
            Preparing=actor?.Preparing==true || actor?.Supporting==true && !Buffing;
            Rumor=actor?.SpreadingRumor==true;
            initialDistance=actor?.ChargeDistance ?? 0;
            blades=card==Card.Barrage ? battle.ArrowsLeft : card==Card.DoubleShot ? 2 : (Battle.IsSwordAttack(card) || card==Card.SwordStorm) ? battle.PendingSwordHits :
                actor!=null && actor.Attacking && actor.Strikes==2 ? 2 : 1;
            aimed=battle.PendingTarget!=null ? battle.Recipient(battle.PendingTarget).Slot : Battle.IsAreaAttack(card) ? battle.FrontTarget.Slot : Slot.Center;
            int side=attacker==Slot.Left ? -1 : attacker==Slot.Right ? 1 : 0;
            bool mounted=battle.Riders.Count>0 && !battle.Executing;
            TargetX=EnemyTurn ? (mounted ? SquadFeet(0).x : 360)+side*86*UnitScale : EnemyFeet(aimed).x;
            if(actor?.IsRouted==true) TargetX=360+(EnemyFeet(actor.Slot).x-360)*.2f;
            TargetY=EnemyTurn ? (mounted ? MountedTargetY : PlayerY-74*UnitScale/fieldHeight)
                : EnemyFeet(aimed).y/fieldHeight;
            if(actor!=null && battle.Trenches>0 && actor.HitDamage>battle.Blockable(actor)) {
                TargetX=RiderX(Battle.FormationSize-battle.Trenches);
                TargetY=TrenchY-45*UnitScale/fieldHeight;
            }
            hitsPlayerSide=actor!=null && !actor.TargetsHuan && !actor.TargetsXiang && !actor.Diverted;
            if(actor?.TargetsHuan==true || actor?.TargetsXiang==true || actor?.Capturing==true) {
                Vector2 ally=AllyFeet(actor.TargetsXiang ? BattleAlly.Xiang : actor.TargetsHuan ? BattleAlly.Huan : BattleAlly.Emperor);
                TargetX=ally.x;
                TargetY=(ally.y-55*UnitScale)/fieldHeight;
            }
            TimeInAction=0;
            Moving=true;
            delivered=0;
        }

        internal void AimBarrage(Slot slot)
        {
            aimed=slot;
            var feet=EnemyFeet(aimed);
            TargetX=feet.x;
            TargetY=feet.y/fieldHeight;
        }

        internal void StopCombo()
        {
            if(delivered>0) blades=delivered;
        }

        public void Signal(Card card)
        {
            if(card==Card.FlankingRide || card==Card.Retreat || card==Card.Conceal || card==Card.QuickRetreat || card==Card.FallBackDraw) retreatTime=.78f;
            else if(card==Card.ChargeRecruit || card==Card.Enlist || card==Card.Cavalry || card==Card.ShieldSummon || card==Card.BloodRecruit || card==Card.ShieldReinforcements) {
                // Identity survives a full formation replacing the oldest squad.
                rallyTime=EntryDuration;
                int count=Mathf.Min(card==Card.ShieldReinforcements ? 2 : 1,battle.Riders.Count);
                for(int i=1;i<=count;i++) arrivals[battle.Riders[battle.Riders.Count-i]]=clock+EntryDuration;
                Pose();
            }
            else if(card==Card.Flood) FloodTime=0;
            else if(card==Card.Stronghold) {
                StrongholdTime=0;
                if(battle.Guard>0) Defend();
            }
        }

        public void Defend()
        {
            holdLine=true;
            brace=.60f;
        }

        internal void ScheduleSwordHit(Slot slot,float delay)
        {
            reactions[(int)slot].Age=-delay;
            if(!battle.Enemies[(int)slot].Alive) fallStart[(int)slot]=clock+delay;
        }

        public void ShowImpact()
        {
            ScheduleDefeats(0);
            Pose();
        }

        // A slow frame can cross both blades. Never lose or duplicate a contact.
        public int Step(float dt)
        {
            clock+=dt;
            StepReactions(dt,false);
            if(ShowingStronghold) StrongholdTime+=dt;
            if(ShowingFlood) FloodTime+=dt;
            // Only the part of this frame after the cavalry ride may move the line.
            float formationTime=Mathf.Max(0,dt-riderTime);
            float beforeContact=RideImpactAge;
            riderTime=Mathf.Max(0,riderTime-dt);
            if(beforeContact<0 && RideImpactAge>=0) {
                foreach(var enemy in battle.Enemies) {
                    int i=(int)enemy.Slot;
                    var contact=battle.RiderImpacts[i];
                    if(contact.Hits==0) continue;
                    LandHit(enemy,contact.Lost,contact.Blocked);
                    reactions[i].Age=beforeContact+dt;
                }
            }
            wingAdvance=Mathf.MoveTowards(wingAdvance,holdLine?1:0,formationTime/FormSeconds);
            brace=Mathf.Max(0,brace-dt);
            retreatTime=Mathf.Max(0,retreatTime-dt);
            rallyTime=Mathf.Max(0,rallyTime-dt);
            if(rallyTime==0 && arrivals.Count>0) arrivals.Clear();
            if(Moving) TimeInAction+=dt*ActionSpeed;
            // Keep the last impact in place until the next arrow starts flying.
            if(Moving && (attack==Card.Barrage || attack==Card.SwordStorm || attack==Card.LotusSong) && battle.PendingTarget!=null && BladeIndex>=delivered)
                AimBarrage(battle.Recipient(battle.PendingTarget).Slot);
            int previous=delivered;
            if(Moving && TimeInAction>=Contact) {
                while(delivered<blades && TimeInAction>=Contact+delivered*BladeInterval) delivered++;
                if(EnemyTurn && MultiStrike && previous==1 && battle.Riders.Count==0 && TargetY<RiderY) {
                    // Follow through to the hero if the first blade broke the cavalry line.
                    TargetY=Mathf.Lerp(MountedTargetY,PlayerY-74*UnitScale/fieldHeight,
                        Mathf.SmoothStep(0,1,(TimeInAction-Contact)/BladeInterval));
                }
            }
            if(TimeInAction>=ActionDuration) Moving=false;
            Pose();
            return delivered-previous;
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
            if(Moving && Attacker==f.Unit) {
                float signal=Mathf.Min(TimeInAction-f.Delay,Duration-TimeInAction+f.Delay);
                return Mathf.Clamp(Mathf.FloorToInt(signal*5),0,3);
            }
            return Mathf.Sin(clock*1.4f+f.Beat)>.70f?1:0;
        }

        void AdvanceWing(Fighter f,float progress)
        {
            // Keep to the flank until clear of the central rank.
            float bend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(TargetY<RiderY?.48f:.67f,1,progress));
            f.Feet.x+=(TargetX-EnemyFeet(f.Unit).x)*bend;
        }

        void InfantryPose(Fighter f)
        {
            // The shield wall marches in step on the fort stage.
            float t=HasLianPo ? TimeInAction : TimeInAction-f.Delay;
            float age=t-Contact;
            int pose=0;
            bool returning=false;
            if(Moving && Attacker==f.Unit) {
                float distance=f.Rank==Rank.Wing ? fieldHeight*TargetY-EnemyFeet(f.Unit).y : fieldHeight*(TargetY-EnemyLine);
                float progress=Progress(t);
                float lunge=Mathf.Clamp01(1-Mathf.Abs(age)/.13f);
                f.Feet.y+=progress*distance+10*lunge;
                if(f.Rank==Rank.Wing) AdvanceWing(f,progress);
                if(t>=.03f && t<.69f) {
                    pose=Footstep(progress*distance,f.Beat);
                } else if(t>=.69f && t<1.04f) {
                    pose=4;
                } else if(t>=1.04f && t<1.90f) {
                    returning=true;
                    if(t>1.12f && t<1.79f) pose=Footstep((1-progress)*distance,f.Beat);
                }
            }
            if(YieldLane(f,out float distanceMoved)) pose=Footstep(distanceMoved,f.Beat);
            if(battle?.Mobei==true) {
                f.Frame=TroopMesh.SteppeRider(returning?3:pose==4?2:pose>0?1:0);
                return;
            }
            if(!HasLianPo) {
                f.Frame=TroopMesh.Infantry(returning,pose);
                f.FlipPose=returning && pose==2;
                return;
            }
            f.Frame=returning ? TroopMesh.Withdraw : pose==4 ? TroopMesh.Sword : TroopMesh.Shield;
            if(returning || (pose>0 && pose<4))
                f.Feet.y-=Mathf.Round(5*Mathf.Abs(Mathf.Sin(t*15+f.Beat)));
            else if(Moving && Buffing && Mathf.Abs(age)<.41f)
                f.Feet.y-=6*Mathf.Cos(age*3.8f);
        }

        bool YieldLane(Fighter f,out float distanceMoved)
        {
            // Clear a lane before the commander crosses the center rank.
            // Against mounted targets the flank also needs room to turn in.
            if(feintLane>0) {
                float shift=f.Unit==Slot.Center ? 158 : f.Unit==Slot.Right ? 40 : 0;
                distanceMoved=shift*feintLane;
                f.Feet.x+=distanceMoved;
                return shift>0 && feintLane<1;
            }
            if(BossCharging) {
                float shift=f.Unit==Slot.Center ? 114 : f.Unit==Slot.Right ? 40 : -38;
                f.Feet.x+=shift*ChargeLane;
                distanceMoved=ChargeLane*Mathf.Abs(shift);
                return ChargeLane>0 && ChargeLane<1;
            } else if(Moving && f.Unit==Slot.Center && TargetY<RiderY &&
                (Attacker==Slot.Left || Attacker==Slot.Right)) {
                float shift=96*Mathf.SmoothStep(0,1,AdvanceFraction/.72f);
                f.Feet.x+=Attacker==Slot.Left ? shift : -shift;
                distanceMoved=shift;
                return shift>0 && shift<96;
            }
            distanceMoved=0;
            return false;
        }

        void LianPoPose(Fighter f)
        {
            AxePose=0;
            if(Swinging) {
                float t=TimeInAction;
                // The blade is to his right. Approach on the left and land it
                // on the front rank locked at the start of this attack.
                float advance=Mathf.SmoothStep(0,1,(t-.18f)/(Contact-.18f));
                float retreat=Mathf.SmoothStep(0,1,(t-1.10f)/.62f);
                float travel=advance-retreat;
                float distance=TargetY*fieldHeight-f.Feet.y;
                float strike=Mathf.SmoothStep(0,1,(t-Contact+.14f)/.14f)-Mathf.SmoothStep(0,1,(t-1.02f)/.14f);
                float rise=Mathf.SmoothStep(0,1,(t-.09f)/.10f)-Mathf.SmoothStep(0,1,(t-1.72f)/.10f);
                float sidestep=Mathf.SmoothStep(0,1,(t-.09f)/.26f)-Mathf.SmoothStep(0,1,(t-1.48f)/.33f);
                f.Feet.x+=Mathf.Lerp(-93,-76*UnitScale,strike)*sidestep;
                f.Feet.y+=Mathf.Lerp(16*UnitScale*rise,distance-26*UnitScale,travel)+26*UnitScale*strike;
                AxePose=t<.09f ? 1 : t<.19f ? 2 : t<.59f ? 3 :
                    t<Contact-.09f ? 4 : t<Contact ? 5 : t<1.09f ? 6 :
                    t<1.17f ? 7 : t<1.72f ? 3 : t<1.82f ? 2 : t<1.92f ? 1 : 0;
                if(AxePose==3) {
                    f.Frame=TroopMesh.Standing;
                    f.Feet.y-=Mathf.Round(7*Mathf.Abs(Mathf.Sin(t*14)));
                    return;
                }
            }
            // Seated poses contain the pelt. Leave an empty chair when he rises.
            if(Moving && Buffing && Attacker==Slot.Boss) {
                // Lift, hold, then strike the order at the same beat as ResolveContact.
                float t=TimeInAction;
                OrderPose=t<.12f ? 0 : t<.29f ? 1 : t<Contact-.14f ? 2 :
                    t<Contact ? 1 : t<Contact+.17f ? 3 : 0;
                f.Frame=TroopMesh.OrderAxe(OrderPose);
                return;
            }
            if(AxePose==0) {
                f.Frame=TroopMesh.OrderAxe(0);
                return;
            }
            f.Frame=AxePose<=1 ? TroopMesh.OrderAxe(3) : AxePose==6 ? TroopMesh.Chopping :
                AxePose==4 || AxePose==5 ? TroopMesh.Raising : TroopMesh.Standing;
        }

        void GeneralPose(Fighter f)
        {
            if(f.Red) {
                if(HasLianPo) LianPoPose(f);
                else {
                    bool charging=Moving && !Stationary && Attacker==f.Unit;
                    int stride=(int)(clock*8+f.Beat)%2;
                    int pose=charging ? (Mathf.Abs(ImpactAge)<.19f ? 2 : stride) : 0;
                    f.Frame=battle?.Mobei==true && charging && ImpactAge>.25f ? TroopMesh.KingReturn :
                        battle?.LiMu==true && charging && ImpactAge>.25f ? TroopMesh.LiMuReturn : TroopMesh.MountedEnemy(battle?.Boss.Name,pose);
                }
                return;
            }
            // Use the same reference for the travel path across all rider poses.
            f.Scale=CommanderHeight/-TroopMesh.Rider(0).Top;
            float evade=DodgeStep;
            if(evade>0) {
                f.Feet.x+=(Attacker==Slot.Right?-1:1)*evade*108*UnitScale;
                f.Feet.y-=evade*25*UnitScale;
                HeroPose=evade>.6f ? 2 : 1;
                f.Frame=TroopMesh.Swordsman(HeroPose);
                return;
            }
            HeroPose=(int)(clock*5)%4;
            if(Shooting) {
                HeroPose=ImpactAge<-.57f && !ChargedShot ? 1 : ImpactAge< -ArrowFlight ? 2 : ImpactAge<.26f ? 3 : 0;
                f.FlipPose=TargetX<360;
                f.Frame=TroopMesh.Archer(HeroPose);
                return;
            }
            if(Moving && !EnemyTurn && attack!=Card.Elite && !Battle.IsSquadOrder(attack) && attack!=Card.ShieldAdvance && attack!=Card.ShieldCrash) {
                float t=AdvanceFraction;
                float stride=t*(fieldHeight*(PlayerY-TargetY)-106*f.Scale);
                float reach=Mathf.Clamp01(1-Mathf.Abs(ImpactAge)/.15f);
                f.Feet.y-=stride+12*reach;
                // Keep the sword tip over the target while the body passes to either side.
                float offset=-67;
                if(Battle.SwordAction(attack)) {
                    int from=Mathf.Clamp(Mathf.FloorToInt((TimeInAction-Contact)/BladeInterval),0,blades-1);
                    float cross=from+1<blades ? Mathf.SmoothStep(0,1,(TimeInAction-Contact-from*BladeInterval-.17f)/.36f) : 0;
                    offset=(from%2==0 ? 1 : -1)*Mathf.Lerp(80,-80,cross);
                }
                f.Feet.x=Mathf.Lerp(360,TargetX+offset*f.Scale,t);
                if(Squads.Count>0) {
                    float bend=TargetX>360?1:-1;
                    float lane=attack==Card.MassCharge ? Mathf.SmoothStep(0,1,t/.42f) : Mathf.Sin(Mathf.PI*t);
                    f.Feet.x+=bend*88*lane;
                }
                // A barricade is fixed. Ride around it instead of moving the spikes.
                if(feintLane>0 && battle.Center.IsBarricade && Squads.Count==0)
                    f.Feet.x-=108*feintLane*Mathf.Sin(Mathf.PI*t);
                if(Battle.SwordAction(attack)) {
                    bool cutting=ImpactAge>=-.05f && ImpactAge<.23f;
                    HeroPose=cutting ? (ReverseBlade?4:3) :
                        t>.96f ? 2 : 1+(int)(TimeInAction*10)%2;
                    f.Frame=TroopMesh.Swordsman(HeroPose);
                    if(t<.96f) f.Feet.y-=Mathf.Abs(Mathf.Sin(TimeInAction*16))*6;
                    return;
                }
                if(battle.Shield) {
                    HeroPose=ImpactAge>=-.05f && ImpactAge<.23f ? (attack==Card.ShieldBash || attack==Card.GuardAssault || attack==Card.BreakRanks ? 4 : 3) : 1+(int)(TimeInAction*10)%2;
                    f.Frame=TroopMesh.Shieldman(HeroPose);
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(TimeInAction*16))*6;
                    return;
                }
                if(TimeInAction<.10f) HeroPose=8;
                else if(ImpactAge<-.19f) {
                    HeroPose=4+(int)(TimeInAction*14)%4;
                } else if(ImpactAge<0) HeroPose=8;
                else if(ImpactAge<.23f) HeroPose=9;
                else if(TimeInAction<1.95f) {
                    // Turn out through three-quarter and profile poses, then
                    // gallop toward the camera before facing the line again.
                    float back=TimeInAction-1.06f;
                    int cell=back<.18f ? 4+Mathf.Clamp((int)(back/.06f),0,2) :
                        back<.23f ? 7 : back<.68f ? (int)((back-.23f)*16)%4 :
                        6-Mathf.Clamp((int)((back-.68f)/.07f),0,2);
                    f.FlipPose=(TargetX>360) != (back>=.68f);
                    HeroPose=12+cell;
                }
            } else if(Moving && EnemyTurn && hitsPlayerSide && !Stationary && TargetY>RiderY) {
                if(ImpactAge>=0 && ImpactAge<.36f) {
                    HeroPose=10;
                    f.Feet.y+=16*Mathf.Sin(Mathf.PI*ImpactAge/.36f);
                    f.Flash=Mathf.Clamp01(1-ImpactAge/.18f);
                } else if(ImpactAge<0 && ImpactAge>-.34f) HeroPose=11;
            } else if(brace>0) {
                HeroPose=11;
                f.Feet.y-=10*Mathf.Sin(brace/.6f*Mathf.PI);
            } else if(retreatTime>0) {
                float u=1-retreatTime/.78f;
                HeroPose=12+(u<.25f ? 4+(int)(u*12) : u<.75f ? (int)(u*10)%4 : 6-(int)((u-.75f)*12));
                f.FlipPose=u>.75f;
                f.Feet.y+=20*Mathf.Sin(u*Mathf.PI);
                f.Feet.x+=45*Mathf.Sin(2*u*Mathf.PI);
            } else if(rallyTime>0 || Riding) HeroPose=8;
            if(battle?.Archer==true) {
                HeroPose=HeroPose==11 || HeroPose==10 || retreatTime>0 ? 4 :
                    battle.BowPower>=4 ? 2 : battle.BowPower>0 ? 1 : 0;
                f.FlipPose=false;
                f.Frame=TroopMesh.Archer(HeroPose);
                f.Feet.y-=Mathf.Round(2*Mathf.Sin(clock*4));
                return;
            }
            if(battle?.Infantry==true || battle?.Shield==true) {
                HeroPose=battle.Shield ? (HeroPose==11 || HeroPose==10 ? 4 : 0) : HeroPose==11 ? 2 : HeroPose==10 ? 1 : 0;
                if(battle.Shield && TargetY>RiderY && ShieldPush>0) {
                    HeroPose=4;
                    f.Feet.y-=36*UnitScale*ShieldPush;
                }
                f.Frame=battle.Shield ? TroopMesh.Shieldman(HeroPose) : TroopMesh.Swordsman(HeroPose);
                f.Feet.y-=Mathf.Round(2*Mathf.Sin(clock*4));
                return;
            }
            f.Frame=TroopMesh.Rider(HeroPose);
            if((HeroPose>=4 && HeroPose<8) || HeroPose>=12)
                f.Feet.y-=Mathf.Round(7*Mathf.Abs(Mathf.Sin(clock*14)));
        }

        void PositionSquads()
        {
            for(int file=0;file<squadFeet.Length;file++) {
                bool trench=battle!=null && file>=Battle.FormationSize-battle.Trenches;
                float line=trench ? TrenchY : RiderY;
                if((battle?.RiderFile(file) ?? file)!=0) line=Mathf.SmoothStep(WingY,line,wingAdvance);
                squadFeet[file]=new Vector2(RiderX(file),line*fieldHeight);
                entry[file]=Squads!=null && file<Squads.Count && arrivals.TryGetValue(Squads[file],out float end)
                    ? Mathf.Clamp01((end-clock)/EntryDuration) : 0;
                // Start the entire front rank below the screen, including raised spears.
                squadPositions[file]=squadFeet[file];
                squadPositions[file].y=Mathf.Lerp(squadFeet[file].y,fieldHeight+168*UnitScale,
                    entry[file]*entry[file]);
                squadStarts[file]=squadPositions[file];
                squadTravel[file]=0;
            }
        }

        void CavalryPose(Fighter f)
        {
            if(Squads==null || f.File>=Squads.Count) { f.Scale=0; return; }
            var squad=Squads[f.File];
            f.Elite=squad.Elite;
            bool comingBack=false;
            int column=f.Member%3-1, row=f.Member/3;
            float scale=UnitScale;
            float height=SoldierHeight(f.Elite);
            f.Feet=squadStarts[f.File];
            float phase=(f.Member*3+f.File)%5*.2f;
            int frame=0;
            if(f.File!=0 && wingAdvance>0 && wingAdvance<1)
                frame=1+((int)(wingAdvance*5+phase)%2);
            if((Riding && battle.OpeningTargets[f.File].HasValue) || (Moving && !EnemyTurn &&
                attack.HasValue && battle.RiderStrikes(squad,attack)>0)) {
                float t=(Riding ? RideSeconds-riderTime : TimeInAction)-row*.045f-phase*.025f;
                float travel=Riding ? Mathf.SmoothStep(0,1,t/.45f)-Mathf.SmoothStep(0,1,(t-.64f)/.44f)
                    : Progress(t);
                comingBack=travel>.01f && t>(Riding ? .62f : 1.08f);
                if(travel>0) frame=travel>.94f ? 3 : 1+((int)(t*10+phase)%2);
                Slot slot=Riding ? battle.OpeningTargets[f.File].Value : aimed;
                if(attack==Card.ShieldCrash && !Riding && AimedAt((Slot)battle.RiderFile(f.File)))
                    slot=(Slot)battle.RiderFile(f.File);
                Vector2 goal=EnemyFeet(slot);
                // When two files converge at the screen edge, tuck one behind the other.
                if((!Riding && attack!=Card.ShieldCrash) || slot!=(Slot)battle.RiderFile(f.File)) {
                    float flank=goal.x+(RiderX(f.File)-360)*.64f;
                    goal.x=Mathf.Clamp(flank,123,597);
                    goal.y+=Mathf.Abs(flank-goal.x)*.42f*scale;
                }
                // The front rank leads the pivot by one row on approach.
                goal.y+=(RankSpacing+(f.File!=0 && !Riding ? 20 : 0))*scale+(squad.Shield ? .57f : .34f)*height;
                f.Feet=Vector2.Lerp(f.Feet,goal,travel);
                if(feintLane>0 && battle.Center.IsBarricade)
                    f.Feet.x-=125*feintLane*Mathf.Sin(Mathf.PI*travel);
                if(f.Member==1) {
                    squadPositions[f.File]=f.Feet;
                    squadTravel[f.File]=travel;
                }
            }
            // Offset the ranks by half a file so the back three helmets stay visible.
            float spacing=Mathf.Min(61,height*.62f);
            f.Feet.x+=(column+(row==0?-.25f:.25f))*spacing;
            f.Feet.y-=(row==0?RankSpacing:0)*scale;
            bool joining=entry[f.File]>0;
            int stride=(int)(clock*12+phase*4)%4;
            bool struck=Moving && EnemyTurn && hitsPlayerSide && !Stationary && f.File==0 && TargetY<RiderY &&
                ImpactAge>=0 && ImpactAge<.25f;
            int pose=comingBack ? 6+stride/2 : struck ? 5 : frame==3 ? 4 : frame>0 || joining ? RunCycle[stride] : 0;
            if(squad.Shield) {
                bool shove=f.File==0 && TargetY<RiderY && ShieldPush>0;
                if(shove) f.Feet.y-=18*scale*ShieldPush;
                f.Frame=TroopMesh.ShieldBearer(shove && ImpactAge>.07f ? 3 : struck ? 4 : frame==3 && !comingBack ? 3 :
                    joining || frame>0 || comingBack ? 1+stride/2 : 0);
            } else f.Frame=TroopMesh.Cavalry(f.Elite,pose);
        }

        void AdvanceEnemy(Fighter f)
        {
            float advance=AdvanceFraction;
            f.Feet.y=Mathf.Lerp(f.Feet.y,fieldHeight*TargetY+f.Y*UnitScale,advance);
            if(f.Rank==Rank.Wing) AdvanceWing(f,advance);
            else if(f.Rank==Rank.General) {
                float pastCenter=f.Feet.y-fieldHeight*EnemyLine;
                // Stay beside the shield wall until the taller general's nameplate clears it.
                float clearance=68+37*UnitScale;
                f.Feet.x-=Mathf.SmoothStep(72,32,(pastCenter-clearance)/80)*ChargeLane;
            }
        }

        internal void ReinforcementArrived(Slot slot)
        {
            // A vacant position can be reused even after its first occupant fell.
            DeferHit(slot);
            fallStart[(int)slot]=float.PositiveInfinity;
            Pose();
        }

        void BanditPose(Fighter f,bool chief,float age)
        {
            int pose=chief?6:0;
            if(age>=FallDuration) f.Scale=0;
            else if(age>=0) {
                f.Flash=Mathf.Clamp01(1-age/.16f);
                if(!chief && age>.13f) pose=5;
                if(chief) {
                    pose=age>.13f?9:8;
                    f.Scale*=1-Mathf.SmoothStep(0,1,age/FallDuration);
                }
            } else if(Moving && Buffing) {
                if(chief && TimeInAction>.22f && TimeInAction<1.6f) pose=7;
                f.Flash=ImpactAge<0 ? 0 : Mathf.Clamp01(1-ImpactAge/.52f);
            } else if(Moving && Attacker==f.Unit) {
                AdvanceEnemy(f);
                float t=TimeInAction;
                if(t>Contact-.17f && t<Contact+BladeInterval+.24f) {
                    pose=chief?8:ReverseBlade?4:3;
                    float lunge=1-Mathf.Clamp01(Mathf.Abs(ImpactAge)/.21f);
                    f.Feet.y+=15*lunge*UnitScale;
                    f.Feet.x+=(ReverseBlade?-1:1)*(f.Mirrored?-1:1)*12*lunge*UnitScale;
                } else if(AdvanceFraction>.01f) {
                    if(!chief) pose=1+((int)(t*7)%2);
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(t*7*Mathf.PI))*6*UnitScale;
                }
            } else if(!chief && YieldLane(f,out float shift)) pose=1+((int)(shift/22)%2);
            // Alternate the lead foot and the chief's saber without changing his lane.
            f.FlipPose=pose==2 || (pose==8 && Moving && MultiStrike && !ReverseBlade);
            f.Frame=TroopMesh.Bandit(pose);
        }

        void ThiefPose(Fighter f,bool thief,float age)
        {
            if(age>=FallDuration) { f.Scale=0; return; }
            if(!thief) {
                f.Frame=TroopMesh.Thief(age>=0 ? 8 : 7);
                return;
            }
            int pose=battle.StolenCard.HasValue ? 4 : 0;
            if(battle.Boss.Escaped) {
                float t=Mathf.Clamp01(age/FallDuration);
                // Leave through the side of the pass, below the cliffs.
                f.Feet+=new Vector2(440*t,-12*t-6*Mathf.Abs(Mathf.Sin(t*18)));
                f.Scale*=1-.4f*t;
                pose=6;
            } else if(age>=0) pose=age<.13f ? 0 : 5;
            else if(Moving && Attacker==Slot.Boss) {
                AdvanceEnemy(f);
                // Go around the fixed spikes on the way in and on the way back.
                if(battle.Center.Alive)
                    f.Feet.x-=92*ChargeLane*Mathf.Clamp01(1-Mathf.Abs(f.Feet.y-fieldHeight*EnemyLine)/212);
                if(Mathf.Abs(ImpactAge)<.18f) pose=3;
                else if(AdvanceFraction>.01f) {
                    pose=ImpactAge>0 ? 6 : 1+(int)(TimeInAction*8)%2;
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(TimeInAction*8*Mathf.PI))*6*UnitScale;
                }
            }
            f.FlipPose=pose==2 || (pose==6 && (int)(clock*7)%2==1);
            f.Frame=TroopMesh.Thief(pose);
        }

        void MarauderPose(Fighter f,float age)
        {
            if(age>=FallDuration) { f.Scale=0; return; }
            int pose=0;
            if(age>=0) {
                f.Flash=Mathf.Clamp01(1-age/.16f);
                pose=age<.19f ? 7 : 8;
            } else if(Moving && Summoning) {
                if(Attacker==f.Unit && TimeInAction>.18f && TimeInAction<1.64f) pose=5;
                if(battle.SummonedSlot==f.Unit && ImpactAge>=0) {
                    float t=Mathf.Clamp01(ImpactAge/.8f);
                    float offset=1-Mathf.SmoothStep(0,1,t);
                    f.Feet.x+=offset*(f.Unit==Slot.Center ? 0 : f.Mirrored ? 169 : -169);
                    f.Feet.y-=offset*(f.Unit==Slot.Center ? 146 : 40);
                    if(t<.94f) pose=1+(int)(t*6)%2;
                }
            } else if(Moving && Attacker==f.Unit) {
                AdvanceEnemy(f);
                float t=TimeInAction;
                if(t>Contact-.10f && t<Contact+.22f) {
                    pose=4;
                    f.Feet.y+=18*UnitScale*(1-Mathf.Clamp01(Mathf.Abs(ImpactAge)/.22f));
                } else if(t>Contact-.31f && t<Contact+.30f) pose=3;
                else if(AdvanceFraction>.01f) {
                    pose=t>Contact ? 6 : 1+(int)(t*8)%2;
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(t*8*Mathf.PI))*5*UnitScale;
                }
            } else if(YieldLane(f,out float shift)) pose=1+(int)(shift/22)%2;
            f.FlipPose=pose==2;
            f.Frame=TroopMesh.Marauder(pose);
        }

        void RoutedPose(Fighter f,float age)
        {
            if(age>=FallDuration) { f.Scale=0; return; }
            int pose=0;
            f.FlipPose=(f.Feet.x>360)!=f.Mirrored;
            if(age>=0) {
                f.Flash=Mathf.Clamp01(1-age/.16f);
                pose=age<.21f ? 7 : 8;
            } else if(Moving && Attacker==f.Unit) {
                float t=TimeInAction;
                if(Rumor) {
                    if(t>.18f && t<1.64f) pose=t>.55f && t<1.32f ? 2 : 1;
                    f.Feet.y-=4*AdvanceFraction;
                } else {
                    float travel=AdvanceFraction;
                    f.FlipPose=(f.Feet.x<360)!=f.Mirrored;
                    f.Feet=Vector2.Lerp(f.Feet,new Vector2(TargetX,TargetY*fieldHeight),travel);
                    if(t>Contact-.14f && t<Contact+.24f) {
                        pose=5;
                        f.Feet.y+=15*UnitScale*(1-Mathf.Clamp01(Mathf.Abs(ImpactAge)/.22f));
                    } else if(travel>.01f) {
                        pose=t>Contact ? 6 : 3+(int)(t*8)%2;
                        f.Feet.y-=Mathf.Abs(Mathf.Sin(t*8*Mathf.PI))*5*UnitScale;
                    }
                }
            }
            f.Frame=TroopMesh.Routed(pose);
        }

        void ZhaoPose(Fighter f)
        {
            int id=(int)f.Unit;
            float age=clock-fallStart[id];
            if(f.Y!=0 || f.File>=3 || age>=FallDuration) { f.Scale=0; return; }
            var unit=battle.Enemies[id];
            bool mounted=unit.IsVanguard;
            int file=f.File-1;
            f.Feet=EnemyFeet(f.Unit)+new Vector2(file*(mounted?64:58),file==0?0:-21)*UnitScale;
            int pose=mounted ? 3 : unit.Guard>0 ? 1 : 0;
            if(age>=0) {
                if(unit.Escaped) {
                    pose=2;
                    float retreat=Mathf.Clamp01(age/FallDuration);
                    f.Feet.y=Mathf.Lerp(f.Feet.y,GroundStart+12,retreat)-Mathf.Abs(Mathf.Sin(age*23+f.Beat))*6;
                    f.Feet.x+=file*age*34;
                    f.Scale*=1-Mathf.SmoothStep(0,1,retreat);
                } else {
                    f.Flash=Mathf.Clamp01(1-age/.18f);
                    f.Feet.y-=12*Mathf.Sin(Mathf.Clamp01(age/.4f)*Mathf.PI);
                    f.Scale*=1-Mathf.SmoothStep(0,1,(age-.17f)/.36f);
                }
            } else if(Moving && Attacker==f.Unit) {
                float t=TimeInAction;
                if(Preparing) {
                    if(mounted) {
                        // The rules advance the home position at contact.
                        float back=Mathf.SmoothStep(0,1,(t-.18f)/1.4f);
                        f.Feet.y+=13*(unit.ChargeDistance-initialDistance)-26*back;
                        if(t>.12f && t<1.66f) pose=6+((int)(t*6+f.Beat)%2);
                    } else {
                        pose=1;
                        f.Feet.y-=5*AdvanceFraction;
                    }
                } else {
                    float progress=AdvanceFraction;
                    f.Feet.y+=(TargetY*fieldHeight-EnemyFeet(f.Unit).y)*progress;
                    AdvanceWing(f,progress);
                    bool returning=t>1.09f;
                    if(t>.66f && !returning) pose=8;
                    else if(t<1.84f) pose=(returning?6:4)+(int)(t*8+f.Beat)%2;
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(t*22+f.Beat))*5*progress;
                }
            } else if(!Stationary) YieldLane(f,out _);
            if(battle.Special==Encounter.None) f.Frame=TroopMesh.Zhao(pose);
            else {
                int stance=age>=.12f && !unit.Escaped ? 3 : pose==8 ? 2 :
                    unit.Escaped || (mounted ? pose>3 : pose==1) ? 1 : 0;
                f.Frame=sprites.ChapterFrame(f.Unit,stance);
            }
            if(file==0) enemyPositions[id]=f.Feet;
        }

        void TigerPose(Fighter f,float age)
        {
            if(f.Unit!=Slot.Boss || age>=FallDuration) { f.Scale=0; return; }
            int pose=0;
            if(age>=0) {
                pose=age<.17f ? 7 : 8;
                f.Flash=Mathf.Clamp01(1-age/.16f);
            } else if(Moving && Preparing && Attacker==Slot.Boss) {
                pose=3;
            } else if(Moving && Attacker==Slot.Boss) {
                float t=TimeInAction;
                float leap=Mathf.Clamp01((t-.38f)/(Contact-.38f));
                float back=Mathf.SmoothStep(0,1,(t-1.12f)/.72f);
                float approach=.24f*Mathf.SmoothStep(0,1,t/.27f)+.76f*leap;
                f.Feet.y=Mathf.Lerp(f.Feet.y,fieldHeight*TargetY+15*UnitScale,approach-back);
                if(t<.26f) pose=1+(int)(t*8)%2;
                else if(t<.38f) pose=3;
                else if(t<Contact) {
                    pose=4;
                    f.Feet.y-=Mathf.Sin(leap*Mathf.PI)*74*UnitScale;
                    f.Scale*=1+.09f*Mathf.Sin(leap*Mathf.PI);
                } else if(t<1.11f) pose=5;
                else if(t<1.84f) {
                    pose=6;
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(back*3*Mathf.PI))*8*UnitScale;
                }
            }
            f.Frame=TroopMesh.Tiger(pose);
        }

        void BearPose(Fighter f,float age)
        {
            if(f.Unit!=Slot.Boss || age>=FallDuration) { f.Scale=0; return; }
            int pose=0;
            if(age>=0) {
                pose=age<.21f ? 7 : 8;
                f.Flash=Mathf.Clamp01(1-age/.16f);
            } else if(Moving && Preparing && Attacker==Slot.Boss) {
                pose=3;
            } else if(Moving && Attacker==Slot.Boss) {
                // A short bound, then plant the hind paws and swing down at contact.
                float t=TimeInAction;
                float outwards=Mathf.SmoothStep(0,1,t/.52f);
                float back=Mathf.SmoothStep(0,1,(t-1.27f)/.63f);
                float swipe=Mathf.SmoothStep(0,1,(t-.75f)/.11f)-Mathf.SmoothStep(0,1,(t-1.06f)/.19f);
                f.Feet.y=Mathf.Lerp(f.Feet.y,fieldHeight*TargetY-31*UnitScale,outwards-back)+51*UnitScale*swipe;
                if(t<.49f || t>1.27f) {
                    float stride=t*6;
                    if(t<1.9f) pose=t<.49f ? 1+(int)stride%2 : 6;
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(stride*Mathf.PI))*10*UnitScale*(t<1.9f ? 1 : 0);
                } else {
                    pose=t<.63f ? 3 : t<Contact ? 4 : t<1.15f ? 5 : 0;
                    f.Feet.x+=Mathf.Sin(Mathf.PI*swipe)*9;
                }
            }
            f.Frame=TroopMesh.Bear(pose);
        }

        void RebelPose(Fighter f,float age)
        {
            if(age>=FallDuration) { f.Scale=0; return; }
            var unit=battle.Enemies[(int)f.Unit];
            bool heavy=unit.RebelRole==Rebel.Brute;
            bool guard=unit.RebelRole==Rebel.Shield;
            int pose=unit.HeavySwing || (guard && unit.Guard>0) ? 1 : 0;
            if(age>=0) {
                f.Flash=Mathf.Clamp01(1-age/.16f);
                if(age>.15f) pose=3;
            } else if(Moving && Attacker==f.Unit) {
                float contact=ImpactAge;
                if(Stationary) {
                    if(Buffing) pose=contact>-.46f && contact<.22f ? 2 : 0;
                    else if((heavy && unit.WindingUp || guard) && contact>-.32f) pose=1;
                    if(Buffing || guard) f.Feet.y+=4*Mathf.Clamp01(1-Mathf.Abs(contact)/.14f);
                } else {
                    AdvanceEnemy(f);
                    // Keep the striking arm on the shield side, clear of the hero.
                    if(f.Unit!=Slot.Left) f.Feet.x-=(heavy || guard ? 90 : 78)*UnitScale*AdvanceFraction;
                    f.Feet.y-=24*UnitScale*AdvanceFraction;
                    float t=TimeInAction;
                    if(contact>-.10f && contact<.28f) pose=2;
                    else if(heavy || guard) pose=heavy && unit.HeavySwing && contact<0 ? 1 : 0;
                    else pose=AdvanceFraction>.01f ? 1 : 0;
                    if(AdvanceFraction>.01f && AdvanceFraction<.97f)
                        f.Feet.y-=Mathf.Abs(Mathf.Sin(t*7*Mathf.PI))*5*UnitScale;
                }
            }
            f.Frame=sprites.ChapterFrame(f.Unit,pose);
        }

        void SinglePose(Fighter f)
        {
            // The army formation reuses its leading file as a single animal.
            bool king=f.Unit==Slot.Boss;
            if(!king && (f.File!=1 || f.Y!=0)) { f.Scale=0; return; }
            f.Feet=EnemyFeet(f.Unit);
            float age=clock-fallStart[(int)f.Unit];
            if(battle.Rebels) {
                RebelPose(f,age);
                enemyPositions[(int)f.Unit]=f.Feet;
                return;
            }
            if(battle.Boss.IsBeast || battle.Routed || battle.Marauders || battle.Bandits || battle.ThiefEncounter) {
                if(battle.Boss.IsTiger) TigerPose(f,age);
                else if(battle.Boss.IsBear) BearPose(f,age);
                else if(battle.Routed) RoutedPose(f,age);
                else if(battle.Marauders) MarauderPose(f,age);
                else if(battle.ThiefEncounter) ThiefPose(f,king,age);
                else BanditPose(f,king,age);
                enemyPositions[(int)f.Unit]=f.Feet;
                return;
            }
            int pose=king?6:0;
            if(age>=FallDuration) f.Scale=0;
            else if(age>=0) {
                pose=age<.18f ? (king?6:4) : (king?9:5);
                f.Flash=Mathf.Clamp01(1-age/.16f);
                f.Feet.y-=Mathf.Sin(Mathf.Clamp01(age/.36f)*Mathf.PI)*10;
            } else if(Moving && Summoning) {
                if(king && TimeInAction>.25f && TimeInAction<1.62f) pose=7;
                if(battle.SummonedSlot==f.Unit && ImpactAge>=0) {
                    float t=Mathf.Clamp01(ImpactAge/.8f);
                    float offset=1-Mathf.SmoothStep(0,1,t);
                    f.Feet.x+=(f.Mirrored?1:-1)*offset*(f.Unit==Slot.Center?18:43);
                    f.Feet.y+=offset*(f.Unit==Slot.Center?48:-40);
                    if(t<.92f) pose=1+((int)(t*6)%2);
                }
            } else if(Moving && Attacker==f.Unit) {
                AdvanceEnemy(f);
                float t=TimeInAction;
                bool biting=t>.61f && t<1.13f;
                if(biting) {
                    pose=king?8:3;
                    float leap=Mathf.Clamp01((t-.61f)/.52f);
                    f.Feet.y-=Mathf.Sin(Mathf.PI*leap)*19*UnitScale;
                } else if(AdvanceFraction>.015f) {
                    float stride=t*8;
                    if(!king) pose=1+((int)stride%2);
                    f.Feet.y-=Mathf.Abs(Mathf.Sin(stride*Mathf.PI))*6*UnitScale;
                }
            } else if(!king && YieldLane(f,out float sidestep)) pose=1+((int)(sidestep/22)%2);
            f.Frame=TroopMesh.Wolf(pose);
            enemyPositions[(int)f.Unit]=f.Feet;
        }

        void DefeatPose(Fighter f,float age)
        {
            // The group falls in short waves. Each frame has a ground pivot.
            float t=age-f.Delay;
            if(age>=FallDuration) { f.Scale=0; return; }
            if(battle.Mobei && (f.Unit!=Slot.Boss || battle.Boss.Escaped)) {
                float progress=Mathf.Clamp01(age/FallDuration);
                f.Frame=f.Unit==Slot.Boss?TroopMesh.KingReturn:TroopMesh.SteppeRider(3);
                f.Feet.y-=progress*(f.Unit==Slot.Boss?270:154);
                f.Feet.x+=(f.Feet.x<360?-1:1)*progress*80;
                f.Scale*=1-progress;
                return;
            }
            if(f.Unit==Slot.Boss && HasLianPo) {
                AxePose=age<.14f ? 1 : 8;
                f.Frame=age<.14f ? TroopMesh.OrderAxe(3) : TroopMesh.Kneeling;
                f.Feet.y+=Mathf.SmoothStep(0,23,age/.48f);
                f.Flash=Mathf.Clamp01(1-age/.14f);
                return;
            }
            int row=f.Rank==Rank.General ? 2 : f.Rank==Rank.Center ? 0 : 1;
            int frame=t<.13f ? 0 : t<.26f ? 1 : t<.41f ? 2 : 3;
            f.Frame=HasLianPo ? (frame<=1?TroopMesh.Shield:TroopMesh.Fallen) :
                battle.ZhangHe && row==1 ? TroopMesh.TigerRider(frame<=1?4:5) : TroopMesh.Defeat(battle.Boss.Name,row,frame);
            f.Flash=Mathf.Clamp01(1-age/.14f);
            f.Feet.y-=Mathf.SmoothStep(0,12,t/.31f);
            f.Feet.x+=(f.Mirrored?-1:1)*Mathf.SmoothStep(0,9,t/.42f);
        }

        float FileOffset(Fighter f) => f.Rank!=Rank.General ?
            (f.File-(f.Rank==Rank.Center?1.5f:1))*64 : f.X;

        bool GunFormation => battle!=null && (battle.Bitiguan || battle.Special==Encounter.Samurai || battle.Special==Encounter.Guns);

        bool EnemyVolley => Moving && EnemyTurn && !Stationary &&
            ((battle.Special==Encounter.MarshRiders && Attacker!=Slot.Left) || battle.Special==Encounter.HorseBow || battle.Special==Encounter.Archers ||
             (battle.Special==Encounter.Rampart && (Attacker==Slot.Left || Attacker==Slot.Right)) ||
             (battle.Special==Encounter.Chieftain && Attacker==Slot.Right));

        // Chapter ranks share the same four stances. Movement and combat
        // timing stay on the battle clock, including the second arrow.
        void ChapterPose(Fighter f)
        {
            float age=clock-fallStart[(int)f.Unit];
            if(age>=FallDuration) { f.Scale=0; return; }
            bool rearView=f.Rank==Rank.Wing && (battle.Special==Encounter.Yan || battle.Special==Encounter.Yanmen);
            int pose=0;
            if(age>=0) {
                float t=age-f.Delay;
                f.Flash=Mathf.Clamp01(1-age/.14f);
                if(rearView || battle.Enemies[(int)f.Unit].Escaped) {
                    pose=rearView ? 3 : 1;
                    f.Feet.y-=age*220;
                    f.Scale*=1-Mathf.SmoothStep(0,1,age/FallDuration);
                } else {
                    f.Feet.y-=Mathf.SmoothStep(0,12,t/.31f);
                    if(t>.14f) pose=3;
                }
            } else if(Moving && Attacker==f.Unit) {
                if(Stationary) f.Feet.y-=5*AdvanceFraction;
                else if(EnemyVolley) {
                    if(ImpactAge>=-.42f && ImpactAge<.06f) pose=2;
                } else {
                    AdvanceEnemy(f);
                    if(Mathf.Abs(ImpactAge)<.20f) pose=2;
                    else if(AdvanceFraction>0) {
                        float step=TimeInAction*19+f.Beat;
                        pose=rearView && ImpactAge>0 ? 3 : Mathf.Sin(step)>0 ? 1 : 0;
                        f.Feet.y-=Mathf.Abs(Mathf.Sin(step))*4*UnitScale;
                    }
                }
            } else if(f.Rank!=Rank.General && !EnemyVolley && YieldLane(f,out _)) pose=1;
            if(age<0 && !Moving && battle.Special==Encounter.FordAmbush && f.Unit==Slot.Center && battle.Center.Guard>0)
                pose=2;
            f.Frame=sprites.ChapterFrame(f.Unit,pose);
        }

        void BitiPose(Fighter f)
        {
            bool wing=f.Rank==Rank.Wing || (battle.Special==Encounter.Guns && f.Unit==Slot.Center);
            if(f.Y!=0 || f.File>=(wing?2:1)) { f.Scale=0; return; }
            int id=(int)f.Unit;
            if(clock-fallStart[id]>=FallDuration) { f.Scale=0; return; }
            var unit=battle.Enemies[id];
            Vector2 feet=EnemyFeet(f.Unit);
            f.Feet=feet;
            bool firing=wing && unit.Attacking;
            if(battle.Bitiguan) {
                f.Frame=wing ? (firing?TroopMesh.GunnerAim:TroopMesh.Gunner) :
                    f.Unit==Slot.Boss ? TroopMesh.Kobayakawa : TroopMesh.GoldSamurai;
                f.FlipPose=firing;
            } else {
                bool attacking=Moving && Attacker==f.Unit && !Stationary;
                int pose=wing ? (firing?2:0) : !attacking ? 0 : Mathf.Abs(ImpactAge)<.20f ? 2 : (int)(TimeInAction*9)%2;
                f.Frame=sprites.ChapterFrame(f.Unit,clock-fallStart[id]>.12f ? 3 : pose);
                if(wing && f.Unit==Slot.Center) f.FlipPose=f.File==1;
            }
            if(wing) f.Feet+=new Vector2(f.File==0?-51:51,f.File==0?-8:0)*UnitScale;
            if(!unit.Alive && clock>=fallStart[id]) {
                float age=clock-fallStart[id];
                f.Scale*=1-Mathf.SmoothStep(0,1,age/FallDuration);
                f.Flash=Mathf.Clamp01(1-age/.17f);
            } else if(Moving && Attacker==f.Unit) {
                if(wing) f.Feet.x+=(f.Mirrored?1:-1)*7*Mathf.Clamp01(1-Mathf.Abs(ImpactAge)/.15f);
                else AdvanceEnemy(f);
            } else {
                if(f.Unit==Slot.Center || wing && (BossCharging || feintLane>0)) YieldLane(f,out _);
            }
            if(f.File==0) enemyPositions[id]=wing?feet:f.Feet;
        }

        // Two muzzle flashes and a streak converge on the already locked target.
        internal bool FiringGun => Moving && GunFormation && (Attacker==Slot.Left || Attacker==Slot.Right || (battle.Special==Encounter.Guns && Attacker==Slot.Center));
        void DrawGunfire()
        {
            float t=(ImpactAge+.18f)/.18f;
            if(t<0 || t>1.5f) return;
            var aim=new Vector2(TargetX,fieldHeight*TargetY);
            for(int i=0;i<2;i++) {
                float side=Attacker==Slot.Center ? (i==0?1:-1) : Attacker==Slot.Left?1:-1;
                Vector2 muzzle=EnemyFeet(Attacker.Value)+new Vector2((i==0?-51:51)+60*side,i==0?-57:-49)*UnitScale;
                sprites.Effect(896,312,136,80,44,44,(int)(t*6),muzzle,UnitScale);
                if(t<=1) sprites.Effect(896,312,136,80,44,44,1,Vector2.Lerp(muzzle,aim,t),UnitScale*.5f);
            }
        }

        void Pose()
        {
            // Open the lane before contact and hold it until the return pass.
            feintLane=PassingCenter ? Mathf.SmoothStep(0,1,TimeInAction/.36f)
                *Mathf.SmoothStep(0,1,(ActionDuration-TimeInAction)/.43f) : 0;
            ChargeLane=BossCharging && (battle.Center.Alive || HasLianPo)
                ? Mathf.SmoothStep(0,1,Mathf.Min(TimeInAction,ActionDuration-TimeInAction)/.24f) : 0;
            PositionSquads();
            OrderPose=0;
            player.Y=PlayerY;
            foreach(var f in troops) {
                f.Feet=new Vector2(f.X,f.Y*fieldHeight);
                f.Scale=UnitScale;
                f.Flash=0;
                f.FlipPose=false;
                if(f.Red) {
                    if(battle?.FinalBoss==true) { f.Feet=EnemyFeet(f.Unit); f.Scale=0; continue; }
                    if(GunFormation) { BitiPose(f); continue; }
                    if(battle?.ZhaoTroops==true) { ZhaoPose(f); continue; }
                    if(SingleUnits) { SinglePose(f); continue; }
                    // One wide row keeps each oversized shield and plume legible.
                    if(f.Y!=0) { f.Scale=0; continue; }
                    f.Feet=EnemyFeet(f.Unit)+new Vector2(FileOffset(f),f.Y)*UnitScale;
                    if(battle?.ScriptedEncounter==true || battle?.Wujiang==true) { ChapterPose(f); continue; }
                    if(HasLianPo && f.Unit==Slot.Boss) f.Scale=LianPoScale;
                    if(battle?.ZhangHe==true && f.Rank==Rank.Wing) {
                        f.Feet+=new Vector2((f.File-1)*10,f.File==1?0:-17)*UnitScale;
                    }
                    if(battle!=null && !battle.Enemies[(int)f.Unit].Alive && clock>=fallStart[(int)f.Unit]) {
                        DefeatPose(f,clock-fallStart[(int)f.Unit]);
                        continue;
                    }
                    if(f.Rank==Rank.Center || (HasLianPo && f.Rank==Rank.Wing)) {
                        InfantryPose(f);
                        continue;
                    }
                    if(Moving) {
                        if(!Stationary && Attacker==f.Unit && !(HasLianPo && f.Unit==Slot.Boss)) {
                            AdvanceEnemy(f);
                        } else if(feintLane>0 && f.Rank==Rank.Wing) {
                            YieldLane(f,out _);
                        } else if(BossCharging && f.Rank==Rank.Wing) {
                            f.Feet.x+=(f.Mirrored?40:-38)*ChargeLane;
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
                    default:
                        if(battle?.LiMu==true || battle?.Mobei==true || battle?.Tumu==true || (battle?.Tongguan==true && (battle.GuardingPass || f.Unit==Slot.Right))) {
                            bool moving=Moving && !Stationary && Attacker==f.Unit;
                            int pose=!moving ? 0 : ImpactAge>.22f ? 3 : ImpactAge>-.2f ? 2 : 1;
                            f.Frame=battle.Mobei || battle.Tumu?TroopMesh.SteppeRider(pose):TroopMesh.Border(pose);
                        } else if(battle?.ZhangHe==true) {
                            int pose=0;
                            if(Moving && Attacker==f.Unit) {
                                float t=TimeInAction-f.Delay;
                                if(t>.68f && t<1.07f) pose=2;
                                else if(t>=1.07f && t<1.86f) {
                                    pose=3;
                                    f.FlipPose=(int)(t*8+f.Beat)%2==1;
                                } else if(t>0 && t<=.68f) pose=(int)(t*8+f.Beat)%2;
                            }
                            f.Frame=TroopMesh.TigerRider(pose);
                        } else f.Frame=TroopMesh.Flank(FlankPose(f));
                        break;
                }
            }
            if(ShieldPush>0) {
                foreach(var f in troops) if(f.Red && f.Unit==Attacker && battle.Enemies[(int)f.Unit].Alive) {
                    f.Feet.y-=26*UnitScale*ShieldPush;
                    f.Flash=Mathf.Max(f.Flash,.75f*ShieldPush);
                }
            }
            foreach(var f in troops) if(f.Red && f.Scale>0) React(f);
            SizeFormation();
            // Track the middle soldier of the leading rank, excluding his
            // fixed file offset. This works even while the mesh is depth-sorted.
            foreach(var f in troops)
                if(!SingleUnits && !GunFormation && battle?.ZhaoTroops!=true && f.Red && f.Y==0 && (f.Rank==Rank.General || f.File==1))
                    enemyPositions[(int)f.Unit]=f.Feet-new Vector2(FileOffset(f)*UnitScale,0);
            // Draw silhouettes on the ground first. Overlapping soldiers are
            // ordered by their current feet, including during the return run.
            troops.Sort(DepthOrder);
            // Ground contact stays visible even when a seated general's long
            // shadow fades, or one small troop partly covers another.
            foreach(var f in troops) {
                if(f.Scale<=0) continue;
                float opacity=.32f;
                if(SingleUnits) {
                    // Diffuse light under the pines, stronger sun in the pass.
                    opacity=Forest ? .38f : .76f;
                    if(f.Red && battle.Boss.IsTiger && Moving && !Stationary && EnemyTurn && TimeInAction>.38f && TimeInAction<Contact) {
                        float lift=Mathf.Sin((TimeInAction-.38f)/(Contact-.38f)*Mathf.PI);
                        sprites.ContactShade(f.Feet+Vector2.up*(74*UnitScale*lift),UnitScale*(1.3f-.45f*lift),true);
                        continue;
                    }
                    if(f.Red) sprites.ContactShade(f.Feet,f.Scale*(battle.Boss.IsBeast ? 1.5f : 1),Forest);
                }
                if(!f.Red || !SingleUnits) {
                    float width=f.Rank==Rank.General && f.Red ? 1.35f : f.Red ? .48f : 1f;
                    sprites.ContactShade(f.Feet,f.Scale*width,false);
                }
                if(HasLianPo && f.Red && f.Unit==Slot.Boss) {
                    float advance=(f.Feet.y-EnemyFeet(Slot.Boss).y)/UnitScale;
                    opacity*=Mathf.InverseLerp(5,40,advance);
                    if(opacity==0) continue;
                }
                sprites.Draw(f.Frame,f.Feet,f.Scale,f.Mirrored ^ f.FlipPose,true,shadowOpacity:opacity);
            }
            if(HasLianPo) {
                if(AxePose>=2 || !battle.Boss.Alive) sprites.Draw(TroopMesh.Chair,EnemyFeet(Slot.Boss),LianPoScale,false,false);
                int fire=(int)(clock*20)%60;
                sprites.Effect(0,0,112,148,56,136,fire,new Vector2(49,fieldHeight*.65f),2.0f);
                sprites.Effect(0,0,112,148,56,136,(fire+23)%60,new Vector2(671,fieldHeight*.65f),2.0f);
            }
            // The spirit stands in front of the enemy ranks, behind our own troops.
            bool spirit=ShowingStronghold || ShowingFlood;
            if(spirit) {
                foreach(var f in troops) if(f.Red) sprites.Draw(f.Frame,f.Feet,f.Scale,f.Mirrored ^ f.FlipPose,false,f.Flash);
                if(ShowingStronghold) sprites.Stronghold(StrongholdTime,fieldHeight);
                else sprites.Flood(FloodTime,fieldHeight);
            }
            if(DodgeStep>0 && player!=null)
                sprites.Draw(TroopMesh.Swordsman(0),PlayerFeet,player.Scale,false,false,ghost:DodgeStep*.42f);
            foreach(var f in troops)
                if(!spirit || !f.Red) sprites.Draw(f.Frame,f.Feet,f.Scale,f.Mirrored ^ f.FlipPose,false,f.Flash);
            if(battle?.Archer==true && HeroPose==2 && battle.BowPower>=4 && (!Shooting || BladeIndex==0)) {
                float sign=player.FlipPose ? -1 : 1;
                Vector2 tip=PlayerFeet+new Vector2(sign*79,-144)*player.Scale;
                bool full=battle.AtFullTension;
                float intensity=full?1:battle.BowPower>=7?.95f:.48f;
                sprites.BowGlow(tip,player.Scale*intensity,clock,full);
            }
            if(FiringGun) DrawGunfire();
            if(Moving && !Stationary && !(EnemyTurn && battle.FinalBoss)) DrawContact();
            if(Riding && RideImpactAge>=0) {
                foreach(var enemy in battle.Enemies)
                    if(battle.RiderImpacts[(int)enemy.Slot].Hits>0)
                        RiderContact(enemy.Slot,RideImpactAge);
            } else if(Moving && !EnemyTurn && ImpactAge>=.14f && battle.LastRiderDamage>0 &&
                (attack==Card.MassCharge || (attack==Card.Elite && battle.RiderImpacts[(int)aimed].Hits>1)))
                RiderContact(aimed,ImpactAge-.14f);
            if(Moving && EnemyTurn && MultiStrike && !EnemyVolley) {
                bool left=ReverseBlade ^ (Attacker==Slot.Right);
                sprites.BladeTrail(EnemyPosition(Attacker.Value),UnitScale*.76f,ImpactAge,left);
            }
            sprites.Flush();
        }

        void RiderContact(Slot slot,float age)
        {
            if(age>=.50f) return;
            Vector2 hit=EnemyFeet(slot)-Vector2.up*(43*UnitScale);
            bool shield=battle.RiderImpacts[(int)slot].Lost==0;
            int frame=(int)(age*30);
            sprites.Effect(896,312,136,80,44,44,frame,hit,1.8f*UnitScale);
            if(!shield && !battle.LegacyShieldAttack) sprites.Effect(0,1200,196,76,109,42,frame+2,hit,1.3f*UnitScale,slot==Slot.Right?-123:-57);
        }

        void DrawContact()
        {
            float age=ImpactAge;
            if(DodgeStep>0) return;
            if(attack==Card.ShieldCrash || attack==Card.BreakRanks) {
                if(age>=0 && age<.5f) foreach(var enemy in battle.Enemies) {
                    if(!AimedAt(enemy.Slot)) continue;
                    Vector2 point=EnemyFeet(enemy.Slot)-Vector2.up*(46*UnitScale);
                    sprites.Effect(896,312,136,80,44,44,(int)(age*30),point,1.85f*UnitScale);
                }
                return;
            }
            if(ArrowRain) {
                foreach(var enemy in battle.Enemies) {
                    if(!AimedAt(enemy.Slot)) continue;
                    Vector2 point=EnemyFeet(enemy.Slot)-Vector2.up*(46*UnitScale);
                    if(age>=0 && age<.5f)
                        sprites.Effect(896,312,136,80,44,44,(int)(age*30),point,1.55f*UnitScale);
                    if(age< -ArrowFlight || age>=0) continue;
                    float t=1+age/ArrowFlight;
                    if(attack==Card.SunShot) {
                        Vector2 start=point-new Vector2(95,fieldHeight*.66f);
                        sprites.Arrow(Vector2.Lerp(start,point,t*t),point-start,UnitScale*1.4f,true);
                        continue;
                    }
                    if(attack==Card.HighVolley) {
                        Vector2 start=PlayerFeet+new Vector2(50,-115)*player.Scale;
                        Vector2 arc=Vector2.up*(850*UnitScale);
                        sprites.Arrow(Vector2.Lerp(start,point,t)-arc*(t*(1-t)),point-start-arc*(1-2*t),UnitScale);
                        continue;
                    }
                    for(int i=-1;i<=1;i++) {
                        Vector2 end=point+new Vector2(i*29,Mathf.Abs(i)*14)*UnitScale;
                        Vector2 path=new Vector2(-98-i*22,point.y+55+Mathf.Abs(i)*54);
                        sprites.Arrow(end-path*(1-t*t),path,UnitScale*.87f);
                    }
                }
                return;
            }
            var hit=new Vector2(TargetX,fieldHeight*TargetY-(EnemyTurn?0:46*UnitScale));
            if(age>=0 && age<.50f)
                sprites.Effect(896,312,136,80,44,44,(int)(age*30),hit,ChargedShot?2.5f:1.7f);
            if(EnemyVolley) {
                for(int i=0;i<blades;i++) {
                    float t=1+(TimeInAction-Contact-i*BladeInterval)/ArrowFlight;
                    if(t<0 || t>1) continue;
                    Vector2 bow=EnemyFeet(Attacker.Value)-Vector2.up*(54*UnitScale);
                    sprites.Arrow(Vector2.Lerp(bow,hit,t),hit-bow,UnitScale);
                }
                return;
            }
            if(Shooting) {
                if(attack==Card.TwinEagles && age>=0 && age<.50f && battle.SecondEagleTarget!=null) {
                    var other=EnemyFeet(battle.SecondEagleTarget.Slot)-Vector2.up*(46*UnitScale);
                    sprites.Effect(896,312,136,80,44,44,(int)(age*30),other,1.7f);
                }
                if(age>=-ArrowFlight && age<0) {
                    float t=1+age/ArrowFlight;
                    Vector2 bow=PlayerFeet+new Vector2(TargetX<360 ? -79 : 79,-144)*player.Scale;
                    Vector2 arc=Vector2.up*((ChargedShot?32:80)*UnitScale);
                    sprites.Arrow(Vector2.Lerp(bow,hit,t)-arc*(t*(1-t)),hit-bow-arc*(1-2*t),
                        UnitScale*(ChargedShot?1.45f:1),ChargedShot);
                }
                return;
            }
            // The shield wall hits with the face of the shields. Keep the impact spark only.
            if(attack==Card.ShieldAdvance) return;
            if((EnemyTurn && !Swinging) || age<-.067f || age>.66f) return;
            int frame=Mathf.Clamp((int)((age+.067f)*30),0,22);
            if(!EnemyTurn && Battle.IsCharge(attack))
                sprites.Effect(0,1200,196,76,109,42,frame,hit,1.6f,-54);
            else if(!EnemyTurn && Battle.SwordAction(attack))
                sprites.Effect(896,0,136,104,50,66,frame,hit,1.65f,ReverseBlade ? 14 : 194);
            else sprites.Effect(896,0,136,104,50,66,frame,hit,2.0f,Swinging ? 28 : 194);
        }

        static int DepthOrder(Fighter a,Fighter b)
        {
            int order=a.Feet.y.CompareTo(b.Feet.y);
            return order!=0?order:a.Feet.x.CompareTo(b.Feet.x);
        }
    }
}
