using System;
using UnityEngine;
using static System.Math;

public sealed partial class Expedition
{
    public const double C=299792.458;
    // Clock is a float path parameter retained for the flight choreography.
    // Carry the sub-frame time independently, particularly on the solar leg
    // where adjacent floats can be several dozen simulated seconds apart.
    double residual;
    public double ClockDifference {get;private set;}
    public double SolarFraction=>Interplanetary?Max(0,Min(1,(Transfer+residual-MissionTrack.Escape)/MissionTrack.Duration)):Outbound?0:1;
    public DateTime EarthUTC=>SolarSystem.Start.AddSeconds(Epoch-69.184);
    public DateTime ShipUTC=>EarthUTC.AddTicks((long)Round(ClockDifference*TimeSpan.TicksPerSecond));
    public bool Returning {get;private set;}
    public Vector3 Attitude {get;private set;}
    Vector3 requested;
    public void Turn(float pitch,float yaw,float bank)
    {
        requested.x=Mathf.Clamp(requested.x+pitch,-85,85);
        requested.y=Mathf.DeltaAngle(0,requested.y+yaw);
        requested.z=Mathf.Clamp(requested.z+bank,-70,70);
    }
    public void Level()=>requested=Vector3.zero;
    void ResetClocks(){ClockDifference=residual=0;Returning=false;Attitude=requested=Vector3.zero;}
    SpaceVector ReturnPosition {
        get {
            return ReturnAt(Clock,Epoch);
        }
    }
    public static SpaceVector ReturnAt(float clock,double time)
    {
            var offset=MissionTrack.EarthOffset(clock,time);
            var end=MissionTrack.Site(time);
            double blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(160000,0,LaunchHeight(clock-Lift)));
            return SolarSystem.Position(399,time)+(offset.Unit*(1-blend)+end*blend).Unit*offset.Length;
    }
    public bool ReturnToPad()
    {
        if(!Insertion)return false;
        Returning=true;Level();return true;
    }
    public static double MovingRate(double kmPerSec)=>Sqrt(Max(0,1-kmPerSec*kmPerSec/(C*C)));
    // Compare proper times in one heliocentric frame. Leading weak-field
    // potential from the Sun, Earth and Saturn; Earth reference at sea level.
    public double RelativeRate()
    {
        if(Docked)return 0;
        var earth=SolarSystem.Position(399,Epoch);
        var ship=Location;
        var saturn=SolarSystem.Position(699,Epoch);
        double earthSpeed=PlanetKernel.Velocity(2,Epoch).Length;
        double shipSpeed=MissionTrack.SolarSpeed(this);
        double Potential(SpaceVector p)=>MissionTrack.Mu/p.Length+
            MissionTrack.EarthMu/Max(6371,(earth-p).Length)+37931187/Max(60268,(saturn-p).Length);
        return (MovingRate(shipSpeed)-Potential(ship)/(C*C))/(MovingRate(earthSpeed)-Potential(earth)/(C*C))-1;
    }
    static float AtDate(double date,float lo,float hi)
    {
        if(date>=MissionTrack.Date(hi))return hi;
        for(int i=0;i<32;i++){
            float mid=(lo+hi)*.5f;
            if(mid==lo || mid==hi)break;
            if(MissionTrack.Date(mid)<=date)lo=mid;else hi=mid;
        }
        return lo;
    }
    public void Tick(float dt,int mode,ShipSystems ship)
    {
        if(!Active || dt<=0)return;
        var a=Attitude;
        for(int i=0;i<3;i++)a[i]=Mathf.MoveTowardsAngle(a[i],requested[i],22*dt);
        Attitude=a;
        double before=Epoch;
        bool solar=Interplanetary;
        double startRate=solar?RelativeRate():0;
        float rate=mode==2?3:1;
        if(Returning){
            double left=Transfer-MissionTrack.Date(Lift);
            double step=mode==0?dt:Min(left,Transfer-MissionTrack.Date(Max(Lift,Clock-dt*rate)));
            double target=Transfer+residual-step;
            Clock=target<=MissionTrack.Date(Lift)?Dock:AtDate(target,Lift,Burn);
            residual=Docked?0:target-Transfer;StationSeconds=before+step-Transfer-residual;
            if(Docked){Returning=false;Level();Axis=.48f;Power=.5f;}
        }
        else if(Docked || Manoeuvre || ControlNeeded && (ShieldPrompt || Clock>=21) || RidgeHold && !Locked)
        {
            StationSeconds+=dt;
            if(!Outbound)Advance(dt,1,ship);
        }
        else if(Waiting)Advance(dt,1,ship);
        else if(mode!=0){
            Advance(dt,rate,ship);
            if(Epoch>=before+residual)residual=0;
        }
        else {
            // Invert physical time on the current monotone segment. Never
            // skip decisions, even after a long render frame.
            float stop=Outbound?(Burns==0?Burn:Burns==1?Inject:Clock< -7?-7:0):
                Passage?(Clock<8?8:Alarm?21:!Restored?20:32):
                Gate==0?Survey:Gate==1?(Clock<=Ridge&&!Locked?Ridge:Hover):Land;
            double desired=Transfer+residual+dt;
            float next=AtDate(desired,Clock,stop);
            if(Outbound)Clock=next;
            else {
                float step=Max(0,next-Clock);
                if(Passage)Cross(dt,1,ship,step);
                else Advance(dt,step/dt,ship,next);
            }
            residual=desired-Transfer;
            if(Clock==stop){StationSeconds+=Max(0,residual);residual=0;}
        }
        double elapsed=Epoch-before;
        if(elapsed>0){
            double endRate=RelativeRate();
            ClockDifference+=elapsed*(solar?.5*(startRate+endRate):endRate);
        }
    }
    void WriteNavigation(byte[] b,int o)
    {
        void Put(int index,double value)=>BitConverter.TryWriteBytes(b.AsSpan(o+index,8),value);
        Put(0,MissionTrack.Arrival);Put(8,StationSeconds);Put(16,residual);Put(24,ClockDifference);
        for(int i=0;i<3;i++){
            BitConverter.TryWriteBytes(b.AsSpan(o+32+4*i,4),Attitude[i]);
            BitConverter.TryWriteBytes(b.AsSpan(o+44+2*i,2),(short)Round(requested[i]*100));
        }
        b[o+50]=(byte)(Returning?1:0);Put(51,MissionTrack.PadEpoch);
    }
    bool ReadNavigation(byte[] b,int o)
    {
        double Read(int i)=>BitConverter.ToDouble(b,o+i);
        double date=Read(0),delay=Read(8),carry=Read(16),difference=Read(24);
        if(!(date>=0 && date<SolarSystem.End && delay>=0 && delay<=SolarSystem.End &&
             Abs(carry)<1000 && Abs(difference)<100000) || b[o+50]>1)return false;
        Vector3 current=default,target=default;
        for(int i=0;i<3;i++){
            current[i]=BitConverter.ToSingle(b,o+32+i*4);
            target[i]=BitConverter.ToInt16(b,o+44+i*2)*.01f;
            if(!(Abs(current[i])<=540 && Abs(target[i])<=180))return false;
        }
        double pad=Read(51);
        if(!(pad>=0 && pad<=SolarSystem.End))return false;
        MissionTrack.Schedule(date,pad);
        StationSeconds=delay;residual=carry;ClockDifference=difference;
        Attitude=current;requested=target;Returning=b[o+50]!=0;
        return true;
    }
}
