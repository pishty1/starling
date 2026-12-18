using UnityEngine;
using static UnityEngine.Mathf;

// All positions are in cabin metres. Sound sources and glazing stay fixed
// to the hull, never to the user's eyes or the tracked hand rig.
public sealed class CabinAtmosphere
{
    readonly Material glass;
    readonly AudioSource[] shell=new AudioSource[4];
    readonly AudioSource fan,servo;
    readonly AudioClip[] strikes=new AudioClip[3];
    readonly System.Random random=new(91);
    public bool Visor,Heater;
    public float Shade {get;private set;}
    public float Heat {get;private set;}
    public float Frost {get;private set;}
    float next=1.2f;
    int side;
    public CabinAtmosphere(Transform parent)
    {
        glass=Voyage.Finish("Canopy");
        // R8 is sampled on both Android and desktop.
        var tex=new Texture2D(2048,512,TextureFormat.R8,true,true){wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
        tex.SetPixelData(Voyage.Read<TextAsset>("Rime").bytes,0);
        tex.Apply(true,true);glass.mainTexture=tex;
        const int count=96;
        var verts=new Vector3[2*(count+1)];var uv=new Vector2[verts.Length];var ix=new int[6*count];
        for(int j=0;j<=count;j++){
            float a=Lerp(-2.72f,2.72f,j/(float)count);
            float b=Clamp(a,-PI/2,PI/2),s=Sin(b);
            float z=.45f+.722f*Cos(b)-Max(0,Abs(a)-PI/2);
            float y=-.24f-.18f*SmoothStep(0,1,InverseLerp(1.11f,1.69f,Abs(a)));
            int k=j*2;
            verts[k]=new Vector3(1.308f*s,y,z);
            verts[k+1]=new Vector3(1.308f*s,.57f-.164f*s*s,z);
            uv[k]=new Vector2(a,0);uv[k+1]=new Vector2(a,1);
            if(j<count){
                int i=6*j;
                ix[i]=k;ix[i+1]=k+1;ix[i+2]=k+2;
                ix[i+3]=k+2;ix[i+4]=k+1;ix[i+5]=k+3;
            }
        }
        Voyage.Draw("Heated panoramic glass",new Mesh{vertices=verts,uv=uv,triangles=ix},glass,parent);
        AudioSource Source(string name,Vector3 p){
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);t.localPosition=p;
            var src=t.gameObject.AddComponent<AudioSource>();
            src.playOnAwake=false;src.spatialBlend=1;src.dopplerLevel=0;src.minDistance=.78f;
            return src;
        }
        for(int i=0;i<4;i++)shell[i]=Source("Hull resonance",new Vector3(i%2==0?-1.14f:1.14f,.21f,i<2?.68f:-.54f));
        for(int i=0;i<3;i++)strikes[i]=Tone(i);
        fan=Source("Demister",new Vector3(0,-.19f,.95f));fan.clip=Tone(4);fan.loop=true;fan.volume=0;fan.Play();
        servo=Source("Visor drive",new Vector3(0,.48f,.92f));servo.clip=Tone(5);servo.volume=.124f;
    }
    AudioClip Tone(int id)
    {
        const int rate=24000;
        var buffer=new float[id==4?rate*2:id==5?21600:15600];
        float low=0,mid=0;
        for(int i=0;i<buffer.Length;i++){
            float t=i/(float)rate;
            float n=(float)random.NextDouble()*2-1;
            low+=.085f*(n-low);mid+=.38f*(n-mid);
            float S(float f)=>Sin(2*PI*f*t);
            float Knock(float u)=>u<0?0:Exp(-u*115)*(mid+.34f*S(806)+.29f*S(259));
            float x=id==4?low+.19f*(mid-low)+.037f*S(135):
                id==5?(.24f*S(178)+.08f*S(356)+low)*SmoothStep(0,1,Clamp01(t*9))*Clamp01((.86f-t)*9)+.62f*Knock(t-.83f):
                .68f*mid*Exp(-t*75)+(.27f*S(230+id*70)+.17f*S(413+id*94))*Exp(-t*14)+.18f*S(86+id*13)*Exp(-t*8);
            buffer[i]=Clamp(x,-1,1);
        }
        var clip=AudioClip.Create("Cabin mechanics "+id,buffer.Length,1,rate,false);
        clip.SetData(buffer,0);return clip;
    }
#if UNITY_EDITOR
    public void ExportSounds(string dir)
    {
        var clips=new[]{Voyage.Read<AudioClip>("Touch"),servo.clip,fan.clip,strikes[0],strikes[1],strikes[2]};
        for(int i=0;i<clips.Length;i++){
            var data=new float[clips[i].samples];clips[i].GetData(data,0);
            using var writer=new System.IO.BinaryWriter(System.IO.File.Create($"{dir}/{i}.pcm"));
            foreach(float sample in data)writer.Write(sample);
        }
    }
#endif
    public void ToggleVisor(bool muted)
    {
        Visor=!Visor;
        if(muted)return;
        servo.pitch=Visor?.96f:1.04f;
        servo.Play();
    }
    public void Update(Voyage trip,float dt,bool muted)
    {
        Shade=MoveTowards(Shade,Visor?1:0,dt/.88f);
        Heat=MoveTowards(Heat,Heater?1:0,dt*(Heater?.59f:.22f));
        var m=trip.Mission;
        float ice=!m.Active||m.Outbound?0:m.Passage?.78f*m.IceDensity:SmoothStep(0,1,InverseLerp(32,85,m.Clock));
        Frost=ice*(1-Heat);
        glass.SetFloat("_Frost",Frost);
        glass.SetFloat("_Shade",SmoothStep(0,1,Shade));
        glass.SetFloat("_CabinLamp",trip.Interior.GetFloat("_Lamp"));
        glass.SetFloat("_Mist",m.Launching?(1-Heat)*(1-SmoothStep(0,1,m.Climb)):0);
        fan.volume=.085f*Heat;fan.mute=servo.mute=muted;
        foreach(var s in shell)s.mute=muted||trip.Paused;
        if(muted||trip.Paused||!m.Active)return;
        float flux=m.Passage?m.IceDensity:m.Surface?.11f*m.Flow:m.Dust*.5f;
        next-=dt*flux;
        if(next<=0){
            next=.62f+1.85f*(float)random.NextDouble();
            var src=shell[(side++ + 2*random.Next(2))%4];
            src.clip=strikes[random.Next(3)];src.pitch=.82f+(float)random.NextDouble()*.43f;
            src.volume=m.Passage?.22f:.10f;src.Play();
        }
    }
}
