using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Model space is metres, with the south pole at the landing site. Scale the
// entire moon, camera offset and every landmark together for far clipping.
public sealed partial class PolarLandscape
{
    public readonly Transform Root;
    readonly Transform fragments;
    public void HideFragments(){fragments.gameObject.SetActive(false);Shader.SetGlobalFloat("_RingVisibility",1);}
    // Schenk 2024 DEM reference ellipsoid, metres. Return the radial excess over the
    // polar axis without subtracting two nearly equal floats near the pad.
    const float Radius=248600,Major=256200,Minor=251400;
    static readonly byte[] relief=Voyage.Read<TextAsset>("Relief").bytes;
    static int HeightAt(int i,int j)
    {
        int p=((i&2047)+2048*Clamp(j,0,1023))*2;
        return (short)(relief[p]|relief[p+1]<<8);
    }
    public static float Survey(float longitude,float latitude)
    {
        float x=Repeat(longitude,1)*2048-.5f;
        float y=Min(2*latitude,(latitude+.5f)/1.5f)*1024-.5f;
        int i=FloorToInt(x),j=FloorToInt(y);
        return Lerp(Lerp(HeightAt(i,j),HeightAt(i+1,j),x-i),Lerp(HeightAt(i,j+1),HeightAt(i+1,j+1),x-i),y-j);
    }
    const float Pad=-430;
    static float Rise(float theta,float angle)
    {
        float u=(angle-SaturnOrbit.SiteYaw*Deg2Rad)/(2*PI);
        float blend=Smooth(650,2600,theta*Radius);
        return Excess(theta,angle)+Lerp(Pad,Survey(u,theta/PI),blend);
    }
    public static float Excess(float theta,float azimuth)
    {
        float lon=azimuth-SaturnOrbit.SiteYaw*Deg2Rad;
        float s=Sin(theta),u=s*Cos(lon),v=s*Sin(lon);
        float k=u*u*(1-Radius*Radius/(Major*Major))+v*v*(1-Radius*Radius/(Minor*Minor));
        float q=Sqrt(1-k);
        return Radius*k/(q*(1+q));
    }
    static float Ground(float x,float z)
    {
        float theta=Asin(Clamp01(Sqrt(x*x+z*z)/Radius));
        float rise=Rise(theta,Atan2(x,z));
        return rise-Pad-2*(Radius+rise)*Pow(Sin(theta*.5f),2)+Height(x,z)*Smooth(16000,3200,theta*Radius)*Lerp(1,.13f,Smooth(2200,5000,theta*Radius));
    }
    readonly Material ice,jet;
    readonly Transform[] crystals=new Transform[3];
    readonly Transform boom,ram,bit,baseJoint,elbow,drill;
    readonly Transform[] collars=new Transform[4];
    readonly Vector3[] targets=new Vector3[3];
    public readonly SurfaceStream Stream=new();
    readonly Transform smallJets,flakes;
    readonly Material frost,wash;
    readonly Transform ejecta;
    readonly Transform[] braces=new Transform[8];
    static float Smooth(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
    static float Noise(float x,float z)=>Mathf.PerlinNoise(x+26.5f,z+15.4f)-.5f;
    static float Fissure(float x)=>31+4*Sin(x*.19f)+2*Sin(x*.49f);
    static float Height(float x,float z)
    {
        float r=Sqrt(x*x+z*z);
        float h=0;
        for(float size=1;size<100000;size*=4.15f)
        {
            float factor=Smooth(.55f,2,r/size);
            if(factor==0)break;
            float n=Noise((x+.26f*z)/size,z/(size*1.84f));
            h+=Min(size,700)*factor*(.41f*n+.17f*(.22f-Abs(n)));
        }
        // Fine fractures below the stereo grid resolution. Their influence
        // fades as the measured terrain takes over outside the landing area.
        float f2=Abs(z+x*.27f-1650-95*Sin(x*.0025f)-32*Sin(x*.011f));
        h+=Smooth(70,0,Abs(f2-155))*39-78*Smooth(140,0,f2);
        float side=Abs(z+.37f*x+28*Sin(x*.012f)-510);
        h+=Smooth(150,520,r)*(36*Smooth(86,0,Abs(side-72))-65*Smooth(62,0,side));
        float wall=Smooth(12,56,Abs(x)-Max(0,-z*.095f));
        float rim=Smooth(60,200,z)*Smooth(700,180,z);
        h+=Max(wall*Smooth(200,50,r),rim)*(14+25*Noise(x*.019f,z*.015f)+10*Noise(x*.063f,z*.076f));
        // The approach corridor must remain below the flare path.
        if(z<0)h=Min(h,Abs(z)*.115f+Abs(x)*.26f);
        float f=Abs(z-Fissure(x));
        h=h*Smooth(7,29,r)+Smooth(4,10,r)*Noise(x,z)*.13f;
        return h-5*Smooth(5,0,f)+1.5f*Smooth(4,0,Abs(f-6));
    }
    static Mesh Crust(int inner)
    {
        const int N=224;int Rows=184+inner;
        var pos=new Vector3[(N+1)*(Rows+1)];
        var uv=new Vector2[pos.Length];var tones=new Color32[pos.Length];var ids=new int[6*Rows*N];
        int k=0;
        for(int i=0;i<=Rows;i++)
        {
            float arc=i<=inner?48f*i/inner:48*Exp(Log(PI*Radius/48)*(i-inner)/(Rows-100));
            float theta=Min(PI,arc/Radius);
            float drop=-2*Pow(Sin(.5f*theta),2);
            for(int j=0;j<=N;j++)
            {
                int a=i*(N+1)+j;
                float angle=2*PI*(j%N)/N;
                float excess=Rise(theta,angle);
                float r=(Radius+excess)*Sin(theta);
                float x=Sin(angle)*r,z=Cos(angle)*r;
                float h=arc<16000?Height(x,z)*Smooth(16000,3200,arc)*Lerp(1,.13f,Smooth(2200,5000,arc)):0;
                pos[a]=new Vector3(x,h+excess-Pad+drop*(Radius+excess),z);
                uv[a]=new Vector2(j/(float)N-SaturnOrbit.SiteYaw/360f,theta/PI);
                float fault=Abs(z-Fissure(x));
                float valley=Smooth(90,0,Abs(z+.37f*x+28*Sin(x*.012f)-510))*Smooth(1800,650,arc);
                float dark=Max(Smooth(6,1,fault)*Smooth(600,200,arc),valley*.84f);
                tones[a]=new Color(Smooth(450,2300,arc),dark,Max(valley,Smooth(12,3,fault)*Smooth(600,200,arc)),1);
                if(i==Rows||j==N)continue;
                int b=a+N+1;
                ids[k++]=a;ids[k++]=b;ids[k++]=a+1;
                ids[k++]=a+1;ids[k++]=b;ids[k++]=b+1;
            }
        }
        var m=new Mesh{name="South polar ice",vertices=pos,uv=uv,colors32=tones,triangles=ids};
        m.RecalculateNormals();
        var normals=m.normals;
        for(int i=0;i<=Rows;i++)
        {
            int a=i*(N+1);
            normals[a]=normals[a+N]=(normals[a]+normals[a+N]).normalized;
        }
        m.normals=normals;return m;
    }
    // Faceted broken slabs, folded ridges and clustered prismatic deposits.
    sealed class Shapes
    {
        readonly List<Vector3> pos=new();
        readonly List<Color32> color=new();
        readonly List<int> ids=new();
        readonly System.Random rng=new(162);
        public float Random()=> (float)rng.NextDouble();
        public void Column(Vector3 p,float width,float height,float lean,Color c,int count=6)
        {
            int start=pos.Count;
            float phi=Random()*6.28f;
            for(int row=0;row<3;row++)for(int i=0;i<count;i++)
            {
                float angle=phi+i*2*PI/count;
                float w=width*(row==2?.19f:row==1?.81f:1)*(1+.22f*Random());
                float y=height*(row==0?-.28f:row==1?.58f+.27f*Random():1);
                pos.Add(p+new Vector3(w*Cos(angle)+lean*y,y,w*Sin(angle)));
                color.Add(c);
                int a=start+row*count+i,b=start+row*count+(i+1)%count;
                if(row<2){ids.Add(a);ids.Add(a+count);ids.Add(b);ids.Add(b);ids.Add(a+count);ids.Add(b+count);}
                else if(i>=1 && i<count-1){ids.Add(start+row*count);ids.Add(b);ids.Add(a);}
            }
        }
        public Mesh Mesh()
        {
            var m=new Mesh();m.SetVertices(pos);m.SetColors(color);m.SetTriangles(ids,0);m.RecalculateNormals();return m;
        }
    }
    static Mesh Debris()
    {
        var s=new Shapes();
        for(int j=0;j<2250;j++)
        {
            float a=6.283f*s.Random(),r=3+Pow(s.Random(),2)*385;
            float x=Sin(a)*r,z=Cos(a)*r;
            if(Abs(x)<5 && z<15)continue;
            float w=(.1f+Pow(s.Random(),3))*r*.051f*Smooth(390,284,r);
            float y=Ground(x,z);
            s.Column(new Vector3(x,y-w*.19f,z),w,w*(.46f+s.Random()*1.35f),-.34f,new Color(0,0,.25f));
        }
        for(int i=0;i<160;i++)
        {
            float x=(s.Random()-.5f)*146,z=Fissure(x)+(i%2==0?6:-6);
            float w=.25f+s.Random()*(Abs(x)<18?.69f:1.45f);
            s.Column(new Vector3(x,Height(x,z)-.55f,z),w,w*(1+1.6f*s.Random()),-.26f,new Color(0,.12f,.85f));
        }
        return s.Mesh();
    }
    // Crossed ribbons have a noisy, time-varying vapour profile. Each tier
    // shares its foot with the same fault through the entire approach.
    Mesh Plumes(bool near)
    {
        var pos=new List<Vector3>();var uv=new List<Vector2>();var ids=new List<int>();var col=new List<Color>();
        var rng=new System.Random(55);
        float R()=>(float)rng.NextDouble();
        void Fan(float x,float z,float height,float radius,float intensity)
        {
            float y=Ground(x,z)-1;
            for(int j=0;j<7;j++)
            {
                int k=pos.Count;
                float phase=R(),tilt=(R()-.54f)*.38f;
                float span=height*(.52f+.56f*R());
                float w=radius*(.35f+.77f*R());
                for(int i=0;i<2;i++)for(int side=-1;side<=1;side+=2)
                {
                    float d=side*w*(i==0?.14f:1);
                    pos.Add(new Vector3(x+d+tilt*i*span,y+span*i,z+Sin(j*.9f)*d+phase*radius*.25f));
                    uv.Add(new Vector2(side,i));
                    col.Add(new Color(phase,intensity,j*.13f));
                }
                ids.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3});
            }
        }
        if(near)
        {
            foreach(float x in new[]{-58,-25,-10,7,18,38,61})Fan(x,Fissure(x),32+R()*52,5+R()*7,1);
            Fan(-92,230,460,112,.52f);Fan(121,310,680,102,.44f);Fan(33,106,92,16,.56f);
        }
        else
        {
            for(int i=-4;i<=4;i++)Fan(i*17330,31000+3200*Sin(i),63000+R()*81000,10000+R()*12000,.28f);
            Fan(-3300,5100,7200,1100,.45f);Fan(2300,1900,4700,740,.36f);
            Fan(-630,510,930,87,.49f);Fan(550,810,1250,215,.47f);
        }
        return new Mesh{vertices=pos.ToArray(),uv=uv.ToArray(),colors=col.ToArray(),triangles=ids.ToArray()};
    }
    static Mesh Spray(bool exhaust=false)
    {
        var points=new List<Vector3>();var data=new List<Vector2>();var ids=new List<int>();
        var random=new System.Random(200);
        float R()=>(float)random.NextDouble();
        for(int j=0;j<1440;j++)
        {
            float x=j%3==0?-10:j%3==1?7:18;
            float z=Fissure(x);
            var p=new Vector3(x+(R()-.5f)*5,26*R(),z-5*R());
            if(exhaust)p=new Vector3(R()*6.283f,R(),R()+(j<172?1:0));
            int k=points.Count;
            for(int y=0;y<2;y++)for(int q=0;q<2;q++){points.Add(p);data.Add(new Vector2(q*2-1,y*2-1));}
            ids.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
        }
        return new Mesh {vertices=points.ToArray(),uv=data.ToArray(),triangles=ids.ToArray(),bounds=new Bounds(new Vector3(0,12,25),Vector3.one*110)};
    }
    public PolarLandscape(Transform parent,Material cabin)
    {
        fragments=RingPass.Build(parent);fragments.gameObject.SetActive(false);
        Root=new GameObject("Enceladus").transform;Root.SetParent(parent,false);
        Root.gameObject.SetActive(false);
        ice=Voyage.Finish("Glacier");
        Stream.Map("Maps/Schenk",ice,"_Survey",2e10f);
        Stream.Map("Maps/Cassini",ice,"_MainTex",2e10f);
        Stream.Map("Maps/PIA06252",ice,"_Noise",1500000);
        Stream.Map("Maps/PIA11113",ice,"_Fracture",1500000);
        jet=Voyage.Finish("Plume");
        var shelf=Voyage.Draw("Cassini ice shelf",Voyage.Read<Mesh>("Sites/Orbit"),ice,Root);
        Stream.Map("Sites/RimeMask",ice,"_RimeMask",1200);
        Stream.Refine(shelf.GetComponent<MeshFilter>(),3200);
        Stream.Part("Ridges",Root,ice,4800);
        Stream.Part("Fault",Root,ice,890);
        for(int i=0;i<4;i++){
            Stream.Part(i==0?"Shards":"Shards"+i,Root,ice,145,true);
            Stream.Part(i==0?"Scree":"Scree"+i,Root,ice,60,true,.55f);
        }
        Voyage.Draw("Cryovolcanic columns",Plumes(false),jet,Root);
        smallJets=Voyage.Draw("Vent spray",Plumes(true),jet,Root);
        wash=Voyage.Finish("Wash");
        ejecta=Voyage.Draw("Retro jet ejecta",Spray(true),wash,Root);
        frost=Voyage.Finish("Spray");
        flakes=Voyage.Draw("Rising ice crystals",Spray(),frost,Root);
        var s=new Shapes();
        for(int i=0;i<3;i++)
        {
            var stones=new Shapes();
            var p=targets[i]=new Vector3((Expedition.Veins[i]-.5f)*11,0,8);
            for(int j=0;j<13;j++)stones.Column(new Vector3(s.Random()-.5f,0,s.Random()-.5f),.19f+.23f*s.Random(),
                .65f+s.Random()*.94f,s.Random()-.5f,new Color(0,.1f,.8f,.2f+i*.23f));
            var t=crystals[i]=Voyage.Draw(Expedition.Minerals[i],stones.Mesh(),ice,Root);
            t.localPosition=p;
        }
        Transform Metal(string name,float r,Color tint,bool sphere=false)
        {
            var go=GameObject.CreatePrimitive(sphere?PrimitiveType.Sphere:PrimitiveType.Cylinder);
            var mesh=Object.Instantiate(go.GetComponent<MeshFilter>().sharedMesh);
            go.SetActive(false);Object.Destroy(go);
            var colors=new Color[mesh.vertexCount];tint.a=.82f;System.Array.Fill(colors,tint);mesh.colors=colors;
            var t=Voyage.Draw(name,mesh,cabin,Root);
            t.localScale=Vector3.one*r;return t;
        }
        var yellow=new Color(1,.56f,.11f);var black=new Color(.13f,.16f,.22f);
        for(int i=0;i<8;i++)braces[i]=Metal("Actuator",i<2?.09f:i==2?.29f:i==3?.19f:i==4?.55f:.16f,i==0||i==3||i==5?Color.white:i==1||i==4?black:yellow);
        boom=Metal("Reach",.23f,yellow);ram=Metal("Slide",.15f,black);
        bit=Metal("Core barrel",.24f,Color.white);baseJoint=Metal("Base",.44f,black,true);
        elbow=Metal("Joint",.39f,yellow,true);drill=Metal("Chuck",.44f,black,true);
        for(int i=0;i<4;i++)collars[i]=Metal("Band",.28f,i%2==0?yellow:black);
    }
    static void Segment(Transform t,Vector3 a,Vector3 b)
    {
        t.localPosition=(a+b)*.5f;t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        float r=t.localScale.x;t.localScale=new Vector3(r,(b-a).magnitude*.5f,r);
    }
    void SampleArm(Expedition m)
    {
        float t=m.Drill;
        float extend=Smooth(0,1,t)-Smooth(3,4,t);
        float pack=Smooth(3.6f,4.34f,t)-Smooth(4.39f,5,t);
        var p=new Vector3((m.Axis-.5f)*11,2.47f-.93f*extend,8);
        Vector3 a=new Vector3(1.45f,.51f,1.12f);
        p=Vector3.Lerp(p,a+new Vector3(-.54f,.48f,.35f),pack);
        var b=Vector3.Lerp(a,p,.54f)+new Vector3(.74f,.72f,0)*(1-pack);
        baseJoint.localPosition=a;elbow.localPosition=b;drill.localPosition=p;
        Segment(boom,a,b);Segment(ram,b,p);Segment(bit,p,p+Vector3.down*.73f);
        var lift=Vector3.up*.16f;
        Segment(braces[0],a+lift,b+lift);
        Segment(braces[1],a-lift,b-lift);
        Segment(braces[2],a,Vector3.Lerp(a,b,.44f));
        Segment(braces[3],b,Vector3.Lerp(b,p,.6f));
        Segment(braces[4],a-Vector3.up*.38f,a+Vector3.up*.32f);
        Segment(braces[5],b+lift,b-lift);
        Segment(braces[6],p,p+lift*1.7f);
        Segment(braces[7],p+lift*1.7f,p+lift*1.7f+Vector3.right*.22f);
        for(int i=0;i<4;i++)Segment(collars[i],p+Vector3.down*(.16f+i*.12f),p+Vector3.down*(.23f+i*.12f));
        for(int i=0;i<3;i++)
        {
            var c=crystals[i];
            c.gameObject.SetActive(!m.Stored(i));
            if(i==m.Sample && t>4.33f)c.gameObject.SetActive(false);
            float pickup=i==m.Sample?Smooth(2.76f,3.18f,t):0;
            c.localPosition=Vector3.Lerp(targets[i],p-Vector3.up*1.2f,pickup);
            c.localScale=Vector3.one*(1-pickup*(.48f+.51f*pack));
        }
    }
    public static Vector3 Centre(float h,out float theta,out float rise,out float distance)
    {
        theta=1.17f*(1-Exp(-h*2.12f/(1.17f*Radius)));
        // A fictional inbound path from below the rings to the south pole.
        float inbound=Smooth(6,0,Log(500000000/h));
        theta*=1-.82f*inbound;
        rise=Rise(theta,0);distance=Radius+rise+h;
        return new Vector3(0,-Cos(theta),Sin(theta))*(distance*.001f);
    }
    public void Display(Expedition m,SaturnOrbit orbit,Transform saturn,Transform dome,Transform stars)
    {
        float t=Mathf.Max(0,m.Clock),h=Expedition.HeightAt(t)+2.65f;
        var centre=Centre(h,out float theta,out float rise,out float distance);
        float angle=Asin((Radius+rise)/distance)*Rad2Deg;
        float pitch=Lerp(90-theta*Rad2Deg-angle*.54f,18-10*Smooth(200,2,h),Smooth(210000,25000,h));

        bool pass=t>0 && t<RingPass.End;
        centre=RingPass.Centre(t,orbit,centre);
        if(pass)h=centre.magnitude*1000-Radius;
        var delta=centre+orbit.ToSaturn;
        // Aim the shuttle at Saturn first, handing over to the moon as
        // it resolves. Only the external scene turns, never the headset.
        float track=Smooth(29,14,t);
        pitch=Lerp(pitch,8-Atan2(delta.y,delta.z)*Rad2Deg,track);
        float scale=Min(1,1100/h);
        Root.localScale=Vector3.one*scale;
        Root.localRotation=Quaternion.Euler(-pitch,(10+8*Smooth(0,19,t))*Smooth(50,20,t),0);
        var offset=new Vector3(0,-h-rise+Pad+distance*2*Pow(Sin(theta*.5f),2),distance*Sin(theta));
        offset.x=-m.Drift;
        if(pass){
            offset=centre*1000+Vector3.up*(Radius+Pad);
            var target=Quaternion.Euler(1,-14,-7)*Quaternion.Inverse(Quaternion.LookRotation(delta,orbit.Planet*Vector3.down));
            Root.localRotation=Quaternion.Slerp(Root.localRotation,target,Smooth(0,8,t)*Smooth(32,23,t));
        }
        float plane=pass?RingPass.Height(t,orbit)*1000:0;
        Shader.SetGlobalFloat("_RingVisibility",pass?Smooth(1,1450,Abs(plane)) : 1);
        bool within=pass && Abs(t-16)<6 && Abs(plane)<1800;
        fragments.gameObject.SetActive(within);
        if(within){
            var axes=Root.localRotation*Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,orbit.Planet*Vector3.up),orbit.Planet*Vector3.up);
            fragments.localRotation=axes*Quaternion.Euler(0,(t-16)*2,0);
            fragments.localPosition=axes*new Vector3(0,-plane,-(t-16)*.9f);
            fragments.localScale=Vector3.one*Smooth(1800,650,Abs(plane));
        }
        var craft=new Vector4(-offset.x,-offset.y,-offset.z,m.Thrust);
        ice.SetVector("_Craft",craft);
        ice.SetFloat("_Scour",m.Surface?1:m.Dust);
        ejecta.gameObject.SetActive(m.Dust>0);
        wash.SetVector("_Craft",craft);
        wash.SetFloat("_Wash",m.Dust);
        Root.localPosition=Root.localRotation*(offset*scale);
        // Camera to the moon's centre, then to Saturn, in a common frame.
        // Render the planet on a distant shell using the exact angular radius.
        var rotation=Root.localRotation;
        float radius=3370*SaturnOrbit.Equator/delta.magnitude;
        saturn.localPosition=rotation*delta.normalized*3370;
        saturn.localRotation=rotation*orbit.Planet;
        saturn.localScale=new Vector3(radius,radius*SaturnOrbit.Pole/SaturnOrbit.Equator,radius);
        stars.localRotation=rotation*orbit.Frame;
        dome.localRotation=stars.localRotation*Quaternion.Euler(-6,0,-29);
        Shader.SetGlobalVector("_FlightSun",rotation*(orbit.ToSun+centre).normalized);
        Shader.SetGlobalVector("_FlightEarth",rotation*(orbit.ToEarth+centre).normalized);
        Shader.SetGlobalFloat("_SolarRadius",695700/(orbit.ToSun+centre).magnitude);
        ice.SetFloat("_Daylight",orbit.Daylight*Mathf.Clamp(1.42e9f/orbit.ToSun.magnitude,.88f,1.12f));
        ice.SetVector("_PolarSun",orbit.Sun);
        jet.SetFloat("_Sunward",Mathf.Clamp01(.55f+orbit.Sun.y)*(.16f+.84f*orbit.Daylight));
        ice.SetFloat("_Altitude",h);jet.SetFloat("_Height",h);
        smallJets.gameObject.SetActive(h<13000);
        for(int j=0;j<3;j++)
        {
            if(!m.Surface){crystals[j].localPosition=targets[j];crystals[j].localScale=Vector3.one;}
            crystals[j].gameObject.SetActive(h<260 && !m.Stored(j));
        }
        flakes.gameObject.SetActive(h<320);
        frost.SetFloat("_Flow",m.Flow);
        jet.SetFloat("_Flow",m.Flow);
        ice.SetVector("_Shadows",new Vector4(m.Stored(0)?0:1,m.Stored(1)?0:1,m.Stored(2)?0:1,0));
        bool show=m.Surface;
        boom.gameObject.SetActive(show);ram.gameObject.SetActive(show);bit.gameObject.SetActive(show);
        baseJoint.gameObject.SetActive(show);elbow.gameObject.SetActive(show);drill.gameObject.SetActive(show);
        foreach(var c in collars)c.gameObject.SetActive(show);
        foreach(var c in braces)c.gameObject.SetActive(show);
        if(show)SampleArm(m);
    }
}
