using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // The frame and nameplate carry the rank. The bright outer rim belongs to BonusFrame.
        sealed class CardFrame
        {
            public readonly Color Dark, Mid, Edge, Light, Title, Paper;
            public Texture2D Border;

            public CardFrame(int dark,int mid,int edge,int light,int title,int paper)
            {
                Dark=Hex(dark); Mid=Hex(mid); Edge=Hex(edge);
                Light=Hex(light); Title=Hex(title); Paper=Hex(paper);
            }

            // Pixel grid, including four transparent rows above and below for the crest.
            // Mirror one corner and half of the crest. Bake once per style, not once per draw.
            public void Build(CardRank rank)
            {
                const int w=80,h=144;
                var pixels=new Color32[w*h];
                void Block(int x,int y,int width,int height,Color32 color)
                {
                    for(int j=y+4;j<y+4+height;j++)
                        for(int i=x;i<x+width;i++) {
                            int top=j*w, bottom=(h-1-j)*w;
                            pixels[top+i]=pixels[top+w-1-i]=color;
                            pixels[bottom+i]=pixels[bottom+w-1-i]=color;
                        }
                }
                Block(0,3,3,65,Dark);
                Block(1,3,2,65,Edge);
                Block(3,0,37,3,Mid);
                Block(3,1,37,1,Light);
                Block(3,3,37,1,Dark);
                switch(rank) {
                    case CardRank.Huang: // Brass rivets
                        Block(2,2,5,5,Dark);
                        Block(2,2,4,4,Edge);
                        Block(2,2,2,2,Title);
                        break;
                    case CardRank.Xuan: // Stepped jade fret
                        Block(0,4,4,13,Dark);
                        Block(4,0,13,4,Dark);
                        Block(1,4,2,12,Light);
                        Block(4,1,12,2,Light);
                        Block(3,3,4,4,Light);
                        Block(5,5,6,4,Light);
                        Block(5,4,2,3,Mid);
                        Block(3,3,2,2,Title);
                        Block(29,0,11,4,Dark);
                        Block(31,1,9,2,Light);
                        Block(36,3,4,2,Light);
                        break;
                    case CardRank.Di: // Silver plates and an amethyst clasp
                        for(int i=0;i<6;i++) {
                            Block(3, i,18-i*2,1,Dark);
                            Block(i, 3,1,16-i*2,Dark);
                            if(i>0 && i<4) {
                                Block(4,i,16-i*2,1,Light);
                                Block(i,4,1,14-i*2,Light);
                            }
                        }
                        Block(2,2,5,5,Title);
                        Block(4,4,3,3,Mid);
                        Block(30,0,10,4,Dark);
                        Block(34,-2,6,8,Dark);
                        Block(37,6,3,2,Dark);
                        Block(33,1,7,2,Light);
                        Block(36,0,4,4,Light);
                        Block(38,4,2,2,Light);
                        Block(38,1,2,2,Mid);
                        Block(39,1,1,1,Title);
                        break;
                    case CardRank.Tian: // Gold scrollwork on lacquer and a raised red jewel
                        Block(0,4,4,18,Dark);
                        Block(1,4,2,15,Light);
                        Block(4,0,23,4,Dark);
                        Block(4,1,20,2,Light);
                        Block(2,3,9,6,Mid);
                        Block(3,3,12,2,Light);
                        Block(3,4,2,9,Light);
                        Block(4,7,7,2,Light);
                        Block(9,5,2,3,Light);
                        Block(4,4,2,2,Title);
                        Block(23,0,17,5,Dark);
                        Block(27,-2,8,8,Dark);
                        Block(29,-1,4,4,Light);
                        Block(24,2,12,2,Light);
                        Block(30,0,2,1,Title);
                        for(int y=-4;y<10;y++) {
                            int size=7-Mathf.Min(Mathf.Abs(y-2),Mathf.Abs(y-3));
                            Block(40-size,y,size,1,Dark);
                            if(size>1) Block(41-size,y,size-1,1,Light);
                            if(size>3) Block(43-size,y,size-3,1,Edge);
                            if(size>5) Block(45-size,y,size-5,1,Title);
                        }
                        break;
                }
                Border=new Texture2D(w,h,TextureFormat.RGBA32,false) {
                    filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp
                };
                Border.SetPixels32(pixels);
                Border.Apply(false,true);
            }
        }

        readonly CardFrame[] cardFrames={
            new CardFrame(0x573522,0x885527,0xbc8742,0xefbd71,0xffe6aa,0xffebc5),
            new CardFrame(0x063948,0x08616b,0x229ba0,0x6fe1cf,0xdbfff3,0xe2f5ec),
            new CardFrame(0x35215a,0x62379a,0xa275db,0xd1afff,0xf5e8ff,0xf6ecfa),
            new CardFrame(0x741d22,0xac2c29,0xe95032,0xffca67,0xfff3ae,0xffedce)
        };

        CardFrame FrameFor(Card card) => cardFrames[(int)Battle.RankOf(card)];

        void DrawRankBorder(Card card,Rect r)
        {
            if(Event.current.type!=EventType.Repaint) return;
            var frame=FrameFor(card);
            if(!frame.Border) frame.Build(Battle.RankOf(card));
            float cap=r.height*4/136;
            GUI.DrawTexture(new Rect(r.x,r.y-cap,r.width,r.height+2*cap),frame.Border);
        }

        // A short teal pennant sits on the artwork, clear of the cost and top-right traits.
        void AbilityBadge(Rect nameplate)
        {
            if(Event.current.type!=EventType.Repaint) return;
            bool large=nameplate.height>60;
            float step=large?4:2, h=large?46:30;
            float w=large?100:Mathf.Min(65,nameplate.width-8);
            float x=nameplate.x+4, y=nameplate.y-h-(large?8:3);
            void Ribbon(float inset,Color color) {
                Box(x+inset,y+inset,w-4*step-2*inset,h-2*inset,color);
                for(int i=0;i<4;i++)
                    Box(x+w-(4-i)*step-inset,y+inset+(i+1)*step,step,h-2*(inset+(i+1)*step),color);
            }
            Ribbon(0,Hex(0xffda81));
            Ribbon(step,Hex(0x006066));
            Text(x+step,y-1,w-5*step,h,Tactic.AbilityLabel,large?30:Mathf.Min(20,(int)(w-11)/2),Hex(0xffffdd),true,true);
        }

        void DrawNameplate(Card card,Rect r,bool bonus=false)
        {
            if(Battle.IsAbility(card)) AbilityBadge(r);
            var frame=FrameFor(card);
            Fill(r,frame.Mid);
            Box(r.x+3,r.y+3,r.width-6,r.height-6,bonus?Night:frame.Dark);
            Box(r.x,r.y,r.width,2,frame.Light);
            Box(r.x,r.yMax-2,r.width,2,frame.Light);
            if(r.width<105) return;
            float y=r.center.y;
            if(Battle.RankOf(card)==CardRank.Di) {
                Diamond(r.x+5,y,10,frame.Light);
                Diamond(r.xMax-5,y,10,frame.Light);
            } else {
                Box(r.x+2,y-3,5,6,frame.Light);
                Box(r.xMax-7,y-3,5,6,frame.Light);
            }
        }

        void DrawCardIcon(Card card,Rect r)
        {
            DrawCardArt(card,r);
            DrawRankBorder(card,r);
        }
    }
}
