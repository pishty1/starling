using System.IO;
using System.Collections;
using UnityEditor;
using System;
using UnityEngine;
using Oculus.Interaction.Input;

public static partial class CabinReview
{
    static readonly byte[] transmission=new byte[CrewPose.Bytes];
    static void Stage(GlassReach.Trial trial,float yaw,float pitch,float setting,float press,int instrument=6,float t=0)
    {
        var helm=pilot.Panel;
        var seat=helm.Seat;
        var control=Helm.PointOnControl(ShipSystems.Jobs[instrument].Kind,setting);
        var tip=Helm.Local(control,-.006f);
        var idle=new Vector3(-.195f,-.155f,-.124f);
        var lhs=Vector3.Lerp(idle,tip,press);
        var rhs=new Vector3(.166f,-.083f,-.098f);
        lhs.y+=.048f*Mathf.Sin(press*Mathf.PI);
        rhs+=new Vector3(.012f*Mathf.Sin(1.77f*t),.019f*Mathf.Sin(t*2.2f),-.016f*Mathf.Sin(t*.9f));
        trial.Step(lhs,rhs,false);
        var sample=helm.Link.LocalPose;
        sample.Capture(helm,pilot.Eyes.transform,pilot.HandsRig,true,true);
        Expect(sample.Tracked[0] && sample.Tracked[1],"Missing tracked glove samples");
        sample.Head=new Pose(new Vector3(yaw*.00043f,-.00057f*pitch,.0012f*pitch),Quaternion.Euler(pitch,yaw,yaw*.045f));
        sample.Instrument=instrument;
        sample.Pointer[0]=press>.97f?control:Helm.Away;
        sample.Pointer[1]=Helm.Away;
        sample.Write(transmission,0);
        var remote=helm.Link.RemotePose;
        remote.Read(transmission,0,seat==CrewSeat.Flight?6:0);
        Expect(remote.Tracked[0] && remote.Tracked[1],"Invalid joints after serializing");
        pilot.Mate.Show(remote,1);
        helm.Trip.Ship.Set(seat==CrewSeat.Flight?CrewSeat.Systems:CrewSeat.Flight,instrument%6,setting);
        var finger=pilot.Mate.Joint(0,HandJointId.HandIndexTip);
        var expected=helm.OtherSeat.position+helm.Surface.TransformPoint(lhs)-helm.Anchor.position;
        Expect(pilot.Mate.Visible && (finger.position-expected).magnitude<.016f,"Remote fingertip missed glass "+(finger.position-expected));
    }
    static void ReviewCrew(GlassReach.Trial trial)
    {
        foreach(var h in pilot.HandsRig)
            foreach(var skin in h.GetComponentsInChildren<SkinnedMeshRenderer>(true))skin.forceRenderingOff=true;
        pilot.TakeSeat(CrewSeat.Flight);
        Stage(trial,-74,5,.45f,0);
        void CheckHead(string expected)
        {
            var root=pilot.Panel.OtherSeat.Find("Other pilot");
            var faces=root.GetComponentsInChildren<MeshRenderer>();
            Expect(faces.Length==1 && faces[0].transform.IsChildOf(root.Find("Head/"+expected)),
                "Expected just the uncovered "+expected+" mesh");
            var gloves=root.GetComponentsInChildren<SkinnedMeshRenderer>();
            Expect(gloves.Length==2 && gloves[0].enabled && gloves[1].enabled,"Both hands must be visible");
            pilot.Panel.Link.RemotePose.Tracked[0]=false;
            pilot.Mate.Show(pilot.Panel.Link.RemotePose,1);
            Expect(gloves[0].enabled!=gloves[1].enabled && faces[0].enabled,"Partial loss hid the other hand or face");
            pilot.Panel.Link.RemotePose.Tracked[0]=true;
            pilot.Mate.Show(pilot.Panel.Link.RemotePose,1);
        }
        CheckHead("SystemsHead");
        Snapshot("crewmate",0,76,7,54);
        Stage(trial,-9,29,.53f,1);
        Snapshot("cooperation",0,69,15,59);
        Stage(trial,-9,29,.58f,1);
        Snapshot("crew-glass",0,47,30,50,new Vector3(-.018f,.055f,-.082f));
        pilot.TakeSeat(CrewSeat.Systems);
        Stage(trial,74,4,.54f,0,0);
        CheckHead("FlightHead");
        Snapshot("flight-mate",0,-76,7,54);
        Debug.Log("PASS | Both editor pilots have one head, two independent hands and no other body geometry");
        pilot.Panel.Link.RemotePose.Clear();
        pilot.Mate.Show(pilot.Panel.Link.RemotePose,1);
        Expect(!pilot.Mate.Visible,"Empty seat");
        Debug.Log("PASS | Paired glove aligns with other console, both seats, no local duplicate");
    }

    static IEnumerator CrewFilm(GlassReach.Trial trial)
    {
        var cam=pilot.Eyes;
        var helm=pilot.Panel;
        var trip=pilot.Trip;
        var dir="Temp/CrewFrames";
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory("Builds/Preview");
        const int w=1600,h=900;
        var image=new Texture2D(w,h,TextureFormat.RGB24,false);
        var output=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        try
        {
            Time.captureFramerate=24;
            trip.Paused=true;
            pilot.TakeSeat(CrewSeat.Flight);
            cam.aspect=16f/9;
            cam.targetTexture=output;
            for(int i=0;i<360;i++)
            {
                float t=i/24f;
                float Ramp(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
                if(i<168)
                {
                    trip.Seek(t*.21f);
                    float turn=Ramp(.25f,1.15f)-Ramp(2,2.96f);
                    float lean=Ramp(2.14f,3.72f);
                    float contact=Ramp(2.46f,3.65f)-Ramp(5.85f,6.85f);
                    float set=Mathf.Lerp(.29f,trip.Ship.Goal(6),Ramp(3.85f,5.56f));
                    float yaw=-7-67*turn+Mathf.Sin(t*2)*2;
                    float pitch=26-24*turn+7*Mathf.Sin(Mathf.PI*Ramp(1.23f,1.79f))+4*lean;
                    Stage(trial,yaw,pitch,set,contact,6,t);
                    cam.transform.localRotation=Quaternion.Euler(9-4*turn+5*lean,74+turn*3-6*lean,0);
                    cam.fieldOfView=58-2*lean;
                }
                else
                {
                    bool systems=i>=264;
                    if(i==168 || i==264)
                    {
                        pilot.TakeSeat(systems?CrewSeat.Systems:CrewSeat.Flight);
                        helm.Link.RemotePose.Clear();
                        pilot.Mate.Show(helm.Link.RemotePose,1);
                    }
                    float a=systems?11:7;
                    trip.Seek((systems?3:0)*Voyage.Leg+(t-a)*.26f);
                    float up=Ramp(a+.16f,a+1.73f);
                    float zoom=Ramp(a+.51f,a+2.02f);
                    cam.fieldOfView=65-29*zoom;
                    cam.transform.localRotation=Quaternion.Euler(-5-27*up,(systems?1:-1)*(15+39*up),0);
                }
                helm.Paint();
                cam.Render();RenderTexture.active=output;
                image.ReadPixels(new Rect(0,0,w,h),0,0);
                image.Apply();
                File.WriteAllBytes($"{dir}/{i:D4}.jpg",image.EncodeToJPG(94));
                RenderTexture.active=prev;
                yield return null;
            }
            FileUtil.MoveFileOrDirectory(dir,"Builds/Preview/Crew-"+DateTime.UtcNow.Ticks);
            Debug.Log("PASS | Copilot motion and both canopy displays captured");
        }
        finally
        {
            cam.targetTexture=null;Time.captureFramerate=0;
            RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(output);
            UnityEngine.Object.Destroy(image);
        }
    }
}
