namespace BaselineBuilderNew.Data.BaselineData
{
    /// <summary>One parameter's readings in one flight.</summary>
    internal sealed record FlightReadings(string FlightId, Reading[] Readings);
}
