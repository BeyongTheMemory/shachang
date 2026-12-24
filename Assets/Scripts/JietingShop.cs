using UnityEngine;

namespace Shachang
{
    public sealed partial class Jieting
    {
        void Coin(float x,float y,float size)
        {
            Tile(new Rect(x,y,size,size),marks,7);
        }

        internal int shopSelection=-1;
        int returnToOffer=-1;
        enum ShopPanel { Home, Exchange, TurnIn, Refresh }
        ShopPanel shopPanel;
        Texture2D quartermaster => PixelSheet("Quartermaster");
        internal int inventoryPage;
        bool ViewingShopCard => shopPanel==ShopPanel.Exchange && shopSelection>=0 &&
            campaign.Stock[shopSelection].Tactic.HasValue;

        internal void BackFromShop()
        {
            if(!ViewingShopCard) { CloseDialog(); return; }
            ClearPointer();
            shopSelection=-1;
        }

        void ResetShop()
        {
            returnToOffer=-1;
            shopSelection=-1;
            inventoryPage=0;
            shopPanel=ShopPanel.Home;
        }

        void TurnInItem(int slot)
        {
            var offer=campaign.CarriedOffer(slot);
            if(!campaign.TurnIn(slot)) return;
            int target=offer.Equipment.HasValue?returnToOffer:-1;
            ResetShop();
            if(target>=0 && campaign.PurchaseBlocked(target)==null) {
                shopPanel=ShopPanel.Exchange;
                shopSelection=target;
            }
            else if(target>=0) shopPanel=ShopPanel.Exchange;
            Notify($"已上缴{OfferName(offer)}    军需 +{offer.TurnInValue}");
        }

        static string OfferName(Offer offer) => offer.Equipment.HasValue
            ? Battle.TreasureTitles[(int)offer.Equipment.Value] : offer.Consumable.HasValue
            ? Battle.KitNames[(int)offer.Consumable.Value] : Battle.Cards[(int)offer.Tactic.Value].Name;

        internal void Exchange(int index)
        {
            if(!campaign.Buy(index)) return;
            Offer offer=campaign.Stock[index];
            ResetShop();
            Notify($"已兑换{OfferName(offer)}    军需 −{offer.Price}");
        }

        internal void OpenShopPanel(bool turnIn)
        {
            ResetShop();
            until=0;
            shopPanel=turnIn?ShopPanel.TurnIn:ShopPanel.Exchange;
        }

        void RefreshShop()
        {
            if(!campaign.RefreshShop()) return;
            if(Replaying) ResetShop();
            else OpenShopPanel(false);
            Notify($"货架已刷新    军需 −{Campaign.ShopRefreshPrice}");
        }

        void ConfirmRefresh()
        {
            float y=(height+MapTop-384)*.5f;
            PixelPanel(new Rect(56,y,608,384),Gold,Ink);
            Text(70,y+10,580,76,"刷新货架？",32,Gold,true,true);
            int kits=0;
            for(int i=0;i<Battle.KitNames.Length;i++) if(campaign.KitUnlocked((Kit)i)) kits++;
            string hint=kits<6 ? $"更换宝物和卡牌，锦囊有 {6-kits} 种与上批相同" : "更换宝物、锦囊和卡牌";
            Text(70,y+90,580,52,hint,FitLabel(hint,568,27,true),Paper,true);
            Text(70,y+142,580,48,"本店限刷新 1 次",25,Coral,true);
            Text(74,y+196,572,68,$"军需  {campaign.Merit} → {campaign.Merit-Campaign.ShopRefreshPrice}",28,Jade,true,true);
            if(Button(86,y+280,196,76,"取消")) { CancelTrade(); return; }
            if(Button(298,y+280,336,76,$"确认刷新  −{Campaign.ShopRefreshPrice}",true,!Replaying && campaign.CanRefreshShop))
                RefreshShop();
        }

        bool TradeButton(Rect rect,string label,bool turnIn,bool enabled)
        {
            Color color=turnIn?Hex(0x216660):Red;
            if(enabled && rect.Contains(Event.current.mousePosition)) color=Color.Lerp(color,Paper,.12f);
            ButtonFace(rect,enabled?color:Panel,!turnIn && enabled,enabled);
            Text(rect.x,rect.y,rect.width,rect.height,label,34,enabled?Linen:Grey,true,true);
            Diamond(rect.x+34,rect.center.y,10,Gold);
            Diamond(rect.xMax-34,rect.center.y,10,Gold);
            return enabled && Click(rect);
        }

        void DrawShop()
        {
            bool home=shopPanel==ShopPanel.Home;
            if(!home && !Replaying && Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.Escape) {
                Event.current.Use();
                BackFromShop();
                return;
            }
            float artHeight=Mathf.Min(900,height-MapTop-288);
            float y=MapTop+(height-MapTop-288-artHeight)*.5f;
            GUI.DrawTexture(new Rect(0,y,Width,artHeight),quartermaster,ScaleMode.ScaleToFit);
            Box(0,y,Width,3,Gold);
            y+=artHeight;
            Box(0,y,Width,3,Gold);
            bool receipt=home && Time.unscaledTime<until;
            Text(0,y+4,Width,74,receipt?notice:"军需出入，逐笔登记。",receipt?25:28,receipt?Jade:Paper,true);
            bool active=home && !Replaying;
            if(TradeButton(new Rect(36,y+80,312,96),"兑  换",false,active)) OpenShopPanel(false);
            if(TradeButton(new Rect(372,y+80,312,96),"上  缴",true,active)) OpenShopPanel(true);
            if(Button(36,y+194,648,74,"继续行军",false,active)) ContinueRoute();
            if(home) return;

            Box(0,MapTop,Width,height-MapTop,new Color(.02f,.04f,.09f,.76f));
            if(shopPanel==ShopPanel.Refresh) { ConfirmRefresh(); return; }
            bool buy=shopPanel==ShopPanel.Exchange;
            if(shopSelection>=0) {
                if(ViewingShopCard) {
                    PixelPanel(new Rect(14,MapTop+8,692,height-MapTop-24),Gold,Ink);
                    ShopCardDetail();
                } else ConfirmTrade(buy);
                return;
            }
            float panelHeight=buy?Mathf.Min(height-MapTop-32,1250):TurnInHeight();
            float top=(height+MapTop-panelHeight)/2, bottom=top+panelHeight;
            PixelPanel(new Rect(14,top,692,panelHeight),Gold,Ink);
            Text(46,top,96,96,buy?"兑换":"上缴",34,Gold,false,true);
            if(buy && Campaign.HasShopRefresh(campaign.RulesVersion)) {
                string label=campaign.ShopRefreshed?"已刷新":$"刷新 · {Campaign.ShopRefreshPrice}";
                if(Button(142,top+14,194,68,label,false,!Replaying && campaign.CanRefreshShop)) {
                    shopPanel=ShopPanel.Refresh;
                    return;
                }
            }
            Text(340,top,202,96,"军需  "+campaign.Merit,27,Gold,true,true);
            var close=new Rect(546,top+16,130,64);
            DrawCloseIcon(close,!Replaying);
            if(!Replaying && Click(close)) {
                ResetShop();
                return;
            }
            if(buy) DrawExchange(top+96,bottom);
            else DrawTurnIn(top+96,bottom);
        }

        void DrawExchange(float top,float bottom)
        {
            int visible=0;
            for(int i=0;i<campaign.Stock.Count;i++)
                if(!campaign.Stock[i].Tactic.HasValue && campaign.ShowOffer(i)) visible++;
            float row=(bottom-top-238-(campaign.RandomShop?302:0))/Mathf.Max(1,visible);
            for(int group=0;group<2;group++) {
                bool equipment=group==0;
                int count=0;
                for(int i=0;i<campaign.Stock.Count;i++)
                    if(!campaign.Stock[i].Tactic.HasValue && campaign.Stock[i].Equipment.HasValue==equipment && campaign.ShowOffer(i)) count++;
                ShopSection(top);
                Text(54,top,162,62,equipment?"宝物":"锦囊",30,Gold,false,true);
                string summary=equipment ? (count==0?"宝物已全部拥有":"自动装备 · 本局游戏生效") :
                    $"携带 {campaign.Supplies.Count}/{campaign.SupplyCapacity} · 可重复兑换";
                Text(222,top,458,62,summary,24,Paper,true);
                top+=63;
                for(int i=0;i<campaign.Stock.Count;i++) {
                    if(campaign.Stock[i].Tactic.HasValue || campaign.Stock[i].Equipment.HasValue!=equipment || !campaign.ShowOffer(i)) continue;
                    DrawOffer(i,top+row*.5f,row);
                    top+=row;
                    if(--count>0) Box(50,top,620,2,Rule);
                }
                top+=24;
            }
            if(campaign.RandomShop) DrawShopCards(top);
            string hint=Time.unscaledTime<until?notice:
                Campaign.HasShopRefresh(campaign.RulesVersion) && !campaign.ShopRefreshed ?
                    (campaign.CanRefreshShop?"本店限刷新 1 次":"军需不足，无法刷新"):"军需可留到下一关";
            Text(26,bottom-62,668,55,hint,25,Jade,true,true);
        }

        internal const int GoodsPerPage=6;
        const float InventoryRow=108;
        int InventoryPages => Mathf.Max(1,(campaign.InventoryCount+GoodsPerPage-1)/GoodsPerPage);

        float TurnInHeight()
        {
            int count=campaign.InventoryCount;
            if(count==0) return 356;
            bool both=campaign.Supplies.Count>0 && count>campaign.Supplies.Count;
            return 96+76+(both?124:62)+Mathf.Min(count,GoodsPerPage)*InventoryRow+(InventoryPages>1?84:0);
        }

        internal void PreviewTurnIn(int slot)
        {
            if(shopPanel==ShopPanel.TurnIn && campaign.CarriedOffer(slot).TurnInValue>0)
                shopSelection=slot;
        }

        internal void CancelTrade() => ResetShop();

        internal void SubmitTrade()
        {
            if(shopSelection<0 || Replaying) return;
            if(shopPanel==ShopPanel.TurnIn) TurnInItem(shopSelection);
            else if(shopPanel==ShopPanel.Exchange) Exchange(shopSelection);
        }

        void DrawTurnIn(float top,float bottom)
        {
            int start=inventoryPage*GoodsPerPage, end=Mathf.Min(start+GoodsPerPage,campaign.InventoryCount);
            if(end==0) Text(36,top,648,174,"暂无可上缴的锦囊或宝物",28,Grey,true);
            for(int slot=start;slot<end;slot++) {
                if(slot==start || slot==campaign.Supplies.Count) {
                    bool kit=slot<campaign.Supplies.Count;
                    ShopSection(top);
                    Text(54,top,162,62,kit?"锦囊":campaign.LimitedTreasures?$"宝物 {campaign.Equipment.Count}/12":"宝物",25,Gold,false,true);
                    string note=kit?$"携带 {campaign.Supplies.Count}/{campaign.SupplyCapacity} · 上缴腾出空位":"上缴后失去对应效果";
                    Text(222,top,458,62,note,24,Paper,true);
                    top+=62;
                }
                DrawOffer(slot,top+InventoryRow*.5f,InventoryRow);
                top+=InventoryRow;
                if(slot+1<end && slot+1!=campaign.Supplies.Count) Box(50,top,620,2,Rule);
            }
            if(InventoryPages>1) {
                if(Button(48,bottom-152,168,66,"上一页",false,inventoryPage>0 && !Replaying)) inventoryPage--;
                if(Button(504,bottom-152,168,66,"下一页",false,inventoryPage+1<InventoryPages && !Replaying)) inventoryPage++;
                Text(220,bottom-152,280,66,$"{inventoryPage+1} / {InventoryPages}",25,Paper,true);
            }
            string hint=Time.unscaledTime<until?notice:"按兑换价的 30% 计算，向下取整";
            Text(26,bottom-70,668,58,hint,25,Jade,true,true);
        }

        string ShopTreasureEffect(Treasure item)
        {
            if(item==Treasure.Saddle && !Campaign.HasDistanceSaddle(campaign.RulesVersion)) return "每回合基础防御 +1";
            if(item==Treasure.Parasol && campaign.ParasolLevel>=2)
                return $"开战召骑，每轮防御 +{2*DisplayScale}"+(campaign.ParasolLevel==3?$"，骑兵生命 +{3*DisplayScale}":"");
            return Battle.TreasureEffect(item,campaign.RulesVersion);
        }

        void ShopSection(float top)
        {
            Box(18,top,684,62,Panel);
            Diamond(38,top+30,10,Gold);
        }

        void DrawShopCards(float top)
        {
            ShopSection(top);
            Text(54,top,162,58,"卡牌",30,Gold,false,true);
            Text(200,top,460,58,"点选查看效果 · 每张限购一次",23,Paper,true);
            for(int i=0;i<Campaign.ShopCardCount;i++) {
                int index=campaign.Stock.Count-Campaign.ShopCardCount+i;
                var offer=campaign.Stock[index];
                var card=offer.Tactic.Value;
                float x=34+i*133;
                var cell=new Rect(x,top+69,121,174);
                SmallCard(card,new Rect(cell.x+3,cell.y+3,cell.width-6,cell.height-60));
                string blocked=ShopBlock(index);
                if(blocked=="已兑换") {
                    Fill(cell,new Color(.04f,.1f,.1f,.76f));
                    Text(x,top+120,121,60,"已兑换",24,Gold,true,true);
                } else {
                    Coin(x+20,top+254,34);
                    Text(x+59,top+247,60,46,offer.Price.ToString(),28,blocked==null?Gold:Grey,false,true);
                    if(!Replaying && CardClick(new Rect(x,cell.y,cell.width,225),card)) PreviewShopCard(index);
                }
            }
        }

        internal void PreviewShopCard(int index)
        {
            if(campaign.Shopping && campaign.ShowOffer(index) && campaign.Stock[index].Tactic.HasValue)
                { shopPanel=ShopPanel.Exchange; shopSelection=index; }
        }

        void ShopCardDetail()
        {
            var offer=campaign.Stock[shopSelection];
            Card card=offer.Tactic.Value;
            var move=DisplayedCard(card);
            int owned=0;
            foreach(var copy in campaign.Deck) if(copy==card) owned++;
            float space=MapBottom-MapTop;
            float w=Mathf.Min(360,space*.31f);
            float h=w*351/248;
            float y=MapTop+(space-h-300)*.40f;
            Text(0,y-90,Width,70,move.Name+" · "+move.Cost+" 粮草",36,Gold,true,true);
            PaintCardFace(card,new Rect((Width-w)*.5f,y,w,h),w,false,false);
            string tips=Keywords(card,move);
            float top=y+h+16, available=MapBottom-110-top;
            float keywords=tips=="" ? 0 : Mathf.Min(122,available*.48f);
            Lines(44,top,632,available-keywords,move.Detail,27,Paper,true);
            if(keywords>0) Lines(44,top+available-keywords,632,keywords,tips,23,Jade,true);
            Text(24,MapBottom-106,672,74,campaign.GrantsUnyielding(card) ?
                "兑换后额外获得「不屈」并加入牌库" : $"牌库已有 {owned} 张 · 兑换后加入牌库",26,Jade,true);
            string blocked=ShopBlock(shopSelection);
            Box(18,MapBottom,684,2,Rule);
            if(Button(36,MapBottom+34,210,94,"返回购物界面")) { BackFromShop(); return; }
            if(Button(264,MapBottom+34,420,94,$"{blocked??"兑换"} · {offer.Price} 军需",true,!Replaying && blocked==null))
                Exchange(shopSelection);
        }

        void ConfirmTrade(bool buy)
        {
            var offer=buy?campaign.Stock[shopSelection]:campaign.CarriedOffer(shopSelection);
            if(buy && campaign.TreasureFull && offer.Equipment.HasValue) { FullShop(offer); return; }
            string action=buy?"兑换":"上缴";
            int change=buy?-offer.Price:offer.TurnInValue;
            float h=buy?400:454,y=(height+MapTop-h)*.5f;
            PixelPanel(new Rect(56,y,608,h),Gold,Ink);
            Text(70,y+8,580,76,action+"「"+OfferName(offer)+"」？",32,Gold,true,true);
            HoldItem(new Rect(70,y+8,580,196),offer);
            var icon=new Rect(98,y+96,100,100);
            if(offer.Equipment.HasValue) DrawTreasure(offer.Equipment.Value,icon);
            else DrawKit(offer.Consumable.Value,icon);
            Lines(224,y+88,392,114,offer.Equipment.HasValue?ShopTreasureEffect(offer.Equipment.Value):
                KitSummary(offer.Consumable.Value),25,Paper,true);
            if(!buy) Text(74,y+206,572,52,offer.Equipment.HasValue?"上缴后失去该宝物的效果":"上缴后腾出 1 个锦囊格",24,Coral,true);
            Text(74,y+h-188,572,68,$"军需  {campaign.Merit} → {campaign.Merit+change}",28,Jade,true,true);
            if(Button(86,y+h-104,196,76,"取消")) { CancelTrade(); return; }
            string amount=buy?"−"+offer.Price:"+"+offer.TurnInValue;
            if(Button(298,y+h-104,336,76,"确认"+action+"  "+amount,true,!Replaying)) SubmitTrade();
        }

        string ShopBlock(int index)
        {
            string reason=campaign.PurchaseBlocked(index);
            return reason=="军功不足"?"军需不足":reason;
        }

        void DrawOffer(int index,float y,float row)
        {
            bool buy=shopPanel==ShopPanel.Exchange;
            var offer=buy?campaign.Stock[index]:campaign.CarriedOffer(index);
            HoldItem(new Rect(40,y-row/2,632,row),offer);
            float size=Mathf.Min(92,row-8);
            var icon=new Rect(94-size/2,y-size/2,size,size);
            string effect;
            if(offer.Equipment.HasValue) {
                Treasure item=offer.Equipment.Value;
                DrawTreasure(item,icon);
                effect=ShopTreasureEffect(item);
            } else {
                Kit kit=offer.Consumable.Value;
                DrawKit(kit,icon);
                effect=KitSummary(kit);
            }
            if(!buy && offer.TurnInValue==0) {
                if(offer.Equipment.HasValue && campaign.Permanent(offer.Equipment.Value)) effect="不可丢弃，不可上缴";
                Text(151,y-42,350,38,OfferName(offer),26,Paper,false,true);
                Lines(151,y-4,350,50,effect,21,Jade);
            } else if(offer.Equipment>=Treasure.HanManual) {
                string summary=offer.Equipment switch {
                    Treasure.HanManual => "首队新兵立即行动",
                    Treasure.SilverStirrup => $"每轮首次用{Battle.ChargeCardLabel}\n消耗距离时保留一半",
                    Treasure.MilitiaRoll => "随机骑兵或盾兵\n骑兵解除孤骑",
                    Treasure.HeavyArmor => "跨轮保留至多 30 防御\n开场距离至多 1",
                    Treasure.Repeater => "每轮首张低费单攻\n追加 10 固定伤害",
                    Treasure.Sunzi => "跳过选牌军功 +10\n长平另备 100 可断粮",
                    Treasure.Wumu => "每关一次 · 训练后\n付 100 军功再删一张",
                    Treasure.Yinfu => "每关首删指定一张\n下战【天生-临时】",
                    Treasure.Warrant => "精英战选牌五选一",
                    _ => effect
                };
                Text(151,y-40,243,34,OfferName(offer),25,Gold,false,true);
                Lines(151,y-7,243,48,summary,19,Jade);
            } else if(offer.Equipment.HasValue && Battle.IsCavalryTreasure(offer.Equipment.Value)) {
                Text(151,y-40,243,34,"骑兵 · "+OfferName(offer),24,Gold,false,true);
                Lines(151,y-7,243,48,effect,19,Jade);
            } else if(offer.Equipment.HasValue && Battle.IsArcherTreasure(offer.Equipment.Value)) {
                Text(151,y-39,243,34,"弓手 · "+OfferName(offer),24,Gold,false,true);
                Text(151,y-6,243,45,effect,19,Jade,false,true);
            } else if(offer.Equipment.HasValue && TumuLoot.Rank(offer.Equipment.Value)==CardRank.Di) {
                Text(151,y-40,243,34,"地级 · "+OfferName(offer),24,Hex(0xd7acff),false,true);
                string tip=offer.Equipment==Treasure.ImperialToken?"粮草 +2，多抽2张牌，首牌免费":
                    offer.Equipment==Treasure.Artillery?"第三轮全敌 4×3，力竭一轮":
                    campaign.ParasolLevel==3?$"开战召骑，每轮防御 +{2*DisplayScale}\n骑兵生命 +{3*DisplayScale}":campaign.ParasolLevel==2?$"开战召骑，每轮防御 +{2*DisplayScale}":"开战召一队骑兵";
                Text(151,y-8,243,48,tip,18,Jade);
            } else if(offer.Consumable==Kit.LastStand) {
                Text(151,y-39,238,32,OfferName(offer),25,Paper,false,true);
                Text(151,y-9,242,48,effect,18,Jade);
            } else {
                Text(151,y-39,238,40,OfferName(offer),28,Paper,false,true);
                Text(151,y,238,36,effect,22,Jade);
            }
            if(buy || offer.TurnInValue>0) {
                Coin(395,y-20,40);
                Text(439,y-32,74,64,buy?offer.Price.ToString():"+"+offer.TurnInValue,28,Gold,false,true);
            }
            bool permanent=offer.Equipment.HasValue && campaign.Permanent(offer.Equipment.Value);
            string blocked=buy?ShopBlock(index):permanent?"【永久】":offer.TurnInValue>0?null:"不可上缴";
            if(buy && blocked=="宝物已满") blocked=null;
            float button=Mathf.Min(72,row-14);
            var r=new Rect(517,y-button/2,149,button);
            if(blocked!=null) {
                Fill(r,Panel);
                Text(r.x,r.y,r.width,r.height,blocked,24,permanent?Gold:blocked=="已装备"?Jade:Grey,true,true);
            } else if(Button(r.x,r.y,r.width,r.height,buy?"兑换":"上缴",true,!Replaying)) {
                if(buy) shopSelection=index;
                else PreviewTurnIn(index);
            }
        }
    }
}
