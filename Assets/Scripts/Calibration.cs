using UnityEngine;

// The tuner uses the two centre panes at either seat so even the outboard
// instruments can be adjusted without leaning over the console.
public sealed partial class Helm
{
    static readonly Color Mint=C(0x80E7BC),Slate=C(0x211A36),Graph=C(0x453756);
    static readonly string[] Percent=System.Array.ConvertAll(
        System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Range(0,101)),n=>n+"%");
    static readonly Rect Face=new(330,6,300,180), Lower=new(330,214,300,112);
    static readonly Rect Minus=new(340,262,70,58),Done=new(416,262,128,58),Plus=new(550,262,70,58);
    public int Selected {get;private set;}=-1;
    int finger=-1;
    float lastLock=-1;
    ShipSystems Ship=>Trip.Ship;
    ShipSystems.Instrument Job=>ShipSystems.Jobs[Selected];
    public bool OnSurveyRail(int hand)=>Dragging(hand) && rail>=0;
    public bool Dragging(int hand)=>finger==hand;
    public void Release(int hand){if(grabbing==hand){grabbing=-1;travel=0;}if(finger==hand)finger=rail=-1;}
    void CloseTuner(){grabbing=Selected=finger=rail=-1;travel=0;}
    static string Pc(float v)=>Percent[Mathf.Clamp(Mathf.RoundToInt(v*100),0,100)];
    static bool IsInstrument(Vector2 p)=>Pane(p) && p.y<(p.x>=650?270:326);
    public static Vector2 PanelCentre(int index)=>new(160+320*(index%3),index<3?92:index==5?242:274);
    public static Vector2 PointOnControl(ShipSystems.Control kind,float value)
    {
        if(kind==ShipSystems.Control.Dial)
        {
            float a=(value-.5f)*2.86f;
            return new Vector2(480+84*Mathf.Sin(a),164-84*Mathf.Cos(a));
        }
        return new Vector2(361+238*value,kind==ShipSystems.Control.Phase?139:118);
    }
    static float ReadControl(ShipSystems.Control kind,Vector2 p)
    {
        if(kind==ShipSystems.Control.Dial)
            return Mathf.Clamp01(.5f+Mathf.Atan2(p.x-480,Mathf.Max(1,164-p.y))/2.86f);
        return Mathf.Clamp01((p.x-361)/238);
    }
    void Adjust(float value)
    {
        bool set=Ship.Tuned(Selected);
        Ship.Set(Seat,Selected%6,value);
        if(!set && Ship.Tuned(Selected))
        {
            lastLock=Time.unscaledTime;
            Sound(Ship.ReadyCount()==12?1.8f:1.42f);
        }
    }
    public void Drag(int hand,Vector2 p)
    {
        if(!Dragging(hand))return;
        if(grabbing==hand){Slide(hand,p);return;}
        if(rail>=0){MoveRail(p);return;}
        if(Selected<0)return;
        if(!new Rect(288,29,384,190).Contains(p)){Release(hand);return;}
        Adjust(ReadControl(Job.Kind,p));
    }
    void Sound(float pitch)
    {
        if(Muted)return;
        tap.pitch=pitch;
        tap.Play();
    }
    bool InstrumentTouch(int hand,Vector2 p)
    {
        if(Help || !IsInstrument(p))return false;
        if(finger>=0)return true;
        if(Selected>=0 && Face.Contains(p))
        {
            if(p.y>=72)
            {
                finger=hand;
                Drag(hand,p);
            }
            return true;
        }
        if(Selected>=0 && Lower.Contains(p))
        {
            if(Done.Contains(p)){CloseTuner();Sound(1.03f);}
            else if(Minus.Contains(p) || Plus.Contains(p))
            {
                float step=Plus.Contains(p)?.025f:-.025f;
                Adjust(Ship.Setting(Selected)+step);
                if(!Ship.Tuned(Selected))Sound(.8f);
            }
            return true;
        }
        Selected=6*(int)Seat+(p.y<200?0:3)+(int)(p.x/320);
        lastLock=-1;
        Sound(.84f);
        return true;
    }
    void Line(Vector2 a,Vector2 b,float width,Color color)
    {
        var d=(b-a).normalized;
        var t=new Vector2(-d.y,d.x)*(width*.5f);
        int n=points.Count;
        Point(a.x+t.x,a.y+t.y,color);Point(b.x+t.x,b.y+t.y,color);
        Point(b.x-t.x,b.y-t.y,color);Point(a.x-t.x,a.y-t.y,color);
        Tri(n,n+1,n+2);Tri(n,n+2,n+3);
    }
    void Spot(Vector2 p,float r,Color color)=>Round(p.x-r,p.y-r,2*r,2*r,r,color);
    void Status(int i)
    {
        int j=i%6;
        float x=222+320*(j%3),y=j<3?8.5f:216.5f;
        bool set=Ship.Tuned(i);
        bool hover=activeStation && !Help &&
            (Hovering(Pointer[0],j)||Hovering(Pointer[1],j));
        Color c=set?Mint:Gold;
        Cap(x,y,84,23,hover?White:set?Slate:Lilac,false,true);
        Text(set?"IN TUNE":"TUNE",x+33,y+11.5f,15,hover||!set?Ink:Mint,true);
        if(set)
        {
            Line(new(x+61,y+11),new(x+65,y+15),2,c);
            Line(new(x+65,y+15),new(x+73,y+7),2,c);
        }
        else
        {
            float k=Ship.Goal(i)>Ship.Setting(i)?1:-1;
            Line(new(x+58,y+12),new(x+72,y+12),2,Ink);
            Line(new(x+65,y+6),new(x+65+k*7,y+12),2,Ink);
            Line(new(x+65,y+18),new(x+65+k*7,y+12),2,Ink);
        }
        if(hover||Selected==i)
            Box(x-193,y+24,283,2,Selected==i?White:c);
    }
    bool Hovering(Vector2 p,int j)=>IsInstrument(p) && (Selected<0 || (!Face.Contains(p)&&!Lower.Contains(p))) &&
        (p.y<200?0:3)+(int)(p.x/320)==j;
    void Gauge(float x,float y,float radius,float start,float sweep,Color c)
    {
        var centre=new Vector2(x,y);
        Vector2 Edge(float degrees)
        {
            float a=degrees*Mathf.Deg2Rad;
            return centre+radius*new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        }
        int count=Mathf.CeilToInt(sweep/5);
        var p=Edge(start);
        for(int k=1;k<=count;k++)
        {
            var q=Edge(start+sweep*k/count);
            Line(p,q,7,c);p=q;
        }
    }
    void Readings(bool flight)
    {
        float heat=Trip.Mission.Passage?Trip.Mission.Temperature:Ship.Heat;
        int first=flight?0:6;
        // Keep the sixth instrument header and a compact live meter above the cabin keys.
        Box(667,243,281,83,Ink);
        float meterLevel=flight?Ship.Quality(5):heat*.01f;
        Color tint=flight?Mint:Rose;
        Text(flight?"SIGNAL":"DRIVE",675,256,15,White);
        Bars(733,252,25,6,meterLevel,tint,8);
        Text(flight?Pc(meterLevel):Mathf.RoundToInt(heat)+" C",937,256,16,tint,false,true);
        for(int j=0;j<6;j++)Status(first+j);
        if(flight)
        {
            // Scan gain, residual roll and available radar returns.
            Box(165,156,132,8,Ink);
            Bars(166,158,25,5,Ship.Quality(0),Ice);
            Text(Ship.Roll.ToString("+0.0;-0.0;0.0",System.Globalization.CultureInfo.InvariantCulture),588,106,16,Ink,true);
            Text(Mathf.RoundToInt(24*Ship.Quality(2)).ToString(),935,138,18,White,false,true);
            Text(Mathf.RoundToInt(Ship.CourseError)+" MS",161,302,13,Lilac,true);
            Text(Pc(Ship.Drive),475,316,16,Mint,true);
            // A common gauge in the recess between the analogue dials.
            const float x=1051.43f;
            depth=-.017f;
            int count=Ship.ReadyCount();
            Color c=count==12?Mint:Gold;
            Round(x-47,154,94,92,12,c);
            Round(x-45,156,90,88,10,Ink);
            Text(Link.Paired?"LINK":"SHIP",x,171,14,White,true);
            Text(Pc(Ship.Efficiency),x,199,27,c,true);
            Text(count+" / 12",x,227,16,Ice,true);
            depth=0;
        }
        else
        {
            Gauge(99,106.5f,54,-90,360*Ship.Setting(6),Peach);
            Bars(814,156,24,5,Ship.Shield,Mint,6);
            Bars(195,304,20,5,Ship.Quality(9),Mint,6);
            Text(Pc(Ship.Setting(6)),99,102,24,White,true);
            Text(Pc(Ship.Setting(6)),293,51,18,White,false,true);
            Bars(182,63,17,6.5f,Ship.Setting(6),Peach);
            Text((19+4*Ship.Setting(7)).ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"%",357,75,21,Mint);
            Text(Pc(Ship.Comfort),456,75,21,Gold);
            Text(Pc(Ship.Shield),814,81,24,Mint);
            Text(ShipSystems.Jobs[8].Read(Ship.Setting(8)),814,137,20,Ice);
            Text(ShipSystems.Jobs[9].Read(Ship.Setting(9)),194,282,18,Mint);
            for(int i=0;i<3;i++)
            {
                float level=i==0?Ship.Setting(10):i==1?1-Ship.Setting(10):Ship.Quality(10);
                Bars(381.5f,254+i*25.5f,21,9,level,i==0?Ice:i==1?Peach:Lilac,16);
                Text(Pc(level),616,262+i*25.5f,15,White,false,true);
            }
        }
    }
    void Bars(float x,float y,int count,float step,float value,Color c,float h=7)
    {
        for(int j=0;j<count;j++)Box(x+j*step,y,step-1.5f,h,(j+.5f)/count<=value?c:Graph);
    }
    void Tuner(int instrument)
    {
        var job=ShipSystems.Jobs[instrument];
        var kind=job.Kind;
        float value=Ship.Setting(instrument),target=Ship.Goal(instrument);
        bool set=Ship.Tuned(instrument);
        var current=PointOnControl(kind,value);
        Color c=set?Mint:Gold;
        Box(330,6,300,180,Ink);
        Cap(334,10,292,27,c,true,true);
        Text(job.Name,346,23,19,Ink);
        Text(set?"IN TUNE":"ADJUST",615,23,15,Ink,false,true);
        Text(job.Read(value),345,55,20,White);
        Text("GOAL  "+job.Read(target),615,55,16,Mint,false,true);
        Box(344,69,272,1.5f,Graph);
        if(kind==ShipSystems.Control.Phase)
        {
            for(int k=0;k<2;k++)
            {
                Vector2 last=default;
                for(int i=0;i<=80;i++)
                {
                    float u=i/80f;
                    var p=new Vector2(361+238*u,99+17*Mathf.Sin((u*2.5f-(k==0?target:value)*.86f)*Mathf.PI*2));
                    if(i>0)Line(last,p,k==0?5:2.5f,k==0?Mint:White);
                    last=p;
                }
            }
        }
        if(kind==ShipSystems.Control.Dial)
        {
            for(int j=0;j<61;j++)
            {
                var a=PointOnControl(kind,j/60f);
                var inward=(new Vector2(480,164)-a).normalized;
                Line(a,a+inward*(j%5==0?14:8),j%5==0?3:2,Graph);
            }
            Line(new(480,164),current,4,c);
            Spot(new(480,164),9,c);
        }
        else
        {
            for(int j=0;j<=40;j++)
            {
                float h=j%5==0?14:9;
                Box(360+j*5.95f,current.y-h,2,2*h,Graph);
            }
            Box(361,current.y-2,238,4,Lilac);
        }
        for(int j=0;j<12;j++)
        {
            float t=target-ShipSystems.Tolerance+j*ShipSystems.Tolerance/6;
            Line(PointOnControl(kind,t),PointOnControl(kind,t+ShipSystems.Tolerance/6),15,Mint);
        }
        Spot(current,11,Ink);
        Spot(current,7,White);
        if(Time.unscaledTime-lastLock<.38f && set)Ring(current,13+(Time.unscaledTime-lastLock)*34,2,Mint);
        Text(kind==ShipSystems.Control.Phase?"MATCH THE WAVES":kind==ShipSystems.Control.Dial?"TURN":"SLIDE",
            kind==ShipSystems.Control.Dial?367:480,167,14,Lilac,true);
        Box(330,214,300,111,Ink);
        Text(job.Task,480,228,15,White,true);
        Text(set?"LOCKED   /   "+Ship.ReadyCount()+" OF 12":"MOVE WHITE DOT INTO GREEN",480,248,15,c,true);
        SoftKey(Minus,"-",Lilac,28);SoftKey(Done,"DONE",c,19);SoftKey(Plus,"+",Lilac,28);
    }
    void SoftKey(Rect rect,string label,Color c,float size=17)
    {
        bool hot=rect.Contains(Pointer[0])||rect.Contains(Pointer[1]);
        float tab=rect.width>190?19:0;
        if(tab>0){
            Cap(rect.x,rect.y,tab+9,rect.height,hot?White:c,true,false);
            tab+=13;
        }
        Cap(rect.x+tab,rect.y,rect.width-tab,rect.height,hot?White:c,tab==0,true);
        Text(label,rect.center.x+tab*.32f,rect.center.y,size+1,Ink,true);
    }
}
