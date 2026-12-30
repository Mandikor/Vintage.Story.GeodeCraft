using System;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    public enum GeodeFilling
    {
        Unknown = 0,
        Solid = 1,
        Hollow = 2
    }

    /// <summary>
    /// The interior is revealed acoustically and remains stable for subsequent
    /// processing. Final splitting must use this same persisted classification.
    /// </summary>
    public static class GeodeInterior
    {
        public const string Attribute = "geodecraftInterior";

        public static GeodeFilling Read(ItemStack stack) =>
            stack.Attributes.GetInt(Attribute) switch
            {
                1 => GeodeFilling.Solid,
                2 => GeodeFilling.Hollow,
                _ => GeodeFilling.Unknown
            };

        // Initial gameplay probabilities, independently of shell resistance.
        public static GeodeFilling FromRoll(int size, double roll) =>
            roll < (size == 1 ? 0.05 : 0.50) ? GeodeFilling.Hollow : GeodeFilling.Solid;

        // Only call on the server when a specimen begins actual processing.
        public static GeodeFilling Ensure(ItemStack stack, int size, Random random)
        {
            var filling = Read(stack);
            if (filling != GeodeFilling.Unknown) return filling;
            filling = FromRoll(size, random.NextDouble());
            stack.Attributes.SetInt(Attribute, (int)filling);
            return filling;
        }
    }
}
