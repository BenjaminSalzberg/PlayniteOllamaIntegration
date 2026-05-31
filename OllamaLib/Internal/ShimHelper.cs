namespace OllamaLib.Internal
{
    internal static class ShimHelper
    {
#if NET8_0_OR_GREATER
        internal static Task<string> ReadStringAsync(HttpContent content, CancellationToken ct)
        {
            return content.ReadAsStringAsync(ct);
        }

        internal static Task<Stream> ReadStreamAsync(HttpContent content, CancellationToken ct)
        {
            return content.ReadAsStreamAsync(ct);
        }

        internal static Task<string?> ReadLineAsync(StreamReader reader, CancellationToken ct)
        {
            return reader.ReadLineAsync(ct).AsTask();
        }
#else
        internal static Task<string> ReadStringAsync(HttpContent content, CancellationToken ct)
            => content.ReadAsStringAsync();
        internal static Task<Stream> ReadStreamAsync(HttpContent content, CancellationToken ct)
            => content.ReadAsStreamAsync();
        internal static Task<string?> ReadLineAsync(StreamReader reader, CancellationToken ct)
            => reader.ReadLineAsync();
#endif

    }
}
