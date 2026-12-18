using UnityEngine;

// Event-driven local voice. Never queue obsolete instructions behind a new phase.
public sealed class CabinComputer
{
    readonly AudioSource speaker;
    string previous;
    bool paused,locked;
    int samples;
    public CabinComputer(GameObject root)
    {
        speaker=root.AddComponent<AudioSource>();
        speaker.playOnAwake=false;speaker.volume=.72f;speaker.priority=32;
    }
    public void Say(string name,bool muted)
    {
        if(muted || name==null)return;
        speaker.clip=Voyage.Read<AudioClip>("Computer/"+name);
        speaker.Play();
    }
    public static string Cue(Expedition m)
    {
        if(!m.Active || m.Returning)return null;
        if(m.Docked)return "pad";
        if(m.Manoeuvre)return m.Insertion?"insert":"inject";
        if(m.Launching)return m.Countdown>0?"count":m.Altitude<100000?"lift":"space";
        if(m.Outbound)return m.Elapsed<5?"park":m.Elapsed<31?"depart":m.Elapsed<47?"moon":"transfer";
        if(m.ShieldPrompt)return "field";
        if(m.Alarm)return m.BusFault?"bus":"pump";
        if(m.Passage && m.Restored)return "restored";
        if(m.Passage && m.Protected)return "cross";
        if(m.Surface)return m.Complete?"done":m.Drill>0?"drill":m.Count>0?"core":"surface";
        if(m.Gate==2)return "land";
        if(m.Guiding)return m.Waiting?(m.Gear>=1?"gear":"hover"):m.RidgeHold?"ridge":m.Clock<=Expedition.Ridge?"descent":"final";
        return m.Waiting?"survey":m.Clock<30?"saturn":"ice";
    }
    public void Update(Expedition m,bool mute,bool hold)
    {
        string cue=Cue(m);
        if(mute || !m.Active || m.Returning)speaker.Stop();
        bool ready=m.Ready && !m.Surface;
        if(cue!=previous || samples!=m.Count)Say(cue,mute);
        else if(hold!=paused && m.Active)Say(hold?"hold":"resume",mute);
        else if(ready && !locked && !hold)Say("ready",mute);
        paused=hold;previous=cue;locked=ready;samples=m.Count;
    }
}
