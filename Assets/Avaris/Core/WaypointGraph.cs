using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Avaris.Core
{
    public sealed class Waypoint
    {
        public string Id;
        public Vector3 Position;
        public bool Open = true;
        /// <summary>Optional point of interest to turn toward on arrival.</summary>
        public Vector3? Face;
        public readonly List<Waypoint> Links = new List<Waypoint>();
    }

    /// <summary>Places to stand and the walkable lines between them.</summary>
    public sealed class WaypointGraph
    {
        readonly Dictionary<string, Waypoint> points = new Dictionary<string, Waypoint>();

        public IEnumerable<Waypoint> All => points.Values;
        public Waypoint this[string id] => points[id];

        public Waypoint Add(string id, Vector3 position, params string[] links)
        {
            var point = new Waypoint { Id = id, Position = position };
            foreach (var other in links)
            {
                point.Links.Add(points[other]);
                points[other].Links.Add(point);
            }
            points.Add(id, point);
            return point;
        }

        /// <summary>The nearest open waypoint. Height counts double, so another floor does not win.</summary>
        public Waypoint Nearest(Vector3 to, float within = float.PositiveInfinity)
        {
            Waypoint best = null;
            foreach (var point in points.Values)
            {
                if (!point.Open) continue;
                var d = point.Position - to;
                var distance = (float)Math.Sqrt(d.X * d.X + d.Z * d.Z) + Math.Abs(d.Y) * 2f;
                if (distance >= within) continue;
                best = point;
                within = distance;
            }
            return best;
        }

        /// <summary>The shortest open route including both ends, or an empty list.</summary>
        public List<Waypoint> Route(Waypoint from, Waypoint to)
        {
            var distance = new Dictionary<Waypoint, float> { [from] = 0f };
            var previous = new Dictionary<Waypoint, Waypoint>();
            var open = new HashSet<Waypoint> { from };
            while (open.Count > 0)
            {
                var current = open.OrderBy(p => distance[p]).First();
                open.Remove(current);
                if (current == to)
                {
                    var route = new List<Waypoint> { to };
                    while (previous.TryGetValue(route[0], out var before)) route.Insert(0, before);
                    return route;
                }
                foreach (var next in current.Links)
                {
                    if (!next.Open) continue;
                    var through = distance[current] + Vector3.Distance(current.Position, next.Position);
                    if (distance.TryGetValue(next, out var known) && known <= through) continue;
                    distance[next] = through;
                    previous[next] = current;
                    open.Add(next);
                }
            }
            return new List<Waypoint>();
        }
    }
}
