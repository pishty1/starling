using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Orrery
{
    // Local plane coordinates in km. Change the radius, never the reach
    // or the physical size of the targets and labels.
    Vector3 centre,region,pressRegion;
    int follow=-1;
    const float aperture=.158f;
    static bool Inside(Vector3 p)=>p.sqrMagnitude<=.16f*.16f;
    void SetZoom(float value)
    {
        zoom=Clamp(value,.5f,64);
        if(zoom<=1){follow=-1;region=Vector3.zero;}
        lastTime=double.NaN;
    }
    public void Magnify(float stops)
    {
        Visible=true;
        if(stops>0 && selection>=0)follow=selection;
        SetZoom(zoom*Pow(2,stops));
    }
    Vector3 Region(Ray local)
    {
        var up=tilt*Vector3.up;
        float d=Vector3.Dot(up,local.direction);
        if(Abs(d)<.05f)return centre;
        var hit=local.GetPoint(-Vector3.Dot(up,local.origin)/d);
        if(!Inside(hit))return centre;
        return centre+Quaternion.AngleAxis(-turn,Vector3.up)*(Quaternion.Inverse(tilt)*hit)*(float)KmPerMetre;
    }
    void Focus(int view,double time)
    {
        centre=region;
        if(follow<0)return;
        if(view<3)centre=PlanetKernel.Planet(follow,time).Plane;
        else centre=follow==8?PlanetKernel.Lunar(time).Plane:
            follow==9?SolarSystem.Position(602,time).Plane:Vector3.zero;
    }
    // Clip a chart segment to the projected volume, including crossings
    // whose two endpoints are outside it.
    void Route(Vector3 a,Vector3 b,float width,Color color)
    {
        var v=b-a;
        float length=v.magnitude;
        if(length<.000001f)return;
        var dir=v/length;
        float t=-Vector3.Dot(a,dir);
        float r=aperture*aperture-(a+dir*t).sqrMagnitude;
        if(r<=0)return;
        float h=Sqrt(r),lo=Max(0,t-h),hi=Min(length,t+h);
        if(hi>lo)Line(a+dir*lo,a+dir*hi,width,color);
    }
    string RadiusLabel(int view)
    {
        if(zoom==1)return Scales[view];
        var ci=System.Globalization.CultureInfo.InvariantCulture;
        double km=ranges[view]/zoom;
        return view<3?(km/SolarSystem.AU).ToString("0.###",ci)+" AU":km.ToString("N0",ci)+" KM";
    }
}
