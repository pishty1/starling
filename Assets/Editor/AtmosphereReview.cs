using System.Collections;
using System.IO;
using UnityEngine;

public static partial class CabinReview
{
    // An actual round trip using the fastest lapse setting and the same
    // flight director, atmosphere and site loading as the headset.
    static IEnumerator AtmosphereFilm()
    {
        var cam=pilot.Eyes;
        var v=pilot.Trip;var m=v.Mission;var panel=pilot.Panel;
        const int width=1440,height=810;
        const string dir="Temp/Atmosphere";
        Directory.CreateDirectory(dir);
        Directory.CreateDirectory("Builds/Preview");
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var prev=RenderTexture.active;
        try{
            pilot.enabled=false;pilot.TakeSeat(CrewSeat.Flight);
            foreach(var rig in pilot.HandsRig)
                foreach(var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>(true))skin.forceRenderingOff=true;
            v.BeginMission();v.Speed=2;v.Dim=false;
            panel.Cabin.Visor=panel.Cabin.Heater=false;panel.MoveCabin(8);
            if(panel.Map.Visible)panel.Map.Toggle();
            m.Axis=m.Aim;m.Power=m.Demand;m.Commit();
            Time.captureFramerate=24;cam.aspect=16f/9;cam.targetTexture=rt;
            for(int i=0;i<1008;i++){
                float t=i/24f;
                if(i==564 && !m.ReturnToPad()){error="Missing return window";yield break;}
                v.Advance(1/24f);panel.MoveCabin(1/24f);panel.Paint();
                float orbit=Mathf.SmoothStep(0,1,Mathf.InverseLerp(10,20,t))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(36,26,t));
                cam.transform.localRotation=Quaternion.Euler(5+4*orbit,6*orbit,0);
                cam.fieldOfView=64-5*orbit;
                yield return null;
                cam.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                File.WriteAllBytes($"{dir}/{i:D4}.jpg",image.EncodeToJPG(92));RenderTexture.active=prev;
            }
            if(!m.Docked){error="Return missed Pad 07";yield break;}
            UnityEditor.FileUtil.MoveFileOrDirectory(dir,"Builds/Preview/Atmosphere-"+System.DateTime.UtcNow.Ticks);
            Debug.Log("PASS | Rendered Pad 07 ascent and return without teleporting");
        }finally{
            cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);
            Object.Destroy(image);Time.captureFramerate=0;
        }
    }
}
