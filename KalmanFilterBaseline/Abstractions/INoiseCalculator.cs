using BaselineBuilderNew.Data.ResultObjects;

namespace BaselineBuilderNew.KalmanFilterBaseline.Abstractions
{
    internal interface INoiseCalculator
    {
        /// <summary>
        /// Finds the flights where each parameter varies, and fits its R and Qc together using only those flights.
        /// </summary>
        Task<NoiseResult> CalculateNoise();
    }
}
