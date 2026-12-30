using System;
using System.Collections.Generic;
using Vintagestory.API.Common;

namespace geodecraft.src
{
    /// <summary>Natural contents are fixed at the first valid strike, not rerolled at opening.</summary>
    public static class GeodeYield
    {
        private const string Version = "geodecraftYieldVersion";
        private const string Quality = "geodecraftNaturalQuality";
        private const string Halves = "geodecraftPotentialHalves";
        private const string Fragments = "geodecraftPotentialFragments";
        private const string Crystals = "geodecraftPotentialCrystals";
        private const string Clusters = "geodecraftPotentialClusters";

        public static void Ensure(ItemStack stack, int size, Random random)
        {
            var filling = GeodeInterior.Ensure(stack, size, random);
            if (stack.Attributes.GetInt(Version) == 1) return;
            var a = stack.Attributes;
            int roll = random.Next(100);
            int quality = roll < 25 ? 0 : roll < 75 ? 1 : 2;
            int halves = random.NextDouble() < (quality == 0 ? 0.45 : quality == 1 ? 0.75 : 0.95) ? 2 : 1;
            int fragments = 0, crystals = 0, clusters = 0;
            if (filling == GeodeFilling.Solid)
            {
                int min = size == 1 ? 1 : 2, max = size == 1 ? 3 : 5;
                fragments = Math.Min(max, random.Next(min, max + 1) + (2 - halves));
            }
            else
            {
                int max = size == 1 ? 2 : 3;
                int loose = Math.Min(max, random.Next(max + 1) + (2 - halves));
                if (size == 2 && quality == 2 && loose > 0 && random.NextDouble() < 0.65)
                {
                    clusters = 1;
                    loose--;
                }
                for (int i = 0; i < loose; i++)
                {
                    if (random.NextDouble() < (quality == 0 ? 0.35 : 0.7)) crystals++;
                    else fragments++;
                }
            }
            a.SetInt(Quality, quality);
            a.SetInt(Halves, halves);
            a.SetInt(Fragments, fragments);
            a.SetInt(Crystals, crystals);
            a.SetInt(Clusters, clusters);
            a.SetInt(Version, 1);
        }

        public static Block? HalfBlock(IWorldAccessor world, ItemStack stack)
        {
            int size = BlockEntityGeodeWorktable.GetGeodeSize(stack);
            string? rock = stack.Block?.Variant?["rock"], mineral = stack.Block?.Variant?["type"];
            var filling = GeodeInterior.Read(stack);
            if (size == 0 || rock == null || mineral == null || filling == GeodeFilling.Unknown) return null;
            var block = world.GetBlock(new AssetLocation("geodecraft", $"geodehalf-{(size == 1 ? "small" : "large")}-{(filling == GeodeFilling.Solid ? "solid" : "hollow")}-{rock}-{mineral}"));
            return block is BlockGeodeHalf ? block : null;
        }

        public static List<ItemStack>? Resolve(IWorldAccessor world, ItemStack stack)
        {
            if (stack.Attributes.GetInt(Version) != 1) return null;
            var half = HalfBlock(world, stack);
            string? mineral = stack.Block?.Variant?["type"];
            if (half == null || mineral == null) return null;
            var a = stack.Attributes;
            var results = new List<ItemStack>();
            var damage = GeodeDamage.Read(stack);
            int halves = damage.IntactHalves(a.GetInt(Halves));
            for (int i = 0; i < halves; i++) results.Add(new ItemStack(half, 1));
            int size = BlockEntityGeodeWorktable.GetGeodeSize(stack);
            int extraFragments = damage.ExtraFragments(size);
            int extraCrystals = damage.ExtraCrystals(GeodeInterior.Read(stack));
            if (!Add("fragment", a.GetInt(Fragments) + extraFragments) ||
                !Add("crystal", a.GetInt(Crystals) + extraCrystals) ||
                !Add("cluster", a.GetInt(Clusters))) return null;
            return results;

            bool Add(string kind, int count)
            {
                if (count <= 0) return true;
                var item = world.GetItem(new AssetLocation("geodecraft", $"geodefind-{kind}-{mineral}"));
                if (item is not ItemGeodeFind) return false;
                results.Add(new ItemStack(item, Math.Min(item.MaxStackSize, count)));
                return true;
            }
        }
    }
}
