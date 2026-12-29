using BaselineBuilderNew.Data;

namespace BaselineBuilderNew.Output.Abstractions
{
    internal interface IProfileWriter
    {
        void Write(BaselineProfile profile);
    }
}
