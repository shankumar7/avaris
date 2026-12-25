using System;
using System.Collections.Generic;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>A sphere that light can strike. Mirrors send it on; anything else receives it.</summary>
    public struct LightElement
    {
        public string Id;
        public Vector3 Position;
        public float Radius;
        public bool IsMirror;
        /// <summary>Mirrors only: the level direction the glass faces.</summary>
        public Vector3 Normal;
        /// <summary>Mirrors only: rise per metre given to the outgoing beam.</summary>
        public float Lift;
    }

    public sealed class LightPath
    {
        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<string> Hits = new List<string>();
        public bool Reaches(string id) => Hits.Contains(id);
    }

    /// <summary>
    /// Follows a beam between mirrors. A beam that strikes a mirror leaves from its centre, so the result does
    /// not depend on tiny differences in aim.
    /// </summary>
    public static class LightTracer
    {
        const int MaxBounces = 8;
        const float Range = 80f;

        /// <param name="obstacle">Given a segment, returns the point where it is blocked, or null.</param>
        public static LightPath Trace(Vector3 origin, Vector3 direction, IReadOnlyList<LightElement> elements,
            Func<Vector3, Vector3, Vector3?> obstacle = null)
        {
            var path = new LightPath();
            path.Points.Add(origin);
            var from = origin;
            var dir = Vector3.Normalize(direction);
            var last = -1;
            for (var bounce = 0; bounce < MaxBounces; bounce++)
            {
                var best = -1;
                var bestDistance = Range;
                for (var i = 0; i < elements.Count; i++)
                {
                    if (i == last) continue;
                    var distance = HitSphere(from, dir, elements[i].Position, elements[i].Radius);
                    if (distance < 0f || distance >= bestDistance) continue;
                    best = i;
                    bestDistance = distance;
                }
                var end = best >= 0 ? elements[best].Position : from + dir * Range;
                if (obstacle?.Invoke(from, end) is Vector3 blocked)
                {
                    path.Points.Add(blocked);
                    return path;
                }
                path.Points.Add(end);
                if (best < 0) break;
                var hit = elements[best];
                path.Hits.Add(hit.Id);
                if (!hit.IsMirror) break;
                var level = Vector3.Normalize(new Vector3(dir.X, 0f, dir.Z));
                if (Vector3.Dot(level, hit.Normal) >= -0.05f) break; // The back or the edge of the mirror.
                dir = Vector3.Normalize(Vector3.Reflect(level, hit.Normal) + Vector3.UnitY * hit.Lift);
                from = hit.Position;
                last = best;
            }
            return path;
        }

        /// <summary>The level normal a mirror needs to pass light arriving from one point on to another.</summary>
        public static Vector3 NormalBetween(Vector3 from, Vector3 at, Vector3 to) =>
            Vector3.Normalize(LevelDirection(at, from) + LevelDirection(at, to));

        public static Vector3 LevelDirection(Vector3 from, Vector3 to) =>
            Vector3.Normalize(new Vector3(to.X - from.X, 0f, to.Z - from.Z));

        /// <summary>Turns a level direction about the vertical axis. Positive is clockwise seen from above.</summary>
        public static Vector3 Turn(Vector3 direction, float radians)
        {
            var sin = (float)Math.Sin(radians);
            var cos = (float)Math.Cos(radians);
            return new Vector3(direction.X * cos + direction.Z * sin, direction.Y, -direction.X * sin + direction.Z * cos);
        }

        static float HitSphere(Vector3 from, Vector3 dir, Vector3 centre, float radius)
        {
            var along = Vector3.Dot(centre - from, dir);
            return along > 0.01f && Vector3.Distance(from + dir * along, centre) <= radius ? along : -1f;
        }
    }
}
