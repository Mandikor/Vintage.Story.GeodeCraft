using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

// The relief is visual geometry only. The existing face heights, collision,
// block IDs, materials, and stored finishing attributes remain unchanged.
internal static class GeodeSurfaceRoughness
{
    private readonly record struct CutFace(double X0, double X1, double Z0, double Z1,
        double Y, ShapeElementFace Face)
    {
        public bool Rock => Face.Texture.EndsWith("geodeouter", StringComparison.Ordinal);
        public double Area(double margin) => Math.Max(0, X1 - X0 - 2 * margin)
            * Math.Max(0, Z1 - Z0 - 2 * margin);
    }

    private readonly record struct Site(CutFace Region, double X, double Z, double Scale);

    private static double DistanceSquared(Site p, double x, double z)
        => (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z);

    public static int Append(Shape shape, bool originalLargeHollow, bool small, GeodeSurfaceStage stage)
    {
        if (stage == GeodeSurfaceStage.Polished) return 0;
        var faces = new List<CutFace>();
        bool solid = false;
        foreach (var root in shape.Elements) Collect(root, 0, 0, 0);

        void Collect(ShapeElement element, double px, double py, double pz)
        {
            if (element.From is not { Length: >= 3 } from || element.To is not { Length: >= 3 } to) return;
            double x = px + from[0], y = py + from[1], z = pz + from[2];
            if (GeodeSurfaceMeshes.IsCutFace(element.Name, originalLargeHollow))
            {
                var face = element.FacesResolved?[BlockFacing.UP.Index];
                if (face != null && face.Enabled && face.Texture != null)
                {
                    faces.Add(new(x, px + to[0], z, pz + to[2], py + to[1], face));
                    solid |= element.Name == "mineral-core";
                }
            }
            if (element.Children != null)
                foreach (var child in element.Children) Collect(child, x, y, z);
        }
        int[] counts = (small, solid) switch
        {
            (true, true) => new[] { 14, 9, 5, 2 },
            (true, false) => new[] { 10, 6, 3, 2 },
            (false, true) => new[] { 36, 22, 12, 5 },
            _ => new[] { 24, 15, 8, 4 }
        };
        double rawSize = small ? 0.215 : 0.54;
        double scale = stage switch
        {
            GeodeSurfaceStage.CoarseGround => 0.88,
            GeodeSurfaceStage.MediumGround => 0.64,
            GeodeSurfaceStage.FineGround => 0.46,
            _ => 1.0
        };

        // Choose the sites once, in model coordinates, using the largest
        // grains' envelope. Every subsequent pass removes the later sites
        // and shrinks the remaining ones. No random flicker or material
        // variants: these sites are shared by all rocks of the same shape.
        var random = new Random(7921 + (small ? 1 : 0) + (solid ? 10 : 0));
        var sites = new List<Site>();
        double margin = rawSize * 0.89;
        // Reserve widely separated sites on solid halves before filling in the
        // raw surface. Even the shortest prefix spans the cut plane, with
        // the first two sites diagonally opposite and the first five spread
        // through all quadrants and the centre. Hollow rims keep their layout.
        if (solid && faces.Count > 0)
        {
            double minX = faces.Min(f => f.X0), maxX = faces.Max(f => f.X1);
            double minZ = faces.Min(f => f.Z0), maxZ = faces.Max(f => f.Z1);
            var usable = faces.Where(f => f.Area(margin) > 0).ToArray();
            foreach (var (u, v) in new[] { (0.18, 0.21), (0.81, 0.84),
                         (0.83, 0.19), (0.17, 0.79), (0.47, 0.52) })
            {
                double x = minX + (maxX - minX) * u;
                double z = minZ + (maxZ - minZ) * v;
                var candidates = usable.Select(f => new Site(f,
                    Math.Clamp(x, f.X0 + margin, f.X1 - margin),
                    Math.Clamp(z, f.Z0 + margin, f.Z1 - margin),
                    0.78 + 0.22 * random.NextDouble()))
                    .Where(p => sites.All(q => DistanceSquared(p, q.X, q.Z) >= rawSize * rawSize * 2.25))
                    .ToArray();
                if (candidates.Length > 0)
                    sites.Add(candidates.MinBy(p => DistanceSquared(p, x, z)));
            }
        }

        for (int attempt = 0; attempt < 4000 && sites.Count < counts[0]; attempt++)
        {
            // Reserve a little relief on both the shell and mineral, even
            // when the mineral face of a solid specimen covers most of it.
            bool? rock = sites.Count == 0 ? true : sites.Count == 1 ? false : null;
            var options = faces.Where(f => (!rock.HasValue || f.Rock == rock.Value) && f.Area(margin) > 0).ToArray();
            if (options.Length == 0)
                options = faces.Where(f => f.Area(margin) > 0).ToArray();
            if (options.Length == 0) break;
            double pick = random.NextDouble() * options.Sum(f => f.Area(margin));
            CutFace region = options[^1];
            foreach (var option in options)
            {
                pick -= option.Area(margin);
                if (pick <= 0) { region = option; break; }
            }
            double x = region.X0 + margin + random.NextDouble() * (region.X1 - region.X0 - 2 * margin);
            double z = region.Z0 + margin + random.NextDouble() * (region.Z1 - region.Z0 - 2 * margin);
            if (sites.Any(p => (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < rawSize * rawSize * 2.25)) continue;
            sites.Add(new(region, x, z, 0.78 + 0.22 * random.NextDouble()));
        }

        int count = Math.Min(sites.Count, counts[(int)stage]);
        var grains = new ShapeElement[count];
        for (int i = 0; i < count; i++)
        {
            Site site = sites[i];
            double side = rawSize * scale * site.Scale;
            double half = side / 2;
            // Tilt a cube on its body diagonal, embedding all but the top
            // vertex and its three adjacent faces. This is a tiny triangular
            // pyramid emerging from the cut face, not a second crystal.
            double centerY = site.Region.Y - side * (Math.Sqrt(3) / 2 - 0.45);
            var element = new ShapeElement
            {
                Name = "geode-roughness-" + i,
                From = new[] { site.X - half, centerY - half, site.Z - half },
                To = new[] { site.X + half, centerY + half, site.Z + half },
                RotationOrigin = new[] { site.X, centerY, site.Z },
                RotationX = 35.26438968,
                RotationZ = 45,
                Shade = true,
                FacesResolved = new ShapeElementFace[6]
            };

            // Use the surface's own material (and current grinding overlay)
            // at this location, rather than a fixed grey or glowing texture.
            var face = site.Region.Face;
            var uv = face.Uv;
            float u = uv[0] + (uv[2] - uv[0]) * (float)((site.X - site.Region.X0) / (site.Region.X1 - site.Region.X0));
            float v = uv[1] + (uv[3] - uv[1]) * (float)((site.Z - site.Region.Z0) / (site.Region.Z1 - site.Region.Z0));
            float delta = small ? 0.30f : 0.45f;
            for (int f = 0; f < 6; f++)
                element.FacesResolved[f] = new ShapeElementFace
                {
                    Texture = face.Texture,
                    Uv = new[] { Math.Clamp(u - delta, 0, shape.TextureWidth), Math.Clamp(v - delta, 0, shape.TextureHeight),
                        Math.Clamp(u + delta, 0, shape.TextureWidth), Math.Clamp(v + delta, 0, shape.TextureHeight) },
                    Enabled = true
                };
            grains[i] = element;
        }
        shape.Elements = shape.Elements.Concat(grains).ToArray();
        return count;
    }
}