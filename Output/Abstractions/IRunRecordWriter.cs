namespace BaselineBuilderNew.Output.Abstractions
{
    internal interface IRunRecordWriter
    {
        /// <summary>Writes State\Runs\run-&lt;version&gt;.json.</summary>
        Task WriteAsync(RunRecord record, CancellationToken ct);
    }
}
