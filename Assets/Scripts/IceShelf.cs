#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class PolarLandscape
{
    // Rasterised contact shadows and branching tension cracks in site metres.
    // R shadow, G dark core, B sunlit lip. Mips prefilter subpixel cracks.
    sealed class Mask
    {
        const int N=1024;
        readonly Color32[] data=new Color32[N*N];
        readonly System.Random random=new(470);
        float R()=>(float)random.NextDouble();
        public void Mark(float x,float z,float radius,int channel)
        {
            float u=(x+32)*16,v=(z+16)*16,r=Max(1,radius*16);
            for(int j=Max(0,(int)(v-r));j<=Min(N-1,v+r);j++)
            for(int i=Max(0,(int)(u-r));i<=Min(N-1,u+r);i++){
                float w=1-((i-u)*(i-u)+(j-v)*(j-v))/(r*r);
                if(w<=0)continue;
                ref var c=ref data[j*N+i];
                c[channel]=(byte)Max(c[channel],RoundToInt(255*w*w));
            }
        }
        void Crack(float x,float z,float angle,int length,float width)
        {
            for(int k=0;k<length;k++){
                if(k%12==0)angle+=R()-.5f;
                float a=angle+.34f*(R()-.5f);
                float r=width*(1-.8f*k/length);
                x+=.044f*Cos(a);z+=.044f*Sin(a);
                Mark(x,z,r,1);Mark(x-r*Sin(a),z+r*Cos(a),r*.74f,2);
                if(length>110 && k%74==21)Crack(x,z,a+(R()<.5f?1:-1),67,r*.62f);
            }
        }
        public Texture2D Build()
        {
            for(int j=0;j<115;j++)Crack(60*R()-30,59*R()-13,6.28f*R(),140+(int)(330*R()),.07f+.17f*R());
            for(int j=0;j<3;j++)Crack(-10,5+5*j,.08f,490,.11f);
            var tex=new Texture2D(N,N,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
            tex.SetPixels32(data);tex.Apply(true,false);
            tex.Compress(true);tex.Apply(false,true);
            return tex;
        }
    }
    // Broken, tilted plates with a dark foot, clear core and rime bevel.
    // Independent face vertices retain flat reflections on the fracture edges.
    sealed class Plates
    {
        readonly List<Vector3> pos=new();
        readonly List<Color32> colors=new();
        readonly List<int> indices=new();
        readonly System.Random rng=new(7931);
        readonly Mask mask=new();
        public float R()=>(float)rng.NextDouble();
        public void Plate(float x,float z,float width,float depth,float height,float yaw)
        {
            var centre=new Vector3(x,Ground(x,z),z);
            var across=new Vector3(Cos(yaw),0,Sin(yaw));
            var along=new Vector3(-across.z,0,across.x);
            var slope=across*(R()-.5f)+along*(R()-.5f);
            float tint=.19f+.61f*R();
            int sides=5+(int)(R()*3);
            int start=pos.Count;
            var vertices=new Vector3[3,sides];
            for(int i=0;i<sides;i++){
                float a=(i+.28f*R())*2*PI/sides;
                var offset=(across*(width*Cos(a))+along*(depth*Sin(a)))*(.79f+.4f*R());
                var top=centre+offset+Vector3.up*(height*(.86f+.12f*R())+Vector3.Dot(offset,slope));
                vertices[0,i]=centre+offset*1.2f-Vector3.up*(height*.6f+.04f);
                vertices[1,i]=top-Vector3.up*(.14f*height);
                vertices[2,i]=top-offset*.13f;
            }
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float low,float high)
            {
                int n=pos.Count;
                pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
                Color32 Base(float k)=>new Color(0,k,tint,.96f);
                colors.Add(Base(low));colors.Add(Base(high));colors.Add(Base(high));colors.Add(Base(low));
                indices.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
            }
            for(int i=0;i<sides;i++){
                int j=(i+1)%sides;
                for(int k=0;k<2;k++)
                    Face(vertices[k,i],vertices[k+1,i],vertices[k+1,j],vertices[k,j],k==0?.98f:.3f,k==0?.27f:.03f);
            }
            for(int i=1;i<sides-1;i++)indices.AddRange(new[]{start+5,start+8*(i+1)+5,start+8*i+5});
            mask.Mark(x,z,Max(width,depth)*1.74f,0);
        }
        public void SaveSectors(string name,System.Action<string,Mesh> save)
        {
            // Independent renderer bounds let Unity cull the far side of
            // the landing area for both eyes, even during a quick head turn.
            var groups=new Plates[]{new(),new(),new(),new()};
            var remap=new Dictionary<int,int>();
            for(int i=0;i<indices.Count;i+=3){
                var a=pos[indices[i]];
                int sector=(a.x<0?0:1)+(a.z<2?2:0);
                var dest=groups[sector];
                for(int j=0;j<3;j++){
                    int k=indices[i+j];
                    if(!remap.TryGetValue(k*4+sector,out int local)){
                        remap.Add(k*4+sector,local=dest.pos.Count);
                        dest.pos.Add(pos[k]);dest.colors.Add(colors[k]);
                    }
                    dest.indices.Add(local);
                }
            }
            for(int i=0;i<4;i++)save(i==0?name:name+i,groups[i].Finish());
            pos.Clear();colors.Clear();indices.Clear();
        }
        public Mesh Finish()
        {
            var mesh=new Mesh{indexFormat=pos.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
            mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            pos.Clear();colors.Clear();indices.Clear();
            return mesh;
        }
        public Texture2D Texture()=>mask.Build();
    }
    public static void BakeSurface(System.Action<string,Mesh> save)
    {
        save("Orbit",Crust(6));save("Shelf",Crust(100));save("Ridges",Debris());
        var bank=new Plates();
        float R()=>bank.R();
        for(int side=-1;side<=1;side+=2){
            for(float x=-54;x<54;x+=.35f+R()*.83f){
                float z=Fissure(x)+side*(4.4f+2.9f*R());
                float channel=SmoothStep(0,1,InverseLerp(0,3,Min(Abs(x-7),Abs(x+10))));
                bank.Plate(x,z,.52f+1.8f*R(),.4f+R(),(.4f+2.2f*R())*(.14f+.86f*channel),.5f*Cos(x*.19f));
            }
            for(int j=0;j<124;j++){
                float x=side*(9+R()*25),z=R()*36-10;
                float w=.38f+R()*1.5f;
                bank.Plate(x,z,w,w*.56f,w*(.35f+R()),R()*PI);
            }
        }
        save("Fault",bank.Finish());
        for(int j=0;j<580;j++){
            float x=R()*32-16,z=R()*28-7;
            if(Abs(x)<4.5f && z<10)continue;
            float w=.12f+.68f*Pow(R(),2);
            bank.Plate(x,z,w,w*(.3f+.62f*R()),w*(.18f+.62f*R()),R()*PI);
        }
        for(int i=0;i<3;i++)for(int j=0;j<16;j++){
            float a=j*.39f;
            bank.Plate((Expedition.Veins[i]-.5f)*11+.62f*Cos(a),8+.47f*Sin(a),.18f+.23f*R(),.24f,.09f+.16f*R(),a);
        }
        bank.SaveSectors("Shards",save);
        for(int j=0;j<990;j++){
            float x=R()*20-10,z=R()*17-2;
            if(Abs(x)<4 && z<3)continue;
            float w=.024f+.14f*Pow(R(),2);
            bank.Plate(x,z,w,.68f*w,w*(.21f+R()*.64f),R()*PI);
        }
        bank.SaveSectors("Scree",save);
        var tex=bank.Texture();
        const string path="Assets/Resources/Flight/Sites/RimeMask.asset";
        var old=UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(old){UnityEditor.EditorUtility.CopySerialized(tex,old);UnityEditor.EditorUtility.SetDirty(old);Object.DestroyImmediate(tex);}
        else UnityEditor.AssetDatabase.CreateAsset(tex,path);
    }
}
#endif
