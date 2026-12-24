using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // Chronological by start date. The two campaigns in 219 and two battles in 1140
        // are ordered within their respective years.
        static readonly string[] OpeningBattles={
            "长平之战","宜安之战","巨鹿之战","彭城之战","垓下之战","白登之战","漠北之战",
            "当阳长坂之战","襄樊之战","荆州之战","夷陵之战","街亭之战",
            "睢阳保卫战","后周攻辽河北之战","富平之战","和尚原之战",
            "郾城之战","颍昌之战","崖山海战","碧蹄馆之战","萨尔浒之战"
        };
        Texture2D openingDusk;
        Texture2D openingWindow;
        float openingTime;
        bool questionHidden;

        void BeginOpening()
        {
            // Direct story launches and capture runs already have a destination.
            foreach(string arg in System.Environment.GetCommandLineArgs())
                if(arg=="-finalBoss" || arg=="-bitiguan" || arg=="-yian" || arg=="-jietingPreview" || arg=="-xiangfan" || arg=="-flood" ||
                   arg=="-paperStrategy" || arg=="-stronghold" || arg=="-history" || arg=="-pixelFort" || arg=="-chibiFort")
                    return;
            if(journal.introduced || journal.runs.Count>0 || HasCheckpoint) { OpenMenu(); return; }
            openingDusk=PixelSheet("OpeningDusk");
            openingWindow=PixelSheet("OpeningWindow");
            if(!openingWindow || !openingDusk) FinishOpening();
        }

        // Only the first invitation reads this seed. Shuffling and encounters stay unchanged.
        internal static int FirstWorld()
        {
            var asset=Resources.Load<TextAsset>("Jieting/OpeningWorlds");
            return asset && int.TryParse(asset.text,out int seed) && seed>=0 ? seed : NextSeed();
        }

        void FinishOpening(bool portal=false)
        {
            journal.introduced=true;
            EndOpening();
            StartOfficialCampaign(FirstWorld(),StarterSet.Cavalry,firstMarch:true);
            if(portal) {
                passage=Passage.Invitation;
                PixelSheet("QFields");
                FinalCue("Portal");
            }
        }

        void EndOpening()
        {
            pressed=default;
            PixelSheets.Release("OpeningWindow");
            PixelSheets.Release("OpeningDusk");
            openingWindow=openingDusk=null;
        }

        void DrawOpening(Rect safe)
        {
            var e=Event.current;
            bool paint=e.type==EventType.Repaint;
            if(paint) {
                // Full bleed, anchoring the horse at the same height on tall and short screens.
                float scale=Mathf.Max((float)Screen.width/openingDusk.width,(float)Screen.height/openingDusk.height);
                float w=openingDusk.width*scale, h=openingDusk.height*scale;
                GUI.DrawTexture(new Rect((Screen.width-w)*.25f,(Screen.height-h)*.43f,w,h),openingDusk);
            }
            float unit=Mathf.Min(safe.width/Width,safe.height/MinHeight);
            float bottom=(Screen.height-safe.yMin)/unit;
            float top=Mathf.Min(Screen.height*.49f/unit,bottom-650);
            var origin=new Vector3(safe.center.x-Width*unit*.5f,0,0);
            GUI.matrix=Matrix4x4.TRS(origin,Quaternion.identity,Vector3.one*unit);
            if(paint) {
                OpeningSparks(bottom);
                OpeningRoll(top+334,bottom-52);
            }
            if(openingTime<.6f) return;
            if(e.type==EventType.MouseDown) pressed=default;
            if(questionHidden) {
                if(Click(new Rect(0,0,Width,bottom))) questionHidden=false;
            } else {
                // The 605 x 310 skin is exported from Preview.html?skin. Text stays live.
                const float x=58;
                var yes=new Rect(x+92,top+210,195,69);
                var no=new Rect(x+318,top+210,195,69);
                var close=new Rect(x+536,top+2,66,62);
                if(paint) {
                    float alpha=Mathf.Clamp01((openingTime-.6f)/.2f);
                    Box(x+7,top+8,605,310,new Color(0,0,.08f,.5f*alpha));
                    GUI.color=new Color(1,1,1,alpha);
                    GUI.DrawTexture(new Rect(x,top,605,310),openingWindow);
                    Text(x+75,top+6,350,54,"无限沙场",28,Color.white,false,true);
                    Text(x+209,top+77,372,58,"你，是否也有一场",36,Color.black,false,true);
                    Text(x+209,top+131,372,58,"意难平的战役？",36,Color.black,false,true);
                    Text(yes.x,yes.y,yes.width,yes.height,"是",32,Color.black,true,true);
                    Text(no.x,no.y,no.width,no.height,"否",32,Color.black,true,true);
                    GUI.color=Color.white;
                    if(pressed!=default && pressed.Contains(e.mousePosition))
                        Fill(pressed==close ? new Rect(x+548,top+15,42,40) : pressed,new Color(0,0,0,.2f));
                }
                if(Click(close)) questionHidden=true;
                else if(Click(yes)) FinishOpening(true);
                else if(Click(no)) FinishOpening();
            }
            if(e.rawType==EventType.MouseUp) pressed=default;
        }

        void OpeningRoll(float top,float bottom)
        {
            float fade=Mathf.Clamp01((openingTime-.95f)/.8f);
            if(fade<=0) return;
            // Two rows precede the highlighted row, so the first visible row is Changping.
            float phase=Mathf.Repeat(2+Mathf.Max(0,openingTime-1.5f)/1.8f,OpeningBattles.Length);
            int first=Mathf.FloorToInt(phase);
            float spacing=(bottom-top)/5;
            for(int i=-2;i<=3;i++) {
                float distance=first+i-phase;
                float edge=Mathf.Clamp01(2.5f-Mathf.Abs(distance));
                if(edge<=0) continue;
                string name=OpeningBattles[(first+i+OpeningBattles.Length)%OpeningBattles.Length];
                float y=(top+bottom)/2+distance*spacing;
                float focus=Mathf.SmoothStep(1,0,Mathf.Abs(distance));
                int size=Mathf.RoundToInt(Mathf.Min(39,spacing*.65f)*(.80f+.20f*focus));
                Color c=Color.Lerp(Hex(0xdbe0ff),Hex(0xffd475),focus);
                c.a=edge*fade*(.85f+.15f*focus);
                Text(0,y-29,Width,64,name,size,new Color(.07f,.04f,.21f,c.a),true,true);
                Text(0,y-32,Width,64,name,size,c,true,true);
                if(focus<=0) continue;
                c.a*=focus;
                float gap=name.Length*size*.5f+28;
                Diamond(360-gap,y,8,c);
                Diamond(360+gap,y,8,c);
                c.a*=.6f;
                Box(78,y-1,268-gap,2,c);
                Box(374+gap,y-1,268-gap,2,c);
            }
        }

        void OpeningSparks(float bottom)
        {
            for(int i=0;i<20;i++) {
                float t=Mathf.Repeat(i*.38197f+openingTime/(5+i%6),1);
                float x=(i*139)%720-36*t;
                float y=bottom*(.45f+(i*17%31)*.019f)-120*t;
                if(y>bottom*.6f && x>85 && x<635) continue;
                Box(x,y,3+i%3,3+i%3,new Color(1,.76f,.36f,.82f*Mathf.Sin(t*Mathf.PI)));
            }
        }
    }
}
