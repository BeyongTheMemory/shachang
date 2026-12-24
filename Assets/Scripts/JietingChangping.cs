using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        bool changpingIntro;

        // The scroll is a map stop. It never enters the seeded room sequence.
        void DrawChangpingIntro()
        {
            Box(0,MapTop,Width,height-MapTop,Ink);
            float y=(MapTop+MapBottom-986)/2;
            Text(0,y,Width,76,OpeningName,44,Gold,true,true);
            Text(0,y+76,Width,50,"长平  ·  秦军前营",26,Jade,true);
            GUI.DrawTextureWithTexCoords(new Rect(36,y+146,648,432),chapters,CellUV(0,3,3,.012f));
            Lines(52,y+598,616,86,"你是秦军偏将，曾在武安君白起帐下当亲兵。\n今夜，白起独自来到你的营中。",27,Paper,true);
            Box(58,y+705,604,2,Rule);
            Lines(54,y+724,612,82,"白起「{玩家}，我头一回让你带兵，\n你回来就在灶边坐了一夜。还记得么？」",27,Gold);
            Lines(54,y+809,612,64,"你「带出去十个人，只带回来九个。」",27,Paper);
            Lines(54,y+878,612,102,"白起「你还记得，我才敢把前军交给你。\n去探探廉颇的营垒。回来告诉我，\n怎样破营，才能少折些人。」",27,Gold);
            if(Button(48,MapBottom+35,624,94,"末将领命",true)) FinishRouteStory();
        }

        const string ChangpingCouncil="范雎「廉颇坚守不出，可用重金诱赵王换将。」\n"+
            "白起「{玩家}，你看过赵营。此计可用么？」";

        // Still in the council room. The actual expenditure comes from Decide.
        void DrawChangpingOrder(float top,float space)
        {
            bool change=campaign.StratagemAccepted==true;
            string outcome=campaign.CutSupply?"绝其粮道":change?"离间计成":"廉颇固守";
            string order=campaign.CutSupply?"白起「你去断粮，我来牵住廉颇。\n三营一破，他就得连夜撤军。」":
                change?"白起「赵括开了寨门。你带前军迎上去，\n我亲自领兵，断他的归路。」":
                "白起「好，廉颇的坚壁交给你。\n我就在你身后，等你举旗。」";
            Text(0,top+space*.27f,Width,66,outcome,36,Jade,true,true);
            Lines(34,top+space*.42f,652,120,order,29,Gold,true);
            Box(60,top+space*.68f,600,2,Rule);
            Lines(22,top+space*.70f,676,space*.27f,campaign.EventText,26,Paper,true);
            Box(36,MapBottom,648,2,Rule);
            if(Button(48,MapBottom+35,624,94,"返回行军图  ·  迎战"+campaign.BossName,true,!Replaying))
                ContinueRoute();
        }

        // An unsuccessful attempt to cut supplies can still end in a direct victory.
        internal string ChangpingVictory => !ChangpingBoss || game?.State!=Phase.Held ? null :
            game.CampsBroken ? "三营尽破，赵军连夜撤走。白起收起了令旗。\n「不追了。今夜，两边都能少摆几只空碗。」" :
            campaign.StratagemAccepted==true ? "白起「赵括已败。你在数什么？」\n你「赵卒托我捎回家的信。」" :
            "廉颇领着残军退去。白起问你为何不追。\n你「您教过我，能少折些人，就少折些人。」";

        internal string ChangpingDefeat => campaign?.Changping==true && game?.State==Phase.Overrun &&
            !game.FinalBoss ? "白起在灶边坐了一夜。\n「{玩家}，这一回，没回来的是你。」" : null;
    }
}
