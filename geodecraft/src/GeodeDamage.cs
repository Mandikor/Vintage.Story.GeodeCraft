using System;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    // Missing attributes in existing saves mean no careless damage.
    public readonly record struct GeodeDamage(int UpperStrike, int LowerStrike)
    {
        private const string Upper = "geodecraftDamageUpper";
        private const string Lower = "geodecraftDamageLower";
        public int Count => (UpperStrike > 0 ? 1 : 0) + (LowerStrike > 0 ? 1 : 0);
        public int IntactHalves(int naturalHalves) => Math.Min(Math.Clamp(naturalHalves, 1, 2), 2 - Count);
        public int ExtraFragments(int size) => Count * (size == 1 ? 1 : 2);
        public int ExtraCrystals(GeodeFilling filling) => filling == GeodeFilling.Hollow ? Count : 0;

        public static GeodeDamage Read(ItemStack? stack) => new(
            Math.Clamp(stack?.Attributes.GetInt(Upper) ?? 0, 0, 24),
            Math.Clamp(stack?.Attributes.GetInt(Lower) ?? 0, 0, 24));

        public static void Add(ItemStack stack, int strike, Random random)
        {
            var current = Read(stack);
            if (strike <= 0 || current.Count == 2) return;
            bool upper = current.LowerStrike > 0 || (current.UpperStrike == 0 && random.Next(2) == 0);
            stack.Attributes.SetInt(upper ? Upper : Lower, strike);
        }
    }
}
