namespace BaselineBuilderNew.Data.ResultObjects
{
    internal class VaryingParameters
    {
        private readonly Dictionary<long, bool[]> _isVaryingByFlight;

        public VaryingParameters(Dictionary<long, bool[]> isVaryingByFlight)
        {
            _isVaryingByFlight = isVaryingByFlight;
        }

        public bool[] InFlight(long flightId)
        {
            return _isVaryingByFlight.TryGetValue(flightId, out bool[]? isVarying)
                ? isVarying
                : throw new KeyNotFoundException($"Flight {flightId} wasn't used to calculate R and Qc.");
        }
    }
}
