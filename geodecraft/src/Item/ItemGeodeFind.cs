using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;

namespace geodecraft.src
{
    public sealed class ItemGeodeFind : Item
    {
        public override string GetHeldItemName(ItemStack itemStack) =>
            Lang.Get("geodecraft:find-" + Variant["kind"], Lang.Get("geodecraft:mineral-" + Variant["type"]));
    }
}
