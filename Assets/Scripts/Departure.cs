using UnityEngine;
using static UnityEngine.Mathf;

// Distances in km. A cinematic transfer with two changes of time scale.
// Keep the apparent radii independent of the size of the render volume.
public static class Departure
{
    public const float Earth=6371, Moon=1737, Miss=4900;
    public static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
    public static float Along(float t)=>Miss*(float)System.Math.Sinh((39-t)*.215);
    public static float EarthRange(float t)
    {
        const float initial=Earth+420;
        if(t>=31)return 384400-Along(t);
        float u=Ease(2,32,t)/Ease(2,32,31);
        return initial*Exp(Log((384400-Along(31))/initial)*u*u);
    }
    public static float MoonZ(float t)=>t<31?384400-EarthRange(t):Along(t);
    public static float Clearance(float clock,double time)
    {
        if(clock>=-7)return (float)(MissionTrack.Cruise(MissionTrack.Fraction(clock))-SolarSystem.Position(699,time)).Length-SaturnOrbit.Equator;
        var relative=MissionTrack.EarthOffset(clock,time);
        return clock< -23?(float)relative.Length-Earth:(float)(relative-PlanetKernel.Lunar(time)).Length-Moon;
    }
}

public sealed partial class Voyage
{
    bool departing;
    void DisplayDeparture()
    {
        float t=Mission.Elapsed;
        float Ease(float a,float b)=>Departure.Ease(a,b,t);
        Target=0;Progress=Clamp01((Mission.Clock-Expedition.Ignition)/109);
        port.Display(Mission);
        float arrival=Departure.Ease(31,50,Mission.FlightTime);
        float h=Mission.Altitude;
        float atmosphere=Mission.Launching?1-Departure.Ease(24000,160000,h):0;
        stars.SetFloat("_Power",1-atmosphere);
        var relative=Mission.Location-Orbit.Earth;
        float distance=Mission.Launching?Departure.Earth+(h+12)*.001f:(float)relative.Length;
        float angular=Asin(Departure.Earth/distance)*Rad2Deg;
        float leave=Ease(10,35);
        Vector3 Aim(float yaw,float down)=>Quaternion.Euler(down,yaw,0)*Vector3.forward;
        // A gradual pitch away from the horizon, keeping the local cabin fixed.
        var home=worlds[0];
        home.gameObject.SetActive(!Mission.Launching || h>=20000);
        // Follow the receding Earth past the port window into the aft sightline.
        float aft=Ease(18,29);
        home.localPosition=Aim(Lerp(-7-100*Pow(leave,3),-179,aft),
            Lerp(Lerp(angular-11,1,leave),-2,aft))*3100;
        home.localScale=Vector3.one*(3100*Departure.Earth/distance);
        // Use one inertial basis for every bearing. The flight director
        // gradually changes its reference from Earth to Moon to Saturn.
        var ship=Mission.Location;
        var lunar=PlanetKernel.Lunar(Orbit.Time)-relative;
        var frame=Quaternion.FromToRotation(-relative.Unity.normalized,home.localPosition.normalized);
        if(t>=43)frame=TransferFrame(t);
        else if(t>18)frame=Quaternion.Slerp(frame,LunarFrame(lunar.Unity,t),Ease(18,31));
        starField.localRotation=frame;
        dome.localRotation=frame*Quaternion.Euler(-6,0,-29);
        home.localPosition=frame*(-relative.Unity.normalized)*3100;
        home.localRotation=frame*PlanetFrames.Axis(2,Orbit.Time);
        earth.SetFloat("_Spin",(float)((Orbit.Time*.00000003)%1));
        earth.SetFloat("_NearOrbit",1-Ease(8,21));
        var luna=moons[0];
        luna.gameObject.SetActive(!Mission.Launching || h>160000);
        luna.localPosition=frame*lunar.Unity.normalized*2200;
        luna.localScale=Vector3.one*(2200*Departure.Moon/(float)lunar.Length);
        luna.localRotation=frame*Quaternion.LookRotation(PlanetKernel.Lunar(Orbit.Time).Unity,Vector3.down);
        // A nearby solar relay and another shuttle establish scale at release.
        float push=Max(0,t-1);
        relay.gameObject.SetActive(t<16 && arrival>0);
        relay.localPosition=new Vector3(-15,6+390*(1-arrival),30-1.26f*push*push+110*(1-arrival));
        relay.localRotation=Quaternion.Euler(-9,21+1.1f*t,-18);
        relay.localScale=Vector3.one*(3.2f*arrival);
        escort.gameObject.SetActive(t<24 && arrival>0);
        escort.localPosition=new Vector3(16+push*.6f,6+2*Sin(t*.21f),46+push*2-.46f*push*push+500*(1-arrival));
        escort.localRotation=Quaternion.Euler(-4,6+push,-10+3*Sin(t*.5f));
        escort.localScale=Vector3.one*(4*arrival);
        Vector3 sunlight=frame*(-ship.Unity.normalized);
        // Preserve the authored daylight launch even for a night-time UTC
        // departure. Finish blending to the ephemeris above the atmosphere.
        if(t<5){
            // The apparent horizon climbs 11 degrees during the pitch program.
            float elevation=6.5f+9*Departure.Ease(40,9500,h);
            sunlight=Vector3.Slerp(Aim(-16,-elevation),sunlight,Ease(0,5)).normalized;
        }
        Shader.SetGlobalFloat("_SolarRadius",(float)(695700/ship.Length));
        Shader.SetGlobalVector("_FlightEarth",home.localPosition.normalized);
        Shader.SetGlobalVector("_FlightSun",sunlight);
    }
}
