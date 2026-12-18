using UnityEngine;
using static System.Math;

// Mean IAU axes and prime-meridian terms (NAIF pck00011). Gas giant
// colours are illustrative; a cloud texture is not a longitude measurement.
public static partial class PlanetFrames
{
    static readonly double[,] elements={
        {281.0103,-.0328,61.4155,-.0049,329.5988,6.1385108},
        {272.76,0,67.16,0,160.20,-1.4813688},
        {0,-.641,90,-.557,190.147,360.9856235},
        {317.269202,-.10927547,54.432516,-.05827105,176.049863,350.891982443297},
        {268.056595,-.006499,64.495303,.002413,284.95,870.536},
        {40.589,-.036,83.537,-.004,38.9,810.7939024},
        {257.311,0,-15.175,0,203.81,-501.1600928},
        {299.36,0,43.46,0,249.978,541.1397757}
    };
    public static Vector3 Sun(int i,double seconds)=>-PlanetKernel.Planet(i,seconds).Unity.normalized;
    public static Quaternion Axis(int i,double seconds)
    {
        const double rad=PI/180;
        double d=2019.5+seconds/86400,t=d/36525;
        double ra=(elements[i,0]+elements[i,1]*t)*rad;
        double dec=(elements[i,2]+elements[i,3]*t)*rad;
        double w=(elements[i,4]+elements[i,5]*(d-(i==2?69.184/86400:0)))*rad;
        var terms=periodic[i];
        if(terms!=null)for(int j=0;j<terms.GetLength(0);j++){
            double angle=(terms[j,0]+terms[j,1]*t)*rad;
            ra+=terms[j,2]*Sin(angle)*rad;
            dec+=terms[j,3]*Cos(angle)*rad;
            w+=terms[j,4]*Sin(angle)*rad;
        }
        var pole=new SpaceVector(Cos(ra)*Cos(dec),Sin(ra)*Cos(dec),Sin(dec));
        var node=new SpaceVector(-Sin(ra),Cos(ra),0);
        var prime=node*Cos(w)+pole.Cross(node)*Sin(w);
        return Quaternion.LookRotation(-prime.Unity,pole.Unity);
    }
}

public sealed partial class Voyage
{
    readonly Transform exterior;
    static readonly int[] planetIndex={2,3,4,5,6,7,1,0};
    static readonly float[] polarRatio={.99665f,.994f,.935f,.902f,.977f,.983f,1,1};
    void SkyBodies()
    {
        var ship=Mission.Location;
        var frame=starField.localRotation;
        for(int j=1;j<Stops;j++){
            if(j==3 && !departing)continue;
            var obj=worlds[j];
            int i=planetIndex[j];
            var delta=PlanetKernel.Planet(i,Orbit.Time)-ship;
            bool visible=!Mission.Launching || Mission.Altitude>55000;
            obj.gameObject.SetActive(visible);
            if(!visible)continue;
            float depth=j==3?3370:4800;
            // At subpixel angular sizes a small luminous point preserves
            // the true bearing. Nearby planets use their angular radii.
            float angular=(float)(Radius[j]/delta.Length);
            float r=depth*Mathf.Max(.00074f,angular);
            obj.localPosition=frame*delta.Unity.normalized*depth;
            obj.localRotation=frame*PlanetFrames.Axis(i,Orbit.Time);
            obj.localScale=new Vector3(r,r*polarRatio[j],r);
        }
    }
    void SetAttitude()
    {
        var q=Quaternion.Inverse(Quaternion.Euler(Mission.Attitude));
        exterior.localRotation=q;
        // The observer and each planet see the Sun from different locations.
        // Keep the authored daylight at the launch site through insertion.
        var frame=starField.rotation;
        for(int j=0;j<Stops;j++){
            if(!worlds[j].gameObject.activeSelf)continue;
            Vector3 light=j==0 && departing && Mission.Elapsed<5
                ? q*(Vector3)Shader.GetGlobalVector("_FlightSun")
                : frame*PlanetFrames.Sun(planetIndex[j],Orbit.Time);
            surfaces[j].SetVector("_BodySun",light);
            if(j==3)rings.SetVector("_BodySun",light);
        }
        foreach(var key in lightDirections){
            Vector4 d=Shader.GetGlobalVector(key);
            var v=q*(Vector3)d;
            Shader.SetGlobalVector(key,new Vector4(v.x,v.y,v.z,d.w));
        }
    }
    static readonly string[] lightDirections={"_FlightSun","_FlightEarth","_BounceDir","_CabinSun"};
}
