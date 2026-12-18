using UnityEngine;

// Distance along a compressed journey, in seconds at cruise. Holds occur
// exactly at decision points even when a long frame crosses the boundary.
public sealed partial class Expedition
{
    public const float Dock=-110, Ignition=-109, Lift=-104, Burn=-54;
    public const float Inject=Burn+5;
    public int Burns {get;private set;}
    public bool Insertion=>!Returning && Outbound && Clock==Burn && Burns==0;
    public bool Manoeuvre=>Insertion || Outbound && Clock==Inject && Burns==1;
    public double Delta=>Balanced?MissionTrack.DeltaV(Insertion):Power*(Insertion?160:4500);
    public double Pitch=>(Axis-.5)*60;
    public double Prediction=>MissionTrack.Apsis(Insertion,Delta,Pitch*System.Math.PI/180);
    public bool Launching=>Returning || Outbound && Clock<Burn;
    public float FlightTime=>Clock-Lift;
    public int Countdown=>Docked?0:Mathf.Max(0,Mathf.CeilToInt(-FlightTime));
    public float Climb=>Mathf.Clamp01(FlightTime/50);
    public static float LaunchHeight(float seconds)
    {
        // Vertical lift, then a time-compressed pitch into Earth orbit.
        float u=Mathf.Clamp01(seconds/50);
        return 420000*u*u*u*u*(5-4*u)+5500*u*u*(1-u)*(1-u);
    }
    public float VerticalSpeed=>(float)((LaunchHeight(FlightTime+.05f)-LaunchHeight(FlightTime-.05f))/
        (MissionTrack.LaunchSeconds(FlightTime+.05)-MissionTrack.LaunchSeconds(FlightTime-.05)));
    public bool Outbound=>Active && Clock<0;
    public bool Docked=>Outbound && Clock==Dock;
    public float Elapsed=>Mathf.Max(0,Clock-Burn);
    public string Reference=>Elapsed<31?"EARTH":Elapsed<47?"MOON":"SATURN";
    public const float Survey=72, Hover=112, Land=132, Cycle=5;
    public const int Bytes=94;
    public static readonly string[] Minerals={"HALITE","SILICA","SODA ASH"};
    public static readonly float[] Veins={.17f,.52f,.83f}, Watts={.42f,.78f,.25f};
    public bool Active;
    public float Clock,Axis=.48f,Power=.5f,Drill;
    public int Gate, Cargo, Rich;
    public const float Ridge=92;
    public float Drift, Gear;
    public bool Guiding=>Active && Gate==1;
    public bool RidgeHold=>Guiding && Clock==Ridge;
    public bool Locked=>Aligned && Balanced;
    public float SinkFactor=>Mathf.Clamp(1+(Demand-Power)*1.3f,.48f,1.16f);
    public float Thrust=>Manoeuvre?.04f:Launching?Departure.Ease(-2,1,FlightTime)*(1-.84f*Departure.Ease(38,50,FlightTime)):Outbound?(Docked?.04f:Mathf.Lerp(.16f,.96f,Mathf.SmoothStep(0,1,Elapsed/4)*(1-Mathf.SmoothStep(0,1,(Elapsed-13)/10)))):Surface?0:Gate==2?.94f:Guiding?.25f+.68f*Power:.08f;
    public float Dust=>Surface?Mathf.Clamp01(1-landedTime/1.6f)*.92f:
        Gate==2?Thrust*Mathf.SmoothStep(0,1,Mathf.InverseLerp(25,2,Altitude)):0;
    public bool Deploy()
    {
        if(!Guiding || !Waiting || !Locked || Gear>0)return false;
        Gear=.001f;return true;
    }
    float cycle,landedTime;
    public double StationSeconds;
    public bool Accelerated;
    double Transfer=>MissionTrack.Date(Clock);
    public bool Interplanetary=>Outbound && Clock>=-7;
    public SpaceVector Location=>Returning?ReturnPosition:Interplanetary?MissionTrack.Cruise(SolarFraction):MissionTrack.Position(Clock,Epoch,Drift);
    public double Epoch=>System.Math.Min(SolarSystem.End,Transfer+StationSeconds+residual);
    public void SetDate(System.DateTime tdb)
    {
        if(Outbound || !Waiting || Drill>0)return;
        StationSeconds=System.Math.Max(0,System.Math.Min(SolarSystem.End,(tdb-SolarSystem.Start).TotalSeconds)-Transfer);
        Accelerated=false;
    }
    public SaturnOrbit Orbit=>new SaturnOrbit(Epoch);
    public float Flow=>.5f-.5f*Mathf.Cos((Surface?cycle:Clock-Land)*Mathf.PI*.25f);
    public bool Quiet=>Flow<.42f;
    public int Grams=>Count+((Rich&Cargo)&1)+((Rich&Cargo)>>1&1)+((Rich&Cargo)>>2&1);
    public bool Complete=>Cargo==7;
    public bool Surface=>Clock>=Land;
    public bool Waiting=>Manoeuvre || Docked || Active && Clock>=(Gate==0?Survey:Gate==1?Hover:Land);
    public int Count=>(Cargo&1)+((Cargo>>1)&1)+((Cargo>>2)&1);
    public int Sample
    {
        get
        {
            for(int i=0;i<3;i++)if(Mathf.Abs(Veins[i]-Axis)<.061f)return i;
            return -1;
        }
    }
    public int Suggested=>Sample>=0 && !Stored(Sample)?Sample:!Stored(0)?0:!Stored(1)?1:2;
    public bool Stored(int i)=>(Cargo&(1<<i))!=0;
    public float Aim=>Manoeuvre?.5f:Outbound?.32f:Gate==0?.73f:Gate==1?(Clock<=Ridge?.27f:.63f):Veins[Suggested];
    public float Demand=>Manoeuvre?(float)(MissionTrack.DeltaV(Insertion)/(Insertion?160:4500)):Outbound?.81f:Gate==0?.29f:Gate==1?(Clock<=Ridge?.47f:.73f)+.16f*Mathf.Abs(Axis-Aim):Watts[Suggested];
    public bool Aligned=>Mathf.Abs(Axis-Aim)<.061f;
    public bool Balanced=>Mathf.Abs(Power-Demand)<.066f;
    public bool Ready=>Waiting && !Complete && Drill==0 && Locked && (!Guiding || Gear>=1);
    public string Phase=>Returning?"PAD 07 RETURN":!Active?"TOUR":Docked?"LAUNCH PAD":Manoeuvre?(Insertion?"CIRCULARISE":"LUNAR BURN"):Launching?
        (Countdown>0?"COUNTDOWN":FlightTime<6?"LIFTOFF":Altitude<12000?"ASCENT":Altitude<50000?"STRATOSPHERE":Altitude<100000?"UPPER AIR":"ORBIT INSERT"):Outbound?
        (Elapsed<5?"EARTH ORBIT":Elapsed<31?"EARTH ESCAPE":Elapsed<47?"LUNAR FLYBY":"SATURN TRANSFER"):Complete?"SAMPLES SECURED":Drill>0?"CORING":Surface?"VENT FIELD":
        ShieldPrompt?"ARM FIELD":Alarm?Warning:Passage && Clock>=8?(Clock<22?"CASSINI DIVISION":"RINGS CLEAR"):
        Clock<28?"SATURN APPROACH":Clock<Survey?"MOON APPROACH":Gate==0?"ORBITAL SURVEY":
        RidgeHold?"RIDGE HOLD":Clock<Hover?"POLAR DESCENT":Gate==1?"HOVER":"FINAL APPROACH";
    public string Action=>Manoeuvre?"EXECUTE BURN":Docked?"LAUNCH":Complete?"FLY AGAIN":Gate==0?"DESCEND":Gate==1?"LAND":"EXTRACT";
    public string Height=>Surface?"LANDED":Altitude>=10000?(Altitude*.001f).ToString("N0")+" KM":
        Altitude>=1000?(Altitude*.001f).ToString("F1")+" KM":Mathf.CeilToInt(Altitude)+" M";
    public float Altitude=>Launching?LaunchHeight(FlightTime):Outbound?Interplanetary?(float)((Location-SolarSystem.Position(699,Epoch)).Length-SaturnOrbit.Equator)*1000:Departure.Clearance(Clock,Epoch)*1000:Passage?(RingPass.Centre(Clock,Orbit,PolarLandscape.Centre(HeightAt(Clock)+2.65f,out _,out _,out _)).magnitude-248.6f)*1000:HeightAt(Clock);
    public static float HeightAt(float t)
    {
        // Taper radial velocity to zero at each mandatory stop, then ease away.
        // Match both time and slope at the edges of each four-second window.
        t=EaseHold(EaseHold(EaseHold(t,Survey),Ridge),Hover);
        // Radial clearance to the ice. A shallow flare arrests the last few metres.
        if(t<Survey)return 12000*Mathf.Exp((Survey-t)*.104f+3.15f*Mathf.SmoothStep(1,0,Mathf.Clamp01(t/42)));
        if(t<Hover)return 42*Mathf.Exp((Hover-t)*Mathf.Log(12000f/42)/40);
        float u=Mathf.Clamp01((Land-t)/20);
        return 42*u*u;
    }
    static float EaseHold(float t,float stop)
    {
        float d=t-stop,u=Mathf.Abs(d)*.25f;
        return u>=1?t:stop+d*u*(2-u);
    }
    public void Begin(bool fromEarth=true)
    {
        ResetClocks();ResetPassage();
        Burns=fromEarth?0:2;landedTime=2;Drift=Gear=0;StationSeconds=0;Accelerated=false;Active=true;Gate=Cargo=Rich=0;Clock=fromEarth?Dock:0;Drill=cycle=0;Axis=.48f;Power=.5f;
    }
    public bool Commit()
    {
        if(Complete){MissionTrack.LaunchAt(MissionTrack.Now);Begin();return true;}
        if(!Ready)return false;
        Accelerated=false;
        if(Manoeuvre){Axis=Aim;Power=Demand;Burns++;return true;}
        if(Docked){
            if(MissionTrack.PadEpoch!=0){MissionTrack.LaunchAt(Epoch);StationSeconds=residual=0;}
            Clock=Ignition;return true;
        }
        if(Gate<2)
        {
            Gate++;
            if(Gate==2)landedTime=0;
        }
        else
        {
            if(Quiet)Rich|=1<<Sample;
            Drill=.001f;
        }
        return true;
    }
    public void Advance(float dt,float rate,ShipSystems ship=null,float? targetClock=null)
    {
        if(!Active || Docked || Manoeuvre)return;
        if(Outbound)
        {
            // Keep a real-time countdown even when warp was selected.
            if(Clock<Lift)
            {
                float count=Mathf.Min(dt,Lift-Clock);
                Clock+=count;dt-=count;
            }
            // Give the heliocentric leg 70 replay seconds at nominal cruise.
            float step=dt*rate;
            float checkpoint=Burns==0?Burn:Inject;
            if(Burns<2 && Clock<=checkpoint && Clock+step>=checkpoint){
                Clock=checkpoint;return;
            }
            if(Clock< -7){float local=Mathf.Min(step,-7-Clock);Clock+=local;step-=local;}
            if(Clock<0){float solar=Mathf.Min(step,-10*Clock);Clock+=solar*.1f;step-=solar;}
            Clock+=step;
            if(Clock<0)return;
            Clock=Mathf.Min(Clock,8);
            return;
        }
        if(Passage){Cross(dt,rate,ship);return;}
        if(Waiting)
        {
            StationSeconds=System.Math.Min(SolarSystem.End-Transfer,StationSeconds+dt*(Accelerated?600:1));
            if(Epoch>=SolarSystem.End)Accelerated=false;
        }
        if(Guiding)
        {
            // Bounded cross-track displacement. Auto-brake at the ridge until
            // pilot and engineer agree. Never move the observer inside the cab.
            float error=Mathf.Clamp((Axis-Aim)*2,-1,1);
            float target=Aligned?0:error*Mathf.Min(32,Altitude*.065f);
            Drift=Mathf.Lerp(Drift,target,1-Mathf.Exp(-dt*.72f));
            float limit=Clock<=Ridge && !Locked?Ridge:Hover;
            Clock=targetClock??Mathf.Min(limit,Clock+dt*Mathf.Min(rate,1.25f)*SinkFactor);
            if(Gear>0)Gear=Mathf.Min(1,Gear+dt/2.4f);
        }
        else
        {
            Drift*=Mathf.Exp(-dt);
            Clock=targetClock??Mathf.Min(Gate==0?Survey:Land,Clock+dt*(Gate==2?Mathf.Min(1,rate):rate));
        }
        if(Surface)landedTime=Mathf.Min(2,landedTime+dt);
        if(Surface)cycle=Mathf.Repeat(cycle+dt,8);
        if(Drill<=0)return;
        Drill+=dt;
        if(Drill>=Cycle)
        {
            if(Sample>=0)Cargo|=1<<Sample;
            Drill=0;
        }
    }
    // The host owns the flight and inventory. The engineer can only change
    // the power rail and request gear deployment at a locked hover.
    public void Write(byte[] b,int o)
    {
        WriteNavigation(b,o+35);
        SendPassage(b,o+28);
        b[o+27]=(byte)Burns;
        b[o]=(byte)(Active?(Outbound?4:Gate+1):0);b[o+1]=(byte)Cargo;
        void Put(int i,float v){int q=Mathf.RoundToInt(v);b[o+i]=(byte)q;b[o+i+1]=(byte)(q>>8);}
        b[o+10]=(byte)Rich;b[o+11]=(byte)(cycle*31);
        ulong ticks=(ulong)System.Math.Round(StationSeconds*100);
        for(int i=0;i<5;i++)b[o+12+i]=(byte)(ticks>>(8*i));
        b[o+17]=(byte)(Accelerated?1:0);
        Put(18,(Drift+32)*1000);Put(20,Gear*10000);
        b[o+22]=(byte)Mathf.RoundToInt(landedTime*100);
        // During solar cruise even a millisecond of replay corresponds to
        // hours of flight. Preserve the host's exact clock bit pattern.
        int raw=System.BitConverter.SingleToInt32Bits(Clock);
        for(int i=0;i<4;i++)b[o+23+i]=(byte)(raw>>(8*i));
        Put(2,(Outbound?Clock-Dock:Clock)*400);Put(4,Axis*10000);Put(6,Power*10000);Put(8,Drill*10000);
    }
    public bool Read(byte[] b,int o,bool fromEngineer,bool initial)
    {
        int Get(int i)=>b[o+i]+256*b[o+i+1];
        if(b[o+27]>2 || b[o]>4 || b[o+1]>7 || Get(4)>10000 || Get(6)>10000 || Get(8)>50000)return false;
        if(Get(18)>64000 || Get(20)>10000 || b[o+22]>200)return false;
        if(b[o+28]>7 || b[o+29]>2 || b[o+34]>100)return false;
        if(fromEngineer)
        {
            if(b[o]==1 && ((b[o+29]==1 && ShieldPrompt)||(b[o+29]==2 && Alarm)))Operate(false);
            if(Burns==b[o+27] && (Guiding || Waiting) && b[o]==(Outbound?4:Gate+1) && Cargo==b[o+1] && Drill==0)
            {
                Power=Get(6)*.0001f;
                if(Get(20)>0)Deploy();
            }
            return true;
        }
        if(b[o]==0){Active=false;return true;}
        bool leaving=b[o]==4;
        int stage=leaving?0:b[o]-1;
        float t=Get(2)/400f;
        if(leaving)
        {
            if(t> -Dock || (t>0 && t<1) || b[o+1]!=0 || Get(8)!=0)return false;
            float exact=System.BitConverter.Int32BitsToSingle(Get(23)|(Get(25)<<16));
            if(float.IsNaN(exact) || exact<Dock || exact>=0 || (exact>Dock && exact<Ignition) ||
               Mathf.Abs(exact-Dock-t)>.002f)return false;
            t=exact;
        }
        else if(t<(stage==0?0:stage==1?Survey:Hover)||t>(stage==0?Survey:stage==1?Hover:Land))return false;
        bool reset=Burns!=b[o+27]||initial||leaving!=Outbound||!Active||stage!=Gate||(!Waiting && !Guiding)||Get(8)>0||Cargo!=b[o+1];
        if(b[o+17]>1)return false;
        long ticks=Get(12)+((long)Get(14)<<16)+((long)b[o+16]<<32);
        if(ticks>SolarSystem.End*100)return false;
        if(!ReadNavigation(b,o+35))return false;
        Accelerated=b[o+17]==1;
        Drift=Get(18)*.001f-32;
        if(reset || Get(20)>0 || !Locked || t<Hover)Gear=Get(20)/10000f;
        landedTime=leaving?2:b[o+22]*.01f;
        Rich=b[o+10]&7;cycle=b[o+11]/31f;
        Burns=b[o+27];Active=true;Gate=stage;Cargo=b[o+1];Clock=t;Axis=Get(4)*.0001f;
        ReceivePassage(b,o+28);
        if(reset)Power=Get(6)*.0001f;
        Drill=Get(8)*.0001f;
        return true;
    }
}
