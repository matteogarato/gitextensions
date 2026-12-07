namespace GitExtUtils;

public sealed class StreamReaderFacade(StreamReader streamReader) : IStreamReader
{
    private readonly StreamReader _streamReader = streamReader;

    public bool EndOfStream
    {
        get => _streamReader.EndOfStream;
    }

    public ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken)
    {
        return _streamReader.ReadAsync(buffer, cancellationToken);
    }
}
