using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        const float PortalDuration=2.9f, ScoreHold=1.25f;
        enum Passage { None, Enter, Leave }
        Passage passage;
        float passageTime, realmTime;
        int castRound;
        string castIntent;
        long areaScore;
        AudioSource finalSound;
        Texture2D orbit, halo, horizon;
        internal bool FinalTransition => passage!=Passage.None;
        internal bool FinalEnded => game?.FinalBoss==true && game.State==Phase.Overrun;
        internal bool AtMainMenu => mainMenu && journalPage==JournalPage.Closed;
        bool Casting => field.Moving && field.EnemyTurn;
        int FinalRound => Casting ? castRound : game.Round;
        Rect FinalTarget => new Rect(360-field.FinalFeet*.52f,0,field.FinalFeet*1.04f,field.FinalFeet);

        void ResetFinalScene()
        {
            passage=Passage.None;
            realmTime=passageTime=0;
            if(finalSound) finalSound.Stop();
        }

        void FinalCue(string cue,float speed=1)
        {
            if(PreviewClock) return;
            if(!finalSound) {
                if(!GetComponent<AudioListener>()) gameObject.AddComponent<AudioListener>();
                finalSound=gameObject.AddComponent<AudioSource>();
                finalSound.playOnAwake=false;
                finalSound.volume=.68f;
            }
            finalSound.clip=Resources.Load<AudioClip>("Jieting/Final"+cue);
            finalSound.pitch=speed;
            if(finalSound.clip) finalSound.Play();
        }

        void BeginFinal()
        {
            if(!campaign.FinalReady) return;
            RecordProgress(); // retain third-chapter honors before replacing the combat instance
            if(!campaign.EnterFinal()) return;
            ShowBattle(campaign.Fight);
            passage=Passage.Enter;
            PixelSheet("FinalBoss");
            PixelSheet("QFields");
            FinalCue("Portal");
        }

        void EndFinal()
        {
            RecordProgress();
            ClearPointer();
            passage=Passage.Leave;
            passageTime=0;
            PixelSheet("MainMenu");
        }

        void AdvanceFinalTransition(float dt)
        {
            float previous=passageTime;
            passageTime+=dt;
            if(passage==Passage.Enter) {
                if(passageTime>=PortalDuration) {
                    passage=Passage.None;
                    Notify("此敌不可击败 · 伤害计入终战榜");
                }
            } else {
                if(previous<ScoreHold && passageTime>=ScoreHold) FinalCue("Return");
                if(passageTime>=ScoreHold+PortalDuration) OpenMenu();
            }
        }

        void StartFinalCast()
        {
            // The simulation can already be on the next round during the return animation.
            castRound=game.Round;
            castIntent=game.Boss.Intent;
            FinalCue(castRound==9?"End":castRound==8?"Seal":"Brush",1+journal.speed*.5f);
        }

        void ReleaseFinalArt()
        {
            if(orbit) Destroy(orbit);
            if(halo) Destroy(halo);
            if(horizon) Destroy(horizon);
        }

        static Texture2D FinalTexture(int w,int h,Color32[] pixels)
        {
            var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }

        // Cache the marked bronze dial and radial falloff. The orbit and stars use no gameplay RNG.
        void PrepareFinalArt()
        {
            if(orbit) return;
            const int n=384;
            var ticks=new Color32[n*n];
            var light=new Color32[n*n];
            for(int y=0;y<n;y++) for(int x=0;x<n;x++) {
                float dx=x-191.5f,dy=y-191.5f,d=Mathf.Sqrt(dx*dx+dy*dy);
                int i=y*n+x;
                if(d<191) {
                    float a=1-d/191;
                    light[i]=new Color(1,1,1,a*a);
                }
                if(d<164 || d>190) continue;
                float angle=Mathf.Atan2(dy,dx)*30/Mathf.PI;
                int spoke=Mathf.RoundToInt(angle);
                if(d>186) ticks[i]=d>188?Gold:Hex(0x98512d);
                else if(Mathf.Abs(d-177)<.9f) ticks[i]=Hex(0xe4ab69);
                else if(d>(spoke%5==0?164:181) && Mathf.Abs(angle-spoke)<.065f) ticks[i]=Linen;
            }
            orbit=FinalTexture(n,n,ticks);
            halo=FinalTexture(n,n,light);
            const int w=384,h=360;
            var sky=new Color32[w*h];
            for(int x=0;x<w;x++) for(int y=0;y<h;y++) {
                float v=y/(float)h;
                Color col=Color.Lerp(Hex(0x98576a),Hex(0x160e36),Mathf.Clamp01((v-.5f)*2));
                for(int j=0;j<3;j++) {
                    float ridge=.59f-j*.057f+.054f*Mathf.Sin(.035f*x+j*3)+.026f*Mathf.Sin(x*.127f+j)+.009f*Mathf.Sin(.83f*x);
                    if(v<ridge) col=Hex(j==0?0x48315b:j==1?0x292448:0x141933);
                }
                if(v<.38f) col=Color.Lerp(Hex(0x0a1426),Hex(0x1c3c53),Mathf.Sin(v*8));
                sky[y*w+x]=col;
            }
            horizon=FinalTexture(w,h,sky);
        }

        static Vector2 Radial(float angle,float radius) => new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
        // Compose rotations in logical UI coordinates before safe-area scaling.
        static void RotateFinal(float degrees,Vector2 pivot)
        {
            GUI.matrix=GUI.matrix*Matrix4x4.Translate(pivot)*Matrix4x4.Rotate(Quaternion.Euler(0,0,degrees))*Matrix4x4.Translate(-pivot);
        }
        static void FinalLayer(Texture2D tex,Vector2 center,float width,float height,float degrees,Color tint)
        {
            var matrix=GUI.matrix;
            if(degrees!=0) RotateFinal(degrees,center);
            GUI.color=tint;
            GUI.DrawTexture(new Rect(center.x-width/2,center.y-height/2,width,height),tex);
            GUI.color=Color.white;
            GUI.matrix=matrix;
        }
        static void FinalLine(Vector2 from,Vector2 to,float width,Color color)
        {
            var diff=to-from;
            FinalLayer(Texture2D.whiteTexture,(from+to)/2,diff.magnitude+1,width,Mathf.Atan2(diff.y,diff.x)*Mathf.Rad2Deg,color);
        }
        static void FinalDisc(Vector2 center,float r,Color color)
        {
            GUI.DrawTexture(new Rect(center.x-r,center.y-r,2*r,2*r),Texture2D.whiteTexture,
                ScaleMode.StretchToFill,true,0,color,0,r);
        }
        void Flare(Vector2 pos,float diameter,Color color)
        {
            FinalLayer(halo,pos,diameter,diameter,0,color);
        }

        void DrawFinalTransition(float titleHeight)
        {
            bool leaving=passage==Passage.Leave;
            float end=leaving?ScoreHold+PortalDuration:PortalDuration;
            var e=Event.current;
            if(e.type!=EventType.Repaint) {
                if((e.type==EventType.MouseUp || e.type==EventType.KeyDown) && passageTime>.25f) {
                    passageTime=end;
                    if(finalSound) finalSound.Stop();
                    e.Use();
                }
                return;
            }
            PrepareFinalArt();
            float h=height+titleHeight;
            Box(0,-titleHeight,Width,h,Night);
            if(leaving && passageTime<ScoreHold) {
                DrawBattle();
                Box(0,-titleHeight,Width,h,new Color(.02f,.02f,.09f,.55f));
                PixelPanel(new Rect(74,height*.48f,572,138),Gold,Night);
                Text(80,height*.48f+10,560,44,"三关告捷  ·  终战第 "+game.Round+" 轮",26,Paper,true,true);
                Text(80,height*.48f+56,560,65,$"累计伤害   {game.FinalDamage:N0}",40,Gold,true,true);
                return;
            }
            float t=leaving?end-passageTime:passageTime;
            var focus=new Vector2(360,height*.35f);
            GUI.DrawTextureWithTexCoords(new Rect(0,-titleHeight,720,h*.8f),PixelSheet("QFields"),CellUV(1,3,3,.007f));
            Box(0,-titleHeight,720,h,new Color(.05f,.02f,.16f,.1f+.75f*Mathf.SmoothStep(0,1,t/1.7f)));
            float k=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,1.5f,t));
            float r=140*k*(1+10*Mathf.Pow(Mathf.InverseLerp(2.1f,2.9f,t),3));
            if(r>1) {
                Flare(focus,6*r,Hex(0xcb71fb));
                for(int i=0;i<72;i++) {
                    float p=Mathf.Repeat(i*.618f-t*(.55f+i%4*.12f),1);
                    float a=2.4f*i+2*p,d=r+p*p*800;
                    var col=i%3==0?Jade:Gold; col.a=k*(1-p);
                    FinalLine(focus+Radial(a,d),focus+Radial(a+.06f,d+37*p),2+i%3,col);
                }
                for(int i=0;i<6;i++) FinalLayer(orbit,focus,r*(3+i*.39f),r*(.85f+i*.07f),-17+i*.9f,Color.white);
                FinalDisc(focus,r+5,Linen);
                FinalDisc(focus,r,Hex(0x060410));
                for(int i=0;i<23;i++) {
                    float a=Mathf.Repeat(i*.69f-2.7f*t,Mathf.PI);
                    float radius=r*(1.45f+.14f*(i%4));
                    var dir=Radial(-.27f,1);
                    var normal=new Vector2(-dir.y,dir.x);
                    Vector2 Edge(float f) => focus+dir*(radius*Mathf.Cos(f))+normal*(r*.37f*Mathf.Sin(f));
                    for(int j=0;j<4;j++) FinalLine(Edge(a+j*.08f),Edge(a+(j+1)*.08f),3,i%2==0?Linen:Coral);
                }
            }
            float pHero=Mathf.Pow(Mathf.InverseLerp(.67f,2.32f,t),1.65f);
            if(pHero<1) {
                var rider=campaign.Archer ? TroopMesh.Archer(0) : campaign.Shield ? TroopMesh.Shieldman(0) : campaign.Infantry ? TroopMesh.Swordsman(0) : TroopMesh.Rider(0);
                var at=focus+new Vector2(170*Mathf.Sin(5.3f*pHero),height*.33f)*(1-pHero);
                float size=191*(1-pHero),w=size*rider.Width/rider.Height;
                var before=GUI.matrix;
                RotateFinal(pHero*125,at);
                GUI.DrawTextureWithTexCoords(new Rect(at.x-w/2,at.y-size/2,w,size),
                    campaign.Archer?archerSheet:campaign.Shield?shieldSheet:campaign.Infantry?infantrySheet:riderSheet,rider.UV);
                GUI.matrix=before;
            }
            if(!leaving) {
                Text(0,height*.81f,720,74,"三 关 告 捷",48,Gold,true,true);
                Text(0,height*.81f+80,720,52,"此敌不可击败  ·  尽力造成伤害",29,Paper,true);
            }
            float fade=Mathf.InverseLerp(2.3f,2.88f,t);
            if(leaving) fade=Mathf.Max(fade,1-Mathf.InverseLerp(0,.42f,t));
            Box(0,-titleHeight,720,h,new Color(.02f,.01f,.06f,fade));
        }

        void DrawFinalRealm(Rect arena)
        {
            if(Event.current.type!=EventType.Repaint) return;
            PrepareFinalArt();
            var screen=GUI.matrix;
            GUI.matrix=screen*Matrix4x4.Translate(arena.position);
            float h=arena.height,d=field.FinalFeet,t=realmTime;
            float age=Casting?field.ImpactAge:-10;
            bool judgment=Casting && castRound>=8;
            GUI.DrawTexture(new Rect(0,0,720,h),horizon);
            var center=new Vector2(360,d*.56f);
            Flare(center,d*1.14f,Hex(0xe17d55));
            for(int i=0;i<46;i++) {
                float y=Mathf.Repeat(i*37.13f-t*(5+i%4),h*.55f);
                Box(i*151%720,y,2+i%3,2+i%3,i%3==0?Gold:Paper);
            }
            var floor=new Vector2(360,h*.82f);
            FinalLayer(orbit,floor,938,h*.38f,0,Gold);
            FinalLayer(orbit,floor,705,h*.28f,0,Gold);
            FinalDisc(center,d*.46f,Hex(0x17132d));
            FinalLayer(orbit,center,d,d,t*11,Color.white);
            for(int i=-1;i<=1;i+=2) {
                FinalLayer(orbit,center,d*1.52f,d*.65f,23*i,Color.white);
                Vector2 orb=center+Radial(t*.46f,d*.47f)*i;
                Flare(orb,127,i==1?Gold:Jade);
                FinalDisc(orb,18,i==1?Linen:Color.white);
                if(i<0) FinalDisc(orb+new Vector2(7,-5),15,Ink);
            }
            int pose=!Casting?0:judgment?3:age<-.23f?1:age<.48f?2:0;
            if(Casting) Box(0,0,720,h,new Color(.04f,.01f,.09f,.43f*(1-Mathf.InverseLerp(.08f,.65f,age))));
            var target=FinalTarget;
            target.y+=4*Mathf.Sin(t*3)+(pose==1?-6:pose==2?7:0);
            GUI.DrawTextureWithTexCoords(target,PixelSheet("FinalBoss"),CellUV(pose,2,2,.002f));
            if(Casting) Flare(new Vector2(360,d*.36f),93,Gold);
            GUI.matrix=screen;
        }

        void DrawFinalCast(Rect arena)
        {
            if(Active && Click(TargetRect(game.Boss))) Notify("首击 100，每轮翻倍 · 第八轮绝命，第九轮必死");
            if(Event.current.type!=EventType.Repaint) return;
            var screen=GUI.matrix;
            GUI.matrix=screen*Matrix4x4.Translate(arena.position);
            float d=field.FinalFeet;
            bool aim=Targeting && game.CanTarget(game.Hand[selected],game.Boss);
            PixelPanel(new Rect(9,9,172,48),aim?Jade:Gold,Night);
            Text(12,9,46,48,"？",28,Paper,true,true);
            Box(61,19,108,28,Hex(0x63243b));
            Text(61,17,108,32,"？",24,Paper,true,true);
            string intent=Casting?castIntent:game.Boss.Intent;
            if(aim && Battle.IsAttack(game.Hand[selected])) intent="预计伤害 "+game.PreviewAttack(game.Hand[selected],game.Boss);
            PixelPanel(new Rect(482,9,229,54),FinalRound>=8?Coral:Gold,Night);
            Text(486,9,221,54,intent,FitLabel(intent,214,25,true),FinalRound>=8?Coral:Paper,true,true);
            string next=FinalRound>=9?"无法免死":FinalRound==8?(game.FinalSaveUsed?"免死已用":"仅免死可救"):
                FinalRound==7?"下轮绝命":"下轮 "+(100<<FinalRound);
            Box(526,63,176,36,Night);
            Text(526,63,176,36,next,22,Gold,true);
            string state=StatusLabel(game.Boss.Status);
            if(state.Length>0) {
                Box(10,60,185,36,Night);
                Text(10,60,185,36,state,FitLabel(state,180,21),Jade,true);
            }
            if(Casting) DrawFinalImpact(d,arena.height);
            GUI.matrix=screen;
        }

        void DrawFinalImpact(float d,float h)
        {
            float age=field.ImpactAge;
            if(age>.72f) return;
            var hit=new Vector2(field.TargetX,field.TargetY*h);
            if(castRound>=8) hit.y=h-field.CommanderHeight*.5f-6;
            bool seal=castRound>=8;
            var color=castRound==9?Hex(0xa6c3ff):Hex(0xff7346);
            float alpha=1-Mathf.InverseLerp(.06f,.49f,age);
            color.a=alpha;
            var core=Linen;
            core.a=alpha;
            if(seal) {
                float p=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.83f,-.32f,age));
                float fall=Mathf.Pow(Mathf.InverseLerp(-.33f,0,age),2);
                Vector2 at=Vector2.Lerp(new Vector2(360,d*.78f),hit,fall);
                float side=132*p;
                FinalLayer(orbit,hit,285,70,0,core);
                Flare(at,340,color);
                if(side>12) {
                    var matrix=GUI.matrix;
                    RotateFinal(35*(1-p),at);
                    Color inside=castRound==9?Hex(0x252348):Hex(0x961f2d);
                    inside.a=alpha;
                    var stamp=new Rect(at.x-side/2,at.y-side/2,side,side);
                    Fill(stamp,inside);
                    HandFrame(stamp,5,core);
                    Text(stamp.x,stamp.y,side,side,castRound==9?"终":"绝",Mathf.RoundToInt(side*.74f),core,true,true);
                    GUI.matrix=matrix;
                }
                if(age>=0) FinalLine(new Vector2(360,d*.37f),hit,6,core);
            } else if(age<-.22f) Flare(new Vector2(340,d*.11f),140,color);
            else {
                float p=Mathf.InverseLerp(-.22f,0,age);
                Vector2 pen=new Vector2(351,d*.90f);
                int count=(castRound-1)/3;
                for(int j=-count;j<=count;j++) {
                    Vector2 last=pen;
                    for(int i=1;i<=9;i++) {
                        float v=i*p/9;
                        var point=Vector2.Lerp(pen,hit,v)+Vector2.right*(Mathf.Sin(v*3.14f)*32+j*v*37);
                        float width=25-12*v;
                        FinalLine(last,point,width,color);
                        FinalLine(last,point,width*.34f,core);
                        last=point;
                    }
                }
            }
            if(age<0) return;
            Flare(hit,350,color);
            for(int i=0;i<28;i++) {
                float angle=i*2.4f,travel=(100+i%6*29)*(1-Mathf.Exp(-age*6));
                var start=hit+Radial(angle,travel)+Vector2.up*(age*age*150);
                FinalLine(start,start+Radial(angle,12+i%7),3+i%3,i%2==0?color:core);
            }
        }
    }
}
