using System;

namespace geodecraft.src
{
    // Gameplay splitting resistance, not a mineral's Mohs scratch-hardness.
    // Unknown host rocks from optional geology mods use the medium profile.
    public readonly record struct GeodeWorkProgress(int Positions, int HitsPerPosition, int Strikes)
    {
        public const string StrikeAttribute = "geodecraftStrikes";
        public const int ImpactDelayMs = 600;
        public const int StrikeDurationMs = 1200;
        public int Total => Positions * HitsPerPosition;
        public int CompletedPositions => Positions == 0 ? 0 : Strikes / HitsPerPosition;
        public int HitsAtPosition => Positions == 0 ? 0 : Strikes % HitsPerPosition;
        public bool Complete => Total > 0 && Strikes >= Total;
        public int RotationIndex => Total == 0 ? 0 : Strikes % Total;
        public float TurnStepDegrees => Total == 0 ? 0 : 360f / Total;
        public float Angle => RotationIndex * TurnStepDegrees;

        public static int Resistance(string? rock) => rock?.ToLowerInvariant() switch
        {
            "chalk" or "claystone" or "shale" or "halite" or "tuff" or "scoria" => 1,
            "limestone" or "sandstone" or "conglomerate" or "phyllite" or "slate" or
            "bauxite" or "travertine" or "whitemarble" or "redmarble" or "greenmarble" or "obsidian" => 2,
            "andesite" or "basalt" or "kimberlite" or "suevite" => 3,
            "chert" or "granite" or "peridotite" => 4,
            _ => 2
        };

        public static GeodeWorkProgress From(int size, string? rock, int savedStrikes)
        {
            int positions = size == 1 ? 4 : size == 2 ? 6 : 0;
            int hits = Resistance(rock);
            return new GeodeWorkProgress(positions, hits, Math.Clamp(savedStrikes, 0, positions * hits));
        }

        public GeodeWorkProgress Advance() => this with { Strikes = Math.Min( Total, Strikes + 1) };
    }
}
