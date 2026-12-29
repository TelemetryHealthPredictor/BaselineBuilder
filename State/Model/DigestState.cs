using BaselineBuilderNew.Config;
using StatsLib;

namespace BaselineBuilderNew.State.Model
{
    internal sealed record DigestState(byte[] Serialized)
    {
        public static DigestState Empty()
        {
            return new DigestState(BaselineConstants.CreateDigest().Serialize());
        }
    }
}
