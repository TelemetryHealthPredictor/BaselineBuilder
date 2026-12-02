namespace BaselineBuilderNew.Data.ResultObjects
{
    /// <summary>
    /// Which parameters vary in each flight. A parameter's R, Qc, k, h and covariances only use the flights
    /// where it varies, so flights where it never changes don't make it look more stable than it really is.
    /// </summary>
    internal class VaryingParameters
    {
        // Keyed by flight ID. Each array is in parameter order.
        private readonly Dictionary<string, bool[]> _isVaryingByFlight;

        public VaryingParameters(Dictionary<string, bool[]> isVaryingByFlight)
        {
            _isVaryingByFlight = isVaryingByFlight;
        }

        /// <returns>Whether each parameter varies in the flight, in parameter order.</returns>
        public bool[] InFlight(string flightId)
        {
            return _isVaryingByFlight.TryGetValue(flightId, out bool[]? isVarying)
                ? isVarying
                : throw new KeyNotFoundException($"Flight {flightId} wasn't used to calculate R and Qc.");
        }
    }
}
