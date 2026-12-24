using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        // Only confirmed changes enter the campaign. Backing out of a comparison is free.
        internal bool mapTreasures,confirmDiscard;
        internal int mapTreasure=-1;
        internal enum TreasureStep { Offer, Pick, Compare, Decline }
        internal TreasureStep treasureStep;
        internal int replaceSlot=-1;
        int swapVisit=-1,swapShop=-1;
        Treasure? detailTreasure;
        bool ChoosingTreasure => campaign!=null && !Replaying && !Busy && !CardsInFlight && !InReview &&
            (campaign.PendingTreasure.HasValue || swapVisit>=0 || swapShop>=0);
        string TreasureCount => $"{campaign.Equipment.Count}/{Campaign.TreasureLimit}";
        const string PermanentText="【永久】不可丢弃，不可上缴。";
        void ResetTreasurePanel()
        {
            swapVisit=swapShop=replaceSlot=-1;
            detailTreasure=null;
            treasureStep=TreasureStep.Offer;
            pressed=default;
        }

        void TreasureTabs(float y)
        {
            if(TabTitle(41,y,317,$"牌库  {pileView.Count}",!mapTreasures)) mapTreasures=false;
            if(TabTitle(362,y,317,"宝物  "+TreasureCount,mapTreasures)) mapTreasures=true;
        }

        void BackTreasureMap()
        {
            if(confirmDiscard) confirmDiscard=false;
            else if(mapTreasure>=0) mapTreasure=-1;
            else CloseInspection();
        }

        void DrawMapTreasures()
        {
            if(mapTreasure>=0) {
                var item=campaign.Equipment[mapTreasure];
                if(confirmDiscard) {
                    int refund=campaign.CarriedOffer(campaign.Supplies.Count+mapTreasure).TurnInValue;
                    if(ConfirmLoss(item,false,refund)) {
                        if(campaign.DiscardTreasure(mapTreasure)) Notify("已丢弃"+TreasureTitles[(int)item]);
                        confirmDiscard=false;
                        mapTreasure=-1;
                    }
                } else TreasureDetail(item,true);
                return;
            }
            float y=Window(922);
            TreasureTabs(y+12);
            DrawCarriedTreasures(y+110,false);
            Box(62,y+662,596,2,Rule);
            Text(36,y+676,648,58,campaign.TreasureFull?"宝物已满，获得新宝物时可替换。":"宝物自动装备，最多携带 12 件。",26,Paper,true);
            string hint=Time.unscaledTime<until?notice:"点击宝物查看详情";
            Text(36,y+732,648,56,hint,24,Time.unscaledTime<until?Jade:Grey,true);
            if(DialogButton(151,y+809,418,82,Symbol.Back,"返回行军图",true)) CloseInspection();
        }

        void TreasureDetail(Treasure item,bool map)
        {
            bool removable=map && campaign.CanRemoveTreasure(mapTreasure);
            float y=Window(740,610);
            inspectedItem=new Offer(item,0);
            DrawItemDetail(y);
            if(removable && Button(90,y+614,244,82,"丢弃",true)) confirmDiscard=true;
            if(Button(removable?360:160,y+614,removable?270:400,82,map?"返回宝物栏":"返回")) {
                if(map) BackTreasureMap();
                else detailTreasure=null;
            }
        }

        bool ConfirmLoss(Treasure item,bool decline,int refund=0)
        {
            float y=Window(568,614);
            string action=decline?"放弃":"丢弃";
            Text(60,y+24,600,68,action+"「"+TreasureTitles[(int)item]+"」？",34,Gold,true,true);
            DrawTreasure(item,new Rect(275,y+110,170,170));
            Text(68,y+289,584,51,decline?"保留现有宝物，不收取这件新宝物。":"丢弃后失去效果，不获军需。",26,Paper,true);
            if(refund>0) Text(60,y+342,600,48,$"前往军需官上缴可得 {refund} 军需",25,Jade,true);
            Text(60,y+390,600,54,"此操作无法撤销",26,Coral,true,true);
            if(Button(84,y+458,212,78,"取消")) {
                if(decline) treasureStep=TreasureStep.Offer;
                else confirmDiscard=false;
                return false;
            }
            return Button(319,y+458,317,78,"确认"+action,true);
        }

        void DrawCarriedTreasures(float y,bool picking)
        {
            for(int i=0;i<Campaign.TreasureLimit;i++) {
                var r=new Rect(60+i%4*151,y+i/4*181,147,176);
                if(i>=campaign.Equipment.Count) {
                    PixelPanel(r,Rule,Ink,6);
                    Text(r.x,r.y,r.width,r.height,"◇",26,Rule,true);
                    continue;
                }
                var item=campaign.Equipment[i];
                bool locked=campaign.Permanent(item);
                if(picking && replaceSlot==i) PixelPanel(r,Jade,Hex(0x20414b),6);
                else Fill(r,Ink);
                var icon=new Rect(r.center.x-46,r.y+10,92,92);
                DrawTreasure(item,icon);
                if(locked) {
                    Fill(icon,new Color(.05f,.08f,.15f,.42f));
                    float x=r.xMax-37,top=r.y+10;
                    Box(x+5,top,18,17,Gold);
                    Box(x+9,top+4,10,12,Ink);
                    Box(x,top+12,28,20,Gold);
                    Box(x+12,top+17,4,10,Ink);
                    Text(r.x,r.y+139,r.width,32,"【永久】",21,Gold,true,true);
                }
                string name=TreasureTitles[(int)item];
                Text(r.x,r.y+100,r.width,42,name,FitLabel(name,143,24,true),Paper,true,true);
                if(picking) HoldItem(r,new Offer(item,0));
                if(!Click(r)) continue;
                if(!picking) mapTreasure=i;
                else if(locked) detailTreasure=item;
                else replaceSlot=i;
            }
        }

        void BackTreasureChoice()
        {
            if(detailTreasure.HasValue) detailTreasure=null;
            else if(treasureStep==TreasureStep.Compare) treasureStep=TreasureStep.Pick;
            else ResetTreasurePanel();
        }

        internal void ConfirmReplacement()
        {
            if(!campaign.CanRemoveTreasure(replaceSlot)) return;
            if(swapVisit>=0) SubmitVisit(swapVisit,replaceSlot);
            else if(swapShop>=0) {
                if(campaign.ExchangeTreasure(replaceSlot,swapShop)) {
                    ResetShop();
                    Notify("已兑换并替换宝物");
                }
            } else campaign.ResolveTreasure(replaceSlot);
            ResetTreasurePanel();
        }

        void DrawTreasureChoice()
        {
            if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape) {
                BackTreasureChoice();
                Event.current.Use();
                return;
            }
            var item=swapVisit>=0?campaign.VisitGift(swapVisit).Value:
                swapShop>=0?campaign.Stock[swapShop].Equipment.Value:campaign.PendingTreasure.Value;
            bool picking=treasureStep==TreasureStep.Pick || treasureStep==TreasureStep.Compare;
            bool modal=detailTreasure.HasValue || treasureStep==TreasureStep.Compare || treasureStep==TreasureStep.Decline;
            if(!modal || Event.current.type==EventType.Repaint) DrawTreasureList(item,picking);
            if(!modal) return;
            Scrim(height);
            if(detailTreasure.HasValue) { TreasureDetail(detailTreasure.Value,false); return; }
            if(treasureStep==TreasureStep.Compare) { CompareTreasures(item); return; }
            if(treasureStep==TreasureStep.Decline) {
                if(ConfirmLoss(item,true)) {
                    campaign.ResolveTreasure(Campaign.TreasureLimit);
                    ResetTreasurePanel();
                }
                return;
            }
        }

        void DrawTreasureList(Treasure item,bool pick)
        {
            float y=Window(1198);
            bool battle=game!=null;
            string caption=battle?"战报  ·  "+RoomName(campaign.Current):swapShop>=0?"军需官":"行军途中";
            string title=battle?"大获全胜":swapShop>=0?"兑换宝物":campaign.Visit?.Title??"获赠宝物";
            Banner(y,battle?SceneStrip.Victory:SceneStrip.Camp,caption,title);
            Text(68,y+177,584,69,(pick?"选择旧宝物":"宝物已满")+"    "+TreasureCount+campaign.TreasureProgress,33,Gold,true,true);
            if(!pick) {
                var icon=new Rect(235,y+294,250,250);
                DrawTreasure(item,icon);
                HoldItem(icon,new Offer(item,0));
                Title(new Rect(60,y+555,600,78),TreasureTitles[(int)item],42,Gold,true);
                Lines(87,y+645,546,165,TreasureRules(item),30,Paper,true);
                if(campaign.Permanent(item)) Text(60,y+817,600,55,PermanentText,25,Gold,true,true);
                if(battle && campaign.Reward>0)
                    Text(60,y+875,600,52,$"军功 +{campaign.Reward}"+(campaign.Current==Room.Elite?"    ·    下一战阵势 +1":""),26,Jade,true,true);
                Box(66,y+944,588,2,Rule);
                Text(49,y+953,622,74,campaign.HasRemovable?"替换一件旧宝物，或放弃新宝物。":"没有可替换的宝物",26,Paper,true);
                if(Button(63,y+1066,270,88,"放弃新宝物")) treasureStep=TreasureStep.Decline;
                if(Button(351,y+1066,305,88,"选择替换",true,campaign.HasRemovable)) treasureStep=TreasureStep.Pick;
                return;
            }
            var pending=new Rect(60,y+255,600,81);
            Fill(pending,Panel);
            DrawTreasure(item,new Rect(89,pending.y+5,70,70));
            Text(175,pending.y,460,81,"待收取 · "+TreasureTitles[(int)item],29,Jade,false,true);
            if(Click(pending)) detailTreasure=item;
            DrawCarriedTreasures(y+349,true);
            Box(60,y+910,600,132,Panel);
            if(replaceSlot>=0) {
                var old=campaign.Equipment[replaceSlot];
                Box(60,y+910,5,132,Gold);
                Text(84,y+916,550,44,TreasureTitles[(int)old],26,Gold,false,true);
                Lines(84,y+963,550,73,ComparisonText(old),24,Paper);
            } else Text(60,y+910,600,132,"点击选择，长按查看详情",25,Grey,true);
            if(Button(63,y+1066,230,88,"返回")) { BackTreasureChoice(); return; }
            if(Button(311,y+1066,345,88,"查看替换",true,replaceSlot>=0)) treasureStep=TreasureStep.Compare;
        }

        string ComparisonText(Treasure item)
        {
            switch(item) {
                case Treasure.Sunzi: return "跳过遭遇战选牌，军功 +10\n每关最多 5 次。长平另备\n100 军功可断粮。";
                case Treasure.MilitiaRoll: return "开战随机召来骑兵或盾兵，\n首轮只承伤。骑兵会解除孤骑。";
                default: return TreasureRules(item);
            }
        }

        void CompareTreasures(Treasure item)
        {
            float y=Window(750,638);
            Title(new Rect(60,y+20,600,80),"确认替换？",39,Gold,true);
            for(int i=0;i<2;i++) {
                var entry=i==0?campaign.Equipment[replaceSlot]:item;
                float top=y+123+i*210;
                Box(69,top,582,196,Panel);
                DrawTreasure(entry,new Rect(84,top+40,115,115));
                Text(216,top+10,426,56,(i==0?"失去 · ":"获得 · ")+TreasureTitles[(int)entry],29,i==0?Coral:Jade,false,true);
                Lines(216,top+65,410,120,ComparisonText(entry),24,Paper);
            }
            string note=swapShop>=0?$"支付 {campaign.Stock[swapShop].Price} 军需，旧宝物无返还":
                swapVisit>=0 && campaign.Visit.Kind!=Campaign.RoadKind.Oath?
                    campaign.Visit.Options[swapVisit].Detail:"旧宝物丢弃，不返还军需。";
            if(swapVisit>=0 && item==Treasure.LastStandFlag) note=$"立誓后生命上限 {campaign.HealthLimit} → {campaign.HealthLimit-20}";
            if(campaign.Permanent(item)) note+="\n"+PermanentText;
            Lines(66,y+545,588,78,note,24,Coral,true);
            if(Button(74,y+636,252,81,"重新选择")) { BackTreasureChoice(); return; }
            if(Button(344,y+636,302,81,"确认替换",true)) ConfirmReplacement();
        }

        void FullShop(Offer offer)
        {
            float y=Window(564,610);
            var item=offer.Equipment.Value;
            Text(65,y+25,590,72,"宝物已满   "+TreasureCount,35,Gold,true,true);
            DrawTreasure(item,new Rect(283,y+109,154,154));
            Text(60,y+268,600,62,TreasureTitles[(int)item],30,Gold,true,true);
            Text(66,y+325,588,51,$"兑换需 {offer.Price} 军需 · 尚未扣款",25,Jade,true);
            bool sell=campaign.HasTradeableTreasure;
            bool allowed=sell || campaign.HasRemovable && campaign.Merit>=offer.Price;
            Text(65,y+381,590,53,sell?"可先上缴旧宝物，腾出位置。":!campaign.HasRemovable?"没有可替换的宝物":
                allowed?"旧宝物无法上缴，可选择替换。":"军需不足",25,Paper,true);
            if(Button(87,y+455,218,80,"返回")) { shopSelection=-1; return; }
            if(Button(324,y+455,309,80,sell?"前往上缴":"选择替换",true,allowed && !Replaying)) {
                if(sell) {
                    int target=shopSelection;
                    OpenShopPanel(true);
                    returnToOffer=target;
                    inventoryPage=campaign.Supplies.Count/GoodsPerPage;
                } else {
                    swapShop=shopSelection;
                    treasureStep=TreasureStep.Pick;
                }
            }
        }
    }
}
