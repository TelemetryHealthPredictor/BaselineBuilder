using BaselineBuilderNew.Data;

namespace BaselineBuilderNew.Output.Abstractions
{
    internal interface IProfileWriter
    {
        /// <summary>Overwrites the 7 profile CSVs.</summary>
        void Write(BaselineProfile profile);
    }
}
