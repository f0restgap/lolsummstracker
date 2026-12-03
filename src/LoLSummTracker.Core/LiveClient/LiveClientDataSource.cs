using System.Net.Http;

namespace LoLSummTracker.Core.LiveClient;

/// <summary>
/// Reads <c>https://127.0.0.1:2999/liveclientdata/allgamedata</c>, the game client's official local
/// endpoint. Unreachable is the normal state outside a match, so failures surface as "no match".
/// </summary>
public sealed class LiveClientDataSource : IMatchDataSource, IDisposable
{
    public const string DefaultBaseAddress = "https://127.0.0.1:2999";
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(2);

    private readonly HttpClient _http;
    private readonly bool _ownsClient;

    public LiveClientDataSource(RiotCertificatePin pin, Uri? baseAddress = null, TimeSpan? timeout = null)
        : this(CreateHandler(pin), baseAddress, timeout)
    {
    }

    public LiveClientDataSource(HttpMessageHandler handler, Uri? baseAddress = null, TimeSpan? timeout = null, bool ownsHandler = true)
    {
        _ownsClient = ownsHandler;
        _http = new HttpClient(handler, disposeHandler: ownsHandler)
        {
            BaseAddress = baseAddress ?? new Uri(DefaultBaseAddress),
            Timeout = timeout ?? DefaultTimeout,
        };
    }

    public async Task<MatchSnapshot?> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _http.GetAsync("liveclientdata/allgamedata", cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                LastFailure = $"HTTP {(int)response.StatusCode} from the game client.";
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            var snapshot = LiveClientDataParser.TryParse(json);
            LastFailure = snapshot is null ? "The game client returned a payload that could not be parsed." : null;
            return snapshot;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            LastFailure = DescribeFailure(ex);
            return null;
        }
    }

    /// <summary>
    /// Why the last poll produced nothing, or <c>null</c> when it succeeded. Unreachable is normal
    /// outside a match, so this is for diagnostics rather than for decision making.
    /// </summary>
    public string? LastFailure { get; private set; }

    private static string DescribeFailure(Exception ex)
    {
        for (var inner = ex; inner is not null; inner = inner.InnerException!)
        {
            if (inner.Message.Contains("SSL", StringComparison.OrdinalIgnoreCase)
                || inner.Message.Contains("certificate", StringComparison.OrdinalIgnoreCase))
            {
                return $"TLS validation failed: {inner.Message}";
            }

            if (inner.InnerException is null)
            {
                break;
            }
        }

        return ex is TaskCanceledException
            ? "The game client did not answer in time."
            : $"Could not reach the game client: {ex.Message}";
    }

    public void Dispose()
    {
        if (_ownsClient)
        {
            _http.Dispose();
        }
    }

    private static HttpMessageHandler CreateHandler(RiotCertificatePin pin)
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
            {
                var host = request?.RequestUri?.Host;
                return RiotCertificatePin.IsLoopbackHost(host) && pin.IsTrusted(certificate, chain, errors);
            },
        };

        return handler;
    }
}
