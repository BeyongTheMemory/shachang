using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Texture2D mobeiSheet => PixelSheet("Mobei");
        Texture2D mobeiStory => PixelSheet("MobeiStory");
        float huoTime, summitStart;
        // Round damage is resolved at enemy contact. Wait for the target to ride home.
        bool HuoCharging => huoTime>0 && !field.Moving;
        bool summitStarted;
        internal bool summitDismissed;
        static readonly string[] MobeiOrders={"愿为先锋","随将军北上","押运粮草"};
        static readonly string[] MobeiCosts={
            "军功 +100，开局距离 +3。前两轮无法获得防御",
            "与霍去病并骑，第二、四、六轮直击左贤王",
            "每回合粮草 +1。第三轮会合，第四、六轮突袭"
        };

        void DrawMobeiOrder(float top,float space)
        {
            Lines(20,top+109,680,104,"霍去病勒马回头：「{玩家}，左贤王尚在数百里外。\n我要轻骑北上，直取王庭。你跟得上吗？」",28,Paper,true);
            float step=(space-220)/3;
            for(int i=0;i<3;i++) {
                float y=top+219+i*step;
                if(Button(48,y,624,84,MobeiOrders[i],i==1,!Replaying)) campaign.Decide(i+1);
                Text(12,y+85,696,58,MobeiCosts[i],24,Paper,true);
            }
            Box(36,MapBottom,648,2,Rule);
            Text(0,MapBottom,Width,MapFooter,"霍去病占左翼，第六轮结束后先行\n趁他在场击败左贤王，随他封狼居胥",25,Gold,true);
        }

        void MobeiIcon(Rect rect,int index)
        {
            Rect uv=index==7?new Rect(995/1254f,635/1254f,255/1254f,293/1254f):
                CellUV(index,4,4,.012f);
            if(index==7) { float w=rect.height*255/293; rect.x=rect.center.x-w/2; rect.width=w; }
            GUI.DrawTextureWithTexCoords(rect,mobeiSheet,uv);
        }

        void DrawMobei(float top)
        {
            Color warning=game.Flight>=EscapeLimit-2?Coral:Gold;
            Box(17,top+4,192,65,Ink);
            ActionGlyph(IntentIcon.Leave,51,top+20,27);
            Text(80,top+4,101,31,$"{game.Flight} / {EscapeLimit}",23,warning,true,true);
            Text(17,top+32,192,29,"每轮 +2  冲锋 −2",19,Paper,true,true);
            Fill(new Rect(23,top+61,180,6),Rule);
            Fill(new Rect(23,top+61,180f*game.Flight/EscapeLimit,6),warning);
            Box(511,top+4,192,65,Ink);
            string status=game.Round>HuoLastRound?"骠骑已先行":game.HuoPresent?"同行 "+game.Round+" / 6":"第三轮会合";
            Text(511,top+4,192,31,status,23,Gold,true,true);
            Text(511,top+33,192,31,game.GuardLocked?"先锋 · 禁防":game.Escort?"押粮 · 粮草 +1":"追击左贤王",20,game.GuardLocked?Coral:Paper,true,true);
        }

        void DrawHuo(float top)
        {
            float t=1-huoTime;
            float move=Mathf.SmoothStep(0,1,t/.49f)-Mathf.SmoothStep(0,1,(t-.57f)/.43f);
            Vector2 at=Vector2.Lerp(field.AllyFeet(BattleAlly.Huo),field.EnemyFeet(Slot.Boss)+new Vector2(-70,35),move);
            float size=field.AllySize;
            var sprite=new Rect(at.x-size*.5f,top+at.y-size,size,size);
            if(!HuoCharging || t>=.67f) MobeiIcon(sprite,7);
            else DrawRearAlly(sprite,t>.38f?AllyPose.HuoStrike:AllyPose.HuoCharge);
            if(move>.05f) return;
            float y=top+at.y-size-44;
            Box(at.x-92,y,184,42,Ink);
            Text(at.x-92,y,184,33,$"霍去病  {game.HuoDistance}/6",22,Gold,true,true);
            Fill(new Rect(at.x-84,y+32,168,6),Rule);
            Fill(new Rect(at.x-84,y+32,168*game.HuoDistance/6,6),Gold);
            if(Active && Click(new Rect(at.x-82,y,164,size+44)))
                Notify($"霍去病每轮增距 3，满 6 直击左贤王 {game.HuoStrike} 点");
        }

        void DrawSummit()
        {
            if(!summitStarted) {
                summitStarted=true;
                summitStart=Time.unscaledTime;
            }
            float elapsed=PreviewClock?2f:Time.unscaledTime-summitStart;
            Box(0,0,Width,height,Ink);
            float y=(height-1080)/2;
            Text(0,y,Width,56,"西汉  ·  元狩四年",25,Paper,true,true);
            Text(0,y+57,Width,119,"封狼居胥",75,Gold,true,true);
            Box(0,y+206,Width,366,Gold);
            GUI.DrawTextureWithTexCoords(new Rect(0,y+209,Width,360),mobeiStory,new Rect(0,0,1,.499f));
            Lines(26,y+582,668,98,"霍去病伸手拉你上山。「慢了半个马身。\n……罢了，这回算咱们一起赢。」",28,Paper,true);
            Text(0,y+680,Width,64,"封狼居胥，禅于姑衍，登临瀚海。",27,Gold,true,true);
            if(elapsed>.9f) HoldItem(new Rect(96,y+764,528,170),new Offer(Treasure.ChampionSeal,0));
            MobeiIcon(new Rect(316,y+773,88,88),12);
            Text(0,y+873,Width,58,campaign.Owns(Treasure.ChampionSeal)?"获得宝物 · 冠军侯印":"未带走冠军侯印",27,Gold,true,true);
            if(Button(96,y+975,528,94,"查看战果",true)) summitDismissed=true;
            if(elapsed<1.45f) {
                // The scene, inscription and gift appear in turn. The button remains skippable.
                Color veil=Ink;
                veil.a=1-Mathf.SmoothStep(0,1,elapsed/.55f);
                Box(0,0,Width,y+575,veil);
                veil.a=1-Mathf.SmoothStep(0,1,(elapsed-.4f)/.55f);
                Box(0,y+575,Width,185,veil);
                veil.a=1-Mathf.SmoothStep(0,1,(elapsed-.9f)/.55f);
                Box(0,y+760,Width,195,veil);
            }
        }
    }
}
