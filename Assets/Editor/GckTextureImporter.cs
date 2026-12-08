using UnityEditor;
using UnityEngine;

namespace MemoryShop.EditorTools
{
    public sealed class GckTextureImporter : AssetPostprocessor
    {
        // Bump when import rules change so Unity re-imports the artwork automatically.
        public override uint GetVersion() => 9;

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Gck/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single;
            t.alphaIsTransparency = true; t.mipmapEnabled = false; t.maxTextureSize = 2048;
            t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp;
            // Full-screen reference mockups are not shown in game anymore: keep them small in builds.
            bool mockup = assetPath.Contains("/Resources/Gck/Screens/");
            t.textureCompression = mockup ? TextureImporterCompression.Compressed : TextureImporterCompression.Uncompressed;
            if (mockup) t.maxTextureSize = 1024;
            // Mipmaps: UI art is usually drawn smaller than its source (9-sliced borders, icons, poses). Without mips the
            // GPU skips texels when it shrinks them, so thin ink outlines and stitched edges break into jagged, dashed
            // pixels. Kaiser-filtered mips with a small negative bias keep the lines smooth without going soft.
            t.mipmapEnabled = !mockup;
            if (!mockup) { t.mipmapFilter = TextureImporterMipFilter.KaiserFilter; t.mipMapBias = -.35f; t.filterMode = FilterMode.Trilinear; t.anisoLevel = 2; }
            // Big painted art (rooms, character poses, album pictures) has no hard 9-slice edges: high-quality block
            // compression (BC7 on PC, ASTC 4x4 on mobile) looks the same and needs a quarter of the memory.
            bool painted = (assetPath.Contains("/Candy/bg/") && !assetPath.EndsWith("dots_tile.png")) || assetPath.Contains("/Candy/poses/") || assetPath.Contains("/Candy/album/");
            if (painted) t.textureCompression = TextureImporterCompression.CompressedHQ;

            // 9-slice borders (left, bottom, right, top) in source pixels.
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            Vector4 border = Vector4.zero;
            if (assetPath.Contains("/Gck/Play/"))
            {
                if (file == "frame") border = new Vector4(78, 78, 78, 88);
                else if (file == "plate") border = new Vector4(52, 26, 52, 26);
                else if (file == "panel_paper") border = new Vector4(48, 48, 48, 48);
                else if (file == "panel_dark" || file == "panel_dark_hi") border = new Vector4(40, 40, 40, 40);
                else if (file == "bubble") border = new Vector4(44, 44, 44, 44);
                else if (file == "tag") border = new Vector4(16, 0, 24, 0);
                else if (file == "bar_track" || file == "bar_fill") border = new Vector4(11, 0, 11, 0);
                // Fabric tiles repeat across a whole piece.
                if (file.StartsWith("fabric_p")) t.wrapMode = TextureWrapMode.Repeat;
            }
            else if (assetPath.Contains("/Gck/Kit/"))
            {
                // Cozy-craft kit v2 (Tools/make_uikit2.py).
                if (file == "sheet_linen" || file == "sheet_shadow") border = new Vector4(64, 64, 64, 64);
                else if (file == "frame" || file == "frame_shadow") border = new Vector4(96, 96, 96, 96);
                else if (file == "banner") border = new Vector4(110, 0, 110, 0);
                else if (file == "btn_start") border = new Vector4(70, 0, 70, 0);
                else if (file == "card" || file == "card_hi") border = new Vector4(44, 44, 44, 44);
                else if (file.StartsWith("card")) border = new Vector4(40, 40, 40, 40);
                else if (file.StartsWith("btn_") && file != "btn_close") border = new Vector4(46, 46, 46, 40);
                else if (file == "ribbon") border = new Vector4(70, 0, 70, 0);
                else if (file.StartsWith("bar2_")) border = new Vector4(11, 0, 11, 0);
                if (file == "linen_tile") t.wrapMode = TextureWrapMode.Repeat;
            }
            else if (assetPath.Contains("/Gck/Candy/"))
            {
                // Candy Quilt kit (Tools/ui.py). Panels and ribbons are drawn Tiled: their 16 px middle is one stitch period.
                if (assetPath.Contains("/Candy/ui/"))
                {
                    if (file.StartsWith("btn_")) border = new Vector4(60, 36, 60, 32);
                    else if (file.StartsWith("square_") || file.StartsWith("card_")) border = new Vector4(40, 44, 40, 36);
                    else if (file.StartsWith("panel_")) border = new Vector4(128, 128, 128, 128);
                    else if (file.StartsWith("ribbon_")) border = new Vector4(150, 0, 150, 0);
                    else if (file.StartsWith("tab_") || file == "chip_dark") border = new Vector4(40, 0, 40, 0);
                    else if (file.StartsWith("bar_")) border = new Vector4(22, 0, 22, 0);
                    else if (file == "bubble") border = new Vector4(44, 48, 44, 44);
                    else if (file == "order_card") border = new Vector4(40, 60, 40, 60);
                    else if (file == "shelf") border = new Vector4(60, 60, 60, 60);
                }
                if (assetPath.Contains("/Candy/patterns/") || file == "dots_tile") t.wrapMode = TextureWrapMode.Repeat;
            }
            else if (assetPath.Contains("/Gck/UI/"))
            {
                if (file == "button_olive" || file == "button_gold" || file == "button_disabled") border = new Vector4(58, 42, 58, 42);
                else if (file == "inventory_slot" || file == "inventory_slot_selected") border = new Vector4(40, 40, 40, 40);
                else if (file == "modal_large") border = new Vector4(78, 78, 78, 100);
                else if (file == "title_plaque") border = new Vector4(70, 30, 70, 30);
                else if (file == "tab_gold" || file == "tab_olive" || file == "tab_olive_alt") border = new Vector4(36, 26, 36, 26);
            }
            t.spriteBorder = border;
            // Full-rect meshes so 9-sliced and tiled images draw without warnings.
            var settings = new TextureImporterSettings(); t.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect; t.SetTextureSettings(settings);
        }
    }
}
