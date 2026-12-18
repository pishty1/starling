using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

// Every centre within a given view uses the same km-to-metres transform.
// Glyphs are enlarged. Subtract local origins before converting to floats.
public sealed partial class Orrery
{
    static readonly Color[] tint={new(.8f,.77f,.9f),new(1,.76f,.42f),new(.19f,.89f,1),new(1,.37f,.16f),
        new(1,.74f,.57f),new(1,.8f,.4f),new(.45f,1,.91f),new(.35f,.57f,1)};
    static readonly float[] size={.003f,.004f,.006f,.004f,.009f,.008f,.006f,.006f};
    static readonly Color ice=new(.41f,.92f,1),mint=new(.27f,1,.76f),ink=new(.018f,.055f,.12f,.9f);
    readonly Mesh mesh=new(){name="Heliocentric projection"};
    readonly Transform root;
    readonly List<Vector3> pos=new(6000);
    readonly List<Vector2> uv=new(6000);
    readonly List<Color32> colors=new(6000);
    readonly List<int> ix=new(10000);
    readonly int[] widths;
    readonly Vector3[] bodies=new Vector3[8];
    static readonly Quaternion tilt=Quaternion.Euler(-27,0,0);
    static readonly Vector2 solid=new(26/2048f,1-1956/2048f);
    Vector3 right,normal;
    public Vector3 Marker {get;private set;}
    public float Fraction {get;private set;}
    public Orrery(Transform parent,Material glass,int[] type)
    {
        widths=type;
        bearings.MarkDynamic();
        hud=Voyage.Draw("Planet bearings",bearings,glass,parent);
        hud.gameObject.SetActive(false);
        mesh.MarkDynamic();
        root=Voyage.Draw("Solar hologram",mesh,glass,parent);
    }
    void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color,Vector2 atlas=default)
    {
        int k=pos.Count;
        pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
        Color32 rgb=color;
        for(int i=0;i<4;i++)colors.Add(rgb);
        if(atlas==default){for(int i=0;i<4;i++)uv.Add(solid);}
        else{
            const float w=62/2048f;
            uv.Add(atlas);uv.Add(atlas+Vector2.right*w);uv.Add(atlas+new Vector2(w,-w));uv.Add(atlas-Vector2.up*w);
        }
        ix.Add(k);ix.Add(k+1);ix.Add(k+2);ix.Add(k);ix.Add(k+2);ix.Add(k+3);
    }
    void Line(Vector3 a,Vector3 b,float w,Color c)
    {
        var v=Vector3.Cross(b-a,normal).normalized*w*.5f;
        Quad(a+v,a-v,b-v,b+v,c);
    }
    void Ring(Vector3 p,float r,float width,Color c,int count=72)
    {
        var last=p+Vector3.right*r;
        for(int i=1;i<=count;i++)
        {
            float a=2*PI*i/count;
            var q=p+tilt*new Vector3(Cos(a),0,Sin(a))*r;
            Line(last,q,width,c);last=q;
        }
    }
    void Disc(Vector3 p,float r,Color c,int n=20)
    {
        var last=p+right*r;
        for(int i=1;i<=n;i++)
        {
            float a=2*PI*i/n;
            var q=p+(right*Cos(a)+Vector3.up*Sin(a))*r;
            Quad(p,last,q,p,c);last=q;
        }
    }
    void Label(Vector3 p,string value,float height,Color c)
    {
        float scale=height/57,width=0;
        foreach(char a in value)width+=(widths[a-32]+2)*scale;
        var x=right*(width*.5f+.008f);var y=Vector3.up*height*.83f;
        Quad(p-x+y,p+x+y,p+x-y,p-x-y,ink);
        Line(p-x-y,p+x-y,.0016f,c);
        var cursor=p-right*width*.5f;
        foreach(char a in value){
            int i=a-32;float w=(widths[i]+2)*scale;
            if(i!=0){
                var mid=cursor+right*w*.5f;
                var u=right*31*scale;var v=Vector3.up*31*scale;
                Quad(mid-u+v,mid+u+v,mid+u-v,mid-u-v,c,new Vector2((i%16*64+1)/2048f,1-(i/16*64+1537)/2048f));
            }
            cursor+=right*w;
        }
    }
    // Gesture changes are private to this observer. Work in projector
    // space so both seats use the same physical targets and hit angles.
    readonly Vector3[] tags=new Vector3[8],cursor=new Vector3[2];
    readonly bool[] pointing=new bool[2];
    int grab=-1,selection=-1,candidate;
    float turn,zoom=1,startTurn,startZoom;
    Vector3 startHand;
    bool moved;
    public bool Visible {get;private set;}
    public void Toggle()
    {
        Visible=!Visible;Cancel(0);Cancel(1);lastTime=double.NaN;
        if(!Visible)root.gameObject.SetActive(false);
    }
    public float Zoom=>zoom;
    public float Turn=>turn;
    public string Selection=>selection<0?null:selection==8?"MOON":selection==9?"ENCELADUS":names[selection];
    public double Range(Expedition m)
    {
        double t=m.Epoch;
        var target=selection==8?SolarSystem.Position(399,t)+PlanetKernel.Lunar(t):
            selection==9?SolarSystem.Position(699,t)+SolarSystem.Position(602,t):PlanetKernel.Planet(selection,t);
        return (target-m.Location).Length;
    }
    public void ResetView()
    {
        grab=selection=-1;turn=0;SetZoom(1);lastTime=double.NaN;
        pointing[0]=pointing[1]=false;
    }
    public void Cancel(int hand)
    {
        if(grab==hand)grab=-1;
        if(pointing[hand])lastTime=double.NaN;
        pointing[hand]=false;
    }
    public bool Point(int hand,Ray ray,Vector3 tip,bool down,bool pressed)
    {
        if(Support(hand) || !root.gameObject.activeSelf || (grab>=0 && grab!=hand)){Cancel(hand);return false;}
        if(grab==hand){
            Vector3 delta=root.InverseTransformDirection(tip-startHand);
            moved|=delta.sqrMagnitude>.000625f;
            if(moved){
                turn=startTurn+Vector3.Dot(delta,right)*490;
                float pull=Vector3.Dot(delta,normal);
                if(Abs(pull)>.02f){
                    if(pull>0){
                        follow=candidate;
                        region=pressRegion;
                        selection=candidate;
                    }
                    SetZoom(startZoom*Pow(2,8*(pull-Sign(pull)*.02f)));
                }
            }
            if(!down){
                if(!moved)selection=candidate;
                grab=-1;
            }
            lastTime=double.NaN;return true;
        }
        var origin=root.InverseTransformPoint(ray.origin);
        var dir=root.InverseTransformDirection(ray.direction);
        float dot=Vector3.Dot(dir,normal);
        if(dot>-.15f || Vector3.Dot(origin,normal)<0){Cancel(hand);return false;}
        Vector3 point=origin-dir*(Vector3.Dot(origin,normal)/dot);

        float best=.023f;
        int id=-1;
        void Hit(Vector3 p,int i,bool label){
            if(Vector3.Dot(p-origin,dir)<0)return;
            var v=p-origin-dir*Vector3.Dot(p-origin,dir);
            float distance=label?new Vector2(Max(0,Abs(Vector3.Dot(v,right))-.019f),v.y).magnitude:v.magnitude;
            if(distance<best){best=distance;id=i;}
        }
        int count=lastView==1?8:lastView==2?4:lastView==0?6:2;
        for(int j=0;j<count;j++){
            int i=lastView<3?j:j==0?(lastView==3?2:5):lastView+5;
            if(!Inside(bodies[j]))continue;
            Hit(bodies[j],i,false);
            if(lastView<3 || j==1)Hit(tags[j],i,true);
        }
        // A ray from a resting hand can hit a 3D body even when the ray
        // crosses the central plane outside the face of the projection.
        if(id<0 && (Abs(Vector3.Dot(point,right))>.224f || Abs(point.y)>.15f)){Cancel(hand);return false;}
        if(id>=0){
            int body=lastView<3?id:id>=8?1:0;
            var target=bodies[body];
            if((target-origin-dir*Vector3.Dot(target-origin,dir)).magnitude<.023f)point=target;
        }
        cursor[hand]=point;pointing[hand]=true;lastTime=double.NaN;
        if(pressed){pressRegion=Region(new Ray(origin,dir));grab=hand;candidate=id;moved=false;startHand=tip;startTurn=turn;startZoom=zoom;}
        return true;
    }
    double lastTime=double.NaN;
    int lastSeat,lastView=-1,choice;
    string lastLabel;
    static readonly string[] Views={"TRANSFER","ALL PLANETS","INNER SYSTEM","EARTH - MOON","SATURN SYSTEM"};
    static readonly string[] Scales={"11 AU","32 AU","1.8 AU","440,000 KM","800,000 KM"};
    static readonly double[] ranges={11*SolarSystem.AU,32*SolarSystem.AU,1.8*SolarSystem.AU,440000,800000};
    public int View(Expedition m)=>choice==3 && (!m.Outbound || m.Interplanetary)?0:
        choice==4 && m.Outbound?0:choice;
    public void Cycle(Expedition m)
    {
        ResetView();
        do{choice=(choice+1)%Views.Length;}while(View(m)!=choice);
    }
    public string Title(Expedition m)=>Views[View(m)];
    public string Scale(Expedition m)=>RadiusLabel(View(m));
    public double KmPerMetre {get;private set;}
    public Vector3 Body(int i)=>bodies[i];
    Vector3 Project(SpaceVector p)=>tilt*(Quaternion.AngleAxis(turn,Vector3.up)*(p.Plane-centre)*(float)(1/KmPerMetre));
    static readonly Color track=new(.29f,.78f,1,.56f);
    static readonly Color course=new(1,.73f,.27f,.84f);
    // Osculating ellipses from the same position and velocity as each glyph.
    void OrbitPath(SpaceVector r,SpaceVector v,double mu,Color color)
    {
        var h=r.Cross(v);
        var e=v.Cross(h)*(1/mu)-r.Unit;
        var x=r.Unit;var y=h.Unit.Cross(x);
        double p=h.Dot(h)/mu;
        var last=Project(r);
        for(int i=1;i<=96;i++){
            float a=2*PI*i/96;
            var dir=x*Cos(a)+y*Sin(a);
            var point=Project(dir*(p/(1+e.Dot(dir))));
            Route(last,point,.00115f,color);last=point;
        }
    }
    void Globe(Vector3 p,float r,Color color,bool rings=false)
    {
        Disc(p,r+.001f,ink);
        Disc(p,r,color);
        Disc(p+(Vector3.up-right)*(.23f*r),r*.48f,Color.Lerp(color,Color.white,.65f));
        if(rings)Ring(p,r*1.72f,.002f,color,30);
    }
    SpaceVector[] path;
    double pathDate=double.NaN;
    static SpaceVector[] BuildPath()
    {
        var line=new SpaceVector[161];
        for(int i=0;i<line.Length;i++)line[i]=MissionTrack.Cruise(i/160.0);
        return line;
    }
    void Solar(int view,double t,SpaceVector ship)
    {
        if(pathDate!=MissionTrack.Arrival){pathDate=MissionTrack.Arrival;path=BuildPath();}
        int count=view==1?8:view==2?4:6;
        float factor=view==1?.58f:view==0?.82f:1;
        for(int j=0;j<count;j++){
            var p=PlanetKernel.Planet(j,t);
            bodies[j]=Project(p);
            OrbitPath(p,PlanetKernel.Velocity(j,t),MissionTrack.Mu,j==2||j==5?ice:track);
        }
        if(view!=2){
            for(int j=1;j<path.Length;j++){
                bool flown=j<=160*Fraction;
                if(flown || j%2==1)Route(Project(path[j-1]),Project(path[j]),.002f,flown?mint:course);
            }
        }
        float r=view==1?.0025f:view==2?.012f:.004f;
        var sun=Project(default);
        if(Inside(sun)){
            Disc(sun,r*1.65f,new Color(1,.61f,.1f,.32f));
            Disc(sun,r,new Color(1,.82f,.29f));
        }
        for(int j=count-1;j>=0;j--){
            if(!Inside(bodies[j]))continue;
            var radius=size[j]*factor;
            if(view==1 && j<4)radius=.0015f;
            Globe(bodies[j],radius,tint[j],j==5);
        }
        Callouts(count);
        Marker=Project(ship);
    }
    static readonly string[] names={"MERCURY","VENUS","EARTH","MARS","JUPITER","SATURN","URANUS","NEPTUNE"};
    readonly int[] order=new int[8];
    void Callouts(int count)
    {
        // Fixed slots per side prevent conjunctions from stacking labels.
        int visible=0;
        for(int i=0;i<count;i++){
            if(!Inside(bodies[i]))continue;
            int n=visible++;
            while(n>0 && Vector3.Dot(bodies[order[n-1]]-bodies[i],right)>0){
                order[n]=order[n-1];n--;
            }
            order[n]=i;
        }
        int half=visible/2;
        for(int side=0;side<2;side++){
            int first=side*half,sign=side*2-1,rows=side==0?half:visible-half;
            for(int i=first;i<first+rows;i++){
                int n=i,id=order[i];
                while(n>first && bodies[order[n-1]].y<bodies[id].y){order[n]=order[n-1];n--;}
                order[n]=id;
            }
            for(int i=0;i<rows;i++){
                int id=order[first+i];
                var p=right*(sign*.179f)+Vector3.up*((rows-1-2*i)*.0175f);
                tags[id]=p;
                var c=tint[id];c.a=.72f;
                Line(bodies[id],p-right*(sign*.022f),.00088f,c);
                Label(p,names[id],.0105f,tint[id]);
            }
        }
    }
    void Local(bool earth,double t,SpaceVector ship)
    {
        var p=earth?PlanetKernel.Lunar(t):SolarSystem.Position(602,t);
        var v=earth?(PlanetKernel.Lunar(t+60)-PlanetKernel.Lunar(t-60))*(1.0/120):SolarSystem.MoonVelocity(t);
        OrbitPath(p,v,earth?403503.24:37931187,track);
        if(Inside(Project(default)))Globe(Project(default),earth?.006f:.012f,earth?tint[2]:tint[5],!earth);
        if(Inside(Project(p)))Globe(Project(p),.005f,Color.white);
        bodies[0]=Project(default);bodies[1]=Project(p);tags[1]=bodies[1]-Vector3.up*.019f;
        if(Inside(bodies[1]))Label(tags[1],earth?"MOON":"ENCELADUS",.01f,ice);
        Marker=Project(ship-SolarSystem.Position(earth?399:699,t));
        if(earth){
            var last=Project(MissionTrack.EarthOffset(-54,MissionTrack.Date(-54)));
            for(int i=1;i<=94;i++){
                float c=-54+i*.5f;
                var q=Project(MissionTrack.EarthOffset(c,MissionTrack.Date(c)));
                if(i%2!=0 || MissionTrack.Date(c)<t)Route(last,q,.0018f,MissionTrack.Date(c)<t?mint:course);
                last=q;
            }
        }
    }
    public void Display(Voyage trip,CrewSeat seat)
    {
        var m=trip.Mission;
        DrawBearings(trip);
        root.gameObject.SetActive(m.Active && Visible);
        if(!m.Active || !Visible){Fraction=(float)m.SolarFraction;return;}
        bool held=Held;
        if(wasHeld!=held){lastTime=double.NaN;wasHeld=held;}
        if(held){
            root.position=palms[support]+Vector3.up*.125f;
            var facing=Vector3.ProjectOnPlane(root.position-Eye,Vector3.up);
            if(facing.sqrMagnitude>.001f)root.rotation=Quaternion.LookRotation(facing);
        }
        int view=View(m);
        if(view!=choice || lastSeat!=(int)seat)ResetView();
        choice=view;
        var state=trip.Orbit;
        string label=m.Launching?"EARTH":!m.Outbound?(m.Surface?"ENCELADUS":"SATURN"):
            m.Elapsed<31?"EARTH":m.Elapsed<47?"MOON":"SOLAR CRUISE";
        if(lastSeat==(int)seat && lastView==view && lastLabel==label &&
            Math.Abs(lastTime-state.Time)<(view>=3?.04:1) && (m.Interplanetary || Fraction==(m.Outbound?0:1)))return;
        lastTime=state.Time;lastSeat=(int)seat;lastLabel=label;lastView=view;
        float scale=held?.74f:.72f;
        if(!held){
            root.localRotation=Quaternion.identity;
            // Fixed in the seated work area, independent of gaze and hand tracking.
            root.localPosition=new((int)seat-.5f,-.028f,.46f);
        }
        root.localScale=Vector3.one*scale;
        normal=Vector3.back;
        right=Vector3.Cross(normal,Vector3.up);
        pos.Clear();colors.Clear();ix.Clear();uv.Clear();
        Vector3 basePoint=Vector3.down*.155f;
        for(int i=0;i<18;i++){
            float a=i*PI/9;
            var end=tilt*new Vector3(Cos(a),0,Sin(a));
            Line(basePoint+end*.05f,end*.157f,.0011f,new Color(.2f,.92f,1,.14f));
        }
        // Back the luminous traces with a translucent ecliptic plane so
        // they remain legible against clouds and bright surface ice.
        for(int i=0;i<96;i++){
            float a=2*PI*i/96,b=2*PI*(i+1)/96;
            Vector3 d=tilt*new Vector3(Cos(a),0,Sin(a));
            Vector3 e=tilt*new Vector3(Cos(b),0,Sin(b));
            Quad(Vector3.zero,d*.159f,e*.159f,Vector3.zero,new Color(.016f,.052f,.119f,.88f));
            if(i%2==0)Line(d*(i%8==0?.149f:.155f),d*.161f,.0013f,ice);
        }
        Ring(Vector3.zero,.16f,.0014f,new Color(.32f,.91f,.95f,.79f),96);
        Fraction=(float)m.SolarFraction;
        KmPerMetre=ranges[view]/(aperture*zoom);
        Focus(view,state.Time);
        if(view<3)Solar(view,state.Time,m.Location);
        else Local(view==3,state.Time,m.Location);
        var title=Vector3.up*.112f;
        if(Marker.magnitude<.16f){
            Ring(Marker,.010f,.0019f,mint,32);
            var tip=Marker+Vector3.up*.022f;
            Line(Marker,tip,.0018f,mint);
            Quad(tip+Vector3.up*.015f,tip+right*.009f,tip+Vector3.up*.004f,tip-right*.009f,Color.white);
            Line(tip+Vector3.up*.014f,title-Vector3.up*.012f,.0013f,mint);
            Label(title,"YOU  /  "+label,.013f,mint);
        }
        else Label(title,"SHIP OUT OF VIEW",.012f,course);
        Label(basePoint+Vector3.up*.018f,RadiusLabel(view)+" RADIUS",.0095f,ice);
        if(selection>=0){
            var p=bodies[view<3?selection:selection>=8?1:0];
            if(Inside(p))Ring(p,.015f,.002f,course,32);
            Label(basePoint+Vector3.up*.041f,Selection+"  /  "+Range(m).ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" KM",.011f,course);
        }
        for(int i=0;i<2;i++)if(pointing[i])Disc(cursor[i],.004f,grab==i?course:mint);
        string date=state.Date.ToString("dd MMM yyyy",System.Globalization.CultureInfo.InvariantCulture).ToUpperInvariant();
        Label(title+Vector3.up*.025f,date+"   /   "+MissionTrack.SolarSpeed(m).ToString("F1",System.Globalization.CultureInfo.InvariantCulture)+" KM/S  SUN",.0105f,ice);
        mesh.Clear();mesh.SetVertices(pos);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(ix,0);
    }
}
