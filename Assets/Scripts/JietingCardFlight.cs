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
        internal bool CardsInFlight => flights.Exists(f=>f.Age<LandAt);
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
    }
}
