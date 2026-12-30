using System;

namespace geodecraft.src;

// A single continuous phase drives the platter (2:1 gearing) and crank.
// Sampling is analytical, so opaque and shadow passes cannot advance it twice.
public sealed class FinishingDriveMotion
{
    public const int AccelerationMs = 450;
    public const int CoastMs = 650;
    public const double CrankDegreesPerMs = 0.27; // 45 rpm; platter 90 rpm
    private long started;
    private double angle, initialSpeed, targetSpeed;
    private int duration = AccelerationMs;
    public bool Running => targetSpeed > 0;

    public (double angle, double speed) Sample(long now)
    {
        double elapsed = Math.Max(0, now - started);
        double ramp = Math.Min(elapsed, duration);
        double acceleration = (targetSpeed - initialSpeed) / duration;
        double phase = angle + initialSpeed * ramp + 0.5 * acceleration * ramp * ramp
            + Math.Max(0, elapsed - duration) * targetSpeed;
        return (phase % 360, initialSpeed + acceleration * ramp);
    }

    public void SetRunning(bool running, long now)
    {
        if (running == Running) return;
        (angle, initialSpeed) = Sample(now);
        targetSpeed = running ? CrankDegreesPerMs : 0;
        duration = running ? AccelerationMs : CoastMs;
        started = now;
    }
}