using System;
using System.IO;
using System.Globalization;
using UnityEngine;

public static partial class CabinReview
{
    static float Degrees(Vector3 a,Vector3 b)=>Mathf.Atan2(Vector3.Cross(a,b).magnitude,Vector3.Dot(a,b))*Mathf.Rad2Deg;
    static void CheckFrames()
    {
        int count=0;
        var pole=new float[8];var prime=new float[8];var sun=new float[8];
        var names=new[]{"Mercury","Venus","Earth","Mars","Jupiter","Saturn","Uranus","Neptune"};
        foreach(var line in File.ReadAllLines("Tests/Frames-check.csv")){
            var row=Array.ConvertAll(line.Split(','),x=>double.Parse(x,CultureInfo.InvariantCulture));
            int i=(int)row[0];double t=row[1];
            Vector3 Ref(int at)=>new SpaceVector(row[at],row[at+1],row[at+2]).Unity;
            var axis=PlanetFrames.Axis(i,t);
            pole[i]=Mathf.Max(pole[i],Degrees(axis*Vector3.up,Ref(2)));
            prime[i]=Mathf.Max(prime[i],Degrees(axis*Vector3.back,Ref(5)));
            sun[i]=Mathf.Max(sun[i],Degrees(PlanetFrames.Sun(i,t),Ref(8)));
            count++;
        }
        for(int i=0;i<8;i++)
            Debug.Log($"SPICE {names[i]} | pole {pole[i]:F6} prime {prime[i]:F6} sunlight {sun[i]:F6} deg");
        Expect(count==56 && Mathf.Max(pole)<.001f && Mathf.Max(prime)<.001f && Mathf.Max(sun)<.001f,"SPICE planet frames");
    }
    static void CheckRenderedSky(Voyage v)
    {
        var frame=GameObject.Find("Starlight").transform.rotation;
        int[] ids={2,3,4,5,6,7,1,0};
        float worst=0;
        for(int j=1;j<8;j++){
            var body=GameObject.Find(Voyage.Names[j]).transform;
            var light=(Vector3)body.GetComponent<MeshRenderer>().sharedMaterial.GetVector("_BodySun");
            var target=PlanetKernel.Planet(ids[j],v.Orbit.Time);
            worst=Mathf.Max(worst,Degrees(body.position,(frame*(target-v.Mission.Location).Unity.normalized)));
            worst=Mathf.Max(worst,Degrees(light,frame*(-target.Unity.normalized)));
            worst=Mathf.Max(worst,Degrees(body.up,frame*PlanetFrames.Axis(ids[j],v.Orbit.Time)*Vector3.up));
        }
        Expect(worst<.001f,"Rendered frame mismatch "+worst);
        Debug.Log($"PASS | Rendered planet bearings, poles and shader sunlight within {worst:F6} deg");
    }
}
