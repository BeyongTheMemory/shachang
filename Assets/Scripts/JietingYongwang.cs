using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        int ferryBeat, ferryPage;
        float ferryTime, ferryDuration;
        const float SwordStep=.32f;
        readonly Slot[] cuts=new Slot[4];
        int cutCount;
        bool FerryStory => game?.Yongwang==true && !Replaying && !InReview && !restart &&
            (game.State==Phase.Held || game.State==Phase.Overrun) &&
            ferryPage<(game.State==Phase.Held && game.Boats==Battle.FerryCount ? 2 : 1);

        // The rules resolve once, including during replay. Schedule only the visual contacts.
        void ResolveFerry()
        {
            SnapshotEnemies();
            game.Resolve();
            cutCount=0;
            if(game.Boats==1) foreach(var slot in Battle.SwordPath) {
                int i=(int)slot;
                var e=game.Enemies[i];
                if(beforeEnemy[i]==e.Health && beforeGuard[i]==e.Guard) continue;
                cuts[cutCount++]=slot;
                float delay=cutCount*SwordStep;
                enemyHits[i]=new HitBar(beforeEnemy[i],e.Health,beforeGuard[i]>0 && e.Guard==0,delay);
                field.ScheduleSwordHit(slot,delay);
            }
            ferryTime=ferryDuration=cutCount>0 ? SwordStep*(cutCount+1) : .55f;
        }

        void DrawMoonRiver(Rect area)
        {
            DrawBattleGround(area,PixelSheet("MoonRiver"),new Rect(0,0,1,1),.31f);
            if(!game.Yongwang) return;
            for(int i=game.Boats-(ferryTime>0?1:0);i<Battle.FerryCount;i++) {
                float travel=i<game.Boats ? 1-ferryTime/ferryDuration : 0;
                float x=38+i*74-225*travel, y=area.y+field.GroundStart*.34f-28*travel;
                var tint=GUI.color;
                GUI.color=new Color(1,1,1,1-travel);
                Box(x-31,y+3,62,3,Hex(0xffbd62));
                Box(x-27,y+6,54,6,Hex(0x632c33));
                Box(x-21,y+12,42,3,Hex(0x241f39));
                Box(x-18,y-7,36,10,Hex(0x99604a));
                Box(x-14,y-11,28,5,Hex(0xefac62));
                Box(x-11,y-5,8,8,Hex(0x422b42));
                Box(x+5,y-5,8,8,Hex(0x422b42));
                Box(x+20,y-21,3,24,Hex(0x703d36));
                Box(x+14,y-21,10,10,Hex(0xffcd52));
                Box(x-21,y+18,36,2,Hex(0xdb91a4));
                GUI.color=tint;
            }
        }

        Vector2 SwordPosition(int step)
        {
            if(step<0 || step>=cutCount) return field.AllyFeet(BattleAlly.LiBai);
            return field.EnemyFeet(cuts[step])+new Vector2(-field.AllySize*.66f,field.AllySize*.7f);
        }

        void DrawLiBai(float top)
        {
            float size=field.AllySize;
            var at=field.AllyFeet(BattleAlly.LiBai);
            bool cutting=false;
            if(ferryTime>0 && cutCount>0) {
                float t=(ferryDuration-ferryTime)/SwordStep;
                int step=Mathf.FloorToInt(t);
                float fraction=t-step;
                at=Vector2.Lerp(SwordPosition(step-1),SwordPosition(step),Mathf.SmoothStep(0,1,fraction));
                at.y-=14*Mathf.Sin(Mathf.PI*fraction);
                cutting=t>.5f && t<cutCount+.52f;
                if(step>0 && step<=cutCount && fraction<.55f) {
                    var hit=field.EnemyFeet(cuts[step-1]);
                    float x=hit.x,y=top+hit.y-size*.18f;
                    var saved=GUI.matrix;
                    GUIUtility.RotateAroundPivot(-33,new Vector2(x,y));
                    float length=size*(1.32f+fraction);
                    Box(x-length*.5f,y-4,length,9,Hex(0x60e4fa));
                    Box(x-length*.45f,y-2,length*.9f,4,Color.white);
                    Box(x-3,y-13,6,26,Gold);
                    GUI.matrix=saved;
                }
            }
            // Separate foot pivots for the standing and fully extended rear sprites.
            float left=cutting?846:126, right=cutting?1747:662, head=cutting?115:80;
            float feet=cutting?844:832, bottom=cutting?859:844, pivot=cutting?1158:449;
            float k=size/(feet-head);
            var uv=new Rect(left/1774,1-bottom/887,(right-left)/1774,(bottom-head)/887);
            GUI.DrawTextureWithTexCoords(new Rect(at.x-(pivot-left)*k,top+at.y-size,
                (right-left)*k,(bottom-head)*k),PixelSheet("LiBaiRear"),uv);
        }

        static void FerryArt(Rect rect,int tile)
        {
            GUI.DrawTextureWithTexCoords(rect,PixelSheet("YongwangStory"),CellUV(tile,2,2,.006f));
        }

        void DrawFerryBeat()
        {
            Box(0,MapTop,Width,height-MapTop,Ink);
            float y=(MapTop+MapBottom-938)*.5f;
            string title=ferryBeat==1?"乾元二年 · 秦州":ferryBeat==4?"梁宋旧游":"空船归来";
            Text(0,y,Width,74,title,38,Gold,true,true);
            if(ferryBeat==1) FerryArt(new Rect(66,y+83,588,588),0);
            else GUI.DrawTexture(new Rect(66,y+83,588,588),PixelSheet("MoonRiver"));
            string words=ferryBeat==1?"你曾与杜甫、李白、高适同游梁宋。\n多年后，杜甫在秦州认出了你。\n杜甫：“{玩家}，昨夜又梦见太白了。\n隔着江水，我喊了三声，他也没听见。\n替我去看看他，好么？”":
                ferryBeat==4?"高适望着案上的三只酒碗。\n「当年在梁宋，他一人便要占两只。」\n「如今，还能不能再喝上一回？」":
                "船夫：“那位白衣先生送来了两趟人，\n自己却一次也没上船。”\n高适望着江面，没有回答。";
            Lines(30,y+685,660,236,words,28,Paper,true);
            if(Button(48,MapBottom+35,624,94,ferryBeat==1?"入梦 · 回到两年前":"继续行军",true)) FinishRouteStory();
        }

        void DrawFerryCouncil()
        {
            float y=(MapTop+MapBottom-990)*.5f;
            Text(0,y,Width,70,"江口军议 · 至德二载",38,Gold,true,true);
            FerryArt(new Rect(135,y+80,450,450),1);
            Text(25,y+544,670,118,campaign.EventText+"\n李白：“最后一个位子，让这孩子先走。”",25,Paper,true);
            Text(25,y+681,670,56,"击退永王即可过关，渡船数决定结局",30,Gold,true,true);
            Text(27,y+751,666,165,"李白占左翼。三张渡船随机入手，每张两粮。\n第一船李白出剑，每击 80，击破追斩。\n第三船掩护全军，本回合闪避所有攻击。",25,Paper,true);
            Text(12,y+917,696,65,(campaign.Infantry?"首船得十步杀一人。":"")+"渡满三船得千里不留行。",24,Gold,true);
            if(Button(48,MapBottom+35,624,94,"前往渡口",true,!Replaying)) ContinueRoute();
        }

        string FerryReport => $"已渡 {game.Boats} / {Battle.FerryCount} 船"+(game.State==Phase.Held?"　永王舟师败退":"　江口失守")+
            (campaign.FerryPrize==null?"":"\n"+campaign.FerryPrize);

        void DrawFerryEnding()
        {
            Box(0,0,Width,height,Ink);
            bool lost=game.State==Phase.Overrun, saved=game.Boats==Battle.FerryCount;
            bool awake=ferryPage==1 || lost;
            float y=(height-1150)*.5f;
            Text(0,y,Width,90,ferryPage==1?"梦醒 · 秦州":game.FerryEnding,44,Gold,true,true);
            FerryArt(new Rect(60,y+98,600,600),awake?0:saved?3:2);
            string words=lost?"江风吹灭了灯。\n杜甫醒来，屋里只有他一个人。":
                awake?"杜甫伸手去接那只酒杯，却只摸到冰凉的桌面。\n「……原来是梦啊。」\n故人入我梦，明我长相忆。":
                saved?"「{玩家}，人都走了，你还回来做什么？」\n「还有一个人。」\n树下，三只杯子都有人接了过去。":
                game.Boats==0?"李白：“{玩家}，你先走吧。\n岸上还有这么多人，我得再送他们一程。”\n江雾合拢，白衣渐远。":
                "船夫：“白衣先生让我们先走，\n他陪剩下的人等下一趟船。”\n高适望向江面。远处，一袭白衣正向他挥手。";
            Text(20,y+717,680,163,words,26,Paper,true);
            Text(15,y+890,690,108,FerryReport,23,Gold,true,true);
            if(Button(48,y+1028,624,94,saved && !awake?"举杯":"查看战果",true)) ferryPage++;
        }
    }
}
