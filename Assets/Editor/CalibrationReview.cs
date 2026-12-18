using System;
using UnityEngine;

public static class CalibrationReview
{
    static void Expect(bool ok,string issue){if(!ok)throw new Exception(issue);}
    public static void Run(Starling game, Action<string> capture)
    {
        var ship=game.Trip.Ship;
        var panel=game.Panel;
        var start=new float[12];
        float initial=ship.Efficiency;
        for(int i=0;i<12;i++)start[i]=ship.Setting(i);
        for(int i=0;i<12;i++)
        {
            var seat=(CrewSeat)(i/6);
            int j=i%6;
            if(panel.Seat!=seat)game.TakeSeat(seat);
            panel.Touch(0,Helm.PanelCentre(j));
            Expect(panel.Selected==i,"Seat mapping "+i);
            var kind=ShipSystems.Jobs[i].Kind;
            var bad=Helm.PointOnControl(kind,ship.Goal(i)>.5f?.1f:.9f);
            var target=Helm.PointOnControl(kind,ship.Goal(i));
            panel.Touch(0,bad);
            Expect(panel.Dragging(0) && !ship.Tuned(i),"Could not move control "+i);
            panel.Drag(1,target);
            Expect(!ship.Tuned(i),"Second hand stole the drag");
            if(i==1)capture("roll");
            if(i==6)capture("reactor");
            if(i==8)capture("phase");
            panel.Drag(0,target);
            panel.Release(0);
            Expect(Mathf.Abs(ship.Setting(i)-ship.Goal(i))<.001f,"Wrong value "+i);
            panel.Drag(0,bad);
            Expect(ship.Tuned(i),"Stale drag");
            panel.Touch(1,new Vector2(375,291));
            Expect(ship.Setting(i)<ship.Goal(i),"Nudge down");
            panel.Touch(1,new Vector2(585,291));
            Expect(Mathf.Abs(ship.Setting(i)-ship.Goal(i))<.001f,"Nudge up");
            panel.Touch(1,new Vector2(480,291));
            Expect(panel.Selected<0,"Done");
        }
        Expect(ship.ReadyCount()==12 && ship.Efficiency>initial && ship.Efficiency==1 && ship.Pace>.999f,"Full power");
        game.TakeSeat(CrewSeat.Flight);
        capture("optimal");
        for(int i=0;i<12;i++)ship.Set((CrewSeat)(i/6),i%6,start[i]);
        var load=new ShipSystems();
        for(int i=0;i<12;i++)load.Set((CrewSeat)(i/6),i%6,load.Goal(i));
        load.Advance(4,1,1);
        Expect(load.ReadyCount(0,6)==5 && load.ReadyCount(6,6)==5,"Two jobs on new approach");
        load.Advance(4,1,2);
        Expect(!load.Tuned(4) && !load.Tuned(6),"Power demand");
        for(int step=0;step<1200;step++)
        {
            load.Advance(5,step/7%6,step/21%3);
            for(int j=0;j<12;j++)Expect(load.Goal(j)>=.1f && load.Goal(j)<=.95f,"Target outside scale");
        }
        Debug.Log("PASS | 12 jobs, exclusive drag, nudges, demand changes and full efficiency");
        Loopback();
    }

    static void Loopback()
    {
        using var host=new CrewLink();
        using var guest=new CrewLink();
        var flight=new ShipSystems();
        var systems=new ShipSystems();
        var a=new CrewLink.Route {time=43.5f,speed=2,paused=true};
        var b=new CrewLink.Route();
        flight.Set(CrewSeat.Flight,1,.23f);
        flight.Set(CrewSeat.Systems,3,.77f);
        flight.Advance(4,1,2);
        void Until(Func<bool> ok)
        {
            float end=Time.realtimeSinceStartup+3;
            while(!ok() && Time.realtimeSinceStartup<end)
            {
                host.Exchange(flight,ref a);guest.Exchange(systems,ref b);
                System.Threading.Thread.Sleep(4);
            }
            Expect(ok(),"Local test failed "+host.Status+"/"+guest.Status+" "+host.Message+"/"+guest.Message);
        }
        host.Host("127.0.0.1");
        guest.Join("127.0.0.1");
        host.LocalPose.Valid=guest.LocalPose.Valid=true;
        host.LocalPose.Head=new Pose(new Vector3(.051f,.013f,-.007f),Quaternion.Euler(15,81,-5));
        guest.LocalPose.Head=new Pose(new Vector3(.023f,-.085f,.08f),Quaternion.Euler(12,-69,0));
        guest.LocalPose.Tracked[1]=true;
        guest.LocalPose.Instrument=7;
        for(int i=0;i<CrewPose.Joints;i++)
            guest.LocalPose.Hands[1][i]=new Pose(new Vector3(.01f,-.25f,.33f+i*.005f),Quaternion.Euler(i,0,6));
        Until(()=>host.Status==CrewLink.Phase.Confirm);
        Expect(!host.RemotePose.Valid && !guest.RemotePose.Valid,"Pose before acceptance");
        Expect(!guest.Paired && systems.Setting(1)==.50f && guest.Number==host.Number,"Premature data");
        host.Accept();
        Until(()=>guest.Guest);
        Expect(b.speed==2 && b.paused && Mathf.Abs(b.time-a.time)<.01f,"Route state");
        Expect(Mathf.Abs(systems.Setting(9)-.77f)<.001f && Mathf.Abs(systems.Goal(6)-flight.Goal(6))<.003f,"First sync");
        systems.Set(CrewSeat.Systems,1,.12f);
        systems.Set(CrewSeat.Flight,1,.99f);
        flight.Set(CrewSeat.Flight,0,.86f);
        Until(()=>Mathf.Abs(flight.Setting(7)-.12f)<.001f && Mathf.Abs(systems.Setting(0)-.86f)<.001f);
        Expect(Mathf.Abs(flight.Setting(1)-.23f)<.001f,"Guest overwrote pilot");
        Expect(guest.RemotePose.Fresh && host.RemotePose.Fresh && host.RemotePose.Instrument==7,"Missing crew");
        Expect(Quaternion.Angle(guest.RemotePose.Head.rotation,host.LocalPose.Head.rotation)<.1f,"Head direction");
        Expect(host.RemotePose.Tracked[1] && !host.RemotePose.Tracked[0],"Wrong glove");
        for(int i=0;i<CrewPose.Joints;i++)
            Expect(Vector3.Distance(host.RemotePose.Hands[1][i].position,guest.LocalPose.Hands[1][i].position)<.001f,"Joint mismatch");
        guest.LocalPose.Tracked[1]=false;guest.LocalPose.Instrument=2;
        Until(()=>!host.RemotePose.Tracked[1]);
        Expect(host.RemotePose.Instrument==-1,"Foreign selection");
        a.mission=new Expedition();b.mission=new Expedition();
        var mission=a.mission;
        mission.Begin();
        mission.Axis=mission.Aim;
        Until(()=>b.mission.Docked && b.mission.Aligned);
        b.mission.Power=b.mission.Demand;
        Until(()=>mission.Ready);
        Expect(mission.Commit(),"Paired release");
        mission.Advance(3,3);
        Until(()=>b.mission.Countdown==2 && b.mission.Altitude==0);
        mission.Advance(14,1);
        Until(()=>b.mission.Launching && b.mission.Altitude>0 && Mathf.Abs(b.mission.Altitude-mission.Altitude)<1);
        for(int i=0;i<2;i++){
            mission.Advance(77,1);
            mission.Axis=mission.Aim;
            Until(()=>b.mission.Manoeuvre && b.mission.Burns==i && b.mission.Aligned);
            Expect(!mission.Commit(),"Paired burn without engineer");
            b.mission.Power=b.mission.Demand;
            Until(()=>mission.Ready);
            Expect(mission.Commit(),"Paired burn");
            Until(()=>b.mission.Burns==i+1);
        }
        Debug.Log("PASS | Flight and Systems separately armed and executed both Earth burns");
        mission.Advance(34,1);
        Until(()=>b.mission.Phase=="LUNAR FLYBY" && Mathf.Abs(b.mission.Clock-mission.Clock)<.003f);
        mission.Advance(79,1);
        Until(()=>b.mission.Phase=="SATURN APPROACH");
        Debug.Log("PASS | Two peers released from Earth and reached Saturn via Moon");
        mission.Advance(20,1);
        Until(()=>b.mission.ShieldPrompt);
        b.mission.Operate(true);Until(()=>mission.Protected && b.mission.Protected);
        for(int i=0;i<1200 && !mission.Alarm;i++)mission.Advance(.05f,1);
        Until(()=>b.mission.Alarm && b.mission.Warning==mission.Warning);
        b.mission.Operate(true);Until(()=>mission.Restored && b.mission.Restored);
        mission.Advance(200,1);
        for(int i=0;i<5;i++)
        {
            mission.Advance(220,1);
            if(i==0)
            {
                mission.SetDate(new DateTime(2026,12,15));mission.Accelerated=true;mission.Advance(3,1);
                Until(()=>b.mission.Accelerated && Math.Abs(mission.Epoch-b.mission.Epoch)<.01);
            }
            if(i==1)
            {
                mission.Axis=mission.Aim;
                Until(()=>b.mission.RidgeHold && b.mission.Aligned);
                b.mission.Power=b.mission.Demand;
                Until(()=>mission.Locked);
                mission.Advance(220,1);
            }
            mission.Axis=i<2?mission.Aim:Expedition.Veins[i-2];
            Until(()=>b.mission.Waiting && b.mission.Gate==mission.Gate && b.mission.Cargo==mission.Cargo &&
                Mathf.Abs(b.mission.Axis-mission.Axis)<.001f);
            b.mission.Power=b.mission.Demand;
            if(i==1)
            {
                Until(()=>mission.Locked && b.mission.Locked);
                Expect(b.mission.Deploy(),"Engineer gear command");
                Until(()=>mission.Gear>0);
                mission.Advance(3,1);
                Until(()=>b.mission.Gear>=1);
            }
            Until(()=>mission.Ready);
            Expect(mission.Commit() && !mission.Accelerated,"Paired commit or clock reset failed");
            if(i>=2)
            {
                mission.Advance(1,1);
                Until(()=>b.mission.Drill>0);
                mission.Advance(5,1);
                Until(()=>b.mission.Cargo==mission.Cargo);
            }
        }
        Expect(b.mission.Complete && b.mission.Grams==mission.Grams,"Remote sample storage");
        Debug.Log("PASS | Two TCP peers traded survey, landing, drilling and cargo updates");
        guest.Close();
        Until(()=>!host.Busy);
        Expect(!host.RemotePose.Valid && !guest.RemotePose.Valid,"Stale crew on disconnect");
        Debug.Log("PASS | Head and 26 joints through approval, tracking loss, seat filtering and disconnect");
        Debug.Log("PASS | Two TCP peers on loopback, approval, environment, both seats, disconnect");
    }
}
