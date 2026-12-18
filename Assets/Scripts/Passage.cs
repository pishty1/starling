using UnityEngine;

// The host owns heat, exposure and protection. Either seat can operate
// the one exposed control. Requests are idempotent across network frames.
public sealed partial class Expedition
{
    public bool Passage=>Active && Clock>=0 && Clock<RingPass.End;
    public bool ShieldPrompt=>Passage && Clock==8 && !Protected;
    public bool Protected {get;private set;}
    public bool Restored {get;private set;}
    public bool BusFault {get;private set;}
    public bool Alarm=>Passage && Protected && !Restored && Stress>=1;
    public float Stress {get;private set;}
    public float Temperature {get;private set;}
    public float Load {get;private set;}
    public float Reserve {get;private set;}
    public float Cooling {get;private set;}
    public float IceDensity=>Mathf.SmoothStep(0,1,Mathf.Clamp01((6-Mathf.Abs(Clock-16))/4));
    public bool ControlNeeded=>ShieldPrompt || Alarm;
    public float Output=>Alarm?.32f:Mathf.Lerp(.65f,1,Mathf.Clamp01(Reserve*6));
    public string Warning=>BusFault?"BUS OVERLOAD":"PUMP STALL";
    public string Prompt=>BusFault?"ISOLATE BUS":"START SPARE";
    int request;
    void ResetPassage()
    {
        request=0;Protected=Restored=false;Stress=0;Temperature=42;Load=.36f;Reserve=.5f;Cooling=.6f;
        BusFault=Random.value<.5f;
    }
    public bool Operate(bool remote)
    {
        if(!ControlNeeded)return false;
        if(remote){request=ShieldPrompt?1:2;return true;}
        if(ShieldPrompt)Protected=true;
        else Restored=true;
        return true;
    }
    void Cross(float dt,float rate,ShipSystems ship,float? realStep=null)
    {
        if(ShieldPrompt)return;
        float reactor=ship?.Quality(6)??.8f, field=ship?.Quality(8)??.7f;
        float pump=ship?.Quality(11)??.8f,drive=ship?.Quality(4)??.8f;
        float supply=.84f+.16f*reactor;
        float drain=Protected && Clock<25?.12f+IceDensity*(.37f-.12f*field):0;
        float thrust=.14f*(1.45f-drive*.45f)*Mathf.Clamp(rate,.6f,1.5f);
        Cooling=(.45f+.46f*pump)*(Alarm&&!BusFault?.15f:Restored&&!BusFault?1.18f:1);
        Load=.22f+thrust+drain+.1f*Cooling+(Alarm&&BusFault?.25f:Restored&&BusFault?-.13f:0);
        Reserve=Mathf.Max(0,supply-Load);
        float target=42+51*drain+20*thrust+26*(1-Cooling)+Mathf.Max(0,Load-supply)*80;
        Temperature=Mathf.Lerp(Temperature,Mathf.Min(99,target),1-Mathf.Exp(-dt*.43f));
        // High field draw taxes the bus. A hot loop wears the pump faster.
        // Model accumulated exposure per length of passage, independent of FPS.
        float step=dt*Mathf.Min(rate,1.15f)*Output;
        if(Clock>=10 && Clock<22)step*=.29f;
        if(realStep.HasValue)step=realStep.Value;
        if(Alarm)step=Mathf.Min(step,Mathf.Max(0,21-Clock));
        float stop=Clock<8 && !Protected?8:Alarm?21:!Restored && Clock<=20?20:32;
        float next=Mathf.Min(stop,Clock+step);
        if(Protected && !Restored){
            float exposure=Mathf.Max(0,Mathf.Min(next,20)-Mathf.Max(Clock,13));
            Stress=Mathf.Clamp01(Stress+exposure*(BusFault?(.12f+.09f*Load):(.1f+.00135f*Temperature)));
            if(next>=20)Stress=1;
        }
        if(Restored)Stress=Mathf.Max(0,Stress-dt*.35f);
        Clock=next;
    }
    void SendPassage(byte[] b,int i)
    {
        b[i]=(byte)((Protected?1:0)|(Restored?2:0)|(BusFault?4:0));
        b[i+1]=(byte)request;
        byte Q(float x)=>(byte)Mathf.Clamp(Mathf.RoundToInt(x*100),0,255);
        b[i+2]=Q(Load);b[i+3]=Q(Cooling);b[i+4]=Q(Reserve);
        b[i+5]=(byte)Mathf.RoundToInt(Temperature);b[i+6]=Stress>=1?(byte)100:(byte)Mathf.Min(99,Q(Stress));
    }
    void ReceivePassage(byte[] b,int i)
    {
        Protected=(b[i]&1)!=0;Restored=(b[i]&2)!=0;BusFault=(b[i]&4)!=0;
        Load=b[i+2]*.01f;Cooling=b[i+3]*.01f;Reserve=b[i+4]*.01f;
        Temperature=b[i+5];Stress=b[i+6]*.01f;
        if(!ControlNeeded || (request==1 && Protected))request=0;
    }
}
