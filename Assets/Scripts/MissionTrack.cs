using System;
using UnityEngine;
using static System.Math;

// One flight solution in ICRF km, km/s and TDB seconds. Only replay rate
// depends on the panel speed selection. The spacecraft is a powered model.
public static class MissionTrack
{
    public const double Mu=132712440041.27942,Duration=2170*86400.0;
    public static double Arrival {get;private set;}=18000;
    public static double Escape=>Arrival-Duration;
    public static double Now=>(DateTime.UtcNow-SolarSystem.Start).TotalSeconds+69.184;
    static MissionTrack()=>SolveNodes();
    // The Moon moves during the transfer to its node. Iterate the small
    // correction so the first frame on the pad is the current UTC epoch.
    public static void LaunchAt(double pad)
    {
        PadEpoch=pad;
        Arrival=Min(SolarSystem.End-5*86400,pad+Duration+800000);
        for(int k=0;k<15;k++){
            SolveNodes();
            double correction=pad-Date(Expedition.Dock);
            if(Abs(correction)<.00001)break;
            Arrival=Min(SolarSystem.End-5*86400,Arrival+correction);
        }
        SolveNodes();arc=null;
    }
    public static void Schedule(double arrival,double pad=0)
    {
        if(Arrival==arrival && PadEpoch==pad)return;
        PadEpoch=pad;
        Arrival=arrival;SolveNodes();arc=null;
    }
    public const double Parking=6791;
    public static double LaunchSeconds(double t)=>t<=0?t:t+.196*t*t;
    // Impulsive burns at apogee and at the lunar departure node. The
    // onboard planner solves the opposite apsis from specific energy.
    public const double EarthMu=398600.435507, LunarApsis=435000;
    public static double SpeedAt(double opposite)=>Sqrt(EarthMu*(2/Parking-2/(Parking+opposite)));
    public static double BurnSpeed(bool insertion)=>SpeedAt(insertion?6371+160:Parking);
    public static double DeltaV(bool insertion)=>1000*(SpeedAt(insertion?Parking:LunarApsis)-BurnSpeed(insertion));
    public static double Apsis(bool insertion,double delta,double pitch)
    {
        double v=BurnSpeed(insertion)+delta*.001*Cos(pitch),radial=delta*.001*Sin(pitch);
        double inv=2/Parking-(v*v+radial*radial)/EarthMu;
        if(inv<=0)return double.PositiveInfinity;
        double e=Sqrt(Max(0,1-Parking*Parking*v*v*inv/EarthMu));
        return (1+(insertion?-e:e))/inv;
    }
    const double Axis=(Parking+LunarApsis)/2, Ecc=1-Parking/Axis;
    static readonly double meanMotion=Sqrt(EarthMu/(Axis*Axis*Axis));
    // The guided flyby starts at u=31. Keep its end pinned to the
    // solar transfer epoch, independently of the launch replay speed.
    static double Flyby(float u){
        double r=Departure.EarthRange(u)-Parking;
        return r*.12+(.55/384400)*r*r;
    }
    static double endAnomaly,injection;
    static SpaceVector peri,forward,padAxis,eastward;
    public static double PadEpoch {get;private set;}
    static double parkingDuration;
    static readonly double ascentAngle=270*(.000070+BurnSpeed(true)/Parking);
    // Cape Meridian is a fictional fixed coastal port near 28.5 N, 80.6 W.
    public static SpaceVector Site(double epoch)
    {
        const double lat=28.5*PI/180,lon=-80.6*PI/180;
        Vector3 local=new((float)(Cos(lat)*Sin(lon)),(float)Sin(lat),(float)(-Cos(lat)*Cos(lon)));
        return SpaceVector.FromUnity(PlanetFrames.Axis(2,epoch)*local).Unit;
    }
    static void SolveNodes()
    {
        double nodeTime=Escape-Flyby(47)+Flyby(31);
        var nodeMoon=PlanetKernel.Lunar(nodeTime);
        var nodeTangent=nodeMoon.Cross(PlanetKernel.Lunar(nodeTime+10)-nodeMoon).Unit.Cross(nodeMoon.Unit);
        var node=nodeMoon.Unit*(nodeMoon.Length-Departure.Along(31))+nodeTangent*Departure.Miss;
        endAnomaly=Acos((1-node.Length/Axis)/Ecc);
        double nodeAngle=Atan2(Sqrt(1-Ecc*Ecc)*Sin(endAnomaly),Cos(endAnomaly)-Ecc);
        var side=nodeMoon.Cross(nodeTangent).Unit.Cross(node.Unit);
        peri=node.Unit*Cos(nodeAngle)-side*Sin(nodeAngle);forward=node.Unit*Sin(nodeAngle)+side*Cos(nodeAngle);
        injection=nodeTime-Kepler(endAnomaly);
        padAxis=Site(PadEpoch+5);
        double arcAngle=Acos(Max(-1,Min(1,peri.Dot(padAxis))));
        eastward=padAxis.Cross(peri).Unit.Cross(padAxis);
        if(eastward.Dot(Site(PadEpoch+65)-padAxis)<0){
            arcAngle=2*PI-arcAngle;eastward=eastward*(-1);
        }
        if(arcAngle<ascentAngle+.12)arcAngle+=2*PI;
        parkingDuration=(arcAngle-ascentAngle)*Parking/SpeedAt(Parking);
    }
    static double Anomaly(float u)=>endAnomaly*Max(0,Min(1,(u-5.0)/26));
    static double Kepler(double e)=>(e-Ecc*Sin(e))/meanMotion;
    static double Coast(float u)=>u<=5?injection+parkingDuration*(u/5.0-1):u<31?injection+Kepler(Anomaly(u)):Escape-Flyby(47)+Flyby(u);
    public static double Fraction(float clock)
    {
        double u=Max(0,Min(1,(clock+7.0)/7));
        // Ease both ends, resolving the last few hundred thousand km.
        // Spend more replay frames on the close turn without changing the
        // physical orbit. Overlap the eases to avoid a stop between them.
        double Ease(double x)=>x<=0?0:x>=1?1:x*x*x*(10+x*(6*x-15));
        return .9988*Ease(u/.72)+.0012*Ease((u-.62)/.38);
    }
    public static double Date(float clock)
    {
        if(clock<Expedition.Burn)return injection-parkingDuration-540+LaunchSeconds(Max(-5,clock-Expedition.Lift));
        if(clock< -7)return Coast(clock-Expedition.Burn);
        if(clock<0)return Escape+Fraction(clock)*Duration;
        // Decelerate relative to the moon on the way to survey altitude.
        double Fall(double h)=>h/12+250*Log(1+h/25)+3*Sqrt(h);
        // Slow to seconds at the ring plane. Surrounding travel is
        // compressed, with extra time for the powered detour.
        const double first=46000,second=17000;
        if(clock<32)return Arrival+clock*3+first+RingPass.Weight(clock)*(clock<16?-first:second);
        return Arrival+96+first+second+Fall(Expedition.HeightAt(32)*.001)-Fall(Expedition.HeightAt(clock)*.001)+clock-32;
    }
    public static SpaceVector EarthOffset(float clock,double seconds)
    {
        float u=Mathf.Max(0,clock-Expedition.Burn);
        if(u>=31){
            var moon=PlanetKernel.Lunar(seconds);
            var tangent=moon.Cross(PlanetKernel.Lunar(seconds+10)-moon).Unit.Cross(moon.Unit);
            return moon-moon.Unit*Departure.Along(u)+tangent*Departure.Miss;
        }
        if(u>5){
            double e=Anomaly(u);
            return peri*(Axis*(Cos(e)-Ecc))+forward*(Axis*Sqrt(1-Ecc*Ecc)*Sin(e));
        }
        double age=Min(540,LaunchSeconds(Max(-5,clock-Expedition.Lift)));
        double w=BurnSpeed(true)/Parking;
        if(age<=0)return Site(PadEpoch==0?5+age:seconds)*6371;
        double a=age*(.000070+(w-.000070)*age/1080)+u*.2*parkingDuration*SpeedAt(Parking)/Parking;
        double radius=clock<Expedition.Burn?6371+Expedition.LaunchHeight(clock-Expedition.Lift)*.001:Parking;
        return (padAxis*Cos(a)+eastward*Sin(a))*radius;
    }
    public static SpaceVector SaturnOffset(float clock,double seconds,float drift=0)
    {
        var orbit=new SaturnOrbit(seconds);
        var center=PolarLandscape.Centre(Expedition.HeightAt(clock)+2.65f,out _,out _,out _);
        center=RingPass.Centre(clock,orbit,center);
        return SolarSystem.Position(602,seconds)-SpaceVector.FromUnity(Quaternion.Inverse(orbit.Frame)*(center-Vector3.right*drift*.001f));
    }
    // Solve Lambert's prograde, zero-revolution solar arc once. Propagate
    // the resulting elliptic orbit by Kepler's equation at arbitrary dates.
    static Arc arc;
    sealed class Arc
    {
        readonly SpaceVector origin,velocity;
        readonly double axis,eccentricity,mean0,meanRate;
        readonly SpaceVector major,minor;
        public Arc()
        {
            origin=SolarSystem.Position(399,Escape)+EarthOffset(-7,Escape);
            var target=SolarSystem.Position(699,Arrival)+SaturnOffset(0,Arrival);
            double r=origin.Length,s=target.Length;
            double a=Sign(origin.Cross(target).Plane.y)*Sqrt(r*s+origin.Dot(target));
            double lo=.000001,hi=39,y=0;
            for(int j=0;j<70;j++){
                double z=(lo+hi)*.5,k=Sqrt(z),c=(1-Cos(k))/z,b=(k-Sin(k))/(z*k);
                y=r+s+a*(z*b-1)/Sqrt(c);
                if(Pow(y/c,1.5)*b+a*Sqrt(y)<Sqrt(Mu)*Duration)lo=z;else hi=z;
            }
            velocity=(target-origin*(1-y/r))*(1/(a*Sqrt(y/Mu)));
            var h=origin.Cross(velocity);
            var e=velocity.Cross(h)*(1/Mu)-origin.Unit;
            eccentricity=e.Length;axis=1/(2/r-velocity.Dot(velocity)/Mu);
            major=e.Unit*axis;
            minor=h.Unit.Cross(e.Unit)*(axis*Sqrt(1-eccentricity*eccentricity));
            double e0=Atan2(origin.Dot(minor)/minor.Dot(minor),origin.Dot(major)/major.Dot(major)+eccentricity);
            mean0=e0-eccentricity*Sin(e0);meanRate=Sqrt(Mu/(axis*axis*axis));
        }
        public SpaceVector Evaluate(double fraction,bool speed)
        {
            double mean=mean0+fraction*Duration*meanRate;
            // Kepler's equation is monotone for an ellipse. Near perihelion
            // an unrestricted Newton step can leave the orbit's branch.
            double lo=mean-eccentricity,hi=mean+eccentricity,e=mean;
            for(int j=0;j<56;j++){
                double error=e-mean-eccentricity*Sin(e);
                if(Abs(error)<2e-15)break;
                if(error>0)hi=e;else lo=e;
                double next=e-error/(1-eccentricity*Cos(e));
                e=next>lo && next<hi?next:(lo+hi)*.5;
            }
            if(speed)return (minor*Cos(e)-major*Sin(e))*(meanRate/(1-eccentricity*Cos(e)));
            return major*(Cos(e)-eccentricity)+minor*Sin(e);
        }
    }
    public static SpaceVector Cruise(double f,bool speed=false)=>(arc??=new Arc()).Evaluate(f,speed);
    public static SpaceVector Position(float clock,double time,float drift=0)
    {
        if(clock< -7)return SolarSystem.Position(399,time)+EarthOffset(clock,time);
        if(clock<0)return Cruise(Fraction(clock));
        return SolarSystem.Position(699,time)+SaturnOffset(clock,time,drift);
    }
    public static double SolarSpeed(Expedition m)
    {
        if(m.Clock>=-7 && m.Clock<0)return Cruise(m.SolarFraction,true).Length;
        double t=m.Epoch;
        if(m.Returning){
            float lo=Max(Expedition.Lift,m.Clock-.02f),hi=Min(Expedition.Burn,m.Clock+.02f);
            double d1=Date(m.Clock)-Date(lo),d2=Date(hi)-Date(m.Clock);
            return (Expedition.ReturnAt(lo,t+d1)-Expedition.ReturnAt(hi,t-d2)).Length/(d1+d2);
        }
        float a=m.Clock,b=a;
        if(m.Manoeuvre){a-=.02f;}
        else if((!m.Waiting || m.Docked) && !m.RidgeHold)
        {
            if(a>=0){a=Mathf.Max(0,a-.01f);b=Mathf.Min(132,b+.01f);}
            else{a-=.02f;b=Mathf.Min(-7,b+.02f);}
        }
        if(a<Expedition.Burn && m.Clock>=Expedition.Burn && !m.Manoeuvre)a=Expedition.Burn;
        if(a<Expedition.Inject && m.Clock>=Expedition.Inject && !m.Manoeuvre)a=Expedition.Inject;
        if(b>Expedition.Inject && m.Clock<Expedition.Inject)b=Expedition.Inject;
        double dt=Date(b)-Date(a);
        if(dt<.001){
            if(m.Clock>=0 && m.Clock<.01f)return Cruise(1,true).Length;
            return (Position(m.Clock,t+.5,m.Drift)-Position(m.Clock,t-.5,m.Drift)).Length;
        }
        return (Position(b,Date(b)+m.StationSeconds,m.Drift)-Position(a,Date(a)+m.StationSeconds,m.Drift)).Length/dt;
    }
}
