using UnityEngine;
using System;
using System.IO;
using System.Globalization;

public static partial class CabinReview
{
    static void CheckTrack()
    {
        var state=UnityEngine.Random.state;
        for(int fault=0;fault<2;fault++){
            var attempt=new Expedition();
            for(int j=0;j<100;j++){attempt.Begin(false);if(attempt.BusFault==(fault==1))break;}
            Expect(attempt.BusFault==(fault==1),"Fault selection");
            attempt.Advance(100,3);Expect(attempt.ShieldPrompt && attempt.Operate(false),"Field gate");
            for(int j=0;j<2400 && !attempt.Alarm;j++)attempt.Advance(.05f,1);
            Expect(attempt.Alarm && attempt.Output<.5f,"Unprotected load");
            attempt.Advance(100,1);Expect(attempt.Clock==21,"Drive cutback");
            Expect(attempt.Operate(false),"Repair");
            for(int j=0;j<700 && attempt.Passage;j++)attempt.Advance(.05f,1);
            Expect(!attempt.Passage && attempt.Temperature<65,"Recovery");
        }
        UnityEngine.Random.state=state;
        int crossings=0;float prev=0;
        for(int i=0;i<=320;i++){
            float clock=i*.1f;
            var o=new SaturnOrbit(MissionTrack.Date(clock));
            var ship=o.Frame*MissionTrack.SaturnOffset(clock,o.Time).Unity;
            float h=RingPass.Height(clock,o);
            if(ship.magnitude<139800 && Mathf.Sign(h)!=Mathf.Sign(prev) && Mathf.Abs(h)>.0001f)crossings++;
            if(Mathf.Abs(h)>.0001f)prev=h;
            Expect(ship.magnitude>110000,"Unsafe passage");
        }
        Expect(crossings==1,"Ring crossings "+crossings);
        Debug.Log("PASS | Single ring-plane transit and both emergency recovery sequences");
        int checks=0;
        double peak=0;
        foreach(var row in File.ReadAllLines("Tests/Planets-check.csv"))
        {
            var v=Array.ConvertAll(row.Split(','),x=>double.Parse(x,CultureInfo.InvariantCulture));
            int id=(int)v[0];double t=v[2]*86400;
            var p=id==301?PlanetKernel.Lunar(t):PlanetKernel.SunRelative(id==199?1:id==299?2:id,t);
            double error=(p-new SpaceVector(v[3],v[4],v[5])).Length;
            peak=Math.Max(error,peak);checks++;
        }
        Debug.Log($"DE440 comparisons {checks} maximum {peak:F6} km");
        Expect(checks==342 && peak<.1,"Planet kernel residual");
        var first=MissionTrack.Position(-7,MissionTrack.Escape);
        var start=SolarSystem.Position(399,MissionTrack.Escape)+MissionTrack.EarthOffset(-7,MissionTrack.Escape);
        var last=MissionTrack.Position(0,MissionTrack.Arrival);
        var finish=MissionTrack.Cruise(1);
        Debug.Log($"Transfer errors {(first-start).Length} {(last-finish).Length}");
        Expect((first-start).Length<.01 && (last-finish).Length<.01,"Transfer continuity");
        double energy=0;
        for(int i=0;i<=400;i++){
            double f=i/400.0;
            var r=MissionTrack.Cruise(f);var v=MissionTrack.Cruise(f,true);
            double e=v.Dot(v)*.5-MissionTrack.Mu/r.Length;
            if(i==0)energy=e;
            var derivative=(MissionTrack.Cruise(f+1e-7)-MissionTrack.Cruise(f-1e-7))*(.5e7/MissionTrack.Duration);
            Expect(Math.Abs(e-energy)<1e-7 && (derivative-v).Length<.001 && v.Length<45 && v.Length>3,"Solar coast velocity");
        }
        var m=new Expedition();m.Begin();
        double lastTime=m.Epoch;float climb=0;
        for(int i=0;i<=10800;i++)
        {
            m.Clock=-109+i*.01f;
            if(m.Launching)climb=Mathf.Max(climb,m.VerticalSpeed);
            Expect(m.Epoch>=lastTime-.1,"Reversed mission time "+m.Clock);
            lastTime=m.Epoch;
        }
        foreach(string clip in System.IO.Directory.GetFiles("Assets/Resources/Flight/Computer","*.wav"))
            Expect(Voyage.Read<AudioClip>("Computer/"+Path.GetFileNameWithoutExtension(clip)).length>.45f,"Missing voice "+clip);
        for(int i=0;i<260;i++){
            float c=Expedition.Inject+i*.1f;
            var r=MissionTrack.EarthOffset(c,MissionTrack.Date(c));
            var q=MissionTrack.EarthOffset(c+.001f,MissionTrack.Date(c+.001f));
            var velocity=(q-r)*(1/(MissionTrack.Date(c+.001f)-MissionTrack.Date(c)));
            double expected=MissionTrack.EarthMu*(2/r.Length-2/(MissionTrack.Parking+MissionTrack.LunarApsis));
            Expect(Math.Abs(velocity.Length-Math.Sqrt(expected))<.01,"Lunar conic speed "+c);
        }
        Debug.Log("PASS | Voice assets and 260 two-body lunar transfer speeds");
        double maxSun=0,maxEarth=0;
        for(int i=0;i<=2400;i++){
            m.Clock=-104+i*.04f;
            double speed=MissionTrack.SolarSpeed(m);
            maxSun=Math.Max(maxSun,speed);
            if(m.Clock>=-54){
                double t1=MissionTrack.Date(m.Clock-.02f),t2=MissionTrack.Date(m.Clock+.02f);
                if(t2-t1>.01)maxEarth=Math.Max(maxEarth,(MissionTrack.EarthOffset(m.Clock+.02f,t2)-MissionTrack.EarthOffset(m.Clock-.02f,t1)).Length/(t2-t1));
            }
        }
        Debug.Log($"Launch to flyby peak sun {maxSun} Earth {maxEarth}");
        Expect(maxSun<55 && maxEarth<16,"Earth leg speed");
        var fast=new Expedition();var slow=new Expedition();
        fast.Begin();slow.Begin();fast.Clock=slow.Clock=-7;
        fast.Advance(10,3);slow.Advance(30,1);
        Expect(fast.Epoch==slow.Epoch && MissionTrack.SolarSpeed(fast)==MissionTrack.SolarSpeed(slow),"Replay physics");
        var packet=new byte[Expedition.Bytes];
        fast.Clock=-3.782116f;fast.Write(packet,0);Expect(slow.Read(packet,0,false,true),"Transfer packet");
        Expect((fast.Location-slow.Location).Length<1,"Transfer peer mismatch");
        fast.Clock=-4;fast.Advance(40,1);
        Expect(Mathf.Abs(fast.Clock)<.001f && Math.Abs(fast.Epoch-MissionTrack.Arrival)<.1,"Cruise duration");
        Debug.Log("PASS | Same solar trajectory at both playback rates, 70 second transfer and peer");
        Expect(climb>500 && climb<2500,"Ascent speed "+climb);
        Debug.Log($"PASS | {checks} DE440 samples, {peak*1000:F3} m max, 401 solar arc states, peak ascent {climb:F1} m/s");
    }
}
