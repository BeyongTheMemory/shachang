using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        int riverBeat;
        bool stageDrawn,chargeDrawn,riverDismissed;
        float xiangStrike,chargeTime;
        Slot xiangTarget;
        const float LastCharge=1.65f;

        bool RiverBusy => game.Wujiang && (xiangStrike>0 || chargeTime>0 ||
            game.PursuersHere && !stageDrawn || game.XiangFell && !chargeDrawn);

        void ResetRiverScene()
        {
            xiangStrike=chargeTime=0;
            riverDismissed=false;
            stageDrawn=game?.PursuersHere==true;
            chargeDrawn=game?.XiangFell==true;
        }

        bool AdvanceRiver(float dt)
        {
            if(xiangStrike>0) {
                field.Step(dt);
                float previous=xiangStrike;
                xiangStrike=Mathf.Max(0,previous-dt);
                if(previous>.41f && xiangStrike<=.41f) {
                    var foe=game.Recipient(game.PendingTarget);
                    int life=foe.Health,guard=foe.Guard;
                    game.Resolve();
                    resolvingHandCenter=null;
                    enemyHits[(int)foe.Slot]=new HitBar(life,foe.Health,guard>0 && foe.Guard==0);
                    field.ShowImpact();
                }
                return true;
            }
            if(field.Moving || awaitingReturn) return false;
            if(game.PursuersHere && !stageDrawn) {
                stageDrawn=true;
                field.ResetFormation(game);
                ResetBars();
                field.BeginTurn(game.Guard>0,game.LastRiderDamage>0 && game.Riders.Count>0);
            }
            if(game.XiangFell && !chargeDrawn) {
                chargeDrawn=true;
                chargeTime=LastCharge;
                enemyHits[(int)Slot.Boss]=new HitBar(game.ChargeBefore,game.ChargeRemainder,false,LastCharge*.5f);
                return true;
            }
            if(chargeTime<=0) return false;
            field.StepReactions(dt);
            float before=chargeTime;
            chargeTime=Mathf.Max(0,chargeTime-dt);
            if(before>LastCharge*.5f && chargeTime<=LastCharge*.5f) {
                field.LandHit(game.Boss,game.ChargeBefore-game.ChargeRemainder,0);
                field.ShowImpact();
            }
            if(chargeTime==0 && game.ChargeRemainder>game.Boss.Health)
                enemyHits[(int)Slot.Boss]=new HitBar(game.ChargeRemainder,game.Boss.Health,false,Battlefield.RideContact);
            return true;
        }

        void DrawXiang(float top)
        {
            bool last=game.XiangFell && (!chargeDrawn || chargeTime>0);
            if(!last && !game.XiangPresent && (game.XiangFell || !allyHit.Visible)) return;
            float t=last ? (chargeDrawn?1-chargeTime/LastCharge:0) : 1-xiangStrike/.82f;
            float move=Mathf.SmoothStep(0,1,t*2);
            if(!last) move-=Mathf.SmoothStep(0,1,(t-.54f)/.46f);
            float fall=last?Mathf.SmoothStep(0,1,(t-.55f)/.45f):0;
            var at=Vector2.Lerp(field.AllyFeet(BattleAlly.Xiang),field.EnemyFeet(last?Slot.Boss:xiangTarget)+new Vector2(-53,28),move)+allyHit.Shake;
            at+=new Vector2(-40*Mathf.Sin(move*Mathf.PI),top+fall*47-10*Mathf.Sin(move*5*Mathf.PI));
            float size=field.AllySize/.986f;
            var matrix=GUI.matrix;
            var tint=GUI.color;
            if(fall>0) {
                GUIUtility.RotateAroundPivot(-62*fall,at);
                GUI.color=new Color(1,1,1,1-fall);
            }
            GUI.DrawTexture(new Rect(at.x-size*.5f,at.y-size*.987f,size,size),PixelSheet("XiangYuRear"));
            GUI.matrix=matrix;
            GUI.color=tint;
            if(last || move>.03f || !game.XiangPresent) return;
            float y=at.y-field.AllySize-43;
            if(Threatened(BattleAlly.Xiang)) Box(at.x-81,y-3,162,49,Coral);
            Box(at.x-78,y,156,43,Ink);
            Text(at.x-78,y,156,30,$"项羽 {game.XiangLife}/60",22,Gold,true,true);
            var bar=new Rect(at.x-73,y+30,146,8);
            Fill(bar,Rule);
            HealthFill(bar,game.XiangLife,60,allyHit,false,false);
        }

        static void RiverArt(Rect r,int cell)
        {
            float w=.496f*Mathf.Min(1,r.width/r.height),h=.496f*Mathf.Min(1,r.height/r.width);
            float x=cell%2*.5f+(.5f-w)*.5f,y=(cell<2?.5f:0)+(.5f-h)*(cell<2?.8f:.5f);
            GUI.DrawTextureWithTexCoords(r,PixelSheet("RiverDawn"),new Rect(x,y,w,h));
        }

        void DrawRiverBeat()
        {
            Box(0,MapTop,Width,height-MapTop,Ink);
            string title=riverBeat==1?"垓下突围":riverBeat==4?"淮水南岸":riverBeat==10?"东城坡顶":"东城急报";
            string lines=riverBeat==1?"你是项羽的亲骑统领，从江东起兵那日，\n就一直跟在他身后。\n项羽：“{玩家}，都跟上了？”\n你：“八百余骑，都跟上了！”":
                riverBeat==4?"项羽：“后头呢？”\n亲骑：“……过来的，百余骑。”":
                riverBeat==10?"小卒：“二十八骑。”\n项羽：“再数一遍。”\n小卒：“大王，数过三遍了。”":
                "斥候：“灌婴还在后头！有一队汉骑抄近道，\n　　　　直奔乌江渡口去了！”\n{玩家}：“大王，他们要夺船，断咱们的退路！”\n项羽：“追！抢在他们前头！”";
            float y=(MapTop+MapBottom-900)*.5f;
            Text(0,y,Width,86,title,38,Gold,true,true);
            RiverArt(new Rect(30,y+100,660,508),1);
            Lines(55,y+634,620,230,lines,28,Paper);
            if(Button(48,MapBottom+35,624,94,riverBeat==1?"突围出营":"继续行军",true)) FinishRouteStory();
        }

        void DrawRiverOrder()
        {
            bool decide=campaign.AwaitingDecision;
            float h=Mathf.Min(640,MapBottom-MapTop-640);
            Box(0,MapTop,Width,height-MapTop,Ink);
            Text(0,MapTop,Width,70,"乌江劝渡",36,Gold,true,true);
            RiverArt(new Rect(30,MapTop+70,660,h),decide?0:1);
            float y=MapTop+70+h;
            if(!decide) {
                Text(44,y+32,632,108,campaign.RiverOrder==WujiangOrder.Challenge?
                    "项羽撑着戟站起来。第一口气没接上，\n他停了一停。":"项羽望了望渡船，\n把缰绳从亭长手里接了回来。",28,Paper,true);
                Text(25,y+156,670,150,"项羽：“{玩家}，"+campaign.EventText.Replace("你去夺船","\n你去夺船").Replace("！我们","！\n我们")+"”",32,Gold,true,true);
                bool rescue=campaign.RiverOrder==WujiangOrder.Return && campaign.Profession==StarterSet.Cavalry &&
                    Campaign.HasChapterCards(campaign.RulesVersion);
                Text(25,y+325,670,128,"三轮内全歼夺舟军，追兵首轮狐疑、破绽。\n超时则三队卫骑各有 80 血，再均分敌军剩余生命。\n"+
                    (rescue?"项羽战死前击退灌婴，可选「斩将冲锋」。":"击退灌婴，方可渡江。"),24,Paper,true);
                if(Button(48,MapBottom+35,624,94,"随霸王夺船",true,!Replaying)) ContinueRoute();
                return;
            }
            Text(46,y+5,632,126,"亭长：“大王，船还等着呢。”\n项羽：“八千子弟随我过江。\n　　　　见了他们的爹娘，我拿什么还？”",26,Paper);
            for(int i=0;i<2;i++) {
                bool first=i==0;
                var r=new Rect(26,y+142+i*211,668,201);
                ButtonFace(r,first?Red:Panel,first,!Replaying);
                Text(50,r.y+8,620,40,first?"激将 · 并骑夺舟":"劝归 · 给我留个位子",26,Gold,false,true);
                Text(50,r.y+49,620,69,first?"大丈夫生于世间，便是死也该战死沙场，\n怎么能在江边坐着等死！":"大王，江东父老若问我，\n最后一个为何没回来，我怎么答？",25,Paper);
                Text(50,r.y+120,620,68,first?"项羽即刻归队，占一格。牌库加入「霸王出击」\n0 粮，单体伤害 80，打出后消失。":
                    "灌婴到场时归队。两轮后项羽冲锋战死，越过中军\n使灌婴剩 20 血，若原本不足 100 血则剩 1 血。",22,Paper);
                if(!Replaying && Click(r)) { campaign.Decide(i+1); return; }
            }
            Text(24,MapBottom,672,142,"三轮内全歼夺舟军，追兵首轮狐疑、破绽。\n超时则三队卫骑随灌婴入场。击退灌婴才能渡江。",24,Gold,true);
        }

        string RiverSummary {
            get {
                if(!game.PursuersHere) return $"夺船未成，追兵尚未赶到。\n夺舟军剩余生命 {game.Center.Health+game.Enemies[1].Health+game.Enemies[2].Health}";
                string first=game.FerryTaken?"夺船成功":$"合围 · 余血 {game.FerryRemainder}";
                string end=game.Boss.Alive?$"灌婴剩 {game.Boss.Health} 血":"击退灌婴";
                return $"{first} · 第 {game.ArrivalRound} 轮追兵到达\n"+(game.XiangFell?
                    $"第 {game.ChargeRound} 轮项羽战死 · 灌婴 {game.ChargeBefore} → {game.ChargeRemainder} · {end}":end);
            }
        }

        void DrawRiverEnding(bool won)
        {
            Box(0,0,Width,height,Ink);
            bool empty=game.XiangFell;
            float y=(height-1140)*.5f;
            Text(0,y,Width,90,!won?"江岸失守":empty?"乌江 · 空席":"东渡",46,Gold,true,true);
            RiverArt(new Rect(40,y+110,640,640),won && !empty && game.XiangPresent?3:2);
            string action=!won?"渡船被急流冲走，汉骑踏上江滩。":empty?"船离岸了，船头还空着一个位子。":
                game.XiangPresent?"项羽最后一个登船，亲手斩断缆绳。":"亲骑扶着项羽登船。";
            string words=!won?(game.XiangPresent?"项羽：“{玩家}，把旗给我！”":""):empty?"亭长：“{玩家}，往前坐坐吧。”\n{玩家}：“那儿有人了。”":
                game.ReturnOrder?"{玩家}：“大王，位子给您留着呢。”\n项羽：“{玩家}，好。往里挪挪。”":"{玩家}：“大王，船晃，您坐。”\n项羽：“{玩家}，这会儿，倒许我坐了？”";
            Text(30,y+775,660,72,action,26,Paper,true);
            Text(30,y+855,660,120,words,31,Gold,true,true);
            if(Button(48,y+1034,624,94,"查看战果",true)) riverDismissed=true;
        }
    }
}
