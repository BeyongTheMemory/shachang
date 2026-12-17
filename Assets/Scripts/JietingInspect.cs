using System.Collections.Generic;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        internal enum Inspection { None, Draw, Discard, Treasure }
        Inspection inspection;
        internal bool Inspecting => inspection!=Inspection.None;
        readonly List<Card> pileView=new List<Card>();
        internal IReadOnlyList<Card> VisiblePile => pileView;
        float pileOffset, scrollOrigin, pressY;
        bool scrolling;

        internal void CloseInspection()
        {
            inspection=Inspection.None;
            pileView.Clear();
            pileOffset=0;
            scrolling=false;
        }

        internal void OpenPile(Inspection pile)
        {
            if(pile!=Inspection.Draw && pile!=Inspection.Discard) return;
            if(!Active && inspection!=Inspection.Draw && inspection!=Inspection.Discard) return;
            CloseInspection();
            inspection=pile;
            // Never expose the next draw, shuffle gameplay data, or consume the run's RNG.
            if(pile==Inspection.Draw) {
                pileView.AddRange(game.Deck);
                pileView.Sort();
            } else {
                pileView.AddRange(game.Discard);
                pileView.Reverse();
            }
        }

        int PileCount(Inspection pile) => pile==Inspection.Draw?game.Deck.Count:game.Discard.Count;

        void DrawPileIcon(Inspection pile,Rect rect)
        {
            GUI.DrawTextureWithTexCoords(rect,pileIcons,new Rect(pile==Inspection.Draw?0:.5f,0,.5f,1));
        }

        void PileButton(Inspection pile,float bar)
        {
            Rect r=new Rect(pile==Inspection.Draw?261:369,bar+6,103,73);
            bool hover=Active && r.Contains(Event.current.mousePosition);
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,hover?Panel:Ink,0,8);
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,hover?Gold:Rule,2,8);
            DrawPileIcon(pile,new Rect(r.x+5,r.y+9,55,55));
            Text(r.x+59,r.y,41,r.height,PileCount(pile).ToString(),30,Paper,true,true);
            if(Active && Click(r)) OpenPile(pile);
        }

        void DrawTreasure(Treasure item,Rect rect)
        {
            GUI.DrawTextureWithTexCoords(rect,treasureIcons,new Rect((int)item/3f,0,1f/3,1));
        }

        void InspectionPanel()
        {
            bool treasure=inspection==Inspection.Treasure;
            int columns=pileView.Count>9?4:3;
            int rows=(pileView.Count+columns-1)/columns;
            float rowHeight=columns==4?260:282;
            float h=treasure?660:Mathf.Min(height-80,Mathf.Max(640,308+rows*rowHeight));
            Rect window=new Rect(treasure?55:15,(height-h)/2,treasure?610:690,h);
            Fill(window,Ink);
            Box(window.x,window.y,window.width,5,Gold);
            Box(window.x,window.yMax-3,window.width,3,Gold);
            if(treasure) TreasureEffect(window.y);
            else {
                PileTab(Inspection.Draw,window.y+25);
                PileTab(Inspection.Discard,window.y+25);
                if(pileView.Count==0) {
                    GUI.color=new Color(1,1,1,.45f);
                    DrawPileIcon(inspection,new Rect(286,window.y+169,148,148));
                    GUI.color=Color.white;
                    Text(25,window.y+337,670,60,inspection==Inspection.Draw?"抽牌堆已空":"弃牌堆已空",32,Paper,true,true);
                    Text(25,window.y+404,670,51,inspection==Inspection.Draw?
                        "下次抽牌时，有弃牌就会洗回抽牌堆。":"打出或弃掉的普通牌会放在这里。",24,Grey,true);
                } else {
                    Text(20,window.y+113,680,58,inspection==Inspection.Draw?
                        "按牌种排列，隐藏抽牌顺序":"最近弃掉的牌排在最前面",24,Grey,true);
                    float listHeight=rows*rowHeight;
                    float visible=Mathf.Min(h-308,listHeight);
                    Rect viewport=new Rect(20,window.y+176+(h-308-visible)/2,680,visible);
                    PileCards(viewport,columns,rowHeight,listHeight);
                }
            }
            if(Button(151,window.yMax-111,418,83,treasure?"返回宝物栏":"返回战场",true)) CloseInspection();
            var e=Event.current;
            if(!window.Contains(e.mousePosition) && Click(new Rect(0,0,Width,height))) CloseInspection();
        }

        void PileTab(Inspection pile,float y)
        {
            Rect r=new Rect(pile==Inspection.Draw?40:367,y,313,84);
            bool chosen=pile==inspection;
            Fill(r,chosen?Gold:Rule);
            Box(r.x+3,y+3,r.width-6,r.height-6,chosen?(pile==Inspection.Draw?Hex(0x104b40):Hex(0x692f25)):Panel);
            DrawPileIcon(pile,new Rect(r.x+20,y+10,64,64));
            Text(r.x+91,y,202,84,(pile==Inspection.Draw?"抽牌堆  ":"弃牌堆  ")+PileCount(pile),31,
                chosen?Gold:Paper,true,true);
            if(!chosen && Click(r)) OpenPile(pile);
        }

        void PileCards(Rect viewport,int columns,float stride,float total)
        {
            float limit=total-viewport.height;
            if(limit>0) {
                Event e=Event.current;
                if(e.type==EventType.MouseDown && viewport.Contains(e.mousePosition)) {
                    scrolling=true;
                    pressY=e.mousePosition.y;
                    scrollOrigin=pileOffset;
                    e.Use();
                } else if(scrolling && e.type==EventType.MouseDrag) {
                    pileOffset=Mathf.Clamp(scrollOrigin+pressY-e.mousePosition.y,0,limit);
                    e.Use();
                } else if(e.rawType==EventType.MouseUp) scrolling=false;
                else if(e.type==EventType.ScrollWheel && viewport.Contains(e.mousePosition)) {
                    pileOffset=Mathf.Clamp(pileOffset+e.delta.y*38,0,limit);
                    e.Use();
                }
                float thumb=viewport.height*viewport.height/total;
                Box(viewport.xMax-6,viewport.y,4,viewport.height,Rule);
                Box(viewport.xMax-6,viewport.y+(viewport.height-thumb)*pileOffset/limit,4,thumb,Gold);
            }
            float w=columns==4?148:182;
            GUI.BeginGroup(viewport);
            for(int i=0;i<pileView.Count;i++) {
                int row=i/columns;
                float y=row*stride-pileOffset;
                if(y+stride<0 || y>=viewport.height) continue;
                int across=Mathf.Min(columns,pileView.Count-row*columns);
                float x=(viewport.width-w)/2+(i%columns-(across-1)*.5f)*(w+18);
                PaintCardFace(pileView[i],new Rect(x,y+6,w,stride-16),w,false,false);
            }
            GUI.EndGroup();
        }

        void TreasureEffect(float y)
        {
            Treasure item=game.Treasures[selectedTreasure];
            Text(55,y+19,610,68,"宝物  ·  本战生效",26,Jade,true,true);
            DrawTreasure(item,new Rect(233,y+85,254,254));
            Text(65,y+348,590,68,TreasureDescription,item==Treasure.Saddle?28:36,Gold,true,true);
            Box(136,y+425,448,2,Rule);
            string effect;
            switch(item) {
                case Treasure.Seal: effect="每次获得防御时，额外获得 1 点防御。"; break;
                case Treasure.Bow: effect="每一击额外造成 1 点伤害，包含骑兵攻击。"; break;
                case Treasure.Saddle: effect="防御自动生效，数值受"+FormationLabel+"影响。"; break;
                default: effect=""; break;
            }
            Paragraph(83,y+434,554,98,effect,26,Paper);
        }
    }
}
