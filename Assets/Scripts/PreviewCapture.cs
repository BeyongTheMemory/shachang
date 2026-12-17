using System.Collections;
using System.IO;
using UnityEngine;

namespace Shachang
{
    public sealed class PreviewCapture : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void CaptureIfRequested()
        {
            var args = System.Environment.GetCommandLineArgs();
            if (System.Array.IndexOf(args, "-jietingPreview") >= 0)
                new GameObject("Preview").AddComponent<PreviewCapture>();
        }

        static void Save(string name)
        {
            var frame=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(Application.temporaryCachePath,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
        }

        static void Check(bool ok,string note)
        {
            if(!ok) { Application.Quit(1); throw new System.InvalidOperationException(note); }
        }

        IEnumerator Start()
        {
            Application.runInBackground=true;
            yield return new WaitForSecondsRealtime(3.5f);
            yield return new WaitForEndOfFrame();
            Save("Jieting");
            Debug.Log("Preview saved in "+Application.temporaryCachePath);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkHealth")>=0)
                yield return CheckHealth(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkPiles")>=0)
                yield return CheckPiles(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDrag")>=0)
                yield return CheckFieldDrag(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkDrag")>=0)
                yield return CheckDrag(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-clipDrag")>=0)
                yield return DragClip(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkTreasures")>=0)
                yield return CheckTreasures(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkStatus")>=0)
                yield return CheckStatus(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkFlow")>=0)
                yield return CheckFlow(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkKit")>=0)
                yield return CheckKit(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkGuard")>=0)
                yield return CheckGuard(FindAnyObjectByType<Jieting>());
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkSortie")>=0) {
                var view=FindAnyObjectByType<Jieting>();
                view.PreviewClock=true;
                var game=view.Game;
                int index=game.Hand.IndexOf(Card.Strike);
                foreach(var unit in game.Enemies) {
                    Rect hit=view.EnemyHitArea(unit);
                    var feet=view.Field.EnemyFeet(unit.Slot);
                    var panel=view.EnemyBarPosition(unit.Slot);
                    Check(hit.Contains(feet-Vector2.up*45) && hit.Contains(panel+Vector2.up*15) &&
                        hit.Contains(panel+Vector2.up*48) && panel.y>=2,
                        "Formation and intent must both accept taps");
                    foreach(var other in game.Enemies)
                        if(unit!=other) Check(!hit.Overlaps(view.EnemyHitArea(other)),"Overlapping enemy tap zones");
                }
                Check(game.Riders.Count==0 && view.Field.VisibleAllies==1,"Must start alone");
                var origin = view.Field.PlayerFeet;
                var left=game.Enemies[(int)Slot.Left];
                view.Issue(index);
                Check(view.Targeting && game.Pending==null && game.Grain==3 && game.Hand.Count==5,"Select before spending");
                yield return new WaitForEndOfFrame();
                Save("Targeting");
                view.Target(game.Boss);
                Check(view.Targeting && !view.Field.Moving && game.Hand.Count==5 && game.Grain==3,"Boss protected");
                view.Issue(index);
                Check(!view.Targeting && game.Grain==3 && game.Discard.Count==0,"Cancel without charge");
                view.Issue(index);
                view.Target(left);
                view.Issue(0);
                view.EndTurn();
                Check(game.Pending==Card.Strike && game.Grain==2 && game.Hand.Count==4,"Input lock");
                for(int i=1;i<=50;i++) {
                    view.Advance(1f/24);
                    yield return new WaitForEndOfFrame();
                    Check(view.Field.VisibleAllies==1,"Unexpected escort during attack");
                    Check(game.Round==1 && left.Health==left.MaxHealth-(i<20?0:2) && game.Boss.Health==40 && game.Center.Health==6,"Hit timing "+i);
                    if(i==20) Check(view.Field.PlayerFeet.y<origin.y-145 && view.Field.PlayerFeet.x<180,"Hero did not reach enemy");
                    Save("Sortie"+i.ToString("D2"));
                }
                Check(!view.Field.Moving && game.Pending==null,"Return");
                Check((view.Field.PlayerFeet-origin).sqrMagnitude<.001f,"Hero did not return");
                int damage=game.Incoming;
                view.EndTurn();
                view.Advance(.55f);
                yield return new WaitForEndOfFrame();
                Save("Counter");
                Check(view.Field.VisibleAllies==1,"Unexpected escort during enemy attack");
                Check(game.Round==1 && game.Health==Battle.MaxHealth,"Early enemy hit");
                view.Advance(.31f);
                Check(game.Round==2 && game.Health==Battle.MaxHealth-damage,"Enemy damage");
                Check(game.State==Phase.Command,"Auto draw");
                view.Advance(1.2f);
                Check(!view.Field.Moving,"Enemy return");
                yield return new WaitForEndOfFrame();
                Save("RoundTwo");
                Check(game.Grain==Battle.MaxGrain && game.Hand.Count==5,"Reward and refill");
                if(!game.Hand.Contains(Card.Retreat)) game.Hand.Add(Card.Retreat);
                if(!game.Hand.Contains(Card.Cavalry)) game.Hand.Add(Card.Cavalry);
                view.Issue(game.Hand.IndexOf(Card.Retreat));
                view.Issue(game.Hand.IndexOf(Card.Cavalry));
                Check(game.Riders.Count==1 && game.Distance==1,"Summon");
                view.Advance(.01f);
                yield return new WaitForEndOfFrame();
                Save("Cavalry");
                Check(view.Field.VisibleAllies==1+Battlefield.SquadSize,"One full cavalry squad");
                game.AddKit(Kit.Rations);
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.Hand.Add(Card.Tiger);
                view.Issue(game.Hand.Count-1);
                Check(game.Riders[0].Elite && game.Riders[0].Life==3,"Tiger");
                view.Advance(.01f);
                yield return new WaitForEndOfFrame();
                Save("Tiger");
                Check(view.Field.VisibleAllies==1+Battlefield.SquadSize,"Upgrade must retain the whole squad");
                game.AddKit(Kit.Rations);
                game.AddKit(Kit.Rations);
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.UseKit(game.Bag.IndexOf(Kit.Rations));
                game.Hand.Add(Card.MassCharge);
                int previous=game.Center.Health;
                view.Issue(game.Hand.Count-1);
                view.Target(game.Center);
                view.Advance(.7f);
                yield return new WaitForEndOfFrame();
                Save("Charge");
                Check(view.Field.VisibleAllies==1+Battlefield.SquadSize,"Whole squad must charge");
                Check(game.Center.Health==previous && game.Distance==1,"Early charge");
                view.Advance(.2f);
                Check(game.Center.Health==previous-5 && game.Distance==0 && game.LastRiderDamage==2,"Charge damage");
                view.Advance(1.2f);
                // Verify the army returns to a single hero after lethal damage.
                for(int turn=0;turn<2 && game.Riders.Count>0;turn++) {
                    view.EndTurn();
                    view.Advance(.9f);
                    view.Advance(1.2f);
                    view.Advance(.01f);
                }
                Check(game.Riders.Count==0,"Rider should have taken lethal damage");
                Check(view.Field.VisibleAllies==1,"No ghost rider after removal");
                view.StartBattle(1824);
                game=view.Game;
                game.ChangeMorale(4);
                view.Issue(game.Hand.IndexOf(Card.Strike));
                view.Target(game.Center);
                view.Advance(.9f);
                view.Advance(1.2f);
                Check(!game.Center.Alive && game.Boss.Health==40,"No spill through center");
                view.Issue(game.Hand.IndexOf(Card.Charge));
                view.Target(game.Center);
                Check(view.Targeting && game.Grain==2 && !view.Field.Moving,"Dead target rejected");
                view.CancelSelection();
                view.Issue(game.Hand.IndexOf(Card.Charge));
                yield return new WaitForEndOfFrame();
                Save("BossOpen");
                view.Target(game.Boss);
                view.Advance(.9f);
                Check(game.Boss.Health==36,"Boss unlocked");
                view.Advance(1.2f);
                view.StartBattle(1824);
                game=view.Game;
                game.Hand.Add(Card.Scout);
                view.Issue(game.Hand.Count-1);
                yield return new WaitForEndOfFrame();
                Save("Scout");
                Debug.Log("PASS targeting, cancel, protected boss, flank hit and center break");
                Debug.Log("PASS solo start, summon, removal, sortie, hit, input lock, return, enemy turn, rewards and cavalry");
            }
            Application.Quit();
        }

        IEnumerator DragClip(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824);
            Vector2 from=view.HandRect(0,view.HandTop).center;
            Vector2 to=view.TargetRect(view.Game.Center).center;
            for(int frame=0;frame<50;frame++) {
                if(frame==1) view.HandlePointer(EventType.MouseDown,from);
                if(frame>=2 && frame<=17) view.HandlePointer(EventType.MouseDrag,
                    Vector2.Lerp(from,to,Mathf.SmoothStep(0,1,(frame-1)/16f)));
                if(frame==24) view.HandlePointer(EventType.MouseUp,to);
                if(frame>24) view.Advance(1f/24);
                yield return new WaitForEndOfFrame();
                Save("Aim"+frame.ToString("D2"));
            }
            view.StartBattle(1824);
        }

        IEnumerator CheckHealth(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824);
            var game=view.Game;
            Vector2 heroHome=view.HeroBarPosition;
            Vector2 centerHome=view.EnemyBarPosition(Slot.Center);
            Vector2 wingHome=view.EnemyBarPosition(Slot.Left);
            Check(heroHome.y<view.Field.PlayerFeet.y-100,"Hero bar above commander");
            for(int side=0;side<2;side++) {
                bool counter=side==1;
                int damage=counter?game.Incoming:2;
                if(counter) view.EndTurn();
                else {
                    view.Issue(game.Hand.IndexOf(Card.Strike));
                    view.Target(game.Center);
                }
                for(int i=0;i<50;i++) {
                    if(i>0) view.Advance(1f/24);
                    var hit=counter?view.HeroHit:view.EnemyHit(Slot.Center);
                    foreach(var foe in game.Enemies) Check(view.ShowEnemy(foe),"Health on approach and return");
                    if(i==12 || i==20 || i==34) {
                        if(counter) {
                            Check(view.EnemyBarPosition(Slot.Center).y>centerHome.y+45 &&
                                view.EnemyBarPosition(Slot.Left).y>wingHome.y+60,"Enemy bars follow advancing ranks");
                        } else {
                            Check(view.HeroBarPosition.y<heroHome.y-45,"Hero bar follows sortie");
                            if(i<20) Check(view.EnemyBarPosition(Slot.Center)==centerHome,"Defender stays in place");
                        }
                    }
                    if(i==49) Check(view.HeroBarPosition==heroHome && view.EnemyBarPosition(Slot.Center)==centerHome &&
                        view.EnemyBarPosition(Slot.Left)==wingHome,"Bars return with units");
                    if(i<20) Check(!hit.Visible && hit.Trail==0,"No early hit");
                    if(i==20) Check(hit.Shake.sqrMagnitude>0 && hit.Trail==damage,"Shake and hold previous HP");
                    if(i==24) Check(hit.Trail==damage,"Hold damage trail");
                    if(i==30) Check(hit.Trail>0 && hit.Trail<damage && hit.Shake==Vector2.zero,"Drain after shake");
                    if(i>=36) Check(!hit.Visible && hit.Trail==0,"Trail settles");
                    yield return new WaitForEndOfFrame();
                    Save((counter?"CounterHP":"StrikeHP")+i.ToString("D2"));
                }
            }
            view.StartBattle(1824);
            game=view.Game;
            game.Riders.Add(new Rider());
            game.Center.Health=1;
            game.ChangeFormationBonus(8);
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.EndTurn();
            view.Advance(.84f);
            Check(!view.HeroHit.Visible && game.Health==Battle.MaxHealth,"No damage effect when blocked");
            view.Advance(.9f);
            Check(view.EnemyHit(Slot.Center).Shown(game.Center.Health)==1 && view.ShowEnemy(game.Center),
                "Round logic must not reveal rider damage early");
            view.Advance(.3f);
            float mountedHome=view.RiderBarPosition(0).y;
            view.Advance(.40f);
            Check(view.RiderBarPosition(0).y<mountedHome-40,"Rider bar follows opening strike");
            Check(view.EnemyHit(Slot.Center).Waiting && !view.Field.ShowingDefeat(Slot.Center),"Before rider contact");
            yield return new WaitForEndOfFrame();
            Save("MountedBefore");
            view.Advance(.10f);
            Check(view.EnemyHit(Slot.Center).Trail==1 && view.Field.ShowingDefeat(Slot.Center),"Rider damage on contact");
            yield return new WaitForEndOfFrame();
            Save("MountedHit");
            view.Advance(.7f);
            Check(view.RiderBarPosition(0).y==mountedHome,"Rider bar returns to formation");
            Check(view.ShowEnemy(game.Center) && !view.EnemyHit(Slot.Center).Visible,"Empty bar during fall");
            view.Advance(.5f);
            Check(!view.ShowEnemy(game.Center),"Retire bar with defeated unit");
            view.StartBattle(1824);
            Check(!view.HeroHit.Visible && !view.EnemyHit(Slot.Center).Waiting,"Reset health effects");
            game=view.Game;
            for(int i=0;i<3;i++) game.Riders.Add(new Rider());
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.Advance(.6f);
            view.EndTurn();
            view.Advance(.84f);
            Check(game.Riders.Count==1 && view.Field.Squads.Count==3 && view.Field.Squads[2]==game.Riders[0],
                "Hold the surviving wing under its own bar during damage");
            yield return new WaitForEndOfFrame();
            Save("RiderCounter");
            view.Advance(.72f);
            Check(view.Field.Squads.Count==1 && view.Field.Squads[0]==game.Riders[0],"Regroup with the survivor's bar");
            view.StartBattle(1824);
            Debug.Log("PASS overhead health tracking, shake, hold, trail, counter, guard, cavalry timing and defeat");
        }

        IEnumerator CheckFieldDrag(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824);
            var game=view.Game;
            Rect field=view.Arena;
            Vector2 guard=view.HandRect(game.Hand.IndexOf(Card.Guard),view.HandTop).center;
            Vector2 point=field.center+new Vector2(30,96);
            string code=game.ReplayCode;
            foreach(Vector2 outside in new[]{guard,new Vector2(300,field.yMax+5),new Vector2(260,field.yMin-1)}) {
                view.HandlePointer(EventType.MouseDown,guard);
                view.HandlePointer(EventType.MouseDrag,point);
                view.HandlePointer(EventType.MouseUp,outside);
                Check(game.Guard==0 && game.ReplayCode==code && game.Grain==3,"Cancel field drop");
            }
            view.HandlePointer(EventType.MouseDown,guard);
            view.HandlePointer(EventType.MouseDrag,point);
            Check(game.ReplayCode==code && !view.Targeting,"Preview without target");
            yield return new WaitForEndOfFrame();
            Save("DragGuard");
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Guard==1 && game.Grain==2 && game.Hand.Count==4,"Guard on blank ground");
            Vector2 retreat=view.HandRect(game.Hand.IndexOf(Card.Retreat),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,retreat);
            view.HandlePointer(EventType.MouseUp,view.TargetRect(game.Center).center);
            var control=new Battle(1824);
            control.Play(control.Hand.IndexOf(Card.Guard));
            control.Play(control.Hand.IndexOf(Card.Retreat));
            Check(game.Distance==1 && game.Grain==1 && game.ReplayCode==control.ReplayCode,"Retreat ignores enemy under pointer");
            var cavalry=view.HandRect(game.Hand.IndexOf(Card.Cavalry),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,cavalry);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Grain==0 && game.Riders.Count==1,"Last grain summons cavalry");
            game.Hand.Add(Card.Cavalry);
            cavalry=view.HandRect(game.Hand.Count-1,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,cavalry);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Grain==0 && game.Riders.Count==1,"Unaffordable field drop");
            view.StartBattle(1824);
            game=view.Game;
            cavalry=view.HandRect(game.Hand.IndexOf(Card.Cavalry),view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,cavalry);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Grain==2 && game.Riders.Count==1,"Summon by dropping on field");
            view.Advance(.01f);
            yield return new WaitForEndOfFrame();
            Save("CavalryOne");
            game.AddKit(Kit.Rations);
            view.SwitchTab(Jieting.Tab.Kits);
            var kit=view.KitSlot(1).center;
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseDrag,point);
            view.HandlePointer(EventType.MouseUp,kit);
            Check(game.Bag.Count==2 && game.Grain==2 && view.CurrentTab==Jieting.Tab.Kits,"Cancel untargeted kit");
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseUp,point);
            Check(game.Bag.Count==1 && game.Grain==3 && view.CurrentTab==Jieting.Tab.Action,"Field drop kit");
            Check(view.LoadCode("SC1-1824-P2X"),"Load prior cavalry rules");
            view.Advance(.8f);
            Check(view.Game.Grain==1 && view.Game.ReplayCode=="SC1-1824-P2X","Legacy summon keeps original cost");
            view.StartBattle(1824);
            Debug.Log("PASS field drops, return to hand, boundary, expense, replay, retreat, guard, summon, kit");
        }

        IEnumerator CheckDrag(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824);
            var game=view.Game;
            Check(view.CurrentTab==Jieting.Tab.Action,"Start with action tab");
            yield return new WaitForEndOfFrame();
            Save("ActionTab");
            Vector2 strike=view.HandRect(0,view.HandTop).center;
            Vector2 enemy=view.EnemyBarPosition(Slot.Center)+Vector2.up*(view.Arena.y+15);
            Vector2 boss=view.TargetRect(game.Boss).center;
            Vector2 miss=new Vector2(365,view.PanelTop-270);
            string code=game.ReplayCode;
            Check(view.HandlePointer(EventType.MouseDown,strike),"Hold attack");
            view.HandlePointer(EventType.MouseDrag,boss);
            Check(view.Targeting && game.ReplayCode==code && game.Grain==3,"Preview before spending");
            yield return new WaitForEndOfFrame();
            Save("DragProtected");
            view.HandlePointer(EventType.MouseUp,boss);
            Check(!view.Targeting && game.ReplayCode==code && game.Hand.Count==5,"Protected boss drop");
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseDrag,enemy);
            view.HandlePointer(EventType.MouseUp,miss);
            Check(!view.Targeting && game.ReplayCode==code,"Blank drop cancels previous hover");
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseDrag,enemy);
            yield return new WaitForEndOfFrame();
            Save("DragStrike");
            view.HandlePointer(EventType.MouseUp,enemy);
            Check(game.PendingTarget==game.Center && game.Grain==2 && game.Hand.Count==4,"Release to attack");
            Check(!view.HandlePointer(EventType.MouseUp,enemy),"Duplicate mouse up ignored");
            view.Advance(.9f);
            view.Advance(1.2f);
            var taps=new Battle(1824);
            taps.Play(0,taps.Center);
            Check(game.Center.Health==4 && game.ReplayCode==taps.ReplayCode,"Drag and tap record same action");
            view.StartBattle(1824);
            game=view.Game;
            view.SwitchTab(Jieting.Tab.Kits);
            yield return new WaitForEndOfFrame();
            Save("KitsTab");
            Vector2 kit=view.KitSlot(0).center;
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseDrag,miss);
            Check(view.Discarding && view.CurrentTab==Jieting.Tab.Action,"Show hand for targeted kit");
            view.HandlePointer(EventType.MouseUp,miss);
            Check(!view.Discarding && view.CurrentTab==Jieting.Tab.Kits && game.ReplayCode==code,"Cancel kit drag");
            Vector2 discard=view.HandRect(2,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseDrag,discard);
            yield return new WaitForEndOfFrame();
            Save("DragKit");
            view.HandlePointer(EventType.MouseUp,discard);
            taps=new Battle(1824);
            taps.UseKit(0,2);
            Check(game.Grain==3 && game.Bag.Count==0 && game.Discard[0]==Card.Cavalry && game.Hand.Count==7 &&
                game.Riders.Count==0 && game.ReplayCode==taps.ReplayCode && view.CurrentTab==Jieting.Tab.Action,
                "Targeted kit discard and draw");
            yield return new WaitForEndOfFrame();
            Save("DragKitResult");
            view.StartBattle(1824);
            game=view.Game;
            game.Draw(5);
            var tenth=view.HandRect(9,view.HandTop).center;
            var last=game.Hand[9];
            view.SwitchTab(Jieting.Tab.Kits);
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseUp,tenth);
            Check(game.ReplayCode.EndsWith("K09") && game.Hand.Count==10 && game.Hand[9]==last,"Fast drag to tenth card");
            view.StartBattle(1824);
            game=view.Game;
            game.Hand[0]=Card.Doubt;
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseUp,boss);
            Check(game.Boss.Doubt && game.Grain==1,"Non-attack card can target protected boss");
            var charge=view.HandRect(3,view.HandTop).center;
            view.HandlePointer(EventType.MouseDown,charge);
            view.HandlePointer(EventType.MouseUp,enemy);
            Check(!view.Targeting && !view.Field.Moving && game.Grain==1 && game.Hand.Count==4,"No overspending");
            view.StartBattle(1824);
            view.HandlePointer(EventType.MouseDown,strike);
            view.HandlePointer(EventType.MouseUp,strike);
            Check(view.Targeting,"Tap still selects attack");
            view.Target(view.Game.Center);
            Check(view.Game.PendingTarget==view.Game.Center,"Tap still confirms target");
            view.StartBattle(1824);
            view.SwitchTab(Jieting.Tab.Kits);
            view.HandlePointer(EventType.MouseDown,kit);
            view.HandlePointer(EventType.MouseUp,kit);
            view.HandlePointer(EventType.MouseDown,discard);
            view.HandlePointer(EventType.MouseUp,discard);
            Check(view.Game.ReplayCode==taps.ReplayCode,"Tap kit still works");
            view.StartBattle(1824);
            Debug.Log("PASS tabs, card/kit drags, cancel, protected boss, legal debuff, cost, ten cards and tap parity");
        }

        IEnumerator CheckPiles(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824);
            var game=view.Game;
            var deck=string.Join(",",game.Deck);
            var code=game.ReplayCode;
            yield return new WaitForEndOfFrame();
            Save("PileBar");
            view.OpenPile(Jieting.Inspection.Draw);
            Check(view.Inspecting && view.VisiblePile.Count==5,"Five remaining starter cards");
            for(int i=0;i<5;i++) Check(view.VisiblePile[i]==(Card)i,"Ordered display hides draw order");
            yield return new WaitForEndOfFrame();
            Save("DrawPile");
            view.Issue(1);
            view.EndTurn();
            view.OpenPile(Jieting.Inspection.Discard);
            Check(view.VisiblePile.Count==0 && game.Round==1 && game.Hand.Count==5,"Empty discard and modal input lock");
            yield return new WaitForEndOfFrame();
            Save("EmptyDiscard");
            view.CloseInspection();
            Check(!view.Inspecting && game.ReplayCode==code && string.Join(",",game.Deck)==deck,"Inspect leaves deck and replay intact");
            view.ChooseKit(0);
            view.Issue(2);
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            Check(game.Deck.Count==2 && game.Discard.Count==3,"Live pile counts");
            yield return new WaitForEndOfFrame();
            Save("PileBar23");
            view.OpenPile(Jieting.Inspection.Discard);
            Check(view.VisiblePile.Count==3 && view.VisiblePile[0]==Card.Retreat &&
                view.VisiblePile[1]==Card.Guard && view.VisiblePile[2]==Card.Cavalry,"Recent discard first");
            yield return new WaitForEndOfFrame();
            Save("DiscardPile");
            view.OpenPile(Jieting.Inspection.Draw);
            Check(view.VisiblePile.Count==2,"Switch between piles");
            view.CloseInspection();
            var control=new Battle(1824);
            control.UseKit(0,2);
            control.Play(control.Hand.IndexOf(Card.Guard));
            control.Play(control.Hand.IndexOf(Card.Retreat));
            game.EndRound();
            control.EndRound();
            Check(game.ReplayCode==control.ReplayCode && string.Join(",",game.Hand)==string.Join(",",control.Hand)
                && string.Join(",",game.Deck)==string.Join(",",control.Deck),"Inspection preserves next draw and shuffle");
            view.StartBattle(1824);
            game=view.Game;
            game.Deck.AddRange(game.Hand);
            game.Hand.Clear();
            view.OpenPile(Jieting.Inspection.Draw);
            Check(view.VisiblePile.Count==10 && view.VisiblePile[0]==view.VisiblePile[1],"Duplicate copies visible");
            yield return new WaitForEndOfFrame();
            Save("TenInPile");
            view.StartBattle(1824);
            Debug.Log("PASS draw/discard counts, cards, duplicates, empty state, input lock, replay and shuffle");
        }

        IEnumerator CheckTreasures(Jieting view)
        {
            view.PreviewClock=true;
            for(int i=0;i<10;i++) {
                Rect slot=Jieting.TreasureSlot(i,543);
                Check(slot.xMin>=10 && slot.xMax<=710 && slot.yMax<792,"Treasure bounds");
                Check(slot.y==Jieting.TreasureSlot(i<5?0:5,543).y,"Five slots per row");
                if(i>=5) Check(slot.x==Jieting.TreasureSlot(i-5,543).x,"Treasure columns align");
                for(int j=0;j<i;j++) Check(!slot.Overlaps(Jieting.TreasureSlot(j,543)),"Slot overlap");
            }
            view.StartBattle(1824);
            view.SwitchTab(Jieting.Tab.Treasures);
            yield return new WaitForEndOfFrame();
            Save("TreasuresEmpty");
            view.StartBattle(1824);
            var game=view.Game;
            game.Acquire(Treasure.Seal);
            game.Acquire(Treasure.Bow);
            game.Acquire(Treasure.Saddle);
            view.SwitchTab(Jieting.Tab.Treasures);
            yield return new WaitForEndOfFrame();
            Save("Treasures");
            view.SelectTreasure(9);
            Check(!view.Inspecting,"An empty treasure slot does nothing");
            for(int i=0;i<3;i++) {
                view.SelectTreasure(i);
                Check(view.Inspecting && view.TreasureDescription==Battle.TreasureNames[i],"Treasure effect");
                view.EndTurn();
                Check(game.Round==1,"Do not end turn under effect panel");
                yield return new WaitForEndOfFrame();
                Save("TreasureEffect"+i);
                view.CloseInspection();
                Check(view.CurrentTab==Jieting.Tab.Treasures,"Return to treasure tab");
            }
            yield return new WaitForEndOfFrame();
            Save("TreasureSaddle");
            Check(game.Morale==1 && game.FormationBonus==1 && game.Treasures.Count==3,
                "Viewing treasures does not change bonuses");
            view.StartBattle(1824);
            Debug.Log("PASS ten treasure slots, two rows, empty grid, selection and passive effects");
        }

        IEnumerator CheckStatus(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824);
            var game=view.Game;
            yield return new WaitForEndOfFrame();
            Save("StatusEmpty");
            view.Issue(game.Hand.IndexOf(Card.Guard));
            Check(game.Guard==1 && game.Morale==0 && game.FormationBonus==0 && game.Distance==0,
                "Guard alone has no status");
            yield return new WaitForEndOfFrame();
            Save("StatusGuard");
            view.StartBattle(1824);
            game=view.Game;
            game.Acquire(Treasure.Seal);
            yield return new WaitForEndOfFrame();
            Save("StatusFormation");
            game.Acquire(Treasure.Bow);
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            view.Issue(game.Hand.IndexOf(Card.Guard));
            Check(game.Guard==2 && game.Morale==1 && game.FormationBonus==1 && game.Distance==1,
                "Shield, morale, formation and distance");
            yield return new WaitForEndOfFrame();
            Save("StatusActive");
            view.StartBattle(1824);
            view.Game.ChangeMorale(-2);
            view.Game.ChangeFormationBonus(-1);
            yield return new WaitForEndOfFrame();
            Save("StatusNegative");
            view.Game.ChangeMorale(2);
            view.Game.ChangeFormationBonus(1);
            yield return new WaitForEndOfFrame();
            Save("StatusCleared");
            view.StartBattle(1824);
            Debug.Log("PASS guard independent of status, treasure effects, distance and negative modifiers");
        }

        IEnumerator CheckFlow(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(123456);
            var game=view.Game;
            game.Draw(12);
            Check(game.Hand.Count==10,"Hand cap");
            for(int i=0;i<10;i++) {
                Rect card=view.HandRect(i,0);
                Check(card.x>=0 && card.xMax<=720 && view.HandHit(new Vector2(card.x+24,card.y+60),0)==i,
                    "Exposed card strip "+i);
            }
            yield return new WaitForEndOfFrame();
            Save("TenCards");
            view.ChooseKit(0);
            view.Issue(9);
            Check(game.Hand.Count==10 && !view.Discarding,"Discard the tenth card");

            foreach(Slot slot in new[] {Slot.Center,Slot.Left,Slot.Right,Slot.Boss}) {
                view.StartBattle(123456);
                game=view.Game;
                if(slot==Slot.Boss) {
                    game.ChangeMorale(4);
                    view.Issue(game.Hand.IndexOf(Card.Strike));
                    view.Target(game.Center);
                    view.Advance(.9f);
                    view.Advance(1.2f);
                    game.Hand.Add(Card.Strike);
                }
                game.ChangeMorale(40);
                view.Issue(game.Hand.IndexOf(Card.Strike));
                view.Target(game.Enemies[(int)slot]);
                for(int frame=0;frame<=49;frame++) {
                    if(frame>0) view.Advance(1f/24);
                    if(frame==19) Check(game.Enemies[(int)slot].Alive,"No early defeat");
                    if(frame==20 || frame==36) Check(!game.Enemies[(int)slot].Alive &&
                        view.Field.ShowingDefeat(slot),"Show defeat after lethal attack");
                    if(frame==49) Check(!view.Field.Falling && !view.Field.Moving,"Defeat complete");
                    if(slot==Slot.Center || slot==Slot.Boss || frame==36) {
                        yield return new WaitForEndOfFrame();
                        Save("Fall"+slot+frame.ToString("D2"));
                    }
                }
            }

            view.StartBattle(123456);
            game=view.Game;
            game.Riders.Add(new Rider());
            game.Center.Health=1;
            view.Issue(game.Hand.IndexOf(Card.Retreat));
            game.ChangeFormationBonus(6);
            view.Issue(game.Hand.IndexOf(Card.Guard));
            view.EndTurn();
            view.Advance(.9f);
            view.Advance(1.2f);
            Check(view.Field.Riding && !view.Field.ShowingDefeat(Slot.Center),"Wait for cavalry contact");
            view.Advance(.55f);
            Check(view.Field.ShowingDefeat(Slot.Center),"Automatic attack defeat");
            view.Advance(1.1f);
            Check(!view.Field.Falling,"Auto attack finished");

            view.StartBattle(123456);
            game=view.Game;
            view.ChooseKit(0);
            view.Issue(1);
            view.Issue(game.Hand.IndexOf(Card.Strike));
            view.Target(game.Center);
            view.Advance(.9f);
            view.Advance(1.2f);
            view.EndTurn();
            view.Advance(.9f);
            view.Advance(1.2f);
            string transcript=game.ReplayCode;
            Check(!view.LoadCode("SC1-0-P03") && view.Game==game && game.ReplayCode==transcript,
                "Invalid code preserves current battle");
            Check(view.LoadCode(transcript),"Load replay");
            for(int i=0;i<600 && view.Replaying;i++) view.Advance(.033f);
            Check(!view.Replaying && view.Game.Health==game.Health && view.Game.Center.Health==game.Center.Health &&
                view.Game.ReplayCode==transcript && string.Join(",",view.Game.Hand)==string.Join(",",game.Hand),"Same run");
            Check(view.LoadCode("123456") && view.Game.Round==1 && !view.Replaying,"Seed without inputs");
            view.OpenRestart();
            yield return new WaitForEndOfFrame();
            Save("SeedPanel");
            view.StartBattle(1824);
            Debug.Log("PASS hand hit areas, four enemy defeats, opening strike, auto draw, seed and replay");
        }

        IEnumerator CheckKit(Jieting view)
        {
            view.PreviewClock=true;
            view.StartBattle(1824);
            var game=view.Game;
            view.ChooseKit(0);
            view.EndTurn();
            Check(view.Discarding && !view.Field.Moving && game.Bag.Count==1,"Wait for discard");
            view.CancelSelection();
            Check(!view.Discarding && game.Bag.Count==1 && game.Hand.Count==5,"Cancel kit");
            view.ChooseKit(0);
            yield return new WaitForEndOfFrame();
            Save("KitPick");
            view.Issue(game.Hand.IndexOf(Card.Strike));
            Check(!view.Targeting && !view.Discarding && game.Hand.Count==7 && game.Bag.Count==0 &&
                game.Grain==3 && game.Deck.Count==2 && game.Discard[0]==Card.Strike,"Exchange attack");
            yield return new WaitForEndOfFrame();
            Save("KitResult");
            view.StartBattle(1824);
            game=view.Game;
            game.AddKit(Kit.Rations);
            game.AddKit(Kit.Medicine);
            view.SwitchTab(Jieting.Tab.Kits);
            yield return new WaitForEndOfFrame();
            Save("KitsFull");
            game.Draw(2);
            view.ChooseKit(0);
            yield return new WaitForEndOfFrame();
            Save("KitHand");
            view.Issue(6);
            Check(game.Hand.Count==9 && game.Bag.Count==2 && game.Bag[0]==Kit.Rations,"Seventh card");
            view.StartBattle(1824);
            view.Game.Hand.Clear();
            view.ChooseKit(0);
            Check(!view.Discarding && view.Game.Bag.Count==1,"Empty hand");
            view.StartBattle(1824);
            Debug.Log("PASS kit slots, discard mode, cancellation, draw, overlap and empty hand");
        }

        IEnumerator CheckGuard(Jieting view)
        {
            view.PreviewClock=true;
            var field=view.Field;
            for(int count=0;count<=Battle.FormationSize;count++) {
                view.StartBattle(1824);
                var game=view.Game;
                for(int i=0;i<count;i++) game.Riders.Add(new Rider());
                view.Advance(.01f);
                float center=field.SquadFeet(0).y;
                float rear=field.SquadFeet(1).y;
                Check(rear>center && field.VisibleAllies==count*Battlefield.SquadSize+1,"Resting formation");
                yield return new WaitForEndOfFrame();
                if(count==3) Save("Guard00");
                view.Issue(game.Hand.IndexOf(Card.Guard));
                for(int frame=1;frame<=14;frame++) {
                    view.Advance(1f/24);
                    Check(game.Guard==1 && field.VisibleAllies==count*Battlefield.SquadSize+1,"Guard changed unit count");
                    for(int i=1;i<count;i++) {
                        float y=field.SquadFeet(i).y;
                        if(frame==5) Check(center<y && y<rear,"Wing must advance gradually");
                        if(frame>=12) Check(Mathf.Approximately(y,center),"Wing out of line");
                    }
                    if(count==3) {
                        yield return new WaitForEndOfFrame();
                        Save("Guard"+frame.ToString("D2"));
                    }
                }
                yield return new WaitForEndOfFrame();
                Save("Defend"+count);
            }
            var battle=view.Game;
            battle.ChangeFormationBonus(3);
            battle.Hand.Add(Card.Guard);
            view.Issue(battle.Hand.Count-1);
            view.Advance(.1f);
            Check(battle.Guard==5 && field.SquadFeet(1).y==field.SquadFeet(0).y,"Stack defense in place");
            yield return new WaitForEndOfFrame();
            Save("GuardStack");
            view.EndTurn();
            view.Advance(.8f);
            Check(battle.Guard==5 && field.SquadFeet(2).y==field.SquadFeet(0).y,"Hold through approach");
            view.Advance(.1f);
            Check(battle.Guard==0 && battle.Riders.Count==3,"Block at impact");
            view.Advance(1.2f);
            float line=field.SquadFeet(0).y;
            Check(battle.State==Phase.Command && field.SquadFeet(1).y==line && field.SquadFeet(2).y==line,
                "Hold through enemy return");
            Check(!field.Riding && field.Withdrawing,"No opening attack: withdraw immediately");
            view.Advance(.22f);
            Check(field.SquadFeet(1).y>line && field.Withdrawing,"Withdrawal in progress");
            view.Advance(.3f);
            Check(!field.Withdrawing && field.SquadFeet(2).y>line,"Wings return");

            // Repeat with a damaging opening attack. Capture from the turn boundary.
            view.StartBattle(1824);
            battle=view.Game;
            for(int i=0;i<3;i++) battle.Riders.Add(new Rider());
            view.Issue(battle.Hand.IndexOf(Card.Retreat));
            battle.ChangeFormationBonus(4);
            view.Issue(battle.Hand.IndexOf(Card.Guard));
            view.Advance(.6f);
            view.EndTurn();
            view.Advance(.9f);
            view.Advance(1.2f);
            Check(battle.Guard==0 && field.SquadFeet(1).y==line,"Guard expires before withdrawal");
            Check(battle.LastRiderDamage==3 && field.Riding,"Open with all three attacks");
            for(int frame=0;frame<=40;frame++) {
                if(frame>0) view.Advance(1f/24);
                if(frame<=27) Check(field.Riding && field.SquadFeet(1).y==line && field.SquadFeet(2).y==line,
                    "Wings must attack from the front line");
                if(frame==32) {
                    Check(!field.Riding && field.Withdrawing && field.SquadFeet(1).y>line,"Withdraw after attack");
                    view.EndTurn();
                    Check(!field.Moving && battle.Round==2,"Finish returning before accepting commands");
                }
                yield return new WaitForEndOfFrame();
                Save("Regroup"+frame.ToString("D2"));
            }
            Check(!field.Withdrawing && field.SquadFeet(2).y>line,"Complete withdrawal");

            // An extra turn bypasses the rewards. Fresh guard still protects the line.
            view.StartBattle(1824);
            battle=view.Game;
            for(int i=0;i<2;i++) battle.Riders.Add(new Rider());
            battle.Acquire(Treasure.Saddle);
            view.Issue(battle.Hand.IndexOf(Card.Guard));
            view.Advance(.6f);
            battle.AddKit(Kit.Rations);
            battle.UseKit(battle.Bag.IndexOf(Kit.Rations));
            battle.Hand.Add(Card.Thunder);
            view.Issue(battle.Hand.Count-1);
            view.EndTurn();
            view.Advance(.6f);
            Check(battle.IsExtraTurn && battle.Guard==1 && field.SquadFeet(1).y==line,"Fresh guard holds on extra turn");
            view.StartBattle(1824);
            Debug.Log("PASS guard expiry, auto draw, opening strike, delayed withdrawal and fresh guard");
        }
    }
}
