using System;
using System.Collections.Generic;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    /// <summary>
    /// A deterministic surface trace over the stepped equatorial section of the
    /// two original closed geode shapes. No original mod textures are modified.
    /// The trace is constructed in geode-local space, then rotated with the mesh.
    /// </summary>
    public static class GeodeCrackGeometry
    {
        public const string StartAngleAttribute = "geodecraftCrackStart";
        public const float DefaultStart = -90f;
        private const double Tau = Math.PI * 2;
        private const double Epsilon = 1e-8;

        public readonly record struct Point(double X, double Z);
        public readonly record struct Segment(Point From, Point To, double FromY, double ToY, string Face);

        // These dimensions are model units from smallgeodeclosed.json and
        // giantgeodeclosed.json, both of which use the same stepped profile.
        private static Point[] Outline(int size)
        {
            double inner = size == 1 ? 1.5 : 5;
            double outer = size == 1 ? 2 : 6;
            double inset = size == 1 ? 1 : 4;
            return new Point[]
            {
                new(-inner,-inner), new(-inset,-inner), new(-inset,-outer),
                new(inset,-outer), new(inset,-inner), new(inner,-inner),
                new(inner,-inset), new(outer,-inset), new(outer,inset),
                new(inner,inset), new(inner,inner), new(inset,inner),
                new(inset,outer), new(-inset,outer), new(-inset,inner),
                new(-inner,inner), new(-inner,inset), new(-outer,inset),
                new(-outer,-inset), new(-inner,-inset)
            };
        }

        public static float AnchorForDirection(double dx, double dz)
        {
            if (!double.IsFinite(dx) || !double.IsFinite(dz) || dx * dx + dz * dz < 0.0001) return DefaultStart;
            // Fifteen-degree anchor steps are ample at this voxel scale.
            return (float)(Math.Round(Math.Atan2(dz, dx) * 180 / Math.PI / 15) * 15);
        }

        // Intersect the actual stepped shell before the platter advances.
        // The mesh's positive Y rotation decreases its azimuth in the XZ plane.
        public static double SurfaceRadius(int size, double worldAngle, double rotationDegrees)
        {
            double localAngle = worldAngle + rotationDegrees * Math.PI / 180;
            var ray = new Point(Math.Cos(localAngle), Math.Sin(localAngle));
            var outline = Outline(size);
            double radius = double.PositiveInfinity;
            for (int i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                var edge = new Point(b.X - a.X, b.Z - a.Z);
                double denominator = Cross(ray, edge);
                if (Math.Abs(denominator) < Epsilon) continue;
                double t = Cross(a, edge) / denominator;
                double u = Cross(a, ray) / denominator;
                if (t >= 0 && u >= -Epsilon && u <= 1 + Epsilon)
                    radius = Math.Min(radius, t);
            }
            return double.IsFinite(radius) ? radius / 16 : (size == 1 ? 2 : 6) / 16.0;
        }

        private static double Norm(double a)
        {
            double n = a % Tau;
            return n < 0 ? n + Tau : n;
        }

        private static double Angle(Point p) => Math.Atan2(p.Z, p.X);
        private static Point Lerp(Point a, Point b, double t) => new(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t);
        private static double Cross(Point a, Point b) => a.X * b.Z - a.Z * b.X;

        private static double RayT(Point a, Point b, double angle)
        {
            var ray = new Point(Math.Cos(angle), Math.Sin(angle));
            var d = new Point(b.X - a.X, b.Z - a.Z);
            var denominator = Cross(d, ray);
            return Math.Abs(denominator) < Epsilon ? 0 : Math.Clamp(-Cross(a, ray) / denominator, 0, 1);
        }

        private static double Height(Point p, int size)
        {
            double a = Angle(p);
            double center = size == 1 ? 2 : 6;
            double amplitude = size == 1 ? 0.16 : 0.39;
            return center + amplitude * (0.65 * Math.Sin(5 * a + 0.45) + 0.35 * Math.Sin(17 * a - 0.8));
        }

        public static List<Segment> Trace(int size, int strikes, int total, float startDegrees)
        {
            var result = new List<Segment>();
            if (size is not (1 or 2) || total <= 0 || strikes <= 0) return result;
            if (!float.IsFinite(startDegrees)) startDegrees = DefaultStart;
            double start = Norm(startDegrees * Math.PI / 180);
            double sweep = Tau * Math.Clamp((double)strikes / total, 0, 1);
            var outline = Outline(size);

            // Walk each real cuboid face. Angular clipping makes the next end
            // of the crack face the same player after the positive Y turn.
            // Fixed subdivisions mean old portions do not reshape as it grows.
            for (int i = 0; i < outline.Length; i++)
            {
                var a = outline[i];
                var b = outline[(i + 1) % outline.Length];
                double dx = b.X - a.X, dz = b.Z - a.Z;
                string face = Math.Abs(dx) > Epsilon ? (dx > 0 ? "north" : "south") : (dz > 0 ? "east" : "west");
                double len = Math.Sqrt(dx * dx + dz * dz);
                int divisions = Math.Max(1, (int)Math.Ceiling(len / (size == 1 ? 0.42 : 0.80)));

                for (int j = 0; j < divisions; j++)
                {
                    Point p = Lerp(a, b, (double)j / divisions);
                    Point q = Lerp(a, b, (double)(j + 1) / divisions);
                    double pAngle = Angle(p);
                    double relative = Norm(pAngle - start);
                    double span = Norm(Angle(q) - pAngle);
                    if (span < Epsilon) continue;
                    double yp = Height(p, size), yq = Height(q, size);
                    for (int shift = -1; shift <= 0; shift++)
                    {
                        double left = relative + shift * Tau, right = left + span;
                        double lo = Math.Max(0, left), hi = Math.Min(sweep, right);
                        if (hi - lo < Epsilon) continue;
                        double t0 = lo <= left + Epsilon ? 0 : RayT(p, q, lo + start);
                        double t1 = hi >= right - Epsilon ? 1 : RayT(p, q, hi + start);
                        if (t1 - t0 < Epsilon) continue;
                        result.Add(new Segment(Lerp(p, q, t0), Lerp(p, q, t1),
                            yp + (yq - yp) * t0, yp + (yq - yp) * t1, face));
                    }
                }
            }

            return result;
        }

        // Start on the existing seam, then follow a real side face.
        private static void AddBranch(List<Segment> all, int size, int at, int total, float startDegrees, bool upper)
        {
            if (at <= 0) return;
            var trace = Trace(size, at, total, startDegrees);
            if (trace.Count == 0) return;
            double start = Norm(startDegrees * Math.PI / 180);
            Segment chosen = trace[0];
            double latest = -1;
            foreach (var s in trace)
            {
                double relative = Norm(Angle(Lerp(s.From, s.To, 0.5)) - start);
                if (relative > latest) { chosen = s; latest = relative; }
            }
            Point p = Lerp(chosen.From, chosen.To, 0.5);
            double y = (chosen.FromY + chosen.ToY) * 0.5;
            double end = size == 1 ? (upper ? 2.92 : 1.08) : (upper ? 9.8 : 2.2);
            double[] offsets = { 0.80, 0.22, 0.73, 0.36 };
            Point prev = p;
            double prevY = y;
            for (int i = 0; i < offsets.Length; i++)
            {
                Point next = Lerp(chosen.From, chosen.To, offsets[i]);
                double nextY = y + (end - y) * (i + 1) / offsets.Length;
                all.Add(new Segment(prev, next, prevY, nextY, chosen.Face));
                prev = next;
                prevY = nextY;
            }
        }

        public static Shape? Build(int size, int strikes, int total, float startDegrees, GeodeDamage damage = default)
        {
            var segments = Trace(size, strikes, total, startDegrees);
            if (segments.Count == 0) return null;
            AddBranch(segments, size, Math.Min(strikes, damage.UpperStrike), total, startDegrees, true);
            AddBranch(segments, size, Math.Min(strikes, damage.LowerStrike), total, startDegrees, false);
            var elements = new List<ShapeElement>(segments.Count * 2);
            foreach (var s in segments)
            {
                double outerWidth = size == 1 ? 0.14 : 0.25;
                // Thin dark center with an understated contrasting broken edge;
                // the height irregularity comes from the fixed trace itself.
                AddStrip(s, outerWidth, 0.014, "crackedge", elements);
                AddStrip(s, outerWidth * 0.52, 0.028, "crackcore", elements);
            }

            return new Shape
            {
                TextureWidth = 16, TextureHeight = 16,
                Textures = new Dictionary<string, AssetLocation>
                {
                    ["crackedge"] = new AssetLocation("geodecraft:block/crack/edge"),
                    ["crackcore"] = new AssetLocation("geodecraft:block/crack/core")
                },
                Elements = elements.ToArray()
            };
        }

        private static void AddStrip(Segment s, double width, double lift, string texture, List<ShapeElement> elements)
        {
            double dx = s.To.X - s.From.X, dz = s.To.Z - s.From.Z, dy = s.ToY - s.FromY;
            bool alongX = Math.Abs(dx) > Epsilon;
            double length = Math.Sqrt(dx * dx + dz * dz + dy * dy);
            if (length < Epsilon) return;
            double x = 8 + (s.From.X + s.To.X) * 0.5;
            double z = 8 + (s.From.Z + s.To.Z) * 0.5;
            double y = (s.FromY + s.ToY) * 0.5;
            x += s.Face == "east" ? lift : s.Face == "west" ? -lift : 0;
            z += s.Face == "south" ? lift : s.Face == "north" ? -lift : 0;
            double half = length / 2 + 0.015;
            const double depth = 0.001;
            // Keep the rotated strip in the surface plane; only its direction
            // within that plane changes with the jagged height.
            var e = new ShapeElement
            {
                Name = "crack-" + elements.Count,
                From = new[] { x - (alongX ? half : depth), y - width / 2, z - (alongX ? depth : half) },
                To = new[] { x + (alongX ? half : depth), y + width / 2, z + (alongX ? depth : half) },
                RotationOrigin = new[] { x, y, z },
                RotationZ = alongX ? Math.Atan2(dy * Math.Sign(dx), Math.Abs(dx)) * 180 / Math.PI : 0,
                RotationX = alongX ? 0 : -Math.Atan2(dy * Math.Sign(dz), Math.Abs(dz)) * 180 / Math.PI
            };
            // Runtime shapes use resolved face codes directly; there is no JSON
            // deserialization pass to remove the normal leading '#' character.
            e.FacesResolved![Vintagestory.API.MathTools.BlockFacing.FromFirstLetter(s.Face).Index] =
                new ShapeElementFace { Texture = texture, Uv = new float[] { 0, 0, 16, 16 } };
            elements.Add(e);
        }
    }
}
