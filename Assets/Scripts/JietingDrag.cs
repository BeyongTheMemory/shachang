using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        const float DragThreshold=20;
        const float DetailHoldDelay=.4f;
        // A raised hand card is a visual selection, independent of aiming a drag.
        internal int RaisedCard { get; private set; }=-1;
        float raiseTime;
        Offer? held;
        Card? heldCard => held?.Tactic;
        bool heldInnate, heldRetained, heldTempInnate;
        float holdTime;
        bool pointing, kitSource, dragging;
        bool FieldDrag => dragging && (kitSource ? !Discarding : !Targeting);
        int sourceIndex=-1, hoverCard=-1;
        Vector2 downPoint, aimPoint;
        Enemy hoverEnemy, heldEnemy;

        internal void BeginCardHold(Card card,Vector2 point,bool innate=false,bool retained=false,bool tempInnate=false)
        {
            BeginHold(new Offer(card,0),point);
            heldInnate=innate;
            heldTempInnate=tempInnate;
            heldRetained=retained;
        }

        void BeginHold(Offer entry,Vector2 point)
        {
            held=entry;
            holdTime=0;
            downPoint=point;
        }

        // Register before Click so a short press still belongs to the original control.
        void HoldItem(Rect rect,Offer item)
        {
            var e=Event.current;
            if(!Replaying && e.type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition))
                BeginHold(item,e.mousePosition);
        }

        // Reward and shop cards retain their own short-click actions.
        bool CardClick(Rect rect,Card card,bool innate=false,bool retained=false)
        {
            var e=Event.current;
            if(e.type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition))
                BeginCardHold(card,e.mousePosition,innate,retained);
            return Click(rect);
        }

        void ClearPointer()
        {
            held=null;
            heldBenefit=-1;
            heldEnemy=null;
            pressedDiscard=-1;
            detailPress=null;
            scrolling=false;
            mapPressed=false;
            pointing=kitSource=dragging=false;
            sourceIndex=hoverCard=-1;
            hoverEnemy=null;
            pressed=default;
        }

        void AbortPointer()
        {
            if(dragging) {
                if(kitSource) CurrentTab=Tab.Kits;
                CancelSelection();
            }
            ClearPointer();
        }

        void OnApplicationFocus(bool focused) { if(!focused) { AbortPointer(); SaveCheckpoint(); } }
        void OnApplicationPause(bool paused) { if(paused) { AbortPointer(); SaveCheckpoint(); } }
        void OnApplicationQuit() => SaveCheckpoint();

        internal Rect TargetRect(Enemy enemy)
        {
            Rect hit=EnemyHitArea(enemy);
            hit.y+=FieldTop;
            return hit;
        }

        void BeginEnemyHold(Vector2 point)
        {
            if(!Active || !Arena.Contains(point)) return;
            foreach(var enemy in game.Enemies) {
                if(!enemy.Alive) continue;
                // The final battle separates the health and action plates from the sprite.
                if(!TargetRect(enemy).Contains(point) && !(game.FinalBoss && enemy==game.Boss &&
                    (new Rect(9,FieldTop+9,172,48).Contains(point) ||
                     new Rect(482,FieldTop+9,229,54).Contains(point)))) continue;
                heldEnemy=enemy;
                downPoint=point;
                holdTime=0;
                return;
            }
        }

        // Run before any buttons. A release belongs exclusively to its original press.
        internal bool HandlePointer(EventType type,Vector2 point)
        {
            if(EnlargedCard.HasValue) return HandleCardDetail(type,point);
            if(ChoosingDiscard && pressedDiscard>=0 && type==EventType.MouseUp && heldCard.HasValue &&
                (point-downPoint).sqrMagnitude<DragThreshold*DragThreshold) {
                int choice=pressedDiscard;
                ClearPointer();
                RetrieveDiscard(choice);
                return true;
            }
            if((held.HasValue || heldEnemy!=null) && (type==EventType.MouseUp || type==EventType.MouseDown || type==EventType.ScrollWheel ||
                (type==EventType.MouseDrag && (point-downPoint).sqrMagnitude>=DragThreshold*DragThreshold))) {
                if(!heldCard.HasValue && (type!=EventType.MouseUp || (point-downPoint).sqrMagnitude>=DragThreshold*DragThreshold))
                    pressed=default;
                held=null;
                heldEnemy=null;
                pressedDiscard=-1;
            }
            if(heldBenefit>=0) {
                bool moved=(point-downPoint).sqrMagnitude>=DragThreshold*DragThreshold;
                if(type==EventType.MouseUp) {
                    if(!moved) OpenBenefits(heldBenefit);
                    heldBenefit=-1;
                    return true;
                }
                if(type==EventType.MouseDrag && moved || type==EventType.MouseDown || type==EventType.ScrollWheel)
                    heldBenefit=-1;
            }
            if(type==EventType.MouseDown) {
                if(pointing) AbortPointer();
                if(!Ready) return false;
                if(Active && game!=null) {
                    for(int i=0;i<visibleBenefits;i++) if(benefitHits[i].Contains(point)) heldBenefit=i;
                    if(moreBenefits.Contains(point)) heldBenefit=benefits.Count;
                    if(heldBenefit>=0) {
                        holdTime=0;
                        downPoint=point;
                        RaisedCard=-1;
                        return true;
                    }
                }
                if(Discarding) sourceIndex=DiscardHit(point);
                else if(CurrentTab==Tab.Action) {
                    sourceIndex=HandHit(point,HandTop);
                    if(sourceIndex<0) RaisedCard=-1;
                    // A new touch takes over from the deal. Never drag a second copy of a flying card.
                    else if(Arriving(sourceIndex)) handFlights.Clear();
                } else if(CurrentTab==Tab.Kits) {
                    for(int i=0;i<game.Bag.Count;i++)
                        if(KitSlot(i).Contains(point)) { sourceIndex=i; break; }
                }
                if(sourceIndex<0) {
                    BeginEnemyHold(point);
                    return false; // The plate still owns a short tap.
                }
                kitSource=CurrentTab==Tab.Kits && !Discarding;
                if(kitSource) BeginHold(new Offer(game.Bag[sourceIndex],0),point);
                else BeginCardHold(game.Hand[sourceIndex],point,game.IsInnate(game.Hand,sourceIndex),game.IsRetained(game.Hand,sourceIndex),game.IsTempInnate(game.Hand,sourceIndex));
                pointing=true;
                return true;
            }
            if(!pointing || (type!=EventType.MouseDrag && type!=EventType.MouseUp)) return false;
            if(!Ready) { AbortPointer(); return true; }
            // A fast swipe may arrive as down/up with no intermediate drag event.
            if(!dragging && (point-downPoint).sqrMagnitude>=DragThreshold*DragThreshold) {
                if(kitSource) {
                    if(selectedKit!=sourceIndex) ChooseKit(sourceIndex);
                    dragging=selectedKit==sourceIndex;
                    if(!dragging) { ClearPointer(); return true; }
                } else if(!ChoosingKit) {
                    RaisedCard=-1;
                    string blocked=game.Blocked(sourceIndex);
                    if(blocked!=null) { ClearPointer(); Notify(blocked); return true; }
                    selected=NeedsTarget(game.Hand[sourceIndex],game.RulesVersion)?sourceIndex:-1;
                    until=0;
                    dragging=true;
                }
            }
            if(dragging) {
                aimPoint=point;
                if(Discarding) hoverCard=DiscardHit(point);
                else if(Targeting) {
                    hoverEnemy=null;
                    if(Arena.Contains(point)) {
                        foreach(var enemy in game.Enemies)
                            if(enemy.Alive && TargetRect(enemy).Contains(point)) { hoverEnemy=enemy; break; }
                    }
                }
            }
            if(type!=EventType.MouseUp) return true;
            if(!dragging) {
                int index=sourceIndex;
                bool kit=kitSource;
                ClearPointer();
                if(kit) {
                    if(KitSlot(index).Contains(point)) ChooseKit(index);
                } else if(Discarding) {
                    if(DiscardHit(point)==index && (point-downPoint).sqrMagnitude<DragThreshold*DragThreshold)
                        KitDiscard=KitDiscard==index ? -1 : index;
                } else if(!ChoosingKit && HandHit(point,HandTop)==index) {
                    RaisedCard=RaisedCard==index ? -1 : index;
                    raiseTime=0;
                }
            } else if(FieldDrag) {
                if(!Arena.Contains(point)) { AbortPointer(); return true; }
                int index=sourceIndex;
                bool kit=kitSource;
                ClearPointer();
                if(kit) UseSelectedKit();
                else PlayCard(index,null);
            } else if(kitSource && hoverCard>=0) {
                int discard=hoverCard;
                ClearPointer();
                UseSelectedKit(discard);
            } else if(!kitSource && hoverEnemy!=null && game.CanTarget(game.Hand[selected],hoverEnemy)) {
                Enemy target=hoverEnemy;
                ClearPointer();
                Target(target);
            } else {
                bool protectedBoss=hoverEnemy==game.Boss && game.BossProtected;
                AbortPointer();
                if(protectedBoss) Notify(ProtectedMessage);
            }
            return true;
        }

        static void AimDot(Vector2 point,float radius,Color color)
        {
            var rect=new Rect(point.x-radius,point.y-radius,radius*2,radius*2);
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Ink,2,radius);
        }

        void DrawAim()
        {
            if(FieldDrag) {
                DrawFieldDrop();
                return;
            }
            if(Discarding) return; // The picker shows the current target and release action.
            bool valid=hoverEnemy!=null && game.CanTarget(game.Hand[selected],hoverEnemy);
            Color line=valid?Hex(0xffe58f):hoverEnemy!=null?Coral:Paper;
            Rect source=HandRect(sourceIndex,HandTop-Lift);
            Vector2 start=new Vector2(source.center.x,source.y+10);
            Vector2 delta=aimPoint-start;
            float length=delta.magnitude;
            if(length>40 && !journal.hideAim) {
                Vector2 bend=new Vector2(delta.y,-delta.x).normalized*Mathf.Min(68,length*.09f);
                for(float offset=0;offset<length-16;offset+=26) {
                    float t=offset/length;
                    AimDot(start+t*delta+4*t*(1-t)*bend,6+t*2,line);
                }
                AimDot(aimPoint,13,line);
            }
            if(hoverEnemy!=null) {
                Rect r=TargetRect(hoverEnemy);
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,line,5,9);
            }
            // A prompt below the boss would cover the front rank's health.
            Rect tab=TabRect(Tab.Action);
            float x=tab.x-1, y=tab.y+5;
            string label=valid?"松开攻击 "+hoverEnemy.Name: hoverEnemy!=null?(game.ThiefEncounter?"路障保护飞贼":"中军保护主将"):"拖至敌军";
            if(valid && !IsAttack(game.Hand[selected])) label="松开指定 "+hoverEnemy.Name;
            Box(x,y,230,53,line);
            Box(x+3,y+3,224,47,Ink);
            Text(x,y,230,53,label,label.Length>7?20:25,line,true,true);
        }

        void DrawFieldDrop()
        {
            Rect fieldArea=Arena;
            bool inside=fieldArea.Contains(aimPoint);
            Color edge=inside?Hex(0xffde80):Jade;
            GUI.DrawTexture(fieldArea,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,edge,inside?6:3,0);
            float x=Mathf.Clamp(aimPoint.x-139,6,Width-284);
            float y=Mathf.Clamp(aimPoint.y-118,FieldTop+8,height-152);
            Box(x,y,278,74,edge);
            Box(x+3,y+3,272,68,Ink);
            var icon=new Rect(x+8,y+7,60,60);
            string name;
            if(kitSource) {
                DrawKit(game.Bag[sourceIndex],icon);
                name=KitNames[(int)game.Bag[sourceIndex]];
            } else {
                Card card=game.Hand[sourceIndex];
                DrawCardIcon(card,icon);
                name=Cards[(int)card].Name;
            }
            Text(x+70,y,201,74,inside?"松开使用 "+name:"拖至战场",name.Length>3?21:24,edge,true,true);
            if(inside) AimDot(aimPoint,12,edge);
        }
    }
}
