using System;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using UnityEngine;

// A direct connection between two headsets on one trusted local network.
// No discovery, accounts or background listener. Flight
// approves a matching call number before sending any flight data.
public sealed class CrewLink : IDisposable
{
    public enum Phase { Solo, Hosting, Dialling, Waiting, Confirm, Flight, Systems }
    public Phase Status {get;private set;}
    public bool Guest=>Status==Phase.Systems;
    public bool Busy=>Status!=Phase.Solo;
    public bool Paired=>Guest || Status==Phase.Flight;
    public string Message {get;private set;}="LOCAL WI-FI";
    public string Address {get;private set;}
    public string Number=>number.ToString("D4");
    const int Port=38767, Size=52+CrewPose.Bytes+Expedition.Bytes, Version=14;
    public readonly CrewPose LocalPose=new(), RemotePose=new();
    const byte Hello=1, World=2, Settings=3;
    TcpListener server;
    TcpClient peer;
    IAsyncResult dial;
    readonly byte[] incoming=new byte[Size],outgoing=new byte[Size];
    int number,read,written=Size;
    float next,deadline;
    public struct Route
    {
        public int speed;
        public float time,cover;
        public bool paused;
        public Expedition mission;
    }
    public static bool Local(IPAddress ip)
    {
        if(ip==null||ip.AddressFamily!=AddressFamily.InterNetwork)return false;
        var b=ip.GetAddressBytes();
        return b[0]==10 || (b[0]==192 && b[1]==168) || (b[0]==172 && b[1]>=16 && b[1]<=31)
#if UNITY_EDITOR
            || IPAddress.IsLoopback(ip)
#endif
            ;
    }
    public static string AddressOnLan()
    {
        try
        {
            foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if(adapter.NetworkInterfaceType==NetworkInterfaceType.Loopback || adapter.OperationalStatus==OperationalStatus.Down)continue;
                foreach(var item in adapter.GetIPProperties().UnicastAddresses)
                    if(Local(item.Address) && !IPAddress.IsLoopback(item.Address))return item.Address.ToString();
            }
        }
        catch(Exception){ /* Some mobile backends expose only the host address list. */ }
        try
        {
            foreach(var ip in Dns.GetHostAddresses(Dns.GetHostName()))
                if(Local(ip) && !IPAddress.IsLoopback(ip))return ip.ToString();
        }
        catch(SocketException){}
        return "";
    }
    public void Host(string address)
    {
        Close();
        if(!IPAddress.TryParse(address,out var ip)||!Local(ip)){Message="CHECK WI-FI";return;}
        try
        {
            server=new TcpListener(ip,Port);
            server.Start(1);Address=address;
            Status=Phase.Hosting;
        }
        catch(SocketException){Close("HOST UNAVAILABLE");}
    }
    public void Join(string address)
    {
        Close();
        if(!IPAddress.TryParse(address,out var ip)||!Local(ip)||ip.ToString()!=address){Message="CHECK ADDRESS";return;}
        try
        {
            peer=new TcpClient(AddressFamily.InterNetwork);
            dial=peer.BeginConnect(ip,Port,null,null);
            number=new System.Random().Next(1000,10000);
            Status=Phase.Dialling;
            deadline=Time.realtimeSinceStartup+9;
        }
        catch(SocketException){Close("CHECK THE HOST");}
    }
    public void Accept()
    {
        if(Status!=Phase.Confirm)return;
        Status=Phase.Flight;
        server.Stop();server=null;
        next=0;
    }
    public void Close(string message="LOCAL WI-FI")
    {
        server?.Stop();peer?.Close();
        peer=null;server=null;dial=null;
        Array.Clear(outgoing,0,Size);Array.Clear(incoming,0,Size);
        LocalPose.Clear();RemotePose.Clear();
        Status=Phase.Solo;Message=message;number=read=0;written=Size;next=0;
    }
    public void Dispose()=>Close();
    void Connected(float time)
    {
        peer.NoDelay=true;peer.Client.Blocking=false;
        deadline=time+6;
    }
    public void Tick(Voyage voyage)
    {
        if(!Busy)return;
        var route=new Route {mission=voyage.Mission,speed=voyage.Speed,time=voyage.TimeOnRoute,cover=voyage.Transit,paused=voyage.Paused};
        bool wasGuest=Guest;
        if(Exchange(voyage.Ship,ref route) && Guest)voyage.Follow(route.time,route.speed,route.paused,route.cover);
        if(wasGuest && !Guest)voyage.Follow(route.time,route.speed,route.paused,0);
    }
    public bool Exchange(ShipSystems ship,ref Route route)
    {
        float now=Time.realtimeSinceStartup;
        bool updated=false;
        try
        {
            if(Status==Phase.Solo)return false;
            if(dial!=null)
            {
                if(now>=deadline){Close("HOST TIMED OUT");return false;}
                if(!dial.IsCompleted)return false;
                peer.EndConnect(dial);dial=null;
                Status=Phase.Waiting;
                Connected(now);
            }
            if(peer==null)
            {
                if(!server.Pending())return false;
                peer=server.AcceptTcpClient();
                if(!Local(((IPEndPoint)peer.Client.RemoteEndPoint).Address)){peer.Close();peer=null;return false;}
                Connected(now);
            }
            var socket=peer.Client;
            for(int k=0;k<8 && socket.Poll(0,SelectMode.SelectRead);k++)
            {
                int bytes=socket.Receive(incoming,read,Size-read,SocketFlags.None);
                if(bytes==0){Close("CREW DISCONNECTED");return false;}
                read+=bytes;
                if(read!=Size)break;
                read=0;
                if(!Receive(ship,ref route)){Close("LINK MISMATCH");return false;}
                deadline=now+7;
                updated=true;
            }
            if(now>=deadline){Close("LINK TIMED OUT");return false;}
            if(Status==Phase.Hosting)return false;
            if(written==Size && now>=next)
            {
                Encode(ship,route);written=0;next=now+(Paired?.05f:.35f);
            }
            if(written<Size && socket.Poll(0,SelectMode.SelectWrite))
                written+=socket.Send(outgoing,written,Size-written,SocketFlags.None);
        }
        catch(SocketException ex)
        {
            if(ex.SocketErrorCode!=SocketError.WouldBlock)Close("CHECK THE HOST");
        }
        catch(ObjectDisposedException){Close("LINK CLOSED");}
        return updated;
    }
    // Fixed little-endian packet. Integers are bounded before reaching the model.
    void Put(int offset,int value){outgoing[offset]=(byte)value;outgoing[offset+1]=(byte)(value>>8);}
    int Get(int offset)=>incoming[offset]+256*incoming[offset+1];
    void Encode(ShipSystems ship,Route route)
    {
        outgoing[0]=(byte)'S';outgoing[1]=(byte)'L';outgoing[2]=Version;
        outgoing[3]=!Paired?Hello:Guest?Settings:World;
        Put(4,number);
        if(!Paired)return;
        LocalPose.Write(outgoing,52);
        route.mission?.Write(outgoing,52+CrewPose.Bytes);
        int first=Guest?6:0;
        for(int i=first;i<12;i++)Put(6+2*i,Mathf.RoundToInt(ship.Setting(i)*10000));
        if(Guest)return;
        for(int i=0;i<12;i++)outgoing[30+i]=(byte)Mathf.RoundToInt(ship.Goal(i)*200);
        outgoing[42]=(byte)route.speed;outgoing[43]=(byte)(route.paused?1:0);
        Put(44,Mathf.RoundToInt(route.time*200));
        outgoing[46]=(byte)Mathf.RoundToInt(route.cover*250);
    }
    bool Receive(ShipSystems ship,ref Route route)
    {
        if(incoming[0]!='S'||incoming[1]!='L'||incoming[2]!=Version)return false;
        int type=incoming[3];
        if(Status==Phase.Hosting && type==Hello){number=Get(4);Status=Phase.Confirm;}
        if(Get(4)!=number || number<1000 || number>9999)return false;
        if(type==Hello)return !Guest;
        if(Status==Phase.Flight && type==Settings)
        {
            if(route.mission?.Read(incoming,52+CrewPose.Bytes,true,false)==false)return false;
            RemotePose.Read(incoming,52,6);
            for(int i=0;i<6;i++)ship.Set(CrewSeat.Systems,i,Get(18+i*2)/10000f);
            return true;
        }
        if(type!=World || (Status!=Phase.Waiting && !Guest) || incoming[42]>2 || Get(44)>Voyage.Period*200)return false;
        if(route.mission?.Read(incoming,52+CrewPose.Bytes,false,!Guest)==false)return false;
        // First frame adopts the host's complete state. Later frames never
        // overwrite a local Systems adjustment with a delayed echo.
        for(int i=0;i<(Guest?6:12);i++)ship.Set(i<6?CrewSeat.Flight:CrewSeat.Systems,i%6,Get(6+i*2)/10000f);
        for(int i=0;i<12;i++)ship.ReceiveGoal(i,incoming[30+i]/200f);
        route.speed=incoming[42];route.paused=incoming[43]!=0;
        route.time=Get(44)*.005f;route.cover=Mathf.Clamp01(incoming[46]*.004f);
        RemotePose.Read(incoming,52,0);
        Status=Phase.Systems;
        return true;
    }
}
