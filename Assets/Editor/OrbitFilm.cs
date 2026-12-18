using UnityEngine;
using UnityEditor;
using System;
using System.IO;
using System.Collections;

public static partial class CabinReview
{
    static IEnumerator OrbitFilm(bool solar=false,bool hologram=false)
    {
        const int width=1440,height=810,frames=600;
        var cam=pilot.Eyes;
        var v=pilot.Trip;
        var m=v.Mission;
        var rt=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        var image=new Texture2D(width,height,TextureFormat.RGB24,false);
        var old=RenderTexture.active;
        string title=hologram?"Hologram":solar?"Solar":"Orbit";
        string path="Temp/"+title;
        var previous=cam.transform.localPosition;
        var rotation=cam.transform.localRotation;
        Directory.CreateDirectory(path);Directory.CreateDirectory("Builds/Preview");
        try
        {
            pilot.enabled=false;Time.captureFramerate=24;
            pilot.TakeSeat(CrewSeat.Flight);v.BeginMission(false);m.Gate=2;m.Clock=132;
            cam.targetTexture=rt;cam.aspect=16f/9;cam.fieldOfView=62;
            cam.transform.localRotation=Quaternion.Euler(8,-16,0);
            if(hologram){
                v.BeginMission();m.Clock=-7;
                v.Seek(102);pilot.Panel.Paint();
                pilot.Panel.Touch(0,new Vector2(155,242));pilot.Panel.Release(0);
                cam.transform.localRotation=Quaternion.Euler(-6,31,0);cam.fieldOfView=36;
            }
            if(solar)
            {
                v.Seek(102);pilot.Panel.Paint();
                pilot.Panel.Touch(0,new Vector2(155,242));pilot.Panel.Release(0);
                cam.transform.position=pilot.Panel.Surface.TransformPoint(Helm.Local(new Vector2(320,167),-.55f));
                cam.transform.rotation=pilot.Panel.Surface.rotation;
                cam.fieldOfView=33;
            }
            for(int i=0;i<frames;i++)
            {
                if(hologram){
                    m.Clock=-7f+7f*i/(frames-1);
                    if(i==80 || i==185 || i==245){
                        pilot.Panel.Touch(0,new Vector2(235,150));pilot.Panel.Release(0);
                    }
                }
                else m.StationSeconds=(solar?SolarSystem.End:SaturnOrbit.Period)*i/(frames-1);
                v.Seek(102);pilot.Panel.Paint();
                yield return null;
                cam.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
                File.WriteAllBytes($"{path}/{i:D4}.jpg",image.EncodeToJPG(93));RenderTexture.active=old;
            }
            if(hologram || solar){pilot.Panel.Touch(0,new Vector2(479,287));pilot.Panel.Release(0);}
            FileUtil.MoveFileOrDirectory(path,"Builds/Preview/"+title+"-"+DateTime.UtcNow.Ticks);
            Debug.Log("PASS | "+title+" time lapse, 600 frames");
        }
        finally
        {
            cam.transform.SetLocalPositionAndRotation(previous,rotation);
            pilot.enabled=true;cam.targetTexture=null;Time.captureFramerate=0;RenderTexture.active=old;
            RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.Destroy(image);
        }
    }
}
