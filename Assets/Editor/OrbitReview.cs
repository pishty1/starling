using UnityEngine;
using System.IO;
using System.Globalization;
using System;

public static partial class CabinReview
{
    static void CheckOrbit()
    {
        float prime=SaturnOrbit.SiteYaw*Mathf.Deg2Rad;
        Expect(Math.Abs(PolarLandscape.Excess(Mathf.PI/2,prime)-7600)<.1f &&
               Math.Abs(PolarLandscape.Excess(Mathf.PI/2,prime+Mathf.PI/2)-2800)<.1f &&
               PolarLandscape.Excess(0,prime)==0,"Polar and equatorial radii");
        double maxRange=0,maxSpeed=0;
        var rows=File.ReadAllLines("Tests/Horizons-check.csv");
        Expect(rows.Length==96,"Incomplete Horizons check");
        foreach(var line in rows)
        {
            var v=Array.ConvertAll(line.Split(','),x=>double.Parse(x,CultureInfo.InvariantCulture));
            double Residual(Vector3 a,int i)
            {
                double dx=a.z-v[i],dy=a.x-v[i+1],dz=-a.y-v[i+2];
                return Math.Sqrt(dx*dx+dy*dy+dz*dz)*1000;
            }
            maxRange=Math.Max(maxRange,Residual(SaturnOrbit.Inertial(v[0],false),1));
            maxSpeed=Math.Max(maxSpeed,Residual(SaturnOrbit.Inertial(v[0],true),4));
        }
        Expect(maxRange<20 && maxSpeed<.002,"Horizons residual "+maxRange+" / "+maxSpeed);
        Debug.Log($"PASS | 96 intermediate JPL states, max position error {maxRange:F3} m, velocity {maxSpeed:F6} m/s");
        var first=new SaturnOrbit(32400);
        float near=999999,far=0,arc=0,last=first.Longitude;
        for(int i=0;i<=720;i++)
        {
            var s=new SaturnOrbit(32400+i*SaturnOrbit.Period/720);
            arc+=Mathf.DeltaAngle(last,s.Longitude);last=s.Longitude;
            near=Mathf.Min(near,s.Range);far=Mathf.Max(far,s.Range);
            Expect(Vector3.Angle(first.ToSaturn,s.ToSaturn)<1.5f,"Tidal lock lost");
            Expect(Mathf.Abs(Vector3.Dot(s.Planet*Vector3.up,s.ToSaturn.normalized))<.002f,"Rings out of plane");
            Expect(s.Sun.y>.34f && s.Sun.y<.38f && s.Speed>12.4f && s.Speed<12.8f,"Sun or speed");
            if(i==360)Expect(Vector3.Angle(s.Sun,first.Sun)>130,"Sun stuck to moon");
        }
        Expect(Mathf.Abs(arc-360)<.1 && near<237000 && far>239000,"Orbit excursion or period");
        Debug.Log($"PASS | {arc:F3} degrees, {near:F1} to {far:F1} km, synchronous rotation, Sun and pole");
        var vyg=pilot.Trip;var m=vyg.Mission;var panel=pilot.Panel;
        var sat=GameObject.Find("SATURN").transform;
        m.Gate=2;m.Clock=132;vyg.Seek(102);panel.Paint();
        float diameter=2*Mathf.Asin(sat.localScale.x/sat.localPosition.magnitude)*Mathf.Rad2Deg;
        Expect(diameter>29 && diameter<30 && Mathf.Abs(sat.localScale.y/sat.localScale.x-.902f)<.001f,"Saturn figure");
        var start=sat.position;
        void Toggle(){panel.Touch(0,new Vector2(213,151));panel.Release(0);}
        Toggle();Expect(m.Accelerated,"Cannot advance orbital clock");
        double epoch=m.Epoch;
        vyg.Paused=true;vyg.Advance(.5f);Expect(m.Epoch==epoch,"Clock not paused");
        vyg.Paused=false;
        for(int j=1;j<=4;j++)
        {
            for(int k=0;k<1000;k++)vyg.Advance((float)(SaturnOrbit.Period/2400000));
            Expect(Vector3.Angle(sat.position,start)<1.5f && m.Surface,"Saturn drifted from horizon");
            Snapshot("orbit-"+j,102,-17,-2,58);
        }
        Expect(Math.Abs(m.Epoch-epoch-SaturnOrbit.Period)<.05,"Time lapse rate");
        var bytes=new byte[Expedition.Bytes];m.Write(bytes,0);
        var remote=new Expedition();
        Expect(remote.Read(bytes,0,false,true) && remote.Accelerated && Math.Abs(remote.Epoch-m.Epoch)<.01,"Peer clock");
        Toggle();Expect(!m.Accelerated,"Cannot return to 1x");
        epoch=m.Epoch;vyg.Advance(.5f);Expect(m.Epoch-epoch==.5,"Real time rate");
        Debug.Log($"PASS | Saturn {diameter:F2} degrees, touch 600x, one full surface orbit, pause, remote time and 1x");
        vyg.BeginMission(false);panel.Paint();
    }
}
