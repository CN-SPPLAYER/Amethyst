using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Amethyst
{
    
    internal static class AmethystExternalResources
    {
        
        private const int MaxSliceCount = 512;

        internal static byte[] LoadBytes(string relPath, string embeddedFallbackName)
        {
            try
            {
                Assembly asm = typeof(AmethystExternalResources).Assembly;
                using Stream s = asm.GetManifestResourceStream(embeddedFallbackName);
                if (s != null)
                {
                    using var ms = new MemoryStream((int)s.Length);
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
            catch { }

            return null;
        }

        internal static Sprite CreateSprite(string relPath, string embeddedFallbackName, float pixelsPerUnit = 100f)
        {
            byte[] data = LoadBytes(relPath, embeddedFallbackName);
            if (data == null || data.Length == 0) return null;

            return CreateSpriteFromBytes(data, pixelsPerUnit, relPath);
        }

        private static Sprite CreateSpriteFromBytes(byte[] data, float pixelsPerUnit, string tag)
        {
            if (data == null || data.Length == 0) return null;

            try
            {
                Texture2D texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                if (!ImageConversion.LoadImage(texture, data, true))
                {
                    UnityEngine.Object.Destroy(texture);
                    return null;
                }

                texture.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
                texture.filterMode = FilterMode.Bilinear;
                Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
                sprite.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
                return sprite;
            }
            catch (Exception ex)
            {
                AmethystPlugin.Logger?.LogError($"[Resources] 解码 Sprite 失败 {tag}: {ex.Message}");
                return null;
            }
        }

        internal static Sprite[] CreateSlicedSprites(string relPath, string embeddedFallbackName, int cellWidth, int cellHeight, float pixelsPerUnit = 100f)
        {
            if (cellWidth <= 0 || cellHeight <= 0) return null;

            byte[] data = LoadBytes(relPath, embeddedFallbackName);
            if (data == null || data.Length == 0) return null;

            Texture2D texture = null;
            try
            {
                
                texture = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                if (!ImageConversion.LoadImage(texture, data, true))
                {
                    UnityEngine.Object.Destroy(texture);
                    return null;
                }

                texture.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
                texture.filterMode = FilterMode.Bilinear;

                int cols = texture.width / cellWidth;
                int rows = texture.height / cellHeight;
                if (cols <= 0 || rows <= 0)
                {
                    AmethystPlugin.Logger?.LogWarning(
                        $"[Resources] 图片尺寸 {texture.width}x{texture.height} 装不下 {cellWidth}x{cellHeight} 的格子: {relPath}");
                    UnityEngine.Object.Destroy(texture);
                    return null;
                }

                long cellCount = (long)cols * rows;
                if (cellCount > MaxSliceCount)
                {
                    AmethystPlugin.Logger?.LogWarning(
                        $"[Resources] 图片 {relPath} 尺寸 {texture.width}x{texture.height} 按 {cellWidth}x{cellHeight} 切成 {cols}x{rows} = {cellCount} 格，超过上限 {MaxSliceCount}，拒绝切片");
                    UnityEngine.Object.Destroy(texture);
                    return null;
                }

                if (texture.width != cols * cellWidth || texture.height != rows * cellHeight)
                {
                    AmethystPlugin.Logger?.LogWarning(
                        $"[Resources] 图片 {relPath} 尺寸 {texture.width}x{texture.height} 不是格子 {cellWidth}x{cellHeight} 的整数倍（{cols}x{rows} 格），切片可能错位");
                }

                var sprites = new Sprite[cols * rows];
                var pivot = new Vector2(0.5f, 0.5f);
                for (int row = 0; row < rows; row++)
                {
                    for (int col = 0; col < cols; col++)
                    {
                        var rect = new Rect(col * cellWidth, (rows - 1 - row) * cellHeight, cellWidth, cellHeight);
                        Sprite sprite = Sprite.Create(texture, rect, pivot, pixelsPerUnit);
                        sprite.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
                        sprites[row * cols + col] = sprite;
                    }
                }

                return sprites;
            }
            catch (Exception ex)
            {
                
                if (texture != null) UnityEngine.Object.Destroy(texture);
                AmethystPlugin.Logger?.LogError($"[Resources] 切分图片失败 {relPath}: {ex.Message}");
                return null;
            }
        }
    }
}
