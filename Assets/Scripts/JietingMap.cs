using System.Collections.Generic;
using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Campaign campaign;
        internal Campaign Run => campaign;
        Texture2D mapArt => PixelSheet("QMap");
        Texture2D routeClouds => PixelSheet("RouteClouds");
        const float MapTop=98, MapFooter=162, CampInset=116;
        float MapBottom => Mathf.Max(height,MinHeight)-MapFooter;
        float Ridge => MapTop+(MapBottom-MapTop)*.115f;
        float CloudLine => Ridge-12;
        // Fit whole rows between the camp and the ridge when focused, also on tall screens.
        float RouteSpan => MapBottom-CampInset-Ridge-94;
        float Stride => RouteSpan/Mathf.Max(1,Mathf.RoundToInt(RouteSpan/148));
        // Narrative stops occupy space on the map, never a turn in the seeded campaign.
        static readonly int[] riverStops={4,10,14}, ferryStops={4,9}, noStops={};
        int[] StoryStops => campaign.Wujiang ? riverStops : campaign.Yongwang ? ferryStops : noStops;
        string OpeningName => campaign.Changping?"白起夜访":campaign.Wujiang?"垓下突围":campaign.Yongwang?"秦州入梦":
            campaign.Yiling?"火起猇亭":campaign.Jieting?"中军议事":OpeningBrief?.Title;
        string StoryName(int row) => row==0 ? OpeningName : campaign.Wujiang ?
            (row==4?"淮水南岸":row==10?"东城坡顶":"东城急报") : row==4?"梁宋旧游":"空船归来";
        bool StoryAfter(int row) => row==0 ? OpeningName!=null : System.Array.IndexOf(StoryStops,row)>=0;
        int RouteLevel(int row)
        {
            int level=OpeningName==null ? row-1 : row;
            foreach(int after in StoryStops) if(row>after) level++;
            return level;
        }
        int StoryLevel(int row) => row==0 ? 0 : RouteLevel(row)+1;
        int LastLevel => RouteLevel(campaign.Map.BossRow);
        int readStoryRow=-1;
        bool councilOpened;
        bool CouncilOnMap => campaign.Council && campaign.AwaitingDecision && !councilOpened && !Replaying;
        internal bool ShowingMap => campaign!=null && (campaign.OnMap || CouncilOnMap);
        internal bool StoryPending => CouncilOnMap || (campaign.OnMap && !Replaying &&
            !campaign.Jieting && readStoryRow!=campaign.Row && StoryAfter(campaign.Row));
        internal bool StoryPanel => briefingOpen || changpingIntro || yilingIntro || ferryBeat!=0 || riverBeat!=0;
        int NextLevel => StoryPending ? StoryLevel(campaign.Row) : RouteLevel(campaign.Row+1);
        float MaxScroll => Mathf.Max(0,LastLevel*Stride-RouteSpan);
        float FocusScroll => Mathf.Clamp((NextLevel-3)*Stride,0,MaxScroll);
        float scroll, downScroll;
        float chartRevealStart=float.NegativeInfinity;

        // The first five entries follow Room. Special marks never enter the rule model.
        enum MapMark { Mystery, Training, Skirmish, Elite, Quartermaster, Pursuit, Rescue, Story, Boss }
        static readonly string[] markNames={"奇遇","营地","小战","精英","军需","追击","接应","剧情"};
        MapMark? highlight;
        internal Room? HighlightedRoom => highlight.HasValue && (int)highlight.Value<=(int)MapMark.Quartermaster
            ? (Room?)highlight.Value : null;
        bool HasPursuits => campaign.HasPursuitMarkers;
        int BaseMarks => campaign.HasQuartermasters ? 5 : 4;
        int LegendCount => BaseMarks+(HasPursuits || campaign.Yiling ? 1 : 0)+
            (OpeningName!=null || campaign.Map.HistoricalRow.HasValue ? 1 : 0);
        MapMark LegendMark(int index) => index<BaseMarks ? (MapMark)index :
            index==BaseMarks && HasPursuits ? MapMark.Pursuit :
            index==BaseMarks && campaign.Yiling ? MapMark.Rescue : MapMark.Story;

        int pressedLegend;
        bool mapPressed, panning;
        Vector2 mapDown;
        int trainingPage=-1, trainingCard=-1;
        List<int> trainingOrder;
        string ProgressLabel => $"第 {campaign.Act} / {Campaign.Acts} 关     行军 {campaign.Step} / {RouteMap.Steps}";
        static readonly string[] RoomNames={"神秘事件","营房","小型遭遇战","大型遭遇战","军需官","守关主将","出发"};
        string RoomName(Room room) => room==Room.Training && Campaign.HasCampChoices(campaign.RulesVersion)
            ? "营地" : RoomNames[(int)room];

        void StartOfficialCampaign(int seed,StarterSet professionChoice,bool firstMarch=false)
        {
            StartCampaign(seed,starters:professionChoice);
            if(firstMarch) {
                EndActIntro();
                guide=Guide.FirstMarch;
            }
            if(LiveCampaign) journal.resumeNumber=bookNumber=journal.book.Begin();
            checkpointEnabled=true;
            SaveCheckpoint();
        }

        internal void StartCampaign(int seed,string version=Campaign.Version,int? snapshot=null,StarterSet starters=StarterSet.Cavalry,
            bool recordedTutorial=false,bool? recordedMemorial=null,int? recordedTian=null,int? recordedWins=null)
        {
            bool memorial=recordedMemorial ?? (!PreviewClock && Campaign.HasMemorial(version) && journal.northernVictory);
            int tian=recordedTian ?? (PreviewClock ? 0 : journal.tianUnlocks & Campaign.TianMaskFor(version));
            int wins=recordedWins ?? (PreviewClock || !Campaign.HasCardProgress(version) ? 0 : journal.Wins(starters));
            SetCampaign(new Campaign(seed,version,snapshot ?? (version==Campaign.Version ? journal.shopUnlocks : 0),starters,recordedTutorial,memorial,tian,wins));
            BeginActIntro();
        }

        void SetCampaign(Campaign run)
        {
            bookNumber=0;
            bookObserved=null;
            newPage=null;
            ResetGuide();
            campaign=run;
            chartRevealStart=float.NegativeInfinity;
            ResetRouteStory();
            currentRun=null;
            playbackRun=false;
            recordedDefeat=null;
            retriesUsed=0;
            checkpointEnabled=false;
            savedHistoryLength=-1;
            reviewOrigin=null;
            friendReport=historyReport=returnToOpening=false;
            visitSelection=-1;
            visitPage=0;
            ResetShop();
            mapPressed=panning=false;
            highlight=null;
            replay=null;
            cursor=0;
            FocusRoute();
            ShowBattle(campaign.Fight);
        }

        internal void EnterRoom(int column)
        {
            if(!campaign.Enter(column)) return;
            ResetShop();
            visitSelection=-1;
            visitPage=0;
            ShowBattle(campaign.Fight);
        }

        internal void ContinueRoute(int cardChoice=0)
        {
            if(FirstReward && (cardChoice==0 || !pickedReward)) return;
            int previousAct=campaign.Act;
            if(!campaign.Continue(cardChoice) || campaign.Complete) return;
            highlight=null;
            if(campaign.Act!=previousAct) ResetRouteStory();
            FocusRoute();
            ShowBattle(campaign.Fight);
            if(campaign.OnMap && campaign.ChartHint is string chart) {
                chartRevealStart=Time.unscaledTime;
                Notify(chart);
            }
            if(campaign.Act!=previousAct) {
                RecordProgress();
                BeginActIntro();
            }
        }

        void ResetRouteStory()
        {
            ferryBeat=riverBeat=0;
            briefingOpen=changpingIntro=yilingIntro=yilingRoster=councilOpened=false;
            readStoryRow=-1;
        }

        void OpenRouteStory()
        {
            int beat=campaign.Row==0?1:campaign.Row;
            if(campaign.Jieting) councilOpened=true;
            else if(campaign.Changping) changpingIntro=true;
            else if(campaign.Wujiang) riverBeat=beat;
            else if(campaign.Yongwang) ferryBeat=beat;
            else if(campaign.Yiling) yilingIntro=true;
            else briefingOpen=true;
            highlight=null;
            pressed=default;
        }

        internal void FinishRouteStory()
        {
            if(!StoryPanel) return;
            readStoryRow=campaign.Row;
            ferryBeat=riverBeat=0;
            briefingOpen=changpingIntro=yilingIntro=false;
            FocusRoute();
            // Reading does not add a replay action, so save even at unchanged history length.
            if(checkpointEnabled && LiveCampaign) SaveJournal();
        }

        void FocusRoute()
        {
            scroll=FocusScroll;
        }

        internal Vector2 MapPoint(int row,int column)
        {
            int count=campaign.Map.Width(row);
            float y=LevelY(RouteLevel(row));
            float x=Width/2;
            if(count>1) {
                // Leave room for the river on the left and the wider watchtowers on the right.
                x+=(column-(count-1)*.5f)*(count==4?134:180)-12;
                x+=Mathf.Sin(row*2.2f+column*.9f)*(count==4?8:18);
                y+=Mathf.Sin(row+column*3.1f)*10;
            }
            return new Vector2(x,y);
        }

        float LevelY(int level) => MapBottom-CampInset-Stride*level+scroll;
        internal Vector2 StoryPoint(int row) => new Vector2(Width/2,LevelY(StoryLevel(row)));

        // Input uses the legend bounds from the last frame drawn.
        float legendInset;
        internal Rect LegendRect(int index)
        {
            float width=Width/LegendCount;
            return new Rect(index*width,MapBottom+legendInset,width,MapFooter-legendInset);
        }

        void MapDeckButton(bool enabled)
        {
            var hit=new Rect(482,0,116,MapTop);
            ButtonFace(new Rect(487,8,106,82),enabled && hit.Contains(Event.current.mousePosition)?Rule:Panel,false,enabled);
            Icon(Symbol.Deck,540,32,43);
            string label=$"牌库 {campaign.Deck.Count}";
            Text(490,49,100,36,label,FitLabel(label,100,23,true),Gold,true,true);
            if(enabled && Click(hit)) OpenRunDeck();
        }

        internal void MapInput(EventType type,Vector2 point,float wheel=0)
        {
            if(Inspecting || EnlargedCard.HasValue || StoryPanel || yilingRoster || ShowingActIntro ||
                dialog!=GameDialog.None || journalPage!=JournalPage.Closed || !ShowingMap || Replaying) return;
            bool inside=point.x>=0 && point.x<Width && point.y>=MapTop && point.y<MapBottom;
            if(type==EventType.ScrollWheel && inside) {
                scroll=Mathf.Clamp(scroll-wheel*32,0,MaxScroll);
                mapPressed=false;
            }
            if(type==EventType.MouseDown) {
                pressedLegend=-1;
                for(int i=0;i<LegendCount;i++)
                    if(LegendRect(i).Contains(point)) pressedLegend=i;
                mapPressed=inside || pressedLegend>=0;
                mapDown=point;
                downScroll=scroll;
                panning=false;
            }
            if(!mapPressed || (type!=EventType.MouseDrag && type!=EventType.MouseUp)) return;
            if(Vector2.Distance(point,mapDown)>DragThreshold) panning=true;
            if(pressedLegend>=0) {
                if(type==EventType.MouseUp) {
                    mapPressed=false;
                    if(!panning && LegendRect(pressedLegend).Contains(point)) {
                        MapMark mark=LegendMark(pressedLegend);
                        highlight=highlight==mark?(MapMark?)null:mark;
                    }
                }
                return;
            }
            if(panning) scroll=Mathf.Clamp(downScroll+point.y-mapDown.y,0,MaxScroll);
            if(type!=EventType.MouseUp) return;
            mapPressed=false;
            if(panning || !inside) return;
            if(point.y<Ridge || mapDown.y<Ridge) return;
            if(StoryPending) {
                Vector2 at=StoryPoint(campaign.Row);
                var storyHit=new Rect(at.x-70,at.y-60,140,166);
                if(at.y>=Ridge && storyHit.Contains(point) && storyHit.Contains(mapDown)) OpenRouteStory();
                return;
            }
            int row=campaign.Row+1;
            for(int i=0;i<campaign.Map.Width(row);i++) {
                var center=MapPoint(row,i);
                if(center.y<Ridge) continue;
                var hit=new Rect(center.x-60,center.y-60,120,row==campaign.Map.HistoricalRow?166:120);
                if(campaign.CanEnter(i) && hit.Contains(point) && hit.Contains(mapDown)) {
                    EnterRoom(i);
                    return;
                }
            }
        }

        static void Disc(Vector2 center,float radius,Color color,float step=0)
        {
            float x=center.x-radius, y=center.y-radius, w=radius*2;
            if(radius<5) { Box(x,y,w,w,color); return; }
            if(step==0) step=Mathf.Round(radius*.16f);
            Box(x+3*step,y,w-6*step,step,color);
            Box(x+step,y+step,w-2*step,2*step,color);
            Box(x,y+3*step,w,w-6*step,color);
            Box(x+step,y+w-3*step,w-2*step,2*step,color);
            Box(x+3*step,y+w-step,w-6*step,step,color);
        }

        void RoomIcon(Room room,Vector2 center,float size)
        {
            Tile(new Rect(center.x-size/2,center.y-size/2,size,size),marks,(int)room);
        }

        void MapIcon(MapMark mark,Vector2 center,float size,bool past=false)
        {
            if(mark==MapMark.Story || mark==MapMark.Pursuit || mark==MapMark.Rescue) {
                Symbol icon=mark==MapMark.Story ? Symbol.Replay : mark==MapMark.Rescue ? Symbol.Flag : Symbol.Horse;
                if(!past) { Icon(icon,center.x,center.y,size); return; }
                Rect src=symbols[(int)icon];
                float scale=size/Mathf.Max(src.width,src.height);
                float w=src.width*scale,h=src.height*scale;
                GUI.DrawTextureWithTexCoords(new Rect(center.x-w/2,center.y-h/2,w,h),GreySheet(dialogs,ref greySymbols),
                    new Rect(src.x/1254,1-src.yMax/1254,src.width/1254,src.height/1254));
                return;
            }
            var room=mark==MapMark.Boss ? Room.Boss : (Room)mark;
            if(!past) RoomIcon(room,center,size);
            else Tile(new Rect(center.x-size/2,center.y-size/2,size,size),GreySheet(marks,ref greyMarks),(int)room);
        }

        // Two small, immutable grayscale copies. Never cache the download placeholder.
        RenderTexture greyMarks,greySymbols;
        Material mapGrey;
        Texture GreySheet(Texture2D source,ref RenderTexture target)
        {
            if(source.width<=2) return source;
            if(target && target.IsCreated()) return target;
            if(!mapGrey) mapGrey=new Material(Resources.Load<Shader>("Jieting/MapGrey"));
            if(!target) target=new RenderTexture(384,384,0) { name=source.name, filterMode=FilterMode.Point };
            var previous=RenderTexture.active;
            Graphics.Blit(source,target,mapGrey);
            RenderTexture.active=previous;
            return target;
        }

        void Road(Vector2 a,Vector2 b,int endLevel,bool linked,int column)
        {
            if(a.y<roadTop-5 || b.y>roadBottom) return;
            bool past=endLevel<NextLevel;
            if(linked && endLevel==NextLevel) {
                float length=Vector2.Distance(a,b)*RouteLight(column);
                if(length<=0) return;
                var saved=GUI.matrix;
                float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                GUI.matrix=saved*Matrix4x4.TRS(a,Quaternion.Euler(0,0,angle),Vector3.one);
                Box(0,-5,length,10,Hex(0xfce6a3));
                Box(0,-3,length,6,Hex(0x007965));
                GUI.matrix=saved;
                return;
            }
            Color ink=past?Hex(0x83817a):Hex(0x643b27);
            int n=Mathf.CeilToInt(Vector2.Distance(a,b)/14);
            for(int i=1;i<n;i++) {
                var p=Vector2.Lerp(a,b,(float)i/n);
                if(p.y<roadTop-4) break;
                Disc(p,3.6f,ink);
            }
        }

        internal bool Cleared(int row,int column) => row>0 && campaign.Column(row)==column &&
            (row<campaign.Row || campaign.OnMap);

        static void CheckMark(Vector2 center,float size)
        {
            Disc(center,size+2,Hex(0xfff2c8));
            Disc(center,size,Hex(0x00664c));
            var saved=GUI.matrix;
            var corner=center+new Vector2(-.16f,.36f)*size;
            GUI.matrix=saved*Matrix4x4.TRS(corner,Quaternion.Euler(0,0,-45),Vector3.one);
            float half=size*.14f;
            Box(-half,-half,size*1.12f,2*half,Color.white);
            Box(-half,-size*.65f,2*half,size*.65f,Color.white);
            GUI.matrix=saved;
        }

        internal string DecisionHint()
        {
            int row=campaign.Row+1;
            if(!Campaign.HasRouteChoices(campaign.RulesVersion) || !((row>=5 && row<=7) || (row>=9 && row<=11))) return null;
            int count=0;
            string rooms="";
            for(int col=0;col<campaign.Map.Width(row);col++) {
                if(!campaign.CanEnter(col)) continue;
                Room type=campaign.Map.At(row,col);
                if(type==Room.Training || type==Room.Quartermaster || type==Room.Elite) count++;
                if(rooms.Length>0) rooms+=" / ";
                rooms+=type==Room.Elite?"精英":type==Room.Skirmish?"小战":type==Room.Mystery?"问号":RoomName(type);
            }
            return count>=2 ? $"第 {row} 步 · {rooms}" : null;
        }

        // All concentric rims use the same mask so thin rings stay continuous on small screens.
        Texture2D routeDisc;
        void RouteDisc(Vector2 center,float radius,Color color)
        {
            if(!routeDisc) {
                const int side=96;
                routeDisc=new Texture2D(side,side,TextureFormat.RGBA32,false) {
                    filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp
                };
                var pixels=new Color32[side*side];
                for(int y=0;y<side;y++) for(int x=0;x<side;x++) {
                    var delta=new Vector2(x+.5f-side/2,y+.5f-side/2);
                    float alpha=Mathf.Clamp01(side/2-.5f-delta.magnitude);
                    pixels[y*side+x]=new Color32(255,255,255,(byte)(255*alpha));
                }
                routeDisc.SetPixels32(pixels);
                routeDisc.Apply(false,true);
            }
            GUI.color=color;
            GUI.DrawTexture(new Rect(center.x-radius,center.y-radius,2*radius,2*radius),routeDisc);
            GUI.color=Color.white;
        }

        void ActiveRing(Vector2 center,float radius)
        {
            float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*Mathf.PI);
            Color glow=Hex(0xfffeed);
            glow.a=.2f+.25f*pulse;
            RouteDisc(center,radius+18+6*pulse,glow);
            RouteDisc(center+Vector2.up*7,radius+12,Hex(0x65442c));
            RouteDisc(center,radius+14,Hex(0xfffad5));
            RouteDisc(center,radius+11,Hex(0x034840));
            RouteDisc(center,radius+7,Hex(0x1ce7c2));
        }

        void DrawChartRoom(Vector2 center,float radius,Color face,Room room,int column)
        {
            // Flip only the face. The selection ring and hit area stay fixed.
            float t=Mathf.Clamp01((Time.unscaledTime-chartRevealStart-.08f-.04f*column)/.44f);
            var saved=GUI.matrix;
            if(t<1) {
                float width=Mathf.Max(.05f,Mathf.Abs(Mathf.Cos(t*Mathf.PI)));
                float lift=Mathf.Sin(t*Mathf.PI);
                GUI.matrix=saved*Matrix4x4.TRS(center+Vector2.up*(7*lift),Quaternion.identity,
                    new Vector3(width,1+.12f*lift,1));
                center=Vector2.zero;
            }
            RouteDisc(center,radius-7,face);
            if(t<.5f) MapIcon(MapMark.Mystery,center,radius*1.46f);
            else {
                string label=room==Room.Mystery?"奇遇":room==Room.Elite?"大战":"小战";
                Text(center.x-radius,center.y-radius,radius*2,radius*2,label,28,
                    room==Room.Mystery?Hex(0x006755):room==Room.Elite?Red:Ink,true,true);
            }
            if(t<1) GUI.matrix=saved;
        }

        void Badge(Vector2 center,MapMark mark,bool past,bool open,bool done,string title=null,
            Room? revealed=null,int row=-1,int column=0)
        {
            if(center.y<roadTop-104 || center.y>roadBottom+100) return;
            float radius=open?44:mark==MapMark.Boss?43:36;
            if(open) ActiveRing(center,radius);
            else RouteDisc(center+Vector2.up*5,radius+1,past?Hex(0x696868):Hex(0x793b24));
            if(!past && highlight==mark) {
                float edge=radius+(open?17:4);
                RouteDisc(center,edge+6,Hex(0x994509));
                RouteDisc(center,edge+4,Hex(0xffbf00));
                RouteDisc(center,edge,Hex(0xfff5b0));
                if(open) {
                    RouteDisc(center,radius+11,Hex(0x034840));
                    RouteDisc(center,radius+7,Hex(0x1ce7c2));
                }
            }
            RouteDisc(center,radius,past?Hex(0x515256):open?Hex(0x104442):Hex(0x562b24));
            RouteDisc(center,radius-4,past?Hex(0xb6b6b6):Hex(0xffc149));
            Color face=past?Hex(0xdfdfdf):open?Hex(0xfffbe3):Hex(0xffefcc);
            if(revealed.HasValue) DrawChartRoom(center,radius,face,revealed.Value,column);
            else {
                RouteDisc(center,radius-7,face);
                // Keep the fight visible before the player commits to rescuing the rearguard.
                bool rescueFight=mark==MapMark.Rescue && campaign.PairedRescues && campaign.Map.At(row,column)==Room.Skirmish;
                MapIcon(rescueFight?MapMark.Skirmish:mark,center,radius*1.46f,past);
            }
            if(mark==MapMark.Rescue) DrawRescueFlag(center,radius,row,column);
            if(done) CheckMark(center+new Vector2(.75f,.7f)*radius,18);
            if(!past && title!=null && center.y>=roadTop) {
                float w=Mathf.Max(92,title.Length*24+24);
                // Keep the label clear of the active ring in the row below.
                bool beside=!open && center.y+Stride>LevelY(NextLevel)-20 && center.y<LevelY(NextLevel);
                float x=beside ? center.x+radius+14 : center.x-w/2;
                float y=beside ? center.y-20 : center.y+radius+(open?16:9);
                Box(x-2,y-2,w+4,44,Hex(0xffdb8b));
                Box(x,y,w,40,open?Hex(0x064842):Hex(0x482923));
                Text(x,y,w,40,title,24,Paper,true,true);
            }
        }

        void MapNode(int row,int column)
        {
            Vector2 center=MapPoint(row,column);
            if(center.y<roadTop-104 || center.y>roadBottom+100) return;
            Room? revealed=campaign.Revealed(row,column);
            Room room=revealed ?? campaign.Map.At(row,column);
            if(ShowingActIntro && room==Room.Boss) {
                DrawActFort(center);
                return;
            }
            bool open=!StoryPending && row==campaign.Row+1 && campaign.CanEnter(column) && RouteLight(column)>.8f;
            bool history=row==campaign.Map.HistoricalRow;
            MapMark mark=history ? MapMark.Story : room==Room.Boss ? MapMark.Boss :
                campaign.Map.FlagAt(row,column)!=YilingTeam.None ? MapMark.Rescue :
                open && campaign.PursuitAt(row,column)!=Encounter.None ? MapMark.Pursuit : (MapMark)room;
            string title=history ? (campaign.Jieting?"街亭设防":campaign.HistoryTitle) :
                room==Room.Boss ? campaign.BossName : null;
            Badge(center,mark,row<=campaign.Row,open,Cleared(row,column),title,revealed,row,column);
        }

        void DrawRouteClouds()
        {
            // Restore the skyline above the opaque band. Roads, badges and ticks
            // move together behind its uneven lower edge at their normal size.
            float sky=CloudLine-MapTop;
            float fraction=sky/(MapBottom-MapTop);
            GUI.DrawTextureWithTexCoords(new Rect(0,MapTop,Width,sky),mapArt,new Rect(0,1-fraction,1,fraction));
            // The continuous part of the cloud is 56% down the source texture.
            const float cloudHeight=160;
            GUI.DrawTexture(new Rect(0,CloudLine-.56f*cloudHeight,Width,cloudHeight),routeClouds);
        }

        string WithBonuses(string title)
        {
            if(campaign.AttackBonus>0) title+=$"   士气 +{campaign.AttackBonus}";
            if(campaign.GuardBonus>0) title+=$"   阵势 +{campaign.GuardBonus}";
            return title;
        }

        float roadTop, roadBottom;
        void DrawRoute(float top,float bottom)
        {
            roadTop=top;
            roadBottom=bottom;
            var map=campaign.Map;
            for(int row=0;row<map.BossRow;row++) {
                if(StoryAfter(row)) {
                    var stop=StoryPoint(row);
                    if(row>0) for(int i=0;i<map.Width(row);i++)
                        Road(MapPoint(row,i),stop,StoryLevel(row),campaign.Column(row)==i,0);
                    for(int j=0;j<map.Width(row+1);j++)
                        Road(stop,MapPoint(row+1,j),RouteLevel(row+1),row==campaign.Row && campaign.CanEnter(j),j);
                } else if(row>0) {
                    for(int i=0;i<map.Width(row);i++)
                        for(int j=0;j<map.Width(row+1);j++)
                            if(map.Linked(row,i,j)) Road(MapPoint(row,i),MapPoint(row+1,j),
                                RouteLevel(row+1),campaign.Column(row)==i,j);
                }
            }
            for(int row=1;row<=map.BossRow;row++)
                for(int i=0;i<map.Width(row);i++) MapNode(row,i);
            if(OpeningName!=null) DrawStoryStop(0);
            foreach(int row in StoryStops) DrawStoryStop(row);
        }

        void DrawStoryStop(int row)
        {
            int level=StoryLevel(row);
            bool past=level<NextLevel;
            Badge(StoryPoint(row),MapMark.Story,past,level==NextLevel && RouteLight(0)>.8f,past,StoryName(row));
        }

        void DrawCampaign()
        {
            Event e=Event.current;
            if(Inspecting && e.type!=EventType.Repaint && e.type!=EventType.Layout) { Overlay(); return; }
            if(ShowingMap && e.button==0) MapInput(e.type,e.mousePosition,e.delta.y);
            if(game!=null) return;
            bool map=ShowingMap;
            if(map && e.type==EventType.Repaint) {
                GUI.DrawTexture(new Rect(0,MapTop,Width,MapBottom-MapTop),mapArt);
                DrawRoute(CloudLine,MapBottom);
                DrawRouteClouds();
            }
            PanelBand(0,MapTop);
            bool blocked=dialog!=GameDialog.None || Inspecting;
            string title=campaign.Shopping?"军需官":campaign.ActName;
            int year=map ? ActYear : 0;
            bool roster=map && campaign.Yiling;
            bool mapControls=map && !blocked && !Replaying && !StoryPanel;
            if(mapControls && !roster && campaign.BookChapter>=0 && Click(new Rect(0,0,144,MapTop))) {
                OpenChronicle(campaign.BookChapter);
                return;
            }
            if(year!=0) {
                Text(6,2,142,42,title,title.Length>4?26:30,Gold,true,true);
                Text(6,44,142,36,year<0?$"前{-year}年":$"{year}年",24,Gold,true);
            } else if(campaign.Yiling && !campaign.Shopping) {
                Text(8,2,134,41,title,27,Gold,true,true);
                Text(8,43,134,35,"接应 "+campaign.RescueCount+"/6",22,Gold,true);
            } else Text(16,0,132,MapTop,title,title.Length>4?25:31,Gold,false,true);
            string progress=$"第{campaign.Act}/{Campaign.Acts}关 · {campaign.Step}/{RouteMap.Steps}步";
            float span=campaign.HasQuartermasters?208:328;
            if(Campaign.HasCampChoices(campaign.RulesVersion)) {
                Text(148,6,span,42,progress,FitLabel(progress,span,24),Paper,true);
                string hp=$"生命 {campaign.Health}/{campaign.HealthLimit}";
                Text(148,49,span,40,hp,FitLabel(hp,span,24),Jade,true);
            } else Text(148,0,span,MapTop,progress,24,Paper,true);
            if(campaign.HasQuartermasters) {
                float x=map && !Replaying ? 360 : 380;
                float w=map && !Replaying ? 120 : 180;
                string merit=campaign.Merit.ToString();
                if(!roster) Text(x,6,w,40,campaign.Shopping?"军需":"军功",23,Gold,true);
                float y=roster ? 8 : 48;
                Coin(x+4,y+2,34);
                Text(x+40,y,w-42,38,merit,FitLabel(merit,w-42,24,true),Gold,true,true);
                if(roster) {
                    Text(x,49,w,40,"接应 "+campaign.RescueCount+"/6",22,Gold,true);
                    if(mapControls && (Click(new Rect(x,0,w,MapTop)) || Click(new Rect(0,0,144,MapTop)))) {
                        yilingRoster=!yilingRoster;
                        mapPressed=panning=false;
                    }
                }
            }
            if(map && !Replaying && !StoryPanel && !yilingRoster) MapDeckButton(!blocked);
            if(Replaying) {
                if(Button(580,12,122,64,WatchOnly?"返回":"接管",true)) StopReplay();
            } else if(HeaderButton(options:true,MapTop,!blocked)) return;

            if(!map) {
                if(campaign.FinalReady) return;
                if(blocked || campaign.Recalled) { Overlay(); return; }
                if(campaign.ExtraTraining && trainingPage<0) {
                    trainingOrder=campaign.DeckDisplayOrder();
                    trainingPage=0;
                    trainingCard=-1;
                }
                if(campaign.Visit!=null) DrawVisit();
                else if(campaign.Shopping) DrawShop();
                else if(campaign.AwaitingCamp && trainingPage>=0) DrawTraining();
                else DrawRoomPage();
                return;
            }
            if(briefingOpen && !blocked && !Replaying) { DrawBriefing(); return; }
            if(changpingIntro && !blocked && !Replaying) { DrawChangpingIntro(); return; }
            if(yilingIntro && campaign.Yiling && !blocked && !Replaying) { DrawYilingIntro(); return; }
            if(yilingRoster && !blocked) { DrawYilingRoster(); return; }
            if(ferryBeat>0 && !blocked) { DrawFerryBeat(); return; }
            if(riverBeat>0 && !blocked) { DrawRiverBeat(); return; }
            PanelBand(MapBottom,MapFooter);
            bool enabled=!blocked && !Replaying;
            bool locate=Mathf.Abs(scroll-FocusScroll)>10;
            bool details=!locate && !StoryPending;
            string hint="";
            if(details && (campaign.AttackBonus>0 || campaign.GuardBonus>0))
                hint=WithBonuses("下一战");
            if(details && campaign.Row+1==campaign.Map.BossRow)
                hint=WithBonuses("迎战"+campaign.BossName);
            bool notifying=!locate && Time.unscaledTime<until;
            if(notifying) hint=notice;
            string effects=!locate ? campaign.MarchEffects : "";
            string leak=Campaign.HasScoutPursuit(campaign.RulesVersion) ? "军机泄露" : "斥候报信";
            const float hintWidth=Width-48;
            bool showEffects=effects.Length>0 || (!locate && campaign.ScoutPenaltyBattles>0);
            bool legendOnly=!locate && !showEffects && string.IsNullOrEmpty(hint);
            legendInset=legendOnly ? 0 : 74;
            if(showEffects) {
                string penalty=$"{leak} · 阵势 −1   剩余 {campaign.ScoutPenaltyBattles} 战";
                if(!notifying && effects.Length>0 && campaign.ScoutPenaltyBattles>0) hint=penalty;
                string second=effects.Length>0 ? effects : penalty;
                Text(24,MapBottom+3,hintWidth,36,hint,FitLabel(hint,hintWidth,23,true),Jade,true,true);
                Text(24,MapBottom+38,hintWidth,37,second,FitLabel(second,hintWidth,23,true),effects.Length>0?Gold:Coral,true,true);
            } else if(!legendOnly) {
                float width=locate?482:hintWidth;
                Text(24,MapBottom+4,width,72,hint,FitLabel(hint,width,26,true),Jade,true,true);
            }
            if(locate && Button(272,MapBottom+6,176,60,"定位",false,enabled)) FocusRoute();
            if(!legendOnly) Box(20,MapBottom+72,680,2,Rule);
            for(int i=0;i<LegendCount;i++) {
                Rect cell=LegendRect(i);
                var mark=LegendMark(i);
                bool selected=highlight==mark;
                if(selected) {
                    Fill(cell,Rule);
                    Box(cell.x,cell.yMax-6,cell.width,6,Gold);
                } else if(enabled && cell.Contains(e.mousePosition)) Fill(cell,Panel);
                MapIcon(mark,new Vector2(cell.center.x,cell.y+(legendOnly?60:24)),legendOnly?68:44);
                Text(cell.x,cell.y+(legendOnly?98:43),cell.width,40,markNames[(int)mark],25,selected?Gold:Paper,true,selected);
            }
            if(blocked) Overlay();
        }

        void StoryArt(Rect rect,int index)
        {
            if(index==0) DrawCardIcon(Card.Fury,rect);
            else Tile(rect,cardsB,11,3); // 羽扇
        }

        // The map and all its input are inactive for the duration of a visit.
        void DrawRoomPage()
        {
            bool history=campaign.HistoricalEvent;
            if(history && campaign.Yiling) { DrawYilingCouncil(); return; }
            if(history && campaign.Yongwang) { DrawFerryCouncil(); return; }
            if(history && campaign.Wujiang) { DrawRiverOrder(); return; }
            bool camp=campaign.Current==Room.Training;
            int scene=!history ? (camp?0:1) :
                campaign.Changping?2:campaign.Council?3:campaign.Jieting?4:5;
            float artHeight=Mathf.Min(480,450+(height-MinHeight)*.45f);
            if(history && campaign.HasThirdOrder) artHeight-=110;
            if(history && campaign.Council) artHeight-=72;
            bool order=campaign.Decision!=XiangfanEvent.None;
            if(order) scene=6+(int)campaign.Decision-1;
            var uv=CellUV(scene,3,3,.012f);
            float trim=uv.height*(1-artHeight/480)*.5f;
            uv.y+=trim;
            uv.height-=2*trim;
            if(history && campaign.Bitiguan) {
                artHeight=268;
                BitiScene(MapTop,artHeight);
            } else if(history && campaign.Tongguan) {
                artHeight=310;
                TongguanScene(MapTop,artHeight);
            } else if(history && campaign.Tumu) {
                artHeight=282;
                TumuScene(MapTop,artHeight);
            } else if(history && campaign.Mobei) {
                artHeight=336;
                GUI.DrawTextureWithTexCoords(new Rect(0,MapTop,Width,artHeight),mobeiStory,new Rect(0,.52f,1,.467f));
            } else if(history && campaign.Yian) {
                artHeight=300;
                GUI.DrawTextureWithTexCoords(new Rect(0,MapTop,Width,artHeight),yianStory,new Rect(0,.375f,1,.625f));
            } else GUI.DrawTextureWithTexCoords(new Rect(0,MapTop,Width,artHeight),chapters,uv);
            float top=MapTop+artHeight;
            Box(0,top,Width,4,Gold);
            float space=MapBottom-top;
            float extra=space-570;
            string title=history?campaign.HistoryTitle:RoomName(campaign.Current);
            bool fixedTop=campaign.AwaitingDecision && (campaign.Bitiguan || campaign.Tongguan || campaign.Tumu ||
                campaign.Mobei || campaign.Yian || campaign.FanOrder);
            float heading=top+18+(fixedTop?0:extra*.13f);
            Text(0,heading,Width,82,title,48,Gold,true,true);
            for(int i=0;i<2;i++) {
                Box(i==0?62:496,heading+39,162,2,Rule);
                Disc(new Vector2(i==0?223:497,heading+40),6,Gold);
            }
            if(campaign.AwaitingCamp) {
                DrawCamp(top,extra);
                return;
            }
            if(campaign.AwaitingDecision) {
                if(campaign.FanOrder) DrawRelicOrders(top,space,Campaign.FanLabels,Campaign.FanDetails);
                else if(campaign.Bitiguan) DrawBitiOrder(top,space);
                else if(campaign.Tongguan) DrawTongguanOrder(top,space);
                else if(campaign.Tumu) DrawTumuOrder(top,space);
                else if(campaign.Mobei) DrawMobeiOrder(top,space);
                else if(campaign.Yian) DrawYianOrder(top,space);
                else DrawDecision(top,extra);
                return;
            }

            if(history && campaign.Changping) { DrawChangpingOrder(top,space); return; }
            bool recall=campaign.NorthernExpedition && campaign.Obeyed==true;
            float mid=top+space*(history ? .38f : .55f);
            if(!history) RoomIcon(campaign.Current,new Vector2(360,mid-52),136);
            else if((campaign.Council && campaign.SupportedMaSu==true) || (campaign.NorthernExpedition && !recall && !campaign.Deadline)) {
                if(campaign.Council) HoldItem(new Rect(22,mid-102,676,space*.62f+22),new Offer(Treasure.FeatherFan,0));
                StoryArt(new Rect(310,mid-102,100,100),campaign.Council?1:0);
            }
            else {
                string outcome=campaign.Deadline?"限日进兵":campaign.Bitiguan ? BitiOrders[(int)campaign.Advance-1] : campaign.Tongguan ? (campaign.HoldPass==true?"留关坚守":"领兵出关") : campaign.Tumu ? TumuOrders[(int)campaign.RescueOrder-1] : campaign.Mobei ? MobeiOrders[(int)campaign.MarchOrder-1] : campaign.Yian ? (campaign.Order==YianOrder.GuardCamp?"坚守秦营":campaign.Order==YianOrder.Unite?"合兵迎敌":"回师遇伏") : order ? "军令已下" :
                    campaign.Council ? "保留异议" : recall ? "奉旨班师" :
                    campaign.Summit==true ? "据守山顶" : "守城中";
                Text(0,mid-94,Width,90,outcome,37,Jade,true,true);
            }
            if(history) {
                Lines(22,mid+8,676,90,OrderReply,27,Gold,true);
                Lines(22,mid+102,676,space*.62f-180,campaign.EventText,26,Paper,true);
            } else Text(22,mid+38,676,140,campaign.EventText,29,Paper,true);
            if(history && !order && !recall) {
                string hint=campaign.Council?"议事结束，选择行军路线":
                    "下一战 · "+campaign.BossName;
                if(Campaign.HasChapterCards(campaign.RulesVersion) && !campaign.Council) {
                    if(campaign.Archer && campaign.Yian) hint="获胜且桓齮生还，可选「神射」";
                    if(campaign.Archer && campaign.Tumu && campaign.RescueOrder==TumuOrder.Both)
                        hint="救出天子且张辅生还，获胜可选「箭无虚发」";
                    if(campaign.Infantry && campaign.Bitiguan) hint="三轮内击破金甲武士，获胜可选「一剑开天」";
                    if(campaign.Shield && campaign.Jieting) hint=campaign.Summit==true ?
                        "击败张郃可选「死战不退」，守满撤离可选「不屈」" : "击败张郃可选「万夫莫开」";
                    if(campaign.Profession==StarterSet.Cavalry) {
                        if(campaign.Mobei && campaign.MarchOrder==MobeiOrder.Vanguard) hint="封狼居胥可选「千里冲锋」";
                        if(campaign.Tongguan && campaign.HoldPass==false) hint="击败崔乾祐可选「长驱直入」";
                    }
                }
                Text(0,MapBottom-70-extra*.06f,Width,62,hint,26,Jade,true,true);
            }
            Box(36,MapBottom,648,2,Rule);
            string proceed=recall?(campaign.Act==Campaign.Acts?(Campaign.HasFinalBoss(campaign.RulesVersion)?"班师 · 三关告捷":"班师 · 通关结算"):"进入下一关"):"继续行军";
            if(Button(48,MapBottom+35,624,94,proceed,true,!Replaying)) ContinueRoute();
        }

        internal int visitSelection=-1;
        int visitPage;
        internal void SubmitVisit(int index,int replace=-1)
        {
            if(!Replaying && replace<0 && campaign.TreasureFull && campaign.VisitGift(index).HasValue) {
                swapVisit=index;
                treasureStep=TreasureStep.Pick;
                return;
            }
            if(!campaign.ChooseVisit(index,replace)) return;
            visitSelection=-1;
            visitPage=0;
        }

        void DrawVisit()
        {
            var visit=campaign.Visit;
            var kind=visit.Kind;
            float y=MapTop+(height-MapTop-1090)/2;
            DialogFrame(new Rect(34,y,652,1090));
            SceneStrip scene=kind==Campaign.RoadKind.Zhao || kind==Campaign.RoadKind.Memorial ? SceneStrip.Victory :
                kind==Campaign.RoadKind.Tomb || kind==Campaign.RoadKind.Ruins || kind==Campaign.RoadKind.General ||
                kind==Campaign.RoadKind.Letter || kind==Campaign.RoadKind.Ferry ||
                kind==Campaign.RoadKind.EmptySeat || kind==Campaign.RoadKind.Rearguard ? SceneStrip.Rain :
                kind==Campaign.RoadKind.Jiangdong || kind==Campaign.RoadKind.Baidi ? SceneStrip.Fortress :
                kind==Campaign.RoadKind.Smith || kind==Campaign.RoadKind.Station || kind==Campaign.RoadKind.Bridge ? SceneStrip.Fortress : SceneStrip.Camp;
            Banner(y,scene,campaign.CurrentRescue!=YilingTeam.None?"夷陵军情":visit.Origin ?? (kind==Campaign.RoadKind.Zhao?"长平旧事":"行军途中"),visit.Title);
            if(!campaign.AwaitingVisit) {
                Icon(Symbol.Flag,360,y+360,148);
                Lines(62,y+474,596,220,campaign.EventText,30,Paper,true);
                Text(56,y+730,608,60,$"我方生命  {campaign.Health} / {campaign.HealthLimit}     军功  {campaign.Merit}",26,Jade,true,true);
                if(Button(68,y+972,584,82,"继续行军",true,!Replaying)) ContinueRoute();
                return;
            }
            string story=visit.Story;
            if(kind==Campaign.RoadKind.EmptySeat && visitSelection==0 && !visit.Picking)
                story=Battle.TreasureEffect(Treasure.LegacyOfXiang,DisplayVersion)+"\n"+
                    (campaign.Permanent(Treasure.LegacyOfXiang)?PermanentText:Battle.XiangInscription);
            if(kind==Campaign.RoadKind.Lost && visitSelection>=0 && visitSelection<visit.Options.Count) {
                var relic=visit.Options[visitSelection];
                if(relic.Card.HasValue) story=campaign.CardDetails(relic.Card.Value).Detail;
                if(relic.Item.HasValue) story=Battle.TreasureEffect(relic.Item.Value,DisplayVersion);
            }
            Lines(60,y+176,600,116,story,visit.Origin==null?25:23,Paper,true);
            Box(68,y+299,584,2,Rule);
            var options=visit.Options;
            if(visit.Picking) DrawVisitTargets(visit,y);
            else {
                float top=y+327;
                if(visit.Origin!=null) {
                    Text(68,y+315,584,40,$"我方生命  {campaign.Health} / {campaign.HealthLimit}     军功  {campaign.Merit}",23,Jade,true,true);
                    top+=45;
                }
                if(visit.Find.HasValue) {
                    var item=visit.Find.Value;
                    HoldItem(new Rect(62,top,596,184),new Offer(item,0));
                    DrawTreasure(item,new Rect(83,top+35,136,136));
                    Text(247,top+12,388,65,Battle.TreasureTitles[(int)item],32,Gold,false,true);
                    Paragraph(235,top+73,390,104,Battle.TreasureEffect(item,DisplayVersion),24,Jade);
                    if(campaign.Permanent(item)) {
                        Text(60,top+181,600,42,"【永久】不可丢弃，不可上缴。",24,Gold,true,true);
                        top+=38;
                    }
                    if(campaign.TreasureFull) {
                        Text(60,top+181,600,42,"宝物已满  12/12",24,Coral,true,true);
                        top+=38;
                    }
                    top+=218;
                }
                float stride=(y+943-top)/options.Count;
                for(int i=0;i<options.Count;i++) {
                    var option=options[i];
                    bool chosen=visitSelection==i, locked=option.Lock!=null;
                    var r=new Rect(62,top+i*stride+(stride-132)/2,596,132);
                    PixelPanel(r,chosen?Gold:Rule,chosen?Hex(0x304759):Panel,7);
                    float x=r.x+24;
                    var icon=new Rect(x,r.y+22,88,88);
                    if(option.Item.HasValue) {
                        HoldItem(r,new Offer(option.Item.Value,0));
                        DrawTreasure(option.Item.Value,icon);
                        x+=104;
                    }
                    if(option.Card.HasValue) { DrawCardIcon(option.Card.Value,icon); x+=104; }
                    Text(x,r.y+8,r.xMax-x-54,50,option.Label,30,locked?Grey:Gold,false,true);
                    string detail=option.Detail+(locked?"\n"+option.Lock:"");
                    float w=r.xMax-x-16;
                    Text(x,r.y+56,w,65,detail,FitLabel(detail,w,24),locked?Grey:Paper);
                    if(chosen) Icon(Symbol.Check,r.xMax-40,r.y+37,44);
                    else Diamond(r.xMax-36,r.y+35,7,locked?Rule:Jade);
                    if(!Replaying && !locked && Click(r)) visitSelection=i;
                }
            }
            bool ready=visitSelection>=0 && visitSelection<options.Count;
            string label=ready ? "确认 · "+options[visitSelection].Label : "请选择一项";
            if(ready && visit.Confirmation!=null && visitSelection<options.Count-1)
                label="确认"+visit.Confirmation+" · "+options[visitSelection].Label;
            if(ready && campaign.TreasureFull && campaign.VisitGift(visitSelection).HasValue) label="选择替换";
            if(Button(68,y+972,584,82,label,ready,ready && !Replaying)) SubmitVisit(visitSelection);
        }

        void DrawVisitTargets(Campaign.RoadVisit visit,float y)
        {
            const int size=8;
            var options=visit.Options;
            int pages=(options.Count+size-1)/size;
            int start=visitPage*size, count=Mathf.Min(size,options.Count-start);
            for(int i=0;i<count;i++) {
                int index=visit.TargetIndex(start+i), row=i/4, across=Mathf.Min(4,count-row*4);
                float x=360-64+(i%4-(across-1)*.5f)*148;
                float top=y+331+row*205+(count<=4?90:0);
                var option=options[index];
                bool chosen=index==visitSelection;
                var rect=new Rect(x,top,128,182);
                if(option.Card.HasValue) SmallCard(option.Card.Value,new Rect(x,top,128,128),chosen,option.Innate,option.Retained);
                else {
                    PixelPanel(rect,chosen?Jade:Rule,Panel,6);
                    if(option.Item.HasValue) {
                        HoldItem(rect,new Offer(option.Item.Value,0));
                        DrawTreasure(option.Item.Value,new Rect(x+12,top+12,104,104));
                    }
                    else Icon(Symbol.Back,x+64,top+66,78);
                    Text(x,top+122,128,52,option.Label,FitLabel(option.Label,120,23,true),Gold,true,true);
                }
                if(option.Lock!=null) {
                    Fill(rect,new Color(.07f,.12f,.14f,.45f));
                    Text(x,top+59,128,48,option.Lock,21,Paper,true,true);
                } else if(!Replaying && Click(rect)) visitSelection=index;
            }
            if(pages>1) {
                if(Button(68,y+742,146,60,"上一页",false,visitPage>0 && !Replaying)) { visitPage--; visitSelection=-1; }
                if(Button(506,y+742,146,60,"下一页",false,visitPage+1<pages && !Replaying)) { visitPage++; visitSelection=-1; }
                Text(222,y+742,276,60,$"{visitPage+1} / {pages}",25,Jade,true);
            }
            string detail=visitSelection<0 ? "点选查看详情，确认后生效" : options[visitSelection].Detail;
            Paragraph(68,y+810,584,144,detail,detail.Length>80?19:23,Paper);
        }

        void DrawCamp(float top,float extra)
        {
            float y=top+112+extra*.28f;
            Text(0,y,Width,76,$"我方生命  {campaign.Health} / {campaign.HealthLimit}      牌库  {campaign.Deck.Count} 张",30,Jade,true,true);
            y=top+218+extra*.52f;
            bool canTrain=campaign.Deck.Count>0;
            if(Button(48,y,624,86,"个人训练",true,canTrain && !Replaying)) OpenTraining();
            Text(16,y+90,688,60,canTrain?"从牌库中永久移除一张牌":"牌库已空",25,Gold,true);
            y=top+394+extra*.81f;
            bool burned=campaign.Owns(Treasure.BurnBoats);
            if(Button(48,y,624,86,burned?"离开营地":"休整",false,!Replaying)) campaign.Rest();
            string gain=campaign.RestAmount==0?"生命已满":$"本次恢复 {campaign.RestAmount} 点";
            Text(16,y+90,688,60,burned?"焚舟军令 · 无法休整":"恢复生命上限的 20%  ·  "+gain,25,Paper,true);
            Box(36,MapBottom+6,648,2,Rule);
            Text(0,MapBottom,Width,MapFooter,"每次到达营地只能选择一项",25,Jade,true);
        }

        internal void OpenTraining()
        {
            if(Replaying || !campaign.AwaitingCamp || campaign.Deck.Count==0) return;
            trainingOrder=campaign.DeckDisplayOrder();
            trainingPage=0;
            trainingCard=-1;
        }

        internal void SelectTrainingCard(int index)
        {
            if(trainingPage>=0 && index>=0 && index<campaign.Deck.Count) trainingCard=index;
        }

        internal void ConfirmTraining()
        {
            if(trainingPage<0 || Replaying || !campaign.Train(trainingCard)) return;
            trainingPage=trainingCard=-1;
            if(campaign.ExtraTraining) OpenTraining();
        }

        void DrawTraining()
        {
            const int pageSize=12;
            int count=campaign.Deck.Count, pages=(count+pageSize-1)/pageSize;
            Text(0,MapTop+10,Width,74,"个人训练",42,Gold,true,true);
            Text(0,MapTop+85,Width,52,campaign.ExtraTraining?$"可再移除一张 · 100 军功（现有 {campaign.Merit}）":"选择一张牌永久移除，长按查看详情",25,Paper,true);
            int start=trainingPage*pageSize, shown=Mathf.Min(pageSize,count-start);
            int rows=(shown+3)/4;
            float top=MapTop+150+(MapBottom-MapTop-252-rows*228)/2;
            for(int i=0;i<shown;i++) {
                int index=trainingOrder[start+i], row=i/4, across=Mathf.Min(4,shown-row*4);
                float x=Width/2-74+(i%4-(across-1)*.5f)*167;
                float y=top+row*228;
                var card=campaign.Deck[index];
                bool innate=campaign.IsInnate(index);
                bool retained=campaign.IsRetained(index);
                SmallCard(card,new Rect(x,y,148,148),index==trainingCard,innate,retained);
                if(CardClick(new Rect(x,y,148,202),card,innate,retained)) SelectTrainingCard(index);
            }
            float bar=MapBottom-97;
            if(pages>1) {
                if(Button(36,bar,155,68,"上一页",false,trainingPage>0)) { trainingPage--; trainingCard=-1; }
                if(Button(529,bar,155,68,"下一页",false,trainingPage+1<pages)) { trainingPage++; trainingCard=-1; }
                Text(195,bar,330,68,$"第 {trainingPage+1} / {pages} 页",25,Paper,true);
            } else Text(0,bar,Width,68,$"牌库  ·  {count} 张",25,Grey,true);
            Box(36,MapBottom,648,2,Rule);
            string hint=trainingCard<0?"尚未选牌":$"将永久移除一张「{DisplayedCard(campaign.Deck[trainingCard]).Name}」";
            Text(0,MapBottom+3,Width,60,hint,26,trainingCard<0?Grey:Gold,true);
            if(Button(36,MapBottom+65,230,84,campaign.ExtraTraining?"结束训练":"返回营地",false,!Replaying)) {
                if(campaign.ExtraTraining) campaign.Rest();
                trainingPage=trainingCard=-1;
                return;
            }
            if(Button(286,MapBottom+65,398,84,campaign.ExtraTraining?"支付并移除":"确认移除",true,!Replaying && trainingCard>=0)) ConfirmTraining();
        }

        void DrawYianOrder(float top,float space)
        {
            Lines(22,top+114,676,100,"桓齮道：「{玩家}，李牧避战，我亲率主力攻肥。\n你留下，替我守住大营。」",30,Paper,true);
            float step=(space-222)/3;
            for(int i=0;i<3;i++) {
                float y=top+224+i*step;
                bool can=i!=1 || campaign.Merit>=Campaign.UniteCost;
                string name=i==0?"领命守营":i==1?"劝阻分兵 · 200 军功":"请命随征";
                if(Button(48,y,624,84,name,i==0,can && !Replaying)) campaign.Decide(i+1);
                string hint=i==0?$"{campaign.CampPenaltyText}，每轮防御 +{3*DisplayScale}。守八轮，第六轮接应桓齮" :
                    i==1?$"现有 {campaign.Merit} 军功。桓齮与两队骑兵一同出战" :
                    $"军功 +100。破绽两轮，桓齮仅剩 {4*DisplayScale} 点生命";
                Text(12,y+87,696,60,hint,24,can?Paper:Coral,true);
            }
            Box(36,MapBottom,648,2,Rule);
            Text(0,MapBottom,Width,MapFooter,"桓齮在场时占据左翼，不能被召唤替换\n保他生还，额外获得「黑鸦哨」",25,Gold,true);
        }

        void DrawRelicOrders(float top,float space,string[] labels,string[] details)
        {
            bool fan=campaign.FanOrder;
            string story=fan?"王平「山道将断。我还能再走一趟，带什么？」":
                campaign.Changping?ChangpingCouncil:RecallOrder;
            // The room heading moves down on tall screens. Keep both lines below it.
            float extra=space-570;
            float start=fan?154:222+extra*.33f;
            if(!fan) Lines(18,top+100+extra*.26f,684,112,story,27,Paper,true);
            else Text(18,top+90,684,60,story,FitLabel(story,678,25),Paper,true);
            float step=(space-start)/labels.Length;
            for(int i=0;i<labels.Length;i++) {
                float y=top+start+i*step;
                string reason=campaign.OrderBlocked(i+1);
                if(Button(48,y,624,step*.56f,labels[i],i==0,!Replaying && reason==null)) {
                    campaign.Decide(i+1);
                    return;
                }
                Text(10,y+step*.56f,700,step*.44f,reason??details[i],23,reason==null?Paper:Coral,true);
            }
            string footer=fan?"山顶士气 −5，每轮粮草 −2，坚守八轮撤离\n撤离时随机失去宝物和非初始牌各一":
                campaign.Changping?"仅破营可选牌，无击杀奖励\n第三轮敌军开始行动后须击败廉颇":"金兀术 400 生命，中军 60 生命护卫\n限日进兵无「怒发冲冠」，获胜不解锁家祭";
            Box(36,MapBottom,648,2,Rule);
            Text(0,MapBottom,Width,MapFooter,footer,24,Jade,true);
        }

        void DrawDecision(float top,float extra)
        {
            bool changping=campaign.Changping, council=campaign.Council, north=campaign.NorthernExpedition;
            bool locked=campaign.Jieting && !council && campaign.SupportedMaSu==true;
            string story,first,cost,second,effect,footer;
            bool special=campaign.ChapterEncounters;
            if(campaign.Decision==XiangfanEvent.Garrison) {
                story="关羽来信「吕蒙称病，江上少见吴船。\n樊城久攻不下，可调荆州守军北上么？」";
                first="调守军北上";
                cost=special?"后续吴军突袭更强，士气 −2":"抽调沿江守军，增援樊城前线";
                second="留兵守荆州";
                effect=special?"后续吴军失去突袭优势":"各处烽火台仍按原部署戒备";
                footer="江面风平浪静，吴军虚实难辨。";
            } else if(campaign.Decision==XiangfanEvent.Commanders) {
                story="糜芳登门「我与士仁误了粮期，认罚。\n我随皇叔多年，如今连你也信不过我？」";
                first="另派将领接防";
                cost=special?"白衣渡江时，吴军两翼次轮停攻":"换掉糜芳、士仁，收回两地兵符";
                second="命二将留任";
                effect="仍由糜芳、士仁守城，催办军资";
                footer="两城扼守归路，前军粮草也全赖此地。";
            } else if(campaign.Decision==XiangfanEvent.Reinforcements) {
                story="关羽的急信迟了三日才到。刘封遣人来问\n「上庸初定，我与孟达可要出兵援樊？」";
                first="遣使上庸求援";
                cost=special?"遭遇曹军援军时，获得一队援骑":"要求刘封、孟达率军支援樊城";
                second="让二将留守";
                effect="由前军独自迎敌";
                footer="信使已备好快马，在帐外等候军令。";
            } else if(changping) {
                story=ChangpingCouncil;
                first="愿用离间计  ·  迎战赵括";
                cost=$"失去 {campaign.StratagemCost} 军功，随机失去 {campaign.TreasureCost} 件宝物";
                second="末将愿破坚壁  ·  迎战廉颇";
                effect=Campaign.HasSc84Balance(DisplayVersion) ?
                    "保留军功和宝物 · 最迟第 4 轮出击，第 6 轮起士气 +1" : "保留军功和全部宝物";
                footer="离间计至多消耗 200 军功和 3 件宝物\n不足时扣除现有数量，锦囊不受影响";
            } else if(council) {
                story="你是诸葛亮亲选的参军，与马谡共事多年。\n诸葛亮「幼常请守街亭。{玩家}，\n你与他相交最久，你以为如何？」";
                first="支持马谡 · 我愿与你共守街亭";
                cost="获得宝物「羽扇」，守关时只能据守山顶";
                second="反对任用 · 军国大事，不可徇私";
                effect="不获得羽扇，抵达街亭后可自行选择阵地";
                footer=campaign.Relics?"山顶士气 −5，每回合粮草 −2，坚守八轮可撤离\n王平可送水、夹击或抢运物资":"此项决定会影响街亭守关战\n羽扇暂无战斗效果";
            } else if(north) {
                story=RecallOrder;
                first="遵旨 · 班师回朝";
                cost="跳过本关守将，保留军功与宝物";
                second="抗旨 · 迎战金兀术";
                effect=campaign.Owns(Treasure.ChampionSeal) ? (campaign.Owns(Treasure.RavenWhistle)?"保留冠军侯印与黑鸦哨":"保留冠军侯印")+"，其余军功宝物尽失，得 3 张怒发冲冠" :
                    campaign.Owns(Treasure.RavenWhistle) ? "保留黑鸦哨，失去全部军功和其余宝物，得 3 张怒发冲冠" :
                    $"失去 {campaign.Merit} 军功和全部 {campaign.Equipment.Count} 件宝物，获得 3 张怒发冲冠";
                footer="怒发冲冠 · 下次伤害翻倍，可叠加\n两层四倍，三层八倍";
            } else {
                story="马谡「居高临下，何愁不胜？」\n王平「可水在山下。将军，守城吧。」";
                first="据守山顶";
                cost="断水绝道 · 每回合粮草 −2，士气 −5";
                second=locked?"守城中 · 已锁定":"守城中 · 迎战张郃";
                effect=locked?"已支持任用马谡，无法选择守城":"没有断水绝道，击败张郃即可过关";
                footer=(campaign.SummitOffersUnyielding ? "山顶坚守八轮撤离，四选一可选「不屈」" : "山顶坚守八轮可撤离，无奖励")+
                    "\n随机失去一件宝物和一张非初始牌";
            }
            if(campaign.HasThirdOrder) {
                string third=changping?"绝其粮道 · 孙子兵法及 100 军功":"限日进兵 · 传国玉玺及 80 军功";
                string terms=changping?"第三轮敌军行动前破三营，或击败廉颇":"四轮内击败金兀术，逾期再失一宝，无选牌";
                DrawRelicOrders(top,570+extra,new[]{first,second,third},new[]{cost,effect,terms});
                return;
            }
            Lines(24,top+100+extra*.26f,672,council?139:112,story,28,Paper,true);
            float y=top+236+extra*.53f;
            if(council) HoldItem(new Rect(48,y,624,150),new Offer(Treasure.FeatherFan,0));
            if(Button(48,y,624,86,first,true,!Replaying)) campaign.Decide(1);
            Text(16,y+90,688,60,cost,25,Gold,true);
            y=top+404+extra*.81f;
            if(locked) {
                Box(48,y,624,86,Panel);
                Text(48,y,624,86,second,27,Grey,true);
            } else if(Button(48,y,624,86,second,false,!Replaying)) campaign.Decide(2);
            Text(16,y+90,688,60,effect,north?23:25,locked?Coral:Paper,true);
            Box(36,MapBottom+6,648,2,Rule);
            Text(0,MapBottom,Width,MapFooter,footer,25,Jade,true);
        }
    }
}
