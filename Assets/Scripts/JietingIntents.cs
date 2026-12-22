using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // Keep this tiny sheet local, including in WeChat builds with remote art.
        Texture2D actionSheet;
        EnemyPlan actingPlan;

        void ActionGlyph(IntentIcon icon,float x,float y,float size)
        {
            if(icon==IntentIcon.Wait) {
                Box(x+2,y-1,size-4,3,Grey);
                return;
            }
            var rect=new Rect(Mathf.Round(x),Mathf.Round(y-size/2),size,size);
            if(icon==IntentIcon.Boost) { Tile(rect,marks,MoraleMark); return; }
            if(!actionSheet) actionSheet=Resources.Load<Texture2D>("Jieting/EnemyActions");
            int index=(int)icon-1;
            GUI.DrawTextureWithTexCoords(rect,actionSheet,new Rect(index%4*.25f,(1-index/4)*.5f,.25f,.5f));
        }

        // Draw the exact same row in the plate, moving header, final and guide.
        // Measure once before centering. Squeeze only rows that would overflow.
        void DrawPlan(EnemyPlan plan,float center,float y,float width,int size,int danger=0)
        {
            if(Event.current.type!=EventType.Repaint) return;
            int font=Mathf.RoundToInt(size*.83f);
            float gap=Mathf.Max(2,Mathf.Round(size*.13f));
            style.font=body;
            style.fontSize=font;
            style.fontStyle=FontStyle.Bold;
            float Measure(string value) {
                if(string.IsNullOrEmpty(value)) return 0;
                measureLabel.text=value;
                return Mathf.Ceil(style.CalcSize(measureLabel).x)+gap;
            }
            float SpanOf(IntentMark mark) => mark.Icon==IntentIcon.None ? 0 : size+Measure(mark.Number)+gap;
            IntentMark gain=plan.Morale>0 ? new IntentMark(IntentIcon.Boost,plan.Morale) : default;
            bool later=plan.Next.Icon!=IntentIcon.None || plan.Morale>0;
            string delay=plan.Delay>0 ? plan.Delay.ToString() : "";
            float arrow=Mathf.Round(size*.65f);
            float span=SpanOf(plan.Now)+SpanOf(plan.Also)+SpanOf(plan.Next)+SpanOf(gain)+Measure(delay)+
                (later ? arrow+gap : 0)-gap;
            if(span<=0) return;
            var matrix=GUI.matrix;
            if(span>width) GUIUtility.ScaleAroundPivot(new Vector2(width/span,1),new Vector2(center,y));
            float x=Mathf.Round(center-span/2);
            void Number(string value,Color tint) {
                if(string.IsNullOrEmpty(value)) return;
                float w=Measure(value);
                Text(x,y-size*.7f,w,size*1.4f,value,font,tint,true,true);
                x+=w;
            }
            void Mark(IntentMark mark,int warning=0) {
                if(mark.Icon==IntentIcon.None) return;
                ActionGlyph(mark.Icon,x,y,size);
                x+=size;
                Number(mark.Number,mark.Icon==IntentIcon.Attack ? Paper : mark.Icon==IntentIcon.Weaken ? Coral : Jade);
                // Final round 8 can be survived with a save. Round 9 cannot.
                if(warning>0) for(int i=0;i<warning;i++) {
                    Box(x-size+2,y+size*.42f-4*i,size-4,3,Coral);
                }
                x+=gap;
            }
            Mark(plan.Now,danger);
            Mark(plan.Also);
            if(later) {
                float step=arrow/8;
                for(int i=-2;i<=2;i++)
                    for(int j=0;j<2;j++)
                        Box(x+(2-Mathf.Abs(i)+j*3.5f)*step,y+(i-.5f)*step,step*2,step+1,Gold);
                x+=arrow+gap;
            }
            Number(delay,Gold);
            Mark(plan.Next,plan.Next.Icon==IntentIcon.Attack && plan.Next.Number=="" && game?.FinalBoss==true ? 1 : 0);
            Mark(gain);
            GUI.matrix=matrix;
        }

        void DrawEncounterNotice(float y)
        {
            // Only objectives and resolved outcomes use text here.
            string objective=null;
            EnemyPlan warning=default;
            float x=game.Leaderless?360:128;
            switch(game.Special) {
                case Encounter.Siege: case Encounter.Armor:
                    objective=game.EncounterObjective;
                    break;
                case Encounter.Raiders:
                    if(game.Round>=3) objective=game.Round>4?"军需失守":"本轮全歼追回军需";
                    else objective="第三轮前保住军需";
                    break;
                case Encounter.Mountain: case Encounter.ZhaoAmbush:
                    if(game.AmbushDue) {
                        for(int i=1;i<=2;i++) if(game.AmbushAt(i)) {
                            float side=i==1?125:595;
                            Box(side-57,y+7,114,36,Ink);
                            DrawPlan(new EnemyPlan{Next=IntentIcon.Summon},side,y+25,110,27);
                        }
                    }
                    return;
                case Encounter.Navy: case Encounter.Disguise:
                    if(game.Round>2) return;
                    if(!game.Surprise) objective="荆州有备";
                    else {
                        var penalty=new IntentMark(IntentIcon.Weaken,campaign.GarrisonHeld==false?2:1);
                        if(game.Round==1) warning.Next=penalty;
                        else warning.Now=penalty;
                    }
                    break;
                case Encounter.Nomad: case Encounter.WeiScout: case Encounter.Chieftain:
                    int left=game.LeaveRound-game.Round;
                    if(left<1) return;
                    warning.Next=IntentIcon.Leave;
                    if(left>1) warning.Delay=left;
                    break;
                default: return;
            }
            if(objective==null && warning.Next.Icon==IntentIcon.None && warning.Now.Icon==IntentIcon.None) return;
            Box(x-117,y+7,234,36,Ink);
            if(objective!=null) Text(x-114,y+7,228,36,objective,FitLabel(objective,228,20,true),Gold,true,true);
            else DrawPlan(warning,x,y+25,226,26);
        }

        void DrawScoutNotice(float y)
        {
            int turns=game.ScoutTurnsLeft-1;
            var plan=turns<=0 ? new EnemyPlan{Now=IntentIcon.Leave} :
                new EnemyPlan{Next=IntentIcon.Leave,Delay=turns>1?turns:0};
            string progress=game.ScoutPursuit ? $"拦下 {game.ScoutKills}/{game.ScoutTeams} 队" : "后三战阵势 −1";
            if(game.ScoutEscapes>0) progress+=$" · 逃走 {game.ScoutEscapes}";
            Box(236,y+12,248,76,Ink);
            DrawPlan(plan,360,y+32,234,27);
            Text(236,y+48,248,36,progress,FitLabel(progress,240,22,true),Paper,true,true);
        }

        bool Threatened(BattleAlly ally)
        {
            foreach(var e in game.Enemies) {
                if(!e.Alive || !e.Attacking) continue;
                if(ally==BattleAlly.Emperor && e.Capturing || ally==BattleAlly.Huan && e.TargetsHuan ||
                   ally==BattleAlly.Xiang && (e.TargetsXiang || e.SweepsXiang)) return true;
            }
            return false;
        }
    }
}
