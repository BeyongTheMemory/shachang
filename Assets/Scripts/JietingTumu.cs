using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        Texture2D tumuSheet => PixelSheet("Tumu");
        bool tumuDismissed;
        static readonly string[] TumuOrders={"回师救驾","接应三军","一个都不能少"};
        static readonly string[] HonorNames={"勤王救驾","留得青山","三军归营","天子与三军","老骥伏枥","再造大明"};
        static readonly string[] HonorGoals={"救出天子 · 解锁御赐金令","救回一营 · 解锁万民伞","救回三营 · 万民伞满阶","同救天子与三营 · 解锁神机营","张辅生还并击败也先","天子、三营和张辅全员生还"};
        string CampBonus(int i) => i==0 ? $"防御 +{3*game.Scale}" : i==1 ? "距离 +2" : $"全敌 −{3*game.Scale}";
        static readonly Rect[] TumuCuts={
            new Rect(0,0,398,457),new Rect(400,0,422,457),new Rect(839,0,415,457),
            new Rect(31,460,352,369),new Rect(385,461,446,380),new Rect(852,513,402,316),
            new Rect(0,835,395,410),new Rect(409,835,399,410),new Rect(832,835,421,410)
        };

        void TumuIcon(Rect cell,int id)
        {
            Rect src=TumuCuts[id];
            float scale=Mathf.Min(cell.width/src.width,cell.height/src.height);
            Rect dst=new Rect(0,0,src.width*scale,src.height*scale);
            dst.center=cell.center;
            GUI.DrawTextureWithTexCoords(dst,tumuSheet,new Rect(src.x/1254,1-src.yMax/1254,src.width/1254,src.height/1254));
        }

        void TumuScene(float y,float h)
        {
            GUI.DrawTextureWithTexCoords(new Rect(0,y,Width,h),mapArt,new Rect(0,.59f,1,.24f));
            Box(0,y,Width,h,new Color(.1f,.04f,.08f,.46f));
            TumuIcon(new Rect(19,y+27,217,249),0);
            TumuIcon(new Rect(222,y,256,278),1);
            TumuIcon(new Rect(474,y+9,235,268),2);
        }

        void DrawTumuOrder(float top,float space)
        {
            Text(10,top+102,700,104,"张辅「{玩家}，陛下困在西北，东南还有三营将士。\n最后一支骑兵在你手里。往哪走？」",27,Paper,true);
            float step=(space-216)/3;
            for(int i=0;i<3;i++) {
                float y=top+216+i*step;
                if(Button(48,y,624,77,TumuOrders[i],i==2,!Replaying)) campaign.Decide(i+1);
                string tip=i==0?"护住天子，解锁御赐金令":i==1?"随张辅救援，救回的营数决定万民伞效果":"险 · 同救天子与三营，额外解锁神机营";
                Text(16,y+78,688,52,tip,24,i==2?Gold:Paper,true);
            }
            Box(36,MapBottom,648,2,Rule);
            Text(10,MapBottom,700,MapFooter,"击败也先即可过关。救回谁，就解锁谁的宝物。\n"+(campaign.Act==Campaign.Acts?"末关只解锁，后续轮回可在军需官处遇见。":"宝物带入下一关，后续轮回可在军需官处遇见。"),25,Jade,true);
        }

        void IssueAid(int i)
        {
            string reason=game.AidBlocked(i);
            if(reason!=null) { Notify(reason); return; }
            if(game.Aid(i)) Notify(CampNames[i]+"归队 · 下轮起每轮"+CampBonus(i));
        }

        void DrawCampOrders()
        {
            for(int i=0;i<3;i++) {
                var cell=new Rect(7+i*237,71,231,79);
                bool saved=game.Saved(i);
                int hp=game.CampLife(i);
                var enemy=game.CampAttacker;
                bool danger=i==game.ThreatenedCamp && enemy?.Attacking==true;
                Color rim=saved?Jade:danger?Coral:hp==0?Grey:Gold;
                PixelPanel(cell,rim,Ink,2);
                TumuIcon(new Rect(cell.x+6,cell.y+9,55,59),6+i);
                string status=saved?"已救":hp==0?"覆灭":danger?hp+" → "+Mathf.Max(0,hp-enemy.Damage):hp+$"/{10*game.Scale}";
                if(danger && hp<=enemy.Damage && game.ZhangLife>0) status="断后";
                Text(cell.x+61,cell.y+3,166,36,CampNames[i]+" "+status,20,rim,true,true);
                string note=saved?"每轮"+CampBonus(i):hp==0?"全营失守":game.AidBlocked(i)==null?"救援 · "+CampBonus(i):"驰援 1粮 2距";
                Text(cell.x+60,cell.y+39,166,34,note,21,saved?Jade:Paper,true,true);
                if(Active && Click(cell)) IssueAid(i);
            }
        }

        void DrawTumu(float y)
        {
            string left=game.EmperorPresent?"天子 · 士气 +2":game.EmperorLife>0?"天子已撤离":game.Both || !game.DefendingArmy?"天子被俘":"接应三军";
            string right=game.ZhangLife>0?"张辅 "+game.ZhangLife+$" / {12*game.Scale}":"张辅战死";
            Box(12,y+7,201,48,Ink);
            Text(12,y+7,201,48,left,23,Gold,true,true);
            if(!game.DefendingArmy) return;
            Box(507,y+7,201,48,Ink);
            Text(507,y+7,201,48,right,23,Paper,true,true);
        }

        void DrawTumuAlly(BattleAlly ally,float y)
        {
            Vector2 feet=field.AllyFeet(ally);
            bool emperor=ally==BattleAlly.Emperor;
            float side=field.AllySize, bottom=y+feet.y;
            DrawRearAlly(new Rect(feet.x-side/2,bottom-side,side,side),
                emperor?AllyPose.Emperor:AllyPose.ZhangFu);
            float bar=bottom-side-39;
            if(emperor && Threatened(ally)) Box(feet.x-97,bar-3,194,43,Coral);
            Box(feet.x-94,bar,188,37,Ink);
            Text(feet.x-94,bar,188,37,emperor?"朱祁镇 "+game.EmperorLife+$" / {8*game.Scale}":$"张辅 · 斩击 {4*game.Scale}",22,Gold,true,true);
        }

        string TumuHeadline => (campaign.Honors&TumuHonor.Perfect)!=0?"再造大明":game.EmperorSaved?"勤王救驾":
            game.SavedCount==3?"三军归营":game.SavedCount>0?"留得青山":"救援来迟";
        string TumuSummary => (game.EmperorSaved?"天子脱围":"天子被俘")+"  ·  救回 "+game.SavedCount+" 营"+
            (game.DefendingArmy?(game.ZhangLife>0?"  ·  张辅生还":"  ·  张辅战死"):"");
        string TumuNote => playbackRun || PreviewClock?"回放及试玩不写入成就与军需官货架":campaign.TumuRewards==0?"本场战斗未解锁宝物":
            campaign.Complete?"末关只解锁，后续轮回中军需官有机会售卖":"已装备宝物带入下关，后续轮回中军需官有机会售卖";

        void DrawTumuResult()
        {
            float y=Window(1140);
            SimpleHeading(y,"正统十四年  ·  土木堡",TumuHeadline,"也先败退");
            Text(26,y+158,668,56,TumuSummary,26,Jade,true,true);
            string line=game.DefendingArmy && game.ZhangLife<=0?"你把旧旗扛回营中。\n问遍了三营，也找不到能接旗的人。":
                (campaign.Honors&TumuHonor.Perfect)!=0?"你双手奉还旧旗。张辅却退后一步。\n「老夫今日，倒要向你行一回军礼。」":
                game.SavedCount>0?"老卒「{玩家}，俺闺女才三岁。\n谢谢你，让俺还能回去见她。」":
                game.EmperorSaved?"朱祁镇「{玩家}，朕记得你的名字。」\n远处，最后一面军旗缓缓倒下。":"敌骑退去，四野只剩风声。";
            Text(36,y+221,648,108,line,27,Paper,true);
            for(int i=0;i<3;i++) {
                var item=TumuLoot.Items[i];
                float top=y+343+i*163;
                bool earned=TumuLoot.Grants(campaign.TumuRewards,item);
                Box(60,top,600,2,Rule);
                GUI.color=earned?Color.white:Color.gray;
                HoldItem(new Rect(60,top,600,163),new Offer(item,0));
                TumuIcon(new Rect(68,top+20,120,120),i+3);
                GUI.color=Color.white;
                string status=!earned?"未获得":!campaign.Complete && !campaign.Owns(item)?"未带走":playbackRun || PreviewClock?"试玩战果":campaign.Complete?"已解锁":"已装备";
                Text(204,top+11,434,54,TreasureTitles[(int)item]+"  ·  地级  ·  "+status,26,earned?Gold:Grey,false,true);
                Text(204,top+65,442,82,earned?TumuEffect(item,campaign.ParasolLevel):i==0?"救出天子":i==1?"至少救回一营":"同时救出天子与三营",22,earned?Paper:Grey);
            }
            Text(28,y+842,664,62,TumuNote,24,Jade,true);
            Text(26,y+897,668,53,noStorage?"本机存储不可用，仅本次有效":"可在主菜单「成就」查看达成条件",22,Grey,true);
            if(Button(82,y+985,556,90,"查看战报",true)) tumuDismissed=true;
        }

        string TumuEffect(Treasure item,int level) => item==Treasure.ImperialToken?"开战粮草 +2，多抽2张牌。\n每战首张牌免粮草。":
            item==Treasure.Artillery?$"第三轮开始齐射三次，每次全敌\n固定伤害 {4*DisplayScale}，存活敌军力竭一轮。":
            level>=3?$"开战召一队骑兵，每轮防御 +{2*DisplayScale}。\n所有骑兵入场生命 +{3*DisplayScale}。":level==2?$"开战召一队骑兵，每轮防御 +{2*DisplayScale}。":"开战召一队骑兵。";
    }
}
