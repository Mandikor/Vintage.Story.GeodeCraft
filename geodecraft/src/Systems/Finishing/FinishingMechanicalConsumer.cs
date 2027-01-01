using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.GameContent.Mechanics;

namespace geodecraft.src;

public sealed class FinishingMechanicalConsumer : BEBehaviorMPConsumer
{
    // Vanilla quern uses the default MPConsumer resistance (0.1).
    public const float QuernResistance = 0.1f;
    public FinishingMechanicalConsumer(BlockEntity entity) : base(entity) { }

    // The station's renderer draws the shaft. Never register a second mesh.
    protected override CompositeShape GetShape() => null!;
    public override CompositeShape Shape { get => null!; set { } }

    public override void Initialize(ICoreAPI api, JsonObject properties)
    {
        base.Initialize(api, properties);
        Resistance = QuernResistance;
    }

    public override float GetResistance() => QuernResistance;

    public bool TryConnectRear() => Block is BlockGeodeFinishingInput input && input.Rear is { } rear && tryConnect(rear);
}