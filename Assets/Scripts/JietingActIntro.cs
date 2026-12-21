using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Texture2D actTitles => PixelSheet("ActTitles");
        Texture2D actInk => PixelSheet("ActInk");
        const float ActDuration=4;
        float actTime;
        internal bool ShowingActIntro { get; private set; }
        internal bool PreviewActIntros;

        void BeginActIntro()
        {
            // Scripted captures normally jump straight to a playable checkpoint.
            if(PreviewClock && !PreviewActIntros) return;
            if(campaign.ActName=="行军图") return; // Legacy maps have no historical chapter.
            actTime=0;
            mapPressed=panning=false;
            ShowingActIntro=true;
        }

        internal void EndActIntro()
        {
            ShowingActIntro=false;
            pressed=default;
            if(campaign.Yiling && !Replaying && !PreviewClock) yilingIntro=true;
            if(campaign.Yongwang && !Replaying && !PreviewClock) ferryBeat=1;
            if(campaign.Wujiang && !Replaying && !PreviewClock) riverBeat=1;
            FocusRoute();
        }

        float ActEase(float start,float end) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,actTime));

        float RouteLight(int column) => ShowingActIntro ?
            ActEase(3.4f+.09f*column,3.64f+.09f*column) : 1;

        void DrawActIntro(float titleHeight)
        {
            var e=Event.current;
            if(e.type!=EventType.Repaint) {
                // Consume the full click so skipping over a room cannot enter it.
                if(Click(new Rect(-Width,-height,3*Width,3*height))) EndActIntro();
                return;
            }

            float pan=ActEase(1.5f,3.5f);
            float settle=ActEase(3.65f,ActDuration);
            float full=height+titleHeight;
            float bossY=full*.26f-titleHeight;
            float campY=MapBottom-CampInset;
            scroll=(bossY+campaign.Map.BossRow*Stride-campY)*(1-pan);

            // Let the landscape travel more slowly than the route. Ease back to
            // the exact interactive crop, including the WeChat header and legend.
            float top=Mathf.Lerp(-titleHeight-full*.24f*pan,MapTop,settle);
            float bottom=Mathf.Lerp(height+full*.24f*(1-pan),MapBottom,settle);
            Box(0,-titleHeight,Width,full,Ink);
            GUI.DrawTexture(new Rect(0,top,Width,bottom-top),mapArt);
            DrawRoute(-titleHeight,height);
            if(settle>0) {
                float edge=Mathf.Lerp(-titleHeight,MapTop,settle);
                Box(0,-titleHeight,Width,titleHeight+edge,Ink);
                Box(0,bottom,Width,height-bottom,Ink);
                GUI.color=new Color(1,1,1,settle);
                DrawRouteClouds();
                GUI.color=Color.white;
            }
            float fade=1-ActEase(1.5f,1.98f);
            if(fade>0) {
                Box(0,-titleHeight,Width,full,new Color(.025f,.055f,.14f,.43f*fade));
                DrawActTitle(full*.5f-titleHeight,fade);
            }
        }

        void DrawActFort(Vector2 center)
        {
            float radius=Mathf.Lerp(83,44,ActEase(1.5f,2.25f));
            Disc(center+Vector2.up*5,radius+6,Hex(0x552421));
            Disc(center,radius+5,Gold);
            Disc(center,radius+2,Red);
            Disc(center,radius-4,Hex(0xffedc1));
            RoomIcon(Room.Boss,center,radius*1.73f);
        }

        // Hand-lettered rows are packed with uneven transparent gutters.
        static readonly float[] TitleCuts={14,343,644,951,1248};
        static readonly string[] ActDates={"公元前 260 年","公元 219 年","公元 228 年","公元 1140 年"};

        void DrawActTitle(float y,float fade)
        {
            int index=campaign.Changping?0:campaign.Xiangfan?1:campaign.Jieting?2:3;
            float alpha=ActEase(0,.28f)*fade;
            GUI.color=new Color(1,1,1,alpha);
            GUI.DrawTexture(new Rect(-18,y-205,756,405),actInk);
            float top=TitleCuts[index], bottom=TitleCuts[index+1];
            float width=Mathf.Lerp(728,656,ActEase(0,.36f));
            float h=width*(bottom-top)/1254;
            if(campaign.Yiling || campaign.Yongwang || campaign.Wujiang || campaign.Bitiguan || campaign.Tongguan || campaign.Tumu || campaign.Yian || campaign.Mobei) Text(0,y-126,Width,170,campaign.ActName,99,Gold,true,true);
            else GUI.DrawTextureWithTexCoords(new Rect((Width-width)/2,y-33-h/2,width,h),actTitles,
                new Rect(0,1-bottom/1254,1,(bottom-top)/1254));
            GUI.color=Color.white;

            Color gold=Gold, paper=Paper;
            gold.a=paper.a=ActEase(.19f,.45f)*fade;
            float gap=index==0?146:126;
            for(int side=-1;side<=1;side+=2) {
                Diamond(360+gap*side,y+78,11,gold);
                Box(side<0?130:372+gap,y+77,218-gap,2,gold);
            }
            Text(0,y+43,Width,70,campaign.Yiling?"公元 222 年":campaign.Yongwang?"公元 757 年":campaign.Wujiang?"公元前 202 年":campaign.Bitiguan?"公元 1593 年":campaign.Tongguan?"公元 756 年":campaign.Tumu?"公元 1449 年":campaign.Mobei?"公元前 119 年":campaign.Yian?"公元前 233 年":ActDates[index],34,paper,true,true);
        }
    }
}
