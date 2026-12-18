using UnityEngine;
using System.Collections.Generic;

// The same local coordinates drive the lettering, illumination, touch and aim tests.
public enum CrewSeat { Flight, Systems }

public sealed partial class Helm
{
    public enum Key { None, Back, Next, Hold, Drift, Cruise, Fast, Light, Audio, Hands, Plot, Swap, Visor, Defrost }
    const float Pixel=.000875f;
    public CrewSeat Seat {get; private set;}
    readonly Transform[] anchors=new Transform[2], displays=new Transform[2];
    readonly Mesh[] meshes=new Mesh[2];
    public Transform Surface => displays[(int)Seat];
    public Transform OtherSeat => anchors[1-(int)Seat];
    public Transform Anchor => anchors[(int)Seat];
    public bool SwapRequested {get; private set;}
    public readonly Voyage Trip;
    public readonly CrewLink Link=new();
    readonly AudioSource chord,beat;
    readonly LanderSound lander;
    readonly CabinComputer computer;
    public readonly Orrery Map;
    public bool Help {get; private set;}
    public bool Muted {get; private set;}
    public string Reading="SHOW A HAND";
    public readonly Vector2[] Pointer={ Away, Away };
    public static readonly Vector2 Away=new(-1000,-1000);
    static readonly Color Ink=C(0x06050D), Peach=C(0xFF9F6A), Gold=C(0xFFBD60), Ice=C(0x9EBAFF),
        Lilac=C(0xC4A2FA), Rose=C(0xFF826C), White=C(0xFFF5D8), Navy=C(0x42345F);
    static Color C(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    // A 960 x 400 layout in each crew member's own seat space.
    static readonly Rect[] Areas={
        new(), new(26,329,88,49),new(119,329,88,49),new(212,329,88,49),
        new(346,329,88,49),new(439,329,88,49),new(532,329,88,49),
        new(852,273,88,49),new(666,329,134,49),new(806,329,134,49),
        new(330,6,300,180),new(349,256,263,59),new(666,273,82,49),new(753,273,94,49)
    };
    static readonly Vector2[] Stops={new(68,157),new(144,103),new(252,103),
        new(335,138),new(449,92),new(542,92),new(503,162),new(397,164)};
    readonly Vector2[] hits={Away,Away};
    readonly float[] pulses={-1,-1};
    bool activeStation;
    float depth;
    readonly List<Vector3> points=new(1500);
    readonly List<Color32> colors=new(1500);
    readonly List<Vector2> uv=new(1500);
    readonly List<int> indices=new(3200);
    readonly int[] widths;
    readonly AudioSource tap;
    readonly AudioSource air;
    Key pressed;
    float until, cooldown;
    readonly float[] cabinCooldown=new float[Areas.Length];

    public Helm(Voyage trip,Transform parent)
    {
        Trip=trip;
        Cabin=new CabinAtmosphere(parent);
        computer=new CabinComputer(parent.gameObject);
        lander=new LanderSound(parent.gameObject);
        var screen=Voyage.Finish("Screen");
        screen.mainTexture=Voyage.Read<Texture2D>("Helm");
        widths=System.Array.ConvertAll(Voyage.Read<TextAsset>("Typeset").text.Split(','),int.Parse);
        Map=new Orrery(parent,screen,widths);
        for(int i=0;i<2;++i)
        {
            MountDisplay(i,parent,screen);
            string job=((CrewSeat)i).ToString();
            var anchor=anchors[i]=new GameObject(job+" seat").transform;
            anchor.SetParent(parent,false);
            anchor.localPosition=Vector3.right*(i-.5f);
            var mesh=meshes[i]=new Mesh {name=job+" instruments"};
            mesh.MarkDynamic();
            var surface=displays[i]=Voyage.Draw(job+" glass",mesh,screen,anchor);
            keys[i]=Actuator(i,false);levers[i]=Actuator(i,true);
            surface.localRotation=Quaternion.Euler(32,0,0);
            surface.localPosition=new Vector3(0,-.332f,.516f)-surface.localRotation*Vector3.forward*.0275f;
        }
        air=parent.gameObject.AddComponent<AudioSource>();
        air.clip=Voyage.Read<AudioClip>("CabinAir");
        air.volume=.4f; air.loop=true; air.Play();
        // Two continuous tones resolve to a clean fifth as the crew tunes the ship.
        var samples=new float[24000];
        for(int j=0;j<samples.Length;j++)samples[j]=Mathf.Sin(2*Mathf.PI*110*j/samples.Length);
        var voice=AudioClip.Create("Drive resonance",samples.Length,1,24000,false);
        voice.SetData(samples,0);
        AudioSource Loop(float pitch)
        {
            var src=parent.gameObject.AddComponent<AudioSource>();
            src.clip=voice;src.loop=true;src.volume=0;src.pitch=pitch;src.Play();
            return src;
        }
        chord=Loop(1.5f);beat=Loop(1);
        tap=parent.gameObject.AddComponent<AudioSource>();
        tap.clip=Voyage.Read<AudioClip>("Touch"); tap.volume=.19f;
    }
    public void TakeSeat(CrewSeat seat)
    {
        CloseTuner();
        Seat=seat;
        Pointer[0]=Pointer[1]=Away;
        pulses[0]=pulses[1]=-1;
        pressed=Key.None;
        Help=SwapRequested=false;
    }
    public Key At(Vector2 p)
    {
        if(Help && p.x>=650 && p.y<326)return Key.None;
        for(int i=1;i<Areas.Length;i++) if(Areas[i].Contains(p) && ((Key)i!=Key.Swap || (Help && !Link.Busy)))return (Key)i;
        return Key.None;
    }
    public static Vector2 Project(Vector3 local) => new(480+local.x/Pixel,200-local.y/Pixel);
    public static Vector3 Local(Vector2 point,float depth=0) => new((point.x-480)*Pixel,(200-point.y)*Pixel,depth);
    public static Vector3 Center(Key k,float depth=0) => Local(Areas[(int)k].center,depth);
    public static bool Pane(Vector2 p)=>p.x>=0 && p.x<960 && p.y>=0 && p.y<400 &&
        p.x%320>=10 && p.x%320<=310 && Mathf.Abs(Mathf.Abs(p.y-200)-104)<=90;
    public void Touch(int hand,Vector2 point)
    {
        if(!Pane(point))return;
        hits[hand]=point;
        pulses[hand]=Time.unscaledTime;
        if(SwapRequested || Trip.Jumping)return;
        if(Help && !Trip.Mission.Active && Face.Contains(point) && point.y>=115 && !Link.Guest)
        {
            Trip.BeginMission();Help=false;return;
        }
        if(Help && CrewTouch(point))return;
        if(MissionPanel && SolarTouch(hand,point))return;
        if(MissionPanel && Face.Contains(point) && point.y<43){
            computer.Say(CabinComputer.Cue(Trip.Mission),Muted);return;
        }
        if(MissionPanel && OrbitButton.Contains(point))
        {
            var mission=Trip.Mission;
            if(!mission.Outbound && mission.Waiting && mission.Drill==0 && !Link.Guest)
            {
                mission.Accelerated=!mission.Accelerated;
                Sound(mission.Accelerated?1.4f:1);
            }
            return;
        }
        if(FieldTouch(hand,point))return;
        if(SurveyTouch(hand,point))return;
        if(!InstrumentTouch(hand,point))Press(At(point));
    }
    public Vector2 Aim(Ray ray)
    {
        var d=Surface.InverseTransformDirection(ray.direction);
        var p=Surface.InverseTransformPoint(ray.origin);
        if(d.z<.15f || p.z>0)return Away;
        return Project(p-d*(p.z/d.z));
    }
    public bool Press(Key key)
    {
        if((Link.Guest && key>=Key.Back && key<=Key.Fast && !(key==Key.Next && Trip.Mission.Active)) || (Link.Busy && key==Key.Swap))return false;
        bool cabin=key==Key.Visor || key==Key.Defrost || key==Key.Light;
        ref float debounce=ref (cabin ? ref cabinCooldown[(int)key] : ref cooldown);
        if(key==Key.None || key==Key.Plot || Time.unscaledTime<debounce || Trip.Jumping) return false;
        pressed=key;
        debounce=Time.unscaledTime+.175f;
        until=Time.unscaledTime+.27f;
        switch(key)
        {
            case Key.Back when Trip.Mission.Active:
                if(exitUntil>Time.unscaledTime){Trip.Tour();exitUntil=0;CloseTuner();}
                else exitUntil=Time.unscaledTime+2.4f;
                break;
            case Key.Next when Trip.Mission.Active:
                instruments=MissionPanel;Help=false;CloseTuner();break;
            case Key.Back: Trip.Skip(-1);break;
            case Key.Next: Trip.Skip(1);break;
            case Key.Hold: Trip.Paused=!Trip.Paused;break;
            case Key.Visor: Cabin.ToggleVisor(Muted);break;
            case Key.Defrost: Cabin.Heater=!Cabin.Heater;break;
            case Key.Light: Trip.Dim=!Trip.Dim;break;
            case Key.Audio: Muted=!Muted; air.mute=chord.mute=beat.mute=Muted;break;
            case Key.Hands: CloseTuner();entering=false;Help=!Help;break;
            case Key.Swap: SwapRequested=true;break;
            default: Trip.Speed=key-Key.Drift; Trip.Paused=false;if(Trip.Speed==0)Trip.Mission.Accelerated=false;break;
        }
        tap.pitch=.91f+.047f*(int)key;
        if(!Muted)tap.Play();
        return true;
    }
    public void Resonance(float dt)
    {
        MoveCabin(dt);
        computer.Update(Trip.Mission,Muted,Trip.Paused);
        lander.Mix(Trip.Mission,dt,Muted || Trip.Paused);
        float quality=Ship.Efficiency;
        float u=1-Mathf.Exp(-dt*4);
        chord.volume=Mathf.Lerp(chord.volume,Muted?0:.028f*quality,u);
        beat.volume=Mathf.Lerp(beat.volume,Muted?0:.037f,u);
        beat.pitch=Mathf.Lerp(beat.pitch,1+.042f*(1-quality),u);
        chord.pitch=Mathf.Lerp(chord.pitch,1.5f-.05f*(1-quality),u);
    }
    public void Paint()
    {
        SynchronizeSurvey();SetControls();
        if(!MissionPanel)solarOpen=false;
        Map.Display(Trip,Seat);
        for(int i=0;i<2;i++)
        {
            activeStation=(int)Seat==i;
            PaintStation(meshes[i],i==0);
            Overhead(i);
        }
    }
    void PaintStation(Mesh mesh,bool flight)
    {
        points.Clear(); colors.Clear(); uv.Clear(); indices.Clear();
        for(int i=0;i<6;++i)
        {
            int j=i+(flight?0:6);
            float x=i%3*320+10,y=i<3?6:214;
            Patch(x,y,300,180,j%3*672+12,j/3*384+12-1536,600,360,Color.white);
        }
        float time=Time.unscaledTime;
        int target=Trip.Target;
        if(flight)
        {
            if(Trip.Mission.Active)
            {
                Box(156,39,146,111,Ink);
                Text("TARGET",166,53,14,Ice);
                Text(Trip.Mission.Outbound?Trip.Mission.Reference:"ENCELADUS",166,81,20,White);
                Text("CLEARANCE",166,114,14,Ice);
            }
            else Text(Voyage.Names[target],166,82,28,White);
            Text(Trip.Mission.Active?Trip.Mission.Height:Trip.Altitude.ToString("N0",System.Globalization.CultureInfo.InvariantCulture),166,140,22,Gold);
            var marker=Stops[target]*.5f+new Vector2(10,214);
            Ring(marker,11,2,White);
            Text(Trip.Binary?"LUMEN":"SOL",35,317,15,Ice);
            Text(Trip.Mission.Outbound?"EARTH":Trip.Mission.Active?"ICE":Voyage.Names[target],298,317,16,White,false,true);
            Box(102,315,99,4,Navy);
            Box(102,315,99*Trip.Progress,4,Ice);
            int power=Trip.Paused?0:7+9*Trip.Speed;
            for(int n=0;n<power;n++)
            {
                float h=9.5f+32.5f*n/26;
                Box(353.5f+n*6,296-h,4.5f,h,n<10?Ice:n<19?Lilac:Rose);
            }
            Text(Trip.Paused?"HOLD":Trip.Speed==0?"0.35X":Trip.Speed==1?"1.0X":"3.0X",567,267,28,Gold,true);
            Text(Trip.Paused || Trip.Mission.Waiting?"STANDBY":Trip.Jumping?"TRANSIT":"AUTOPILOT",615,316,15,White,false,true);
            float t=Trip.TimeOnRoute*1.1f;
            for(int j=1;j<=25;j++)
                Box(739+Mathf.Cos(t)*j*2.3f,106+Mathf.Sin(t)*j*2.3f,2,2,Ice);
        }
        else
        {
            float x=356+Mathf.Repeat(time*.24f,1)*256;
            Box(x,98,1.3f,62,Ice);
            Box(674+Mathf.Repeat(time*.16f,1)*260,43,1,74,Gold);
        }
        Readings(flight);
        var crew=Link.RemotePose;
        int shown=activeStation?Selected:crew.Fresh?crew.Instrument:-1;
        if(Trip.Mission.Active && (activeStation?MissionPanel:shown<0)){
            if(solarOpen && activeStation)SolarGlass();
            else if(Trip.Mission.Passage){PassageGlass();SolarKey();}
            else {SurveyGlass(flight);OrbitGlass();SolarKey();}
        }
        if(shown>=0)Tuner(shown);
        if(activeStation && Help)
        {
            CrewPage();
            Box(330,6,300,180,Ink);
            Text("TOUCH OR AIM + PINCH",480,30,19,Gold,true);
            Text("AIM AT TOP CENTRE",480,61,15,White,true);
            Text("THUMBS CHANGE TIME LAPSE",480,83,14,Lilac,true);
            Text("RAISE A PALM TO HOLD",480,105,14,Lilac,true);
            if(!Trip.Mission.Active && !Link.Guest)SoftKey(new Rect(343,120,274,56),"ENCELADUS MISSION",Ice,17);
            else Text(Reading,480,148,19,Ice,true);
            Box(330,214,300,112,Ink);
            Text(flight?"FLIGHT SEAT":"SYSTEMS SEAT",480,236,17,White,true);
            if(!Link.Busy)Button(Key.Swap,flight?"MOVE TO SYSTEMS":"MOVE TO FLIGHT",Lilac);
            else Text(Link.Paired?"CREW LINKED":"PAIR IN PROGRESS",480,284,18,Mint,true);
        }
        Button(Key.Back,Trip.Mission.Active?(exitUntil>time?"EXIT?":"TOUR"):"PREV",Peach);
        Button(Key.Next,Trip.Mission.Active?(MissionPanel?"SHIP":"TASK"):"NEXT",Gold);
        Button(Key.Hold,Trip.Paused?"RESUME":"HOLD",Trip.Paused?Ice:Rose);
        if(!activeStation || !Help)CabinCommands();
        Button(Key.Audio,Muted?"UNMUTE":"MUTE",Lilac);
        Button(Key.Hands,activeStation && Help?"BACK":"HANDS",Gold);
        for(int i=0;i<3;i++)
        {
            bool active=i==Trip.Speed;
            Button(Key.Drift+i,Trip.Mission.Active?(i==0?"1X":i==1?"LAPSE":"FAST"):(i==0?"DRIFT":i==1?"CRUISE":"FAST"),active?Gold:Navy,!active);
        }
        if(activeStation || crew.Fresh)for(int i=0;i<2;i++)
        {
            float age=(time-pulses[i])/.36f;
            if(activeStation && age>=0 && age<1) Ring(hits[i],8+age*31,3-age*2,new Color(1,.95f,.76f,1-age));
            var p=activeStation?Pointer[i]:crew.Pointer[i];
            if(!Pane(p))continue;
            Round(p.x-7,p.y-7,14,14,7,Ink);
            Round(p.x-4,p.y-4,8,8,4,Color.white);
            Ring(p,12,1.7f,Ice);
        }
        CabinStrip(flight);
        mesh.Clear();
        mesh.SetVertices(points); mesh.SetUVs(0,uv); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
    }
    void Ring(Vector2 p,float r,float w,Color color)
    {
        for(int j=0;j<=32;++j)
        {
            float angle=j*Mathf.PI/16;
            float x=Mathf.Cos(angle),y=Mathf.Sin(angle);
            int n=points.Count;
            Point(p.x+x*r,p.y+y*r,color);
            Point(p.x+x*(r+w),p.y+y*(r+w),color);
            if(j==0)continue;
            Tri(n-2,n-1,n);Tri(n-1,n+1,n);
        }
    }
    void Button(Key k,string label,Color c,bool pale=false)
    {
        var a=Areas[(int)k];
        bool hot=activeStation && (At(Pointer[0])==k || At(Pointer[1])==k);
        bool hit=activeStation && pressed==k && Time.unscaledTime<until;
        bool readOnly=Link.Guest && activeStation && k>=Key.Back && k<=Key.Fast && !(k==Key.Next && Trip.Mission.Active);
        var fill=readOnly?Slate:hit?White:hot?Color.Lerp(c,White,.35f):c;
        bool left=k==Key.Back||k==Key.Drift||k==Key.Visor||k==Key.Audio||k==Key.Swap;
        bool right=k==Key.Hold||k==Key.Fast||k==Key.Light||k==Key.Hands||k==Key.Swap;
        Cap(a.x,a.y,a.width,a.height,fill,left,right);
        Color type=pale&&!hit&&!hot?Ice:Ink;
        if(k==Key.Visor || k==Key.Defrost || k==Key.Light){
            Text(label,a.center.x,a.center.y-8,18,type,true);
            Text(k==Key.Light?(Trip.Dim?"DIM":"BRIGHT"):pale?"OFF":"ON",a.center.x,a.center.y+10,14,type,true);
        }
        else Text(label,a.center.x,a.center.y+1,label.Length>6?18:21,type,true);
        if(hot || hit)Box(a.center.x-16,a.yMax-4,32,3,type);
    }
    void Text(string s,float x,float y,float h,Color c,bool center=false,bool right=false)
    {
        float scale=h/57;
        if(center||right)foreach(char a in s)x-=(widths[a-32]+2)*scale*(center?.5f:1);
        foreach(char a in s)
        {
            int i=a-32;
            float w=(widths[i]+2)*scale;
            if(i!=0)Patch(x+w/2-31*scale,y-31*scale,62*scale,62*scale,i%16*64+1,i/16*64+1,62,62,c);
            x+=w;
        }
    }
    void Point(float x,float y,Color c,float u=26,float v=420)
    {
        points.Add(Local(new Vector2(x,y),depth));
        colors.Add(c); uv.Add(new Vector2(u/2048,1-(v+1536)/2048));
    }
    void Tri(int a,int b,int c){indices.Add(a);indices.Add(b);indices.Add(c);}
    void Box(float x,float y,float w,float h,Color c) => Patch(x,y,w,h,22,417,4,4,c);
    void Patch(float x,float y,float w,float h,float u,float v,float du,float dv,Color c)
    {
        int k=points.Count;
        Point(x,y,c,u,v);Point(x+w,y,c,u+du,v);Point(x+w,y+h,c,u+du,v+dv);Point(x,y+h,c,u,v+dv);
        Tri(k,k+1,k+2);Tri(k,k+2,k+3);
    }
    void Round(float x,float y,float w,float h,float r,Color color)
    {
        int k=points.Count;
        Point(x+w/2,y+h/2,color);
        for(int j=0;j<4;j++)for(int i=0;i<=7;i++)
        {
            float angle=(j+i/7f)*Mathf.PI/2;
            Point(x+(j==0||j==3?w-r:r)+r*Mathf.Cos(angle),y+(j<2?h-r:r)+r*Mathf.Sin(angle),color);
            int n=points.Count-1;
            if(n>k+1)Tri(k,n-1,n);
        }
        Tri(k,points.Count-1,k+1);
    }
}
