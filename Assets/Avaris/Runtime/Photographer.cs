using UnityEngine;
using UnityEngine.Rendering;

namespace Avaris
{
    /// <summary>Takes a picture of what a camera sees, without the interface.</summary>
    public static class Photographer
    {
        const int Height = 540;

        /// <returns>A JPEG file, or null when the device cannot do it.</returns>
        public static byte[] Take(Camera camera)
        {
            // The shape of the screen, so that nothing the player framed is cut off.
            var width = Mathf.RoundToInt(Height * (float)Screen.width / Screen.height);
            var target = RenderTexture.GetTemporary(width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var before = RenderTexture.active;
            Texture2D copy = null;
            try
            {
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(camera, request)) return null;
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = target;
                copy = new Texture2D(width, Height, TextureFormat.RGB24, false);
                copy.ReadPixels(new Rect(0f, 0f, width, Height), 0, 0);
                copy.Apply();
                return copy.EncodeToJPG(82);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(target);
                if (copy != null) Object.Destroy(copy);
            }
        }

        /// <returns>Null when the bytes are not a picture. The caller destroys it.</returns>
        public static Texture2D Read(byte[] file)
        {
            if (file == null) return null;
            var picture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (picture.LoadImage(file)) return picture;
            Object.Destroy(picture);
            return null;
        }
    }
}
