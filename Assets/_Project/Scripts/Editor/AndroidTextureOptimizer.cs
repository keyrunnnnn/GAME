using System;
using UnityEditor;
using UnityEngine;

namespace HillDrive.EditorTools
{
    public static class AndroidTextureOptimizer
    {
        [MenuItem("HillDrive/Tools/Optimize Android Textures (ASTC)")]
        public static void OptimizeAll()
        {
            string[] roots = { "Assets/_Project", "Assets/Resources" };
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", roots);

            int updated = 0;
            int skipped = 0;

            try
            {
                AssetDatabase.StartAssetEditing();
                for (int i = 0; i < guids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (string.IsNullOrEmpty(path)) continue;

                    string lower = path.ToLowerInvariant();
                    if (lower.Contains("textmesh") || lower.Contains("font") || lower.Contains("atlas"))
                    {
                        skipped++;
                        continue;
                    }

                    var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null)
                    {
                        skipped++;
                        continue;
                    }

                    GetCategorySettings(lower, importer.textureType, out int maxSize, out TextureImporterFormat format, out bool mipmaps);

                    bool dirty = false;
                    if (importer.isReadable && !lower.Contains("height") && !lower.Contains("splat"))
                    {
                        importer.isReadable = false;
                        dirty = true;
                    }

                    if (importer.textureType == TextureImporterType.Sprite && importer.mipmapEnabled)
                    {
                        importer.mipmapEnabled = false;
                        dirty = true;
                    }
                    else if (importer.textureType != TextureImporterType.Sprite && importer.mipmapEnabled != mipmaps)
                    {
                        importer.mipmapEnabled = mipmaps;
                        dirty = true;
                    }

                    var android = importer.GetPlatformTextureSettings("Android");
                    if (!android.overridden || android.maxTextureSize != maxSize || android.format != format)
                    {
                        android.overridden = true;
                        android.name = "Android";
                        android.maxTextureSize = maxSize;
                        android.format = format;
                        android.compressionQuality = 50;
                        importer.SetPlatformTextureSettings(android);
                        dirty = true;
                    }

                    if (dirty)
                    {
                        AssetDatabase.WriteImportSettingsIfDirty(path);
                        updated++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            Debug.Log($"[AndroidTextureOptimizer] Complete: Scanned={guids.Length}, Updated={updated}, Skipped={skipped}");
        }

        private static void GetCategorySettings(string lowerPath, TextureImporterType texType, out int maxSize, out TextureImporterFormat format, out bool mipmaps)
        {
            if (texType == TextureImporterType.Sprite || lowerPath.Contains("/ui/") || lowerPath.Contains("icon"))
            {
                maxSize = lowerPath.Contains("bg") || lowerPath.Contains("background") ? 1024 : 256;
                format = maxSize == 1024 ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
                mipmaps = false;
                return;
            }

            mipmaps = true;

            if (lowerPath.Contains("traffic"))
            {
                maxSize = 512;
                format = TextureImporterFormat.ASTC_8x8;
            }
            else if (lowerPath.Contains("vehicle") || lowerPath.Contains("/cars/") || lowerPath.Contains("dashboard") || lowerPath.Contains("road") || lowerPath.Contains("asphalt"))
            {
                maxSize = 1024;
                format = TextureImporterFormat.ASTC_6x6;
            }
            else if (lowerPath.Contains("terrain") && lowerPath.Contains("normal"))
            {
                maxSize = 512;
                format = TextureImporterFormat.ASTC_6x6;
            }
            else if (lowerPath.Contains("terrain"))
            {
                maxSize = 1024;
                format = TextureImporterFormat.ASTC_8x8;
            }
            else if (lowerPath.Contains("tree") || lowerPath.Contains("foliage") || lowerPath.Contains("grass") || lowerPath.Contains("plant"))
            {
                maxSize = 512;
                format = TextureImporterFormat.ASTC_6x6;
            }
            else if (lowerPath.Contains("particle") || lowerPath.Contains("vfx") || lowerPath.Contains("prop") || lowerPath.Contains("sign"))
            {
                maxSize = 256;
                format = TextureImporterFormat.ASTC_8x8;
            }
            else
            {
                maxSize = 512;
                format = TextureImporterFormat.ASTC_8x8;
            }
        }
    }
}
