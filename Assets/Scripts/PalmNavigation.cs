using UnityEngine;

public sealed partial class Orrery
{
    readonly Vector3[] palms=new Vector3[2];
    readonly bool[] tracked=new bool[2];
    int support=-1;
    bool wasHeld;
    public Vector3 Eye;
    public bool Palm=>support>=0;
    public bool Held=>Visible && Palm && tracked[support];
    public bool Support(int hand)=>Held && support==hand;
    public bool Dragging(int hand)=>grab==hand;
    public void TogglePalm(int hand)
    {
        support=Palm?-1:hand;
        Visible=true;
        Cancel(0);Cancel(1);lastTime=double.NaN;
    }
    public void PalmPose(int hand,Vector3 p)
    {
        palms[hand]=tracked[hand]?Vector3.Lerp(palms[hand],p,1-Mathf.Exp(-28*Time.unscaledDeltaTime)):p;
        tracked[hand]=true;
    }
    public void DropHand(int hand)
    {
        if(Support(hand))Cancel(1-hand);
        tracked[hand]=false;
        Cancel(hand);
    }

    readonly Transform hud;
    readonly Mesh bearings=new(){name="Forward planet labels"};
    readonly Vector3[] slots=new Vector3[8];
    public bool Labels;
    public int LabelCount {get;private set;}
    void DrawBearings(Voyage trip)
    {
        LabelCount=0;
        hud.gameObject.SetActive(Labels && trip.Mission.Active);
        if(!hud.gameObject.activeSelf)return;
        // Ship-fixed viewing cone, projected from the midpoint between the eyes.
        hud.position=Eye;
        hud.rotation=Quaternion.identity;
        var oldRight=right;var oldNormal=normal;
        right=Vector3.right;normal=Vector3.back;
        pos.Clear();colors.Clear();ix.Clear();uv.Clear();
        for(int i=0;i<8;i++){
            var d=trip.Bearing(i);
            if(d.z<=0 || Mathf.Abs(d.x)>.84f*d.z || Mathf.Abs(d.y)>.46f*d.z)continue;
            var p=d*(8/d.z);
            var c=Color.Lerp(tint[i],Color.white,.32f);
            c.a=d.z>.996f?1:.8f;
            var x=right*.047f;var y=Vector3.up*.047f;
            Line(p-x,p+y,.011f,c);Line(p+y,p+x,.011f,c);
            Line(p+x,p-y,.011f,c);Line(p-y,p-x,.011f,c);
            // Preserve the exact marker even when planets share a sightline.
            var tag=p+Vector3.up*.19f;
            for(int step=0;step<16;step++){
                bool free=true;
                for(int j=0;j<LabelCount;j++){
                    var gap=slots[j]-tag;
                    if(Mathf.Abs(gap.x)<.94f && Mathf.Abs(gap.y)<.25f){free=false;break;}
                }
                if(free)break;
                tag=p+(step%2==0?-1:1)*Vector3.up*(.19f+.26f*((step+1)/2));
            }
            slots[LabelCount++]=tag;
            Line(p+y*Mathf.Sign(tag.y-p.y),tag,.008f,c);
            Label(tag,names[i],.126f,c);
        }
        bearings.Clear();bearings.SetVertices(pos);bearings.SetUVs(0,uv);
        bearings.SetColors(colors);bearings.SetTriangles(ix,0);
        right=oldRight;normal=oldNormal;
    }
}
