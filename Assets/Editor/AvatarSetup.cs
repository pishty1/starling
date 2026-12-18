using System;
using Oculus.Avatar2;
using Oculus.Avatar2.Experimental;
using UnityEditor;
using UnityEngine;

public static class AvatarSetup
{
    // Reference shaders in UPM, without copying sample controllers, eye
    // tracking, voice or login behaviours into the pilot prefab.
    public static void Prepare()
    {
        var go=new GameObject("Starling Avatars");
        go.SetActive(false);
        try
        {
            var shaders=go.AddComponent<OvrAvatarShaderManagerSingle>();
            var config=new SerializedObject(shaders);
            void Assign(string key,string name)
            {
                const string path="Packages/com.meta.xr.sdk.avatars/Scripts/Common/Shaders/Configurations/Recommended/";
                var asset=AssetDatabase.LoadAssetAtPath<OvrAvatarShaderConfiguration>(path+name+".asset");
                if(!asset)throw new InvalidOperationException("Avatar shader missing "+name);
                config.FindProperty(key).objectReferenceValue=asset;
            }
            Assign("DefaultShaderConfigurationInitializer","MetaStyle2ShaderConfiguration");
            Assign("FastLoadConfigurationInitializer","MetaStyle2ShaderConfigurationVertex");
            Assign("CelShaderConfigurationInitializer","MetaShaderCelConfiguration");
            config.ApplyModifiedPropertiesWithoutUndo();
            var manager=go.AddComponent<OvrAvatarManager>();
            manager.ShaderManager=shaders;
            manager.automaticallyRequestPermissions=false;
            manager.PreloadZipFiles.Add("SampleAssets/PresetAvatars");
            var settings=new SerializedObject(manager);
            settings.FindProperty("_skinningType").intValue=(int)OvrAvatarManager.SkinnerSupport.UNITY;
            settings.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/CrewAvatars.prefab",out bool saved);
            if(!saved)throw new InvalidOperationException("Could not create avatar manager");
        }
        finally {UnityEngine.Object.DestroyImmediate(go);}
        // The SDK normally packages 33 presets. Only two are used here.
        var selected=new bool[PresetHelper.numPresets];
        selected[MetaCrewHead.Flight]=selected[MetaCrewHead.Systems]=true;
        var files=PresetHelper.GetSelectedGlbs(new[]{true,true},selected);
        PresetPackager.PackagePresetsInDirectory(PresetPackager.DefaultSourceDestPaths,true,true,new[]{".meta"},files);
    }
}
