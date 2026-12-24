using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shachang
{
    // The transparent sheets share one draw. Every frame is positioned by
    // its feet rather than its bounds, so cape/weapon motion cannot slide it.
    internal sealed partial class TroopMesh
    {
        // Keep this order in sync with the sampler selection in Troops.shader.
        public enum Sheet { QArmy, QGenerals, QCommand, QWild, QOutlaws, QMotion, Chibi, BattleFx, Yian, Mobei, Tumu, Squad, Tongguan, BitiEnemy, EnemyHits, Infantry }
        public readonly struct Frame
        {
            public readonly Sheet Sheet;
            public readonly Rect UV;
            public readonly float Left, Top, Width, Height;
            public Frame(Sheet sheet,int x,int y,int right,int bottom,int pivotX,int ground,float scale,
                int w=1448,int h=1086)
            {
                Sheet=sheet;
                UV=new Rect((float)x/w,1f-(float)bottom/h,(float)(right-x)/w,(float)(bottom-y)/h);
                Left=(x-pivotX)*scale;
                Top=(y-ground)*scale;
                Width=(right-x)*scale;
                Height=(bottom-y)*scale;
            }
        }

        // Chibi.png uses the same 1254px source grid as the encounter sheets.
        // Anchor the horse at the hooves, and the seated poses at the plinth.
        static readonly Frame[] riderKeyframes={
            Pose(Sheet.Chibi,12,27,295,304,174,298,187),
            Pose(Sheet.Chibi,326,15,611,307,472,300,188),
            Pose(Sheet.Chibi,625,12,937,307,773,300,189),
            Pose(Sheet.Chibi,972,15,1246,309,1110,301,187)
        };
        public static readonly Frame Shield=Pose(Sheet.Chibi,75,335,259,598,166,590,121);
        public static readonly Frame Sword=Pose(Sheet.Chibi,355,336,610,598,477,590,121);
        public static readonly Frame Withdraw=Pose(Sheet.Chibi,685,335,884,599,790,590,121);
        public static readonly Frame Fallen=Pose(Sheet.Chibi,963,414,1243,581,1105,570,62);
        public static readonly Frame Chair=Pose(Sheet.Chibi,964,700,1230,916,1097,908,130);
        static readonly Frame[] command={
            Pose(Sheet.Chibi,1,641,311,917,161,908,174),
            Pose(Sheet.Chibi,315,625,614,917,469,908,184),
            Pose(Sheet.Chibi,623,656,924,917,780,908,164)
        };
        public static Frame OrderAxe(int pose) => command[pose==3 ? 2 : pose==0 ? 0 : 1];
        public static readonly Frame Standing=Pose(Sheet.Chibi,10,956,311,1229,167,1220,171);
        public static readonly Frame Raising=Pose(Sheet.Chibi,330,942,604,1228,497,1220,182);
        public static readonly Frame Chopping=Pose(Sheet.Chibi,637,990,927,1238,747,1220,149);
        public static readonly Frame Kneeling=Pose(Sheet.Chibi,942,1010,1249,1236,1080,1216,125);

        readonly Vector3[] positions;
        readonly Vector3[] uv;
        readonly Color32[] colors;
        readonly Mesh mesh;
        readonly Material material;
        int count;
        readonly string[] atlas=Enum.GetNames(typeof(Sheet));
        readonly int[] samplers;
        readonly Texture2D[] bound;
        int used,visible;

        // The shader has sixteen samplers. Only bind atlases referenced by live quads.
        public void BindVisible()
        {
            for(int i=0;i<atlas.Length;i++) {
                if((visible & (1<<i))==0) continue;
                var texture=PixelSheets.Get(atlas[i]);
                if(bound[i]==texture) continue;
                material.SetTexture(samplers[i],texture);
                bound[i]=texture;
            }
        }

        // Foot professions share one sampler to stay within the shader limit.
        public void SetBattleSheets(Battle game)
        {
            SetChapterRanks(game);
            // Yesen and Kobayakawa never fight together. Sharing their sampler
            // leaves one slot for the current formation's damage poses.
            atlas[(int)Sheet.Tumu]=game.Bitiguan ? "Kobayakawa" : "Tumu";
            atlas[(int)Sheet.EnemyHits]=ranks[(int)Slot.Center]==null ? "EnemyHits" : "ChapterHits";
            if(!game.FinalBoss) PixelSheets.Get(atlas[(int)Sheet.EnemyHits]);
            atlas[(int)Sheet.Infantry]=game.Archer ? "Archer" : game.Shield ? "Shield" : "Infantry";
        }

        public TroopMesh(GameObject owner,int soldiers)
        {
            material=new Material(Resources.Load<Shader>("Jieting/Troops"));
            samplers=Array.ConvertAll(atlas,name=>Shader.PropertyToID("_"+name));
            bound=new Texture2D[atlas.Length];
            int quads=soldiers*3+128+4*3*6; // Body, shadows, props, shield line and sparks.
            positions=new Vector3[quads*4];
            uv=new Vector3[quads*4];
            colors=new Color32[quads*4];
            var indices=new int[quads*6];
            for(int i=0; i<quads; ++i) {
                int a=i*4,b=i*6;
                indices[b]=a; indices[b+1]=a+1; indices[b+2]=a+2;
                indices[b+3]=a; indices[b+4]=a+2; indices[b+5]=a+3;
            }
            mesh=new Mesh{name="Troop sprites"};
            mesh.MarkDynamic();
            mesh.vertices=positions;
            mesh.triangles=indices;
            mesh.bounds=new Bounds(new Vector3(360,-500,0),new Vector3(900,1400,5));
            owner.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=owner.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
        }

        public void Release()
        {
            UnityEngine.Object.Destroy(mesh);
            UnityEngine.Object.Destroy(material);
        }

        // Short contact patch centred on the ground pivot, independent of sun direction.
        public void ContactShade(Vector2 foot,float scale,bool wolf)
        {
            Vector2 radius=new Vector2(wolf?62:53,wolf?16:13)*scale;
            Quad(foot-radius,radius*2,0,new Rect(0,0,1,1),-3,
                wolf ? new Color(.04f,.08f,.07f,.53f) : new Color(.12f,.05f,.02f,.46f));
        }

        // Layout matches Tools/export_battle_fx.mjs. Rotate around the strike
        // point so a diagonal approach lands on the same shield as a frontal one.
        public void Effect(int left,int top,int w,int h,int pivotX,int pivotY,int frame,Vector2 at,float scale,float angle=0)
        {
            int x=left+frame%8*w, y=top+frame/8*h;
            var sprite=new Frame(Sheet.BattleFx,x,y,x+w,y+h,x+pivotX,y+pivotY,scale,2048,1440);
            int start=count;
            Draw(sprite,at,1,false,false);
            if(angle==0) return;
            var rotation=Quaternion.AngleAxis(-angle,Vector3.forward);
            var centre=new Vector3(at.x,-at.y);
            for(int i=start;i<count;i++) positions[i]=centre+rotation*(positions[i]-centre);
        }

        static readonly Rect FullUV=new Rect(0,0,1,1);

        public void BowGlow(Vector2 tip,float scale,float time,bool full)
        {
            float pulse=1+.12f*Mathf.Sin(time*9);
            float radius=(full?39:17)*scale*pulse;
            var size=Vector2.one*radius;
            Quad(tip-size,size*2,0,FullUV,-3,new Color(1,.54f,.06f,.88f));
            float ray=radius*.75f;
            Quad(tip-new Vector2(ray,2*scale),new Vector2(ray*2,4*scale),0,FullUV,-4,new Color(1,.91f,.41f,.89f));
            Quad(tip-new Vector2(2*scale,ray),new Vector2(4*scale,ray*2),0,FullUV,-4,new Color(1,.97f,.72f,.95f));
            if(!full) return;
            for(int i=0;i<14;i++) {
                float phase=Mathf.Repeat(time*1.43f+i*.618f,1);
                float angle=i*2.4f+phase*1.1f;
                var at=tip+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*(1-phase)*85*scale;
                Quad(at,Vector2.one*(3+i%4)*scale,0,FullUV,-4,new Color(1,.8f,.24f,Mathf.Sin(phase*Mathf.PI)));
            }
        }

        public void Arrow(Vector2 tip,Vector2 direction,float scale,bool charged=false)
        {
            int start=count;
            if(charged) {
                Quad(tip+new Vector2(-138,-14)*scale,new Vector2(144,28)*scale,0,FullUV,-3,new Color(1,.43f,.04f,.91f));
                for(int i=0;i<5;i++) {
                    float length=125-i*14;
                    Quad(tip+new Vector2(-length,-9+i*4)*scale,new Vector2(length-6,3)*scale,
                        0,FullUV,-4,new Color(1,.73f,.16f,.7f));
                }
            }
            var gold=new Color32(255,210,95,255);
            var ivory=new Color32(255,250,209,255);
            Quad(tip+new Vector2(-62,-3)*scale,new Vector2(60,6)*scale,0,FullUV,-4,new Color32(66,36,21,255));
            Quad(tip+new Vector2(-60,-1)*scale,new Vector2(58,2)*scale,0,FullUV,-4,gold);
            Quad(tip+new Vector2(-62,-5)*scale,new Vector2(12,10)*scale,0,FullUV,-4,ivory);
            for(int i=0;i<3;i++)
                Quad(tip+new Vector2(-4*(i+1),-2-2*i)*scale,new Vector2(4,4+4*i)*scale,0,FullUV,-4,ivory);
            var rotation=Quaternion.AngleAxis(-Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,Vector3.forward);
            var pivot=new Vector3(tip.x,-tip.y);
            for(int i=start;i<count;i++) positions[i]=pivot+rotation*(positions[i]-pivot);
        }

        void SpiritLight(float height,float line,float scale,float strength)
        {
            Quad(Vector2.zero,new Vector2(720,height),0,FullUV,-4,new Color(.012f,.052f,.12f,.76f*strength));
            var centre=new Vector2(360,line-147*scale);
            var halo=new Vector2(329,299)*scale;
            Quad(centre-halo,halo*2,0,FullUV,-3,new Color(.03f,.72f,.72f,.74f*strength));
        }

        void SpiritMotes(float time,float line,float scale,float strength)
        {
            for(int i=0;i<40;i++) {
                float t=Mathf.Repeat(time*(.51f+.082f*(i%5))+i*.618f,1);
                float x=36+(i*149)%648+17*Mathf.Sin(i+t*4);
                float y=line+50-t*(190+i%6*48)*scale;
                float a=Mathf.Sin(t*Mathf.PI)*strength;
                Quad(new Vector2(x,y),new Vector2(2+i%4,4+i%8),-2,FullUV,-4,
                    i%3==0 ? new Color(.63f,1,1,a) : new Color(1,.79f,.34f,a));
            }
        }

        public void Flood(float time,float height)
        {
            float dissolve=Mathf.SmoothStep(0,1,(time-.72f)/.48f);
            float strength=Mathf.SmoothStep(0,1,time/.19f)*(1-dissolve);
            float line=height*.72f;
            float scale=Mathf.Min(1.07f,height/640);
            SpiritLight(height,line,scale,strength);

            // The wave travels behind the apparition, leaving the blade and face clear.
            float rise=Mathf.SmoothStep(0,1,(time-.32f)/(Battlefield.FloodContact-.32f));
            float fade=Mathf.SmoothStep(1,0,(time-Battlefield.FloodContact)/.56f);
            Quad(Vector2.zero,new Vector2(720,height),0,FullUV,-7,
                new Color(rise,time/Battlefield.FloodDuration,0,fade*(1-.34f*strength)));

            float size=410*scale;
            var origin=new Vector2(338-size*.5f,height*.46f-size*.5f);
            Quad(origin,new Vector2(size,size),0,commandUnits[time<.38f?14:15].UV,-8,
                new Color(dissolve,time/1.1f,0,strength));
            SpiritMotes(time,line,scale,strength);
        }

        public void Stronghold(float time,float height)
        {
            float rise=Mathf.SmoothStep(0,1,time/.36f);
            float fade=Mathf.SmoothStep(0,1,(time-.94f)/.56f);
            float strength=Mathf.SmoothStep(0,1,time/.18f)*(1-fade);
            float line=height*.72f;
            // Leave the right-hand title clear of the axe on tall screens.
            float scale=Mathf.Min(1.08f,height/640);
            SpiritLight(height,line,scale,strength);

            // Raise the same axe and lion shields seen at Changping. Feet stay
            // anchored as the guards lift their shields, centre outwards.
            var axe=Raising;
            float size=2.22f*scale;
            var foot=new Vector2(360,line+(82*(1-rise)+59-29*fade)*scale);
            Quad(foot+new Vector2(axe.Left,axe.Top)*size,new Vector2(axe.Width,axe.Height)*size,0,
                axe.UV,-5,new Color(fade,time/Battlefield.StrongholdDuration,0,strength));
            for(int i=-3;i<=3;i++) {
                float age=time-.20f-Mathf.Abs(i)*.055f;
                if(age<=0) continue;
                float lift=Mathf.SmoothStep(0,1,age/.18f);
                var guard=Shield;
                float s=1.26f;
                var basePoint=new Vector2(360+i*96,line+44+Mathf.Abs(i)*10+(1-lift)*57);
                Quad(basePoint+new Vector2(guard.Left,guard.Top)*s,new Vector2(guard.Width,guard.Height)*s,0,
                    guard.UV,-6,new Color(fade,time/Battlefield.StrongholdDuration,0,lift*strength));
            }
            SpiritMotes(time,line,scale,strength);
        }

        public void BladeTrail(Vector2 foot,float scale,float age,bool mirrored=false)
        {
            if(age<-.17f || age>.16f) return;
            Vector2 center=foot+new Vector2(4,-88)*scale;
            Vector2 radius=new Vector2(96,98)*scale;
            float sweep=Mathf.Clamp01(1+age/.17f);
            float fade=1-Mathf.Clamp01(age/.16f);
            Quad(center-radius,radius*2,0,mirrored?new Rect(1,0,-1,1):new Rect(0,0,1,1),-2,new Color(sweep,fade,0,1));
        }

        public void Draw(Frame sprite,Vector2 foot,float scale,bool mirrored,bool shadow,float flash=0,float shadowOpacity=1,float ghost=0)
        {
            if(scale<=0) return;
            if(sprite.Sheet==Sheet.QOutlaws && ranks[(int)Slot.Boss]==rebelGuard) {
                if(sprite.UV==rebelGuard.Poses[2].UV)
                    DrawPart(rebelBladeTip,foot,scale,mirrored,shadow,flash,shadowOpacity,ghost);
                else if(sprite.UV==rebelGuard.Poses[3].UV)
                    DrawPart(rebelCloth,foot,scale,mirrored,shadow,flash,shadowOpacity,ghost);
            }
            DrawPart(sprite,foot,scale,mirrored,shadow,flash,shadowOpacity,ghost);
        }

        void DrawPart(Frame sprite,Vector2 foot,float scale,bool mirrored,bool shadow,float flash,float shadowOpacity,float ghost)
        {
            float left=mirrored?-sprite.Left-sprite.Width:sprite.Left;
            var tex=sprite.UV;
            if(mirrored) {tex.x+=tex.width;tex.width=-tex.width;}
            float top=sprite.Top, h=sprite.Height;
            var position=foot+new Vector2(left,top)*scale;
            var size=new Vector2(sprite.Width,h)*scale;
            float skew=0;
            if(shadow) {
                // Cast the current silhouette across the illustrated ground.
                float length=sprite.Sheet==Sheet.Chibi || sprite.Sheet==Sheet.QMotion || sprite.Sheet==Sheet.Infantry ? 1f : .46f;
                // The shadow starts at the bottom of the flipped cell. Project
                // its transparent margin in the opposite direction to the head,
                // keeping the row at local y=0 fixed even when the pivot changes.
                Vector2 cast=new Vector2(-.62f,.31f)*length;
                position=foot+new Vector2(left*scale,0)-cast*((top+h)*scale);
                skew=size.y*cast.x;
                size.y*=cast.y;
                tex.y+=tex.height;
                tex.height=-tex.height;
            }
            Quad(position,size,skew,tex,(int)sprite.Sheet,shadow?
                new Color(.14f,.086f,.046f,.42f*shadowOpacity):ghost>0 ? new Color(.55f,1,1,ghost) : new Color(1,1,1,1-flash*.3f));
        }

        void Quad(Vector2 p,Vector2 size,float skew,Rect tex,int sheet,Color32 tint)
        {
            if(sheet>=0) used|=1<<sheet;
            int i=count;
            positions[i]=new Vector3(p.x,-p.y);
            positions[i+1]=new Vector3(p.x+size.x,-p.y);
            positions[i+2]=new Vector3(p.x+size.x+skew,-p.y-size.y);
            positions[i+3]=new Vector3(p.x+skew,-p.y-size.y);
            uv[i]=new Vector3(tex.x,tex.y+tex.height,sheet);
            uv[i+1]=new Vector3(tex.x+tex.width,tex.y+tex.height,sheet);
            uv[i+2]=new Vector3(tex.x+tex.width,tex.y,sheet);
            uv[i+3]=new Vector3(tex.x,tex.y,sheet);
            colors[i]=colors[i+1]=colors[i+2]=colors[i+3]=tint;
            count+=4;
        }

        public void Flush()
        {
            visible=used;
            used=0;
            BindVisible();
            // Collapse unused quads when the chair or axe trail is absent.
            Array.Clear(positions,count,positions.Length-count);
            mesh.SetVertices(positions);
            mesh.SetUVs(0,uv);
            mesh.SetColors(colors);
            count=0;
        }
    }
}
