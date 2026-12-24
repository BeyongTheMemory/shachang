using System.Collections.Generic;
using UnityEngine;
using static Shachang.Battle;

namespace Shachang
{
    public sealed partial class Jieting
    {
        const float RevealTime=.19f, FlyAt=.39f, LandAt=.79f, Stagger=.12f, PulseTime=.18f;
        struct CardFlight
        {
            public Card Card;
            public CardDestination Destination;
            public Vector2 Origin;
            public bool FromHand;
            public HandLabel? Label;
            public float Age, Lane;
        }

        readonly List<CardFlight> flights=new List<CardFlight>(4);
        Vector2? resolvingHandCenter;
        HandLabel? resolvingLabel;
        int discardFlightIndex=-1;
        internal bool CardsInFlight => HandInMotion || flights.Exists(f=>f.Age<LandAt);
        internal bool FlyingToDrawPile => flights.Exists(f=>f.Destination==CardDestination.Draw && f.Age<LandAt);
        internal bool FlyingToExhaust => flights.Exists(f=>f.Destination==CardDestination.Exhausted && f.Age<LandAt);
        int PendingPileCount(CardDestination destination)
        {
            int count=0;
            foreach(var f in flights)
                if(f.FromHand && f.Destination==destination && f.Age<LandAt) count++;
            return count;
        }

        void BeginCardFlight(Card card,CardDestination destination,int count)
        {
            if(game.Health<=0) return;
            bool exhaust=destination==CardDestination.Exhausted;
            // One play can both exhaust and create cards. Keep their paths separate.
            bool fromHand=resolvingHandCenter.HasValue;
            var origin=resolvingHandCenter ?? (field.PlayerFeet+new Vector2(0,FieldTop-72));
            if(discardFlightIndex>=0) origin=PileIconRect(PileRect(Inspection.Discard)).center;
            float delay=0;
            foreach(var active in flights) delay=Mathf.Max(delay,Stagger-active.Age);
            for(int i=0;i<count;i++) {
                float lane=count>1 ? (2f*i/(count-1)-1) : exhaust ? 1 : fromHand ? -1 : 0;
                if(discardFlightIndex>=0) lane=1.8f*(discardFlightIndex++-1);
                flights.Add(new CardFlight {
                    Card=card, Destination=destination, FromHand=fromHand,
                    Label=fromHand && exhaust && resolvingLabel?.Stat!=null ? resolvingLabel : null,
                    Origin=origin,
                    Lane=lane, Age=-delay-Stagger*i
                });
            }
        }

        void TickCardFlight(float dt)
        {
            if(departureSlots.Count>0) {
                slideAge+=dt;
                if(slideAge>=DiscardTime) departureSlots.Clear();
            }
            for(int i=handFlights.Count-1;i>=0;i--) {
                var f=handFlights[i];
                f.Age+=dt;
                if(f.Age>=f.Duration+(f.Incoming ? 0 : PulseTime)) handFlights.RemoveAt(i);
                else handFlights[i]=f;
            }
            for(int i=flights.Count-1;i>=0;i--) {
                var f=flights[i];
                f.Age+=dt;
                if(f.Age>=LandAt+PulseTime) flights.RemoveAt(i);
                else flights[i]=f;
            }
        }

        float LandingPulse(CardDestination destination)
        {
            float pulse=0;
            foreach(var f in flights)
                if(f.Destination==destination && f.Age>=LandAt)
                    pulse=Mathf.Max(pulse,1-(f.Age-LandAt)/PulseTime);
            return pulse;
        }

        void DrawCardFlight()
        {
            if(CurrentTab==Tab.Action && !Targeting) DrawHandFlights();
            if(flights.Count==0) return;
            Vector2 draw=PileIconRect(PileRect(Inspection.Draw)).center;
            Vector2 discard=PileIconRect(PileRect(Inspection.Discard)).center;
            Vector2 exhaust=new Vector2(Width-65,Arena.yMax-45);
            float pulse=LandingPulse(CardDestination.Exhausted);
            if(FlyingToExhaust || pulse>0) {
                float x=exhaust.x-47, y=exhaust.y-23;
                Box(x-2,y-2,98,50,Gold);
                Box(x,y,94,46,Color.Lerp(Ink,Hex(0x99512c),pulse));
                Text(x,y,94,46,Tactic.ExhaustLabel,25,Paper,true,true);
            }

            var matrix=GUI.matrix;
            foreach(var f in flights) {
                if(f.Age<=0 || f.Age>=LandAt) continue;
                Vector2 destination=f.Destination==CardDestination.Draw ? draw :
                    f.Destination==CardDestination.Discard ? discard : exhaust;
                float reveal=1-Mathf.Pow(1-Mathf.Clamp01(f.Age/RevealTime),3);
                float t=Mathf.SmoothStep(0,1,(f.Age-FlyAt)/(LandAt-FlyAt));
                float bend=f.Lane==0 ? -1 : f.Lane;
                Vector2 focus=new Vector2(Width/2+f.Lane*96,Arena.yMax-140);
                Vector2 pos=Vector2.Lerp(Vector2.Lerp(f.Origin,focus,reveal),destination,t);
                float arc=4*t*(1-t);
                pos+=new Vector2(bend*65,-54)*arc;
                float scale=Mathf.Lerp(.18f,1.08f,reveal)*(1-.86f*t);
                float tilt=bend*(12*(1-reveal)+15*arc)+f.Lane*3.5f*(1-t);
                GUI.matrix=matrix*Matrix4x4.TRS(pos,Quaternion.Euler(0,0,tilt),Vector3.one*scale);
                Box(-75,-114,158,263,new Color(0,0,0,.36f));
                Box(-74,-126,148,252,f.FromHand?Gold:Coral);
                PaintCardFace(f.Card,new Rect(-70,-122,140,244),140,false,false,playedLabel:f.Label);
                GUI.matrix=matrix;
            }
        }

        const float DealTime=.26f, DiscardTime=.20f, HandStagger=.05f;
        struct HandFlight
        {
            public Card Card;
            public int Slot;
            public Vector2 Origin;
            public float Age;
            public bool FromDiscard, Shuffled;
            public HandLabel? Label;
            public bool Incoming => Slot>=0;
            public Inspection Pile => Incoming && !FromDiscard ? Inspection.Draw : Inspection.Discard;
            public float Duration => Incoming ? DealTime : DiscardTime;
        }

        readonly List<HandFlight> handFlights=new List<HandFlight>(HandLimit*2);
        // Preserve the old layout across a synchronous batch, even with duplicates or retained cards.
        readonly List<float> departureSlots=new List<float>(HandLimit);
        float slideAge;
        float SlidingX(int index,float x)
        {
            if(index<0 || index>=departureSlots.Count) return x;
            return Mathf.SmoothStep(departureSlots[index]-70,x,(slideAge-.055f)/(DiscardTime-.055f));
        }
        internal bool HandInMotion => handFlights.Exists(f=>f.Age<f.Duration);
        internal bool Arriving(int slot)
        {
            if(slot<0 || slot>=game.Hand.Count) return false;
            foreach(var f in handFlights) if(f.Slot==slot && game.Hand[slot]==f.Card) return true;
            return false;
        }

        void OnHandMove(HandMove move,int index,Card card)
        {
            if(move==HandMove.Shuffle) {
                // The old discard count no longer belongs to the visible pile.
                for(int i=0;i<handFlights.Count;i++) {
                    var pending=handFlights[i];
                    pending.Shuffled=true;
                    handFlights[i]=pending;
                }
                return;
            }
            var flight=new HandFlight { Card=card, Slot=-1 };
            if(move==HandMove.Remove || move==HandMove.Discard) {
                if(slideAge>0 || departureSlots.Count!=game.Hand.Count) {
                    // Capture a moving card at its current position when another order follows quickly.
                    for(int i=0;i<game.Hand.Count;i++) {
                        float center=HandRect(i,HandTop).center.x;
                        if(i<departureSlots.Count) departureSlots[i]=center;
                        else departureSlots.Add(center);
                    }
                    slideAge=0;
                }
                flight.Origin=Discarding ? DiscardSlot(index).center-Vector2.up*10 :
                    new Vector2(departureSlots[index],HandTop+127);
                departureSlots.RemoveAt(index);
                // A fast play or a discard choice can remove a card still being dealt.
                for(int i=handFlights.Count-1;i>=0;i--) {
                    var pending=handFlights[i];
                    if(pending.Slot==index) handFlights.RemoveAt(i);
                    else if(pending.Slot>index) {
                        pending.Slot--;
                        handFlights[i]=pending;
                    }
                }
                if(move==HandMove.Remove) return;
                flight.Label=HandCardText(card,DisplayedCard(card),index);
            } else if(move==HandMove.PlayedDiscard) {
                if(!resolvingHandCenter.HasValue) return;
                flight.Origin=resolvingHandCenter.Value;
                flight.Label=resolvingLabel;
            } else {
                flight.Slot=index;
                flight.FromDiscard=move==HandMove.Retrieve;
            }
            float delay=0;
            foreach(var other in handFlights) {
                if(other.Incoming==flight.Incoming) delay=Mathf.Max(delay,HandStagger-other.Age);
                else if(flight.Incoming) delay=Mathf.Max(delay,DiscardTime-other.Age);
            }
            flight.Age=-delay;
            handFlights.Add(flight);
        }

        static readonly Color DealGlow=Hex(0x43ffdb), DiscardGlow=Hex(0xff9b36);
        void HandPileFeedback(Inspection pile,ref int count,out float pulse)
        {
            pulse=0;
            foreach(var f in handFlights) {
                if(f.Pile!=pile) continue;
                if(!f.Shuffled) {
                    if(f.Incoming && f.Age<0) count++;
                    if(!f.Incoming && f.Age<DiscardTime) count--;
                }
                float since=f.Incoming ? f.Age : f.Age-DiscardTime;
                if(since>=0) pulse=Mathf.Max(pulse,1-since/PulseTime);
            }
        }

        static Vector2 FlightPoint(Vector2 pile,Vector2 hand,float t)
        {
            float arc=4*t*(1-t);
            float bend=Mathf.Clamp((hand.x-pile.x)*.13f,-42,42);
            return Vector2.Lerp(pile,hand,t)+new Vector2(bend,-44)*arc;
        }

        static void HandTrail(Vector2 from,Vector2 to,float strength,Color glow)
        {
            if(strength<=0 || (to-from).sqrMagnitude<24*24) return;
            Vector2 previous=from;
            float bow=Mathf.Min(30,Mathf.Abs(from.x-to.x)*.22f);
            for(int i=1;i<=8;i++) {
                float u=i/8f;
                Vector2 next=Vector2.Lerp(from,to,u)+Vector2.up*(4*u*(1-u)*bow);
                float fade=strength*(1-u*.72f);
                var color=glow;
                color.a=.3f*fade;
                FinalLine(previous,next,26*fade,color);
                color.a=Mathf.Min(1,fade*1.6f);
                FinalLine(previous,next,12*fade,color);
                FinalLine(previous,next,5*fade,Color.Lerp(color,Paper,.5f)*new Color(1,1,1,fade));
                if(i%2==0) {
                    var spark=next+new Vector2(4-i,i%4==0 ? -14 : 12);
                    Box(spark.x,spark.y,6*fade+2,6*fade+2,color);
                }
                previous=next;
            }
        }

        void DrawHandFlights()
        {
            if(handFlights.Count==0) return;
            var matrix=GUI.matrix;
            foreach(var f in handFlights) {
                if(f.Age>=f.Duration || (f.Incoming && f.Age<=0)) continue;
                if(f.Incoming && (f.Slot>=game.Hand.Count || game.Hand[f.Slot]!=f.Card)) continue;
                Vector2 pile=PileIconRect(PileRect(f.Pile)).center;
                Vector2 hand=f.Incoming ? HandRect(f.Slot,HandTop).center : f.Origin;
                float t=Mathf.SmoothStep(0,1,f.Age/f.Duration);
                if(!f.Incoming) t=1-t;
                var pos=FlightPoint(pile,hand,t);
                float arc=4*t*(1-t);
                float tilt=(hand.x<pile.x ? -15 : 15)*arc;
                float scale=Mathf.Lerp(.14f,1,t);
                var glow=f.Pile==Inspection.Draw ? DealGlow : DiscardGlow;
                float light=Mathf.Clamp01(arc*1.6f);
                HandTrail(pos+Vector2.up*(scale*84),pile,light,glow);
                if(!f.Incoming) HandTrail(pos,hand,light*.85f,glow);
                GUI.matrix=matrix*Matrix4x4.TRS(pos,Quaternion.Euler(0,0,tilt),Vector3.one*scale);
                Box(-65,-115,144,250,new Color(0,0,0,.32f));
                glow.a=.25f*arc;
                Box(-81,-133,162,266,glow);
                glow.a=arc;
                Box(-75,-127,150,254,glow);
                PaintCardFace(f.Card,new Rect(-70,-122,140,244),140,false,f.Incoming,
                    handIndex:f.Slot,playedLabel:f.Label);
                GUI.matrix=matrix;
            }
        }
    }
}
