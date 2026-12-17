using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shachang
{
    // The six transparent sheets share one draw. Every frame is positioned by
    // its feet rather than its bounds, so cape/weapon motion cannot slide it.
    internal sealed class TroopMesh
    {
        public enum Sheet { Commanders, Vanguard, Return, Flanks, Riders, Defeat }
        public readonly struct Frame
        {
            public readonly Sheet Sheet;
            public readonly Rect UV;
            public readonly float Left, Top, Width, Height;
            public Frame(Sheet sheet,int x,int y,int right,int bottom,int pivotX,int ground,float scale)
            {
                int w=sheet==Sheet.Commanders?1536:(sheet==Sheet.Flanks || sheet==Sheet.Defeat)?1254:1774;
                int h=sheet==Sheet.Commanders?1024:(sheet==Sheet.Flanks || sheet==Sheet.Defeat)?1254:887;
                Sheet=sheet;
                UV=new Rect((float)x/w,1f-(float)bottom/h,(float)(right-x)/w,(float)(bottom-y)/h);
                Left=(x-pivotX)*scale;
                Top=(y-ground)*scale;
                Width=(right-x)*scale;
                Height=(bottom-y)*scale;
            }
        }

        // Foot positions for the shield, spearman and mounted defeat sequences.
        static readonly int[] fallenY={354,343,331,315, 764,757,744,730, 1221,1177,1167,1164};
        static readonly int[] fallenX={166,472,773,1082, 188,477,765,1080, 164,461,779,1082};
        public static Frame Defeat(int row,int pose)
        {
            int id=row*4+pose;
            return new Frame(Sheet.Defeat,pose*1254/4+2,row*418+2,(pose+1)*1254/4-2,
                (row+1)*418-2,fallenX[id],fallenY[id],row==2?.274f:row==0?.24f:.22f);
        }

        static readonly int[] horseX = { 218, 639, 1088, 1552 };
        static readonly int[] horseY = { 399, 413, 373, 401, 847, 860, 810, 861 };
        public static Frame Cavalry(bool elite,int frame)
        {
            return new Frame(Sheet.Riders,frame*1774/4+4,elite?447:4,(frame+1)*1774/4-4,
                elite?883:439,horseX[frame],horseY[frame+(elite?4:0)],.28f);
        }

        public static Frame Rider(bool red,int frame)
        {
            if(red) {
                switch(frame) {
                    case 0: return new Frame(Sheet.Commanders,38,517,482,1014,327,985,.217f);
                    case 1: return new Frame(Sheet.Commanders,534,517,952,1014,811,985,.217f);
                    default:return new Frame(Sheet.Commanders,1012,517,1456,1014,1291,985,.217f);
                }
            }
            switch(frame) {
                case 0: return new Frame(Sheet.Commanders,71,5,439,504,307,481,.277f);
                case 1: return new Frame(Sheet.Commanders,561,5,921,504,788,481,.277f);
                default:return new Frame(Sheet.Commanders,1030,5,1400,504,1268,481,.277f);
            }
        }

        // Frame pivots in the original PNGs. A runner's center is between
        // the hips, not the tip of the foot currently touching the ground.
        static readonly int[] advanceX={149,447,738,1033,1316,1623, 151,445,739,1026,1328,1635};
        static readonly int[] returnX={164,453,732,1030,1317,1609, 158,446,733,1021,1317,1609};
        public static Frame Infantry(bool red,bool returning,int pose)
        {
            int id=pose+(red?6:0);
            int x=pose*1774/6+3, right=(pose+1)*1774/6-3;
            if(returning && pose==4) right=1424;
            if(returning && pose==5) x=1448;
            return new Frame(returning?Sheet.Return:Sheet.Vanguard,x,red?444:4,right,red?880:439,
                returning?returnX[id]:advanceX[id],red?864:425,returning?.171f:.178f);
        }

        static readonly int[] flankX={164,462,758,1072, 151,451,780,1081, 160,459,760,1060};
        public static Frame Flank(int row,int pose)
        {
            int x=pose*313+4;
            if(row==1 && pose==2) x=615;
            if(row==1 && pose==1) x=300;
            return new Frame(Sheet.Flanks,x,row*418+2,x+303,(row+1)*418-4,
                flankX[row*4+pose],row==0?388:row==1?806:1222,row==2?.178f:row==1?.194f:.209f);
        }

        readonly Vector3[] positions;
        readonly Vector3[] uv;
        readonly Color32[] colors;
        readonly Mesh mesh;
        readonly Material material;
        int count;

        public TroopMesh(GameObject owner,int soldiers)
        {
            material=new Material(Resources.Load<Shader>("Jieting/Troops"));
            foreach(Sheet sheet in Enum.GetValues(typeof(Sheet)))
                material.SetTexture("_"+sheet,Resources.Load<Texture2D>("Jieting/"+sheet));
            int quads=soldiers*2+1;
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

        public void Ring(Vector2 foot,float radius)
        {
            var size=new Vector2(radius,radius*.48f);
            Quad(foot-size,size*2,0,new Rect(0,0,1,1),6,new Color(1,1,1,1));
        }

        public void Draw(Frame sprite,Vector2 foot,float scale,bool mirrored,bool shadow,float flash=0)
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
                position.x=foot.x+(left-(top+h)*.62f)*scale;
                position.y=foot.y-(top+h)*.31f*scale;
                skew=-size.y*.62f;
                size.y*=.31f;
                tex.y+=tex.height;
                tex.height=-tex.height;
            }
            Quad(position,size,skew,tex,(int)sprite.Sheet,shadow?
                new Color(.14f,.086f,.046f,.42f):new Color(1,1,1,1-flash*.3f));
        }

        void Quad(Vector2 p,Vector2 size,float skew,Rect tex,int sheet,Color32 tint)
        {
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
            mesh.SetVertices(positions);
            mesh.SetUVs(0,uv);
            mesh.SetColors(colors);
            count=0;
        }
    }
}
