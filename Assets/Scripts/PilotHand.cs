using Oculus.Interaction;
using Oculus.Interaction.PoseDetection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Hands;
using Key = Helm.Key;

// A press is armed only in front of the glass. Retreat before pressing again.
// Losing tracking or returning from a system gesture always disarms the hand.
public sealed class PressGate
{
    bool armed, released;
    public void Reset() { armed=released=false; }
    public bool Update(float depth, bool pinch, bool near)
    {
        if(depth<-.029f)armed=true;
        bool contact=near && depth>=-.008f && depth<.035f && armed;
        if(depth>=-.008f)armed=false;
        bool click=pinch && released && !near;
        released=!pinch;
        return contact || click;
    }
}

public sealed class PilotHand : System.IDisposable
{
    readonly int index;
    readonly Helm helm;
    readonly Transform tracking;
    readonly PressGate gate=new();
    readonly IActiveState[] poses;
    readonly InputAction[] micro=new InputAction[5];
    static readonly string[] PoseNames={"STOP","THUMBS UP","THUMBS DOWN","SCISSORS","L POSE","ROCK","PAPER","FORWARD SWIPE"};
    static readonly string[] Swipes={"swipeLeft","swipeRight","swipeForward","swipeBackward","tapThumb"};
    static readonly string[] Labels={"SWIPE LEFT","SWIPE RIGHT","SWIPE FORWARD","SWIPE BACK","THUMB TAP"};
    int held=-1;
    float since,readUntil;
    bool used,remoteDrag,mapArmed;
    Vector2 aim=Helm.Away;
    public string Status {get; private set;}
    public bool Tracked {get; private set;}

    public PilotHand(Helm console,Transform rig,int side)
    {
        index=side;
        helm=console;
        tracking=rig.Find("Tracking space");
        var root=rig.Find(side==0?"Port":"Starboard");
        IActiveState Pose(string name)=>root.Find(name+"Pose").GetComponent<ActiveStateGroup>();
        poses=new IActiveState[]{Pose("Stop"),Pose("ThumbsUp"),Pose("ThumbsDown"),Pose("Scissors"),
            Pose("L"),Pose("Rock"),Pose("Paper"),root.Find("SwipeForwardGesture").GetComponent<SequenceActiveState>()};
        string hand=side==0?"{LeftHand}":"{RightHand}";
        for(int i=0;i<micro.Length;i++)
        {
            micro[i]=new InputAction(Swipes[i],InputActionType.Button,"<MetaHandMicrogesture>"+hand+"/"+Swipes[i]);
            micro[i].Enable();
        }
    }
    public void Dispose() { foreach(var action in micro)action.Dispose(); }
    public void Lost()
    {
        helm.Map.DropHand(index);mapArmed=false;
        Tracked=false; aim=helm.Pointer[index]=Helm.Away;
        held=-1; Status=null; gate.Reset();helm.Release(index);
    }
    void Report(string status)
    {
        Status=(index==0?"L   /   ":"R   /   ")+status;
        readUntil=Time.unscaledTime+.46f;
    }
    public void Tick(XRHand hand)
    {
        var device=index==0?MetaAimHand.left:MetaAimHand.right;
        var flags=device==null?MetaAimFlags.None:(MetaAimFlags)device.aimFlags.ReadValue();
        if(!hand.isTracked || (flags&(MetaAimFlags.SystemGesture|MetaAimFlags.MenuPressed))!=0 ||
           !hand.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var tip))
        {
            Lost();return;
        }
        Tracked=true;
        if(hand.GetJoint(XRHandJointID.Palm).TryGetPose(out var palm) ||
            hand.GetJoint(XRHandJointID.Wrist).TryGetPose(out palm))
            helm.Map.PalmPose(index,tracking.TransformPoint(palm.position));
        else helm.Map.DropHand(index);
        if(helm.Map.Support(index)){
            aim=helm.Pointer[index]=Helm.Away;gate.Reset();mapArmed=false;held=-1;
            if(helm.Dragging(index))helm.Release(index);
            return;
        }
        if(Time.unscaledTime>readUntil)Status=null;
        var local=helm.Surface.InverseTransformPoint(tracking.TransformPoint(tip.position));
        var point=Helm.Project(local);
        bool near=local.z>-.085f && new Rect(-35,-35,1030,470).Contains(point);
        bool pinch=(flags&MetaAimFlags.IndexPinching)!=0;
        bool start=pinch && mapArmed;
        mapArmed=!pinch;
        bool mapping=helm.Mapping && (!near || helm.Map.Dragging(index));
        if(!mapping || (flags&MetaAimFlags.Valid)==0)helm.Map.Cancel(index);
        if((flags&MetaAimFlags.Valid)!=0)
        {
            var ray=new Ray(tracking.TransformPoint(device.devicePosition.ReadValue()),
                tracking.TransformDirection(device.deviceRotation.ReadValue()*Vector3.forward));
            var p=helm.Aim(ray);
            if(Helm.Pane(p) && !helm.Map.Dragging(index)){mapping=false;helm.Map.Cancel(index);}
            if(mapping && !helm.Dragging(index) &&
               helm.Map.Point(index,ray,tracking.TransformPoint(tip.position),pinch,start)){
                aim=helm.Pointer[index]=Helm.Away;gate.Reset();held=-1;return;
            }
            if(p==Helm.Away || aim==Helm.Away || Vector2.Distance(p,aim)>95)aim=p;
            else if(!pinch || helm.Dragging(index))aim=Vector2.Lerp(aim,p,1-Mathf.Exp(-30*Time.unscaledDeltaTime));
        }
        else aim=Helm.Away;
        var projected=near?point:aim;
        helm.Pointer[index]=projected;
        Key hover=helm.At(projected);
        bool fired=gate.Update(local.z+helm.ContactDepth(point),pinch,near);
        if(helm.Dragging(index))
        {
            if(remoteDrag?(!pinch||aim==Helm.Away):(local.z+helm.ContactDepth(point)<(helm.OnSurveyRail(index)?-.012f:-.025f)||local.z>.06f))helm.Release(index);
            else helm.Drag(index,remoteDrag?aim:point);
        }
        else if(fired)
        {
            remoteDrag=!near;
            helm.Touch(index,projected);
        }

        int pose=-1;
        for(int i=0;i<poses.Length;i++) if(poses[i].Active){pose=i;break;}
        if(poses[7].Active)pose=7;
        if(pose>=0)Report(PoseNames[pose]);
        if(pinch)Report("INDEX PINCH");
        else if((flags&MetaAimFlags.MiddlePinching)!=0)Report("MIDDLE PINCH");
        else if((flags&MetaAimFlags.RingPinching)!=0)Report("RING PINCH");
        else if((flags&MetaAimFlags.LittlePinching)!=0)Report("LITTLE PINCH");

        // Only deliberate poses over the centre display can command the pilot.
        // On the gesture page the user can experiment without altering the route.
        bool shortcut=helm.Selected<0 && !helm.Help && hover==Key.Plot && !pinch;
        int candidate=shortcut && pose>=0 && pose<3?pose:-1;
        if(candidate!=held){held=candidate;since=Time.unscaledTime;used=false;}
        if(held>=0 && !used && Time.unscaledTime-since>.55f)
        {
            if(held==0) { if(!helm.Trip.Paused)helm.Press(Key.Hold); }
            else Speed(held==1?1:-1);
            used=true;
        }
        for(int i=0;i<micro.Length;i++) if(micro[i].WasPressedThisFrame())
        {
            Report(Labels[i]);
            if(!shortcut)continue;
            if(i==2 || i==3)Speed(i==2?1:-1);
            else helm.Press(i==0?Key.Back:i==1?Key.Next:Key.Hold);
        }
    }
    void Speed(int step) => helm.Press(Key.Drift+Mathf.Clamp(helm.Trip.Speed+step,0,2));
}
