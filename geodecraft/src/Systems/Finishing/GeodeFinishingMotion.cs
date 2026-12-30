using System;

namespace geodecraft.src;

public static class GeodeFinishingMotion
{
    public const int DurationMs = 2000;
    public const float SurfaceY = 15.9f / 16f;
    public const float OpenPressureBottom = 22.9f / 16f;
    public static float HalfHeight(bool small) => (small ? 2f : 6f) / 16f;
    public static float PressureTravel(bool small) => OpenPressureBottom - SurfaceY - HalfHeight(small);

    private static float Smooth(float value)
    {
        float t = Math.Clamp(value, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    public static (float swing, float travel, float twist) Pose(float progress, bool small)
    {
        float swing = 180f * (1f - Smooth(progress / 0.45f));
        float pressing = Smooth((progress - 0.45f) / 0.55f);
        return (swing, PressureTravel(small) * pressing, (small ? 720f : 360f) * pressing);
    }
}
