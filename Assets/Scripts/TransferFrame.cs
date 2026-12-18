using UnityEngine;

// Parallel-transport the arrival attitude back along Saturn's line of sight.
// A lookup by physical fraction keeps seeks, network peers and lapse rates
// independent of render history. Cosine spacing resolves the final approach.
public sealed partial class Voyage
{
    const int Samples=256;
    readonly Quaternion[] transport=new Quaternion[Samples+1];
    readonly Vector3[] directions=new Vector3[Samples+1];
    double solvedAt=double.NaN;
    Quaternion lunarExit;
    // Retain even sub-degree corrections instead of snapping to identity.
    static Quaternion ArcBetween(Vector3 a,Vector3 b)
    {
        var axis=Vector3.Cross(a,b);
        return new Quaternion(axis.x,axis.y,axis.z,1+Vector3.Dot(a,b)).normalized;
    }
    static Quaternion LunarFrame(Vector3 moon,float t)
    {
        float yaw=Mathf.Atan2(Departure.Miss,Departure.MoonZ(t))*Mathf.Rad2Deg+13-85*Departure.Ease(30,42,t);
        return Quaternion.Euler(-6,yaw,0)*Quaternion.Inverse(Quaternion.LookRotation(moon,Vector3.down));
    }
    Quaternion TransferFrame(float t)
    {
        if(solvedAt!=MissionTrack.Arrival){
            solvedAt=MissionTrack.Arrival;
            double time=MissionTrack.Date(-11);
            lunarExit=LunarFrame((PlanetKernel.Lunar(time)-MissionTrack.EarthOffset(-11,time)).Unity,43);
            landscape.Display(Mission,new SaturnOrbit(solvedAt),worlds[3],dome,starField);
            transport[Samples]=starField.localRotation;
            for(int k=Samples;k>=0;k--){
                double f=.5-.5*System.Math.Cos(System.Math.PI*k/Samples);
                var saturn=SolarSystem.Position(699,MissionTrack.Escape+f*MissionTrack.Duration);
                directions[k]=(saturn-MissionTrack.Cruise(f)).Unity.normalized;
                if(k<Samples)transport[k]=transport[k+1]*ArcBetween(directions[k],directions[k+1]);
            }
        }
        if(t<47)return Quaternion.Slerp(lunarExit,transport[0],Departure.Ease(43,47,t));
        int i=Mathf.RoundToInt((float)(System.Math.Acos(1-2*Mission.SolarFraction)*Samples/System.Math.PI));
        var now=(Orbit.Saturn-Mission.Location).Unity.normalized;
        return transport[i]*ArcBetween(now,directions[i]);
    }
    public Vector3 Bearing(int index)=>
        starField.rotation*(PlanetKernel.Planet(index,Orbit.Time)-Mission.Location).Unity.normalized;
}
