using System;
using UnityEngine;

// Horizons geometric ICRF coordinates (km) in doubles until after subtraction.
// The 16 samples straddle the requested time. Ten guard days at both ends
// avoid extrapolation. One data file serves both seats without a network API.
public readonly struct SpaceVector
{
    public readonly double X,Y,Z;
    public SpaceVector(double x,double y,double z){X=x;Y=y;Z=z;}
    public double Length=>Math.Sqrt(X*X+Y*Y+Z*Z);
    public SpaceVector Unit=>this*(1/Length);
    public double Dot(SpaceVector b)=>X*b.X+Y*b.Y+Z*b.Z;
    public SpaceVector Cross(SpaceVector b)=>new(Y*b.Z-Z*b.Y,Z*b.X-X*b.Z,X*b.Y-Y*b.X);
    public static SpaceVector FromUnity(Vector3 v)=>new(v.z,v.x,-v.y);
    public Vector3 Plane=>new((float)X,(float)(.917482062*Z-.397777156*Y),(float)(.917482062*Y+.397777156*Z));
    public static SpaceVector operator+(SpaceVector a,SpaceVector b)=>new(a.X+b.X,a.Y+b.Y,a.Z+b.Z);
    public Vector3 Unity=>new((float)Y,(float)-Z,(float)X);
    public Vector2 Ecliptic=>new((float)(X/SolarSystem.AU),(float)(-(.917482062*Y+.397777156*Z)/SolarSystem.AU));
    public static SpaceVector operator-(SpaceVector a,SpaceVector b)=>new(a.X-b.X,a.Y-b.Y,a.Z-b.Z);
    public static SpaceVector operator*(SpaceVector a,double b)=>new(a.X*b,a.Y*b,a.Z*b);
}
public static class SolarSystem
{
    public const double AU=149597870.7, Day=86400, End=10957*Day;
    public static readonly DateTime Start=new(2005,7,13);
    static readonly double[] data=Load();
    static readonly int[] weights={1,-15,105,-455,1365,-3003,5005,-6435,6435,-5005,3003,-1365,455,-105,15,-1};
    static double[] Load()
    {
        var bytes=Voyage.Read<TextAsset>("Solar").bytes;
        if(bytes.Length!=(131761+10981+43921)*24 || !BitConverter.IsLittleEndian)
            throw new InvalidOperationException("Invalid Solar table");
        var a=new double[bytes.Length/8];Buffer.BlockCopy(bytes,0,a,0,bytes.Length);return a;
    }
    public static SpaceVector Position(int id,double seconds)
    {
        // Ease from the outer-system barycentre to the planet centre inside
        // the pre-roll covered by the higher-cadence Horizons table.
        if(id==699 && seconds<0 && seconds> -2*Day){
            double u=-seconds/(2*Day);u=u*u*(3-2*u);
            return Interpolate(id,seconds)*(1-u)+PlanetKernel.SunRelative(6,seconds)*u;
        }
        if(seconds<0 || seconds>End){
            if(id==399)return PlanetKernel.SunRelative(399,seconds);
            if(id==699)return PlanetKernel.SunRelative(6,seconds);
        }
        return Interpolate(id,seconds);
    }
    static SpaceVector Interpolate(int id,double seconds)
    {
        int start=id==602?0:id==399?131761:id==699?142742:throw new ArgumentException("Unknown body");
        double u=(seconds/Day+10)*(id==602?12:id==399?1:4);
        int i=(int)u;
        double t=u-i;
        int p=(start+i)*3;
        if(t==0)return new SpaceVector(data[p],data[p+1],data[p+2]);
        double x=0,y=0,z=0,w=0;
        for(int j=0;j<16;j++)
        {
            int k=p+(j-7)*3;
            double a=weights[j]/(t+(7-j));
            x+=a*data[k];y+=a*data[k+1];z+=a*data[k+2];w+=a;
        }
        return new SpaceVector(x/w,y/w,z/w);
    }
    public static SpaceVector MoonVelocity(double t)=>(Position(602,t+1)-Position(602,t-1))*.5;
}
