using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEditor;

public static partial class CabinReview
{
    // A compressed playthrough. Travel is time-lapsed, with no cuts in scale.
    // Drive the panel through its regular hand input and wait for each gate.
    static IEnumerator MissionFilm(GlassReach.Trial trial)
    {
        var cam=pilot.Eyes;
        var h=pilot.Panel;var v=pilot.Trip;var m=v.Mission;
        var dir="Temp/Mission";
        Directory.CreateDirectory(dir);Directory.CreateDirectory("Builds/Preview");
        const int width=1440,height=810;
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        var output=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        try
        {
            pilot.TakeSeat(CrewSeat.Flight);
            foreach(var hnd in pilot.HandsRig)
                foreach(var skin in hnd.GetComponentsInChildren<SkinnedMeshRenderer>(true))skin.forceRenderingOff=false;
            pilot.enabled=false;
            Time.captureFramerate=24;
            cam.aspect=16f/9;cam.targetTexture=output;
            v.BeginMission();v.Paused=false;v.Dim=false;
            h.Paint();
            var restL=new Vector3(-.2f,-.24f,-.11f);var restR=new Vector3(.21f,-.25f,-.12f);
            var reach=restL;var other=restR;
            var log=new System.Text.StringBuilder();
            for(int frame=-48*24;frame<1920;frame++)
            {
                float seconds=frame/24f;
                bool rings=seconds>=0 && seconds<39;
                int i=frame<0?frame:rings?0:frame-576;
                float t=i/24f;
                float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
                float Focus(float a)=>Ease(a-.82f,a+.12f)-Ease(a+3.13f,a+4);
                float desk=Focus(-45)+Focus(-24)+Focus(-19)+Focus(15)+Focus(29)+Focus(40)+Ease(52,53);
                if(rings){
                    float Blend(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,seconds));
                    desk=Blend(3,4)-Blend(8,9)+Blend(21,22)-Blend(26,27)+Blend(38,39);
                    if(seconds<4)m.Clock=seconds*2;
                    else if(seconds<9)m.Clock=8;
                    else if(seconds<22){
                        if(!m.Protected){error="Recorded lever missed";break;}
                        m.Clock=seconds<13?8+(seconds-9)*1.6f:seconds<19?14.4f+(seconds-13)*.6f:18+(seconds-19)*.66f;
                        m.Advance(1/24f,1,v.Ship);
                    }
                    else if(seconds<27){if(!m.Restored){m.Clock=20;m.Advance(.1f,1,v.Ship);}}
                    else{
                        if(!m.Restored){error="Recorded breaker missed";break;}
                        m.Clock=seconds<32?20+(seconds-27)*2.4f:32+(seconds-32)*40/7;
                        if(m.Passage)m.Advance(1/24f,1,v.Ship);
                    }
                }
                else if(t<-41){if(!m.Docked)m.Clock=Expedition.Ignition;}
                else if(t<-36)m.Clock=Expedition.Ignition+t+41;
                else if(t<-24)m.Clock=Expedition.Lift+(t+36)*50/12;
                else if(t<-20)m.Clock=Expedition.Burn;
                else if(t<-19)m.Clock=Expedition.Burn+(t+20)*5;
                else if(t<-15)m.Clock=Expedition.Inject;
                else if(t<0)m.Clock=t*49/15;
                else if(t>=0 && t<15)m.Clock=t*72/15;
                else if(t<19 && m.Gate==0)m.Clock=72;
                else if(t>=19 && t<29 && m.Gate==1)m.Clock=72+(t-19)*4;
                else if(t>=29 && t<33 && m.Gate==1)m.Clock=112;
                else if(t>=33 && t<39 && m.Gate==2)m.Clock=112+(t-33)*20/6;
                else if(t>=39 && m.Gate==2)m.Clock=132;
                if(m.Surface)m.Advance(t>=44?1/12f:1/24f,1);
                if((i==-20*24 && m.Burns!=1) || (i==-15*24 && m.Burns!=2)){error="Recorded burn missed "+i;break;}
                float start=t<-25?-45:t<-20?-24:t<-10?-19:t<26?15:t<37?29:40;
                float reach1=Ease(start-.1f,start+.57f)-Ease(start+.83f,start+1.19f);
                float reach2=Ease(start+.85f,start+1.4f)-Ease(start+1.68f,start+2.02f);
                float press=Ease(start+2.03f,start+2.57f)-Ease(start+2.91f,start+3.32f);
                var axis=Helm.Local(new Vector2(358+m.Aim*244,91),-.005f);
                var power=Helm.Local(new Vector2(358+m.Demand*244,156),-.005f);
                reach=Vector3.Lerp(restL,axis,reach1);
                other=Vector3.Lerp(Vector3.Lerp(restR,power,reach2),Helm.Local(new Vector2(480,285),-.005f),press);
                // Lift straight off the glass before moving laterally.
                reach.z=Mathf.Lerp(-.11f,-.005f,Mathf.Pow(reach1,4));
                other.z=Mathf.Lerp(-.12f,-.005f,Mathf.Pow(Mathf.Max(press,reach2),4));
                if(rings){
                    float Blend(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,seconds));
                    float move=Blend(5,5.8f)-Blend(7.6f,8.3f)+Blend(24,24.9f)-Blend(25.4f,26);
                    float x=seconds<10?382+196*Blend(6,7.5f):480;
                    var tip=Helm.Local(new Vector2(x,114),-.034f);
                    other=Vector3.Lerp(restR,tip,move);
                    other.z=Mathf.Lerp(-.12f,-.034f,Mathf.Pow(move,4));
                }
                trial.Step(reach,other);
                if(i==20*24 || i==25*24){h.Touch(0,new Vector2(358+244*m.Aim,91));h.Release(0);}
                if(i==21*24 || i==26*24){h.Touch(0,new Vector2(358+244*m.Demand,156));h.Release(0);}
                if(m.Guiding && m.Gear>0)m.Advance(.125f,1);
                if(i==32*24+22){h.Touch(0,new Vector2(480,285));h.Release(0);}
                if(i==46*24 || i==49*24)
                {
                    int j=i==46*24?1:2;
                    h.Touch(0,new Vector2(358+244*Expedition.Veins[j],91));h.Release(0);
                    h.Touch(0,new Vector2(358+244*Expedition.Watts[j],156));h.Release(0);
                    h.Touch(0,new Vector2(480,285));h.Release(0);
                }
                if(i==-41*24-1 && (m.Docked || !m.Outbound)){error="Departure hand release failed";break;}
                if(i==19*24 || i==33*24 || i==44*24)
                {
                    if((i==456 && m.Gate!=1)||(i==792 && m.Gate!=2)||(i==1056 && m.Drill<=0))
                    {error="Mission hand trigger failed at "+i+" "+m.Gate+" "+m.Axis+" "+m.Power;break;}
                }
                v.Seek(102);h.Paint();
                log.AppendLine(FormattableString.Invariant($"{m.Clock:F2} {m.Drill:F2} {m.Count}"));
                float pitch=Mathf.Lerp(1+4*Ease(10,15)-3*Ease(25,29),30,desk);
                float yaw=(-3-5*Ease(0,3)+16*Ease(3,6)-8*Ease(6,10))*(1-desk);
                if(t<0)
                {
                    yaw=30*(Ease(-48,-47)-Ease(-46.4f,-45.2f))+(Ease(-5.2f,-3.2f)-Ease(-3.2f,-1.1f))*20;
                    pitch=Mathf.Lerp(5,30,desk);
                }
                if(rings){yaw=0;pitch=Mathf.Lerp(3,30,desk);}
                cam.fieldOfView=Mathf.Lerp(t<0?58:50+8*Ease(28,36),59,desk);
                cam.transform.localRotation=Quaternion.Euler(pitch,yaw,0);
                yield return null;
                if(i==24*15+14 || i==24*40+34)Snapshot(i<500?"scan-touch":"drill-touch",102,0,31,58);
                cam.targetTexture=output;
                cam.Render();RenderTexture.active=output;
                image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                File.WriteAllBytes($"{dir}/{frame+1152:D4}.jpg",image.EncodeToJPG(92));RenderTexture.active=prev;
            }
            if(error==null && !m.Complete)error="Film did not finish inventory "+m.Cargo;
            if(error==null)
            {
                File.WriteAllText(dir+"/fault.txt",m.BusFault?"bus":"pump");
                File.WriteAllText(dir+"/mission.txt",log.ToString());
                FileUtil.MoveFileOrDirectory(dir,"Builds/Preview/Ice-"+DateTime.UtcNow.Ticks);
                Debug.Log("PASS | Touch survey, braking, coring and completed 128 second mission preview");
            }
        }
        finally
        {
            pilot.enabled=true;cam.targetTexture=null;Time.captureFramerate=0;RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(output);UnityEngine.Object.Destroy(image);
        }
    }
}
