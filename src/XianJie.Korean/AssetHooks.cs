using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace XianJie.Korean
{
    internal static class AssetHooks
    {
        private static string directory;
        private static readonly HashSet<string> Warned = new HashSet<string>(StringComparer.Ordinal);
        private static MethodInfo loadImage;

        internal static void Install(PresentationHooks hooks, string folder)
        {
            directory = Path.Combine(folder, "assets", "local-maps");
            hooks.Patch(hooks.World("SceneTextureCache"), "Texture2D Load(String)", typeof(AssetHooks), prefix: nameof(Load));
        }

        internal static bool Allowed(string name) => name == "frost-trading-hall-v1.png" ||
            name == "spirit-artisan-bazaar-v1.png" || name == "immortal-moon-market-v1.png";

        // Keep Acquire, VersionKey, accounting, leases and eviction entirely with the original cache.
        internal static object Read(string folder, string name, Func<byte[],object> decode)
        {
            if (!Allowed(name)) return null;
            try
            {
                string file = Path.Combine(folder, name);
                if (!File.Exists(file) || new FileInfo(file).Length > 33554432) return null;
                byte[] bytes = File.ReadAllBytes(file);
                if (bytes.Length < 57 || BitConverter.ToUInt64(bytes, 0) != 0x0a1a0a0d474e5089UL ||
                    BitConverter.ToUInt32(bytes, 8) != 0x0d000000 || BitConverter.ToUInt32(bytes, 12) != 0x52444849 ||
                    BitConverter.ToUInt64(bytes, bytes.Length - 8) != 0x826042ae444e4549UL) return null;
                int Size(int i) => System.Net.IPAddress.NetworkToHostOrder(BitConverter.ToInt32(bytes, i));
                int width = Size(16), height = Size(20);
                if (width < 1 || height < 1 || (long)width * height > 8388608) return null;
                return decode(bytes);
            }
            catch (Exception) { return null; }
        }

        private static object Decode(byte[] bytes)
        {
            if (loadImage == null)
                loadImage = Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", true)
                    .GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]), typeof(bool) });
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                if (!(bool)loadImage.Invoke(null, new object[] { texture, bytes, true })) return null;
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                var result = texture;
                texture = null;
                return result;
            }
            finally { if (texture != null) UnityEngine.Object.Destroy(texture); }
        }

        private static bool Load(string __0, ref Texture2D __result)
        {
            try
            {
                string name = Path.GetFileName(__0);
                if (!Allowed(name)) return true;
                if (Read(directory, name, Decode) is Texture2D texture)
                {
                    __result = texture;
                    return false;
                }
                lock (Warned) if (Warned.Add(name)) Plugin.Log.LogWarning("Using original map: " + name);
            }
            catch (Exception) { }
            return true;
        }
    }
}
