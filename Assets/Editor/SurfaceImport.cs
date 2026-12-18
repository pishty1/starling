using UnityEditor;
using UnityEngine;

public sealed class SurfaceImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        // Cabin and world shaders compose their painted values before
        // converting the final pixel to the linear space used by OpenXR.
        if(assetPath.StartsWith("Assets/Resources/Flight/Maps/"))
            ((TextureImporter)assetImporter).sRGBTexture=false;
        if(assetPath.Contains("/Maps/PIA") || assetPath.EndsWith("/Schenk.png") || assetPath.EndsWith("/Cassini.jpg"))
            ((TextureImporter)assetImporter).streamingMipmaps=true;
        if(assetPath.Contains("/Maps/PIA"))
        {
            var detail=(TextureImporter)assetImporter;
            detail.wrapMode=TextureWrapMode.Mirror;
            detail.filterMode=FilterMode.Trilinear;detail.anisoLevel=4;
            detail.npotScale=TextureImporterNPOTScale.None;
        }
        if(assetPath.Contains("/Maps/8k_earth_") || assetPath.EndsWith("/Schenk.png"))
        {
            var map=(TextureImporter)assetImporter;
            map.streamingMipmaps=true;map.maxTextureSize=8192;
            map.filterMode=FilterMode.Trilinear;map.anisoLevel=4;
            map.wrapModeU=TextureWrapMode.Repeat;map.wrapModeV=TextureWrapMode.Clamp;
            var quest=map.GetPlatformTextureSettings("Android");
            quest.name="Android";quest.overridden=true;quest.maxTextureSize=8192;
            quest.format=assetPath.Contains("8k_earth_")?TextureImporterFormat.ASTC_6x6:TextureImporterFormat.ASTC_5x5;
            quest.compressionQuality=50;
            map.SetPlatformTextureSettings(quest);
        }
        if(assetPath!="Assets/Resources/Flight/Helm.png")return;
        var src=(TextureImporter)assetImporter;
        src.textureCompression=TextureImporterCompression.Uncompressed;
        src.filterMode=FilterMode.Trilinear;
        src.anisoLevel=4;
        src.alphaIsTransparency=true;
    }
}
