using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // The simulation commits damage once. Only the painted trail is delayed.
        internal struct HitBar
        {
            const float Hold=.19f, Drain=.44f;
            int loss;
            float age;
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
            public HitBar(int before,int after,float delay=0)
            {
                loss=Mathf.Max(0,before-after);
                age=-delay;
            }
            public void Tick(float dt)
            {
                if(loss==0) return;
                age+=dt;
                if(age>=Hold+Drain) this=default;
            }
        }

        internal HitBar HeroHit;
        readonly HitBar[] enemyHits=new HitBar[4];
        internal HitBar EnemyHit(Slot slot) => enemyHits[(int)slot];
        readonly int[] beforeEnemy=new int[4];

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
            if(!awaitingReturn)
                for(int i=0;i<enemyHits.Length;i++) enemyHits[i].Tick(dt);
        }

        void ResolveRound()
        {
            int before=game.Health;
            int count=game.Riders.Count;
            field.HitSquads.Clear();
            field.HitSquads.AddRange(game.Riders);
            for(int i=0;i<count;i++) beforeRider[i]=game.Riders[i].Life;
            foreach(var enemy in game.Enemies) beforeEnemy[(int)enemy.Slot]=enemy.Health;
            game.EndRound();
            HeroHit=new HitBar(before,game.Health);
            for(int i=0;i<count;i++)
                riderHits[i]=new HitBar(beforeRider[i],field.HitSquads[i].Life);
            if(game.Riders.Count==count) field.HitSquads.Clear();
            foreach(var enemy in game.Enemies) {
                int i=(int)enemy.Slot;
                enemyHits[i]=new HitBar(beforeEnemy[i],enemy.Health,Battlefield.RideContact);
            }
        }

        internal bool ShowEnemy(Enemy unit) => unit.Alive || EnemyHit(unit.Slot).Waiting ||
            EnemyHit(unit.Slot).Visible || field.ShowingDefeat(unit.Slot);

        void BarLabel(float x,float y,float width,string label,int size,bool outline)
        {
            if(outline) {
                for(int dx=-2;dx<=2;dx+=4) for(int dy=-2;dy<=2;dy+=4)
                    Text(x+dx,y+dy,width,31,label,size,Ink,true,true);
            }
            Text(x,y,width,31,label,size,Color.white,true,true);
        }

        void HealthFill(Rect r,int hp,int max,HitBar hit,bool red,bool small=false)
        {
            float width=r.width*hit.Shown(hp)/max;
            if(width>0) {
                if(small) Box(r.x,r.y,width,r.height,Jade);
                else Art(r.x,r.y,width,r.height,red?460:492,red?97:1133,230,20);
            }
            if(!hit.Visible) return;
            float lost=r.width*hit.Trail/max;
            if(lost>0) {
                Color ghost=Color.Lerp(Hex(0xf19223),Hex(0xffdc81),hit.Flash);
                Box(r.x+width,r.y,lost,r.height,ghost);
                Box(r.x+width,r.y,Mathf.Min(3,lost),r.height,Color.white);
            }
            if(hit.Flash>0 && width>0)
                Box(r.x,r.y,width,r.height,new Color(1,1,.86f,.45f*hit.Flash));
        }

        internal Vector2 HeroBarPosition => field.PlayerFeet-Vector2.up*(135*field.UnitScale+14);
        internal Vector2 RiderBarPosition(int file) =>
            field.SquadPosition(file)-Vector2.up*(124*field.UnitScale+12);

        void DrawRiders(float y)
        {
            for(int i=0;i<field.Squads.Count;i++) {
                var unit=field.Squads[i];
                var hit=riderHits[i];
                Vector2 p=RiderBarPosition(i)+hit.Shake;
                float x=p.x, top=y+p.y;
                // Leave room for adjacent squads converging on one target.
                float label=1-Mathf.SmoothStep(0,1,field.SquadTravel(i)*2);
                float width=Mathf.Lerp(68,120,label);
                if(label>0) {
                    Color bg=Ink, fg=unit.Elite?Gold:Jade;
                    bg.a=fg.a=label;
                    Box(x-60,top-29,120,29,bg);
                    Text(x-60,top-29,120,29,(unit.Elite?"虎豹骑 ":"骑兵队 ")+unit.Life,22,fg,true,true);
                }
                Box(x-width/2,top,width,12,Ink);
                Rect bar=new Rect(x-width/2+2,top+2,width-4,8);
                Fill(bar,Rule);
                HealthFill(bar,unit.Life,unit.Elite?3:1,hit,false,true);
                if(game.Guard>0) Box(x-width/2,top+12,width,3,Gold);
            }
        }
    }
}
