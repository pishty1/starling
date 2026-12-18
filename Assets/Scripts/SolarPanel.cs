using UnityEngine;
using System;
using System.Globalization;

public sealed partial class Helm
{
    bool solarOpen,steering,calendar;
    static readonly string[] commands={"HOLO","ZOOM -","ZOOM +","HELM","CLOCKS","DATES"};
    static readonly string[] direction={"LEFT","UP","RIGHT","BANK L","DOWN","BANK R"};
    static readonly Rect HelmTab=new(17,278,179,44),LabelTab=new(202,278,100,44);
    static readonly Rect Align=new(18,122,133,55),LeaveHelm=new(161,122,141,55);
    static readonly Rect ReturnPad=new(17,11,284,49);
    public bool Mapping=>Map.Visible && Trip.Mission.Active;
    static readonly Rect SolarTab=new(18,221,175,52),HoloTab=new(199,221,103,52);
    static readonly Rect[] DateKeys={
        new(17,221,90,48),new(115,221,90,48),new(213,221,90,48),
        new(17,276,90,46),new(115,276,90,46),new(213,276,90,46),
        new(339,254,282,62)};
    static readonly string[] LabelsSolar={"- YEAR","- MO","START","+ YEAR","+ MO","NOW","BACK TO TASK"};
    // Cache the actual ecliptic tracks. One scale for both planets.
    static Vector2[] Track(int id,double duration)
    {
        var points=new Vector2[97];
        for(int i=0;i<points.Length;i++)points[i]=SolarSystem.Position(id,i*duration*SolarSystem.Day/96).Ecliptic;
        return points;
    }
    static readonly Vector2[] satPath=Track(699,10759.22),earthPath=Track(399,365.256);
    bool CanSetDate=>!Trip.Mission.Outbound && !Link.Guest && Trip.Mission.Waiting && Trip.Mission.Drill==0;
    void SolarKey()
    {
        Box(10,214,300,112,Ink);
        SoftKey(SolarTab,"SOLAR MAP",Lilac,19);
        SoftKey(HoloTab,Map.Visible?"HOLO OFF":"HOLO ON",Map.Visible?Gold:Ice,15);
        SoftKey(HelmTab,"HELM / CLOCKS",Ice,16);
        SoftKey(LabelTab,"LABELS",Map.Labels?Mint:Lilac,15);
    }
    bool SolarTouch(int hand,Vector2 p)
    {
        if(!solarOpen)
        {
            if(finger<0 && HoloTab.Contains(p)){Map.Toggle();Sound(1.15f);return true;}
            if(finger<0 && LabelTab.Contains(p)){Map.Labels=!Map.Labels;Sound(1);return true;}
            if(finger>=0 || (!SolarTab.Contains(p) && !HelmTab.Contains(p)))return false;
            steering=HelmTab.Contains(p);calendar=false;solarOpen=true;
            if(!steering){if(!Map.Visible)Map.Toggle();computer.Say("map",Muted);}
            Sound(1.2f);return true;
        }
        if(p.x>630 || p.y>326)return false;
        if(steering){
            if(DateKeys[6].Contains(p)){solarOpen=steering=false;return true;}
            if(LeaveHelm.Contains(p)){steering=false;if(!Map.Visible)Map.Toggle();return true;}
            if(Link.Guest)return true;
            var m=Trip.Mission;
            if(ReturnPad.Contains(p) && m.ReturnToPad()){solarOpen=steering=false;return true;}
            if(Align.Contains(p))m.Level();
            for(int j=0;j<6;j++)if(DateKeys[j].Contains(p))
                m.Turn(j==1?-10:j==4?10:0,j==0?-15:j==2?15:0,j==3?10:j==5?-10:0);
            Sound(1.09f);return true;
        }
        if(p.x<155 && p.y<186){Map.ResetView();Sound(1);return true;}
        if(p.x<310 && p.y<186){Map.Cycle(Trip.Mission);Sound(1.17f);return true;}
        for(int i=0;i<DateKeys.Length;i++)if(DateKeys[i].Contains(p))
        {
            if(i==6){if(calendar)calendar=false;else solarOpen=false;Sound(1);return true;}
            if(!calendar){
                if(i==0)Map.Toggle();
                if(i==1 || i==2)Map.Magnify(i==1?-1:1);
                if(i==3)steering=true;
                if(i==4)Map.TogglePalm(1-hand);
                if(i==5 && CanSetDate)calendar=true;
                Sound(1.16f);return true;
            }
            if(!CanSetDate)return true;
            DateTime now=Trip.Orbit.Date;
            // UTC to approximate TDB for the current leap-second count.
            var date=i==2?SolarSystem.Start:i==5?DateTime.UtcNow.AddSeconds(69.184):
                now.AddMonths(i==0?-12:i==1?-1:i==3?12:1);
            Trip.Mission.SetDate(date);Trip.Seek(3*Voyage.Leg);Sound(1.24f);
            return true;
        }
        return true;
    }
    void SolarGlass()
    {
        var s=Trip.Orbit;
        for(int i=0;i<2;i++)
        {
            Box(10+320*i,6,300,180,Ink);
            Box(10+320*i,214,300,112,Ink);
        }
        if(steering){FlightGlass();return;}
        var origin=new Vector2(95,96);
        Vector2 PointAU(Vector2 a)=>origin+a*7.8f;
        void Trace(Vector2[] path,Color c)
        {
            for(int i=1;i<path.Length;i++)Line(PointAU(path[i-1]),PointAU(path[i]),1.4f,c);
        }
        Trace(satPath,Graph);Trace(earthPath,Slate);
        var sat=PointAU(s.Saturn.Ecliptic);var home=PointAU(s.Earth.Ecliptic);
        var m=Trip.Mission;
        var ship=m.Location;
        Vector2 from=PointAU(MissionTrack.Cruise(0).Ecliptic);
        for(int j=1;j<=48;j++){
            var to=PointAU(MissionTrack.Cruise(j/48.0).Ecliptic);
            if(j%2==1 || j<=Map.Fraction*48)Line(from,to,1.55f,j<=Map.Fraction*48?Mint:Gold);
            from=to;
        }
        Spot(origin,4,Gold);Spot(home,3,Ice);Spot(sat,6,Peach);
        Line(sat-new Vector2(9,-3),sat+new Vector2(9,-3),2,Gold);
        Ring(PointAU(ship.Ecliptic),7,2,Mint);
        Text("YOU",189,31,16,Mint);
        Text("EARTH",189,58,15,Ice);
        Text("SATURN",189,81,15,Peach);
        Text("10 AU",174,106,13,Lilac);Box(221,105,78,2,Lilac);
        SoftKey(new Rect(18,138,121,38),"RESET",Lilac,14);
        SoftKey(new Rect(164,123,138,53),"NEXT VIEW",Ice,15);
        Cap(334,10,292,32,Gold,true,true);
        Text(Map.Title(m),480,26,17,Ink,true);
        string Range(double km)=>km>=1000000?(km/SolarSystem.AU).ToString("F4",CultureInfo.InvariantCulture)+" AU":km.ToString("N0",CultureInfo.InvariantCulture)+" KM";
        void Row(string text,string value,int y,Color color){
            Text(text,344,y,15,color);Text(value,616,y,16,White,false,true);
        }
        if(Map.Selection!=null)Row(Map.Selection,Range(Map.Range(m)),61,Gold);
        else Row("FROM EARTH",Range((ship-s.Earth).Length),61,Ice);
        Row("FROM SATURN",Range((ship-s.Saturn).Length),85,Peach);
        Row("FROM SUN",Range(ship.Length),109,Gold);
        Row("SUN FRAME",MissionTrack.SolarSpeed(m).ToString("F2",CultureInfo.InvariantCulture)+" KM/S",133,Mint);
        Row("LIGHT TO EARTH",((ship-s.Earth).Length/299792.458).ToString("F1",CultureInfo.InvariantCulture)+" S",158,Lilac);
        Text(s.Date.ToString("dd MMM yyyy   HH:mm",CultureInfo.InvariantCulture).ToUpperInvariant()+" TDB",480,234,16,White,true);
        for(int i=0;i<6;i++){
            string label=calendar?LabelsSolar[i]:i==0?(Map.Visible?"HIDE":"SHOW"):i==4?(Map.Palm?"FRONT":"PALM"):commands[i];
            SoftKey(DateKeys[i],label,i==5 && !CanSetDate?Slate:i==0?Gold:Ice,15);
        }
        SoftKey(DateKeys[6],calendar?"BACK TO MAP":"BACK TO TASK",Mint,19);
    }
    void FlightGlass()
    {
        var m=Trip.Mission;
        var a=m.Attitude;
        if(m.Insertion && !Link.Guest)SoftKey(ReturnPad,"RETURN TO PAD 07",Peach,17);
        else Text(Link.Guest?"FLIGHT HAS HELM":"SHIP ATTITUDE",160,34,19,Gold,true);
        for(int i=0;i<3;i++){
            float x=63+97*i;
            Text(i==0?"YAW":i==1?"PITCH":"BANK",x,76,14,Lilac,true);
            Text(Mathf.RoundToInt(i==0?Mathf.DeltaAngle(0,a.y):i==1?-a.x:-a.z)+" DEG",x,99,16,White,true);
        }
        SoftKey(Align,"ALIGN",Gold,17);SoftKey(LeaveHelm,"SOLAR MAP",Ice,17);
        for(int i=0;i<6;i++)SoftKey(DateKeys[i],direction[i],Link.Guest?Slate:i==1||i==4?Peach:Ice,16);
        Text(m.EarthUTC.ToString("dd MMM yyyy",CultureInfo.InvariantCulture).ToUpperInvariant()+"   UTC",480,26,18,Gold,true);
        Text("EARTH",348,62,16,Ice);Text("SHIP",348,99,16,Mint);
        Text(m.EarthUTC.ToString("HH:mm:ss.fff",CultureInfo.InvariantCulture),610,62,22,White,false,true);
        Text(m.ShipUTC.ToString("HH:mm:ss.fff",CultureInfo.InvariantCulture),610,99,22,White,false,true);
        Text("SHIP OFFSET",348,142,15,Lilac);
        Text((m.ClockDifference*1000).ToString("+0.000;-0.000;0.000",CultureInfo.InvariantCulture)+" MS",610,142,16,White,false,true);
        Text(Trip.Paused?"PAUSED":m.Accelerated?"TIME LAPSE 600X":Trip.Speed==0?"REAL TIME   /   1X":"TIME LAPSE",480,233,17,Gold,true);
        SoftKey(DateKeys[6],"BACK TO TASK",Mint,19);
    }
}
