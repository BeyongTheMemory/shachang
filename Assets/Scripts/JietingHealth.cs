using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // The simulation commits damage once. Only the painted trail is delayed.
        internal struct HitBar
        {
            const float Hold=.19f, Drain=.44f, BreakDuration=.38f;
            int loss;
            float age;
            bool broken;
            public float BreakProgress => broken && age>=0 ? Mathf.Clamp01(age/BreakDuration) : 1;
            public int Before(int health) => health+loss;
            public bool Waiting => loss>0 && age<0;
            public bool Visible => loss>0 && age>=0 && age<Hold+Drain;
            public float Flash => Visible?Mathf.Clamp01(1-age/.16f):0;
            public int Shown(int health) => Waiting ? health+loss : health;
            public float Trail => Visible ? loss*(1-Mathf.SmoothStep(0,1,(age-Hold)/Drain)) : 0;
            public Vector2 Shake {
                get {
                    if(!Visible || age>=Hold) return Vector2.zero;
                    float power=(1-age/Hold)*Mathf.Min(10,5+loss);
                    return new Vector2(Mathf.Cos(age*109),.55f*Mathf.Sin(age*155))*power;
                }
            }
            public HitBar(int before,int after,bool guardBroken,float delay=0)
            {
                loss=Mathf.Max(0,before-after);
                broken=guardBroken;
                age=-delay;
            }
            public void Tick(float dt)
            {
                if(loss==0 && !broken) return;
                age+=dt;
                if(age>=Hold+Drain) this=default;
            }
        }

        internal HitBar HeroHit;
        readonly HitBar[] enemyHits=new HitBar[4];
        internal HitBar EnemyHit(Slot slot) => enemyHits[(int)slot];
        readonly int[] beforeEnemy=new int[4];
        readonly int[] beforeGuard=new int[4];

        // Keep the original squad positions until a lethal hit finishes draining.
        readonly int[] beforeRider=new int[FormationSize];
        readonly HitBar[] riderHits=new HitBar[FormationSize];

        void ResetBars()
        {
            HeroHit=default;
            System.Array.Clear(enemyHits,0,enemyHits.Length);
            System.Array.Clear(riderHits,0,riderHits.Length);
        }

        void TickBars(float dt)
        {
            HeroHit.Tick(dt);
            bool any=false;
            for(int i=0;i<riderHits.Length;i++) {
                riderHits[i].Tick(dt);
                any|=riderHits[i].Visible;
            }
            if(!any) field.HitSquads.Clear();
            // EndRound also resolves the next cavalry volley. Its clock starts
            // when the enemy returns home and the riders actually start moving.
            for(int i=0;i<enemyHits.Length;i++)
                if(!awaitingReturn || enemyHits[i].BreakProgress<1) enemyHits[i].Tick(dt);
        }

        void SnapshotEnemies()
        {
            foreach(var enemy in game.Enemies) {
                int i=(int)enemy.Slot;
                beforeEnemy[i]=enemy.Health;
                beforeGuard[i]=enemy.Guard;
            }
        }

        void ResolveContact()
        {
            int before=game.Health;
            int guard=game.Guard;
            int count=game.Riders.Count;
            field.HitSquads.Clear();
            field.HitSquads.AddRange(game.Riders);
            for(int i=0;i<count;i++) beforeRider[i]=game.Riders[i].Life;
            SnapshotEnemies();
            bool whistle=game.WhistleUsed;
            int round=game.Round;
            int allyCount=game.AllyCount;
            int xiang=game.XiangLife;
            game.ResolveContact();
            if(xiang>game.XiangLife && !game.XiangFell) allyHit=new HitBar(xiang,game.XiangLife,false);
            if(game.Round!=round && game.HuoImpact>0) huoTime=1;
            if(game.WhistleUsed && !whistle) {
                raidTime=1;
                field.ShowImpact();
            }
            // A round transition can reveal both ambush wings or refill a
            // fallen flank without an explicit summon action.
            if((game.LiMu || game.ScriptedEncounter) && !game.BetweenAttacks && game.State==Phase.Command) {
                foreach(var unit in game.Enemies)
                    if((game.ScriptedEncounter || unit.BorderRider) && unit.Alive && beforeEnemy[(int)unit.Slot]==0)
                        field.ReinforcementArrived(unit.Slot);
            }
            if(game.SummonedSlot.HasValue) {
                var slot=game.SummonedSlot.Value;
                beforeEnemy[(int)slot]=game.Enemies[(int)slot].MaxHealth;
                beforeGuard[(int)slot]=0;
                field.ReinforcementArrived(slot);
            }
            bool broken=guard>0 && game.Guard==0;
            HeroHit=new HitBar(before,game.Health,broken);
            for(int i=0;i<count;i++)
                riderHits[i]=new HitBar(beforeRider[i],field.HitSquads[i].Life,broken);
            if(game.Riders.Count==count || allyCount!=game.AllyCount) field.HitSquads.Clear();
            foreach(var enemy in game.Enemies) {
                int i=(int)enemy.Slot;
                bool volley=!game.BetweenAttacks && (game.State==Phase.Command || game.State==Phase.Held)
                    && game.RiderImpacts[i].Hits>0;
                // The simulation has already resolved the next turn's attacks.
                // Play them at the ally's contact, after the enemy returns.
                if(volley || huoTime>0 && enemy==game.Boss) field.DeferHit(enemy.Slot);
                bool lostGuard=enemy.Guard==0 && (beforeGuard[i]>0 || (volley && game.RiderImpacts[i].Blocked>0));
                enemyHits[i]=new HitBar(beforeEnemy[i],enemy.Health,lostGuard,huoTime>0 && enemy==game.Boss ? .5f : volley?Battlefield.RideContact:0);
            }
        }

        internal bool ShowEnemy(Enemy unit) => unit.Alive || EnemyHit(unit.Slot).Waiting ||
            EnemyHit(unit.Slot).Visible || field.ShowingDefeat(unit.Slot);

        void BarLabel(float x,float y,float width,string label,int size,bool outline)
        {
            size=FitLabel(label,width,size,true);
            if(outline) {
                for(int dx=-2;dx<=2;dx+=4) for(int dy=-2;dy<=2;dy+=4)
                    Text(x+dx,y+dy,width,31,label,size,Ink,true,true);
            }
            Text(x,y,width,31,label,size,Color.white,true,true);
        }

        // The cold bevel follows remaining HP. Empty health never fills with armor.
        static void SteelFill(Rect r,float width)
        {
            float x=r.x,y=r.y,h=r.height;
            Box(x,y,width,h,Hex(0x53749b));
            Box(x,y,width,Mathf.Round(h*.68f),Hex(0x91b6d5));
            Box(x,y,width,Mathf.Round(h*.42f),Hex(0xc3e3f6));
            Box(x,y,width,Mathf.Max(2,Mathf.Round(h*.15f)),Hex(0xf4fdff));
            if(h<12) return;
            Box(x,r.yMax-3,width,2,Hex(0x80badf));
            // Stepped, clipped glints on the main plate.
            for(int i=0;i<5;i++) {
                float dx=48-i*4;
                if(width>dx) Box(x+dx,y+2+i*3,Mathf.Min(17,width-dx),3,new Color(1,1,1,.48f));
                dx+=24;
                if(width>dx) Box(x+dx,y+2+i*3,Mathf.Min(6,width-dx),3,new Color(1,1,1,.55f));
            }
        }

        static void SteelCap(float x,float y,float opacity)
        {
            Color Tint(Color c) { c.a=opacity; return c; }
            Box(x+2,y-4,7,35,Tint(Hex(0xc7e8ff)));
            Box(x,y,11,27,Tint(Hex(0x567596)));
            Box(x+1,y,8,25,Tint(Hex(0x99bad1)));
            Box(x+1,y,8,4,Tint(Color.white));
            Box(x+3,y+11,5,6,Tint(Ink));
            Box(x+3,y+11,4,4,Tint(Hex(0xdefaff)));
        }

        // Stagger the fracture from the center out. The old plate covers the
        // damage trail until the pieces separate, even on a lethal blow.
        static void ShatterSteel(Rect r,float width,float progress)
        {
            if(width<=0 || Event.current.type!=EventType.Repaint) return;
            bool large=r.height>=12;
            int count=Mathf.Max(1,Mathf.RoundToInt(width/(large?20:14)));
            float step=width/count;
            float scale=large?1:.48f;
            var saved=GUI.matrix;
            for(int i=0;i<count;i++) {
                float side=2*(i+.5f)/count-1;
                // Vary the trajectory by shard index without consuming a battle roll.
                float bias=Mathf.Sin(i*4.13f+1);
                float delay=.16f*Mathf.Abs(side)+.04f*Mathf.Abs(bias);
                float t=Mathf.Clamp01((progress-delay)/(1-delay));
                float fade=1-Mathf.SmoothStep(0,1,(t-.32f)/.68f);
                float dx=(side*36+Mathf.Cos(i*2.17f)*21)*t*scale;
                float dy=t*(112*t-56-64*bias)*scale;
                var center=new Vector2(r.x+(i+.5f)*step+dx,r.center.y+dy);
                float angle=(i%2==0?1:-1)*(94+80*bias)*t;
                GUI.matrix=saved*Matrix4x4.TRS(center,Quaternion.Euler(0,0,angle),Vector3.one);
                float w=Mathf.Max(1,step*(.92f-t*(.72f+.16f*bias)));
                float h=Mathf.Max(2,Mathf.Round(r.height*(1-t*(.74f-.2f*bias))));
                float x=-w*.5f,y=-h*.5f;
                float notch=Mathf.Min(w*.24f,3*scale);
                Color light=Hex(0xe6f8ff),face=Color.Lerp(Hex(0x91b6d5),Color.white,Mathf.Clamp01(1-t*5)),dark=Hex(0x53749b);
                light.a=face.a=dark.a=fade;
                Box(x+notch,y,w-notch,h*.32f,light);
                Box(x,y+h*.32f,w,h*.4f,face);
                Box(x,y+h*.72f,w-notch,h*.28f,dark);
                if(large && t>.08f && i%3!=0)
                    Box(x+t*17,y-t*(22+12*bias),4,4,light);
            }
            GUI.matrix=saved;
        }

        void HealthFill(Rect r,int hp,int max,HitBar hit,bool red,bool guarded)
        {
            float width=r.width*Mathf.Clamp01((float)hit.Shown(hp)/max);
            if(guarded && width>0) SteelFill(r,width);
            else if(width>0) {
                Box(r.x,r.y,width,r.height,red?Hex(0xf34336):Hex(0x06c786));
                Box(r.x,r.y,width,Mathf.Max(1,r.height*.31f),red?Hex(0xff8970):Hex(0x44eea4));
            }
            float lost=r.width*hit.Trail/max;
            if(lost>0) {
                Color ghost=Color.Lerp(Hex(0xf19223),Hex(0xffdc81),hit.Flash);
                Box(r.x+width,r.y,lost,r.height,ghost);
                Box(r.x+width,r.y,Mathf.Min(3,lost),r.height,Color.white);
            }
            if(hit.Flash>0 && width>0)
                Box(r.x,r.y,width,r.height,new Color(1,1,.86f,.45f*hit.Flash));
            if(!guarded && hit.BreakProgress<1)
                ShatterSteel(r,r.width*hit.Before(hp)/max,hit.BreakProgress);
        }

        internal Vector2 HeroBarPosition => field.PlayerFeet-Vector2.up*(field.CommanderHeight+20);
        internal Vector2 RiderBarPosition(int file)
        {
            float height=field.SquadHeight(field.Squads[file].Elite);
            return field.SquadPosition(file)-Vector2.up*(height+field.RiderMeterOffset);
        }

        internal int VisibleGuard(Enemy enemy)
        {
            // The simulation has already resolved the next volley during enemy return.
            bool pending=field.Riding ? field.RideImpactAge<0 :
                awaitingReturn && !game.BetweenAttacks && (game.State==Phase.Command || game.State==Phase.Held);
            return enemy.Guard+(pending ? game.RiderImpacts[(int)enemy.Slot].Blocked : 0);
        }

        void DrawRiderImpacts(float top)
        {
            float age=field.RideImpactAge;
            if(age<0 || age>.62f) return;
            foreach(var enemy in game.Enemies) {
                var impact=game.RiderImpacts[(int)enemy.Slot];
                if(impact.Hits==0) continue;
                var feet=field.EnemyFeet(enemy.Slot);
                float x=feet.x+(enemy.Slot==Slot.Right?-90:90);
                float y=top+feet.y-39-age*61;
                if(impact.Blocked>0) {
                    Tile(new Rect(x-43,y,27,29),marks,12);
                    BarLabel(x-17,y,51,"−"+impact.Blocked,24,true);
                    y+=29;
                }
                if(impact.Lost>0) BarLabel(x-42,y,84,"−"+impact.Lost,30,true);
            }
        }

        void DrawRiders(float y)
        {
            for(int i=0;i<field.Squads.Count;i++) {
                // Keep the weapon contact and the enemy hit flash unobstructed.
                if(field.EntryRemaining(i)>.29f || field.SquadTravel(i)>.62f) continue;
                var unit=field.Squads[i];
                var hit=riderHits[i];
                Vector2 p=RiderBarPosition(i)+(journal.hideShake?Vector2.zero:hit.Shake);
                float x=p.x, top=y+p.y;
                // Leave room for adjacent squads converging on one target.
                float label=1-Mathf.SmoothStep(0,1,Mathf.Max(field.SquadTravel(i)*2,field.ChargeLane));
                bool compact=field.CompactRiderPlate;
                float width=Mathf.Lerp(68,120,label);
                if(label>0) {
                    Color bg=Ink, fg=unit.Elite?Gold:Jade;
                    bg.a=fg.a=label;
                    float height=field.RiderLabelHeight;
                    Box(x-60,top-height,120,height,bg);
                    Text(x-60,top-height,120,height,(unit.Shield?"盾兵队 ":unit.Elite?"虎豹骑 ":"骑兵队 ")+unit.Life,compact?18:22,fg,true,true);
                }
                float meter=compact?8:12;
                Box(x-width/2,top,width,meter,Ink);
                Rect bar=new Rect(x-width/2+2,top+2,width-4,meter-4);
                Fill(bar,Rule);
                HealthFill(bar,unit.Life,game.MaxRiderLife(unit),hit,false,game.Guard>0);
            }
        }
    }
}
