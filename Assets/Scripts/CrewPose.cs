using Oculus.Interaction;
using Oculus.Interaction.Input;
using UnityEngine;

// Seat-relative, so calibration and recentering on one headset cannot move
// the other player. One head and the two OpenXR skeletons, no room origin.
public sealed class CrewPose
{
    public const int Joints=26, Bytes=10+14*(1+2*Joints);
    public Pose Head;
    public readonly Pose[][] Hands={new Pose[Joints],new Pose[Joints]};
    public readonly bool[] Tracked=new bool[2];
    public readonly Vector2[] Pointer={Helm.Away,Helm.Away};
    public int Instrument=-1;
    public bool Valid;
    float last;
    public bool Fresh=>Valid && Time.realtimeSinceStartup-last<.45f;
    public void Clear()
    {
        Valid=Tracked[0]=Tracked[1]=false;
        Pointer[0]=Pointer[1]=Helm.Away;
        Instrument=-1;
    }
    public void Capture(Helm panel,Transform eyes,HandVisual[] hands,bool left,bool right)
    {
        Clear();
        var seat=panel.Anchor;
        var inverse=Quaternion.Inverse(seat.rotation);
        Pose Local(Transform t)=>new(seat.InverseTransformPoint(t.position),inverse*t.rotation);
        Head=Local(eyes);
        Valid=true;
        Instrument=panel.Selected;
        foreach(var h in hands)
        {
            if(!h.isActiveAndEnabled || !h.IsVisible || h.Hand==null || h.Joints.Count!=Joints)continue;
            int side=h.Hand.Handedness==Handedness.Left?0:1;
            if(!(side==0?left:right))continue;
            Tracked[side]=true;
            for(int i=0;i<Joints;i++)
            {
                if(!h.Joints[i]){Tracked[side]=false;break;}
                Hands[side][i]=Local(h.Joints[i]);
            }
            if(Tracked[side])Pointer[side]=panel.Pointer[side];
        }
    }
    // Fixed slots avoid allocating or accepting remote lengths. Millimetres
    // and signed normalized quaternions keep each update below a single MTU.
    public void Write(byte[] packet,int at)
    {
        System.Array.Clear(packet,at,Bytes);
        if(!Valid)return;
        packet[at++]=(byte)(1+(Tracked[0]?2:0)+(Tracked[1]?4:0));
        packet[at++]=(byte)(Instrument+1);
        void Put(float v)
        {
            int i=Mathf.RoundToInt(Mathf.Clamp(v,-32767,32767));
            packet[at++]=(byte)i;packet[at++]=(byte)(i>>8);
        }
        void Pack(Pose p)
        {
            for(int i=0;i<3;i++)Put(p.position[i]*1000);
            for(int i=0;i<4;i++)Put(p.rotation[i]*32767);
        }
        Pack(Head);
        for(int side=0;side<2;side++)
        {
            if(!Tracked[side]){at+=4+14*Joints;continue;}
            Put(Pointer[side].x);Put(Pointer[side].y);
            foreach(var pose in Hands[side])Pack(pose);
        }
    }
    public void Read(byte[] packet,int at,int first)
    {
        Clear();
        int flags=packet[at++], job=packet[at++]-1;
        if((flags&1)==0)return;
        float Get()=>(short)(packet[at++]|packet[at++]<<8);
        bool Unpack(out Pose pose)
        {
            var p=new Vector3(Get(),Get(),Get())*.001f;
            var q=new Quaternion(Get()/32767f,Get()/32767f,Get()/32767f,Get()/32767f);
            pose=new Pose(p,q.normalized);
            return p.sqrMagnitude<2.25f && Mathf.Abs(Quaternion.Dot(q,q)-1)<.02f;
        }
        if(!Unpack(out Head) || Mathf.Abs(Head.position.x)>.65f || Head.position.sqrMagnitude>.9f)return;
        Instrument=job>=first && job<first+6?job:-1;
        last=Time.realtimeSinceStartup;Valid=true;
        for(int s=0;s<2;s++)
        {
            if((flags&(2<<s))==0){at+=4+14*Joints;continue;}
            var point=new Vector2(Get(),Get());
            var hand=Hands[s];
            bool ok=true;
            for(int i=0;i<Joints;i++)ok&=Unpack(out hand[i]);
            var wrist=hand[(int)HandJointId.HandWristRoot].position;
            for(int i=0;i<Joints;i++)ok&=(hand[i].position-wrist).sqrMagnitude<.12f;
            Tracked[s]=ok;
            if(ok && Helm.Pane(point))Pointer[s]=point;
        }
    }
}
