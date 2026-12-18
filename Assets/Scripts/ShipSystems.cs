using System;
using UnityEngine;

// One persistent setting per instrument. Values are normalized to the travel
// of its control. The labels and readings are fictional survey-shuttle data.
public sealed class ShipSystems
{
    public enum Control { Rail, Dial, Phase }
    public sealed class Instrument
    {
        public readonly string Name,Task;
        public readonly Control Kind;
        readonly string[] labels=new string[101];
        public Instrument(string name,string task,Control kind,float low,float high,string suffix,int places=0)
        {
            Name=name;Task=task;Kind=kind;
            for(int i=0;i<=100;i++)
                labels[i]=Mathf.Lerp(low,high,i*.01f).ToString("F"+places,System.Globalization.CultureInfo.InvariantCulture)+suffix;
        }
        public string Read(float value)=>labels[Mathf.Clamp(Mathf.RoundToInt(value*100),0,100)];
    }
    public static readonly Instrument[] Jobs={
        new("SCAN FOCUS", "SHARPEN THE SURVEY IMAGE",Control.Rail,10,110," X"),
        new("ATTITUDE", "CENTRE THE ROLL INDICATOR",Control.Dial,-25,25," DEG",1),
        new("RADAR PHASE", "RESOLVE NEARBY CONTACTS",Control.Phase,0,360," DEG"),
        new("NAV CLOCK", "REDUCE COURSE ERROR",Control.Phase,-50,50," MS"),
        new("IMPULSE", "BALANCE ENGINE THRUST",Control.Rail,0,100,"%"),
        new("COMMS", "LOCK THE RELAY SIGNAL",Control.Dial,1400,1450," MHz",1),
        new("REACTOR", "MEET THE POWER DEMAND",Control.Rail,0,100,"%"),
        new("OXYGEN", "BALANCE THE CABIN MIX",Control.Rail,19,23,"% O2",2),
        new("SHIELDS", "ALIGN THE DUST FIELD",Control.Phase,0,360," DEG"),
        new("PRESSURE", "STABILISE CABIN PRESSURE",Control.Dial,95,105," KPA",1),
        new("FUEL MIX", "IMPROVE ENGINE YIELD",Control.Dial,0,100,"%"),
        new("COOLANT", "DRAW HEAT FROM THE DRIVE",Control.Rail,0,100,"%")
    };
    public const float Tolerance=.055f;
    public const int Count=12;
    readonly float[] setting={.30f,.5f,.41f,.62f,.67f,.41f,.43f,.79f,.26f,.6f,.64f,.5f};
    readonly float[] goal={.64f,.5f,.70f,.62f,.45f,.41f,.71f,.5f,.65f,.6f,.64f,.5f};
    readonly float[] previous=new float[Count],requested=new float[Count];
    // Solar glare, high gravity, crowded orbit, dust, long jump, radio interference.
    static readonly int[] FlightLoad={0,1,2,3,4,5,0,4}, ServiceLoad={7,9,6,8,10,11,9,11};
    float change,age;
    int cycle,planet,mode=1;
    public float Setting(int i)=>setting[i];
    public float Goal(int i)=>goal[i];
    public bool Tuned(int i)=>Mathf.Abs(setting[i]-goal[i])<=Tolerance;
    public float Quality(int i)=>1-Mathf.InverseLerp(Tolerance,.48f,Mathf.Abs(setting[i]-goal[i]));
    public int ReadyCount(int first=0,int length=Count)
    {
        int n=0;
        for(int i=first;i<first+length;i++)if(Tuned(i))n++;
        return n;
    }
    public float Efficiency
    {
        get
        {
            float sum=0;
            for(int i=0;i<Count;i++)sum+=Quality(i);
            return sum/Count;
        }
    }
    // Individual dependencies make it useful to coordinate between stations.
    public float Drive=>.30f*Quality(4)+.24f*Quality(6)+.16f*Quality(10)+.14f*Quality(11)+.16f*Quality(3);
    public float Survey=>.38f*Quality(0)+.20f*Quality(1)+.22f*Quality(2)+.20f*Quality(5);
    public float Comfort=>.42f*Quality(7)+.33f*Quality(9)+.25f*Quality(11);
    public float Field=>.70f*Quality(8)+.18f*Quality(6)+.12f*Quality(2);
    public float Pace=>.64f+.19f*Drive+.08f*Field+.05f*Comfort+.04f*Survey;
    public float Heat=>49+23*(1-Quality(11))+9*(1-Quality(10))+5*mode;
    public float Roll=>(setting[1]-goal[1])*50;
    public float CourseError=>Mathf.Abs(setting[3]-goal[3])*100;
    public float Shield=>Field*(.9f+.1f*Quality(8));

    public ShipSystems()
    {
        Array.Copy(goal,requested,Count);
        Array.Copy(goal,previous,Count);
    }
    public void Set(CrewSeat seat,int job,float value)
    {
        if(job<0 || job>=6 || !float.IsFinite(value))return;
        setting[(int)seat*6+job]=Mathf.Clamp01(value);
    }
    void Shift(int i,float amount)
    {
        float next=requested[i]+amount;
        if(next>.85f || next<.15f)next=requested[i]-amount;
        requested[i]=Mathf.Clamp(next,.15f,.85f);
    }
    public void Advance(float dt,int destination,int speed)
    {
        age+=dt;
        bool encounter=destination!=planet || age>=45;
        if(encounter || speed!=mode)
        {
            Array.Copy(goal,previous,Count);
            change=0;
            if(encounter)
            {
                // A pair needs attention on approach. Long drifts still give
                // both crew members a task even if the destination hasn't changed.
                int load=destination!=planet?destination:(planet+cycle+1)%6;
                float sign=(cycle++%2==0)?1:-1;
                Shift(FlightLoad[load],sign*.18f);
                Shift(ServiceLoad[load],-sign*.16f);
                planet=destination;age=0;
            }
            if(speed!=mode)
            {
                mode=speed;
                requested[4]=.23f+.22f*speed;
                requested[6]=.54f+.17f*speed;
            }
        }
        if(change>=1)return;
        change=Mathf.Min(1,change+dt/4);
        for(int i=0;i<Count;i++)goal[i]=Mathf.SmoothStep(previous[i],requested[i],change);
    }
    // The Flight peer owns the environment. The Systems peer owns only its six settings.
    public void ReceiveGoal(int i,float value)
    {
        if(float.IsFinite(value))goal[i]=previous[i]=requested[i]=Mathf.Clamp01(value);
    }
}
