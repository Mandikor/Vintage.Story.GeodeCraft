using System;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;

namespace geodecraft.src;

public enum GeodeSurfaceStage
{
    Untreated = 0,
    CoarseGround = 1,
    MediumGround = 2,
    FineGround = 3,
    Polished = 4
}

// Material/block IDs remain unchanged; each individual half carries its own
// completed stage and fractional work toward the next stage.
public readonly record struct GeodeFinishProgress(GeodeSurfaceStage Stage, double Progress)
{
    public const string StageAttribute = "geodecraftSurfaceStage";
    public const string ProgressAttribute = "geodecraftSurfaceProgress";

    public static GeodeFinishProgress Read(ItemStack? stack)
    {
        // Vanilla /giveblock deserializes JSON integers as LongAttribute,
        // whereas normal processing and existing saves use IntAttribute.
        // Accept both without changing the saved format or truncating invalid values.
        long raw = stack?.Attributes[StageAttribute] switch
        {
            IntAttribute value => value.value,
            LongAttribute value => value.value,
            _ => 0
        };
        var stage = raw is >= 0 and <= 4 ? (GeodeSurfaceStage)raw : GeodeSurfaceStage.Untreated;
        double fraction = stack?.Attributes.GetDouble(ProgressAttribute) ?? 0;
        fraction = double.IsFinite(fraction) ? Math.Clamp(fraction, 0, 0.999999999) : 0;
        return new(stage, stage == GeodeSurfaceStage.Polished ? 0 : fraction);
    }

    public bool HasWork => Stage != GeodeSurfaceStage.Untreated || Progress > 0;

    public string? RequiredGrade => Stage switch
    {
        GeodeSurfaceStage.Untreated => "sand",
        GeodeSurfaceStage.CoarseGround => "quartz",
        GeodeSurfaceStage.MediumGround => "flint",
        GeodeSurfaceStage.FineGround => "polish",
        _ => null
    };

    public int Percent => Math.Clamp((int)Math.Floor(Progress * 100), 0, 99);

    public static bool CanWork(ItemStack? stack, string? grade) =>
        stack?.Block is BlockGeodeHalf && grade is "sand" or "quartz" or "flint" or "polish" &&
        Read(stack).RequiredGrade == grade;

    // Initial gameplay balance, not a physical hardness measurement.
    // Reuse the established host-rock resistance categories, with larger
    // and solid cut surfaces requiring more work. Finer passes are shorter.
    public static double RequiredSeconds(ItemStack stack, GeodeSurfaceStage stage)
    {
        var variant = stack.Block.Variant;
        double size = variant["size"] == "large" ? 25 : 12;
        double filling = variant["filling"] == "solid" ? 1.25 : 1;
        double rock = 0.8 + 0.2 * (GeodeWorkProgress.Resistance(variant["rock"]) - 1);
        double pass = stage switch
        {
            GeodeSurfaceStage.Untreated => 1,
            GeodeSurfaceStage.CoarseGround => 0.8,
            GeodeSurfaceStage.MediumGround => 0.65,
            GeodeSurfaceStage.FineGround => 0.75,
            _ => 0
        };
        return size * filling * rock * pass;
    }

    public static bool Advance(ItemStack? stack, string? grade, double wetSeconds)
    {
        if (!CanWork(stack, grade) || !double.IsFinite(wetSeconds) || wetSeconds <= 0) return false;
        var before = Read(stack);
        double duration = RequiredSeconds(stack!, before.Stage);
        double fraction = before.Progress + wetSeconds / duration;
        // Never skip or spill work into a different abrasive grade.
        var after = fraction >= 1 - 1e-9
            ? new GeodeFinishProgress(before.Stage + 1, 0)
            : new GeodeFinishProgress(before.Stage, fraction);
        after.Store(stack!);
        return true;
    }

    public void Store(ItemStack stack)
    {
        stack.Attributes.SetInt(StageAttribute, (int)Stage);
        stack.Attributes.SetDouble(ProgressAttribute, Progress);
    }

    public static void AppendInfo(StringBuilder dsc, ItemStack? stack, string? mountedGrade = null)
    {
        if (stack?.Block is not BlockGeodeHalf) return;
        var state = Read(stack);
        dsc.AppendLine(Lang.Get("geodecraft:surface-stage", Lang.Get("geodecraft:surface-state-" + (int)state.Stage)));
        string? grade = state.RequiredGrade;
        // Show an explicitly completed pass at 100% while its abrasive remains mounted,
        // even though the stored progress already belongs to the next pass.
        int mountedStage = mountedGrade switch
        {
            "sand" => 0,
            "quartz" => 1,
            "flint" => 2,
            "polish" => 3,
            _ => -1
        };
        if (mountedStage >= 0 && mountedStage < (int)state.Stage)
            dsc.AppendLine(Lang.Get("geodecraft:surface-completed-colored",
                Lang.Get("geodecraft:surface-grade-" + mountedGrade), 100, FinishingTooltipColor.ForPercent(100)));
        if (grade == null) return;
        var gradeName = Lang.Get("geodecraft:surface-grade-" + grade);
        dsc.AppendLine(mountedGrade == null
            ? Lang.Get("geodecraft:surface-progress", gradeName, state.Percent)
            : Lang.Get("geodecraft:surface-progress-colored", gradeName, state.Percent, FinishingTooltipColor.ForPercent(state.Percent)));
        if (mountedGrade != null && mountedGrade != grade)
            dsc.AppendLine(Lang.Get("geodecraft:surface-wrong-pad", Lang.Get("geodecraft:surface-grade-" + grade)));
    }
}