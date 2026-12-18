using UnityEngine;
using Object=UnityEngine.Object;

public static partial class CabinReview
{
    // Compare the opaque moon alone against the same pixels with Saturn
    // and the transparent rings enabled, excluding cabin and animated spray.
    static void CheckLimb()
    {
        var ice=GameObject.Find("Cassini ice shelf");
        var planet=GameObject.Find("SATURN");
        var rings=planet.transform.Find("Ice rings").gameObject;
        int a=ice.layer,b=planet.layer,c=rings.layer;
        var cam=new GameObject("Horizon check").AddComponent<Camera>();
        var prev=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(480,270,24);
        var image=new Texture2D(480,270,TextureFormat.RGB24,false);
        try
        {
            ice.layer=30;planet.layer=rings.layer=29;
            cam.CopyFrom(pilot.Eyes);cam.enabled=false;
            // A partially covered MSAA edge intentionally mixes in the sky.
            cam.allowMSAA=false;
            cam.targetTexture=rt;cam.aspect=16f/9;cam.fieldOfView=62;
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            cam.transform.rotation=Quaternion.Euler(-4,-18,0);
            Color32[] Read(int mask)
            {
                cam.cullingMask=mask;cam.Render();RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,480,270),0,0,false);
                return image.GetPixels32();
            }
            int covered=0,totalLeaks=0;
            foreach(float x in new[]{-.534f,-.466f,.466f,.534f})
            foreach(int t in new[]{40,44,49,53,57,62,68,72,78,84,92,100,110,120,132})
            {
                cam.transform.position=Vector3.right*x;
                pilot.Trip.Mission.Clock=t;pilot.Trip.Seek(102);
                var moon=Read(1<<30);
                var saturn=Read(1<<29);
                var both=Read((1<<30)|(1<<29));
                int leaks=0;
                for(int i=0;i<moon.Length;i++)
                {
                    if(moon[i].b<8 || saturn[i].r<8)continue;
                    covered++;
                    // Compare ice's blue/red contrast against warm Saturn.
                    // Fine surface shading can change brightness between draws.
                    int shift=(both[i].r-both[i].b)-(moon[i].r-moon[i].b);
                    if(Mathf.Abs(shift)>10 || Mathf.Abs(moon[i].b-both[i].b)>24)leaks++;
                }
                totalLeaks+=leaks;
                if(leaks>0)Debug.Log("Horizon mismatch "+leaks+" at "+t+"s, eye "+x);
            }
            Expect(totalLeaks==0,"Saturn obscured "+totalLeaks+" moon pixels");
            Expect(covered>1000,"Horizon check did not cover an overlap");
            Debug.Log("PASS | Saturn and rings behind "+covered+" overlapping ice pixels across four eye positions");
        }
        finally
        {
            ice.layer=a;planet.layer=b;rings.layer=c;
            cam.targetTexture=null;RenderTexture.active=prev;
            RenderTexture.ReleaseTemporary(rt);Object.Destroy(image);Object.Destroy(cam.gameObject);
        }
    }
}
