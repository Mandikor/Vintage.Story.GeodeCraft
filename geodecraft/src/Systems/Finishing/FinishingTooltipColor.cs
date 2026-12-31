using System;

namespace geodecraft.src;

// A single readable red-yellow-green scale for values where higher is better.
public static class FinishingTooltipColor
{
    public static string ForPercent(int percent)
    {
        int p = Math.Clamp(percent, 0, 100);
        int red = p <= 50 ? 255 : 255 - (170 * (p - 50) + 25) / 50;
        int green = p >= 50 ? 255 : 85 + (170 * p + 25) / 50;
        return $"#{red:X2}{green:X2}55";
    }
}
