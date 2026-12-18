using System.IO;
using System.Xml.Linq;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class StarlingBuild
{
    [MenuItem("Starling/Build Quest test APK")]
    public static void Quest()=>Build(false);
    public static void SiteTrial()=>Build(true);
    static void Build(bool trial)
    {
        PilotSetup.Features();
        AvatarSetup.Prepare();
        Directory.CreateDirectory("Builds");
        PlayerSettings.Android.useCustomKeystore=false;
        EditorUserBuildSettings.buildAppBundle=false;
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            target=BuildTarget.Android,scenes=new[]{"Assets/Scenes/Starling.unity"},
            extraScriptingDefines=trial?new[]{"STARLING_SURFACE_TRIAL"}:System.Array.Empty<string>(),
            locationPathName=trial?"Builds/SurfaceTrial.apk":"Builds/Starling.apk"
        });
        if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Starling Android build failed");
        Debug.Log("Starling Quest test player built");
    }
}

#if UNITY_ANDROID
public sealed class HandsOnlyManifest : UnityEditor.Android.IPostGenerateGradleAndroidProject
{
    public int callbackOrder=>int.MaxValue;
    public void OnPostGenerateGradleAndroidProject(string library)
    {
        XNamespace a="http://schemas.android.com/apk/res/android";
        var file=Path.Combine(library,"src/main/AndroidManifest.xml");
        var doc=XDocument.Load(file);
        // Meta Core 69 rewrites the launcher to GameActivity on Unity 6,
        // even when the generated player uses the Activity entry point.
        if(File.Exists(Path.Combine(library,"src/main/java/com/unity3d/player/UnityPlayerActivity.java")) &&
           !File.Exists(Path.Combine(library,"src/main/java/com/unity3d/player/UnityPlayerGameActivity.java")))
        {
            var activity=doc.Root.Element("application").Elements("activity").Single(e=>
                ((string)e.Attribute(a+"name")) is "com.unity3d.player.UnityPlayerGameActivity" or "com.unity3d.player.UnityPlayerActivity");
            activity.SetAttributeValue(a+"name","com.unity3d.player.UnityPlayerActivity");
        }
        var hand=doc.Root.Elements("uses-feature").Single(e=>(string)e.Attribute(a+"name")=="oculus.software.handtracking");
        hand.SetAttributeValue(a+"required","true");
        // Direct LAN sockets require INTERNET even with no external service.
        const string network="android.permission.INTERNET";
        if(!doc.Root.Elements("uses-permission").Any(e=>(string)e.Attribute(a+"name")==network))
            doc.Root.Add(new XElement("uses-permission",new XAttribute(a+"name",network)));
        doc.Save(file);
        // Some versions of the Quest support profile declare eye tracking for Quest Pro.
        var xr=Path.Combine(library,"xrmanifest.androidlib/AndroidManifest.xml");
        if(!File.Exists(xr))return;
        doc=XDocument.Load(xr);
        doc.Root.Elements().Where(e=>(string)e.Attribute(a+"name")=="oculus.software.eye_tracking" ||
            (string)e.Attribute(a+"name")=="com.oculus.permission.EYE_TRACKING").Remove();
        doc.Save(xr);
    }
}
#endif
