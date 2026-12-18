using UnityEngine;
using static UnityEngine.Mathf;

// Guided excursion in the Enceladus body frame, kilometres. Match the
// original arrival and rejoin the polar trajectory outside the rings.
public static class RingPass
{
    public const float Mid=16,End=32,Radius=119500;
    public static double Weight(float t)
    {
        double u=(t-Mid)/Mid;
        return u*u*u*u*u*u;
    }
    // Evaluate the small vertical displacement before adding the large
    // planet vector so rounding cannot move nearby fragments between eyes.
    public static float Height(float t,SaturnOrbit orbit){
        float u=(float)Weight(t);
        var end=PolarLandscape.Centre(Expedition.HeightAt(t<Mid?0:End)+2.65f,out _,out _,out _);
        float h=Vector3.Dot(-end-orbit.ToSaturn,orbit.Planet*Vector3.up);
        return (t<Mid?h*u:-Approach*25000*u*(1-u)+h*u*u)+Approach*(Mid-t)*.004f*(1-u);
    }
    public static Vector3 Centre(float t,SaturnOrbit orbit,Vector3 standard)
    {
        if(t<=0 || t>=End)return standard;
        var pole=orbit.Planet*Vector3.up;
        var outwards=Vector3.ProjectOnPlane(-orbit.ToSaturn,pole).normalized;
        // Fix the side of the detour for the entire passage.
        // Match the prograde circular rate at the crossing. The local
        // axes already rotate once per Enceladus revolution.
        double seconds=orbit.Time-MissionTrack.Date(Mid);
        double extra=System.Math.Sqrt(37931187.0/(Radius*(double)Radius*Radius))-2*System.Math.PI/SaturnOrbit.Period;
        float angle=(float)(extra*seconds/(1+seconds*seconds/4000000)*Rad2Deg);
        var radial=Quaternion.AngleAxis(42*Side+angle,pole)*outwards;
        float u=(float)Weight(t);
        var end=PolarLandscape.Centre(Expedition.HeightAt(t<Mid?0:End)+2.65f,out _,out _,out _);
        var edge=-end-orbit.ToSaturn;
        var equator=Vector3.ProjectOnPlane(edge,pole);
        float y=Height(t,orbit);
        var ship=Vector3.Lerp(radial*Radius,equator,u)+pole*y;
        return -orbit.ToSaturn-ship;
    }
    static double solution=double.NaN;
    static float side;
    static float Side {get{if(solution!=MissionTrack.Arrival){solution=MissionTrack.Arrival;side=Choose();}return side;}}
    static float Approach=>Sign(Vector3.Dot(Vector3.up,new SaturnOrbit(MissionTrack.Arrival).Planet*Vector3.up));
    static float Choose(){
        var o=new SaturnOrbit(MissionTrack.Date(Mid));
        return Vector3.Dot(Vector3.Cross(o.Planet*Vector3.up,-o.ToSaturn),o.Sun)>0?1:-1;
    }
    // Close range layer in metres, in the same plane as the distant annulus.
    // A smoothly cleared corridor prevents ice entering either crew position.
    public static Transform Build(Transform parent)
    {
        var rng=new System.Random(612);
        float Rand()=>(float)rng.NextDouble();
        var v=new System.Collections.Generic.List<Vector3>();
        var c=new System.Collections.Generic.List<Color32>();
        var ix=new System.Collections.Generic.List<int>();
        int[] triangles=new int[48];
        for(int i=0;i<8;i++){
            int next=(i+1)%8;
            triangles[i*6]=8;triangles[i*6+1]=next;triangles[i*6+2]=i;
            triangles[i*6+3]=9;triangles[i*6+4]=i;triangles[i*6+5]=next;
        }

        var pts=new Vector3[10];
        for(int j=0;j<2750;j++){
            float a=Rand()*2*PI,d=7+Pow(Rand(),1.38f)*460;
            var p=new Vector3(Cos(a)*d,(Rand()+Rand()-1)*10,Sin(a)*d);
            float r=.055f+Pow(Rand(),4)*Min(d*.055f,2.2f);
            var rot=Quaternion.Euler(360*Rand(),360*Rand(),360*Rand());
            for(int k=0;k<8;k++){
                float q=k*PI/4;
                pts[k]=rot*new Vector3(Cos(q),.42f*(Rand()-.5f),Sin(q)*.74f)*r*(.74f+.46f*Rand());
            }
            pts[8]=rot*new Vector3(.17f,.45f+.42f*Rand(),0)*r;
            pts[9]=rot*new Vector3(-.24f,-.36f-.48f*Rand(),.11f)*r;
            for(int k=0;k<48;k+=3){
                var x=pts[triangles[k]];var y=pts[triangles[k+1]];var z=pts[triangles[k+2]];
                float light=Clamp01(.45f+.56f*Vector3.Dot(Vector3.Cross(y-x,z-x).normalized,new Vector3(-.6f,.72f,-.35f)));
                Color32 color=Color.Lerp(new Color(.18f,.26f,.43f),new Color(1,.95f,.81f),light);
                int n=v.Count;v.Add(p+x);v.Add(p+y);v.Add(p+z);
                c.Add(color);c.Add(color);c.Add(color);ix.Add(n);ix.Add(n+1);ix.Add(n+2);
            }
        }
        var mesh=new Mesh{name="Cassini ice fragments",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(v);mesh.SetColors(c);mesh.SetTriangles(ix,0);
        return Voyage.Draw("Cassini ice fragments",mesh,Voyage.Finish("RingIce"),parent);
    }
}
