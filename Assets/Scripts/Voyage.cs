using System.Collections.Generic;
using UnityEngine;

public sealed partial class Voyage
{
    // The flight path runs in radii. Compress interplanetary space, keeping the
    // angular size of each body, with all scenery well beyond binocular range.
    public readonly Expedition Mission=new();
    readonly PolarLandscape landscape;
    readonly Spaceport port;
    readonly Transform dome,starField;
    public SaturnOrbit Orbit {get;private set;}
    bool inOrbit;
    public void BeginMission(bool fromEarth=true)
    {
        if(fromEarth)MissionTrack.LaunchAt(MissionTrack.Now);
        Mission.Begin(fromEarth);Speed=0;Paused=false;jump=Transit=0;Seek(3*Leg);
    }
    public void Tour()
    {
        Mission.Active=false;Speed=1;Paused=false;Seek(3*Leg);
    }
    public const float Leg = 34;
    public const int Stops = 8;
    public const float Period = Leg * Stops;
    public static readonly float[] Rates = { .35f, 1, 3 };
    public static readonly string[] Names = { "EARTH", "MARS", "JUPITER", "SATURN", "URANUS", "NEPTUNE", "VENUS", "MERCURY" };
    static readonly float[] Radius = { 6371, 3390, 71492, 60268, 25362, 24622, 6052, 2439.7f };
    static readonly string[] Maps = { "earth_daymap","mars","jupiter","saturn","uranus","neptune","venus_atmosphere","mercury" };
    static readonly Color[] Air = { new(.17f,.58f,1), new(.83f,.29f,.13f), new(.36f,.27f,.18f),
        new(.45f,.36f,.24f),new(.34f,.82f,.89f),new(.12f,.3f,.84f),new(.99f,.72f,.34f),new(.025f,.02f,.018f) };
    const float Unit = 480;
    readonly Transform[] worlds = new Transform[Stops], moons = new Transform[Stops];
    readonly Transform[] belt = new Transform[24];
    readonly Material[] surfaces=new Material[Stops];
    readonly Material rings;
    readonly Material sky, lamps, cabin, earth, stars;
    public Material Interior=>cabin;
    readonly Transform escort, relay;
    public float TimeOnRoute {get; private set;}
    public int Target {get; private set;}
    public float Altitude {get; private set;}
    public float Progress {get; private set;}
    public int Speed = 1;
    public readonly ShipSystems Ship=new();
    public bool Paused, Dim;
    public float Transit {get; private set;}
    float targetTime, jump;
    public bool Jumping => jump > 0;
    public bool Binary => false;
    public static T Read<T>(string name) where T : Object
    {
        var item=Resources.Load<T>("Flight/"+name);
        return item ? item : throw new System.Exception("Missing Starling asset "+name);
    }
    public static Material Finish(string name) => new Material(Read<Shader>(name));
    static Texture2D Map(string map) => Read<Texture2D>("Maps/2k_"+map);
    public static Transform Draw(string name, Mesh mesh, Material mat, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;
        return go.transform;
    }
    public Voyage(Transform root)
    {
        Shader.SetGlobalFloat("_RingVisibility",1);
        var globe=Globe(false);
        var hull=Finish("Enamel");
        hull.SetFloat("_Outside",1);
        cabin=Finish("Enamel");
        cabin.SetTexture("_Wood",Read<Texture2D>("Maps/wood_table_001_diff_1k"));
        cabin.SetTexture("_Fabric",Read<Texture2D>("Maps/fabric_pattern_05_col_01_1k"));
        cabin.SetTexture("_Leather",Read<Texture2D>("Maps/leather_red_03_coll1_1k"));
        Transform Place(string name,float scale,Material material)
        {
            var go=Object.Instantiate(Read<GameObject>(name),root,false);
            go.name=name;
            var renderer=go.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.localScale=Vector3.one*scale;
            return go.transform;
        }
        Place("Cabin",1,cabin);
        Place("Brow",1,cabin);
        lamps=Finish("Lights");
        Draw("Warm glass",Points(false),lamps,root);
        exterior=new GameObject("Flight reference frame").transform;
        exterior.SetParent(root,false);
        root=exterior;
        escort=Place("Shuttle",4.4f,hull);
        relay=Place("Relay",2.8f,hull);
        for(int i=0;i<belt.Length;i++) belt[i]=Place("Stone",.6f+(i*7%11)*.38f,hull);
        sky=Finish("Sky");
        sky.mainTexture=Read<Texture2D>("Maps/8k_stars_milky_way");
        dome=Draw("Galactic plane",globe,sky,root);
        dome.localRotation=Quaternion.Euler(-6,0,-29);
        dome.localScale=Vector3.one*7000;
        stars=Finish("Lights");
        starField=Draw("Starlight",Points(true),stars,root);
        var stone=Finish("World");
        stone.mainTexture=Map("moon");
        stone.SetVector("_Air",new Color(.07f,.08f,.11f));
        for(int i=0;i<Stops;i++)
        {
            var mat=surfaces[i]=Finish("World");
            mat.mainTexture=Map(Maps[i]);
            mat.SetVector("_Air",Air[i]);
            if(i==0)
            {
                earth=mat;
                mat.SetFloat("_Planet",1);
                mat.SetTexture("_Night",Map("earth_nightmap"));
                mat.SetTexture("_Clouds",Map("earth_clouds"));
            }

            worlds[i]=Draw(Names[i],globe,mat,root);
            moons[i]=Draw(i==0?"Moon":"Satellite "+i,globe,stone,root);
            if(i==3)
            {
                var ring=rings=Finish("Ice");
                ring.mainTexture=Map("saturn_ring_alpha");
                mat.SetFloat("_Planet",2);
                mat.SetTexture("_Rings",ring.mainTexture);
                Draw("Ice rings",Globe(true),ring,worlds[i]);
            }
        }
        earthOrbit.Map("Maps/8k_earth_daymap",earth,"_MainTex",48000000);
        earthOrbit.Map("Maps/8k_earth_clouds",earth,"_Clouds",48000000);
        landscape=new PolarLandscape(root,cabin);
        port=new Spaceport(root,globe,Map("earth_clouds"));
        Seek(0);
    }

    public void Skip(int step)
    {
        if(Jumping) return;
        targetTime=Mathf.Repeat(Target+step,Stops)*Leg;
        jump=.64f;
    }
    public void Advance(float dt)
    {
        if(Mission.Active)
        {
            if(!Paused)
            {
                Mission.Tick(dt,Speed,Ship);
                if(!Mission.Docked && !Mission.Surface)Ship.Advance(dt,Mission.Outbound?0:3,1);
            }
            Seek(3*Leg);UpdateCabin();return;
        }
        if(Jumping)
        {
            var before=jump;
            jump=Mathf.Max(0,jump-dt);
            if(before>.32f && jump<=.32f) Seek(targetTime);
        }
        else if(!Paused)
        {
            Seek(Mathf.Repeat(TimeOnRoute+dt*Rates[Speed]*Ship.Pace,Period));
            Ship.Advance(dt,Target,Speed);
        }
        Transit=Mathf.SmoothStep(0,1,1-Mathf.Abs(jump/.32f-1));
        UpdateCabin();
    }
    public void Follow(float time,int speed,bool paused,float cover)
    {
        float gap=Mathf.Repeat(time-TimeOnRoute+Period*.5f,Period)-Period*.5f;
        Seek(Mathf.Abs(gap)>1 || paused?time:TimeOnRoute+gap*.4f);
        Speed=speed;Paused=paused;jump=0;Transit=cover;
    }
    public void Coast(float dt)
    {
        if(Mission.Active)
        {
            if(!Paused && !Mission.Waiting && !Mission.Passage)Mission.Tick(dt,Speed,Ship);
            Seek(3*Leg);
        }
        else if(!Paused && Transit==0)Seek(TimeOnRoute+dt*Rates[Speed]*Ship.Pace);
        UpdateCabin();
    }
    void UpdateCabin()
    {
        lamps.SetFloat("_Power",Dim?.12f:1);
        cabin.SetFloat("_Lamp",(Dim?.21f:1)*(Mission.Passage?Mathf.Lerp(.58f,1,Mission.Output):1));
    }

    // Solid angle drives reflected light. Use the rendered bearing so
    // highlights follow the windows even during cinematic attitude changes.
    void WindowLight()
    {
        Vector3 sun=Shader.GetGlobalVector("_FlightSun");
        var globe=worlds[departing&&!Mission.Interplanetary?0:3];
        var dir=globe.localPosition.normalized;
        float r=Mathf.Clamp01(globe.localScale.x/globe.localPosition.magnitude);
        float visible=.5f-.5f*Vector3.Dot(dir,sun);
        float day=departing?1:Orbit.Daylight;
        Vector3 blue=new(.16f,.47f,.94f),amber=new(1,.65f,.31f);
        Vector3 light=(departing&&!Mission.Interplanetary?blue:amber)*((.28f+.72f*visible)*r*.77f);
        if(!departing){
            float ice=252/(252+Mission.Altitude*.001f);
            float horizon=Vector3.Dot(sun,landscape.Root.localRotation*Vector3.up);
            day*=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.08f,.08f,horizon+Mathf.Sqrt(1-ice*ice)));
            light+=new Vector3(.38f,.76f,1)*ice*(.16f+.53f*day);
            light+=new Vector3(.015f,.15f,.22f)*(1-Departure.Ease(0,120,Mission.Altitude))*(.52f+.48f*Mission.Flow);
            dir=Vector3.Slerp(dir,landscape.Root.localRotation*Vector3.down,ice);
        }else if(!Mission.Interplanetary){
            if(Mission.Launching)light+=new Vector3(1,.35f,.09f)*Departure.Ease(-2,0,Mission.FlightTime)*(1-Departure.Ease(1,5,Mission.FlightTime))*.54f;
            float moon=moons[0].localScale.x/moons[0].localPosition.magnitude;
            light+=new Vector3(.58f,.62f,.76f)*moon*.5f;
            dir=Vector3.Slerp(dir,moons[0].localPosition.normalized,moon/(r+moon+.0001f));
        }
        float exposure=Mathf.Clamp01(Shader.GetGlobalFloat("_SolarRadius")/.00465f);
        Shader.SetGlobalVector("_CabinSun",new Vector4(sun.x,sun.y,sun.z,day*(.16f+.29f*exposure)));
        Shader.SetGlobalVector("_BounceDir",dir);
        Shader.SetGlobalVector("_PlanetGlow",light);
    }

    static float Phase(float t,int stop) => Mathf.Repeat(t/Leg-stop+Stops/2f,Stops)-Stops/2f;
    public void Seek(float time)
    {
        StreamSites();
        TimeOnRoute=Mathf.Repeat(time,Period);
        if(inOrbit!=Mission.Active || departing!=Mission.Outbound)
        {
            departing=Mission.Outbound;
            if(!departing){port.Hide();stars.SetFloat("_Power",1);}
            stars.SetFloat("_Transit",0);
            // Use the arrival star frame from launch so there is no artificial
            // head rotation during the transfer.
            if(departing)landscape.Display(Mission,new SaturnOrbit(MissionTrack.Arrival),worlds[3],dome,starField);
            worlds[0].gameObject.SetActive(departing);
            moons[0].gameObject.SetActive(departing);
            escort.gameObject.SetActive(!Mission.Active || departing);
            relay.gameObject.SetActive(!Mission.Active || departing);
            landscape.Root.gameObject.SetActive(Mission.Active && !departing);
            worlds[3].gameObject.SetActive(Mission.Active && !departing);
        }
        if(inOrbit!=Mission.Active)
        {
            inOrbit=Mission.Active;
            if(!inOrbit)
            {
                landscape.HideFragments();
                Shader.SetGlobalVector("_FlightSun",Vector4.zero);
                foreach(var surface in surfaces)surface.SetVector("_BodySun",Vector4.zero);
                rings.SetVector("_BodySun",Vector4.zero);
                Shader.SetGlobalVector("_CabinSun",Vector4.zero);Shader.SetGlobalVector("_PlanetGlow",Vector4.zero);
                dome.localRotation=Quaternion.Euler(-6,0,-29);
                starField.localRotation=Quaternion.identity;
            }

            foreach(var rock in belt)rock.gameObject.SetActive(false);
            for(int j=1;j<Stops;j++)
            {
                worlds[j].gameObject.SetActive(j==3 && inOrbit && !departing);
                moons[j].gameObject.SetActive(false);
            }
        }
        if(inOrbit)
        {
            Target=3;Progress=Mission.Clock/Expedition.Land;Altitude=Mission.Altitude*.001f;
            sky.SetFloat("_Binary",0);sky.SetFloat("_Jump",0);stars.SetFloat("_Jump",0);
            Orbit=Mission.Orbit;
            if(departing)DisplayDeparture();
            else landscape.Display(Mission,Orbit,worlds[3],dome,starField);
            SkyBodies();WindowLight();SetAttitude();return;
        }
        exterior.localRotation=Quaternion.identity;
        float legs=TimeOnRoute/Leg;
        Target=(int)Mathf.Floor(legs+.51f)%Stops;
        Progress=Phase(TimeOnRoute,Target)+.51f;
        earth.SetFloat("_Spin",legs*.016f);earth.SetFloat("_NearOrbit",0);
        sky.SetFloat("_Binary",0);sky.SetFloat("_Jump",0);stars.SetFloat("_Jump",0);
        double now=MissionTrack.Now;
        for(int i=0;i<Stops;i++)
        {
            float u=Phase(TimeOnRoute,i);
            bool shown=Mathf.Abs(u)<1.45f;
            {
                worlds[i].gameObject.SetActive(shown);
                moons[i].gameObject.SetActive(shown && i<6);
            }
            if(!shown)continue;
            float side=i%2==0?-1:1;
            float z=(i==3?4.34f:3.48f)-5.85f*u+32*Mathf.Pow(Mathf.Max(0,-u),3)-46*Mathf.Pow(Mathf.Max(0,u-.55f),3);
            var p=new Vector3(side*(i==3?1.56f:1.35f),i==3?.25f:.27f+.16f*Mathf.Sin(i*4),z);
            if(i==Target) Altitude=(p.magnitude-1)*Radius[i];
            // Ease distant objects below a pixel before recycling them.
            float scale=Mathf.Min(Unit,4300/p.magnitude);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,1.45f,Mathf.Abs(u)));
            worlds[i].localPosition=p*scale;
            worlds[i].localScale=new Vector3(1,polarRatio[i],1)*(scale*fade);
            worlds[i].localRotation=PlanetFrames.Axis(planetIndex[i],now);
            float a=.21f+u*.43f;
            var satellite=new Vector3(-side*2.24f*Mathf.Cos(a),.65f+.42f*Mathf.Sin(a+i),.68f+Mathf.Sin(a));
            moons[i].localPosition=(p+satellite)*scale;
            moons[i].localScale=Vector3.one*(scale*fade*(i==0?.2727f:.098f+.026f*i));
            moons[i].localRotation=Quaternion.Euler(0,29*u+60*i,15);
        }
        float angle=legs*Mathf.PI;
        escort.localPosition=new Vector3(12*Mathf.Cos(angle),.6f+3.5f*Mathf.Sin(angle*2),36+7*Mathf.Sin(angle*3));
        escort.localRotation=Quaternion.Euler(5+6*Mathf.Sin(angle*2),-24*Mathf.Sin(angle+.6f),-12*Mathf.Cos(angle*3));
        float pass=Mathf.Repeat(legs+.26f,1);
        relay.localPosition=new Vector3(-16,11,108-pass*198);
        relay.localRotation=Quaternion.Euler(14,legs*60,-29);
        relay.localScale=Vector3.one*2.8f*Mathf.SmoothStep(0,1,Mathf.Clamp01(7*Mathf.Min(pass,1-pass)));
        for(int i=0;i<belt.Length;i++)
        {
            float u=Phase(TimeOnRoute,i%2==0?2:5);
            float offset=u+.50f-(i*11%23)*.022f;
            var rock=belt[i];
            bool visible=Mathf.Abs(offset)<.68f;
            if(rock.gameObject.activeSelf!=visible) rock.gameObject.SetActive(visible);
            if(!visible)continue;
            float r=16+i*17%33;
            rock.localPosition=new Vector3(r*Mathf.Cos(2.4f*i),r*.74f*Mathf.Sin(2.4f*i),-offset*260);
            rock.localRotation=Quaternion.Euler(i*34,u*95,37*i+u*40);
            rock.localScale=Vector3.one*((.85f+i*7%11*.36f)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.68f,.41f,Mathf.Abs(offset))));
        }
    }

    static Mesh Globe(bool ring)
    {
        const int slices=160;
        int rows=ring?1:80;
        var xyz=new Vector3[(slices+1)*(rows+1)];
        var uv=new Vector2[xyz.Length];
        var indices=new int[rows*slices*6];
        int k=0;
        for(int j=0;j<=rows;j++) for(int i=0;i<=slices;i++)
        {
            float u=i/(float)slices, v=j/(float)rows;
            float lon=(u-.5f)*2*Mathf.PI, lat=(v-.5f)*Mathf.PI;
            float r=ring?1.13f+1.19f*v:Mathf.Cos(lat);
            int a=j*(slices+1)+i,b=a+slices+1;
            xyz[a]=new Vector3(r*Mathf.Sin(lon),ring?0:Mathf.Sin(lat),-r*Mathf.Cos(lon));
            uv[a]=ring?new Vector2(v,.5f):new Vector2(u,v);
            if(j==rows || i==slices)continue;
            indices[k++]=a;indices[k++]=b;indices[k++]=a+1;
            indices[k++]=a+1;indices[k++]=b;indices[k++]=b+1;
        }
        return new Mesh {name=ring?"Ring system":"Sphere",vertices=xyz,uv=uv,triangles=indices};
    }

    static Mesh Points(bool space)
    {
        var verts=new List<Vector3>(); var indices=new List<int>();
        var colors=new List<Color>(); var uv=new List<Vector2>();
        void Glow(Vector3 p,float r,Color c)
        {
            var x=Vector3.Cross(p.normalized,Vector3.up).normalized;
            var y=Vector3.Cross(x,p.normalized);
            int k=verts.Count;
            for(int j=-1;j<=1;j+=2)for(int i=-1;i<=1;i+=2)
            {
                verts.Add(p+r*(i*x+j*y));
                colors.Add(c);
                uv.Add(new Vector2(i,j));
            }
            indices.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
        }
        if(space)
        {
            using var stars=new System.IO.BinaryReader(new System.IO.MemoryStream(Read<TextAsset>("BrightStars").bytes));
            while(stars.BaseStream.Position<stars.BaseStream.Length)
            {
                var direction=new Vector3(stars.ReadSingle(),stars.ReadSingle(),stars.ReadSingle());
                float mag=stars.ReadSingle(),ci=stars.ReadSingle();
                float bright=Mathf.Clamp01((6.5f-mag)/6);
                var c=Color.Lerp(new Color(.58f,.74f,1),new Color(1,.71f,.46f),(ci+.25f)/1.9f);
                c=Color.Lerp(Color.white,c,.72f)*(.33f+.72f*bright);
                c.a=1;
                Glow(direction*6000,9+bright*bright*30,c);
            }
        }
        else for(int j=-7;j<=7;++j)
        {
            float a=j*.193f,s=Mathf.Sin(a);
            var fixture=new Vector3(1.172f*s,.55f-.164f*s*s,.45f+.574f*Mathf.Cos(a));
            Glow(fixture,.161f,new Color(.49f,.23f,.086f,0));
        }
        return new Mesh { name="Glints",vertices=verts.ToArray(),uv=uv.ToArray(),colors=colors.ToArray(),triangles=indices.ToArray() };
    }
}
