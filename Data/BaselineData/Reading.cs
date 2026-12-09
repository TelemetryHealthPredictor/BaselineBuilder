namespace BaselineBuilderNew.Data.BaselineData
{
    /// <summary>One value of one parameter.</summary>
    internal readonly record struct Reading(double Value, ulong TimestampMs);
}
