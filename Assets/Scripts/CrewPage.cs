using UnityEngine;
using Phase=CrewLink.Phase;

public sealed partial class Helm
{
    static readonly Rect Call=new(668,255,128,64),Cancel=new(805,255,128,64);
    const string Keys="123456789.0<";
    string address="";
    bool entering;
    static Rect Digit(int i)=>new(659+i%4*71,45+i/4*46,65,42);
    bool CrewTouch(Vector2 p)
    {
        if(p.x<650 || p.y>=326 || !Pane(p))return false;
        if(entering)
        {
            for(int i=0;i<12;i++)
                if(Digit(i).Contains(p))
                {
                    if(i==11){if(address.Length>0)address=address.Substring(0,address.Length-1);}
                    else if(address.Length<15)address+=Keys[i];
                    Sound(1.1f);
                    return true;
                }
        }
        if(Cancel.Contains(p))
        {
            entering=false;
            Link.Close();Sound(.9f);
        }
        else if(Call.Contains(p))
        {
            Sound(1.1f);
            if(Link.Status==Phase.Confirm)Link.Accept();
            else if(!Link.Busy)
            {
                if(Seat==CrewSeat.Flight)Link.Host(CrewLink.AddressOnLan());
                else if(!entering)
                {
                    string local=CrewLink.AddressOnLan();
                    address=local.Substring(0,local.LastIndexOf('.')+1);
                    entering=true;
                }
                else
                {
                    Link.Join(address);
                    entering=!Link.Busy;
                }
            }
        }
        return true;
    }
    void CrewPage()
    {
        bool flight=Seat==CrewSeat.Flight;
        if(flight)entering=false;
        Box(10,6,300,180,Ink);
        Box(10,214,300,112,Ink);
        Text("CALIBRATION",160,30,22,Gold,true);
        Text("TAP AN INSTRUMENT",160,63,17,White,true);
        Text("DRAG WHITE INTO GREEN",160,88,17,Mint,true);
        Text("OR PINCH AND MOVE",160,112,17,Ice,true);
        Text("USE - / + FOR FINE CONTROL",160,150,15,Lilac,true);
        Text("FLIGHT      "+Ship.ReadyCount(0,6)+" / 6",160,239,17,Peach,true);
        Text("SYSTEMS   "+Ship.ReadyCount(6,6)+" / 6",160,267,17,Ice,true);
        Text("SHIP   "+Pc(Ship.Efficiency),160,298,18,Mint,true);
        Round(650,6,300,180,12,Ink);
        Round(650,214,300,112,12,Ink);
        if(entering)
        {
            Text("IP  "+address+"_",800,24,22,White,true);
            for(int i=0;i<12;i++)SoftKey(Digit(i),Keys[i].ToString(),Lilac,22);
            Text(Link.Message=="CHECK ADDRESS"?"CHECK ADDRESS":"SHARES HEAD + HANDS",800,234,16,Gold,true);
            SoftKey(Call,"JOIN",Mint);SoftKey(Cancel,"CANCEL",Rose);
            return;
        }
        var state=Link.Status;
        bool host=state==Phase.Hosting,check=state==Phase.Confirm;
        bool waiting=state==Phase.Waiting || state==Phase.Dialling;
        Text("TWO CREW",800,31,22,Ice,true);
        if(Link.Paired)
        {
            Text("LINKED   /   "+Link.Number,800,72,21,Mint,true);
            Text("FLIGHT SETS THE COURSE",800,113,16,White,true);
            Text("SHARING HEAD + HANDS",800,143,14,Lilac,true);
        }
        else if(host)
        {
            Text("ENTER ON SYSTEMS",800,73,17,Lilac,true);
            Text(Link.Address,800,112,25,White,true);
            Text("WAITING FOR CREW",800,153,16,Ice,true);
        }
        else if(check || waiting)
        {
            Text("MATCH BOTH NUMBERS",800,69,16,Lilac,true);
            Text(Link.Number,800,109,32,Gold,true);
            Text(check?"ACCEPT IF THEY MATCH":"FLIGHT MUST ACCEPT",800,153,14,White,true);
        }
        else
        {
            Text("ON THE SAME WI-FI",800,68,17,White,true);
            Text("1    FLIGHT HOSTS",800,99,17,Peach,true);
            Text("2    SYSTEMS JOINS",800,125,17,Mint,true);
            Text("3    MATCH THE NUMBER",800,151,15,Lilac,true);
        }
        Text(Link.Busy?(Link.Paired?"CREW CONNECTED":"SHARES HEAD + HANDS"):Link.Message,800,235,16,Gold,true);
        if(check||!Link.Busy)SoftKey(Call,check?"ACCEPT":flight?"HOST":"JOIN",Mint);
        if(Link.Busy)SoftKey(Cancel,Link.Paired?"LEAVE":"CANCEL",Rose);
        else Text(flight?"AS FLIGHT":"AS SYSTEMS",867,286,14,White,true);
    }
}
