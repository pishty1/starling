using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

// The cockpit remains fixed in tracking space. All pad geometry is modelled
// in metres, including the independent swinging service bridges.
public sealed partial class Spaceport
{
    public readonly SurfaceStream Stream=new();
    readonly Transform site,sky,carrier;
    readonly Transform[] arms=new Transform[2];
    readonly Material air,metal,vapor;
    readonly Transform steam;
    readonly List<Vector3> vertices=new();
    readonly List<Color> colors=new();
    readonly List<int> triangles=new();
    static readonly Color white=new(.82f,.83f,.8f),steel=new(.25f,.32f,.4f),dark=new(.084f,.115f,.16f),
        red=new(.92f,.22f,.08f),rail=new(1,.63f,.15f),lamp=new(1,.8f,.45f,0),glass=new(.12f,.39f,.54f);
    void Beam(Vector3 a,Vector3 b,float width,Color color,float depth=0)
    {
        Vector3 axis=(b-a).normalized;
        var x=Vector3.Cross(axis,Abs(axis.z)>.96f?Vector3.up:Vector3.forward).normalized*(width*.5f);
        var z=Vector3.Cross(axis,x).normalized*((depth>0?depth:width)*.5f);
        Vector3[] end={-x-z,x-z,x+z,-x+z};
        void Face(Vector3 v,Vector3 w,Vector3 u,Vector3 t)
        {
            int k=vertices.Count;
            vertices.Add(v);vertices.Add(w);vertices.Add(u);vertices.Add(t);
            for(int j=0;j<4;j++)colors.Add(color);
            triangles.Add(k);triangles.Add(k+1);triangles.Add(k+2);
            triangles.Add(k);triangles.Add(k+2);triangles.Add(k+3);
        }
        for(int i=0;i<4;i++){
            int j=(i+1)%4;
            Face(a+end[i],a+end[j],b+end[j],b+end[i]);
        }
        Face(a+end[3],a+end[2],a+end[1],a+end[0]);
        Face(b+end[0],b+end[1],b+end[2],b+end[3]);
    }
    void Box(float x,float y,float z,float w,float h,float d,Color c)=>
        Beam(new(x,y-h*.5f,z),new(x,y+h*.5f,z),w,c,d);
    Mesh Collect(string name)
    {
        var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();vertices.Clear();colors.Clear();triangles.Clear();
        return mesh;
    }
    readonly MeshFilter[] repeat=new MeshFilter[11];
#if UNITY_EDITOR
    Spaceport(){}
    void Complex()
    {
        Box(0,-.6f,0,160,1,180,steel);
        Box(0,3,0,31,6,32,dark);
        Box(0,6,0,32,.42f,33,white);
        for(int i=-1;i<=1;i+=2)
        {
            Tower(13*i,14,i<0?10:8);
            Tower(33*i,74,6);
            for(int j=0;j<16;j++){
                Box(i*9, .02f,20+j*8, .4f,.24f,5,rail);
                Box(i*10,.49f,20+j*8,.4f,1,.4f,lamp);
            }
            for(int j=0;j<6;j++){
                float x=i*(38+10*j),z=115+j*14;
                Box(x,6,z,18,12,16,white);
                Box(x,11,z-8.05f,17,1.6f,.3f,glass);
                Box(x,12,z,19,.4f,17,red);
            }
            for(int j=0;j<4;j++){
                float x=i*(20+j*6),z=49+j*4;
                Box(x,5,z,5,10,5,white);Box(x,8,z,5.12f,1,5.12f,red);
                Box(x,10,z,4,.9f,4,steel);
                Beam(new(x,11,z),new(x,11,z-9),.5f,steel);
            }
            for(int j=0;j<10;j++){
                float x=i*(22+4*j);
                Box(x,1,31,1.1f,2,1.1f,rail);
                Box(x,2,31,1,1,1,lamp);
            }
        }
        // Approach markings and the large 07 on the apron.
        Box(0,.08f,83,17,.14f,130,dark);
        foreach(float x in new[]{-7f,7f})Box(x,.18f,83,.19f,.04f,130,white);
        foreach(float x in new[]{-4f,-1f})Box(x,.18f,29,.6f,.04f,7,white);
        foreach(float z in new[]{25.8f,32.2f})Box(-2.5f,.18f,z,3,.04f,.6f,white);
        Box(2.5f,.18f,32.2f,3.8f,.04f,.6f,white);
        Beam(new(4,.18f,32),new(1,.18f,25.6f),.65f,white,.06f);
    }
#endif
    void Tower(float x,float z,int count)
    {
        for(int j=0;j<count;j++)
        {
            float h=j*5;var c=j%4==2?red:white;
            for(int side=-1;side<=1;side+=2){
                float u=x+side*2,v=z+side*2;
                Box(u,h+2.5f,v,.4f,5,.4f,c);
                Box(u,h+2.5f,z-side*2,.4f,5,.4f,c);
                Beam(new(u,h,z-2),new(x-side*2,h+5,z-2),.19f,steel);
                Beam(new(u,h,z-2),new(u,h+5,z+2),.19f,c);
            }
            Box(x,h,z,5,.32f,5,steel);
            Box(x,h+.98f,z-2.4f,5,.075f,.075f,rail);
            for(int n=-2;n<3;n++)Box(x+n,h+.5f,z-2.4f,.07f,1,.07f,rail);
            Box(x+.8f,h+2.5f,z,.56f,5,.56f,red);
            Box(x-.35f,h+2.5f,z,1.28f,5,1.28f,dark);
            Box(x,h-.24f,z-2.49f,2.4f,.14f,.1f,lamp);
        }
        float top=count*5;
        Box(x,top,z,5.6f,.52f,5.6f,red);
        Box(x,top+4,z,.23f,8,.23f,white);
        Box(x,top+8,z,.51f,.5f,.51f,lamp);
    }
    public Spaceport(Transform parent,Mesh sphere,Texture clouds)
    {
        air=Voyage.Finish("Atmosphere");air.mainTexture=clouds;
        sky=Voyage.Draw("Coastal atmosphere",sphere,air,parent);
        metal=Voyage.Finish("Gantry");
        site=new GameObject("Cape Meridian 07").transform;site.SetParent(parent,false);
        Stream.Part("Launch complex",site,metal,3600);
        Stream.Part("Coast",site,metal,3600);
        Stream.Part("Apron",site,metal,670,true);
        Stream.Part("Pipework",site,metal,175,true);
        carrier=Stream.Part("Crawler",site,metal,390,true);
        metal.enableInstancing=true;
        var beacon=Stream.Part("Floodlight",site,metal,740,true,copies:repeat);
        for(int i=0;i<12;i++){
            var mast=i==0?beacon:Voyage.Draw("Perimeter light",null,metal,site);
            mast.localPosition=new Vector3(i%2==0?-15:15,0,29+18*(i/2));
            if(i!=0)repeat[i-1]=mast.GetComponent<MeshFilter>();
        }

        vapor=Voyage.Finish("Steam");vapor.mainTexture=clouds;
        var uv=new List<Vector2>();
        var random=new System.Random(704);
        float R()=>(float)random.NextDouble();
        for(int n=0;n<88;n++)
        {
            Vector3 seed=new(R(),R(),R());
            int k=vertices.Count;
            for(int j=-1;j<=1;j+=2)for(int i=-1;i<=1;i+=2){vertices.Add(seed);uv.Add(new(i,j));}
            triangles.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
        }
        var particles=new Mesh{vertices=vertices.ToArray(),uv=uv.ToArray(),triangles=triangles.ToArray(),
            bounds=new Bounds(new Vector3(0,14,18),Vector3.one*80)};
        vertices.Clear();triangles.Clear();
        steam=Voyage.Draw("Pad water vapour",particles,vapor,site);
        for(int j=0;j<2;j++)
        {
            int s=j==0?1:-1;
            Box(s*4.5f,0,0,9,.38f,1.55f,steel);
            Box(s*4.5f,1.52f,0,9,.24f,1.55f,red);
            for(int k=0;k<6;k++){
                Beam(new(s*k*1.5f,0,-.68f),new(s*(k+1)*1.5f,1.5f,-.68f),.13f,white);
                Box(s*(k+.5f)*1.5f,-.24f,-.7f,.86f,.11f,.15f,lamp);
            }
            Box(s*8.65f,.65f,0,.98f,2.1f,1.8f,rail);
            Box(s*8.65f,.65f,-.92f,.8f,1.86f,.08f,dark);
            for(int b=0;b<5;b++){
                Beam(new(s*8.32f,-.21f+.33f*b,-.98f),new(s*8.96f,.04f+.33f*b,-.98f),.13f,rail);
            }
            Box(s*8.65f,1.86f,0,.32f,.34f,.32f,lamp);
            ArmDetails(s);
            arms[j]=Voyage.Draw("Service arm",Collect("Service arm"),metal,site);
            arms[j].localPosition=new(-13*s,11,11.5f);
        }
        Hide();
    }
    public void Hide(){site.gameObject.SetActive(false);sky.gameObject.SetActive(false);}
    public void Display(Expedition m)
    {
        float h=m.Altitude,t=m.FlightTime;
        if(!m.Launching || h>=160000){Hide();return;}
        float shift=Departure.Ease(40,18000,h)*11;
        sky.gameObject.SetActive(true);
        sky.localScale=Vector3.one*(h<3000?3600:6);
        sky.localRotation=Quaternion.Euler(-shift,0,0);
        air.SetFloat("_H",h+12);
        float a=Asin(6371/(6371+(12+h)*.001f));
        var center=Quaternion.Inverse(sky.localRotation)*Quaternion.Euler(a*Rad2Deg-11,-7,0)*Vector3.forward;
        air.SetVector("_Limb",new Vector4(center.x,center.y,center.z,Cos(a)));
        steam.gameObject.SetActive((m.Returning || t> -2) && t<4);
        vapor.SetFloat("_Seconds",m.Returning?1+t:t);
        air.SetFloat("_WeatherTime",(float)(m.Epoch%86400));
        site.gameObject.SetActive(h<2800);
        if(h>=2800)return;
        carrier.localPosition=new Vector3(-12,0,48+12*Sin(Time.time*.125f));
        site.localRotation=sky.localRotation;
        site.localPosition=site.localRotation*new Vector3(0,-12-h,0);
        for(int i=0;i<2;i++)arms[i].localRotation=Quaternion.Euler(0,(i==0?-1:1)*92*(m.Returning?1:Departure.Ease(-5,-1,t)),0);
        metal.SetFloat("_Ignite",Departure.Ease(-1.8f,0,t)*(1-Departure.Ease(2,6,t)));
    }
}
