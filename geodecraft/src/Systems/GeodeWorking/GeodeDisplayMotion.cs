using System;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace geodecraft.src;

// The reference cradle and specimen are assembled at 45 degrees. The same
// hinge transform is used for both, and for the polished-surface particles.
public static class GeodeDisplayMotion
{
    public const int DefaultAngle = 45;
    public const int AngleStep = 15;
    public static int Normalize(int angle) => angle >= 0 && angle <= 90 && angle % AngleStep == 0 ? angle : DefaultAngle;
    public static int Next(int angle) => (Normalize(angle) + AngleStep) % 105;

    public static Vec3f Pivot(bool small) => new(.5f, (small ? 13.3f : 16.4f) / 16f, (small ? 7.8f : 6.7f) / 16f);
    public static float Delta(int angle) => (DefaultAngle - Normalize(angle)) * MathF.PI / 180f;
    private static float CutHeight(bool small) => GeodeFinishingMotion.HalfHeight(small);
    private static float TargetY(bool small) => (small ? 13.2f : 19.3f) / 16f;
    private static float TargetZ(bool small) => (small ? 7.8f : 7f) / 16f;

    public static void TransformCradle(MeshData mesh, bool small, int angle, float yaw)
    {
        mesh.Rotate(Pivot(small), Delta(angle), 0, 0);
        mesh.Rotate(0, yaw, 0);
    }

    public static void TransformSpecimen(MeshData mesh, bool small, int angle, float yaw)
    {
        float height = CutHeight(small);
        mesh.Rotate(new Vec3f(.5f, height, .5f), -MathF.PI / 4f, 0, 0);
        mesh.Translate(0, TargetY(small) - height, TargetZ(small) - .5f);
        TransformCradle(mesh, small, angle, yaw);
    }

    public static Vec3d TransformPoint(Vec3d p, bool small, int angle, float yaw)
    {
        const double tilt = -Math.PI / 4;
        double dy=p.Y-CutHeight(small), dz=p.Z-.5, x=p.X-.5;
        double y=TargetY(small)+Math.Cos(tilt)*dy-Math.Sin(tilt)*dz;
        double z=TargetZ(small)+Math.Sin(tilt)*dy+Math.Cos(tilt)*dz;
        var pivot=Pivot(small);
        dy=y-pivot.Y; dz=z-pivot.Z;
        double d=Delta(angle);
        y=pivot.Y+Math.Cos(d)*dy-Math.Sin(d)*dz;
        z=pivot.Z+Math.Sin(d)*dy+Math.Cos(d)*dz-.5;
        return new Vec3d(.5+Math.Cos(yaw)*x+Math.Sin(yaw)*z,y,.5-Math.Sin(yaw)*x+Math.Cos(yaw)*z);
    }

    // Conservative model-space bounds, one entry per hinge step; derived from
    // both holder shapes and both mineral fillings, with cut-relief clearance.
    // The wooden pedestal's existing collision boxes are handled separately.
    private static readonly float[,] SmallBounds = {
        {4.9f,14.6f,10.8f},{4.9f,14.2f,10.8f},{5.2f,14.6f,10.8f},
        {5.2f,15f,10.8f},{5.2f,15.4f,10.8f},{5.2f,15.6f,10.8f},{5.2f,15.7f,10.8f}
    };
    private static readonly float[,] LargeBounds = {
        {.8f,18.7f,15.4f},{1f,20.7f,15.7f},{1.5f,22.6f,15.4f},
        {2.3f,24f,14.5f},{2.8f,24.9f,13.9f},{3.5f,25.3f,12.8f},{4.4f,25.1f,12.3f}
    };
    private static readonly float[,] EmptyBounds = {
        {1.1f,17.7f,10.4f},{1.3f,17f,10.9f},{1.9f,17f,11.7f},
        {2.8f,17f,12.1f},{3.5f,17f,12.3f},{4.3f,18.3f,12.1f},{5.4f,19.5f,12f}
    };
    public static Cuboidf HolderBounds(bool hasHalf, bool small, int angle)
    {
        int i=Normalize(angle)/AngleStep;
        var b=!hasHalf?EmptyBounds:small?SmallBounds:LargeBounds;
        float x = !hasHalf ? .9f : small ? 4.7f : .6f;
        return new Cuboidf(x/16,10.55f/16,b[i,0]/16,(16-x)/16,b[i,1]/16,b[i,2]/16);
    }
}
