using System.Collections.Generic;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        internal enum Inspection { None, Draw, Discard, Item, Fort, RunDeck, ArcherChoice, Enemy, Benefits }
        Inspection inspection;
        internal Enemy InspectedEnemy { get; private set; }
        Offer inspectedItem;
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
        bool detailInnate, detailRetained, detailTempInnate;
        readonly HashSet<int> retainedView=new HashSet<int>();
        readonly HashSet<int> innateView=new HashSet<int>();
        readonly HashSet<int> tempInnateView=new HashSet<int>();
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
            detailTempInnate=detailInnate && heldTempInnate;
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
            string rules=IsAbility(card) ? Tactic.AbilityRule : "";
            if((card==Card.DrawBow && move.Detail.Contains("弓力")) || card==Card.VolleyPower || card==Card.StringWind || (card>=Card.DrawString && card<=Card.SunShot))
                rules+="\n【弓力】可跨回合保留。消耗弓力能增强射击，满弦时首击无视防御。";
            if(move.Detail.Contains("剑意"))
                rules+="\n【剑意】可跨回合保留，强化下次攻击的第一剑。";
            if(card==Card.ArmorPiercer || card==Card.Rainbow || card==Card.HeartShot || card==Card.SunShot)
                rules+="\n【穿甲】伤害直接扣除生命，目标的防御值不变。";
            if(card==Card.PierceHeart || card==Card.InsightStrike)
                rules+="\n【破绽】承伤 +50%，轮数累加。";
            if(card==Card.FeignRetreat)
                rules+="\n【力竭】目标造成的伤害减少 50%。";
            if(IsCharge(card) && !move.Detail.Contains("清空距离"))
                rules+="\n【冲锋】按距离攻击，通常会清空距离。";
            if(move.Detail.Contains("孤骑"))
                rules+="\n【孤骑】场上没有己方骑兵队。剧情友军不计。";
            if(move.Detail.Contains("固定伤害"))
                rules+="\n【固定伤害】不受士气、力竭、破绽和翻倍影响，仍会扣防。";
            return rules.TrimStart('\n');
        }

        string HandEffect(Card card)
        {
            if(game.RepeatReady(card)) return "连弩机括 · 原目标存活时追加 10 固定伤害";
            if(card==Card.ChargeRecruit && game.NoRecruit) return "孤军深入 · 不召唤骑兵";
            if(IsCharge(card) && game.ChampionReady) return "冠军侯印";
            if(IsCharge(card) && game.StirrupReady) return $"白马银镫 · 保留 {game.Distance/2} 点距离";
            if(card==Card.Cavalry && (game.RiderArmor>0 || game.ParasolLevel==3))
                return $"新兵基础生命 {game.NewRiderLife}";
            if(card==Card.ChargeRecruit) {
                string summon=game.Riders.Count>=game.RiderCapacity && game.Riders.Count>0 ?
                    $"替换最早的{(game.Riders[0].Elite?"虎豹骑":"骑兵")}（{game.Riders[0].Life} 血）" : "召唤一队";
                return summon;
            }
            if(card==Card.Comeback) return game.SpentDistanceThisTurn ? $"本回合已用{ChargeCardLabel}减少距离，下回合生效" : null;
            if(card==Card.SevenCharges || card==Card.Overrun)
                return $"本回合已打出 {game.ChargeCount} 张{ChargeCardLabel}";
            if(card==Card.DismissRiders || card==Card.Restock || card==Card.SwordCall || card==Card.FillQuiver || card==Card.RelaxString) {
                var label=UtilityLabel(card,DisplayedCard(card),null);
                if(card==Card.DismissRiders) return label.Keyword+" · "+label.LastLine;
                return card==Card.Restock || card==Card.RelaxString ? label.Main+" · "+label.Keyword : label.Main+label.Keyword;
            }
            if(card>=Card.LoneStrike && card<=Card.Decapitate && !IsAttack(card))
                return game.Lone ? "当前处于孤骑状态" : $"当前有 {game.CavalryCount} 队骑兵";
            if(card==Card.AwaitOpening) return $"当前弓力 {game.BowPower}";
            if(card==Card.VolleyPower || card==Card.StringWind || (card>=Card.DrawString && card<=Card.SunShot && !IsAttack(card))) return $"弓力 {game.BowPower} / {game.BowLimit}"+(game.AtFullTension?" · 满弦":"");
            if(card==Card.SwordStorm) return $"弃牌堆攻击牌 {game.DiscardAttacks} 张 · 随机出剑";
            if(card==Card.Barrage) return $"随机射{game.Distance}箭 · "+ArrowDistanceText();
            if(card==Card.RideShoot) return DistanceLoss(game.DistanceCost(card));
            if(card==Card.RangeGuard) return DistanceLoss(System.Math.Min(2,game.Distance));
            if(UsesPower(card) && game.PiercesGuard(card) && card!=Card.ArmorPiercer && card!=Card.HeartShot && card!=Card.SunShot)
                return "首击穿甲";
            if(card==Card.ReformShields) return game.BonusActive(card) ? "取回【防御】 · 再抽1张牌" : "抽1张牌";
            if(game.LifeCost(card)>0) return game.Health<=game.LifeCost(card) ? "将触发不屈 · 复活至 1 生命" :
                $"自身生命 {game.Health} → {game.Health-game.LifeCost(card)}";
            if((card==Card.ShieldSummon || card==Card.ShieldReinforcements || card==Card.HoldGround) && game.BulwarkActive) return $"万夫莫开 · 每队回合初防御 +{3*game.Scale}";
            if(card==Card.PatientDefense) return $"完全格挡后士气 +{game.MoralePerBlock+1}";
            if(card==Card.SideBySide) return $"盾兵 {game.ShieldCount} 队";
            if(card==Card.Replenish) return game.CanReplenishBySummoning ? "召唤一队满血盾兵" : $"盾兵合计恢复 {game.ReplenishLife} 点生命";
            if(card==Card.Plunder) return "粮草 +2";
            if(card==Card.Regroup) return game.BonusActive(card) ? "取回【后撤】 · 再抽2张牌" : "抽2张牌";
            if(card==Card.ReinIn) return ReinInLabel().Keyword;
            if(card==Card.TravelLight) return "距离 −2 · 粮草 +2";
            if(card==Card.SpurOn) return "距离 −1 · 抽2张牌";
            if(card==Card.MountedGuard) return $"骑兵 {game.CavalryCount} 队";
            if(card==Card.Forage) return $"骑兵 {game.CavalryCount} 队 · 粮草 +{game.CavalryCount}";
            if(card==Card.Recruit) return game.BonusActive(card) ? "抽2张牌 · 召唤一队骑兵" : "抽2张牌";
            if(card==Card.Roam && game.Roaming) return $"本回合游弋还可抽{game.RoamDrawsLeft}张牌";
            if(card==Card.Stockpile) return $"按当前距离，下回合粮草 +{game.ReserveGrain}";
            if(card==Card.ChaseWind && game.ChasingWind) return $"本回合追风还可抽{game.WindDrawsLeft}张牌";
            return null;
        }

        // The live heading already includes all hits. Keep conditions and secondary effects below it.
        string HandRules(Card card,Tactic move)
        {
            int u=game.Scale;
            string Distance(int n) => GainText("距离",n,null);
            if(IsCharge(card)) return move.Detail.Replace(SpendAllDistance,ChargeDistanceText());
            string rules=card switch {
                Card.Strike or Card.ShieldStrike or Card.Guard or Card.SwordGuard or Card.BowGuard or
                    Card.ShieldGuard or Card.SwordStrike or Card.Swallow or Card.Rainbow => "",
                Card.Overlord => "项羽出击，遵守中军保护。",
                Card.Counter => $"若本回合增加过距离，则伤害 +{game.CounterBonus}。",
                Card.LoneStrike => $"若我方没有骑兵，则伤害 +{3*u}。",
                Card.SwallowSpear => $"本回合打出过{ChargeCardLabel}，则{(game.ChargedThisTurn?Distance(1):"距离 +1")}，抽1张牌。",
                Card.Sling => "距离 −1。",
                Card.PiercingLance => $"攻击前移除目标至多 {5*u} 点防御。",
                Card.Trample => "击杀目标时，距离 +2。",
                Card.InsightStrike => "指定单个敌人，连击结束后使其破绽两轮。",
                Card.SwordWave => game.RevisedCards ? SwordWaveRule : "本回合已打出过连击牌时，此牌免费。",
                Card.BambooBreak => "基础连击3次。本回合此前每打出1张连击牌，多攻击1次。",
                Card.ChaseMoon => "本回合已打出过连击牌时，抽1张牌。",
                Card.LotusSong => "击杀后，剩余剑数转向下一名可攻击的敌人。",
                Card.ForestStrike or Card.FreeForestStrike => "将 1 张 0 费「其徐如林」加入弃牌堆。副本仅在本场战斗中有效，也能生成新副本。",
                Card.PierceHeart => $"若目标有破绽，则伤害 +{2*u}。",
                Card.ShadowStrike => "可越过前排攻击任意敌人。",
                Card.TenSteps => "可攻击任意敌人。击杀后此牌回手，本回合免费。",
                Card.ThroatCut => "剑意伤害翻倍，随后清空剑意。",
                Card.SplitSky => "剑意伤害变为 3 倍，随后清空剑意。",
                Card.SwallowTurn => "本回合已打出过防御牌时，自身获得 1 层闪避。",
                Card.BackEdge => "随机将弃牌堆 1 张攻击牌放至抽牌堆顶。",
                Card.FlyingSword => "将此牌放回抽牌堆底。",
                Card.FatalCut => "击杀目标时返还 2 粮草。",
                Card.SwordStorm => "弃牌堆每有 1 张攻击牌，对随机敌人出剑 1 次。",
                Card.ArrowRain => $"若距离为 3 至 5，则伤害 +{3*u}。可命中受保护的主将，保留距离。",
                Card.Snipe => $"可攻击任意敌人。若距离为 3 至 5，则伤害 +{3*u}。攻击后{Distance(1)}。",
                Card.BowStrike => $"若距离大于 2，则伤害 +{3*u-game.CloseBowDamage}。攻击后"+(game.KeepAttackDistance?"保留距离。":"距离 −1，最低为0。"),
                Card.LongShot => $"至少需要3点距离。每点距离造成{2*u}点伤害。攻击后"+(game.KeepAttackDistance?"保留距离。":"距离 −3。"),
                Card.HighVolley or Card.HalberdShot => move.Effect.Replace(SpendAllDistance,ArrowDistanceText()),
                Card.ArmorPiercer => $"若距离至少为 6，则伤害 +{4*u} 并穿甲。",
                Card.CloseShot => $"若距离小于 3，则伤害 +{3*u}。",
                Card.TurningShot => $"若本回合减少过距离，则伤害 +{3*u}。",
                Card.LastShot => "仅距离为 0 时可用。攻击后"+(game.Distance==0?Distance(3):"距离 +3")+"。",
                Card.PartingShot => "攻击后"+Distance(1)+"。",
                Card.TrialShot => "抽1张牌。",
                Card.RetreatingShot => "距离小于 3 时，命中后"+(game.Distance<3?Distance(2):"距离 +2")+"。",
                Card.DoubleShot => "向同一名敌人连射2箭，目标阵亡后停射。" + (game.KeepAttackDistance ? "保留距离。" : "每箭距离 −1，最低为0。"),
                Card.Barrage => $"每点距离随机射1箭，每箭基础伤害{3*u}点。可命中受保护的主将。" + (game.KeepAttackDistance ? "保留距离。" : "每箭距离 −1。"),
                Card.FeintShot => "本箭不获得弓力或满弦加成，保留全部弓力。",
                Card.CloudPiercer => $"弓力伤害翻倍，每点弓力额外造成{2*u}点伤害。",
                Card.TwinEagles => "另随机对 1 名敌人造成相同伤害。",
                Card.OpportunityShot => "击杀目标时返还本次扣除的弓力。",
                Card.Hunt => "每击杀 1 名敌人，距离 +2。",
                Card.CoveredStrike => $"若我方有盾兵，则伤害 +{2*u}。",
                Card.Flood => "可命中受保护的主将。",
                Card.Sheathe => "本回合已打出过连击牌时，抽1张牌。",
                Card.HiddenSword => "自身获得 2 层剑意。",
                Card.Stronghold => "敌人全体力竭一轮，造成的伤害减半。",
                Card.CartShield => "不受阵势影响。",
                Card.ReformRanks => $"若本回合已打出过{ChargeCardLabel}，额外{(game.ChargedThisTurn?Distance(1):"距离 +1")}。",
                Card.MountedGuard => $"每队骑兵额外提供 {u} 点防御。",
                Card.RestHorse => $"若本回合没打出{ChargeCardLabel}，下回合开始时距离 +2。",
                Card.LoneGuard => $"若我方没有骑兵，则防御 +{3*u}。",
                Card.Skirmish => Distance(1)+"。",
                Card.SteadyBreath => GainText("弓力",2,null)+"。",
                Card.United => "我方本场战斗阵势 +2。",
                Card.BackToWater => $"若生命不高于 {game.HealthLimit/2}，则防御 +{5*u}。",
                Card.BloodShield => $"生命 −{u}。",
                Card.ReadMoves => "本回合每完全格挡一击，下回合多抽1张牌，最多2张牌。",
                Card.ShieldSpikes => $"本回合每受一击，反弹 {u} 点固定伤害。完全格挡也触发，可叠加。",
                Card.Parry => $"本回合每次完全格挡，反击 {HandLabel.Number(game.CounterDamage(2*u),2*u)} 点伤害。可叠加。",
                Card.DesperateCounter when game.RevisedCards =>
                    $"本回合每次完全格挡时，反击 {HandLabel.Number(game.CounterDamage(game.DesperatePower),2*u)} 点伤害。生命不高于 {game.HealthLimit/4} 时，基础反击伤害从 {2*u} 提至 {5*u}。",
                Card.DesperateCounter => $"本回合每次完全格挡时反击。若生命不高于 {game.HealthLimit/4}，则反击伤害 +{3*u}。",
                _ => null
            };
            return rules==null ? move.Detail : move.WithTraits(rules);
        }

        readonly List<HandValue> handValues=new List<HandValue>();

        string HandHeading(Card card,Tactic move,out string rules)
        {
            handValues.Clear();
            var label=HandText(card,move,details:handValues);
            if(label.Stat!=null) {
                bool split=label.Live!=label.Later;
                string stat=label.Stat=="全敌" ? "伤害" : label.Stat;
                if(label.Later!=label.Basis && split)
                    handValues.Insert(0,game.ExplainHandValue(card,"后续伤害",label.Basis,label.Later,label.Live));
                if(label.Live!=label.Basis)
                    handValues.Insert(0,game.ExplainHandValue(card,split?"首击伤害":stat,label.Basis,label.Live));
                if(card==Card.Parry || (card==Card.DesperateCounter && game.RevisedCards)) {
                    int counter=game.CounterDamage(card==Card.Parry?2*game.Scale:game.DesperatePower);
                    if(counter!=2*game.Scale) handValues.Add(game.ExplainHandValue(card,"反击",2*game.Scale,counter));
                }
                rules=HandRules(card,move);
                return label.Main;
            }
            // For a simple gain the live headline replaces the static sentence. Keep
            // extra actions, requirements and traits, never repeat the gain in a footer.
            string remaining=card switch {
                Card.Retreat or Card.Conceal or Card.Whip or Card.Dust or Card.DrawString => "",
                Card.DrawBow or Card.FallBackDraw => "",
                Card.LongRaid => "距离翻倍。",
                Card.NightRide => "下回合少抽1张牌。",
                Card.CheckReins => $"本回合打出过{ChargeCardLabel}才能使用。",
                Card.FeignRetreat => "指定单个敌人，使其力竭一轮。",
                Card.Sidestep when game.Distance%2==1 => "距离为奇数时增加距离，偶数时距离 −1。随后抽1张牌。",
                Card.ChargeRecruit when game.ChargedThisTurn => game.NoRecruit ? "" : "召唤一队普通骑兵，满员时替换最早一队。",
                Card.FlankingRide => move.Effect,
                Card.MoonBow => "达到弓力上限时进入满弦。",
                Card.Nock or Card.Tumble => "抽1张牌。",
                Card.HoldBreath => NoAttackRule+"再获得 2 点弓力。",
                Card.PullString => "距离 −1。至少需要 1 点距离。",
                Card.Hare => "仅距离为 0 时可用。抽2张牌。",
                Card.QuickStep => "抽1张牌，随后选择 1 张手牌弃掉。查看新牌后必须确认。",
                Card.QuickRetreat => "若出牌前距离小于 3，额外抽1张牌。",
                Card.ShedGuard => $"清空自身防御，每失去 {2*game.Scale} 点防御获得 1 点距离。",
                Card.GrainRaid or Card.Courier or Card.Bide or Card.DoubleBack or Card.Breeze when handValues.Count>0 => "",
                _ => null
            };
            rules=remaining==null ? move.Detail : move.WithTraits(remaining);
            if(remaining==null) return null;
            if(card==Card.ChargeRecruit) return GainText("距离",1,null);
            return (card==Card.DrawBow || card==Card.FallBackDraw) && label.Keyword!=null ?
                label.Main+" · "+label.Keyword : label.Main;
        }

        void DrawValueRows(float x,float top,float width,float rowHeight)
        {
            int size=Mathf.Min(29,(int)rowHeight-6);
            foreach(var value in handValues) {
                Box(x,top+3,width,2,Hex(0xc29b68));
                top+=10;
                bool signed=value.Stat=="距离" || value.Stat=="弓力" || value.Stat=="粮草";
                string unit=value.Stat=="抽牌" ? "张" : "";
                void Row(string name,string number,Color color) {
                    int digits=FitLabel(number,width*.43f,size,true);
                    style.fontSize=digits;
                    float used=style.CalcSize(measureLabel).x+6;
                    Text(x+4,top,width-used-16,rowHeight,name,FitLabel(name,width-used-16,size),Ink);
                    Text(x+width-used-4,top,used,rowHeight,number,digits,color,true,true);
                    top+=rowHeight;
                }
                Row("基础"+value.Stat,(signed?"+":"")+value.Basis+unit,Ink);
                foreach(var step in value.Changes)
                    Row(step.source,(step.delta>0?"+":"−")+Mathf.Abs(step.delta)+unit,Hex(step.delta>0?0x006440:0xaf2419));
            }
        }

        void DrawEnlargedCard(Card card)
        {
            var move=DisplayedCard(card);
            bool inHand=detailHandIndex>=0;
            string blocked=inHand && !Discarding && !move.Unplayable ? game.Blocked(detailHandIndex) : null;
            string description=move.Detail;
            string heading=inHand ? HandHeading(card,move,out description) : null;
            float statHeight=heading==null ? 0 : 54;
            string effect=blocked ?? (inHand ? HandEffect(card) : null);
            const float width=480, x=(Width-width)/2, textWidth=width-44;
            style.font=body;
            style.fontStyle=FontStyle.Normal;
            style.fontSize=29;
            style.wordWrap=true;
            bool rich=style.richText;
            style.richText=true;
            string rules=description+(detailTempInnate?"\n【天生-临时】本场战斗起手抽到，战后移除此词条。":detailInnate?"\n【"+Tactic.InnateLabel+"】"+Tactic.InnateRule:"")+(detailRetained?"\n"+Tactic.RetainRule:"");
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
            int rows=0;
            if(inHand) foreach(var value in handValues) rows+=1+value.Changes.Count;
            float separators=rows==0 ? 0 : 10*handValues.Count+8;
            float rowHeight=rows==0 ? 0 : Mathf.Clamp((height-274-textHeight-separators)/rows,26,43);
            float breakdown=rows*rowHeight+separators;
            textHeight+=breakdown;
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
            if(heading!=null) HandLine(x+22,top+84,textWidth,statHeight,heading,34,true);
            if(rows>0) DrawValueRows(x+28,top+86+statHeight,textWidth-12,rowHeight);
            statHeight+=breakdown;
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
            mapTreasures=confirmDiscard=false;
            mapTreasure=-1;
            innateView.Clear();
            tempInnateView.Clear();
            retainedView.Clear();
            choiceHand=-1;
            choiceMask=0;
            retrieveFromHand=pressedDiscard=-1;
            inspection=Inspection.None;
            InspectedEnemy=null;
            inspectedItem=default;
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
                    if(game.IsTempInnate(game.Discard,pileView.Count-1-i)) tempInnateView.Add(i);
                    if(game.IsRetained(game.Discard,pileView.Count-1-i)) retainedView.Add(i);
                }
            }
        }

        internal void OpenRunDeck()
        {
            if(Replaying || campaign==null || (!ShowingMap && campaign.CardRewards.Count==0 && game?.State!=Phase.Overrun)) return;
            ReplaceDialog();
            inspection=Inspection.RunDeck;
            foreach(int index in campaign.DeckDisplayOrder()) {
                if(campaign.IsInnate(index)) innateView.Add(pileView.Count);
                else if(campaign.ActiveOrder(index)) { innateView.Add(pileView.Count); tempInnateView.Add(pileView.Count); }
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
                if(game.IsTempInnate(source,i)) tempInnateView.Add(at);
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
            int count=PileCount(pile);
            HandPileFeedback(pile,ref count,out float handPulse);
            Color glow=handPulse>pulse ? (pile==Inspection.Draw ? DealGlow : DiscardGlow) : Gold;
            pulse=Mathf.Max(pulse,handPulse);
            Fill(r,Color.Lerp(hover?Gold:Rule,glow,pulse));
            Box(r.x+2,r.y+2,r.width-4,r.height-4,Color.Lerp(hover?Panel:Ink,glow,pulse*.38f));
            Rect icon=PileIconRect(r);
            icon.size+=Vector2.one*(10*pulse);
            icon.position-=Vector2.one*(5*pulse);
            DrawPileIcon(pile,icon);
            // Enemy contact may already have dealt a new hand. Only defer the player's +1.
            count=Mathf.Max(0,count-PendingPileCount(destination));
            Text(r.x+59,r.y,41,r.height,count.ToString(),30,Paper,true,true);
            if(Active && Click(r)) OpenPile(pile);
        }

        Texture2D cavalryTreasures => PixelSheet("CavalrySchools");

        void DrawTreasure(Treasure item,Rect rect)
        {
            if(item>=Treasure.HanManual) {
                GUI.DrawTextureWithTexCoords(rect,PixelSheet("Relics"),CellUV(item-Treasure.HanManual,5,3,.006f));
            } else if(item>=Treasure.LegacyOfXiang && item<=Treasure.LastBanner) {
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
                "未命中时，坚守持续至本场战斗结束。",26,Paper,true);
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
            Text(94,y+562,532,49,$"清野  ·  {Tactic.TemporaryLabel}  ·  粮草 −{game.BaseCost(Card.Qingye)}",27,Coral,true,true);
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
            string help=direction?$"当前距离 {game.Distance}  ·  选择方向后抽2张牌":
                scout?$"选择 {required} 张加入手牌，其余弃掉":
                step?$"距离增至 {game.DistanceAfterGain(2)}  ·  抽牌后选择 1 张弃掉":
                card==Card.ChangeOrder?"选择 1 张手牌置于抽牌堆底，再抽1张牌":
                card==Card.FocusSword?"选择 1 张弃掉，获得 2 层剑意":
                card==Card.LightPack?"选择 1 张弃掉，再抽2张牌":"选择任意张弃掉，抽取等量的牌";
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
                    Text(x,r.yMax+3,w,36,picked?(scout?"取牌":card==Card.ChangeOrder?"置底":direction?"已选":"弃掉"):"新抽",23,Ink,true,true);
                }
                if(card==Card.ChangeOrder && !CanExchange(pileView[i])) Text(x,top,w,ch,"不可换",22,Coral,true,true);
                else if(Click(r)) ToggleArcherChoice(i);
            }
            bool ready=required<0 || selected==required;
            string status=direction ? choiceMask==0?"距离最低为 0":choiceMask==1?$"后撤至距离 {game.DistanceAfterGain(2)}":game.Distance>0 && game.Distance<=2 && !game.BootsUsed && game.Treasures.Contains(Treasure.FeatherBoots)
                    ? $"前进后触发轻羽靴，距离 {game.DistanceAfterGain(2)-game.Distance}" : $"前进至距离 {Mathf.Max(0,game.Distance-2)}":
                required<0 ? $"弃{selected}张牌，抽{selected}张牌  ·  距离 +{game.DistanceAfterGain(selected/2)-game.Distance}" :
                $"已选 {selected} / {required} 张";
            Text(30,y+h-159,660,45,status,25,ready?Jade:Grey,true,true);
            bool locked=RevealedChoice;
            if(!locked && DialogButton(66,y+h-108,237,78,Symbol.Back,"取消")) { CloseInspection(); return; }
            if(DialogButton(locked?160:325,y+h-108,locked?400:329,78,Symbol.Check,"确认",true,ready))
                ConfirmArcherChoice();
        }

        void InspectionPanel()
        {
            if(inspection==Inspection.Benefits) { DrawBenefitsDetail(); return; }
            if(inspection==Inspection.ArcherChoice) { ArcherChoicePanel(); return; }
            bool enemy=inspection==Inspection.Enemy;
            bool item=inspection==Inspection.Item;
            bool fort=inspection==Inspection.Fort;
            bool runDeck=inspection==Inspection.RunDeck;
            bool mapDeck=runDeck && ShowingMap;
            bool tabs=mapDeck && campaign.OnMap && campaign.LimitedTreasures;
            if(tabs && mapTreasures) { DrawMapTreasures(); return; }
            int columns=pileView.Count>9?4:3;
            int rows=(pileView.Count+columns-1)/columns;
            float listTop=mapDeck?96:176;
            float chrome=listTop+132;
            float rowHeight=columns==4?260:282;
            if(mapDeck && rows==4) rowHeight=Mathf.Clamp(Mathf.Floor((height-80-chrome)/rows),240,rowHeight);
            float h=enemy?EnemyDetailHeight:fort?938:item?700:Mathf.Min(height-80,Mathf.Max(640,chrome+rows*rowHeight));
            float width=enemy?650:item||fort?610:690;
            Rect window=new Rect((Width-width)/2,(height-h)/2,width,h);
            DialogFrame(window);
            if(fort) FortDetail(window.y);
            else if(item || enemy) {
                if(enemy) DrawEnemyDetail(window.y);
                else DrawItemDetail(window.y);
                var close=new Rect(window.xMax-130,window.y+16,112,76);
                DrawCloseIcon(close);
                if(Click(close)) { CloseInspection(); return; }
            } else {
                if(ChoosingDiscard) Title(new Rect(30,window.y+24,660,76),"挑灯看剑  ·  选择一张弃牌",36,Gold,true);
                else if(tabs) TreasureTabs(window.y+9);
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
            string back=ChoosingDiscard?"取消":item?(game?.State!=Phase.Command?"关闭":
                inspectedItem.Equipment.HasValue?"返回宝物栏":"返回锦囊栏"):!runDeck?"返回战场":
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

        void ScrollInspection(Rect viewport,float total,bool down)
        {
            var e=Event.current;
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
        }

        void PileCards(Rect viewport,int columns,float stride,float total)
        {
            Event e=Event.current;
            Vector2 point=e.mousePosition;
            bool down=e.type==EventType.MouseDown && e.button==0 && viewport.Contains(point);
            ScrollInspection(viewport,total,down);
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
                    BeginCardHold(pileView[i],point,innateView.Contains(i),retainedView.Contains(i),tempInnateView.Contains(i));
                    if(ChoosingDiscard) pressedDiscard=i;
                }
                if(paint) PaintCardFace(pileView[i],rect,w,false,false,innate:innateView.Contains(i),retained:retainedView.Contains(i),tempInnate:tempInnateView.Contains(i));
            }
            if(paint) GUI.EndGroup();
        }

        void OpenItemDetail(Offer item)
        {
            if(ChoosingTreasure && item.Equipment.HasValue) {
                detailTreasure=item.Equipment;
                ClearPointer();
                pressed=default;
                return;
            }
            ReplaceDialog();
            if(game?.State==Phase.Command && item.Equipment.HasValue)
                selectedTreasure=game.Treasures.IndexOf(item.Equipment.Value);
            inspectedItem=item;
            inspection=Inspection.Item;
        }

        void DrawItemDetail(float y)
        {
            bool live=game?.State==Phase.Command;
            string heading, rules, note;
            var icon=new Rect(240,y+84,240,240);
            if(inspectedItem.Equipment.HasValue) {
                var item=inspectedItem.Equipment.Value;
                DrawTreasure(item,icon);
                heading=IsCavalryTreasure(item) || item==Treasure.LoneMarch || item==Treasure.SilverStirrup?"骑兵专属宝物":IsArcherTreasure(item)?"弓手专属宝物":
                    TumuLoot.Rank(item)==CardRank.Di?"地级宝物":"宝物";
                heading+=campaign?.Permanent(item)==true?"  ·  【永久】":live && campaign?.Owns(item)!=true?"  ·  本场战斗生效":"  ·  本局游戏生效";
                rules=TreasureRules(item);
                if(item==Treasure.LastStandFlag && campaign?.LimitedTreasures==true)
                    rules="轮初生命不高于 40% 时士气 +3。\n立誓时生命上限 −20。";
                note=TreasureNote(item,live);
                if(campaign?.Permanent(item)==true) rules+="\n【永久】不可丢弃，不可上缴。";
            } else {
                var kit=inspectedItem.Consumable.Value;
                DrawKit(kit,icon);
                heading="锦囊  ·  战斗中使用";
                rules=KitEffect(kit,DisplayVersion);
                note=kit switch {
                    Kit.BrickForJade => "点选手牌后确认弃牌，取消时保留锦囊。",
                    Kit.Windfall => live && game.Bag.Count==BagCapacity ? "袋满只能收下 1 个。" : "先腾出自身占用的格子。两个锦囊可以相同。",
                    Kit.LastStand => "额外回合也算下一回合。",
                    Kit.Retain => "下回合照常抽牌，手牌最多 10 张。",
                    Kit.Prepared => "本回合出牌获得防御时生效，已有防御不变。",
                    _ => "每个锦囊只能使用一次，无需粮草。"
                };
            }
            Text(140,y+22,440,58,heading,26,Jade,true,true);
            Title(new Rect(65,y+327,590,66),OfferName(inspectedItem),40,Gold,true);
            Box(136,y+401,448,2,Rule);
            Lines(83,y+413,554,note==null?154:107,rules,28,Paper,true);
            if(note!=null) Lines(83,y+521,554,58,note,23,Jade,true);
        }

        string TreasureNote(Treasure item,bool live)
        {
            if(item==Treasure.LegacyOfXiang) return Battle.XiangInscription;
            if(item==Treasure.LastStandFlag && campaign!=null) return $"当前生命上限 {campaign.HealthLimit} · {campaign.HealthLimit*2/5} 生命及以下触发";
            if(item==Treasure.RavenWhistle && live && game.WhistleLocked) return "留守中军 · 本场战斗不发动半血奇袭";
            if(!live) return null;
            if(item==Treasure.DragonSpear) return $"七进七出  ·  {game.SpearProgress} / 7";
            if(item==Treasure.FeatherBoots) return game.BootsUsed?"本回合已触发":"本回合尚未触发";
            bool? used=item switch {
                Treasure.ZhaoToken => game.ZhaoTokenUsed,
                Treasure.GeshuSaber => game.SaberUsed,
                Treasure.ChampionSeal => game.ChampionUsed,
                Treasure.RavenWhistle => game.WhistleUsed,
                Treasure.HeartMirror => !game.MirrorReady,
                Treasure.PoetFlask => game.FlaskUsed,
                Treasure.LastBanner => game.BannerUsed,
                _ => null
            };
            return !used.HasValue ? null : used.Value ? "本场战斗已触发" : "本场战斗尚未触发";
        }

        string TreasureRules(Treasure item)
        {
            int u=DisplayScale;
            switch(item) {
                case Treasure.SilverStirrup: return $"每轮首次用{ChargeCardLabel}减少距离时，按原距离造成伤害，随后保留一半距离，向下取整。冠军侯印优先。";
                case Treasure.HanManual: return "每战首次用牌召出的骑兵立即攻击一次，或盾兵立即提供防御。已指挥新兵攻击的牌不消耗次数。";
                case Treasure.JadeSeal: return "首轮获得「换令」。0 粮，将一张手牌置底，再抽1张牌。首轮结束移除。";
                case Treasure.Repeater: return "每轮首张原费不高于 1 的单体攻击结算后，向原目标追加 10 固定伤害。目标阵亡不改射。";
                case Treasure.ImperialToken: case Treasure.Parasol: case Treasure.Artillery:
                    return TumuEffect(item,campaign?.ParasolLevel ?? game.ParasolLevel);
                case Treasure.EagleEye: return "开场额外增加 2 点距离，可与弓手的 3 点初始距离和马鞍叠加。";
                case Treasure.GooseArrow: return $"距离至少为 6 时，每箭基础伤害 +{2*u}。连珠箭每箭分别判断。";
                case Treasure.IronBow: return $"距离恰好为 5 时，每箭基础伤害 +{3*u}。连珠箭每箭分别判断。";
                case Treasure.FeatherBoots: return "每回合首次从正距离降至 0 时，立即增加 2 点距离。";
                case Treasure.Quiver: return "每回合首次增加距离时抽1张牌。开场增距也会触发，可与追风同时生效。";
                case Treasure.Seal: return $"阵势 +1。每次通过卡牌获得防御时，额外获得 {u} 点防御。";
                case Treasure.Bow: return "士气 +1，先抵消负士气。士气也影响骑兵伤害。";
                case Treasure.Saddle: return (game?.DistanceSaddle ?? Campaign.HasDistanceSaddle(DisplayVersion)) ?
                    "每回合开始时距离 +1，在骑兵进攻前生效，受「其疾如风」加成。" : "每回合开始获得 1 点基础防御，数值受阵势影响。";
                case Treasure.SupplyCart: return "每场战斗首回合粮草 +2，额外回合不再获得。";
                case Treasure.SixTeachings: return "每场战斗首回合额外抽2张牌，额外回合不再多抽。";
                case Treasure.CommandFlag: return "每回合打出的第 5 张牌不消耗粮草。锦囊和弃牌不计数。";
                case Treasure.VanguardDrum: return $"首回合士气 +1，我方每次命中伤害 +{u}。可与强弓叠加，额外回合不生效。";
                case Treasure.FormationChart: return $"首回合阵势 +1，每次出牌获得防御时，额外获得 {u} 点防御。可与将印叠加。";
                case Treasure.Caltrops: return $"首回合结束、敌军行动前固定获得 {5*u} 点防御。不受阵势影响，不跨回合。";
                case Treasure.GeshuSaber: return $"任意兵种每战首次击破敌方前排时，粮草 +1、防御 +{2*u}。";
                case Treasure.ChampionSeal: return $"每战首次打出{ChargeCardLabel}时，保留全部距离，立即抽1张牌。";
                case Treasure.RavenWhistle: return $"每战首次受伤后生命在 1 至 {(campaign?.HealthLimit ?? game.HealthLimit)/2} 点时，黑骑直击敌将 {10*u} 点，敌军全体破绽 1 轮。";
                case Treasure.HeartMirror: return "每战首次受到破防伤害时，防御先抵消伤害，余下伤害由护心镜挡住。连击只挡一击。";
                case Treasure.Dilu: return $"每回合初若没有己方骑兵队，获得 {2*u} 点防御。剧情友军不计。";
                case Treasure.Reins: return $"每战首次打出{ChargeCardLabel}后，若该牌未消失且手牌未满，将其取回。该牌本回合少花 1 粮草。";
                case Treasure.ShortBow: return $"每回合首次出牌减少距离时，对随机可攻击敌人造成{4*u}点固定伤害，防御可抵扣。";
                default: return Battle.TreasureEffect(item,DisplayVersion);
            }
        }
    }
}
