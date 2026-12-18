using UnityEngine;
using Oculus.Interaction;
using Oculus.Interaction.Input;
using Object=UnityEngine.Object;

public sealed class CrewMate
{
    readonly Helm panel;
    readonly Transform root,head;
    readonly GameObject[] portraits=new GameObject[2];
    readonly Glove[] gloves=new Glove[2];
    readonly HandVisual[] sources;
    MetaCrewHead face;
    int attempted=-1;
    void Avatar()
    {
        int role=1-(int)panel.Seat;
        portraits[1-role].SetActive(false);
        if(Application.platform!=RuntimePlatform.Android){portraits[role].SetActive(true);return;}
        int preset=panel.Seat==CrewSeat.Flight?MetaCrewHead.Systems:MetaCrewHead.Flight;
        try
        {
            if(attempted!=preset)
            {
                attempted=preset;
                if(face)Object.Destroy(face.gameObject);
                face=MetaCrewHead.Create(head,preset);
            }
            portraits[role].SetActive(!face || !face.Align());
        }
        catch(System.Exception ex)
        {
            if(face)Object.Destroy(face.gameObject);
            face=null;portraits[role].SetActive(true);
            Debug.LogWarning("Using local crew portrait. "+ex.Message);
        }
    }
    public bool Visible=>root.gameObject.activeSelf;
    public CrewMate(Helm panel,HandVisual[] hands)
    {
        this.panel=panel;
        sources=hands;
        root=new GameObject("Other pilot").transform;
        root.SetParent(panel.OtherSeat,false);
        root.gameObject.SetActive(false);
        head=new GameObject("Head").transform;
        head.SetParent(root,false);
        for(int i=0;i<2;i++)
        {
            var asset=Voyage.Read<GameObject>(i==0?"FlightHead":"SystemsHead");
            var model=portraits[i]=Object.Instantiate(asset,head,false);
            model.name=asset.name;
            model.GetComponentInChildren<MeshRenderer>().sharedMaterial=panel.Trip.Interior;
            model.SetActive(false);
        }
    }
    public void Show(CrewPose pose,float dt)
    {
        if(!pose.Fresh)
        {
            if(Visible)root.gameObject.SetActive(false);
            return;
        }
        bool reset=!Visible || root.parent!=panel.OtherSeat;
        if(reset)
        {
            root.SetParent(panel.OtherSeat,false);
            root.gameObject.SetActive(true);
        }
        float u=reset?1:1-Mathf.Exp(-32*dt);
        head.localPosition=Vector3.Lerp(head.localPosition,pose.Head.position,u);
        head.localRotation=Quaternion.Slerp(head.localRotation,pose.Head.rotation,u);
        Avatar();
        for(int s=0;s<2;s++)
        {
            if(pose.Tracked[s] && gloves[s]==null)
            {
                foreach(var source in sources)
                    if(source.isActiveAndEnabled && source.Hand!=null && (source.Hand.Handedness==Handedness.Left)==(s==0))
                        gloves[s]=new Glove(source,root);
            }
            var g=gloves[s];
            if(g!=null)
            {
                bool was=g.Visible;
                g.Visible=pose.Tracked[s];
                if(g.Visible)
                {
                    g.Apply(pose.Hands[s],was?u:1);
                }
            }
        }
    }
    public Transform Joint(int side,HandJointId joint)=>gloves[side]?.Joint(joint);
    public void Dispose(){foreach(var g in gloves)g?.Dispose();}

    // Use the same Meta OpenXR mesh and bind poses as the wearer sees.
    // No tracking, gesture or control components run on the remote rig.
    sealed class Glove
    {
        readonly Transform[] joints=new Transform[CrewPose.Joints];
        readonly SkinnedMeshRenderer renderer;
        readonly Material glow;
        public bool Visible {get=>renderer.enabled;set=>renderer.enabled=value;}
        public Transform Joint(HandJointId joint)=>joints[(int)joint];
        public Glove(HandVisual source,Transform parent)
        {
            for(int i=0;i<joints.Length;i++)
            {
                var t=joints[i]=new GameObject(((HandJointId)i).ToString()).transform;
                t.SetParent(parent,false);
            }
            foreach(var skin in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var bones=skin.bones;
                if(bones.Length==0 || !source.Joints.Contains(bones[0]))continue;
                for(int k=0;k<bones.Length;k++)
                {
                    int j=source.Joints.IndexOf(bones[k]);
                    bones[k]=j>=0?joints[j]:Joint(HandJointId.HandWristRoot);
                }
                renderer=new GameObject("Crew glove").AddComponent<SkinnedMeshRenderer>();
                renderer.transform.SetParent(parent,false);
                renderer.sharedMesh=skin.sharedMesh;
                renderer.bones=bones;
                renderer.rootBone=Joint(HandJointId.HandWristRoot);
                renderer.updateWhenOffscreen=true;
                glow=new Material(skin.sharedMaterial);
                glow.SetFloat("_Opacity",1);
                renderer.sharedMaterial=glow;
                renderer.enabled=false;
                return;
            }
            throw new System.InvalidOperationException("Missing Meta OpenXR glove binding");
        }
        public void Apply(Pose[] hand,float u)
        {
            for(int i=0;i<joints.Length;i++)
            {
                var j=joints[i];
                j.localPosition=Vector3.Lerp(j.localPosition,hand[i].position,u);
                j.localRotation=Quaternion.Slerp(j.localRotation,hand[i].rotation,u);
            }
            var tip=Joint(HandJointId.HandIndexTip);
            var rot=Quaternion.Euler(32,0,0);
            var local=Quaternion.Inverse(rot)*(tip.localPosition-new Vector3(0,-.332f,.516f))+Vector3.forward*.0275f;
            float heat=Helm.Pane(Helm.Project(local))?Mathf.InverseLerp(.079f,.007f,Mathf.Abs(local.z)):0;
            glow.SetInt("_GenerateGlow",heat>0?1:0);
            glow.SetVector("_GlowPosition",tip.position);
            glow.SetFloat("_GlowParameter",heat);
        }
        public void Dispose()=>Object.Destroy(glow);
    }
}
