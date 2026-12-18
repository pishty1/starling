using UnityEngine;
using Oculus.Avatar2;
using Part=Oculus.Avatar2.CAPI.ovrAvatar2EntitySubMeshInclusionFlags;
using Features=Oculus.Avatar2.CAPI.ovrAvatar2EntityFeatures;
using Joint=Oculus.Avatar2.CAPI.ovrAvatar2JointType;

// The sender supplies a headset transform, never a platform token, profile
// identifier or avatar download URL. Both presets are in the Quest APK.
public sealed class MetaCrewHead : OvrAvatarEntity
{
    public const int Flight=0,Systems=1;
    protected override void Awake()
    {
        _creationInfo.features=Features.Rendering|Features.Animation|Features.UseDefaultAnimHierarchy|Features.UseDefaultFaceAnimations;
        _creationInfo.renderFilters.quality=CAPI.ovrAvatar2EntityQuality.Light;
        _creationInfo.renderFilters.manifestationFlags=CAPI.ovrAvatar2EntityManifestationFlags.Half;
        _creationInfo.renderFilters.subMeshInclusionFlags=Part.Head|Part.Hair|Part.Eyebrow|Part.BothEyes|
            Part.Lashes|Part.FacialHair|Part.Mouth|Part.Earrings;
        _criticalJointTypes=new[]{Joint.Head};
        base.Awake();
        if(IsCreated)SetActiveView(CAPI.ovrAvatar2EntityViewFlags.ThirdPerson);
    }
    public static MetaCrewHead Create(Transform pivot,int preset)
    {
        if(!OvrAvatarManager.hasInstance)
        {
            var sdk=Instantiate(Resources.Load<GameObject>("CrewAvatars"));
            sdk.SetActive(true);
        }
        if(!OvrAvatarManager.initialized)return null;
        var go=new GameObject("Meta crew preset "+preset);
        go.transform.SetParent(pivot,false);
        go.transform.localPosition=Vector3.down*1.6f;
        var entity=go.AddComponent<MetaCrewHead>();
        if(!entity.IsCreated || !entity.LoadAssetsFromZipSource(new[]{preset+"_quest_light.glb"}))
        {
            Destroy(go);
            return null;
        }
        var key=new GameObject("Cabin fill").AddComponent<Light>();
        key.transform.SetParent(go.transform,false);
        key.transform.localRotation=Quaternion.Euler(38,151,0);
        key.type=LightType.Directional;
        key.color=new Color(1,.90f,.82f);
        key.shadows=LightShadows.None;
        return entity;
    }
    readonly System.Collections.Generic.List<Renderer> parts=new();
    public bool Align()
    {
        bool ready=CurrentState==AvatarState.UserAvatar && !IsApplyingModels;
        var skull=ready?GetSkeletonTransform(Joint.Head):null;
        if(skull)
        {
            // The joint is at the base of the skull, below and behind the eyes.
            var offset=new Vector3(0,-.058f,-.084f);
            transform.localPosition=offset-transform.InverseTransformPoint(skull.position);
        }
        GetComponentsInChildren(true,parts);
        bool visible=false;
        foreach(var r in parts)
        {
            r.forceRenderingOff=!skull;
            if(skull && r.enabled && r.gameObject.activeInHierarchy && r.sharedMaterial && r.sharedMaterial.shader.isSupported)
                visible=true;
        }
        return visible;
    }
}
