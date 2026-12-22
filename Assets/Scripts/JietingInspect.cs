using System.Collections.Generic;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        internal enum Inspection { None, Draw, Discard, Treasure, Fort, RunDeck, ArcherChoice }
        Inspection inspection;
        int retrieveFromHand=-1, pressedDiscard=-1;
        internal bool ChoosingDiscard => retrieveFromHand>=0;

        internal void RetrieveDiscard(int visibleIndex)
        {
            if(!ChoosingDiscard || visibleIndex<0 || visibleIndex>=pileView.Count) return;
            int index=retrieveFromHand;
            // The panel shows the most recent discard first.
            int discardIndex=pileView.Count-1-visibleIndex;
            CloseInspection();
            PlayCard(index,null,discardIndex);
        }
        internal bool Inspecting => inspection!=Inspection.None;
        readonly List<Card> pileView=new List<Card>();
        internal IReadOnlyList<Card> VisiblePile => pileView;
        float pileOffset, scrollOrigin, pressY;
        bool scrolling;

        internal Card? EnlargedCard { get; private set; }
        int detailHandIndex;
        bool detailInnate, detailRetained;
        readonly HashSet<int> retainedView=new HashSet<int>();
        readonly HashSet<int> innateView=new HashSet<int>();
        Rect detailWindow;
        internal Rect DetailCloseButton => new Rect(detailWindow.xMax-120,detailWindow.y+8,112,76);
        Vector2? detailPress;

        void DrawCloseIcon(Rect hit,bool enabled=true)
        {
            // Keep the original touch area around the smaller square icon.
            Rect face=new Rect(hit.xMax-64,hit.y,64,64);
            ButtonFace(face,enabled && hit.Contains(Event.current.mousePosition) ? Hex(0xcc583d) : Red,true,enabled);
            for(int i=-3;i<=3;i++) {
                float x=face.center.x-5+i*4;
                Box(x,face.center.y-5+i*4,10,10,Paper);
                if(i!=0) Box(x,face.center.y-5-i*4,10,10,Paper);
            }
        }

        void OpenCardDetail(Card card)
        {
            if(RevealedChoice) return;
            detailInnate=heldCard==card && heldInnate;
            detailRetained=heldCard==card && heldRetained;
            detailHandIndex=pointing ? sourceIndex : -1;
            ReplaceDialog();
            EnlargedCard=card;
        }

        bool HandleCardDetail(EventType type,Vector2 point)
        {
            if(type==EventType.KeyDown && Event.current?.keyCode==KeyCode.Escape) {
                CloseDialog();
                return true;
            }
            if(type==EventType.MouseDown) detailPress=point;
            else if(type==EventType.MouseDrag || type==EventType.MouseUp) {
                if(detailPress.HasValue && (point-detailPress.Value).sqrMagnitude>=DragThreshold*DragThreshold)
                    detailPress=null;
                if(type==EventType.MouseUp && detailPress.HasValue) {
                    Vector2 start=detailPress.Value;
                    detailPress=null;
                    if((!detailWindow.Contains(start) && !detailWindow.Contains(point)) ||
                       (DetailCloseButton.Contains(start) && DetailCloseButton.Contains(point)))
                        EnlargedCard=null;
                }
            }
            return type==EventType.MouseDown || type==EventType.MouseDrag || type==EventType.MouseUp ||
                type==EventType.ScrollWheel || type==EventType.KeyDown || type==EventType.KeyUp;
        }

        // The short face stays readable. Only explain mechanics relevant to this card.
        static string Keywords(Card card,Tactic move)
        {
            string rules="";
            if(card==Card.VolleyPower || card==Card.StringWind || (card>=Card.DrawString && card<=Card.SunShot))
                rules+="\n【弓力】可跨回合保留。消耗弓力能增强射击，满弦时首击无视防御。";
            if(move.Detail.Contains("剑意"))
                rules+="\n【剑意】可跨回合保留，强化下次攻击的第一剑。";
            if(card==Card.ArmorPiercer || card==Card.Rainbow || card==Card.HeartShot || card==Card.SunShot)
                rules+="\n【穿甲】伤害直接扣除生命，目标的防御值不变。";
            if(card==Card.PierceHeart || card==Card.InsightStrike)
                rules+="\n【破绽】承伤 +50%，轮数累加。";
            if(card==Card.FeignRetreat)
                rules+="\n【力竭】目标造成的伤害减少 50%。";
            if((IsCharge(card) || move.Detail.Contains("冲锋")) && !move.Detail.Contains("清空距离"))
                rules+="\n【冲锋】按距离攻击后清空距离。";
            if(move.Detail.Contains("机动"))
                rules+="\n【机动】距离每次增减算一次。例如距离从1升至4，只算一次。";
            if(move.Detail.Contains("孤骑"))
                rules+="\n【孤骑】场上没有己方骑兵队。剧情友军不计。";
            if(move.Detail.Contains("固定伤害"))
                rules+="\n【固定伤害】不受士气、力竭、破绽和翻倍影响，仍会扣防。";
            return rules.TrimStart('\n');
        }

        string HandEffect(Card card)
        {
            if(card==Card.Cavalry && (game.RiderArmor>0 || game.ParasolLevel==3))
                return $"新兵基础生命 {game.NewRiderLife}";
            if(card==Card.ChargeRecruit) {
                string summon=game.Riders.Count>=game.RiderCapacity && game.Riders.Count>0 ?
                    $"替换最早的{(game.Riders[0].Elite?"虎豹骑":"骑兵")}（{game.Riders[0].Life} 血）" : "召唤一队";
                return game.ChargedThisTurn ? summon+" · 距离 +"+(game.DistanceAfterGain(1)-game.Distance) : summon;
            }
            if(card==Card.FlankingRide)
                return $"骑兵 {game.CavalryCount} 队 · 距离 {game.Distance} → {game.DistanceAfterGain(game.FlankingGain)}";
            if(card==Card.WindRider) return $"本回合机动 {game.MovesThisTurn} 次";
            if(card==Card.SevenCharges || card==Card.Comeback || card==Card.Overrun)
                return $"本回合冲锋 {game.ChargeCount} 次";
            if(card>=Card.LoneStrike && card<=Card.Decapitate && !IsAttack(card))
                return game.Lone ? "当前处于孤骑状态" : $"当前有 {game.CavalryCount} 队骑兵";
            if(card==Card.AwaitOpening) return $"当前弓力 {game.BowPower}";
            if(card==Card.VolleyPower || card==Card.StringWind || (card>=Card.DrawString && card<=Card.SunShot && !IsAttack(card))) return $"弓力 {game.BowPower} / {game.BowLimit}"+(game.AtFullTension?" · 满弦":"");
            if(card==Card.SwordStorm) return $"弃牌堆攻击牌 {game.DiscardAttacks} 张 · 随机出剑";
            if(card==Card.Barrage) return $"随机 {game.Distance} 箭"+(game.KeepAttackDistance ? " · 保留距离" : "");
            if(UsesPower(card) && game.PiercesGuard(card) && card!=Card.ArmorPiercer && card!=Card.HeartShot && card!=Card.SunShot)
                return "首击穿甲";
            if(card==Card.ReformShields) return game.BonusActive(card) ? "取回防御 · 再抽 1 张" : "抽 1 张牌";
            if(game.LifeCost(card)>0) return game.Health<=game.LifeCost(card) ? "将触发不屈 · 复活至 1 生命" :
                $"自身生命 {game.Health} → {game.Health-game.LifeCost(card)}";
            if((card==Card.ShieldSummon || card==Card.ShieldReinforcements || card==Card.HoldGround) && game.BulwarkActive) return $"万夫莫开 · 每队回合初防御 +{3*game.Scale}";
            if(card==Card.PatientDefense) return $"完全格挡后士气 +{game.MoralePerBlock+1}";
            if(card==Card.SideBySide) return $"盾兵 {game.ShieldCount} 队";
            if(card==Card.Replenish) return game.CanReplenishBySummoning ? "召唤一队满血盾兵" : $"盾兵合计恢复 {game.ReplenishLife} 点生命";
            if(card==Card.GrainRaid) return $"粮草 +{game.RaidGrain}";
            if(card==Card.Courier) return $"抽 {game.CourierDraw} 张牌";
            if(card==Card.Plunder) return "粮草 +2";
            if(card==Card.Regroup) return game.BonusActive(card) ? "取回后撤 · 再抽 2 张" : "抽 2 张牌";
            if(card==Card.ReinIn) return $"距离 −{game.DistanceCost(card)}";
            if(card==Card.TravelLight) return "距离 −2 · 粮草 +2";
            if(card==Card.SpurOn) return "距离 −1 · 抽 2 张牌";
            if(card==Card.MountedGuard) return $"骑兵 {game.CavalryCount} 队";
            if(card==Card.Forage) return $"骑兵 {game.CavalryCount} 队 · 粮草 +{game.CavalryCount}";
            if(card==Card.Recruit) return game.BonusActive(card) ? "抽 2 张牌 · 召唤一队骑兵" : "抽 2 张牌";
            if(card==Card.ShedGuard) return $"防御 −{game.Guard} · 距离 +{game.DistanceAfterGain(game.DistanceFromGuard)-game.Distance}";
            if(card==Card.Roam && game.Roaming) return $"本回合游弋还可抽 {game.RoamDrawsLeft} 张";
            if(card==Card.Stockpile) return $"按当前距离，下回合粮草 +{game.ReserveGrain}";
            if(card==Card.QuickRetreat) return $"距离 {game.Distance} → {game.DistanceAfterGain(2)}"+(game.BonusActive(card) ? " · 抽 1 张" : "");
            if(card==Card.ChaseWind && game.ChasingWind) return $"本回合追风还可抽 {game.WindDrawsLeft} 张";
            if(card==Card.DrawBow || card==Card.Conceal || card==Card.Retreat || card==Card.Whip || card==Card.Dust)
                return "距离 +"+(game.DistanceAfterGain(card==Card.Dust?3:1)-game.Distance);
            if(card==Card.LongRaid) return $"距离 {game.Distance} → {game.DistanceAfterGain(game.Distance)}";
            return null;
        }

        // The live heading already includes all hits. Keep conditions and secondary effects below it.
        string HandRules(Card card,Tactic move)
        {
            int u=game.Scale;
            string rules=card switch {
                Card.Strike or Card.ShieldStrike or Card.Guard or Card.SwordGuard or Card.BowGuard or
                    Card.ShieldGuard or Card.SwordStrike or Card.Swallow or Card.Rainbow => "",
                Card.Overlord => "项羽出击，遵守中军保护。",
                Card.Counter => "本回合增加过距离时，伤害提高。",
                Card.ThousandRide => "距离越远，伤害越高。距离至少为 10 时额外增伤。",
                Card.Decapitate => "仅孤骑可用。可向任意敌人冲锋。",
                Card.LoneStrike => "孤骑时伤害翻倍。",
                Card.SwallowSpear => "本回合已冲锋时，距离 +1，抽 1 张牌。",
                Card.Sling => "消耗 1 点距离。",
                Card.RideShoot => "消耗至多 3 点距离，每点射 1 箭。",
                Card.PiercingLance => $"攻击前移除目标至多 {5*u} 点防御。",
                Card.Trample => "击杀目标时，距离 +2。",
                Card.InsightStrike => "连击结束后，施加 2 轮破绽。",
                Card.SwordWave => "本回合已打出过连击牌时，此牌免费。",
                Card.BambooBreak => "本回合此前每打出 1 张连击牌，多斩 1 剑。",
                Card.ChaseMoon => "本回合已打出过连击牌时，抽 1 张牌。",
                Card.LotusSong => "击杀后，剩余剑数转向下一名可攻击的敌人。",
                Card.ForestStrike or Card.FreeForestStrike => "将 1 张 0 费「其徐如林」加入弃牌堆。副本仅本场有效，也能生成新副本。",
                Card.PierceHeart => "目标已有破绽时，此牌伤害翻倍。",
                Card.ShadowStrike => "可越过前排攻击任意敌人。",
                Card.TenSteps => "可攻击任意敌人。击杀后此牌回手，本回合免费。",
                Card.ThroatCut => "剑意效果翻倍，随后清空剑意。",
                Card.SplitSky => "剑意效果变为 3 倍，随后清空剑意。",
                Card.SwallowTurn => "本回合已打出过防御牌时，获得 1 层闪避。",
                Card.BackEdge => "随机将弃牌堆 1 张攻击牌放至抽牌堆顶。",
                Card.FlyingSword => "将此牌放回抽牌堆底。",
                Card.FatalCut => "击杀目标时返还 2 粮草。",
                Card.SwordStorm => "弃牌堆每有 1 张攻击牌，对随机敌人出剑 1 次。",
                Card.ArrowRain => "距离为 3 至 5 时伤害提高。可命中受保护的主将，不消耗距离。",
                Card.Snipe => "可攻击任意敌人。距离为 3 至 5 时伤害提高。攻击后距离 +1。",
                Card.BowStrike => "距离大于 2 时伤害提高。攻击后距离 −1。",
                Card.ArmorPiercer => "距离至少为 6 时，伤害提高并穿甲。",
                Card.CloseShot => "距离小于 3 时伤害提高。",
                Card.TurningShot => "本回合减少过距离时，伤害提高。",
                Card.LastShot => "仅距离为 0 时可用。攻击后距离 +3。",
                Card.PartingShot => "攻击后距离 +1。",
                Card.TrialShot => "抽 1 张牌。",
                Card.RetreatingShot => "距离小于 3 时，命中后距离 +2。",
                Card.DoubleShot => game.KeepAttackDistance ? "保留距离。" : "每箭命中后距离 −1。",
                Card.Barrage => "每点距离随机射 1 箭，可命中受保护的主将。" + (game.KeepAttackDistance ? "保留距离。" : "每箭消耗 1 点距离。"),
                Card.FeintShot => "本箭不获得弓力或满弦加成，保留全部弓力。",
                Card.CloudPiercer => "弓力效果翻倍。",
                Card.TwinEagles => "另随机对 1 名敌人造成相同伤害。",
                Card.OpportunityShot => "击杀目标时返还本次消耗的弓力。",
                Card.Hunt => "每击杀 1 名敌人，距离 +2。",
                Card.CoveredStrike => "有己方盾兵时伤害翻倍。",
                Card.Flood => "可命中受保护的主将。",
                Card.Sheathe => "本回合已打出过连击牌时，抽 1 张牌。",
                Card.HiddenSword => "获得 2 层剑意。",
                Card.Stronghold => "全敌力竭 1 轮，伤害减半。",
                Card.CartShield => "不受阵势影响。",
                Card.ReformRanks => "本回合已冲锋时，距离 +1。",
                Card.MountedGuard => $"每队骑兵额外提供 {u} 点防御。",
                Card.RestHorse => "本回合未冲锋时，下回合开始时距离 +2。",
                Card.LoneGuard => "孤骑时防御提高。",
                Card.Skirmish => "距离 +1。",
                Card.SteadyBreath => "获得 2 点弓力。",
                Card.United => "本战阵势 +2。",
                Card.BackToWater => $"生命不高于 {game.HealthLimit/2} 时防御提高。",
                Card.BloodShield => $"失去 {u} 点生命。",
                Card.ReadMoves => "本回合每完全格挡一击，下回合多抽 1 张牌，最多 2 张。",
                Card.ShieldSpikes => $"本回合每受一击，反弹 {u} 点固定伤害。完全格挡也触发，可叠加。",
                Card.Parry => $"本回合每次完全格挡，反击 {HandLabel.Number(game.CounterDamage(2*u),2*u)} 点伤害。可叠加。",
                Card.DesperateCounter => $"本回合每次完全格挡时反击。生命不高于 {game.HealthLimit/4} 时伤害提高。",
                _ => null
            };
            return rules==null ? move.Detail : move.WithTraits(rules);
        }

        void DrawEnlargedCard(Card card)
        {
            var move=DisplayedCard(card);
            bool inHand=detailHandIndex>=0;
            string blocked=inHand && !Discarding && !move.Unplayable ? game.Blocked(detailHandIndex) : null;
            var label=inHand ? HandText(card,move) : default;
            float statHeight=label.Stat==null ? 0 : 54;
            string effect=blocked ?? (inHand ? HandEffect(card) : null);
            const float width=480, x=(Width-width)/2, textWidth=width-44;
            style.font=body;
            style.fontStyle=FontStyle.Normal;
            style.fontSize=29;
            style.wordWrap=true;
            bool rich=style.richText;
            style.richText=true;
            string rules=(label.Stat==null ? move.Detail : HandRules(card,move))+(detailInnate?"\n【"+Tactic.InnateLabel+"】"+Tactic.InnateRule:"")+(detailRetained?"\n"+Tactic.RetainRule:"");
            if(inHand && game.MasterArcherActive && (card==Card.Snipe || card==Card.ArrowRain))
                rules=rules.Replace("3 至 5","2 至 6");
            string tips=Keywords(card,move);
            float lines=rules.Length==0 ? 0 : style.CalcHeight(new GUIContent(rules),textWidth);
            style.richText=rich;
            style.fontSize=24;
            float tipHeight=tips=="" ? 0 : style.CalcHeight(new GUIContent(tips),textWidth-24)+34;
            style.wordWrap=false;
            // Leave the bottom crest clear of both the rules and the live effect.
            const float footer=66;
            float textHeight=106+statHeight+lines+tipHeight+(effect==null?0:60)+footer;
            float artSize=Mathf.Clamp(height-114-textHeight,160,width);
            float h=artSize+textHeight;
            float y=Mathf.Max(42,((inHand ? HandTop : height)-h)/2);
            Box(0,0,Width,height,new Color(.02f,.04f,.08f,.78f));
            detailWindow=new Rect(x-8,y-8,width+16,h+16);
            var frame=FrameFor(card);
            Fill(detailWindow,frame.Dark);
            DrawCardArt(card,new Rect(x+(width-artSize)/2,y,artSize,artSize),inHand && game.BonusActive(card));
            float top=y+artSize;
            Box(x,top,width,textHeight,frame.Paper);
            DrawNameplate(card,new Rect(x,top,width,78));
            DrawRankBorder(card,detailWindow);
            DrawCloseIcon(DetailCloseButton);
            PixelPanel(new Rect(x,y,120,62),Gold,Ink);
            if(move.Unplayable) Text(x,y,120,62,"无法打出",25,Coral,true,true);
            else {
                int cost=inHand ? game.CostAt(detailHandIndex) : game?.BaseCost(card) ?? move.Cost;
                Tile(new Rect(x+8,y+7,48,48),items,15);
                Text(x+57,y,55,62,cost.ToString(),40,cost==0?Jade:Paper,true,true);
            }
            Text(x,top+2,width,74,move.Name,42,frame.Title,true,true);
            if(statHeight>0) HandLine(x+22,top+84,textWidth,statHeight,label.Main,34,true);
            if(lines>0) {
                style.richText=true;
                Paragraph(x+22,top+90+statHeight,textWidth,lines,rules,29,Ink);
                style.richText=rich;
            }
            if(tipHeight>0) {
                float at=top+102+statHeight+lines;
                Box(x+22,at,textWidth,tipHeight-10,Hex(0x193342));
                Box(x+22,at,4,tipHeight-10,Gold);
                Lines(x+35,at+6,textWidth-24,tipHeight-22,tips,24,Paper);
            }
            if(effect!=null) {
                Box(x+34,y+h-footer-60,width-68,50,Ink);
                Text(x+34,y+h-footer-60,width-68,50,effect,FitLabel(effect,width-80,26,true),blocked==null?Jade:Coral,true,true);
            }
            Text(0,y+h+31,Width,50,"点击卡牌外关闭",25,Paper,true);
        }

        internal void CloseInspection()
        {
            innateView.Clear();
            retainedView.Clear();
            choiceHand=-1;
            choiceMask=0;
            retrieveFromHand=pressedDiscard=-1;
            inspection=Inspection.None;
            pileView.Clear();
            pileOffset=0;
            scrolling=false;
        }

        internal void OpenPile(Inspection pile)
        {
            if(pile!=Inspection.Draw && pile!=Inspection.Discard) return;
            if(!Active && inspection!=Inspection.Draw && inspection!=Inspection.Discard) return;
            ReplaceDialog();
            inspection=pile;
            // Never expose the next draw, shuffle gameplay data, or consume the run's RNG.
            if(pile==Inspection.Draw) {
                pileView.AddRange(game.Deck);
                pileView.Sort();
                MarkSortedDrawPile();
            } else {
                pileView.AddRange(game.Discard);
                pileView.Reverse();
                for(int i=0;i<pileView.Count;i++) {
                    if(game.IsInnate(game.Discard,pileView.Count-1-i)) innateView.Add(i);
                    if(game.IsRetained(game.Discard,pileView.Count-1-i)) retainedView.Add(i);
                }
            }
        }

        internal void OpenRunDeck()
        {
            if(Replaying || campaign==null || (!campaign.OnMap && campaign.CardRewards.Count==0 && game?.State!=Phase.Overrun)) return;
            ReplaceDialog();
            inspection=Inspection.RunDeck;
            foreach(int index in campaign.DeckDisplayOrder()) {
                if(campaign.IsInnate(index)) innateView.Add(pileView.Count);
                if(campaign.IsRetained(index)) retainedView.Add(pileView.Count);
                pileView.Add(campaign.Deck[index]);
            }
        }

        int PileCount(Inspection pile) => pile==Inspection.Draw?game.Deck.Count:game.Discard.Count;

        // The sorted view groups equal cards. Mark only as many copies as the source actually owns.
        void MarkSortedDrawPile()
        {
            var source=game.Deck;
            for(int i=0;i<source.Count;i++) {
                bool innate=game.IsInnate(source,i);
                bool retained=game.IsRetained(source,i);
                if(!innate && !retained) continue;
                int at=pileView.IndexOf(source[i]);
                while(innateView.Contains(at) || retainedView.Contains(at)) at++;
                if(innate) innateView.Add(at);
                if(retained) retainedView.Add(at);
            }
        }

        void DrawPileIcon(Inspection pile,Rect rect)
        {
            Tile(rect,marks,pile==Inspection.Draw?10:11);
        }

        Rect PileRect(Inspection pile) => new Rect(pile==Inspection.Draw?261:369,height-79,103,73);
        static Rect PileIconRect(Rect r) => new Rect(r.x+5,r.y+9,55,55);

        void PileButton(Inspection pile)
        {
            Rect r=PileRect(pile);
            bool hover=Active && r.Contains(Event.current.mousePosition);
            var destination=pile==Inspection.Draw ? CardDestination.Draw : CardDestination.Discard;
            float pulse=LandingPulse(destination);
            Fill(r,Color.Lerp(hover?Gold:Rule,Gold,pulse));
            Box(r.x+2,r.y+2,r.width-4,r.height-4,Color.Lerp(hover?Panel:Ink,Hex(0x795128),pulse));
            Rect icon=PileIconRect(r);
            icon.size+=Vector2.one*(10*pulse);
            icon.position-=Vector2.one*(5*pulse);
            DrawPileIcon(pile,icon);
            int count=PileCount(pile);
            // Enemy contact may already have dealt a new hand. Only defer the player's +1.
            count=Mathf.Max(0,count-PendingPileCount(destination));
            Text(r.x+59,r.y,41,r.height,count.ToString(),30,Paper,true,true);
            if(Active && Click(r)) OpenPile(pile);
        }

        Texture2D cavalryTreasures => PixelSheet("CavalrySchools");

        void DrawTreasure(Treasure item,Rect rect)
        {
            if(item>=Treasure.LegacyOfXiang && item<=Treasure.LastBanner) {
                GUI.DrawTextureWithTexCoords(rect,PixelSheet("Aftermath"),CellUV(item-Treasure.LegacyOfXiang,2,2,.003f));
            } else if(item==Treasure.ZhaoToken) {
                var center=rect.center;
                Diamond(center.x,center.y,rect.width*.46f,Gold);
                Diamond(center.x,center.y,rect.width*.40f,Red);
                Title(rect,"赵",Mathf.RoundToInt(rect.width*.54f),Linen,true);
            } else if(IsCavalryTreasure(item)) {
                // The final two rows of the original sheet contain the eight treasure icons.
                GUI.DrawTextureWithTexCoords(rect,cavalryTreasures,CellUV(36+(item-Treasure.RedHare),6,8,.01f));
            } else if(IsPowerTreasure(item)) {
                GUI.DrawTextureWithTexCoords(rect,archerPower,CellUV(21+(item-Treasure.DragonString),6,5,.015f));
            } else if(IsArcherTreasure(item))
                GUI.DrawTextureWithTexCoords(rect,archerArts,CellUV(15+(item-Treasure.EagleEye),5,4,.016f));
            else if(item==Treasure.GeshuSaber) TongguanIcon(rect,2);
            else if(TumuLoot.IsReward(item)) TumuIcon(rect,3+(item-Treasure.ImperialToken));
            else if(item==Treasure.ChampionSeal) MobeiIcon(rect,12);
            else if(item==Treasure.RavenWhistle) YianIcon(rect,12);
            else if(item==Treasure.FeatherFan) StoryArt(rect,1);
            else if(item>=Treasure.VanguardDrum)
                GUI.DrawTextureWithTexCoords(rect,openingTreasures,CellUV(item-Treasure.VanguardDrum,2,2,.004f));
            else Tile(rect,items,9+(int)item);
        }

        internal void OpenFort()
        {
            if(Active && game.Boss.Alive && game.Boss.ScorchedEarth) inspection=Inspection.Fort;
        }

        void FortIcon(Rect rect)
        {
            Fill(rect,Ink);
            Tile(rect,marks,14);
        }

        void FortDetail(float y)
        {
            var boss=game.Boss;
            FortIcon(new Rect(94,y+36,112,112));
            Text(227,y+26,385,66,"坚壁清野",40,Gold,true,true);
            Text(227,y+91,385,50,$"廉颇  ·  士气 {boss.Morale}  ·  防御 {boss.Guard}",26,Paper,true);
            Box(94,y+179,532,2,Rule);
            DrawPlan(game.PlanFor(boss),360,y+223,522,38);
            Text(76,y+257,568,42,"击中廉颇本人或护盾后解除坚守。",26,Paper,true);
            Text(76,y+303,568,42,game.Sc84Balance ? $"最迟第 {Battle.SortieRound} 轮解除。" :
                "未命中时，坚守持续至战斗结束。",26,Paper,true);
            if(boss.Fortifying && !boss.Doubt) {
                Text(168,y+352,188,44,"解除后",26,Paper,true);
                DrawPlan(new EnemyPlan{Now=new IntentMark(IntentIcon.Attack,boss.AttackDamage)},409,y+374,158,35);
            }
            Box(94,y+418,532,2,Rule);
            y+=49;
            Text(76,y+389,568,49,game.Sc84Balance ?
                $"第 {Battle.FortMoraleRound} 轮起，廉颇每轮士气 +{game.FortMorale}" : $"每轮开始，廉颇士气 +{game.FortMorale}",28,Gold,true,true);
            Text(76,y+444,568,42,"廉颇使你损失生命时，",26,Paper,true);
            Text(76,y+486,568,42,game.QingyeOnTop?"在抽牌堆顶放入一张「清野」。":"将一张「清野」随机插入抽牌堆。",26,Paper,true);
            Box(94,y+554,532,191,Panel);
            Text(94,y+562,532,49,$"清野  ·  {Tactic.TemporaryLabel}  ·  消耗 {game.BaseCost(Card.Qingye)} 粮草",27,Coral,true,true);
            Text(94,y+611,532,41,"每张在手的清野占用 1 点粮草。",25,Paper,true);
            Text(94,y+652,532,41,"打出或弃掉时解除占用。",25,Paper,true);
            Text(94,y+693,532,41,Tactic.TemporaryRule,25,Gold,true);
        }

        int choiceHand=-1, choiceMask;
        bool RevealedChoice => choiceHand>=0 && (game.Hand[choiceHand]==Card.ScoutPath || game.Hand[choiceHand]==Card.QuickStep);
        void OpenArcherChoice(int index)
        {
            CloseInspection();
            inspection=Inspection.ArcherChoice;
            choiceHand=index;
            if(game.Hand[index]!=Card.FreeStep) pileView.AddRange(game.ChoiceCards(index));
        }

        internal void ToggleArcherChoice(int index)
        {
            if(choiceHand<0 || index<0) return;
            Card card=game.Hand[choiceHand];
            if(index>=(card==Card.FreeStep ? 2 : pileView.Count)) return;
            int bit=1<<index, required=game.RequiredPicks(card,pileView.Count);
            if((choiceMask&bit)!=0) choiceMask^=bit;
            else if(required==1) choiceMask=bit;
            else if(required<0 || SelectionCount(choiceMask)<required) choiceMask|=bit;
        }

        internal void ConfirmArcherChoice()
        {
            if(choiceHand<0) return;
            int hand=choiceHand;
            Card card=game.Hand[hand];
            int required=game.RequiredPicks(card,pileView.Count);
            if(required>=0 && SelectionCount(choiceMask)!=required) return;
            int pick=card==Card.FreeStep ? choiceMask-1 : choiceMask;
            CloseInspection();
            PlayCard(hand,null,pick);
        }

        void ArcherChoicePanel()
        {
            Card card=game.Hand[choiceHand];
            bool direction=card==Card.FreeStep, scout=card==Card.ScoutPath, step=card==Card.QuickStep;
            int selected=SelectionCount(choiceMask), required=game.RequiredPicks(card,pileView.Count);
            int count=direction?2:pileView.Count, columns=Mathf.Clamp(count,1,5);
            float h=count>5?906:650, y=(height-h)/2;
            DialogFrame(new Rect(14,y,692,h));
            Title(new Rect(30,y+20,660,74),Cards[(int)card].Name,42,Gold,true);
            string help=direction?$"当前距离 {game.Distance}  ·  选择方向后抽 2 张牌":
                scout?$"选择 {required} 张加入手牌，其余弃掉":
                step?$"距离增至 {game.DistanceAfterGain(2)}  ·  抽牌后选择 1 张弃掉":
                card==Card.FocusSword?"选择 1 张弃掉，获得 2 层剑意":
                card==Card.LightPack?"选择 1 张弃掉，再抽 2 张牌":"选择任意张弃掉，抽取等量的牌";
            Text(30,y+94,660,52,help,28,Paper,true,true);
            float w=direction?252:columns<=3?180:columns==4?146:118;
            float ch=columns<=3?285:columns==4?248:214;
            for(int i=0;i<count;i++) {
                int row=i/columns, across=Mathf.Min(columns,count-row*columns);
                float x=(Width-w)/2+(i%columns-(across-1)*.5f)*(w+18);
                float top=y+164+row*269+(285-ch)/2;
                Rect r=new Rect(x,top,w,ch);
                bool picked=(choiceMask&(1<<i))!=0;
                Box(x-5,top-5,w+10,ch+10,picked?Gold:Rule);
                if(direction) {
                    Fill(r,Ink);
                    GUI.DrawTextureWithTexCoords(new Rect(x+23,top+6,206,206),archerFlow,CellUV(14+i,4,4,.012f));
                    Text(x,top+216,w,60,i==0?$"后撤  +{game.DistanceAfterGain(2)-game.Distance}":"前进  −2",31,i==0?Jade:Coral,true,true);
                } else PaintCardFace(pileView[i],r,w,false,false);
                bool fresh=step && i>=game.Hand.Count-1;
                if(picked || fresh) {
                    Box(x-5,r.yMax+4,w+10,36,picked?Gold:Jade);
                    Text(x,r.yMax+3,w,36,picked?(scout?"取牌":direction?"已选":"弃掉"):"新抽",23,Ink,true,true);
                }
                if(Click(r)) ToggleArcherChoice(i);
            }
            bool ready=required<0 || selected==required;
            string status=direction ? choiceMask==0?"距离最低为 0":choiceMask==1?$"后撤至距离 {game.DistanceAfterGain(2)}":game.Distance>0 && game.Distance<=2 && !game.BootsUsed && game.Treasures.Contains(Treasure.FeatherBoots)
                    ? $"前进后触发轻羽靴，距离 {game.DistanceAfterGain(2)-game.Distance}" : $"前进至距离 {Mathf.Max(0,game.Distance-2)}":
                required<0 ? $"弃 {selected} 抽 {selected}  ·  距离 +{game.DistanceAfterGain(selected/2)-game.Distance}" :
                $"已选 {selected} / {required} 张";
            Text(30,y+h-159,660,45,status,25,ready?Jade:Grey,true,true);
            bool locked=RevealedChoice;
            if(!locked && DialogButton(66,y+h-108,237,78,Symbol.Back,"取消")) { CloseInspection(); return; }
            if(DialogButton(locked?160:325,y+h-108,locked?400:329,78,Symbol.Check,"确认",true,ready))
                ConfirmArcherChoice();
        }

        void InspectionPanel()
        {
            if(inspection==Inspection.ArcherChoice) { ArcherChoicePanel(); return; }
            bool treasure=inspection==Inspection.Treasure;
            bool fort=inspection==Inspection.Fort;
            bool runDeck=inspection==Inspection.RunDeck;
            bool mapDeck=runDeck && campaign.OnMap;
            int columns=pileView.Count>9?4:3;
            int rows=(pileView.Count+columns-1)/columns;
            float listTop=mapDeck?96:176;
            float chrome=listTop+132;
            float rowHeight=columns==4?260:282;
            if(mapDeck && rows==4) rowHeight=Mathf.Clamp(Mathf.Floor((height-80-chrome)/rows),240,rowHeight);
            float h=fort?938:treasure?660:Mathf.Min(height-80,Mathf.Max(640,chrome+rows*rowHeight));
            Rect window=new Rect(treasure||fort?55:15,(height-h)/2,treasure||fort?610:690,h);
            DialogFrame(window);
            if(fort) FortDetail(window.y);
            else if(treasure) TreasureEffect(window.y);
            else {
                if(ChoosingDiscard) Title(new Rect(30,window.y+24,660,76),"挑灯看剑  ·  选择一张弃牌",36,Gold,true);
                else if(runDeck) Title(new Rect(30,window.y+(mapDeck?12:24),660,76),$"牌库  ·  {pileView.Count} 张",37,Gold,true);
                else {
                    PileTab(Inspection.Draw,window.y+25);
                    PileTab(Inspection.Discard,window.y+25);
                }
                if(runDeck && pileView.Count==0) {
                    Icon(Symbol.Deck,360,window.y+236,130);
                    Text(25,window.y+337,670,60,"牌库已空",32,Paper,true,true);
                } else if(pileView.Count==0) {
                    GUI.color=new Color(1,1,1,.45f);
                    DrawPileIcon(inspection,new Rect(286,window.y+169,148,148));
                    GUI.color=Color.white;
                    Text(25,window.y+337,670,60,inspection==Inspection.Draw?"抽牌堆已空":"弃牌堆已空",32,Paper,true,true);
                    Text(25,window.y+404,670,51,inspection==Inspection.Draw?
                        "下次抽牌时，有弃牌就会洗回抽牌堆。":"打出或弃掉的普通牌会放在这里。",24,Grey,true);
                } else {
                    if(!mapDeck) {
                        string hint=ChoosingDiscard?"点击加入手牌，取消不消耗粮草":
                            runDeck?(campaign.CardRewards.Count>0?"按牌种排列，尚未加入本次奖励":"按牌种排列"):
                            inspection==Inspection.Draw?"按牌种排列，隐藏抽牌顺序":"最近弃掉的牌排在最前面";
                        Text(20,window.y+113,680,58,hint,24,Grey,true);
                    }
                    float listHeight=rows*rowHeight;
                    float visible=Mathf.Min(h-chrome,listHeight);
                    Rect viewport=new Rect(20,window.y+listTop+(h-chrome-visible)/2,680,visible);
                    PileCards(viewport,columns,rowHeight,listHeight);
                }
            }
            string back=ChoosingDiscard?"取消":treasure?"返回宝物栏":!runDeck?"返回战场":
                mapDeck?"返回行军图":game?.State==Phase.Overrun?"返回战报":"返回选牌";
            if(DialogButton(151,window.yMax-111,418,83,Symbol.Back,back,true)) CloseInspection();
            var e=Event.current;
            if(ChoosingDiscard && e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape) {
                CloseInspection();
                e.Use();
            }
            if(!window.Contains(e.mousePosition) && Click(new Rect(0,0,Width,height))) CloseInspection();
        }

        void PileTab(Inspection pile,float y)
        {
            Rect r=new Rect(pile==Inspection.Draw?40:367,y,313,84);
            bool chosen=pile==inspection;
            Fill(r,chosen?Gold:Rule);
            Box(r.x+3,y+3,r.width-6,r.height-6,chosen?(pile==Inspection.Draw?Hex(0x104b40):Hex(0x692f25)):Panel);
            DrawPileIcon(pile,new Rect(r.x+20,y+10,64,64));
            Text(r.x+91,y,202,84,(pile==Inspection.Draw?"抽牌堆  ":"弃牌堆  ")+PileCount(pile),31,
                chosen?Gold:Paper,true,true);
            if(!chosen && Click(r)) OpenPile(pile);
        }

        void PileCards(Rect viewport,int columns,float stride,float total)
        {
            Event e=Event.current;
            Vector2 point=e.mousePosition;
            bool down=e.type==EventType.MouseDown && e.button==0 && viewport.Contains(point);
            float limit=total-viewport.height;
            if(limit>0) {
                if(down) {
                    scrolling=true;
                    pressY=e.mousePosition.y;
                    scrollOrigin=pileOffset;
                    e.Use();
                } else if(scrolling && e.type==EventType.MouseDrag) {
                    pileOffset=Mathf.Clamp(scrollOrigin+pressY-e.mousePosition.y,0,limit);
                    e.Use();
                } else if(e.rawType==EventType.MouseUp) scrolling=false;
                else if(e.type==EventType.ScrollWheel && viewport.Contains(e.mousePosition)) {
                    pileOffset=Mathf.Clamp(pileOffset+e.delta.y*38,0,limit);
                    e.Use();
                }
                float thumb=viewport.height*viewport.height/total;
                Box(viewport.xMax-6,viewport.y,4,viewport.height,Rule);
                Box(viewport.xMax-6,viewport.y+(viewport.height-thumb)*pileOffset/limit,4,thumb,Gold);
            }
            bool paint=e.type==EventType.Repaint;
            if(!paint && !down) return;
            float w=columns==4?148:182;
            if(paint) GUI.BeginGroup(viewport);
            for(int i=0;i<pileView.Count;i++) {
                int row=i/columns;
                float y=row*stride-pileOffset;
                if(y+stride<0 || y>=viewport.height) continue;
                int across=Mathf.Min(columns,pileView.Count-row*columns);
                float x=(viewport.width-w)/2+(i%columns-(across-1)*.5f)*(w+18);
                var rect=new Rect(x,y+6,w,stride-16);
                if(down && rect.Contains(point-viewport.position)) {
                    BeginCardHold(pileView[i],point,innateView.Contains(i),retainedView.Contains(i));
                    if(ChoosingDiscard) pressedDiscard=i;
                }
                if(paint) PaintCardFace(pileView[i],rect,w,false,false,innate:innateView.Contains(i),retained:retainedView.Contains(i));
            }
            if(paint) GUI.EndGroup();
        }

        void TreasureEffect(float y)
        {
            Treasure item=game.Treasures[selectedTreasure];
            Text(55,y+19,610,68,IsCavalryTreasure(item)?"骑兵专属  ·  本局生效":IsArcherTreasure(item)?"弓手专属  ·  本局生效":TumuLoot.Rank(item)==CardRank.Di?"地级宝物  ·  本局生效":campaign?.Owns(item)==true?"宝物  ·  本局生效":"宝物  ·  本战生效",26,Jade,true,true);
            if(item>=Treasure.LegacyOfXiang) {
                DrawTreasure(item,new Rect(254,y+78,212,212));
                Title(new Rect(65,y+290,590,62),TreasureTitles[(int)item],38,Gold,true);
                Box(136,y+360,448,2,Rule);
                Paragraph(83,y+367,554,110,Battle.TreasureEffect(item,DisplayVersion),24,Paper);
                string note=item==Treasure.LegacyOfXiang ? Battle.XiangInscription :
                    item==Treasure.DragonSpear ? $"七进七出  ·  {game.SpearProgress} / 7" :
                    (item==Treasure.PoetFlask ? game.FlaskUsed : game.BannerUsed) ? "本战已触发" : "本战尚未触发";
                Text(65,y+480,590,48,note,23,item==Treasure.LegacyOfXiang?Hex(0xc89d62):Jade,true);
                return;
            }
            DrawTreasure(item,new Rect(233,y+85,254,254));
            string title=IsCavalryTreasure(item) ? TreasureTitles[(int)item] : TreasureDescription;
            Text(65,y+348,590,68,title,title.Length>13?28:36,Gold,true,true);
            Box(136,y+425,448,2,Rule);
            string effect;
            switch(item) {
                case Treasure.ImperialToken: case Treasure.Parasol: case Treasure.Artillery:
                    effect=TumuEffect(item,game.ParasolLevel).Replace("\n","");
                    break;
                case Treasure.EagleEye: effect="开场额外增加 2 点距离，可与弓手的 3 点初始距离和马鞍叠加。"; break;
                case Treasure.ZhaoToken: effect=Battle.TreasureEffect(item,DisplayVersion)+(game.ZhaoTokenUsed?"。本战已触发。":"。本战尚未触发。"); break;
                case Treasure.GooseArrow: effect=$"距离至少为 6 时，每箭基础伤害 +{2*game.Scale}。连珠箭每箭分别判断。"; break;
                case Treasure.IronBow: effect=$"距离恰好为 5 时，每箭基础伤害 +{3*game.Scale}。连珠箭每箭分别判断。"; break;
                case Treasure.FeatherBoots: effect="每回合首次从正距离降至 0 时，立即增加 2 点距离。"+(game.BootsUsed?"本回合已触发。":""); break;
                case Treasure.Quiver: effect="每回合首次增加距离时抽 1 张。开场增距也会触发，可与追风同时生效。"; break;
                case Treasure.Seal: effect=$"每次通过卡牌获得防御时，额外获得 {game.Scale} 点防御。"; break;
                case Treasure.Bow: effect="士气 +1，先抵消负士气。士气也影响骑兵伤害。"; break;
                case Treasure.Saddle:
                    effect=game.DistanceSaddle ? "骑兵进攻前增加距离，受「其疾如风」加成。" : "防御自动生效，数值受"+FormationLabel+"影响。";
                    break;
                case Treasure.SupplyCart: effect="每场战斗首回合从 5 点粮草开始，额外回合不再获得。"; break;
                case Treasure.SixTeachings: effect="每场战斗首回合额外抽 2 张牌，额外回合不再多抽。"; break;
                case Treasure.CommandFlag: effect="每回合打出的第 5 张牌不消耗粮草。锦囊和弃牌不计数。"; break;
                case Treasure.VanguardDrum: effect=$"首回合我方每次命中伤害 +{game.Scale}。可与强弓叠加，额外回合不生效。"; break;
                case Treasure.FormationChart: effect=$"首回合每次出牌获得防御时，额外获得 {game.Scale} 点防御。可与将印叠加。"; break;
                case Treasure.Caltrops: effect=$"首回合结束、敌军行动前固定获得 {5*game.Scale} 点防御。不受阵势影响，不跨回合。"; break;
                case Treasure.GeshuSaber:
                    effect=$"任意兵种首次击破敌方前排时，粮草 +1、防御 +{2*game.Scale}。"+(game.SaberUsed?"本战已发动。":"本战尚未发动。");
                    break;
                case Treasure.ChampionSeal:
                    effect="每战首次打出冲锋或骑兵队，冲锋！时保留距离，立即抽一张牌。"+(game.ChampionUsed?"本战已发动。":"本战尚未发动。");
                    break;
                case Treasure.RavenWhistle:
                    effect=$"每战首次受伤后生命在 1 至 {game.HealthLimit/2} 点时，黑骑直击敌将 {10*game.Scale} 点，敌军全体破绽 1 轮。"+(game.WhistleUsed?"本战已触发。":"");
                    break;
                case Treasure.HeartMirror:
                    effect=(game.MirrorReady ? "本战可用。" : "本战已触发。")+"防御先抵消伤害，余下伤害由护心镜挡住。连击只挡一击。";
                    break;
                case Treasure.Dilu: effect=$"每回合初若没有己方骑兵队，获得 {2*game.Scale} 点防御。剧情友军不计。"; break;
                case Treasure.Reins: effect="每战首次冲锋后，若该牌未消失且手牌未满，将其取回。本回合少花1粮草。"; break;
                case Treasure.ShortBow: effect=$"每回合首次主动消耗距离时，对随机可攻击敌人造成{4*game.Scale}点固定伤害，防御可抵扣。"; break;
                default: effect=IsCavalryTreasure(item) || IsPowerTreasure(item) ? Battle.TreasureEffect(item,game.RulesVersion) : ""; break;
            }
            Paragraph(83,y+434,554,98,effect,26,Paper);
        }
    }
}
