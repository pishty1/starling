using UnityEngine;

// Mechanical vibration reaches the pilots through the frame of the shuttle.
public sealed class LanderSound
{
    readonly AudioSource thrusters,cutter,feet;
    bool down,extended;
    readonly AudioSource motor,signal;
    int lastCount;
    public LanderSound(GameObject hull)
    {
        AudioSource Voice(string name,int type)
        {
            const int rate=24000;
            var samples=new float[2*rate];float noise=0;
            var rng=new System.Random(type);
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                noise=.91f*noise+.09f*((float)rng.NextDouble()*2-1);
                float Wave(float hz)=>Mathf.Sin(Mathf.PI*2*t*hz);
                float w=type==0?.21f*Wave(58)+.08f*Wave(87)+noise:
                    type==1?(.22f*Wave(137)+.1f*Wave(281)+noise)*(.72f+.28f*Wave(12)):
                    type==4?.4f*Wave(740)*Mathf.Exp(-t*16):
                    type==3?(.13f*Wave(223)+.16f*Wave(117)+noise)*(.71f+.27f*Wave(8)):
                    (.55f*Wave(72)+1.6f*noise)*Mathf.Exp(-t*7);
                samples[i]=w;
            }
            var a=hull.AddComponent<AudioSource>();
            a.clip=AudioClip.Create(name,samples.Length,1,rate,false);
            a.clip.SetData(samples,0);a.volume=0;a.loop=type!=2 && type!=4;
            if(a.loop)a.Play();return a;
        }
        signal=Voice("Countdown",4);motor=Voice("Gear drive",3);thrusters=Voice("Retro thrust",0);cutter=Voice("Core sampler",1);feet=Voice("Strut contact",2);
    }
    public void Mix(Expedition m,float dt,bool quiet)
    {
        if(!quiet && lastCount!=m.Countdown && m.Launching && !m.Docked)
        {
            signal.pitch=m.Countdown==0?1.5f:1;signal.volume=.26f;signal.Play();
        }
        lastCount=m.Countdown;
        if(m.Launching && quiet)signal.Stop();
        bool landed=m.Active && m.Surface;
        if(landed && !down && !quiet){feet.volume=.34f;feet.Play();}
        down=landed;
        if(m.Active && m.Gear>=1 && !extended && !quiet && !landed){feet.volume=.19f;feet.Play();}
        extended=m.Active && m.Gear>=1;
        motor.volume=Mathf.MoveTowards(motor.volume,!quiet && m.Guiding && m.Gear>0 && !extended?.14f:0,dt);
        thrusters.pitch=m.Launching?.66f+.5f*m.Climb:.85f+.26f*m.Thrust;
        float level=m.Active && !quiet && !landed?(.034f+(m.Launching?.36f:.14f)*m.Thrust):0;
        thrusters.volume=Mathf.MoveTowards(thrusters.volume,level,dt*.32f);
        cutter.volume=Mathf.MoveTowards(cutter.volume,landed && m.Drill>0 && !quiet?.15f:0,dt*.56f);
        cutter.pitch=Mathf.Lerp(.68f,1.3f,Mathf.Clamp01(m.Drill)*Mathf.Clamp01(4-m.Drill));
    }
}
