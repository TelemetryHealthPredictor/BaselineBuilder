using BaselineBuilderNew.Data;

namespace BaselineBuilderNew.Validation.Abstractions
{
    internal interface IProfileValidator
    {
        /// <summary>Throws when the profile mustn't be written.</summary>
        void Validate(BaselineProfile profile);
    }
}
