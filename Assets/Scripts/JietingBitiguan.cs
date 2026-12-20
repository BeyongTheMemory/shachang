using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        static readonly string[] BitiOrders={"轻骑疾进","步骑协同","静候火炮"};
        static readonly string[] BitiTips=OrderTips(Battle.Unit), OldTips=OrderTips(1);
        static string[] OrderTips(int scale) => new[] {
            $"轻骑率先突袭，开战时对金甲武士造成 {8*scale} 点伤害。",
            $"步卒列盾，每个普通轮提供 {3*scale} 防御。",
            $"金甲多 {3*scale} 血，第三轮初炮击全敌 {8*scale} 点。"
        };
        static readonly string[] LegacyBitiTips={
            "开战距离 3，抢先冲阵。冲锋后小心右翼。",
            "开战距离 1，步卒每个普通轮提供 3 防御。",
            "距离 0，金甲多 3 血。第三轮初炮击全敌 8 点。"
        };
        bool bitiHistory;

        void BitiScene(float y,float h)
        {
            GUI.DrawTextureWithTexCoords(new Rect(0,y,Width,h),PixelSheet("BitiField"),new Rect(0,1-h/Width,1,h/Width));
            float side=Mathf.Min(224,h*.7f);
            GUI.DrawTexture(new Rect(360-side*.5f,y+h*.98f-side,side,side),PixelSheet("Kobayakawa"));
            var sheet=PixelSheet("BitiEnemy");
            for(int i=0;i<2;i++)
                GUI.DrawTextureWithTexCoords(new Rect(i==0?70:490,y+h-164,160,160),sheet,new Rect(.5f*i,0,.5f,.5f));
        }

        void DrawBitiOrder(float top,float space)
        {
            Text(12,top+105,696,110,"军吏「李有声！」   李有声「到！」\n李如松「报称王京已空，前锋却在后退。\n步军还在岭后，炮车陷在泥里。如何进兵？」",25,Paper,true);
            float step=(space-226)/3;
            bool legacy=Campaign.LegacyEnemyDistance(campaign.RulesVersion);
            var tips=legacy?LegacyBitiTips:DisplayScale==1?OldTips:BitiTips;
            for(int i=0;i<3;i++) {
                float y=top+226+i*step;
                if(Button(48,y,624,74,BitiOrders[i],i==0,!Replaying)) campaign.Decide(i+1);
                Text(12,y+75,696,50,tips[i],23,Paper,true);
            }
            Box(36,MapBottom,648,2,Rule);
            string guns=legacy?"距离 0～1 右翼开火，距离 2 以上左翼开火。":"奇数轮左翼开火，偶数轮右翼开火。";
            Text(8,MapBottom,704,MapFooter,guns+"\n三轮内击破金甲救李有声。"+(legacy?"击败小早川隆景过关。":"破阵下轮粮草 +2。"),24,Jade,true);
        }

        void DrawBitiStatus(float y)
        {
            string rescue=game.LiSaved?"李有声归队":game.LiFallen?"李有声战死":game.Round==3?"救人 · 最后一轮":"救人 · 余 "+(4-game.Round)+" 轮";
            var next=game.Enemies[game.Enemies[(int)Slot.Left].Forecast>0?(int)Slot.Left:(int)Slot.Right];
            string right=game.RidgePending?(game.LegacyBiti?"下轮距离 +2":"下轮粮草 +2"):
                game.CannonOrder && game.Round<3?"第三轮炮击":game.CannonOrder && game.Round==3?"炮击已至":
                game.LegacyBiti?(game.Distance<2?"近田 · 右翼":"远坡 · 左翼"):
                next.Alive?"下轮 · "+next.Name:"下轮铁炮停火";
            for(int i=0;i<2;i++) {
                var panel=new Rect(10+500*i,y+8,200,46);
                PixelPanel(panel,Rule,Ink,2);
                Text(panel.x,panel.y,200,46,i==0?rescue:right,22,i==0?(game.LiFallen?Coral:Gold):Jade,true,true);
                if(Active && Click(panel)) Notify(i==0?"第三轮结束前击破金甲可救李有声":game.LegacyBiti?"距离 0～1 右翼开火，2 以上左翼开火":
                    game.RidgePending?"破阵后，下个普通轮粮草 +2":"奇数轮左翼开火，偶数轮右翼开火，缺阵不补射");
            }
        }

        void BitiReport(float y,string line)
        {
            string copy=bitiHistory?"据《明史》，李有声护卫李如松时战死。\n明军在碧蹄馆受挫，退驻开城。":line;
            Text(Left,y,Span-88,127,copy,24,Paper,true);
            if(Button(Left+Span-84,y+34,84,58,bitiHistory?"战报":"史实",false,!Replaying)) bitiHistory=!bitiHistory;
        }
    }
}
