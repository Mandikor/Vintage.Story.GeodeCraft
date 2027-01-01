using System;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

// The block code is independent of finish. Only cut-face textures and the
// native reflectivity flag and tiny cut-face relief change, never the natural crystals.
public static class GeodeSurfaceMeshes
{
    private static readonly ConditionalWeakTable<ICoreClientAPI,
        ConcurrentDictionary<(string path, GeodeSurfaceStage stage), Lazy<Shape?>>> Shapes = new();

    public static MeshData? Build(ICoreClientAPI capi, ITesselatorAPI tess, ItemStack stack)
    {
        if (stack.Block is not BlockGeodeHalf block) return null;
        var stage = GeodeFinishProgress.Read(stack).Stage;
        var shape = GetShape(capi, block, stage);
        if (shape == null) return Default(capi, tess, block);
        tess.TesselateShape(block, shape, out var mesh, block.Shape.RotateXYZCopy);
        return mesh ?? Default(capi, tess, block);
    }

    internal static Shape? GetShape(ICoreClientAPI capi, BlockGeodeHalf block, GeodeSurfaceStage stage)
    {
        var baseCode = block.Shape.Base;
        string path = baseCode.Path;
        if (!path.StartsWith("shapes/", StringComparison.Ordinal)) path = "shapes/" + path;
        if (!path.EndsWith(".json", StringComparison.Ordinal)) path += ".json";
        var location = new AssetLocation(baseCode.Domain, path);
        var cached = Shapes.GetValue(capi, _ => new());
        return cached.GetOrAdd((location.ToString(), stage), _ =>
            new Lazy<Shape?>(() => Prepare(capi, location, stage))).Value;
    }

    private static MeshData? Default(ICoreClientAPI capi, ITesselatorAPI tess, Block block)
    {
        var mesh = capi.TesselatorManager.GetDefaultBlockMesh(block)?.Clone();
        if (mesh == null) tess.TesselateBlock(block, out mesh);
        return mesh;
    }

    private static Shape? Prepare(ICoreAPI capi, AssetLocation location, GeodeSurfaceStage stage)
    {
        // Load an independent shape for each finish. Shape.Clone shares face
        // objects, which would otherwise let one finish alter every other one.
        var shape = Shape.TryGet(capi, location);
        if (shape == null) return null;
        shape.ResolveReferences(capi.Logger, location.ToString());
        bool originalLargeHollow = location.Domain == "geodesandgemstones";
        bool small = location.Path.Contains("small", StringComparison.Ordinal);
        int changed = stage == GeodeSurfaceStage.Untreated ? 0 : ApplyFinish(shape, originalLargeHollow, small, stage);
        int grains = GeodeSurfaceRoughness.Append(shape, originalLargeHollow, small, stage);
        if (changed > 0 || grains > 0) return shape;
        capi.Logger.Warning("[Geode Craft] No cut faces found for surface finish on " + location);
        return null;
    }

    private static int ApplyFinish(Shape shape, bool originalLargeHollow, bool small, GeodeSurfaceStage stage)
    {
        int changed = 0;
        // The small rims originally sample just 1-3 pixels in the corner
        // of a 16px texture. Map the first three finishes across the whole
        // cut plane so abrasion remains legible even on a small specimen.
        // Leave the already approved polished finish exactly as it was.
        double min = small ? 6 : 2;
        double span = 16 - 2 * min;
        foreach (var root in shape.Elements) Apply(root, 0, 0);

        void Apply(ShapeElement element, double parentX, double parentZ)
        {
            if (element.From is not { Length: >= 3 } from || element.To is not { Length: >= 3 } to) return;
            double x = parentX + from[0];
            double z = parentZ + from[2];
            if (IsCutFace(element.Name, originalLargeHollow))
            {
                var face = element.FacesResolved?[BlockFacing.UP.Index];
                if (face != null && face.Enabled && face.Texture is ("geodeouter" or "crystalcolorsolid"))
                {
                    string material = face.Texture;
                    string code = "finish-" + (int)stage + "-" + material;
                    if (shape.TextureSizes.TryGetValue(material, out var dims))
                        shape.TextureSizes[code] = dims;
                    face.Texture = code;
                    if (stage == GeodeSurfaceStage.Polished)
                        face.ReflectiveMode = material == "crystalcolorsolid"
                            ? EnumReflectiveMode.Medium : EnumReflectiveMode.Weak;
                    else
                    {
                        // Child element positions are relative to their parent's
                        // origin. The original large hollow rim uses nested boxes.
                        float U(double p) => (float)(Math.Clamp((p - min) / span, 0, 1) * shape.TextureWidth);
                        float V(double p) => (float)(Math.Clamp((p - min) / span, 0, 1) * shape.TextureHeight);
                        face.Uv = new[] { U(x), V(z), U(parentX + to[0]), V(parentZ + to[2]) };
                        face.Rotation = 0;
                    }
                    changed++;
                }
            }
            if (element.Children != null)
                foreach (var child in element.Children) Apply(child, x, z);
        }
        return changed;
    }

    public static bool IsCutFace(string? name, bool originalLargeHollow)
    {
        if (originalLargeHollow)
            return name is "North" or "North2" or "North4" or "North5"
                or "South" or "South2" or "South4" or "South5"
                or "West" or "West2" or "East" or "East2";
        return name is "north" or "south" or "west" or "east" or
            "rim-north" or "rim-south" or "rim-west" or "rim-east" or "mineral-core" or
            "rim-north-corner-west" or "rim-north-corner-east" or
            "rim-south-corner-west" or "rim-south-corner-east";
    }
}
