using Oculus.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Hands;
using UnityEngine.XR.Management;

[DefaultExecutionOrder(100)]
public sealed class Starling : MonoBehaviour
{
    public Voyage Trip {get; private set;}
    public Helm Panel {get; private set;}
    public Camera Eyes {get; private set;}
    public bool Ready {get; private set;}
    Transform rig;
    public CrewMate Mate {get;private set;}
    public HandVisual[] HandsRig {get;private set;}=System.Array.Empty<HandVisual>();
    InputAction position,orientation,state;
    PilotHand left,right;
    IActiveState frame;
    XRHandSubsystem hands;
    float yaw, pitch=15, transfer;
    bool focused=true,paused;
    float settled,alignTime,verifySeat;
    bool aligned,seenWearer;
    Vector3 stillEye,stillForward;
    float sampleTime;
    int frames,slowFrames;
    bool Wearing()
    {
        // Some providers never report presence. Require it only after a positive signal.
        var device=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.Head);
        if(!device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence,out bool present))return true;
        seenWearer|=present;
        return present || !seenWearer;
    }
    string phase;
    void CenterSeat()
    {
        // Include the tracking-space offset applied by XROrigin.
        var v=rig.InverseTransformDirection(Eyes.transform.forward);
        var eye=rig.InverseTransformPoint(Eyes.transform.position);
        rig.localRotation=Quaternion.Euler(0,-Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,0);
        rig.localPosition=-(rig.localRotation*eye);
        verifySeat=.75f;
        left.Lost();right.Lost();
        Ready=true;
    }
    static bool Pinched(XRHand h)=>h.isTracked &&
        h.GetJoint(XRHandJointID.IndexTip).TryGetPose(out var index) &&
        h.GetJoint(XRHandJointID.ThumbTip).TryGetPose(out var thumb) &&
        (index.position-thumb.position).sqrMagnitude<.00065f;
    MeshRenderer blink;
    Material shutter;
    readonly System.Collections.Generic.List<Material> gloves=new();
    bool Quest => Application.platform==RuntimePlatform.Android;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFlight() => new GameObject("Starling").AddComponent<Starling>();

    void Awake()
    {
        Application.targetFrameRate=Quest?72:60;
        QualitySettings.antiAliasing=Quest?2:4;
        Trip=new Voyage(transform);
#if STARLING_SURFACE_TRIAL
        Trip.BeginMission(false);
        Trip.Mission.Clock=Expedition.Land;
        Trip.Mission.Gate=2;
        Trip.Mission.Gear=1;
        Trip.Seek(102);
#else
        if(!Application.isBatchMode)Trip.BeginMission();
#endif
        Panel=new Helm(Trip,transform);
        // Exercise the actual Meta prefab during automated desktop checks as well.
        if(Quest || System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-testHands")>=0)
        {
            rig=Instantiate(Resources.Load<GameObject>("Pilot"),Panel.Anchor,false).transform;
            Eyes=rig.GetComponentInChildren<Camera>();
            var driver=Eyes.GetComponent<TrackedPoseDriver>();
            position=new InputAction("Head",InputActionType.Value,"<XRHMD>/centerEyePosition");
            orientation=new InputAction("Orientation",InputActionType.Value,"<XRHMD>/centerEyeRotation");
            state=new InputAction("Tracking",InputActionType.Value,"<XRHMD>/trackingState");
            driver.positionInput=new InputActionProperty(position);
            driver.rotationInput=new InputActionProperty(orientation);
            driver.trackingStateInput=new InputActionProperty(state);
            driver.updateType=TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            left=new PilotHand(Panel,rig,0);right=new PilotHand(Panel,rig,1);
            frame=rig.Find("FramePoseTwoHanded").GetComponent<ActiveStateGroup>();
            HandsRig=rig.GetComponentsInChildren<HandVisual>(true);
            foreach(var hand in HandsRig)FitGlove(hand);
            if(!Quest)driver.enabled=false;
        }
        else
        {
            Eyes=new GameObject("Pilot's eyes").AddComponent<Camera>();
            Eyes.transform.SetParent(Panel.Anchor,false);
            Eyes.tag="MainCamera";
            Eyes.gameObject.AddComponent<AudioListener>();
        }
        Mate=new CrewMate(Panel,HandsRig);
        Ready=!Quest;
        Eyes.clearFlags=CameraClearFlags.SolidColor;
        Eyes.backgroundColor=Color.black;
        Eyes.fieldOfView=75;
        Eyes.nearClipPlane=.035f;
        Eyes.farClipPlane=8000;
        Eyes.allowHDR=false;
        Eyes.allowMSAA=true;
        shutter=Voyage.Finish("Blink");
        var mesh=new Mesh {
            vertices=new[]{new Vector3(-1,-1,.11f),new Vector3(-1,1,.11f),new Vector3(1,1,.11f),new Vector3(1,-1,.11f)},
            triangles=new[]{0,1,2,2,3,0}
        };
        blink=Voyage.Draw("Lid",mesh,shutter,Eyes.transform).GetComponent<MeshRenderer>();
        Debug.Log("Starling | Cabin ready");
    }
    // Tint Meta's articulated meshes. The shader's glow follows the visible
    // tip through a final pose update just before rendering in the headset.
    void FitGlove(HandVisual hand)
    {
        foreach(var skin in hand.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!skin.sharedMaterial || !skin.sharedMaterial.HasProperty("_GenerateGlow"))continue;
            var mat=skin.material;
            gloves.Add(mat);
            mat.SetColor("_ColorTop",new Color(.23f,.42f,.55f));
            mat.SetColor("_ColorBottom",new Color(.045f,.087f,.19f));
            mat.SetColor("_OutlineColor",new Color(.49f,.9f,.93f));
            mat.SetFloat("_FresnelPower",.73f);
            mat.SetFloat("_Opacity",.93f);
            mat.SetFloat("_OutlineWidth",.0012f);
            mat.SetInt("_GlowType",(int)HandRayPinchGlow.GlowType.Both);
            mat.SetColor("_GlowColor",new Color(1,.58f,.23f));
            mat.SetFloat("_GlowMaxLength",.054f);
            hand.WhenHandVisualUpdated+=()=>
            {
                if(!hand.IsVisible || !skin.enabled)return;
                var tip=hand.GetTransformByHandJointId(Oculus.Interaction.Input.HandJointId.HandIndexTip).position;
                var local=Panel.Surface.InverseTransformPoint(tip);
                float amount=Helm.Pane(Helm.Project(local))?Mathf.InverseLerp(.079f,.007f,Mathf.Abs(local.z)):0;
                mat.SetInt("_GenerateGlow",amount>0?1:0);
                mat.SetVector("_GlowPosition",tip);
                mat.SetFloat("_GlowParameter",amount);
            };
        }
    }
    void OnApplicationPause(bool value)
    {
        paused=value;
        if(value){alignTime=0;aligned=false;}
    }
    public void ResetSeat()
    {
        Ready=false;
        settled=alignTime=verifySeat=0;
        aligned=false;
    }
    void OnApplicationFocus(bool value)=>focused=value;
    void OnDestroy()
    {
        left?.Dispose();right?.Dispose();Panel?.Link.Dispose();Mate?.Dispose();
        foreach(var mat in gloves)Destroy(mat);
        position?.Dispose();orientation?.Dispose();state?.Dispose();
    }
    public void TakeSeat(CrewSeat seat)
    {
        left?.Lost();right?.Lost();
        Panel.TakeSeat(seat);
        (rig?rig:Eyes.transform).SetParent(Panel.Anchor,false);
    }
    public void UpdateSeat(bool active,float dt)
    {
        if(Ready && active)
        {
            var offset=Panel.Anchor.InverseTransformPoint(Eyes.transform.position);
            // Once seated, only an explicit two-hand hold may change the origin.
            if(verifySeat>0 && (verifySeat-=dt)<=0)
                Debug.Log("Starling | Eye offset from seat (m) "+offset.ToString("F3"));
        }
        if(Ready)return;
        var eye=Eyes.transform.position;
        var forward=Eyes.transform.forward;
        // Avoid capturing the pose as the headset is being lifted or looking straight down.
        if(!active || Mathf.Abs(forward.y)>.86f){settled=0;return;}
        if(settled==0 || (eye-stillEye).sqrMagnitude>.0025f || Vector3.Dot(forward,stillForward)<.978f)
        {
            stillEye=eye;stillForward=forward;settled=0;
        }
        settled+=dt;
        if(settled>=.55f)CenterSeat();
    }
    void LateUpdate()
    {
        bool worn=!Quest || Wearing();
        bool tracking=!Quest || (state.ReadValue<int>()&3)==3;
        bool active=tracking && worn && !paused && (focused || !Quest);
        if(Quest)
        {
            if(!active)alignTime=0;
            UpdateSeat(active,Mathf.Min(.05f,Time.unscaledDeltaTime));
            if(!active || !Ready){sampleTime=0;frames=slowFrames=0;}
            else
            {
                sampleTime+=Time.unscaledDeltaTime;
                frames++;
                if(Time.unscaledDeltaTime>.021f)slowFrames++;
                if(sampleTime>=5)
                {
                    Trip.Budget(frames/sampleTime,(float)slowFrames/frames);
                    Debug.Log($"Starling | Layers Earth={Trip.EarthLayers} maps={Trip.EarthMaps} Ice={Trip.IceLayers} detail={Trip.Detail:F2}");
                    Debug.Log($"Starling | {Trip.Mission.Phase} | {frames/sampleTime:F1} fps, {slowFrames}/{frames} frames over 21 ms");
                    sampleTime=0;frames=slowFrames=0;
                }
            }
        }
        if(active && Ready)
        {
            if(transfer>0)
            {
                float before=transfer;
                transfer=Mathf.Max(0,transfer-Time.unscaledDeltaTime);
                if(before>.36f && transfer<=.36f)
                    TakeSeat(Panel.Seat==CrewSeat.Flight?CrewSeat.Systems:CrewSeat.Flight);
            }
            else
            {
                if(Quest)Hands();else if(!rig)Desktop();
                if(Panel.SwapRequested)transfer=.72f;
            }
            float dt=Trip.Mission.Active && Trip.Speed==0?Time.unscaledDeltaTime:Mathf.Min(Time.unscaledDeltaTime,.08f);
            if(Panel.Link.Paired)
                Panel.Link.LocalPose.Capture(Panel,Eyes.transform,HandsRig,left?.Tracked==true,right?.Tracked==true);
            Panel.Link.Tick(Trip);
            if(Panel.Link.Guest)Trip.Coast(dt);else Trip.Advance(dt);
            Panel.Resonance(dt);
            if(phase!=Trip.Mission.Phase)
            {
                phase=Trip.Mission.Phase;
                Debug.Log("Starling | "+phase+" | "+Trip.Mission.Height);
            }
        }
        else {left?.Lost();right?.Lost();Panel.Link.LocalPose.Clear();}
        Mate.Show(Panel.Link.RemotePose,Time.unscaledDeltaTime);
        float cover=Mathf.Max(Trip.Transit,Mathf.SmoothStep(0,1,1-Mathf.Abs(transfer/.36f-1)));
        blink.enabled=!Ready || cover>0;
        if(blink.enabled)shutter.SetFloat("_Cover",Ready?cover:1);
        Panel.Map.Eye=Eyes.transform.position;
        Panel.Paint();
    }
    void Hands()
    {
        hands??=XRGeneralSettings.Instance.Manager.activeLoader?.GetLoadedSubsystem<XRHandSubsystem>();
        if(hands==null || !hands.running){left.Lost();right.Lost();return;}
        // A two-hand hold works even if the windshield is behind the wearer.
        if(Pinched(hands.leftHand) && Pinched(hands.rightHand))
        {
            alignTime+=Mathf.Min(.05f,Time.unscaledDeltaTime);
            if(alignTime>=1.4f && !aligned){CenterSeat();aligned=true;}
            left.Lost();right.Lost();Panel.Reading=aligned?"CENTRED":"HOLD TO CENTRE";return;
        }
        alignTime=0;aligned=false;
        left.Tick(hands.leftHand);
        right.Tick(hands.rightHand);
        Panel.Reading=left.Tracked && right.Tracked && frame.Active?"TWO HAND FRAME":
            right.Status??left.Status??(left.Tracked||right.Tracked?"READY":"SHOW A HAND");
    }
    void Desktop()
    {
        var mouse=Mouse.current;
        if(mouse!=null && mouse.rightButton.isPressed)
        {
            var d=mouse.delta.ReadValue();
            yaw+=d.x*.16f;
            pitch=Mathf.Clamp(pitch-d.y*.16f,-84,84);
        }
        if(Keyboard.current?.rKey.wasPressedThisFrame==true){pitch=15;yaw=0;}
        Eyes.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
        if(mouse==null)return;
        var p=Panel.Aim(Eyes.ScreenPointToRay(mouse.position.ReadValue()));
        Panel.Pointer[0]=p;
        if(mouse.leftButton.wasPressedThisFrame)Panel.Touch(0,p);
        else if(mouse.leftButton.isPressed)Panel.Drag(0,p);
        else Panel.Release(0);
        Panel.Reading="GESTURES REQUIRE QUEST";
    }
}
