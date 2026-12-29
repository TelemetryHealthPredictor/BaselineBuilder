using BaselineBuilderNew.Config.Settings;
using BaselineBuilderNew.Data;
using BaselineBuilderNew.IO.Files;
using BaselineBuilderNew.Output.Abstractions;
using MathNet.Numerics.LinearAlgebra;
using Microsoft.Extensions.Options;
using ThpUtils;

namespace BaselineBuilderNew.Output
{
    internal sealed class ProfileCsvWriter : IProfileWriter
    {
        private readonly BaselineSettings _settings;

        public ProfileCsvWriter(IOptions<BaselineSettings> options)
        {
            _settings = options.Value;
        }

        public void Write(BaselineProfile profile)
        {
            AtomicFile.Write(PathOf(_settings.NameForQc), path => CSVWriter.WriteVector(path, profile.Qc.QcVector));
            AtomicFile.Write(PathOf(_settings.NameForR0), path =>
                CSVWriter.WriteMatrix(path, Matrix<double>.Build.DiagonalOfDiagonalVector(profile.R0.R0DiagonalVector)));
            AtomicFile.Write(PathOf(_settings.NameForCov), path => CSVWriter.WriteMatrix(path, profile.Covariance.MDCovarianceMatrix));
            AtomicFile.Write(PathOf(_settings.NameForCusumSlacks), path => CSVWriter.WriteDoubles(path, profile.Slacks.Slacks));
            AtomicFile.Write(PathOf(_settings.NameForMDThresholds), path => CSVWriter.WriteDoubles(path, profile.MdThresholds.Thresholds));
            AtomicFile.Write(PathOf(_settings.NameForCusumThresholds), path =>
                CSVWriter.WriteDoubles(path, profile.CusumThresholds.ThresholdsForCusums));
            AtomicFile.Write(PathOf(_settings.NameForCusumRawThresholds), path =>
                CSVWriter.WriteDoubles(path, profile.CusumRawThresholds.Thresholds));
        }

        private string PathOf(string fileName)
        {
            return Path.Combine(_settings.BaselineFolderPath, fileName);
        }
    }
}
