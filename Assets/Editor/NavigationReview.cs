using System;
using UnityEngine;

public static partial class CabinReview
{
    static void CheckNavigation()
    {
        var v=pilot.Trip;var panel=pilot.Panel;var m=v.Mission;
        v.BeginMission();panel.Paint();
        Expect(Math.Abs(m.Epoch-MissionTrack.Now)<3 && v.Speed==0,"Live clock initialisation");
        double start=m.Epoch;
        for(int i=0;i<72;i++)v.Advance(1/72f);
        Expect(Math.Abs(m.Epoch-start-1)<.0001,"Pad was not real time");
        void Tap(float x,float y){panel.Touch(0,new Vector2(x,y));panel.Release(0);panel.Paint();}
        CheckFrames();
        if(!panel.Map.Visible)Tap(250,246);
        Tap(250,246);Expect(!panel.Map.Visible,"Task hologram off");
        Tap(250,246);Expect(panel.Map.Visible,"Task hologram on");
        Tap(250,298);Expect(panel.Map.Labels,"Bearing toggle");
        panel.Map.Eye=panel.Anchor.position;
        Tap(154,244);Tap(60,242);Expect(!panel.Map.Visible,"Hide projector");
        Tap(60,242);Tap(255,245);Expect(panel.Map.Visible && panel.Map.Zoom>1,"Enlarge projector");
        Tap(154,245);Expect(Math.Abs(panel.Map.Zoom-1)<.001,"Reduce projector");
        var map=panel.Map;
        var hand=panel.Anchor.TransformPoint(new Vector3(.02f,-.175f,.49f));
        map.PalmPose(1,hand);Tap(151,299);
        var holo=GameObject.Find("Solar hologram").transform;
        Expect(map.Support(1) && Vector3.Distance(hand+Vector3.up*.125f,holo.position)<.001f,"Palm projector");
        var ray=new Ray(map.Eye,holo.TransformPoint(map.Body(5))-map.Eye);
        Expect(!map.Point(1,ray,hand,true,true) && map.Point(0,ray,hand,true,true),"Palm targeting");
        map.Point(0,ray,hand,false,false);panel.Paint();
        Expect(map.Selection=="SATURN","Palm selection "+map.Selection);
        double scale=map.KmPerMetre;
        Tap(255,245);Tap(255,245);
        Expect(map.Body(5).magnitude<1e-5 && Math.Abs(scale/map.KmPerMetre-4)<.001,"Planet-centred zoom");
        Snapshot("zoom-saturn",102,0,8,48);
        Tap(154,245);Tap(154,245);
        Expect(map.Zoom==1 && map.Body(5).magnitude>.08,"Zoom out");
        Snapshot("palm-map",102,0,8,48);
        var patch=Quaternion.Euler(-27,0,0)*new Vector3(.085f,0,.095f);
        var blank=new Ray(map.Eye,holo.TransformPoint(patch)-map.Eye);
        var initial=map.Body(2);
        Expect(map.Point(0,blank,hand,true,true),"Select open region");
        var pull=hand-holo.forward*.145f;
        map.Point(0,blank,pull,true,false);
        map.Point(0,blank,pull,false,false);
        panel.Paint();
        Expect(map.Selection==null && Mathf.Abs(map.Zoom-2)<.001f &&
            Vector3.Distance(map.Body(2),2*(initial-patch))<.001f,"Regional zoom");
        Tap(75,153);
        for(int j=0;j<8;j++)Tap(255,245);
        Expect(map.Zoom==64,"Maximum zoom");
        for(int j=0;j<9;j++)Tap(154,245);
        Expect(map.Zoom==.5f,"Wide field");
        Tap(75,153);
        map.DropHand(1);panel.Paint();Expect(!map.Held,"Lost support");
        map.PalmPose(1,hand);panel.Paint();Expect(map.Held,"Reacquire");
        Tap(151,299);Tap(75,153);Expect(!map.Palm,"Dock");
        Tap(54,296);Tap(253,243);Tap(159,243);Tap(255,298);
        v.Advance(1);
        Expect(m.Attitude==new Vector3(-10,15,-10) && m.Docked,"Independent orientation");
        Snapshot("helm-clocks",102,-12,32,47);
        var bytes=new byte[Expedition.Bytes];m.Write(bytes,0);
        var peer=new Expedition();
        Expect(peer.Read(bytes,0,false,true) && peer.Attitude==m.Attitude && peer.Epoch==m.Epoch,"Replicated helm");
        Tap(65,146);Tap(479,283);v.Advance(1);
        Expect(m.Attitude==Vector3.zero,"Align");
        m.Axis=m.Aim;m.Power=m.Demand;Expect(m.Commit(),"Time test launch");
        start=m.Epoch;
        for(int i=0;i<5450;i++)m.Tick(.1f,0,v.Ship);
        Expect(Math.Abs(m.Epoch-start-545)<.002 && m.Insertion,"Real time ascent "+(m.Epoch-start)+" "+m.Clock);
        v.Seek(102);panel.Paint();Tap(140,296);Tap(157,35);
        Expect(m.Returning,"Return control");
        start=m.Epoch;
        for(int i=0;i<5401;i++){
            m.Tick(.1f,0,v.Ship);
            if(i==4140)Snapshot("descent",102,0,3,66);
        }
        Expect(m.Docked && Math.Abs(m.Epoch-start-540.1)<.01,"Fixed pad descent "+m.Altitude);
        Expect(Math.Abs(Expedition.MovingRate(.8*Expedition.C)-.6)<1e-12,"Lorentz rate");
        m.Begin(false);m.Clock=-3.5f;
        start=m.Epoch;
        var ship=m.Location;var speed=MissionTrack.SolarSpeed(m);
        for(int j=0;j<72;j++)m.Tick(1/72f,0,v.Ship);
        Expect(Math.Abs(m.Epoch-start-1)<.0001 && Math.Abs((m.Location-ship).Length-speed)<.01 && Math.Abs(m.ClockDifference)>1e-12,$"Solar subframe clock {m.Epoch-start} {(m.Location-ship).Length} {speed} {m.ClockDifference}");
        m.Begin(false);
        var sky=GameObject.Find("Starlight").transform;
        var before=Quaternion.identity;
        float peak=0,drift=0;
        Vector3 lockOn=default;
        // Exercise the high eccentricity December 2026 launch solution even
        // when the editor is run on a different day.
        MissionTrack.LaunchAt((new DateTime(2026,12,16,12,15,0)-SolarSystem.Start).TotalSeconds);
        for(int j=0;j<=400;j++){
            double f=j/400.0;
            var velocity=(MissionTrack.Cruise(f+1e-7)-MissionTrack.Cruise(f-1e-7))*(.5e7/MissionTrack.Duration);
            Expect((velocity-MissionTrack.Cruise(f,true)).Length<.01,"Solar position discontinuity "+f);
        }
        for(int i=0;i<=550;i++){
            m.Clock=(i-550)*.02f;
            v.Seek(102);
            if(i>0)peak=Mathf.Max(peak,Quaternion.Angle(before,sky.rotation));
            before=sky.rotation;
            if(i<200)continue;
            var target=GameObject.Find("SATURN").transform.position.normalized;
            if(i==200)lockOn=target;
            drift=Mathf.Max(drift,Vector3.Angle(target,lockOn));
            if(i==350){
                CheckRenderedSky(v);
                panel.Paint();Expect(map.LabelCount>0,"No forward labels");
                Snapshot("planet-labels",102,0,0,52);
            }
        }
        map.Labels=false;
        if(map.Visible)map.Toggle();
        Expect(peak<5 && drift<.1f,$"Transfer frame {peak} deg step, Saturn drift {drift}");
        Debug.Log($"PASS | Transfer frame peak {peak}, drift {drift}, palm and bearings");
        Debug.Log("PASS | Live date, 545 s ascent, Pad 07 descent, helm, hologram, 1x solar velocity and Lorentz clocks");
    }
}
