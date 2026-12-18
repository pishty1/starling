using UnityEngine;
using System;

public static partial class CabinReview
{
    static void TestMission()
    {
        var v=pilot.Trip;
        var h=pilot.Panel;
        var m=v.Mission;
        v.BeginMission();v.Speed=1;h.Paint();
        var mirror=new Expedition();
        var wire=new byte[Expedition.Bytes];
        void CheckPeer()
        {
            m.Write(wire,0);
            Expect(mirror.Read(wire,0,false,true),"Remote state invalid");
            Expect(Mathf.Abs(m.Altitude-mirror.Altitude)<Mathf.Max(25,m.Altitude*.001f),"Altitude sync");
            Expect(m.Gate==mirror.Gate && m.Cargo==mirror.Cargo && Mathf.Abs(m.Gear-mirror.Gear)<.001f && Mathf.Abs(m.Drift-mirror.Drift)<.002f && Mathf.Abs(m.Clock-mirror.Clock)<.003f,"Peer diverged");
        }
        void Step(int frames)
        {
            float last=m.Altitude;
            for(int j=0;j<frames;j++)
            {
                v.Advance(.05f);
                Expect(m.Altitude<=last && m.Altitude>=0,"Ascent in automatic approach");
                last=m.Altitude;
            }
            h.Paint();CheckPeer();
        }
        void Tap(Vector2 p)
        {
            var contact=h.Surface.TransformPoint(Helm.Local(p));
            var rel=contact-h.Anchor.position;
            var ray=h.Aim(new Ray(h.Anchor.position,rel));
            Expect((ray-p).magnitude<.1f && rel.magnitude<.75f && Helm.Pane(p),"Unreachable "+p);
            h.Touch(0,ray);h.Release(0);
        }
        void Set(int row,float value)
        {
            float y=91+row*65;
            h.Touch(0,new Vector2(480,y));Expect(h.Dragging(0),"Cannot grab rail");
            h.Drag(0,new Vector2(358+244*value,y));h.Release(0);
        }
        void Engage()=>Tap(new Vector2(475,287));
        Step(15);v.Paused=true;float held=m.Clock;Step(20);Expect(m.Clock==held,"Hold drift");v.Paused=false;
        Expect(m.Docked && m.Height=="0 M","Earth standby");
        h.MoveCabin(.1f);
        Snapshot("comfort",102,20,35,42);
        var visor=h.Surface.TransformPoint(Helm.Center(Helm.Key.Visor));
        h.Touch(0,h.Aim(new Ray(h.Anchor.position,visor-h.Anchor.position)));
        h.MoveCabin(1);
        Expect(h.Cabin.Visor && h.Cabin.Shade==1,"Visor did not deploy");
        Snapshot("sunshade",102,0,-4,69);
        h.Cabin.Visor=false;h.MoveCabin(1);
        Snapshot("pad",102,0,5,63);
        Snapshot("port-detail",102,31,5,45);
        Snapshot("harbour",102,0,1,34);
        Expect(v.EarthLayers==6 && v.IceLayers==0,"Pad residency");
        Snapshot("launch-panels",102,0,24,59,new Vector3(0,.04f,-.54f));
        Snapshot("aft",102,180,-3,54);
        if(!h.Map.Visible)Tap(new Vector2(250,245));
        h.Paint();
        void InReach(){
            var anchor=h.Anchor;
            var chart=GameObject.Find("Solar hologram").transform;
            var rel=anchor.InverseTransformPoint(chart.position);
            Expect(Mathf.Abs(rel.x)<.001f && rel.y<0 && rel.magnitude<.5f && h.Mapping,"Front map "+rel);
            var rest=anchor.TransformPoint(new Vector3(.12f,-.31f,.17f));
            var aim=new Ray(rest,chart.position-rest);
            Expect(!Helm.Pane(h.Aim(aim)) && h.Map.Point(0,aim,rest,false,false),"Resting hand ray blocked");
            h.Map.Cancel(0);
        }
        InReach();
        Snapshot("projector",102,0,10,49);
        Tap(new Vector2(155,242));h.Paint();Snapshot("hologram",102,0,9,43);
        void View(int index,string image){
            Tap(new Vector2(229,148));h.Paint();Expect(h.Map.View(m)==index,"Map view "+index);
            Snapshot(image,102,0,9,40);
        }
        View(1,"full-system");
        for(int j=0;j<8;j++)
            Expect(Math.Abs(h.Map.Body(j).magnitude*h.Map.KmPerMetre/PlanetKernel.Planet(j,m.Epoch).Length-1)<.00001,"Planet scale "+j);
        View(2,"inner-system");
        var projector=GameObject.Find("Solar hologram").transform;
        var ray=new Ray(h.Anchor.position,projector.TransformPoint(h.Map.Body(2))-h.Anchor.position);
        Expect(h.Map.Point(0,ray,Vector3.zero,true,true),"Hologram target");
        h.Map.Point(0,ray,Vector3.zero,false,false);h.Paint();
        Expect(h.Map.Selection=="EARTH","Earth selection");
        h.Map.Point(0,ray,Vector3.zero,true,true);
        h.Map.Point(0,ray,new Vector3(.05f,0,-.13f),true,false);h.Paint();
        Expect(h.Map.Zoom>1 && Mathf.Abs(h.Map.Turn)>5,"Pinch rotation and zoom");
        Snapshot("inspect-earth",102,0,9,48);
        h.Map.Cancel(0);Tap(new Vector2(75,154));h.Paint();
        Expect(h.Map.Selection==null && h.Map.Zoom==1 && h.Map.Turn==0,"Map reset");
        View(3,"lunar-system");View(0,"route-map");
        Snapshot("solar-flight",102,-15,31,47);
        Tap(new Vector2(480,286));h.Paint();
        Expect(h.Map.Fraction==0,"Initial marker");
        pilot.TakeSeat(CrewSeat.Systems);Snapshot("pad-systems",102,0,5,63);
        Snapshot("aft-systems",102,180,-3,54);InReach();Snapshot("projector-systems",102,0,10,49);
        pilot.TakeSeat(CrewSeat.Flight);Snapshot("departure",102,0,31,57);
        Tap(new Vector2(250,245));h.Paint();
        Engage();Expect(m.Docked,"Launch bypass");
        Set(0,m.Aim);Engage();Expect(m.Docked,"Missing thrust");
        Set(1,m.Demand);Engage();Expect(!m.Docked && m.Outbound,"Release");
        v.Advance(.5f);v.Paused=true;held=m.Clock;Step(10);
        Expect(m.Clock==held && m.Outbound,"Departure ignored hold");v.Paused=false;
        float previous=0;
        foreach(float seconds in new[]{-4f,-1,0,1,2,3,4,6,9,11,14,20,26,32,39,45,49,50})
        {
            for(int k=0;k<900 && m.FlightTime<seconds;k++)v.Advance(.02f);
            Expect(m.FlightTime>=seconds && m.Altitude>=previous,"Launch stalled or descended");
            if(seconds<0)Expect(m.Countdown>0 && m.Altitude==0,"Premature liftoff");
            previous=m.Altitude;CheckPeer();h.Paint();
            if(seconds==14 || seconds==20 || seconds==26)Snapshot("limb-"+seconds,102,0,2,74);
            Snapshot("launch-"+seconds,102,0,seconds<0?22:6,65);
        }
        Expect(Mathf.Abs(previous-420000)<1 && !m.Launching,"Orbit insertion");
        void Burn(bool insert){
            v.Advance(2);h.Paint();CheckPeer();
            Expect(m.Manoeuvre && m.Insertion==insert && mirror.Manoeuvre,"Missed burn");
            Engage();Expect(m.Manoeuvre,"Unarmed burn");
            Set(0,m.Aim);Set(1,m.Demand);
            Expect(m.Ready && Math.Abs(m.Prediction-(insert?6791:435000))<3,"Bad burn prediction "+m.Prediction);
            Snapshot(insert?"insertion":"injection",102,0,31,50);
            Engage();Expect(!m.Manoeuvre,"Burn failed");CheckPeer();
        }
        Burn(true);
        Snapshot("earth",102,0,5,63);
        pilot.TakeSeat(CrewSeat.Systems);Snapshot("earth-systems",102,0,5,63);
        pilot.TakeSeat(CrewSeat.Flight);
        Debug.Log("PASS | Ground countdown, continuous ascent, synchronized height and 420 km orbit");
        foreach(float t in new[]{4f,10,15,20,25,29,30,34,37,39,41,43,46,49,51,53})
        {
            if(t==10){v.Advance(7);Burn(false);}
            for(int k=0;k<3000 && m.Elapsed<t;k++)v.Advance(.025f);
            Expect(m.Elapsed>=t,"Departure stalled");
            CheckPeer();h.Paint();
            if(t<31){Expect(m.Altitude>=previous-1,"Earth approach during ascent");previous=m.Altitude;}
            if(t==29)Snapshot("aft-earth",102,180,-3,46);
            if(t==51){if(!h.Map.Visible)h.Map.Toggle();h.Paint();Expect(Math.Abs(h.Map.Marker.magnitude*h.Map.KmPerMetre/m.Location.Length-1)<.00001,"Ship distance");Expect(h.Map.Fraction>0 && h.Map.Fraction<1,"Transfer marker");Snapshot("holo-transfer",102,0,9,44);h.Map.Toggle();}
            if(t==39)Expect(Mathf.Abs(m.Altitude-3163000)<100,"Lunar clearance");
            if(t==39){
                pilot.TakeSeat(CrewSeat.Systems);Snapshot("moon-systems",102,0,3,63);
                pilot.TakeSeat(CrewSeat.Flight);
            }
            Snapshot("earth-"+t,102,t>=37 && t<=43?(t-37)*6:0,5,63);
        }
        for(int k=0;k<900 && m.Outbound;k++)v.Advance(.025f);
        Expect(!m.Outbound && m.Clock<3 && v.Target==3 && GameObject.Find("SATURN") && !GameObject.Find("EARTH"),"Saturn handoff");
        Debug.Log("PASS | Earth release controls, lunar pass, replicated departure and Saturn handoff");
        void UntilPass(float clock){
            for(int i=0;i<2200 && m.Clock<clock;i++)v.Advance(.05f);
            h.Paint();CheckPeer();Expect(m.Clock>=clock,"Passage stalled "+m.Clock);
        }
        UntilPass(8);Expect(m.ShieldPrompt && mirror.ShieldPrompt,"Field interlock");
        Snapshot("field",102,0,31,47);
        Tap(new Vector2(578,114));Expect(!m.Protected,"Lever skip");
        h.Touch(0,new Vector2(382,114));h.Drag(0,new Vector2(578,114));h.Release(0);
        Expect(m.Protected,"Field lever");
        foreach(float t in new[]{9,12,14,15,16,17,18}){
            UntilPass(t);Snapshot("cassini-"+t,102,0,4,68);
            if(t==16){
                Expect(Math.Abs((m.Location-v.Orbit.Saturn).Length-RingPass.Radius)<1,"Ring radius");
                pilot.TakeSeat(CrewSeat.Systems);Snapshot("cassini-systems",102,0,4,68);
            }
        }
        UntilPass(21);v.Advance(2);h.Paint();Expect(m.Alarm && m.Clock==21,"Unresolved fault");
        Snapshot("breaker",102,0,31,47);Tap(new Vector2(480,114));
        Expect(m.Restored && !m.Alarm,"Breaker");pilot.TakeSeat(CrewSeat.Flight);
        UntilPass(32);
        Debug.Log("PASS | Field lever, Cassini passage, fault arrest and recovery from other seat");
        Step(2200);Expect(h.Map.Fraction==1,"Saturn marker");Snapshot("survey",102,0,31,57);Expect(m.Clock==72 && m.Waiting,"Survey hold");
        Engage();Expect(m.Gate==0,"Survey bypass");
        Set(0,m.Aim);Set(1,m.Demand);Expect(m.Ready,"Survey lock");Engage();
        Step(1300);Expect(m.RidgeHold && m.Drift>5,"Ridge arrest");
        Engage();Expect(m.Gear==0,"Early deployment");
        Snapshot("ridge",102,0,31,57);
        Set(0,m.Aim);Step(50);Expect(m.RidgeHold,"Brake bypass");
        Set(1,m.Demand);Step(1700);Snapshot("hover",102,0,6,64);Expect(m.Clock==112 && m.Waiting && m.Gate==1,"Hover");
        pilot.TakeSeat(CrewSeat.Systems);
        Set(0,m.Aim);Set(1,m.Demand);Engage();Expect(m.Gear>0,"Gear failed");Engage();Expect(m.Gate==1,"Gear bypass");
        Step(55);Engage();Expect(m.Gate==2,"Landing clearance");
        Step(200);Snapshot("lights",102,0,6,63);
        Step(130);Expect(m.Dust>.8f,"Missing jet wash");Snapshot("wash",102,0,5,63);
        Step(800);Expect(m.Surface && m.Gate==2 && m.Dust==0,"Landing failed");
        pilot.TakeSeat(CrewSeat.Flight);
        h.MoveCabin(.1f);Expect(h.Cabin.Frost>.9f,"Cold glass");
        Snapshot("rime",102,0,-3,72);
        Snapshot("rime-side",102,-66,0,70);
        h.Touch(0,Helm.Project(Helm.Center(Helm.Key.Defrost)));h.MoveCabin(2);
        Expect(h.Cabin.Heater && h.Cabin.Frost==0,"Heater control");
        Snapshot("clear-glass",102,0,-3,72);
        h.Cabin.Heater=false;h.MoveCabin(6);
        Snapshot("touchdown",102,0,5,62);
        Snapshot("ice-detail",102,0,4,32);
        Snapshot("fault",102,40,1,45);
        pilot.TakeSeat(CrewSeat.Systems);
        Snapshot("touchdown-systems",102,0,5,62);
        pilot.TakeSeat(CrewSeat.Flight);
        Expect(v.IceLayers==16 && v.EarthLayers==0,"Surface residency");
        v.Budget(63,.12f);v.Budget(66,.1f);v.Seek(102);
        Expect(v.IceLayers==12 && v.Detail<.5f,"Adaptive scree release");
        for(int sample=0;sample<6;sample++)v.Budget(72,0);
        v.Seek(102);
        Expect(v.IceLayers==16 && v.Detail==1,"Detail recovery");
        Debug.Log("PASS | Timed detail reduction and recovery with all drill targets retained");
        Snapshot("landing-desk",102,0,32,58);
        foreach(int i in new[]{2,0,1})
        {
            Set(0,Expedition.Veins[i]);Set(1,0);Engage();Expect(m.Drill==0,"Incorrect drill power accepted");
            Set(1,Expedition.Watts[i]);Engage();Step(35);
            if(i==0)Snapshot("coring",102,0,0,46);
            Expect(m.Drill>0 && !m.Stored(i),"Failed to start coring");
            Tap(new Vector2(590,94));Expect(m.Sample==i,"Core switched during extraction");
            Step(80);Expect(m.Stored(i),"Missing mineral");
        }
        Expect(m.Complete && mirror.Complete,"Inventory incomplete");
        Snapshot("samples",102,0,30,61);
        Engage();Step(1);Expect(m.Docked && m.Cargo==0,"Replay failed");
        v.Tour();v.Seek(0);h.Paint();
        Debug.Log("PASS | Saturn to landing through both station controls, power interlock, three sealed cores and replay");
    }
}
