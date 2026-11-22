using UnityEditor;
namespace MemoryShop.EditorTools
{
    public sealed class GckTextureImporter:AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.Contains("/Resources/Gck/"))return;
            var t=(TextureImporter)assetImporter;t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;
            t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=2048;t.textureCompression=TextureImporterCompression.Uncompressed;
            t.filterMode=UnityEngine.FilterMode.Bilinear;
        }
    }
}
