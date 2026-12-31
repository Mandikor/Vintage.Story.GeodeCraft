using System;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace geodecraft.src;

// Store fractional wear on the individual pad, not on the table or its grade.
// A newly crafted stack has no wear attribute; only the mounted single sheet
// is changed by work. Fresh pads keep their native stack capacity of eight.
public static class GeodePadWear
{
    public const string WearAttribute = "geodecraftPadWear";

    public static double Read(ItemStack? pad)
    {
        double value = pad?.Attributes.GetDouble(WearAttribute) ?? 0;
        return double.IsFinite(value) ? Math.Clamp(value, 0, 1) : 1;
    }

    public static bool IsUsable(ItemStack? pad) =>
        BlockEntityGeodeFinishingTable.PadGrade(pad) != null && Read(pad) < 1;

    public static int RemainingPercent(ItemStack? pad) =>
        Math.Clamp((int)Math.Ceiling((1 - Read(pad)) * 100 - 1e-8), 0, 100);

    public static double WearPerSecond(string? grade, string? rock)
    {
        // Initial gameplay balance: coarser abrasives wear faster; a leather
        // polishing pad lasts longer. Harder rocks also take more seconds per
        // pass, so both resistance and working time increase total wear.
        double baseRate = grade switch
        {
            "sand" => 0.0045,
            "quartz" => 0.0040,
            "flint" => 0.0035,
            "polish" => 0.0025,
            _ => 0
        };
        double hardness = 0.7 + 0.2 * (GeodeWorkProgress.Resistance(rock) - 1);
        return baseRate * hardness;
    }

    // Advance the specimen and consume precisely the same active work time
    // on the pad. Neither can overrun completion, exhaustion or water supply.
    public static double Work(ItemStack? pad, ItemStack? half, double availableSeconds)
    {
        string? grade = BlockEntityGeodeFinishingTable.PadGrade(pad);
        if (!IsUsable(pad) || !GeodeFinishProgress.CanWork(half, grade) ||
            !double.IsFinite(availableSeconds) || availableSeconds <= 0 ||
            pad!.StackSize != 1) return 0;

        var progress = GeodeFinishProgress.Read(half);
        double stageRemaining = GeodeFinishProgress.RequiredSeconds(half!, progress.Stage) * (1 - progress.Progress);
        double rate = WearPerSecond(grade, half!.Block.Variant["rock"]);
        if (rate <= 0) return 0;
        double wear = Read(pad);
        double actual = Math.Min(availableSeconds, Math.Min(stageRemaining, (1 - wear) / rate));
        if (actual <= 0 || !GeodeFinishProgress.Advance(half, grade, actual)) return 0;
        double next = Math.Min(1, wear + actual * rate);
        if (next >= 1 - 1e-9) next = 1;
        pad.Attributes.SetDouble(WearAttribute, next);
        return actual;
    }

    public static void AppendInfo(StringBuilder dsc, ItemStack? pad)
    {
        if (BlockEntityGeodeFinishingTable.PadGrade(pad) == null) return;
        int percent = RemainingPercent(pad);
        dsc.AppendLine(Lang.Get("geodecraft:pad-remaining-colored", percent, FinishingTooltipColor.ForPercent(percent)));
        if (!IsUsable(pad)) dsc.AppendLine(Lang.Get("geodecraft:pad-exhausted"));
    }
}