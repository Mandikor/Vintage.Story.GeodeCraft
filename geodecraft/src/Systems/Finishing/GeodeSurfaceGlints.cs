using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

// Decorative client-only flashes on actual polished faces. A hollow half can
// sparkle on its cut rim, but not inside its cavity or on natural crystals.
internal static class GeodeSurfaceGlints
{
    private readonly record struct Face(double X0, double X1, double Y, double Z0, double Z1)
    {
        public double Area => (X1 - X0) * (Z1 - Z0);
    }

    private static readonly ConditionalWeakTable<Shape, Face[]> Faces = new();

    private static Face[] Collect(Shape shape)
    {
        var faces = new List<Face>();
        foreach (var root in shape.Elements) Visit(root, 0, 0, 0);
        return faces.ToArray();

        void Visit(ShapeElement e, double px, double py, double pz)
        {
            if (e.From is not { Length: >= 3 } from || e.To is not { Length: >= 3 } to) return;
            double x = px + from[0], y = py + from[1], z = pz + from[2];
            var up = e.FacesResolved?[BlockFacing.UP.Index];
            const double margin = 0.08;
            if (up?.Enabled == true && up.Texture?.StartsWith("finish-4-", StringComparison.Ordinal) == true &&
                to[0] - from[0] > 2 * margin && to[2] - from[2] > 2 * margin)
                faces.Add(new(x + margin, px + to[0] - margin, py + to[1], z + margin, pz + to[2] - margin));
            if (e.Children != null)
                foreach (var child in e.Children) Visit(child, x, y, z);
        }
    }

    public static Vec3d? Sample(Shape shape, double facePick, double u, double v)
    {
        var faces = Faces.GetValue(shape, Collect);
        if (faces.Length == 0) return null;
        double pick = Math.Clamp(facePick, 0, 1) * faces.Sum(f => f.Area);
        var face = faces[^1];
        foreach (var candidate in faces)
        {
            pick -= candidate.Area;
            if (pick <= 0) { face = candidate; break; }
        }
        return new Vec3d((face.X0 + (face.X1 - face.X0) * Math.Clamp(u, 0, 1)) / 16,
            face.Y / 16 + 0.006,
            (face.Z0 + (face.Z1 - face.Z0) * Math.Clamp(v, 0, 1)) / 16);
    }

    // The light map contains sunlight and placed lights, but not the dynamic
    // lights emitted by entities (including players holding a light source).
    // Use the same LightHsv property as the vanilla point-light renderer.
    private const int MinimumLightLevel = 8;
    private const float DynamicLightSearchRadius = 25f;

    internal static bool DynamicLightReaches(int level, double distance)
        => level >= MinimumLightLevel && distance <= DynamicLightSearchRadius &&
            level - distance >= MinimumLightLevel;

    public static bool HasIllumination(ICoreClientAPI capi, BlockPos blockPos, Vec3d surfacePoint)
    {
        if (capi.World.BlockAccessor.GetLightLevel(blockPos.UpCopy(), EnumLightLevelType.MaxTimeOfDayLight)
            >= MinimumLightLevel) return true;

        bool Reaches(Entity entity)
        {
            if (entity.Pos.Dimension != blockPos.dimension) return false;
            var hsv = entity.LightHsv;
            return hsv is { Length: >= 3 } && DynamicLightReaches(hsv[2],
                entity.Pos.XYZ.DistanceTo(surfacePoint));
        }

        // Include the local player explicitly, then all nearby dynamic emitters.
        // This is independent of item codes and covers modded held lights too.
        var player = capi.World.Player?.Entity;
        if (player != null && Reaches(player)) return true;
        return capi.World.GetEntitiesAround(surfacePoint, DynamicLightSearchRadius,
            DynamicLightSearchRadius, entity => entity != player && Reaches(entity)).Length > 0;
    }

    public static SimpleParticleProperties CreateParticle(Vec3d position, bool small) =>
        new(1, 1, ColorUtil.ToRgba(235, 255, 252, 245),
            position, position, new Vec3f(), new Vec3f(), 0.32f, 0f,
            small ? 0.075f : 0.10f, small ? 0.10f : 0.14f, EnumParticleModel.Quad)
        {
            WithTerrainCollision = false,
            WindAffected = false,
            WindAffectednes = 0,
            RandomVelocityChange = false,
            Bounciness = 0,
            VertexFlags = 105,
            OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -235f),
            SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -0.025f)
        };
}