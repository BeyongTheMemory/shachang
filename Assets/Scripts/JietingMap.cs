using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Campaign campaign;
        internal Campaign Run => campaign;
        Texture2D mapArt => PixelSheet("QMap");
        Texture2D routeClouds => PixelSheet("RouteClouds");
        const float MapTop=88, MapFooter=172, CampInset=98;
        float MapBottom => Mathf.Max(height,MinHeight)-MapFooter;
        float Ridge => MapTop+(MapBottom-MapTop)*.115f;
        float CloudLine => Ridge-12;
        // Fit whole rows between the camp and the ridge when focused, also on tall screens.
        float RouteSpan => MapBottom-CampInset-Ridge-64;
        float Stride => RouteSpan/Mathf.Max(1,Mathf.RoundToInt(RouteSpan/148));
        float MaxScroll => campaign.Map.BossRow*Stride-RouteSpan;
        float FocusScroll => Mathf.Min(MaxScroll,campaign.Row*Stride);
        float scroll, downScroll;
        internal bool Overview;
        internal Room? HighlightedRoom { get; private set; }
        int LegendCount => campaign.HasQuartermasters?5:4;
        int pressedLegend;
        bool mapPressed, panning;
        Vector2 mapDown;
        int trainingPage=-1, trainingCard=-1;
        string ProgressLabel => $"第 {campaign.Act} / {Campaign.Acts} 关     行军 {campaign.Step} / {RouteMap.Steps}";
        static readonly string[] RoomNames={"神秘事件","营房","小型遭遇战","大型遭遇战","军需官","守关主将","出发"};
        string RoomName(Room room) => room==Room.Training && Campaign.HasCampChoices(campaign.RulesVersion)
            ? "营地" : RoomNames[(int)room];

        internal void StartCampaign(int seed,string version=Campaign.Version,int? snapshot=null,StarterSet starters=StarterSet.Cavalry,
            bool? recordedTutorial=null,bool? recordedMemorial=null,int? recordedTian=null)
        {
            ferryBeat=riverBeat=0; yilingIntro=yilingRoster=false;
            currentRun=null;
            playbackRun=false;
            recordedDefeat=null;
            bool tutorial=recordedTutorial ?? (!PreviewClock && journal.tutorialBattlePending &&
                Campaign.HasRandomOpening(version) && starters==StarterSet.Cavalry);
            bool memorial=recordedMemorial ?? (!PreviewClock && Campaign.HasMemorial(version) && journal.northernVictory);
            int tian=recordedTian ?? (!PreviewClock && Campaign.HasTianRewards(version) ? journal.tianUnlocks : 0);
            campaign=new Campaign(seed,version,snapshot ?? (version==Campaign.Version ? journal.shopUnlocks : 0),starters,tutorial,memorial,tian);
            ResetShop();
            mapPressed=false;
            HighlightedRoom=null;
            replay=null;
            cursor=0;
            FocusRoute();
            ShowBattle(null);
            BeginActIntro();
        }

        internal void EnterRoom(int column)
        {
            if(!campaign.Enter(column)) return;
            if(campaign.TutorialOpening && campaign.Fight!=null && !playbackRun && !PreviewClock) {
                journal.introduced=true;
                journal.tutorialBattlePending=false;
                SaveJournal();
            }
            ResetShop();
            visitSelection=-1;
            visitPage=0;
            ShowBattle(campaign.Fight);
        }

        internal void ContinueRoute(int cardChoice=0)
        {
            int previousAct=campaign.Act;
            if(!campaign.Continue(cardChoice) || campaign.Complete) return;
            if(campaign.Row==0) HighlightedRoom=null;
            FocusRoute();
            ShowBattle(campaign.Fight);
            if(campaign.Yongwang && campaign.OnMap && !Replaying && !PreviewClock &&
                (campaign.Row==4 || campaign.Row==9)) ferryBeat=campaign.Row;
            if(campaign.Wujiang && campaign.OnMap && !Replaying && !PreviewClock &&
                (campaign.Row==4 || campaign.Row==10 || campaign.Row==14)) riverBeat=campaign.Row;
            if(campaign.Act!=previousAct) {
                RecordProgress();
                BeginActIntro();
            }
        }

        void FocusRoute()
        {
            Overview=false;
            scroll=FocusScroll;
        }

        internal Vector2 MapPoint(int row,int column)
        {
            int count=campaign.Map.Width(row);
            float step=Overview?(MapBottom-Ridge-92)/campaign.Map.BossRow:Stride;
            float y=MapBottom-(Overview?45:CampInset)-step*row+(Overview?0:scroll);
            float x=Width/2;
            if(count>1) {
                // Leave room for the river on the left and the wider watchtowers on the right.
                x+=(column-(count-1)*.5f)*(count==4?134:180)-12;
                x+=Mathf.Sin(row*2.2f+column*.9f)*(count==4?8:18);
                if(!Overview) y+=Mathf.Sin(row+column*3.1f)*10;
            }
            return new Vector2(x,y);
        }

        internal Rect LegendRect(int index)
        {
            float width=Width/LegendCount;
            return new Rect(index*width,MapBottom+82,width,MapFooter-82);
        }

        internal void MapInput(EventType type,Vector2 point,float wheel=0)
        {
            if(yilingIntro || yilingRoster || ferryBeat>0 || riverBeat>0 || ShowingActIntro || restart || !campaign.OnMap || Replaying) return;
            bool inside=point.x>=0 && point.x<Width && point.y>=MapTop && point.y<MapBottom;
            if(type==EventType.ScrollWheel && inside && !Overview) {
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
                        Room room=(Room)pressedLegend;
                        HighlightedRoom=HighlightedRoom==room?(Room?)null:room;
                    }
                }
                return;
            }
            if(panning && !Overview) scroll=Mathf.Clamp(downScroll+point.y-mapDown.y,0,MaxScroll);
            if(type!=EventType.MouseUp) return;
            mapPressed=false;
            if(panning || !inside) return;
            if(Overview) { FocusRoute(); return; }
            if(point.y<Ridge || mapDown.y<Ridge) return;
            int row=campaign.Row+1;
            for(int i=0;i<campaign.Map.Width(row);i++) {
                var center=MapPoint(row,i);
                if(center.y<Ridge) continue;
                var hit=new Rect(center.x-60,center.y-60,120,120);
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
            // Stepped edges stay sharp at both map zoom levels.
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

        void PursuitIcon(Vector2 center,float radius)
        {
            Icon(Symbol.Flag,center.x+radius*.31f,center.y-radius*.33f,radius*.94f);
            Icon(Symbol.Horse,center.x-radius*.13f,center.y+radius*.08f,radius*1.52f);
            if(Overview) return;
            float x=center.x-35, y=center.y+22;
            Box(x-2,y-2,74,34,Ink);
            Box(x,y,70,30,Gold);
            Box(x+2,y+2,66,26,Hex(0x8c241a));
            Text(x,y,70,30,"追击",22,Paper,true,true);
        }

        string PursuitHint()
        {
            int row=campaign.Row+1;
            for(int col=0;col<campaign.Map.Width(row);col++) {
                var enemy=campaign.PursuitAt(row,col);
                if(enemy==Encounter.None) continue;
                if(enemy==Encounter.FerryScout || enemy==Encounter.MarshRiders)
                    return "追击 · "+(enemy==Encounter.FerryScout?"渡口探骑":"大泽弩骑")+" · 第 "+(campaign.NextPursuitRounds(enemy)+1)+" 轮援军到";
                string name=enemy==Encounter.ZhaoScout ? "赵军斥候" : enemy==Encounter.WeiScout ? "魏军斥候" : "匈奴游骑";
                return $"追击 · {name} · 第 {campaign.NextPursuitRounds(enemy)} 轮末撤离";
            }
            return null;
        }

        void Road(int row,int from,int to)
        {
            var a=MapPoint(row,from);
            var b=MapPoint(row+1,to);
            if(a.y<roadTop-5 || b.y>roadBottom) return;
            bool route=campaign.Column(row)==from && (row==campaign.Row || campaign.Column(row+1)==to);
            if(route) {
                float length=Vector2.Distance(a,b)*RouteLight(to);
                if(length<=0) return;
                var saved=GUI.matrix;
                float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                GUI.matrix=saved*Matrix4x4.TRS(a,Quaternion.Euler(0,0,angle),Vector3.one);
                Box(0,-5,length,10,Hex(0xfce6a3));
                Box(0,-3,length,6,row==campaign.Row?Hex(0x007965):Red);
                GUI.matrix=saved;
                return;
            }
            Color ink=Hex(0x543126);
            ink.a=row<=campaign.Row?.22f:.86f;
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

        static readonly string[] RouteNames={"稳健","补给","强攻"};
        string RouteName(int column) => RouteNames[(int)campaign.Map.Entrance(column)];

        void EntranceLabel(Vector2 center,int column)
        {
            float x=center.x-46, y=center.y+56;
            var style=campaign.Map.Entrance(column);
            Color color=style==RouteMap.Tendency.Steady ? Hex(0x006755) :
                style==RouteMap.Tendency.Supply ? Hex(0x254976) : Hex(0x912e21);
            Box(x-2,y-2,96,40,Ink);
            Box(x,y,92,36,Gold);
            Box(x+2,y+2,88,32,color);
            Text(x,y,92,36,RouteName(column),24,Paper,true,true);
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

        void MapNode(int row,int column)
        {
            Vector2 center=MapPoint(row,column);
            if(center.y<roadTop-90 || center.y>roadBottom+80) return;
            Room? revealed=campaign.Revealed(row,column);
            Room room=revealed ?? campaign.Map.At(row,column);
            if(ShowingActIntro && room==Room.Boss) {
                DrawActFort(center);
                return;
            }
            bool visited=campaign.Column(row)==column;
            bool here=visited && row==campaign.Row;
            bool open=row==campaign.Row+1 && (ShowingActIntro ?
                campaign.Map.Linked(0,0,column) && RouteLight(column)>.8f : campaign.CanEnter(column));
            bool faded=!ShowingActIntro && !visited && !open && row<=campaign.Row+1;
            float radius=Overview?20:open || here?42:room==Room.Boss?44:32;
            Color rim=open?Hex(0x006755):visited?Red:Hex(0x573128);
            Color ivory=Hex(0xffefcc);
            bool match=HighlightedRoom==room;
            float edge=radius+(open || here?8:0);
            if(!Overview) {
                Disc(center+new Vector2(0,4),edge+1,Hex(0x4a2a26));
                Disc(center+new Vector2(0,3),edge,Hex(0xad632d));
            }
            if(match) {
                Disc(center,edge+10,Hex(0x994509));
                Disc(center,edge+8,Hex(0xffc20f));
                Disc(center,edge+2,Hex(0xfff5b0));
            }
            if(open || here) {
                Disc(center,radius+8,ivory);
                Disc(center,radius+6,rim);
                Disc(center,radius+1,Gold);
            }
            Disc(center,radius,rim);
            if(!Overview) {
                float step=Mathf.Round(radius*.16f);
                Disc(center,radius-2,Hex(0xe3a248),step);
                Disc(center-new Vector2(0,2),radius-4,Hex(0xfff9dc),step);
                Disc(center,radius-5,match?Hex(0xffde77):ivory,step);
            } else Disc(center,radius-2.5f,match?Hex(0xffde77):ivory);
            if(here && !Overview) {
                float approach=ShowingActIntro ? ActEase(3.42f,3.93f) : 1;
                if(approach<1) RoomIcon(room,center,radius*1.46f);
                var rider=campaign.Archer ? TroopMesh.Archer(0) : campaign.Shield ? TroopMesh.Shieldman(0) : campaign.Infantry ? TroopMesh.Swordsman(0) : TroopMesh.Rider(0);
                float scale=2*radius/rider.Height;
                GUI.color=new Color(1,1,1,ShowingActIntro?ActEase(3.22f,3.5f):1);
                GUI.DrawTextureWithTexCoords(new Rect(center.x+rider.Left*scale,center.y-radius-4+120*(1-approach),
                    rider.Width*scale,2*radius),campaign.Archer?archerSheet:campaign.Shield?shieldSheet:campaign.Infantry?infantrySheet:riderSheet,rider.UV);
                GUI.color=Color.white;
            } else if(revealed.HasValue) {
                string label=room==Room.Mystery?"奇遇":room==Room.Elite?"大战":"小战";
                Text(center.x-radius,center.y-radius,radius*2,radius*2,label,Overview?15:30,
                    room==Room.Mystery?Hex(0x006755):room==Room.Elite?Red:Ink,true,true);
            } else if(open && campaign.PursuitAt(row,column)!=Encounter.None) {
                PursuitIcon(center,radius);
            } else RoomIcon(room,center,radius*1.46f);
            if(faded || (HighlightedRoom.HasValue && !match && !open && !here))
                Disc(center,radius,new Color(.94f,.86f,.72f,faded && !match ? .67f : .45f));
            if(row==1 && campaign.Row==0 && !Overview && !ShowingActIntro && Campaign.HasRouteChoices(campaign.RulesVersion))
                EntranceLabel(center,column);
            if(campaign.Map.FlagAt(row,column)!=YilingTeam.None)
                DrawRescueFlag(center,radius,row,column);
            if(Cleared(row,column))
                CheckMark(center+new Vector2(.75f,.7f)*radius,Overview?11:17);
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
            for(int row=0;row<map.BossRow;row++)
                for(int i=0;i<map.Width(row);i++)
                    for(int j=0;j<map.Width(row+1);j++)
                        if(map.Linked(row,i,j)) Road(row,i,j);
            for(int row=0;row<=map.BossRow;row++)
                for(int i=0;i<map.Width(row);i++) MapNode(row,i);
        }

        void DrawCampaign()
        {
            Event e=Event.current;
            if(campaign.OnMap && e.button==0) MapInput(e.type,e.mousePosition,e.delta.y);
            if(game!=null) return;
            if(campaign.OnMap && e.type==EventType.Repaint) {
                GUI.DrawTexture(new Rect(0,MapTop,Width,MapBottom-MapTop),mapArt);
                DrawRoute(CloudLine,MapBottom);
                DrawRouteClouds();
            }
            PanelBand(0,MapTop);
            string title=campaign.Shopping?"军需官":campaign.ActName;
            if(campaign.Yiling && !campaign.Shopping) {
                Text(8,2,134,41,title,27,Gold,true,true);
                Text(8,43,134,35,"接应 "+campaign.RescueCount+"/6",22,Gold,true);
                if(campaign.OnMap && !restart && !Replaying && !yilingIntro && Click(new Rect(0,0,144,MapTop))) {
                    yilingRoster=!yilingRoster;
                    mapPressed=panning=false;
                }
            } else Text(16,0,132,MapTop,title,title.Length>4?25:31,Gold,false,true);
            if(campaign.HasQuartermasters) {
                string progress=campaign.Map.IsExtra(campaign.Row) && !campaign.OnMap
                    ? "额外房间 · 不计步" : $"第 {campaign.Act}/{Campaign.Acts} 关   {campaign.Step}/{RouteMap.Steps} 步";
                if(Campaign.HasCampChoices(campaign.RulesVersion)) {
                    Text(148,4,248,40,progress,23,Paper,true);
                    Text(148,43,248,38,$"我方生命  {campaign.Health} / {campaign.HealthLimit}",23,Jade,true);
                } else Text(148,0,248,MapTop,progress,25,Paper,true);
                Coin(404,24,40);
                Text(450,0,128,MapTop,(campaign.Shopping?"军需 ":"军功 ")+campaign.Merit,24,Gold,false,true);
            } else Text(164,0,402,MapTop,ProgressLabel,27,Paper,true);
            if(Replaying) {
                if(Button(580,12,122,64,WatchOnly?"返回":"接管",true)) StopReplay();
            } else if(Button(580,12,122,64,"重开",false,!restart)) OpenRestart();

            if(!campaign.OnMap) {
                if(campaign.FinalReady) return;
                if(restart || campaign.Recalled) { Overlay(); return; }
                if(campaign.Visit!=null) DrawVisit();
                else if(campaign.Shopping) DrawShop();
                else if(campaign.AwaitingCamp && trainingPage>=0) DrawTraining();
                else DrawRoomPage();
                return;
            }
            if(yilingIntro && campaign.Yiling && !restart && !Replaying) { DrawYilingIntro(); return; }
            if(yilingRoster && !restart) { DrawYilingRoster(); return; }
            if(ferryBeat>0 && !restart) { DrawFerryBeat(); return; }
            if(riverBeat>0 && !restart) { DrawRiverBeat(); return; }
            PanelBand(MapBottom,MapFooter);
            bool enabled=!restart && !Replaying;
            bool locate=!Overview && Mathf.Abs(scroll-FocusScroll)>10;
            string hint=Overview?"全图预览 · 点击地图返回":locate?"拖动查看路线，定位返回当前房间":"点青圈前进 · 点图例高亮";
            if(Campaign.HasRouteChoices(campaign.RulesVersion)) {
                if(Overview) hint=$"入口    左 · {RouteName(0)}    中 · {RouteName(1)}    右 · {RouteName(2)}";
                else if(!locate) hint=campaign.Row==0?"稳健多营地 · 补给多军需官 · 强攻多精英":DecisionHint() ?? hint;
            }
            if(HighlightedRoom.HasValue) hint="金圈标出"+RoomName(HighlightedRoom.Value)+" · 再点取消";
            if(!Overview && !locate && (!HighlightedRoom.HasValue || HighlightedRoom==Room.Skirmish))
                hint=PursuitHint() ?? hint;
            if(!Overview && !locate && (campaign.AttackBonus>0 || campaign.GuardBonus>0))
                hint=WithBonuses("下一战");
            if(!Overview && !locate && campaign.Map.IsExtra(campaign.Row+1))
                hint=campaign.Map.HistoricalRow==campaign.Row+1?campaign.HistoryTitle+" · 不计步":"必经"+RoomName(Room.Training)+" · 不计步";
            if(!Overview && !locate && campaign.Row+1==campaign.Map.BossRow)
                hint=WithBonuses("迎战"+campaign.BossName);
            if(!Overview && !locate && (!HighlightedRoom.HasValue || HighlightedRoom==Room.Mystery))
                hint=campaign.MysteryHint ?? hint;
            if(!Overview && !locate && Time.unscaledTime<until) hint=notice;
            string effects=!Overview && !locate ? campaign.MarchEffects : "";
            string leak=Campaign.HasScoutPursuit(campaign.RulesVersion) ? "军机泄露" : "斥候报信";
            if(effects.Length>0) {
                if(campaign.ScoutPenaltyBattles>0) hint=$"{leak} · 阵势 −1   剩余 {campaign.ScoutPenaltyBattles} 战";
                Text(24,MapBottom+3,490,36,hint,FitLabel(hint,490,23,true),Jade,false,true);
                Text(24,MapBottom+38,490,37,effects,FitLabel(effects,490,23,true),Gold,false,true);
            } else if(!Overview && !locate && campaign.ScoutPenaltyBattles>0) {
                Text(24,MapBottom+3,505,36,hint,23,Jade,false,true);
                Text(24,MapBottom+38,505,37,$"{leak} · 阵势 −1   剩余 {campaign.ScoutPenaltyBattles} 战",23,Coral,false,true);
            } else Text(24,MapBottom+4,482,72,hint,FitLabel(hint,482,26,true),Jade,false,true);
            if(Button(526,MapBottom+10,176,60,Overview?"返回":locate?"定位":"查看全图",false,enabled)) {
                if(Overview || locate) FocusRoute();
                else Overview=true;
            }
            Box(20,MapBottom+80,680,2,Rule);
            for(int i=0;i<LegendCount;i++) {
                Rect cell=LegendRect(i);
                bool selected=HighlightedRoom==(Room)i;
                if(selected) Fill(cell,Gold);
                else if(enabled && cell.Contains(e.mousePosition)) Fill(cell,Panel);
                float x=cell.center.x;
                RoomIcon((Room)i,new Vector2(x,MapBottom+107),44);
                Text(x-70,MapBottom+126,140,42,RoomName((Room)i),22,selected?Ink:Paper,true,selected);
            }
            if(restart) Overlay();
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
            float heading=top+18+extra*.13f;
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
                if(campaign.Bitiguan) DrawBitiOrder(top,space);
                else if(campaign.Tongguan) DrawTongguanOrder(top,space);
                else if(campaign.Tumu) DrawTumuOrder(top,space);
                else if(campaign.Mobei) DrawMobeiOrder(top,space);
                else if(campaign.Yian) DrawYianOrder(top,space);
                else DrawDecision(top,extra);
                return;
            }

            bool recall=campaign.NorthernExpedition && campaign.Obeyed==true;
            float mid=top+space*(history ? .48f : .55f);
            if(!history) RoomIcon(campaign.Current,new Vector2(360,mid-52),136);
            else if((campaign.Council && campaign.SupportedMaSu==true) || (campaign.NorthernExpedition && !recall))
                StoryArt(new Rect(289,mid-123,142,142),campaign.Council?1:0);
            else {
                string outcome=campaign.Bitiguan ? BitiOrders[(int)campaign.Advance-1] : campaign.Tongguan ? (campaign.HoldPass==true?"留关坚守":"领兵出关") : campaign.Tumu ? TumuOrders[(int)campaign.RescueOrder-1] : campaign.Mobei ? MobeiOrders[(int)campaign.MarchOrder-1] : campaign.Yian ? (campaign.Order==YianOrder.GuardCamp?"坚守秦营":campaign.Order==YianOrder.Unite?"合兵迎敌":"回师遇伏") : order ? "军令已下" : campaign.Changping ? (campaign.StratagemAccepted==true?"离间计成":"廉颇固守") :
                    campaign.Council ? "保留异议" : recall ? "奉旨班师" :
                    campaign.Summit==true ? "据守山顶" : "守城中";
                Text(0,mid-94,Width,90,outcome,37,Jade,true,true);
            }
            Text(22,mid+38,676,140,campaign.EventText,29,Paper,true);
            if(history && !order) {
                string hint=campaign.Council?"议事结束，选择行军路线":
                    recall?"跳过守关战，保留军功和宝物":"下一战 · "+campaign.BossName;
                Text(0,MapBottom-70-extra*.06f,Width,62,hint,26,Jade,true,true);
            }
            Box(36,MapBottom,648,2,Rule);
            string proceed=recall?(campaign.Act==Campaign.Acts?(Campaign.HasFinalBoss(campaign.RulesVersion)?"班师 · 三关告捷":"班师 · 通关结算"):"进入下一关"):"继续行军";
            if(Button(48,MapBottom+35,624,94,proceed,true,!Replaying)) ContinueRoute();
        }

        int visitSelection=-1, visitPage;
        void SubmitVisit(int index)
        {
            if(!campaign.ChooseVisit(index)) return;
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
                kind==Campaign.RoadKind.Letter || kind==Campaign.RoadKind.Ferry ? SceneStrip.Rain :
                kind==Campaign.RoadKind.Smith || kind==Campaign.RoadKind.Station || kind==Campaign.RoadKind.Bridge ? SceneStrip.Fortress : SceneStrip.Camp;
            Banner(y,scene,campaign.CurrentRescue!=YilingTeam.None?"夷陵军情":visit.Origin ?? (kind==Campaign.RoadKind.Zhao?"长平旧事":"行军途中"),visit.Title);
            if(!campaign.AwaitingVisit) {
                Icon(Symbol.Flag,360,y+360,148);
                Paragraph(62,y+474,596,220,campaign.EventText,30,Paper);
                Text(56,y+730,608,60,$"我方生命  {campaign.Health} / {campaign.HealthLimit}     军功  {campaign.Merit}",26,Jade,true,true);
                if(Button(68,y+972,584,82,"继续行军",true,!Replaying)) ContinueRoute();
                return;
            }
            string story=visit.Story;
            if(kind==Campaign.RoadKind.Lost && visitSelection>=0 && visitSelection<visit.Options.Count) {
                var relic=visit.Options[visitSelection];
                if(relic.Card.HasValue) story=campaign.CardDetails(relic.Card.Value).Detail;
                if(relic.Item.HasValue) story=Battle.TreasureEffect(relic.Item.Value,DisplayVersion);
            }
            Paragraph(60,y+176,600,116,story,visit.Origin==null?25:story.Length>78?19:23,Paper);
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
                    DrawTreasure(item,new Rect(83,top+35,136,136));
                    Text(247,top+12,388,65,Battle.TreasureTitles[(int)item],32,Gold,false,true);
                    Paragraph(235,top+73,390,104,Battle.TreasureEffect(item,DisplayVersion),24,Jade);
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
                    if(option.Item.HasValue) { DrawTreasure(option.Item.Value,icon); x+=104; }
                    if(option.Card.HasValue) { DrawCardIcon(option.Card.Value,icon); x+=104; }
                    Text(x,r.y+8,r.xMax-x-54,50,option.Label,30,locked?Grey:Gold,false,true);
                    string detail=option.Detail+(locked?"\n"+option.Lock:"");
                    float w=r.xMax-x-16;
                    Text(x,r.y+56,w,65,detail,FitLabel(option.Detail,w,24),locked?Grey:Paper);
                    if(chosen) Icon(Symbol.Check,r.xMax-40,r.y+37,44);
                    else Diamond(r.xMax-36,r.y+35,7,locked?Rule:Jade);
                    if(!Replaying && !locked && Click(r)) visitSelection=i;
                }
            }
            bool ready=visitSelection>=0 && visitSelection<options.Count;
            string label=ready ? "确认 · "+options[visitSelection].Label : "请选择一项";
            if(ready && visit.Confirmation!=null && visitSelection<options.Count-1)
                label="确认"+visit.Confirmation+" · "+options[visitSelection].Label;
            if(Button(68,y+972,584,82,label,ready,ready && !Replaying)) SubmitVisit(visitSelection);
        }

        void DrawVisitTargets(Campaign.RoadVisit visit,float y)
        {
            const int size=8;
            var options=visit.Options;
            int pages=(options.Count+size-1)/size;
            int start=visitPage*size, count=Mathf.Min(size,options.Count-start);
            for(int i=0;i<count;i++) {
                int index=start+i, row=i/4, across=Mathf.Min(4,count-row*4);
                float x=360-64+(i%4-(across-1)*.5f)*148;
                float top=y+331+row*205+(count<=4?90:0);
                var option=options[index];
                bool chosen=index==visitSelection;
                var rect=new Rect(x,top,128,182);
                if(option.Card.HasValue) SmallCard(option.Card.Value,new Rect(x,top,128,128),chosen);
                else {
                    PixelPanel(rect,chosen?Jade:Rule,Panel,6);
                    if(option.Item.HasValue) DrawTreasure(option.Item.Value,new Rect(x+12,top+12,104,104));
                    else Icon(Symbol.Back,x+64,top+66,78);
                    Text(x,top+122,128,52,option.Label,FitLabel(option.Label,120,23,true),Gold,true,true);
                }
                if(option.Innate) InnateBadge(x+5,top+90);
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
            Text(16,y+90,688,60,canTrain?"从本局牌库中永久移除一张牌":"牌库已空",25,Gold,true);
            y=top+394+extra*.81f;
            if(Button(48,y,624,86,"休整",false,!Replaying)) campaign.Rest();
            string gain=campaign.RestAmount==0?"生命已满":$"本次恢复 {campaign.RestAmount} 点";
            Text(16,y+90,688,60,"恢复生命上限的 20%  ·  "+gain,25,Paper,true);
            Box(36,MapBottom+6,648,2,Rule);
            Text(0,MapBottom,Width,MapFooter,"每次到达营地只能选择一项",25,Jade,true);
        }

        internal void OpenTraining()
        {
            if(Replaying || !campaign.AwaitingCamp || campaign.Deck.Count==0) return;
            trainingPage=0;
            trainingCard=-1;
        }

        internal void SelectTrainingCard(int index)
        {
            if(trainingPage>=0 && index>=0 && index<campaign.Deck.Count) trainingCard=index;
        }

        internal void ConfirmTraining()
        {
            if(trainingPage>=0 && campaign.Train(trainingCard)) trainingPage=-1;
        }

        void DrawTraining()
        {
            const int pageSize=12;
            int count=campaign.Deck.Count, pages=(count+pageSize-1)/pageSize;
            Text(0,MapTop+10,Width,74,"个人训练",42,Gold,true,true);
            Text(0,MapTop+85,Width,52,"选择一张牌永久移除，长按查看详情",25,Paper,true);
            int start=trainingPage*pageSize, shown=Mathf.Min(pageSize,count-start);
            int rows=(shown+3)/4;
            float top=MapTop+150+(MapBottom-MapTop-252-rows*228)/2;
            for(int i=0;i<shown;i++) {
                int index=start+i, row=i/4, across=Mathf.Min(4,shown-row*4);
                float x=Width/2-74+(i%4-(across-1)*.5f)*167;
                float y=top+row*228;
                var card=campaign.Deck[index];
                SmallCard(card,new Rect(x,y,148,148),index==trainingCard);
                bool innate=campaign.IsInnate(index);
                if(innate) InnateBadge(x+5,y+109);
                if(CardClick(new Rect(x,y,148,202),card,innate)) SelectTrainingCard(index);
            }
            float bar=MapBottom-97;
            if(pages>1) {
                if(Button(36,bar,155,68,"上一页",false,trainingPage>0)) { trainingPage--; trainingCard=-1; }
                if(Button(529,bar,155,68,"下一页",false,trainingPage+1<pages)) { trainingPage++; trainingCard=-1; }
                Text(195,bar,330,68,$"第 {trainingPage+1} / {pages} 页",25,Paper,true);
            } else Text(0,bar,Width,68,$"本局牌库  ·  {count} 张",25,Grey,true);
            Box(36,MapBottom,648,2,Rule);
            string hint=trainingCard<0?"尚未选牌":$"将永久移除一张「{DisplayedCard(campaign.Deck[trainingCard]).Name}」";
            Text(0,MapBottom+3,Width,60,hint,26,trainingCard<0?Grey:Gold,true);
            if(Button(36,MapBottom+65,230,84,"返回营地")) trainingPage=-1;
            if(Button(286,MapBottom+65,398,84,"确认移除",true,trainingCard>=0)) ConfirmTraining();
        }

        void DrawYianOrder(float top,float space)
        {
            Text(22,top+114,676,100,"桓齮道：「李牧避战，我亲率主力攻肥。\n你留下，替我守住大营。」",30,Paper,true);
            float step=(space-222)/3;
            for(int i=0;i<3;i++) {
                float y=top+224+i*step;
                bool can=i!=1 || campaign.Merit>=Campaign.UniteCost;
                string name=i==0?"领命守营":i==1?"劝阻分兵 · 200 军功":"请命随征";
                if(Button(48,y,624,84,name,i==0,can && !Replaying)) campaign.Decide(i+1);
                string hint=i==0?$"士气 −3，每轮防御 +{3*DisplayScale}。守八轮，第六轮接应桓齮" :
                    i==1?$"现有 {campaign.Merit} 军功。桓齮与两队骑兵一同出战" :
                    $"军功 +100。破绽两轮，桓齮仅剩 {4*DisplayScale} 点生命";
                Text(12,y+87,696,60,hint,24,can?Paper:Coral,true);
            }
            Box(36,MapBottom,648,2,Rule);
            Text(0,MapBottom,Width,MapFooter,"桓齮在场时占据左翼，不能被召唤替换\n保他生还，额外获得「黑鸦哨」",25,Gold,true);
        }

        void DrawDecision(float top,float extra)
        {
            bool changping=campaign.Changping, council=campaign.Council, north=campaign.NorthernExpedition;
            bool locked=campaign.Jieting && !council && campaign.SupportedMaSu==true;
            string story,first,cost,second,effect,footer;
            bool special=campaign.ChapterEncounters;
            if(campaign.Decision==XiangfanEvent.Garrison) {
                story="吕蒙称病退回，江上吴军日渐稀少。\n樊城久攻不下，是否调荆州守军北上？";
                first="调守军北上";
                cost=special?"后续吴军突袭更强，士气 −2":"抽调沿江守军，增援樊城前线";
                second="留兵守荆州";
                effect=special?"后续吴军失去突袭优势":"各处烽火台仍按原部署戒备";
                footer="江面风平浪静，吴军虚实难辨。";
            } else if(campaign.Decision==XiangfanEvent.Commanders) {
                story="江陵、公安送来的军资又误了期限。\n守将糜芳、士仁该如何处置？";
                first="另派将领接防";
                cost=special?"白衣渡江时，吴军两翼次轮停攻":"换掉糜芳、士仁，收回两地兵符";
                second="命二将留任";
                effect="仍由糜芳、士仁守城，催办军资";
                footer="两城扼守归路，前军粮草也全赖此地。";
            } else if(campaign.Decision==XiangfanEvent.Reinforcements) {
                story="魏军援兵将至，上庸又刚刚归附。\n是否要求刘封、孟达出兵支援？";
                first="遣使上庸求援";
                cost=special?"遭遇曹军援军时，获得一队援骑":"要求刘封、孟达率军支援樊城";
                second="让二将留守";
                effect="由前军独自迎敌";
                footer="信使已备好快马，在帐外等候军令。";
            } else if(changping) {
                story="廉颇坚守不出，秦军久攻不下。\n范雎请以重金散布流言，诱赵王换将。";
                first="采纳离间计  ·  迎战赵括";
                cost=$"失去 {campaign.StratagemCost} 军功，随机失去 {campaign.TreasureCost} 件宝物";
                second="不采纳  ·  迎战廉颇";
                effect="保留军功和全部宝物";
                footer="离间计至多消耗 200 军功和 3 件宝物\n不足时扣除现有数量，锦囊不受影响";
            } else if(council) {
                story="诸葛亮召集诸将，提议由马谡镇守街亭。\n你是否支持这一任命？";
                first="支持诸葛亮 · 任用马谡";
                cost="获得宝物「羽扇」，守关时只能据守山顶";
                second="不支持任用马谡";
                effect="不获得羽扇，抵达街亭后可自行选择阵地";
                footer="此项决定会影响街亭守关战\n羽扇暂无战斗效果";
            } else if(north) {
                story="金兀术大军在前，朝廷却连发金牌，\n催岳飞班师。将军如何决断？";
                first="遵旨 · 班师回朝";
                cost="跳过本关守将，保留军功与宝物";
                second="抗旨 · 迎战金兀术";
                effect=campaign.Owns(Treasure.ChampionSeal) ? (campaign.Owns(Treasure.RavenWhistle)?"保留冠军侯印与黑鸦哨":"保留冠军侯印")+"，其余军功宝物尽失，得 3 张怒发冲冠" :
                    campaign.Owns(Treasure.RavenWhistle) ? "保留黑鸦哨，失去全部军功和其余宝物，得 3 张怒发冲冠" :
                    $"失去 {campaign.Merit} 军功和全部 {campaign.Equipment.Count} 件宝物，获得 3 张怒发冲冠";
                footer="怒发冲冠 · 下次伤害翻倍，可叠加\n两层四倍，三层八倍";
            } else {
                story="山顶易守，水源却在山下。\n马谡主张上山，王平请守城中。";
                first="据守山顶";
                cost="断水绝道 · 每回合粮草 −2，士气 −5";
                second=locked?"守城中 · 已锁定":"守城中 · 迎战张郃";
                effect=locked?"已支持任用马谡，无法选择守城":"没有断水绝道，击败张郃即可过关";
                footer="山顶坚守八轮可撤离，无奖励\n随机失去一件宝物和一张非初始牌";
            }
            Text(24,top+100+extra*.26f,672,112,story,30,Paper,true);
            float y=top+236+extra*.53f;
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
