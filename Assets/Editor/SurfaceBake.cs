using UnityEditor;
using UnityEngine;

public static class SurfaceBake
{
    public static void Review(){Run();CabinReview.Run();}
    [MenuItem("Starling/Bake surface layers")]
    public static void Run()
    {
        const string root="Assets/Resources/Flight/Sites";
        if(!AssetDatabase.IsValidFolder(root))AssetDatabase.CreateFolder("Assets/Resources/Flight","Sites");
        void Save(string name,Mesh mesh)
        {
            string path=root+"/"+name+".asset";
            mesh.name=name;
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){
                EditorUtility.CopySerialized(mesh,old);
                EditorUtility.SetDirty(old);
                Object.DestroyImmediate(mesh);
            }else AssetDatabase.CreateAsset(mesh,path);
        }
        PolarLandscape.BakeSurface(Save);
        Spaceport.BakeSurface(Save);
        AssetDatabase.SaveAssets();
        Debug.Log("PASS | Baked both surface sets");
    }
}
