using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Oculus.Interaction;
using Oculus.Interaction.Input.UnityXR;
using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Hands.ProviderImplementation;
using HandSkeleton=Oculus.Interaction.Input.HandSkeleton;
using Joint=Oculus.Interaction.Input.HandJointId;

// Editor-only fixture. Supply full hand skeletons to the same two Meta sources
// used in a headset. No hand samples or simulated devices ship in the player.
public sealed class GlassReach : XRHandSubsystemProvider
{
    static Helm panel;
    static Vector3 leftGoal,rightGoal;
    static Transform tracking;
    static Vector3 Target(bool left)=>left?leftGoal:rightGoal;
    public override void Start() {}
    public override void Stop() {}
    public override void Destroy() {}
    public override void GetHandLayout(NativeArray<bool> layout)
    {
        for(int i=0;i<layout.Length;i++)layout[i]=true;
    }
    public override XRHandSubsystem.UpdateSuccessFlags TryUpdateHands(XRHandSubsystem.UpdateType type,
        ref Pose left,NativeArray<XRHandJoint> lhs,ref Pose right,NativeArray<XRHandJoint> rhs)
    {
        left=Sample(lhs,Handedness.Left);
        right=Sample(rhs,Handedness.Right);
        return XRHandSubsystem.UpdateSuccessFlags.All;
    }
    static Pose Sample(NativeArray<XRHandJoint> joints,Handedness side)
    {
        bool left=side==Handedness.Left;
        var skeleton=left?HandSkeleton.DefaultLeftSkeleton:HandSkeleton.DefaultRightSkeleton;
        var chain=new Pose[joints.Length];
        var target=Target(left);
        float yaw=(left?14:-14)+target.x*33;
        chain[1]=new Pose(Vector3.zero,Quaternion.Euler(-30-target.y*50,yaw,left?8:-8));
        for(int i=0;i<chain.Length;i++)
        {
            if(i==1)continue;
            var bone=skeleton[i];
            var pose=bone.pose;
            if(i>=12 && (i-12)%5<3)pose.rotation*=Quaternion.Euler(39,0,0);
            chain[i]=pose.GetTransformedBy(chain[bone.parent]);
        }
        Vector3 goal=tracking.InverseTransformPoint(panel.Surface.TransformPoint(Target(left)));
        Vector3 origin=goal-chain[(int)Joint.HandIndexTip].position;
        for(int i=0;i<joints.Length;i++)
        {
            var id=XRHandJointIDUtility.FromIndex(i);
            int j=id==XRHandJointID.Wrist?1:id==XRHandJointID.Palm?0:i;
            var pose=chain[j];
            pose.position+=origin;
            joints[i]=XRHandProviderUtility.CreateJoint(side,XRHandJointTrackingState.Pose|XRHandJointTrackingState.Radius,id,pose,.008f);
        }
        return new Pose(origin,chain[1].rotation);
    }

    public sealed class Trial : IDisposable
    {
        readonly XRHandSubsystem subsystem;
        readonly HandVisual[] visuals;
        readonly PilotHand left,right;
        public Trial(Starling flight)
        {
            panel=flight.Panel;
            var rig=flight.Eyes.transform.parent.parent;
            tracking=rig.Find("Tracking space");
            left=new PilotHand(panel,rig,0);
            right=new PilotHand(panel,rig,1);
            const string id="Starling-Glass";
            XRHandSubsystemDescriptor.Register(new XRHandSubsystemDescriptor.Cinfo { id=id,providerType=typeof(GlassReach) });
            var descriptors=new List<XRHandSubsystemDescriptor>();
            SubsystemManager.GetSubsystemDescriptors(descriptors);
            subsystem=descriptors.Single(d=>d.id==id).Create();
            subsystem.Start();
            // In a player the XR loader subscribes this callback at startup.
            var method=typeof(FromUnityXRHandDataSource).GetMethod("OnHandUpdate",BindingFlags.Instance|BindingFlags.NonPublic);
            foreach(var source in rig.GetComponentsInChildren<FromUnityXRHandDataSource>())
                subsystem.updatedHands+=(Action<XRHandSubsystem,XRHandSubsystem.UpdateSuccessFlags,XRHandSubsystem.UpdateType>)
                    method.CreateDelegate(typeof(Action<XRHandSubsystem,XRHandSubsystem.UpdateSuccessFlags,XRHandSubsystem.UpdateType>),source);
            visuals=rig.GetComponentsInChildren<HandVisual>();
        }
        public void Step(float z)=>Step(Helm.Center(Helm.Key.Next,z),Helm.Center(Helm.Key.Light,-.038f));
        public void Step(Vector3 lhs,Vector3 rhs,bool driveConsole=true)
        {
            leftGoal=lhs;
            rightGoal=rhs;
            subsystem.TryUpdateHands(XRHandSubsystem.UpdateType.Dynamic);
            if(driveConsole){left.Tick(subsystem.leftHand);right.Tick(subsystem.rightHand);}
        }
        public void Verify()
        {
            if(visuals.Length!=2 || !left.Tracked || !right.Tracked)throw new Exception("Expected two tracked hands");
            foreach(var visual in visuals)
            {
                if(!visual.IsVisible)throw new Exception("Invisible hand "+visual.name);
                var tip=visual.GetTransformByHandJointId(Joint.HandIndexTip).position;
                var local=panel.Surface.InverseTransformPoint(tip);
                Debug.Log("Glass | "+visual.name+" tip "+local.ToString("F3"));
                var target=Target(local.x<0);
                if(Vector3.Distance(local,target)>.016f)throw new Exception("Visible fingertip misaligned");
            }
        }
        public void Dispose()
        {
            left.Dispose(); right.Dispose();subsystem.Stop();subsystem.Destroy();
        }
    }
}
