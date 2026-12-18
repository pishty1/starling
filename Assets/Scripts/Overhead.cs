using UnityEngine;

public sealed partial class Helm
{
    readonly Mesh[] overhead=new Mesh[2];
    static readonly string[] Conditions={"SOLAR GLARE","GRAVITY SHIFT","DENSE TRAFFIC","RING DUST","LONG TRANSIT","RADIO NOISE","CLOUD DECK","SOLAR HEAT"};
    static readonly Color[] PlanetInk={Ice,Rose,Peach,Gold,Mint,Lilac,Gold,White};
    void MountDisplay(int i,Transform parent,Material glass)
    {
        int sign=2*i-1;
        var mesh=overhead[i]=new Mesh{name="Canopy readout"};
        mesh.MarkDynamic();
        var t=Voyage.Draw(i==0?"Port survey":"Starboard systems",mesh,glass,parent);
        t.localRotation=Quaternion.Euler(-31,54*sign,0);
        t.localPosition=new Vector3(.94f*sign,.363f,.321f)-t.localRotation*Vector3.forward*.010f;
        t.localScale=Vector3.one*.69f;
    }
    static readonly Rect OrbitButton=new(152,125,149,52);
    void OrbitMap(Vector2 center,float radius)
    {
        // North-pole projection. Orbital range and the ring radii use
        // the same scale. The moon and Sun indicator are enlarged markers.
        float scale=radius/238400f;
        float body=SaturnOrbit.Equator*scale;
        var state=Trip.Orbit;
        Ring(center,radius,2,Graph);
        Ring(center,body*1.52f,body*.48f,Slate);
        Ring(center,body*2.08f,2,Gold);
        Spot(center,body,Peach);
        Vector2 Project(Vector3 v)=>new Vector2(v.z,-v.x);
        Vector2 marker=center+Project(state.Position)*scale;
        var arc=state.Longitude;
        for(int i=0;i<12;i++){
            float u=(arc-i*4)*Mathf.Deg2Rad;
            Spot(center+new Vector2(Mathf.Cos(u),-Mathf.Sin(u))*radius,2,Color.Lerp(Ice,Graph,i/12f));
        }
        Spot(marker,7,Ink);Spot(marker,5,White);
        var light=Project(state.SunEquatorial).normalized;
        Line(center+light*(radius*.63f),center+light*(radius*.88f),2,Gold);
        Spot(center+light*(radius*.88f),3,Gold);
    }
    void OrbitGlass()
    {
        var state=Trip.Orbit;
        var m=Trip.Mission;
        Box(10,6,300,180,Ink);
        if(!m.Outbound || m.Manoeuvre)Cap(14,10,292,29,Ice,true,true);
        if(m.Manoeuvre)
        {
            Text("BURN SOLUTION",24,25,16,Ink);
            Text("EARTH",292,25,14,Ink,false,true);
            // Tangential and radial velocity at the burn point define the
            // osculating conic. Draw only its forward arc for escape.
            double pitch=m.Pitch*Mathf.Deg2Rad;
            double vt=MissionTrack.BurnSpeed(m.Insertion)+m.Delta*.001*System.Math.Cos(pitch);
            double vr=m.Delta*.001*System.Math.Sin(pitch);
            double k=MissionTrack.Parking*vt/MissionTrack.EarthMu;
            float scale=m.Insertion?43:52;
            var centre=new Vector2(m.Insertion?80:123,112);
            float radius=m.Insertion?6791:435000;
            Vector2 last=default;
            Color trace=m.Locked?Mint:Gold;
            for(int i=0;i<=128;i++){
                float a=i*(2*Mathf.PI/128);
                double den=1+(k*vt-1)*System.Math.Cos(a)-k*vr*System.Math.Sin(a);
                if(den<=0)break;
                float dist=(float)(MissionTrack.Parking*k*vt/den)*scale/radius;
                var next=centre+new Vector2(Mathf.Cos(a),-Mathf.Sin(a))*dist;
                bool Inside(Vector2 p)=>p.x>16 && p.x<151 && p.y>46 && p.y<179;
                if(i>0 && Inside(next) && Inside(last))Line(last,next,2,trace);
                last=next;
            }
            Spot(centre,m.Insertion?39:4,Graph);
            Ring(centre,m.Insertion?39:4,1.5f,Ice);
            Spot(centre+Vector2.right*(scale*6791/radius),3,Mint);
            Text("CURRENT",157,62,14,Lilac);
            Text(MissionTrack.BurnSpeed(m.Insertion).ToString("F3")+" KM/S",157,85,16,White);
            Text("TARGET DV",157,116,14,Lilac);
            Text(MissionTrack.DeltaV(m.Insertion).ToString("F0")+" M/S",157,141,18,trace);
            return;
        }
        if(m.Outbound)
        {
            Sweep(14,9,194,70,54,30,Peach);
            Text("FLIGHT PLAN",89,25,19,Ink,true);
            Box(212,9,20,30,Gold);Cap(236,9,69,30,Lilac,false,true);
            Text("SOL",269,25,16,Ink,true);
            int leg=m.Elapsed<31?0:m.Elapsed<47?1:2;
            for(int j=0;j<3;j++)
            {
                float y=66+j*43;
                var color=j==leg?Gold:j<leg?Mint:Lilac;
                Box(14,y-18,54,36,color);
                Box(14,y+18,54,7,Ink);
                Text("0"+(j+1),50,y,17,Ink,true);
                if(j==leg)Cap(77,y-18,228,36,Slate,false,true);
                Text(j==0?"EARTH":j==1?"MOON":"SATURN",88,y,20,color);
                Text(j==0?(m.Docked?"PAD 07":m.Returning?"RETURN":m.Launching?"LAUNCH":m.Elapsed<5?"ORBIT":"ESCAPE"):j==1?"FLYBY":"ARRIVAL",290,y,16,White,false,true);
            }
            return;
        }
        Text("ENCELADUS   /   ORBIT",24,25,16,Ink);
        OrbitMap(new Vector2(80,111),56);
        Text(state.Range.ToString("N0")+" KM",151,60,18,White);
        Text(state.Speed.ToString("F3")+" KM/S",151,86,16,Mint);
        int minutes=(int)(state.Time/60)%1440;
        Text((minutes/60).ToString("00")+":"+(minutes%60).ToString("00")+" TDB",151,109,15,Lilac);
        if(m.Waiting && !Link.Guest && m.Drill==0)
            SoftKey(OrbitButton,m.Accelerated?"SET 1X":"SET 600X",m.Accelerated?Gold:Ice,16);
        else Text(m.Waiting?(m.Accelerated?"600X":"1X"):"TRANSFER",151,150,15,Gold);
    }
    void Overhead(int side)
    {
        points.Clear();colors.Clear();uv.Clear();indices.Clear();
        var m=Trip.Mission;
        int stop=Trip.Target,next=(stop+1)%Voyage.Stops;
        Color world=PlanetInk[stop];
        bool flight=side==0;
        float sky=flight?0:586,ship=flight?586:0;
        void Frame(float x,float w,string title,Color c)
        {
            Box(x+3,4,w-6,392,Ink);
            Sweep(x+5,7,w-116,88,13,43,c);
            Box(x+w-106,7,25,43,Peach);
            Cap(x+w-76,7,69,43,Lilac,false,true);
            Text(title,x+40,30,25,Ink);
            Text(x==sky?"NAV":"SYS",x+w-44,30,21,Ink,true);
            Box(x+5,100,13,64,Lilac);Box(x+5,169,13,116,Peach);
            Box(x+5,290,13,89,c);
            Box(x+5,384,w-121,9,c);Cap(x+w-111,384,104,9,Lilac,false,true);
        }
        Frame(sky,flight?574:374,flight?"01    /    LOCAL SPACE":"LOCAL SPACE",world);
        Frame(ship,flight?374:574,flight?"SHIP STATUS":"02    /    SHIP STATUS",flight?Peach:Ice);
        float cx=sky+(flight?141:81),cy=flight?157:142,r=flight?75:43;
        var center=new Vector2(cx,cy);
        if(m.Active && !m.Outbound)OrbitMap(center,r*1.12f);
        else
        {
        // Latitude bands, a tilted orbital plane and the current leg marker.
        Spot(center,r,Graph);
        for(int i=-8;i<=8;i++)
        {
            float y=i*.109f,w=r*Mathf.Sqrt(1-y*y);
            Box(cx-w,cy+y*r-1,w*2,2,i%3==0?world:Slate);
        }
        Ring(center,r,3,world);
        Vector2 Orbit(float t)
        {
            float u=Mathf.Cos(t)*r*1.56f,v=Mathf.Sin(t)*r*.39f;
            return center+new Vector2(.945f*u+.327f*v,-.327f*u+.945f*v);
        }
        for(int i=0;i<60;i++)
        {
            var a=Orbit(i*Mathf.PI/30);
            if(i>=30 && (a-center).magnitude<r)continue;
            Line(a,Orbit((i+1)*Mathf.PI/30),3,Gold);
        }
        var marker=Orbit(Trip.Progress*Mathf.PI);
        Spot(marker,11,Ink);Spot(marker,7,White);
        }
        float x=sky+(flight?281:164);
        Text(m.Outbound?"SOL   /   01":m.Active?"SATURN   /   602":Trip.Binary?"LUMEN   /   02":"SOL   /   01",x,85,17,Lilac);
        Text(m.Outbound?m.Reference:m.Active?"ENCELADUS":Voyage.Names[stop],x,flight?132:121,m.Active?(flight?31:23):(flight?43:30),White);
        Text(m.Active && !m.Outbound?"TO SURFACE":"ALTITUDE",x,flight?188:158,17,world);
        Text(m.Active?m.Height:Trip.Altitude.ToString("N0",System.Globalization.CultureInfo.InvariantCulture)+" KM",x,flight?222:186,flight?27:20,White);
        float width=flight?519:319;
        float at=flight?281:245;
        Round(sky+26,at-21,width,42,10,Graph);
        Text(m.Active?(m.Surface && !m.Complete?(m.Quiet?"LOW SPRAY   /   2 G":"HIGH SPRAY   /   1 G"):m.Phase):Conditions[stop],sky+26+width/2,at,22,Gold,true);
        if(!flight)Text(Trip.Paused?"HOLD":m.Active && m.Waiting?"ON STATION":"ON COURSE",sky+186,297,20,Mint,true);
        Text(m.Active && !m.Outbound?"STORED":"NEXT",sky+27,341,18,world);
        Text(m.Outbound?(m.Launching?"ORBIT":m.Elapsed<31?"MOON":m.Elapsed<47?"SATURN":"ENCELADUS"):m.Active?m.Count+" / 3    "+m.Grams+" G":Voyage.Names[next],sky+width+25,341,22,White,false,true);
        Bars(sky+27,364,40,width/40,Trip.Progress,world,9);
        float radius=flight?51:85;
        var dial=new Vector2(ship+(flight?92:138),flight?159:181);
        Ring(dial,radius,9,Graph);
        Gauge(dial.x,dial.y,radius+4,-90,360*Ship.Efficiency,Mint);
        Text(Pc(Ship.Efficiency),dial.x,dial.y-5,flight?29:44,White,true);
        Text("OUTPUT",dial.x,dial.y+(flight?21:37),flight?13:18,Mint,true);
        if(!flight)
        {
            for(int i=0;i<4;i++)
            {
                float level=i==0?Ship.Drive*(m.Passage?m.Output:1):i==1?Ship.Survey:i==2?Ship.Comfort:Ship.Shield;
                float y=89+i*54;
                Text(i==0?"DRIVE":i==1?"SURVEY":i==2?"CABIN":"SHIELD",ship+270,y,20,White);
                Text(Pc(level),ship+542,y,20,level<.8f?Gold:Mint,false,true);
                Bars(ship+270,y+18,25,11,level,i%2==0?Ice:Lilac,10);
            }
        }
        else
        {
            Text("CALIBRATED",ship+180,109,18,Ice);
            Text(Ship.ReadyCount()+" / 12",ship+180,153,34,White);
            Text(Link.Paired?"TWO CREW":"SOLO",ship+180,198,18,Mint);
        }
        for(int i=0;i<2;i++)
        {
            float y=(flight?277:321)+i*(flight?69:42);
            Text(i==0?"FLIGHT":"SYSTEMS",ship+28,y,19,i==0?Peach:Ice);
            for(int j=0;j<6;j++)
            {
                float w=flight?34:64;
                float a=ship+(flight?146:149)+j*w;
                Round(a,y-11,w-6,22,5,Ship.Tuned(i*6+j)?Mint:Gold);
                if(!Ship.Tuned(i*6+j))Box(a+w*.5f-5,y-6,4,12,Ink);
            }
        }
        var mesh=overhead[side];
        mesh.Clear();mesh.SetVertices(points);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
    }
}
