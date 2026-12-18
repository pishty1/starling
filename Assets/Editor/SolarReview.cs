using UnityEngine;
using System;
using System.IO;
using System.Globalization;

public static partial class CabinReview
{
    static void CheckSolar()
    {
        int[] counts=new int[4];
        var errors=new double[4];
        foreach(var line in File.ReadAllLines("Tests/Solar-check.csv"))
        {
            var v=Array.ConvertAll(line.Split(','),x=>double.Parse(x,CultureInfo.InvariantCulture));
            double seconds=v[2]*SolarSystem.Day;
            var s=new SaturnOrbit(seconds);
            int i=v[0]==602?0:v[0]==399?1:v[1]==10?2:3;
            SpaceVector p=i==0?SolarSystem.Position(602,seconds):i==1?s.Earth:i==2?s.Saturn:s.SaturnFromEarth;
            double metres=(p-new SpaceVector(v[3],v[4],v[5])).Length*1000;
            counts[i]++;errors[i]=Math.Max(errors[i],metres);
            Expect(s.Saturn.Length/SolarSystem.AU>8.9 && s.Saturn.Length/SolarSystem.AU<10.3 &&
                   s.Earth.Length/SolarSystem.AU>.97 && s.Earth.Length/SolarSystem.AU<1.03,"Heliocentric bounds");
            Expect(Vector3.Angle(s.ToEarth,s.Sun)<7 && s.Range>236000 && s.Range<240000,"Ephemeris frame");
        }
        for(int i=0;i<4;i++)Expect(counts[i]==151 && errors[i]<3,"Solar table "+i+" "+errors[i]);
        Debug.Log($"PASS | 604 JPL checks, peak metres for moon {errors[0]:F4}, Earth {errors[1]:F4}, Saturn {errors[2]:F4}, Saturn from Earth {errors[3]:F4}");
        float Sweep(int body,double days)
        {
            float angle=0,last=0;
            for(int i=0;i<=500;i++)
            {
                var p=SolarSystem.Position(body,SolarSystem.Day*days*i/500).Ecliptic;
                float a=Mathf.Atan2(-p.y,p.x)*Mathf.Rad2Deg;
                if(i>0)angle+=Mathf.DeltaAngle(last,a);
                last=a;
            }
            return angle;
        }
        float earth=Sweep(399,365.256),saturn=Sweep(699,10759.22);
        Expect(Mathf.Abs(earth-360)<.2 && Mathf.Abs(saturn-360)<3,"Orbital sweep "+earth+" "+saturn);
        Debug.Log($"PASS | Earth {earth:F4} and Saturn {saturn:F4} degrees over sidereal years");
        bool eclipse=false,day=false,night=false;
        for(int i=0;i<=10956;i++)
        {
            var s=new SaturnOrbit(i*SolarSystem.Day);
            eclipse|=s.Daylight==0;day|=s.Sun.y>.41f;night|=s.Sun.y<-.41f;
        }
        Expect(eclipse && day && night,"Seasonal lighting");
        var map=Voyage.Read<Texture2D>("Maps/Schenk");
        Expect(map.width==8192 && map.height==4096 && map.mipmapCount>10,"Survey import "+map.width);
        Expect(Mathf.Abs(PolarLandscape.Survey(.0f,.3f)-PolarLandscape.Survey(1,.3f))<.01f,"Elevation seam");
        var vyg=pilot.Trip;var m=vyg.Mission;var panel=pilot.Panel;
        m.Clock=72;vyg.Seek(102);panel.Paint();
        void Tap(float x,float y){panel.Touch(0,new Vector2(x,y));panel.Release(0);panel.Paint();}
        Tap(154,242);
        Snapshot("solar-map",102,-17,31,48);
        for(int j=0;j<3;j++)Tap(230,150);
        Expect(panel.Map.View(m)==4,"Saturn zoom");
        Snapshot("saturn-system",102,0,9,43);
        Tap(230,150);
        Tap(254,300);Tap(54,300);Tap(149,300);
        Expect(vyg.Orbit.Date.Year==2006 && vyg.Orbit.Date.Month==8,"Solar panel year/month");
        Tap(254,300);Expect(vyg.Orbit.Date.Year==DateTime.UtcNow.Year,"NOW");
        m.SetDate(new DateTime(2017,6,1));vyg.Seek(102);
        Expect(vyg.Orbit.Sun.y<-.4f,"North summer expected");
        Snapshot("polar-night",102,-15,1,60);
        m.SetDate(new DateTime(2035,7,12));vyg.Seek(102);
        var b=new byte[Expedition.Bytes];m.Write(b,0);var guest=new Expedition();
        Expect(guest.Read(b,0,false,true)&&Math.Abs(guest.Epoch-m.Epoch)<.01,"Thirty year link time");
        Tap(54,300);Expect(vyg.Orbit.Time==SolarSystem.End,"End of table clamp");
        Tap(254,245);Tap(478,282);Tap(478,282);
        Expect(m.StationSeconds==0 && !m.Accelerated,"Return from date selection");
        vyg.BeginMission(false);panel.Paint();
        Debug.Log("PASS | Season change, eclipse, map resolution, date control and 2035 clock synchronization");
    }
}
