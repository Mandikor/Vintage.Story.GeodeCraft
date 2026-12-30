using System;

namespace geodecraft.src
{
    // At the end of scoring the platter has returned to its home position.
    // The opposed jaws therefore allow opening only towards the table's
    // front or rear, not along the jaw axis or a diagonal.
    public static class GeodeOpeningLayout
    {
        public const double SmallJawTravel = 4.0;

        public static double SmallJawReleaseOffset(int openingStep, int totalSteps)
        {
            // Release early, so the shell has room before the lid opens fully.
            int releaseSteps = Math.Max(1, totalSteps / 2);
            return SmallJawTravel * Math.Clamp(openingStep / (double)releaseSteps, 0, 1);
        }

        public static float Facing(string? side, double dx, double dz)
        {
            float front = side switch
            {
                "east" => 0,
                "south" => 90,
                "west" => 180,
                _ => -90
            };
            if (!double.IsFinite(dx) || !double.IsFinite(dz)) return front;
            double radians = front * Math.PI / 180;
            double projection = dx * Math.Cos(radians) + dz * Math.Sin(radians);
            // At either jaw side, choose the table's front deterministically.
            return projection < -0.000001 ? front + 180 : front;
        }

        public static float SnapAngle(string? side, float facing)
        {
            double radians = facing * Math.PI / 180;
            return Facing(side, Math.Cos(radians), Math.Sin(radians));
        }
    }
}
