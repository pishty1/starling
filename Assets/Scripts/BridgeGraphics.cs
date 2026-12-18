using UnityEngine;

public sealed partial class Helm
{
    // Cut the inner curve out of a solid band. The flat end accepts an
    // adjoining segment with the same gutter as the physical glass keys.
    void Sweep(float x,float y,float w,float h,float spine,float bar,Color c)
    {
        float radius=Mathf.Min(32,Mathf.Min(w,h)*.48f);
        Round(x,y,w,h,radius,c);
        Box(x,y+radius,w,h-radius,c);
        Box(x+radius,y,w-radius,bar,c);
        float inner=Mathf.Min(17,(h-bar)*.5f);
        Round(x+spine,y+bar,w-spine,h-bar,inner,Ink);
        Box(x+spine+inner,y+bar,w-spine-inner,h-bar,Ink);
        Box(x+spine,y+bar+inner,w-spine,h-bar-inner,Ink);
    }
    void Cap(float x,float y,float w,float h,Color c,bool left,bool right)
    {
        if(!left && !right){Box(x,y,w,h,c);return;}
        float r=Mathf.Min(w,h)*.5f;
        Round(x,y,w,h,r,c);
        if(!left)Box(x,y,w-r,h,c);
        if(!right)Box(x+r,y,w-r,h,c);
    }
    void StationHeader(float x,Color c)
    {
        Sweep(x+3,9,202,65,11,30,c);
        Box(x+209,9,19,30,Peach);
        Cap(x+232,9,65,30,Lilac,false,true);
        Box(x+3,78,11,42,Lilac);
        Box(x+3,124,11,40,Peach);
        Box(x+3,168,11,13,c);
    }
    void TaskStrip(Color accent)
    {
        Sweep(334,218,77,34,8,7,accent);
        Box(414,218,18,7,Peach);
        Box(435,218,90,7,Lilac);
        Box(528,218,26,7,Gold);
        Cap(557,218,67,7,accent,false,true);
    }
}
