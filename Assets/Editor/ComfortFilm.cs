using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEditor;

public static partial class CabinReview
{
    // The same two joint chains used by the regular touch regression drive
    // all three controls. Only the head motion and time cuts are scripted.
    static IEnumerator ComfortFilm(GlassReach.Trial trial)
    {
        var cam=pilot.Eyes;
        var v=pilot.Trip;var m=v.Mission;var h=pilot.Panel;
        const int width=1440,height=810;
        const string dir="Temp/Comfort";
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory("Builds/Preview");
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        try{
            pilot.enabled=false;pilot.TakeSeat(CrewSeat.Flight);
            foreach(var rig in pilot.HandsRig)
                foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))skin.forceRenderingOff=false;
            v.BeginMission();v.Dim=false;
            h.Cabin.Visor=h.Cabin.Heater=false;
            h.MoveCabin(8);
            Time.captureFramerate=24;cam.aspect=16f/9;cam.targetTexture=rt;
            var a=new Vector3(-.22f,-.28f,-.17f);var b=new Vector3(.23f,-.28f,-.17f);
            for(int i=0;i<720;i++){
                float t=i/24f;
                float Ease(float x,float y)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(x,y,t));
                float Desk(float x)=>Ease(x-1.9f,x-.62f)-Ease(x+.3f,x+1.4f);
                if(i==168){h.Cabin.Visor=false;h.MoveCabin(1);v.BeginMission(false);m.Clock=8;m.Operate(false);}
                if(i==336){m.Clock=132;m.Gate=2;}
                if(t>=7 && t<14){m.Clock=14.5f+(t-7)*.44f;m.Advance(1/24f,1,v.Ship);}
                if(t>=14)m.Advance(1/24f,1,v.Ship);
                float at=t<7?3:t<22?18:24;
                int button=t<7?0:t<22?1:2;
                float reach=Ease(at-.7f,at)-Ease(at+.15f,at+.76f);
                var target=Helm.Center(button==0?Helm.Key.Visor:button==1?Helm.Key.Defrost:Helm.Key.Light,-.004f);
                var tip=Vector3.Lerp(b,target,reach);
                tip.z=Mathf.Lerp(-.17f,target.z,Mathf.Pow(reach,4));
                trial.Step(a,tip);
                if((i==80 && !h.Cabin.Visor)||(i==444 && !h.Cabin.Heater)||(i==588 && !v.Dim)){
                    error="Tracked command missed "+button;break;
                }
                v.Advance(0);h.MoveCabin(1/24f);h.Paint();
                float desk=Desk(3)+Desk(18)+Desk(24);
                float yaw=t<7?0:t<14?Mathf.Lerp(-12,16,Ease(7,14)):t<22?-39*(1-Ease(14,17)):Mathf.Lerp(0,142,Ease(25,29.8f));
                float pitch=Mathf.Lerp(t>=7 && t<14?3:-4,35,desk);
                cam.transform.localRotation=Quaternion.Euler(pitch,Mathf.Lerp(yaw,20,desk),0);
                cam.fieldOfView=Mathf.Lerp(69,48,desk);
                yield return null;
                cam.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                File.WriteAllBytes($"{dir}/{i:D4}.jpg",image.EncodeToJPG(92));RenderTexture.active=prev;
            }
            if(error==null){
                h.Cabin.ExportSounds(dir);
                FileUtil.MoveFileOrDirectory(dir,"Builds/Preview/Comfort-"+DateTime.UtcNow.Ticks);
                Debug.Log("PASS | Three glass contacts, visor, demister and dimming film");
            }
        }finally{
            cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(image);pilot.enabled=true;
        }
    }
}
