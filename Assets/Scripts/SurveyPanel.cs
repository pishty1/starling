using UnityEngine;

public sealed partial class Helm
{
    bool instruments;
    int rail=-1,lastGate=-1,lastCargo;
    float exitUntil;
    bool MissionPanel=>Trip.Mission.Active && !instruments && Selected<0 && !Help;
    bool Own(int i)=>!Link.Paired || i==(int)Seat;
    static readonly Rect Execute=new(346,259,268,60);
    void SynchronizeSurvey()
    {
        var m=Trip.Mission;
        int gate=m.Manoeuvre?-3:m.Outbound?-2:m.Active?m.Gate:-1;
        if(lastGate!=gate)
        {
            if(m.Manoeuvre)solarOpen=false;
            instruments=false;rail=-1;CloseTuner();lastGate=gate;
        }
        if(m.Active && m.Cargo!=lastCargo && m.Cargo!=0)Sound(m.Complete?1.8f:1.42f);
        lastCargo=m.Cargo;
    }
    bool SurveyTouch(int hand,Vector2 p)
    {
        if(!MissionPanel || (!Face.Contains(p)&&!Lower.Contains(p)))return false;
        var m=Trip.Mission;
        if((!m.Waiting && !m.Guiding) || m.Drill>0 || finger>=0)return true;
        if(Execute.Contains(p) && m.Guiding && !Trip.Paused && m.Gear<1)
        {
            if(Own(1) && m.Deploy())Sound(.76f);
            return true;
        }
        if(Execute.Contains(p) && Own(0))
        {
            if(Trip.Paused)Trip.Paused=false;
            else if(m.Commit())Sound(1.45f);
            else {Sound(.72f);computer.Say("reject",Muted);}
            return true;
        }
        int which=p.y<113?0:1;
        if(!m.Complete && Face.Contains(p) && p.y>=45 && Own(which))
        {
            rail=which;finger=hand;Drag(hand,p);Sound(1.08f);
        }
        return true;
    }
    void MoveRail(Vector2 p)
    {
        var m=Trip.Mission;
        if((!m.Waiting && !m.Guiding) || m.Drill>0 || !Own(rail) || !Face.Contains(p)){Release(finger);return;}
        float value=Mathf.Clamp01((p.x-358)/244);
        // Magnetic detents give a seated fingertip room to lift away.
        if(rail==0)
        {
            m.Axis=value;
            if(m.Aligned)m.Axis=m.Aim;
        }
        else m.Power=Mathf.Abs(value-m.Demand)<.066f?m.Demand:value;
    }
    static readonly Color[] Ores={Peach,Mint,Lilac};
    void SurveyGlass(bool flight)
    {
        var m=Trip.Mission;
        Box(330,6,300,180,Ink);Box(330,214,300,112,Ink);
        var accent=flight?Gold:Lilac;
        StationHeader(330,accent);TaskStrip(accent);
        Text(m.Phase,358,25,19,Ink);
        Text(m.Outbound?(m.Docked?"PAD 07":m.Launching?"01":m.Elapsed<31?"01":m.Elapsed<47?"02":"03"):m.Guiding?m.Height:m.Count+" / 3",594,25,15,Ink,true);
        if(m.Launching && !m.Docked)
        {
            bool count=m.Countdown>0;
            Text(count?"IGNITION SEQUENCE":"ALTITUDE",480,67,17,White,true);
            Text(count?"T - 0"+m.Countdown:m.Height,480,105,30,count?Gold:Ice,true);
            Bars(355,136,36,7,count?1-m.Countdown/5f:m.Climb,accent,10);
            Text(Trip.Paused?"ON HOLD":count?"STAND BY":m.VerticalSpeed.ToString("N0")+(m.Returning?" M/S   DOWN":" M/S   UP"),480,164,15,Lilac,true);
            Text(count || m.Returning?"EARTH   /   PAD 07":"T + "+Mathf.RoundToInt((float)MissionTrack.LaunchSeconds(m.FlightTime))+" S   SIM",480,239,17,accent,true);
            Text(m.Returning?"GUIDED DESCENT":count?(m.Countdown>2?"RETRACTING ARMS":"ENGINE IGNITION"):m.FlightTime<4?"LIFTOFF":m.FlightTime<6?"TOWER CLEAR":m.Altitude<100000?"CLIMB TO SPACE":"ORBITAL BURN",480,270,19,White,true);
            Text(Trip.Paused?"TAP RESUME":m.Returning?"FIXED SITE":Trip.Speed==0?"420 KM   /   REAL TIME":"420 KM   /   TIME LAPSE",480,302,15,Mint,true);
            return;
        }
        if(m.Outbound && !m.Docked && !m.Manoeuvre)
        {
            Text(m.Reference,480,67,21,White,true);
            Text(m.Height,480,104,m.Elapsed>=47?22:28,Ice,true);
            Bars(355,136,36,7,m.Elapsed/54,accent,10);
            Text(Trip.Paused?"ON HOLD":m.Interplanetary?"ABOVE SATURN":"ALTITUDE",480,164,16,Lilac,true);
            Text(m.Elapsed<31?"01   /   EARTH":m.Elapsed<47?"02   /   MOON":"03   /   SATURN",480,239,17,accent,true);
            if(m.Interplanetary){
                Text(MissionTrack.SolarSpeed(m).ToString("F2")+" KM/S   SUN",480,270,18,White,true);
                float u=Mathf.Clamp01((m.Clock+7)/7);
                float days=2170*30*u*u*(1-u)*(1-u)*Voyage.Rates[Trip.Speed]/70;
                Text(Trip.Paused?"SIM PAUSED":Trip.Speed==0?"REAL TIME   /   1X":days.ToString("F2")+" SIM DAYS / S",480,302,15,Mint,true);
                return;
            }
            Text(m.Elapsed<5?"ORBIT ACHIEVED":m.Elapsed<19?"OUTBOUND BURN":m.Elapsed<31?"COASTING":m.Elapsed<47?"LUNAR PASS":"TRANSFER DRIVE",480,270,20,White,true);
            Text(Trip.Paused?"TAP RESUME":"AUTOPILOT ENGAGED",480,302,15,Mint,true);
            return;
        }
        if(!m.Waiting && !m.Guiding)
        {
            Text(m.Clock<28?"TO ENCELADUS":"ENCELADUS",480,69,21,White,true);
            Text(m.Height,480,105,32,Ice,true);
            float limit=m.Gate==0?72:m.Gate==1?112:132;
            float start=m.Gate==0?0:m.Gate==1?72:112;
            Bars(355,136,36,7,(m.Clock-start)/(limit-start),accent,10);
            Text(Trip.Paused?"ON HOLD":m.Gate==0?"TO SURVEY POINT":m.Gate==1?"TO LOW HOVER":"TO TOUCHDOWN",480,165,15,Lilac,true);
            Text(m.Gate==2?"GEAR LOCKED":m.Altitude<20000?"SURVEY INBOUND":"SOUTH POLE   /   01",480,239,17,accent,true);
            Text(m.Gate==2?"LANDING LIGHTS ON":"SAMPLE THREE MINERALS",480,270,19,White,true);
            Text(Trip.Paused?"TAP RESUME":m.Gate==2?"AUTOMATIC FLARE":"AUTO HOLD AT CHECKPOINTS",480,301,15,Mint,true);
            return;
        }
        if(m.Complete)
        {
            for(int j=0;j<3;j++){
                Text(Expedition.Minerals[j],355,65+j*44,20,Ores[j]);
                Text((m.Rich&(1<<j))!=0?"SEALED   2 G":"SEALED   1 G",602,65+j*44,16,Mint,false,true);
            }
            Text("COMPLETE   /   "+m.Grams+" G STORED",480,237,19,Gold,true);
        }
        else
        {
            for(int row=0;row<2;row++)
            {
                bool first=row==0;
                bool match=first?m.Aligned:m.Balanced;
                float y=91+row*65;
                float value=first?m.Axis:m.Power;
                var c=match?Mint:first?Gold:Ice;
                string job=m.Manoeuvre?(first?"BURN PITCH":"DELTA V"):m.Docked?(first?"LAUNCH AZIMUTH":"LIFT THRUST"):first?(m.Gate==0?"SCAN BEARING":m.Gate==1?"LATERAL TRIM":"ARM REACH"):
                    (m.Gate==0?"SPECTROMETER":m.Gate==1?"BRAKE THRUST":"DRILL POWER");
                Text(job,358,y-31,18,c);
                Text(m.Manoeuvre?(first?m.Pitch.ToString("+0.0;-0.0;0")+" DEG":m.Delta.ToString("F0")+" M/S"):m.Guiding?(first?m.Drift.ToString("+0.0;-0.0;0")+" M":Pc(value)):Link.Paired?(first?"FLIGHT":"SYSTEMS"):Pc(value),610,y-31,16,White,false,true);
                Cap(353,y-5,254,10,Graph,true,true);
                if(value>.025f)Box(358,y-3,value*244,6,c);
                for(int j=0;j<=20;j++)Box(358+j*12.2f,y-9,1.4f,j%5==0?18:5,White);
                if(m.Surface && first)
                {
                    for(int j=0;j<3;j++)
                        Round(343+244*Expedition.Veins[j],y-9,30,18,6,m.Stored(j)?Slate:Ores[j]);
                }
                else Round(343+244*(first?m.Aim:m.Demand),y-9,30,18,6,Mint);
                float x=358+value*244;
                Round(x-8,y-16,16,32,6,Ink);Round(x-5,y-14,10,28,5,White);
            }
            if(m.Surface)
            {
                for(int j=0;j<3;j++){
                    float x=383+97*j;
                    Text(Expedition.Minerals[j],x,234,14,m.Stored(j)?Mint:Ores[j],true);
                    Box(x-39,247,78,4,m.Stored(j)?Mint:j==m.Sample?White:Slate);
                }
            }
            else if(m.Guiding)
            {
                Text(Trip.Paused?"HOLD":m.Waiting?"42 M   /   LOW HOVER":m.Clock<=Expedition.Ridge?"01   /   CLEAR RIDGE":"02   /   LINE UP PAD",480,235,16,Ice,true);
                if(!Trip.Paused)
                {
                    if(!m.Locked)
                    {
                        Text(!m.Aligned?"FLIGHT   /   TRIM":"SYSTEMS   /   BRAKE",480,278,18,Gold,true);
                        Text("MOVE WHITE INTO GREEN",480,306,14,White,true);return;
                    }
                    if(!m.Waiting)
                    {
                        Text("COURSE LOCKED",480,275,20,Mint,true);
                        Bars(357,302,32,7.8f,Mathf.Repeat((m.Clock-72)/20,1),Ice,7);return;
                    }
                    if(m.Gear<1)
                    {
                        if(m.Gear>0){
                            Text("GEAR EXTENDING",480,277,18,White,true);
                            Bars(357,302,32,7.8f,m.Gear,Mint,9);
                        }
                        else if(flight && Link.Paired)Text("AWAITING SYSTEMS",480,288,18,Gold,true);
                        else SoftKey(Execute,"DEPLOY GEAR",Gold,19);
                        return;
                    }
                }
            }
            else if(m.Manoeuvre){
                double r=m.Prediction;
                string outcome=double.IsInfinity(r)?"ESCAPE":(m.Insertion?"LOW ":"HIGH ")+(r-6371).ToString("N0")+" KM";
                Text(outcome,480,236,17,m.Locked?Mint:Gold,true);
            }
            else Text(m.Docked?"SET BOTH TO GREEN":"SLIDE WHITE INTO GREEN",480,236,17,White,true);
        }
        if(m.Drill>0)
        {
            Text(m.Drill<3?"DRILLING":"SEALING CORE",480,278,18,White,true);
            Bars(355,300,36,7,m.Drill/Expedition.Cycle,Mint,9);
        }
        else if(Trip.Paused||m.Ready||m.Complete)
        {
            if(!flight && Link.Paired)Text("AWAITING FLIGHT",480,289,18,Mint,true);
            else if(!Trip.Paused && m.Surface && !m.Complete)
            {
                SoftKey(Execute,m.Quiet?"EXTRACT    2 G":"EXTRACT    1 G",m.Quiet?Mint:Gold,20);
                Bars(357,306,32,7.8f,m.Flow,Ink,5);
            }
            else SoftKey(Execute,Trip.Paused?"RESUME":m.Action,Mint,21);
        }
        else {
            Cap(344,264,33,49,Lilac,true,false);
            Box(381,264,13,49,Peach);
            Cap(398,264,218,49,Slate,false,true);
            Text(!m.Aligned?(m.Surface?"SELECT A CORE":"ALIGN TOP RAIL"):"MATCH LOWER RAIL",502,289,19,Gold,true);
        }
    }
}
