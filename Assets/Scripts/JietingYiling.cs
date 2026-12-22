using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        bool yilingIntro, yilingRoster, escortShown, yilingDismissed;
        float escortTime;
        const float EscortDuration=3.2f;
        bool YilingBusy => game?.Yiling==true && game.State==Phase.Command &&
            game.RoadOpen && !escortShown;
        bool YilingStory => game?.Yiling==true && !Replaying && !InReview && !restart &&
            !yilingDismissed && (game.State==Phase.Held || game.State==Phase.Overrun);
        string YilingHeadline => campaign.YilingResult(game.Withdrew,game.State==Phase.Overrun);
        string YilingReport => (game.State==Phase.Overrun?"中军阵亡":!game.Withdrew?"击退陆逊":
            campaign.WaterChosen && game.Round>=4?"乘舟撤离":"山路撤离")+
            (game.State==Phase.Overrun?" · 战前接应 ":" · 归队 ")+campaign.RescueCount+"/6"+
            (campaign.Saved(YilingTeam.Fu)?"":" · 傅肜断后未归");

        void ResetYilingScene()
        {
            escortTime=0;
            yilingDismissed=false;
            escortShown=game?.RoadOpen==true;
            if(game?.Yiling==true) {
                PixelSheet("YilingEscort");
                PixelSheet("YilingStory");
            }
        }

        // Only presentation waits. A restored turn already owns the opened slots.
        bool AdvanceYiling(float dt)
        {
            if(!YilingBusy || field.Moving || field.Falling || Riding || awaitingReturn || game.BetweenAttacks) return false;
            escortTime+=dt;
            if(escortTime>=EscortDuration) {
                escortTime=0;
                escortShown=true;
            }
            return true;
        }

        static void YilingArt(Rect rect,int tile)
        {
            var tex=PixelSheet("YilingStory");
            float ratio=rect.width/rect.height/1.5f;
            float w=.497f*Mathf.Min(1,ratio),h=.497f*Mathf.Min(1,1/ratio);
            GUI.DrawTextureWithTexCoords(rect,tex,new Rect((tile%2)*.5f+(.5f-w)/2,
                (tile<2?.5f:0)+(.5f-h)/2,w,h));
        }

        void DrawYilingEscort(Rect arena)
        {
            if(escortShown || game.State!=Phase.Command) return;
            if(escortTime<.28f) {
                for(int side=0;side<2;side++) {
                    float x=side==0?123:597,feet=arena.y+field.AllyLine;
                    float size=field.AllySize*(side==0?124f/118:132f/119);
                    float sole=side==0?121f/124:124f/132;
                    GUI.DrawTexture(new Rect(x-size/2,feet-sole*size,size,size),PixelSheet(side==0?"YilingZhao":"YilingLiu"));
                    float label=feet-field.AllySize-37;
                    Box(x-66,label,132,33,Ink);
                    Text(x-66,label,132,33,side==0?"赵云 · 护驾":"刘备 · 待撤",21,Gold,true,true);
                }
                return;
            }
            var film=PixelSheet("YilingEscort");
            float u=Mathf.Clamp01((escortTime-.28f)/2.71f);
            float fade=Mathf.Clamp01(Mathf.Min((escortTime-.28f)/.15f,(EscortDuration-escortTime)/.22f));
            Color prev=GUI.color;
            GUI.color=new Color(1,1,1,fade);
            Fill(arena,Ink);
            float h=Mathf.Min(arena.height-138,Width*156/256),w=h*256/156;
            Rect shot=new Rect((Width-w)/2,arena.center.y-h/2,w,h);
            if(film && film.width>2) GUI.DrawTextureWithTexCoords(shot,film,CellUV(Mathf.Min(71,(int)(u*72)),8,9,0));
            else YilingArt(shot,0);
            string reason=!game.Center.Alive?"中军已破":campaign.WaterChosen?"舟师已至":"山路已通";
            Text(0,shot.y-65,Width,60,reason+" · 护驾突围",28,Gold,true,true);
            Text(0,shot.yMax+5,Width,60,"赵云　陛下先行！",31,Paper,true,true);
            GUI.color=prev;
        }

        void DrawRescueFlag(Vector2 center,float radius,int row,int column)
        {
            var flag=campaign.Map.FlagAt(row,column);
            bool saved=campaign.Saved(flag);
            bool reachable=(campaign.ReachableRescues()&(1<<(int)flag))!=0;
            const float w=74,h=32;
            float x=Mathf.Clamp(center.x-w/2,2,Width-w-2),y=center.y+radius-h*.56f;
            Box(x-2,y-2,w+4,h+4,Ink);
            Box(x,y,w,h,saved?Hex(0x106451):reachable?Hex(0x922817):Hex(0x5e5656));
            string name=Campaign.RescueNames[(int)flag];
            Text(x,y,w,h,name,22,reachable||saved?Paper:Rule,true,true);
        }

        void DrawYilingIntro()
        {
            Box(0,MapTop,Width,height-MapTop,Ink);
            float y=(MapTop+MapBottom-890)/2;
            Text(0,y,Width,82,"火起猇亭",42,Gold,true,true);
            YilingArt(new Rect(30,y+100,660,450),0);
            Text(58,y+579,604,270,"斥候　陛下退上马鞍山了！沿江各营，还能看见六面旗。\n\n赵云　我去接陛下。你认清旗号，能带回来多少，就带回来多少。",27,Paper);
            if(Button(48,MapBottom+35,624,94,"查看行军图",true)) yilingIntro=false;
        }

        void DrawYilingRoster()
        {
            Box(0,MapTop,Width,height-MapTop,Ink);
            float y=(MapTop+MapBottom-808)/2;
            Text(0,y,Width,90,"接应名册",38,Gold,true,true);
            YilingArt(new Rect(48,y+106,624,356),1);
            DrawYilingTeams(y+508,false,true);
            if(Button(48,MapBottom+35,274,94,"本役战史")) OpenChronicle(5);
            if(Button(342,MapBottom+35,330,94,"返回行军图",true)) yilingRoster=false;
        }

        void DrawYilingTeams(float y,bool report,bool roster=false)
        {
            for(int i=1;i<=6;i++) {
                var team=(YilingTeam)i;
                float x=48+(i-1)%2*318,top=y+(i-1)/2*67;
                bool saved=campaign.Saved(team);
                Box(x,top,306,58,Hex(0x28344a));
                Text(x+9,top,72,58,Campaign.RescueNames[i],24,saved?Gold:Paper,true,true);
                string line=campaign.TeamSupply(team);
                if(roster && !saved && (campaign.ReachableRescues()&(1<<i))!=0) line="待接应";
                if(report && saved) {
                    line=team==YilingTeam.Boats?(campaign.WaterChosen?"归队 · 留舟接驾":"归队 · 运送军械"):
                        team==YilingTeam.Convoy?(campaign.GrainChosen?"归队 · 分发军粮":"归队 · 拆车架盾"):"归队";
                }
                Text(x+82,top,218,58,line,21,saved?Jade:Paper,true);
            }
        }

        void DrawYilingCouncil()
        {
            float y=(MapTop+MapBottom-980)/2;
            Text(0,y,Width,70,"江边点名 · 接应 "+campaign.RescueCount+"/6",36,Gold,true,true);
            YilingArt(new Rect(48,y+80,624,324),1);
            DrawYilingTeams(y+428,false);
            Text(44,y+643,632,103,"赵云　路一通，我就送陛下走。\n小将　将军放心，我来断后。",26,Paper,true);
            Text(38,y+761,644,188,"击破吴军中军或守完 "+(campaign.WaterChosen?3:4)+" 轮即开路。\n下次起手先抽撤离牌，占一次抽牌。\n打出即过关，也可以留下击退陆逊。",25,Gold,true);
            if(Button(48,MapBottom+35,624,94,"赴马鞍山",true,!Replaying)) ContinueRoute();
        }

        string YilingWords()
        {
            switch(YilingHeadline) {
                case "火断归途": return game.RoadOpen?"赵云在山道上回望。\n火光越过山岭，断后的军旗已看不见了。":"吴军冲破防线。赵云横枪挡在刘备身前，\n火光吞没了最后一条山道。";
                case "夜走白帝": return "刘备　后面的旗呢？\n赵云　……天亮了，臣再遣人去寻。";
                case "收拢残军":
                    if(campaign.RescueCount==4 && !campaign.Saved(YilingTeam.Zhang) && !campaign.Saved(YilingTeam.Fu))
                        return "刘备　还有两面旗呢？\n赵云　张南失联。傅肜……还没回来。";
                    return "刘备　再等等吧。\n赵云　……\n刘备　兴许还有人。";
                case "六旗俱归": return "刘备　子龙，可还有人未到？\n赵云　六营俱在。\n刘备　……好。";
                case "反击马鞍山": return "吴军斥候　都督，前军败退！\n陆逊　败军之中，竟还有如此人物。\n　　　传令，收兵。";
                default: return "刘备　子龙，昨日江边望见几面旗？\n赵云　六面。\n刘备　如今呢？\n赵云　主公，您自己数。";
            }
        }

        void DrawYilingEnding()
        {
            Box(0,0,Width,height,Ink);
            bool lost=game.State==Phase.Overrun;
            float y=(height-1170)/2;
            Text(0,y,Width,80,YilingHeadline,43,Gold,true,true);
            Rect art=new Rect(40,y+88,640,398);
            bool boat=game.Withdrew && campaign.WaterChosen && game.Round>=4;
            YilingArt(art,lost?0:game.Withdrew?(boat?1:3):campaign.RescueCount<6?2:3);
            if(!lost) for(int i=1;i<=6;i++) {
                if(!campaign.Saved((YilingTeam)i)) continue;
                float x=44+i*89,top=art.yMax-110-9*(i%2);
                Box(x,top,5,art.yMax-top,Ink);
                Box(x+5,top+4,58,38,Hex(0x932515));
                Text(x+5,top+4,58,38,Campaign.RescueNames[i],21,Paper,true,true);
            }
            Text(20,y+495,680,175,YilingWords(),26,Paper,true);
            Text(12,y+671,696,57,YilingReport,25,Gold,true,true);
            DrawYilingTeams(y+741,!lost);
            string note=lost?"火断归途，撤离未成。":campaign.RescueCount==6 && !game.Withdrew?"这一年，赵云赶上了夷陵。":
                game.Withdrew?"护驾过关，未击退陆逊。":"追兵虽退，故人难归。";
            Text(0,y+957,Width,70,note,26,Gold,true);
            if(Button(48,y+1054,624,94,"查看战果",true)) yilingDismissed=true;
        }
    }
}
