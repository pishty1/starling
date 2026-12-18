using UnityEngine;
using System.Collections.Generic;

public sealed partial class Helm
{
    readonly Transform[] keys=new Transform[2];
    readonly Transform[] levers=new Transform[2];
    float travel,pressedAt=-10;
    int grabbing=-1;
    bool prompted;
    // Rounded metal plinth, coloured collar and ridged moving grip. Each
    // actuator is one opaque mesh in the same coordinate system as touch.
    Transform Actuator(int seat,bool lever)
    {
        var positions=new List<Vector3>();var colors=new List<Color>();var tris=new List<int>();
        void Layer(float x,float y,float w,float h,float z,float depth,Color color,int count=24){
            int start=positions.Count;
            for(int band=0;band<4;band++){
                float scale=band==0?.87f:band==3?.84f:1;
                float height=z+depth*(band==0?0:band==1?.17f:band==2?.82f:1);
                for(int i=0;i<count;i++){
                    float a=2*Mathf.PI*i/count;
                    float Curve(float q)=>lever?Mathf.Sign(q)*Mathf.Pow(Mathf.Abs(q),.36f):q;
                    positions.Add(new Vector3(x+w*scale*Curve(Mathf.Cos(a)),y+h*scale*Curve(Mathf.Sin(a)),-height));
                    color.a=band==3?.10f:.82f;colors.Add(color);
                    int k=start+band*count+i,l=start+band*count+(i+1)%count;
                    if(band>0)tris.AddRange(new[]{k-count,l-count,k,k,l-count,l});
                    if(band==3 && i>0 && i<count-1)tris.AddRange(new[]{start+3*count,k+1,k});
                }
            }
        }
        Layer(0,0,lever?.024f:.041f,.041f,0,.012f,Slate);
        Layer(0,0,lever?.021f:.035f,.035f,.012f,.018f,lever?Gold:Peach);
        if(lever)for(int i=-1;i<=1;i++)Layer(.008f*i,0,.0016f,.022f,.030f,.002f,Navy);
        else Layer(0,0,.017f,.017f,.030f,.001f,White);
        var mesh=new Mesh{name=lever?"Field lever":"Emergency breaker"};
        mesh.SetVertices(positions);mesh.SetColors(colors);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();
        var t=Voyage.Draw(mesh.name,mesh,Trip.Interior,displays[seat]);t.gameObject.SetActive(false);return t;
    }
    public float ContactDepth(Vector2 p){
        var m=Trip.Mission;
        if(!MissionPanel || solarOpen || !m.ControlNeeded)return 0;
        if(grabbing>=0 && m.ShieldPrompt && Mathf.Abs(p.y-114)<72)return .03f;
        return Mathf.Abs(p.x-(m.Alarm?480:382+196*travel))<(m.Alarm?48:36) && Mathf.Abs(p.y-114)<48?.03f:0;
    }
    void SetControls()
    {
        var m=Trip.Mission;
        if(m.ControlNeeded && !prompted){
            solarOpen=instruments=Help=false;CloseTuner();travel=0;Sound(.64f);
        }
        prompted=m.ControlNeeded;
        if(!m.ShieldPrompt || !MissionPanel || solarOpen){if(grabbing>=0)Release(grabbing);travel=0;}
        for(int i=0;i<2;i++){
            bool show=i==(int)Seat?MissionPanel&&!solarOpen:!Link.RemotePose.Fresh||Link.RemotePose.Instrument<0;
            levers[i].gameObject.SetActive(show && m.ShieldPrompt);
            levers[i].localPosition=Local(new Vector2(382+196*travel,114));
            bool click=Time.unscaledTime-pressedAt<.14f && m.Passage;
            keys[i].gameObject.SetActive(show && (m.Alarm || click));
            keys[i].localPosition=Local(new Vector2(480,114),click?.012f:0);
        }
    }
    bool FieldTouch(int hand,Vector2 p)
    {
        var m=Trip.Mission;
        if(!MissionPanel || !m.Passage || (!Face.Contains(p) && !Lower.Contains(p)))return false;
        if(Trip.Paused || !m.ControlNeeded || finger>=0 || ContactDepth(p)==0)return true;
        if(m.ShieldPrompt){finger=grabbing=hand;Sound(.86f);}
        else {pressedAt=Time.unscaledTime;m.Operate(Link.Guest);Sound(1.35f);}
        return true;
    }
    void Slide(int hand,Vector2 p)
    {
        if(!Trip.Mission.ShieldPrompt || Trip.Paused || Mathf.Abs(p.y-114)>75){Release(hand);return;}
        travel=Mathf.Clamp01((p.x-382)/196);
        if(travel<.88f)return;
        Trip.Mission.Operate(Link.Guest);Sound(1.45f);Release(hand);
    }
    void PassageGlass()
    {
        var m=Trip.Mission;
        Box(10,6,300,180,Ink);
        Cap(14,10,292,29,m.Alarm?Peach:Ice,true,true);
        Text("POWER + THERMAL",25,25,16,Ink);
        void Meter(int row,string name,float x,string value,Color c){
            int y=59+43*row;
            Text(name,24,y,15,White);Text(value,292,y,16,c,false,true);
            Bars(24,y+14,30,9,Mathf.Clamp01(x),c,7);
        }
        Meter(0,"BUS LOAD",m.Load,Pc(m.Load),m.Load>.9f?Peach:Ice);
        Meter(1,"RESERVE",m.Reserve,Pc(m.Reserve),m.Reserve<.1f?Gold:Mint);
        Meter(2,"COOLANT",m.Temperature/100,m.Temperature.ToString("F0")+" C",m.Temperature>70?Peach:Ice);
        Box(330,6,300,180,Ink);Box(330,214,300,112,Ink);
        Cap(334,10,292,29,m.Alarm?Peach:Gold,true,true);
        Text(m.Phase,480,25,17,Ink,true);
        if(m.ControlNeeded){
            if(m.ShieldPrompt){
                Box(380,104,200,20,Slate);
                for(int i=0;i<5;i++)Text(">",423+i*27,114,20,Ice,true);
                Round(559,73,39,82,8,Mint);
            }else Ring(new Vector2(480,114),54,3,Gold);
            Text(Trip.Paused?"TAP RESUME":m.ShieldPrompt?"SLIDE LEVER RIGHT":"PRESS TO "+m.Prompt,480,239,17,Gold,true);
            Text(m.ShieldPrompt?"ICE SHIELD":"DRIVE LIMITED",480,274,19,White,true);
            Text("EITHER SEAT   /   AUTO HOLD",480,304,14,Lilac,true);
        }else{
            Text("SATURN CENTRE",480,66,15,Lilac,true);
            Text((m.Location-Trip.Orbit.Saturn).Length.ToString("N0")+" KM",480,104,27,White,true);
            Bars(355,136,36,7,m.Clock/32,Ice,10);
            Text("CASSINI DIVISION",480,164,16,Gold,true);
            Text(m.Restored?"FAULT CLEARED":m.Protected?"FIELD ONLINE":"SHIELD STANDBY",480,242,18,Mint,true);
            Text(m.Protected && !m.Restored?"SYSTEM STRESS   "+Pc(m.Stress):"ICE DENSITY   "+Pc(m.IceDensity),480,272,16,White,true);
            Bars(355,299,36,7,m.Protected && !m.Restored?m.Stress:m.IceDensity,m.Stress>.7f?Gold:Ice,9);
        }
    }
}
