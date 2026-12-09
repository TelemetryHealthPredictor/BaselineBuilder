using BaselineBuilderNew.Config;
using StatsLib;

namespace BaselineBuilderNew.State.Model
{
    /// <summary>
    /// A TDigest saved with <see cref="TDigest.Serialize"/> and loaded back with <c>new TDigest(byte[])</c>.
    /// Used for the ‖z‖² cut-off, the d² ladder and the cusumRaw ladder.
    /// </summary>
    internal sealed record DigestState(byte[] Serialized)
    {
        /// <summary>No flights yet: the state of the first build.</summary>
        public static DigestState Empty()
        {
            return new DigestState(BaselineConstants.CreateDigest().Serialize());
        }
    }
}
