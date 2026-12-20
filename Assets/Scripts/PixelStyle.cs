using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        static readonly Color Ink = Hex(0x172032), Panel = Hex(0x253249), Paper = Hex(0xf1e3c5),
            Gold = Hex(0xe6bd74), Grey = Hex(0xacbbcf), Jade = Hex(0x73c2aa),
            Red = Hex(0xb74431), Coral = Hex(0xff9577), Rule = Hex(0x485775);
        static Color Hex(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        static readonly Color Night=Hex(0x111d2e), Linen=Hex(0xffe4ac), Divider=Hex(0x39495d);

        // Three horizontal bands make a stepped corner at every screen density.
        static void CutBox(Rect r,Color color,float step=6)
        {
            Box(r.x+step,r.y,r.width-2*step,step,color);
            Box(r.x,r.y+step,r.width,r.height-2*step,color);
            Box(r.x+step,r.yMax-step,r.width-2*step,step,color);
        }

        static void PixelPanel(Rect r,Color edge,Color inside,float step=5)
        {
            CutBox(r,edge,step);
            CutBox(new Rect(r.x+3,r.y+3,r.width-6,r.height-6),inside,step);
        }

        static void HandFrame(Rect r,float thickness,Color color)
        {
            Box(r.x,r.y,r.width,thickness,color);
            Box(r.x,r.yMax-thickness,r.width,thickness,color);
            Box(r.x,r.y+thickness,thickness,r.height-2*thickness,color);
            Box(r.xMax-thickness,r.y+thickness,thickness,r.height-2*thickness,color);
        }

        static void BonusFrame(Rect r)
        {
            if(Event.current.type!=EventType.Repaint) return;
            // Keep a solid rim even at the dimmest point of the pulse.
            float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*4);
            Color gold=Color.Lerp(Hex(0xffbd00),Hex(0xffed19),pulse);
            Color shine=Hex(0xffffae);
            HandFrame(new Rect(r.x-2,r.y-5,r.width+4,r.height+10),9,Hex(0x813700));
            HandFrame(new Rect(r.x-1,r.y-4,r.width+2,r.height+8),7,gold);
            HandFrame(new Rect(r.x+1,r.y-2,r.width-2,r.height+4),2,shine);
            // A raised four-point star stays clear of the cost and exhaust seals.
            float x=r.center.x, y=r.y-2;
            float ray=14+3*pulse;
            Box(x-ray,y-3,ray*2,6,gold);
            Box(x-3,y-ray,6,ray*2,gold);
            CutBox(new Rect(x-9,y-9,18,18),gold,4);
            Box(x-10,y-1.5f,20,3,shine);
            Box(x-1.5f,y-10,3,20,shine);
            Box(x-4,y-4,8,8,Color.white);
        }

        static void ButtonFace(Rect r,Color face,bool primary,bool enabled)
        {
            PixelPanel(r,enabled?Gold:Rule,face,7);
            if(!primary) return;
            Box(r.x+9,r.y+4,r.width-18,4,Hex(0xff8060));
            Box(r.x+9,r.yMax-9,r.width-18,5,Hex(0x922021));
        }
    }
}
