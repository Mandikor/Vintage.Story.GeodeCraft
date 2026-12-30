using Vintagestory.API.Common;

namespace geodecraft.src
{
    public class BlockGeodeWorktableMounted : BlockGeodeWorktableBase
    {
        protected override string ComponentCode => "geodeworktableclamps";
        protected override string NextStageCode => "geodeworktableassembled";
    }
}
