using System;
using System.Collections.Generic;
using System.Linq;
using Oculus.Interaction;
using Oculus.Interaction.Input;
using Oculus.Interaction.PoseDetection;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using Object = UnityEngine.Object;

// Keep the SDK assets as nested prefab references so upgrades and attribution survive.
public static class PilotSetup
{
    const string SDK = "Packages/com.meta.xr.sdk.interaction/Runtime/";
    const string Poses = "Sample/Prefabs/HandPose/";
    static GameObject Add(string asset, Transform parent)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(SDK + asset + ".prefab");
        return (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
    }

    static void Set(Component c, string field, Object value)
    {
        var data = new SerializedObject(c);
        var property = data.FindProperty(field);
        if (property == null || property.objectReferenceValue) return;
        property.objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void Features()
    {
        const BuildTargetGroup android = BuildTargetGroup.Android;
        FeatureHelpers.RefreshFeatures(android);
        var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(android);
        var required = new HashSet<string> { "HandTracking", "HandInteractionProfile", "MetaHandTrackingAim",
            "MicrogestureOpenXRFeature", "MetaQuestFeature" };
        foreach (var feature in settings.GetFeatures())
        {
            if (!feature) continue;
            feature.enabled = required.Remove(feature.GetType().Name);
            EditorUtility.SetDirty(feature);
            if (feature.enabled) Debug.Log("Starling enabled " + feature.name);
        }
        if (required.Count != 0) throw new Exception("Missing OpenXR features " + string.Join(", ", required));
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Starling/Rebuild Meta hand rig")]
    public static void Run()
    {
        Features();
        var rig = new GameObject("Pilot");
        try
        {
            var origin = rig.AddComponent<XROrigin>();
            var tracking = new GameObject("Tracking space");
            tracking.transform.SetParent(rig.transform, false);
            var eyes = new GameObject("Pilot's eyes");
            eyes.transform.SetParent(tracking.transform, false);
            eyes.tag = "MainCamera";
            eyes.AddComponent<AudioListener>();
            eyes.AddComponent<UnityEngine.InputSystem.XR.TrackedPoseDriver>();
            origin.Camera = eyes.AddComponent<Camera>();
            origin.Origin = rig;
            origin.CameraFloorOffsetObject = tracking;
            origin.CameraYOffset = 0;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            var xr = Add("UnityXR/Prefabs/UnityXRInteraction", rig.transform);
            var transformProvider = xr.GetComponent<TransformTrackingToWorldTransformer>();
            Set(transformProvider, "TrackingSpace", tracking.transform);
            var hmd = xr.GetComponentInChildren<Hmd>();
            var hands = Add("UnityXR/Prefabs/UnityXRHands", rig.transform);
            foreach (var c in rig.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Set(c, "_origin", origin);
                Set(c, "_trackingToWorldTransformer", transformProvider);
                Set(c, "_hmd", hmd);
            }
            var providers = new GameObject[2];
            var models = hands.GetComponentsInChildren<Hand>(true).Where(h=>h.GetComponent<HandRef>()).OrderBy(h => h.name).ToArray();
            if (models.Length != 2) throw new Exception("Expected left and right hands");
            var thresholds = new List<FingerFeatureStateProvider.FingerStateThresholds>();
            string[] files = { "DefaultThumb", "IndexFinger", "MiddleFinger", "DefaultFinger", "DefaultFinger" };
            for (int i=0; i<5; ++i)
                thresholds.Add(new FingerFeatureStateProvider.FingerStateThresholds {
                    Finger = (HandFinger)i,
                    StateThresholds = AssetDatabase.LoadAssetAtPath<FingerFeatureStateThresholds>(
                        SDK+"DefaultSettings/PoseDetection/"+files[i]+"FeatureStateThresholds.asset")
                });
            for (int side=0; side<2; ++side)
            {
                var node = providers[side] = new GameObject(side == 0 ? "Port" : "Starboard");
                node.transform.SetParent(rig.transform, false);
                var fingers = node.AddComponent<FingerFeatureStateProvider>();
                fingers.InjectFingerStateThresholds(thresholds);
                var posture = node.AddComponent<TransformFeatureStateProvider>();
                Set(posture, "_hmd", hmd);
                Set(posture, "_trackingToWorldTransformer", transformProvider);
                node.AddComponent<JointDeltaProvider>();
                foreach (var component in node.GetComponents<MonoBehaviour>()) Set(component, "_hand", models[side]);
                foreach (var pose in new[]{"Stop","ThumbsUp","ThumbsDown","Rock","Paper","Scissors","L"})
                    Add(Poses+pose+"Pose",node.transform);
                Add("Sample/Prefabs/HandGesture/SwipeForwardGesture",node.transform);
                foreach (var c in node.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    Set(c,"_hand",models[side]);
                    Set(c,"_hmd",hmd);
                    Set(c,"_fingerFeatureStateProvider",fingers);
                    Set(c,"_transformFeatureStateProvider",posture);
                    Set(c,"_jointDeltaProvider",node.GetComponent<JointDeltaProvider>());
                }
            }
            var frame = Add(Poses+"FramePoseTwoHanded",rig.transform);
            for (int i=0;i<2;++i)
            {
                Set(frame.GetComponents<HandRef>()[i],"_hand",models[i]);
                Set(frame.GetComponents<TransformRecognizerActiveState>()[i],"_transformFeatureStateProvider",
                    providers[i].GetComponent<TransformFeatureStateProvider>());
                var child = frame.transform.Find(i == 0 ? "LPoseLeft" : "LPoseRight");
                Set(child.GetComponent<FingerFeatureStateProviderRef>(),"_fingerFeatureStateProvider",
                    providers[i].GetComponent<FingerFeatureStateProvider>());
            }
            PrefabUtility.SaveAsPrefabAsset(rig, "Assets/Resources/Pilot.prefab",out bool ok);
            if (!ok) throw new Exception("Could not save hand rig");
        }
        finally { Object.DestroyImmediate(rig); }
    }
}
