using UnityEngine;
using System;
using static System.Math;

// Geometric Saturn-centred Horizons vectors, 13 July 2005 00:00 TDB.
// All astronomical lengths are kilometres. Convert handedness once:
// ICRF X,Y,Z -> Unity forward,right,down. No planetary world coordinates
// are added to the metre-scale cabin or polar terrain.
public readonly struct SaturnOrbit
{
    public const float Equator=60268, Pole=54364, SiteYaw=-20;
    public const double Day=86400, Period=1.370218*Day;
    public readonly Vector3 Position,Velocity,Sun,SunEquatorial,ToSaturn;
    public readonly Quaternion Frame,Planet;
    public readonly double Time;
    public readonly SpaceVector Saturn,Earth,SaturnFromEarth;
    public readonly Vector3 ToEarth,ToSun;
    public readonly float Daylight;
    public DateTime Date=>SolarSystem.Start.AddSeconds(Time);
    public float Range=>Position.magnitude;
    public float Speed=>Velocity.magnitude;
    public float Longitude=>Mathf.Repeat(Mathf.Atan2(Position.x,Position.z)*Mathf.Rad2Deg,360);
    // NAIF pck00011, IAU pole right ascension, declination and prime meridian.
    static Quaternion Basis(double ra,double dec,double centuries)
    {
        double a=(ra-.036*centuries)*PI/180,d=(dec-.004*centuries)*PI/180;
        Vector3 pole=new((float)(Cos(d)*Sin(a)),(float)-Sin(d),(float)(Cos(d)*Cos(a)));
        Vector3 node=new((float)Cos(a),0,(float)-Sin(a));
        return Quaternion.Inverse(Quaternion.LookRotation(node,-pole));
    }
    static Quaternion Spin(double degrees)=>Quaternion.AngleAxis((float)(degrees%360),Vector3.up);
    public static Vector3 Inertial(double t,bool velocity)=>
        (velocity?SolarSystem.MoonVelocity(t):SolarSystem.Position(602,t)).Unity;
    public SaturnOrbit(double seconds)
    {
        Time=Min(SolarSystem.End,seconds);
        double days=2019.5+Time/Day;
        var eq=Basis(40.66,83.52,days/36525);
        var north=Basis(40.589,83.537,days/36525);
        var local=Spin(SiteYaw-6.32-262.7318996*days);
        Frame=local*eq;
        Saturn=SolarSystem.Position(699,Time);
        Earth=SolarSystem.Position(399,Time);
        SaturnFromEarth=Saturn-Earth;
        // Local Enceladus data starts at Saturn arrival. The inbound scene
        // is held at its insertion orientation while still in solar cruise.
        double localTime=Max(0,Time);
        var moon=SolarSystem.Position(602,localTime);
        Position=eq*moon.Unity;
        Velocity=eq*SolarSystem.MoonVelocity(localTime).Unity;
        ToSaturn=local*(-Position);
        ToSun=Frame*((Saturn*(-1)-moon).Unity);
        ToEarth=Frame*((SaturnFromEarth*(-1)-moon).Unity);
        SunEquatorial=eq*((Saturn*(-1)-moon).Unity.normalized);
        Sun=ToSun.normalized;
        Planet=Frame*Quaternion.Inverse(north)*Spin(38.9+810.7939024*days)*Quaternion.Euler(180,0,0);
        // Trace the Sun ray in the oblate planet frame. Narrow penumbra
        // approximates the solar disc at Saturn's heliocentric distance.
        Quaternion inv=Quaternion.Inverse(Planet);
        Vector3 d=inv*Sun,p=inv*ToSaturn;
        d.y*=Equator/Pole;p.y*=Equator/Pole;
        float miss=Vector3.Cross(p,d.normalized).magnitude;
        float penumbra=ToSaturn.magnitude*695700/ToSun.magnitude;
        Daylight=Vector3.Dot(p,d)<0?1:Mathf.SmoothStep(0,1,Mathf.InverseLerp(Equator-penumbra,Equator+penumbra,miss));
    }
}
