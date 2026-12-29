namespace BaselineBuilderNew.Output.Abstractions
{
    internal interface IRunRecordWriter
    {
        Task WriteAsync(RunRecord record, CancellationToken ct);
    }
}
