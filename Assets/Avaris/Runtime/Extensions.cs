using UnityEngine;

namespace Avaris
{
    public static class Extensions
    {
        public static Vector3 ToUnity(this System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
        public static System.Numerics.Vector3 ToCore(this Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
