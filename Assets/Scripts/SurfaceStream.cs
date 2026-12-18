using System;
using System.Collections.Generic;
using UnityEngine;

// Distances are in site metres, before celestial render scaling. Each asset
// has one owner. A late request never reattaches a layer after a jump.
public sealed class SurfaceStream
{
    abstract class Layer
    {
        public float radius;
        public bool optional;
        public float minQuality;
        public abstract void Tick(float range);
        public abstract bool Loaded {get;}
    }
    sealed class Slot<T>:Layer where T:UnityEngine.Object
    {
        public string path;
        public Action<T> bind;
        ResourceRequest pending;
        T asset;
        bool wanted;
        public override bool Loaded=>asset;
        void Finish(AsyncOperation op)
        {
            var result=pending.asset as T;
            pending=null;
            if(!result){Debug.LogError("Missing surface layer "+path);return;}
            if(wanted){asset=result;bind(asset);}
            else Resources.UnloadAsset(result);
        }
        public override void Tick(float range)
        {
            wanted=range<radius*(wanted?1.35f:1);
            if(pending!=null || wanted==(bool)asset)return;
            if(!wanted){
                bind(null);
                if(!Application.isEditor)Resources.UnloadAsset(asset);
                asset=null;
            }
            else if(Application.isEditor && Application.isBatchMode && !AsyncReview){
                // Snapshot tests seek several minutes within a single editor frame.
                asset=Voyage.Read<T>(path);
                bind(asset);
            }
            else {
                pending=Resources.LoadAsync<T>("Flight/"+path);
                pending.completed+=Finish;
            }
        }
    }
    public static bool AsyncReview;
    readonly List<Layer> layers=new();
    public int Resident {get;private set;}
    public void Update(float distance,float quality)
    {
        Resident=0;
        foreach(var layer in layers){
            layer.Tick(quality<layer.minQuality?float.PositiveInfinity:distance/(layer.optional?quality:1));
            if(layer.Loaded)Resident++;
        }
    }
    public void Map(string name,Material material,string property,float range)
    {
        var fallback=material.GetTexture(property);
        layers.Add(new Slot<Texture2D>{path=name,radius=range,bind=t=>material.SetTexture(property,t?t:fallback)});
    }
    public Transform Part(string name,Transform parent,Material material,float range,bool optional=false,float minQuality=0,MeshFilter[] copies=null)
    {
        var node=Voyage.Draw(name,null,material,parent);
        var filter=node.GetComponent<MeshFilter>();
        node.gameObject.SetActive(false);
        layers.Add(new Slot<Mesh>{path="Sites/"+name,radius=range,optional=optional,minQuality=minQuality,bind=m=>{
            if(copies!=null)foreach(var copy in copies)copy.sharedMesh=m;
            filter.sharedMesh=m;
            node.gameObject.SetActive(m!=null);
        }});
        return node;
    }
    public void Refine(MeshFilter filter,float range)
    {
        Mesh coarse=filter.sharedMesh;
        layers.Add(new Slot<Mesh>{path="Sites/Shelf",radius=range,bind=m=>filter.sharedMesh=m?m:coarse});
    }
}

public sealed partial class Voyage
{
    public float Detail {get;private set;}=1;
    int goodSamples;
    readonly SurfaceStream earthOrbit=new();
    public int EarthMaps=>earthOrbit.Resident;
    public int EarthLayers=>port.Stream.Resident;
    public int IceLayers=>landscape.Stream.Resident;
    public void Budget(float fps,float late)
    {
        if(fps<69 || late>.04f){goodSamples=0;Detail=Mathf.Max(.45f,Detail-.275f);}
        else if(fps>71 && late<.01f){
            if(++goodSamples>=3){Detail=Mathf.Min(1,Detail+.275f);goodSamples=0;}
        }
        else goodSamples=0;
    }
    void StreamSites()
    {
        const float far=float.PositiveInfinity;
        earthOrbit.Update(Mission.Outbound && Mission.Elapsed<31?Mission.Altitude:far,1);
        port.Stream.Update(Mission.Launching?Mission.Altitude:far,Detail);
        // Request the orbital maps before the Earth-to-Saturn handoff.
        bool inbound=Mission.Active && !Mission.Outbound;
        landscape.Stream.Update(inbound?Mission.Altitude:Mission.Outbound && Mission.Elapsed>=36?1e10f:far,Detail);
        Shader.SetGlobalFloat("_SiteDetail",Detail);
    }
}
