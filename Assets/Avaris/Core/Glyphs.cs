using System;
using System.Collections.Generic;
using System.Numerics;

namespace Avaris.Core
{
    /// <summary>
    /// The Avarian sign set, original to this game. One definition serves carved stone, projected light and
    /// interface icons. Strokes live in a square from -1 to 1 with y up.
    /// </summary>
    public static class Glyphs
    {
        public static readonly string[] Hours = { "dawn", "zenith", "dusk", "night" };
        public static readonly string[] GateWords = { "eye", "water", "gate", "mountain", "star", "spiral", "twin", "seed" };

        // "L x0 y0 x1 y1" line, "A cx cy radius from to" arc in degrees, "D cx cy radius" filled dot.
        static readonly Dictionary<string, string> Signs = new Dictionary<string, string>
        {
            ["dawn"] = "L -.85 -.25 .85 -.25; A 0 -.25 .48 0 180; L 0 .48 0 .85; L -.52 -.62 .52 -.62",
            ["zenith"] = "A 0 .2 .5 0 360; D 0 .2 .13; L -.85 -.7 .85 -.7; L 0 -.7 0 -.42",
            ["dusk"] = "L -.85 .25 .85 .25; A 0 .25 .48 180 360; L 0 -.48 0 -.85; L -.52 .62 .52 .62",
            ["night"] = "L -.85 -.6 .85 -.6; D -.5 .05 .13; D 0 .5 .13; D .5 .05 .13; A 0 -.6 .3 0 180",
            ["eye"] = "A 0 -.62 1.02 37 143; A 0 .62 1.02 217 323; A 0 0 .2 0 360",
            ["water"] = "A -.42 .28 .38 0 180; A .42 .28 .38 180 360; A -.42 -.36 .38 0 180; A .42 -.36 .38 180 360",
            ["gate"] = "L -.6 -.8 -.6 .15; L .6 -.8 .6 .15; A 0 .15 .6 0 180; L 0 -.8 0 .2",
            ["mountain"] = "L -.85 -.65 0 .8; L 0 .8 .85 -.65; L -.38 -.65 0 .02; L 0 .02 .38 -.65",
            ["star"] = "L 0 -.85 0 .85; L -.74 -.42 .74 .42; L -.74 .42 .74 -.42",
            ["spiral"] = "A 0 0 .8 0 200; A -.12 0 .66 200 360; A .12 0 .4 0 180; A 0 0 .28 180 330",
            ["twin"] = "A -.34 0 .5 0 360; A .34 0 .5 0 360",
            ["seed"] = "L 0 .85 .46 .05; L 0 .85 -.46 .05; A 0 -.2 .52 150 390; D 0 -.22 .13",
            ["lamp"] = "L -.7 .1 .45 .1; A -.12 .1 .58 180 360; L .45 .1 .85 .35; L -.4 -.6 .2 -.6",
            ["ring"] = "A 0 0 .94 0 360",
            ["knob"] = "A 0 0 .8 0 360; D 0 0 .34",
            ["back"] = "L .4 .75 -.4 0; L -.4 0 .4 -.75",
            ["pause"] = "L -.32 .6 -.32 -.6; L .32 .6 .32 -.6",
            ["notes"] = "L -.6 .75 .6 .75; L .6 .75 .6 -.75; L .6 -.75 -.6 -.75; L -.6 -.75 -.6 .75; L -.3 .35 .3 .35; L -.3 0 .3 0; L -.3 -.35 .1 -.35",
            ["picture"] = "L -.85 .45 .85 .45; L .85 .45 .85 -.6; L .85 -.6 -.85 -.6; L -.85 -.6 -.85 .45; A 0 -.08 .34 0 360; L -.3 .45 -.18 .7; L -.18 .7 .18 .7; L .18 .7 .3 .45",
            ["mark"] = "L 0 .8 .8 0; L .8 0 0 -.8; L 0 -.8 -.8 0; L -.8 0 0 .8; D 0 0 .3",
            ["hint"] = "A 0 .32 .5 -60 240; L 0 -.1 0 -.45; D 0 -.78 .1",
        };

        public static IEnumerable<string> All => Signs.Keys;

        public struct Stroke
        {
            public Vector2[] Points;
            /// <summary>A filled dot: Points holds its centre only.</summary>
            public float DotRadius;
        }

        public static List<Stroke> Strokes(string id, float degreesPerSegment = 12f)
        {
            var result = new List<Stroke>();
            foreach (var text in Signs[id].Split(';'))
            {
                var parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var n = new float[parts.Length - 1];
                for (var i = 0; i < n.Length; i++)
                    n[i] = float.Parse(parts[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                switch (parts[0])
                {
                    case "L":
                        result.Add(new Stroke { Points = new[] { new Vector2(n[0], n[1]), new Vector2(n[2], n[3]) } });
                        break;
                    case "D":
                        result.Add(new Stroke { Points = new[] { new Vector2(n[0], n[1]) }, DotRadius = n[2] });
                        break;
                    case "A":
                        var count = Math.Max((int)Math.Ceiling(Math.Abs(n[4] - n[3]) / degreesPerSegment), 2);
                        var points = new Vector2[count + 1];
                        for (var i = 0; i <= count; i++)
                        {
                            var angle = (n[3] + (n[4] - n[3]) * i / count) * Math.PI / 180.0;
                            points[i] = new Vector2(n[0] + n[2] * (float)Math.Cos(angle), n[1] + n[2] * (float)Math.Sin(angle));
                        }
                        result.Add(new Stroke { Points = points });
                        break;
                    default:
                        throw new FormatException($"Glyph {id}: unknown stroke '{text}'");
                }
            }
            return result;
        }
    }
}
