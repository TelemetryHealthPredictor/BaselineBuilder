using BaselineBuilderNew.Data;

namespace BaselineBuilderNew.Validation.Abstractions
{
    internal interface IProfileValidator
    {
        void Validate(BaselineProfile profile);
    }
}
