using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using LoLSummTracker.Core.LiveClient;

namespace LoLSummTracker.Core.Tests.LiveClient;

public sealed class LiveClientDataSourceTests
{
    [Fact]
    public void EmbeddedRiotRootCertificateLoads()
    {
        var pin = RiotCertificatePin.FromEmbeddedResource();

        Assert.False(string.IsNullOrWhiteSpace(pin.Thumbprint));
        Assert.Contains("LoL Game Engineering Certificate Authority", pin.Subject);
    }

    [Fact]
    public void PinnedCertificateIsTrustedEvenWhenTheChainIsSelfSigned()
    {
        var (pin, authority) = CreatePinWithSyntheticAuthority();
        using var _ = authority;

        Assert.True(pin.IsTrusted(authority, chain: null, SslPolicyErrors.RemoteCertificateChainErrors));
    }

    /// <summary>
    /// The game serves a <c>CN=rclient</c> leaf signed by Riot's CA, not the CA itself. This is the
    /// regression test for the bug where thumbprint comparison rejected every real connection: trust
    /// must come from the chain, not from identity with the pinned certificate.
    /// </summary>
    [Fact]
    public void LeafSignedByThePinnedAuthorityIsTrusted()
    {
        var (pin, authority) = CreatePinWithSyntheticAuthority();
        using var __ = authority;
        using var leaf = CreateSignedBy("CN=rclient", authority, authority);

        Assert.True(pin.ChainsToPinnedRoot(leaf));
        Assert.True(pin.IsTrusted(leaf, chain: null, SslPolicyErrors.RemoteCertificateChainErrors));
    }

    [Fact]
    public void LeafSignedByAnotherAuthorityIsRejected()
    {
        var (pin, authority) = CreatePinWithSyntheticAuthority();
        using var __ = authority;
        var (_, impostor) = CreatePinWithSyntheticAuthority();
        using var ___ = impostor;
        using var leaf = CreateSignedBy("CN=rclient", impostor, impostor);

        Assert.False(pin.ChainsToPinnedRoot(leaf));
    }

    [Fact]
    public void UnrelatedCertificateIsRejected()
    {
        var (pin, authority) = CreatePinWithSyntheticAuthority();
        using var _ = authority;
        using var other = CreateSelfSigned("CN=not-riot");

        Assert.False(pin.ChainsToPinnedRoot(other));
        Assert.False(pin.IsTrusted(other, chain: null, SslPolicyErrors.RemoteCertificateChainErrors));
    }

    [Fact]
    public void RealRiotPinRejectsAForeignLeaf()
    {
        var pin = RiotCertificatePin.FromEmbeddedResource();
        using var foreign = CreateSelfSigned("CN=rclient");

        Assert.False(pin.ChainsToPinnedRoot(foreign));
    }

    [Fact]
    public void NullCertificateIsRejected()
    {
        var pin = RiotCertificatePin.FromEmbeddedResource();

        Assert.False(pin.IsTrusted(null, chain: null, SslPolicyErrors.RemoteCertificateNameMismatch));
    }

    [Theory]
    [InlineData("127.0.0.1", true)]
    [InlineData("localhost", true)]
    [InlineData("::1", true)]
    [InlineData("example.com", false)]
    [InlineData(null, false)]
    public void OnlyLoopbackHostsAreAllowed(string? host, bool expected)
    {
        Assert.Equal(expected, RiotCertificatePin.IsLoopbackHost(host));
    }

    [Fact]
    public async Task SuccessfulPayloadIsParsed()
    {
        const string json = """
        { "allPlayers": [ { "championName": "Annie", "team": "ORDER" } ],
          "gameData": { "gameMode": "CLASSIC", "mapNumber": 11, "gameTime": 5 } }
        """;

        using var source = CreateSource(new StubHandler(HttpStatusCode.OK, json));

        var snapshot = await source.GetSnapshotAsync();

        Assert.NotNull(snapshot);
        Assert.Single(snapshot!.Players);
        Assert.Equal(5d, snapshot.GameTime);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "")]
    [InlineData(HttpStatusCode.InternalServerError, "{}")]
    public async Task UnsuccessfulResponseMeansNoMatch(HttpStatusCode status, string body)
    {
        using var source = CreateSource(new StubHandler(status, body));

        Assert.Null(await source.GetSnapshotAsync());
        Assert.NotNull(source.LastFailure);
        Assert.Contains(((int)status).ToString(), source.LastFailure);
    }

    [Fact]
    public async Task TransportFailureMeansNoMatchInsteadOfThrowing()
    {
        using var source = CreateSource(new ThrowingHandler());

        Assert.Null(await source.GetSnapshotAsync());
        Assert.NotNull(source.LastFailure);
        Assert.Contains("connection refused", source.LastFailure);
    }

    [Fact]
    public async Task TlsFailureIsReportedAsAValidationProblem()
    {
        using var source = CreateSource(new ThrowingHandler(
            new HttpRequestException("The SSL connection could not be established")));

        Assert.Null(await source.GetSnapshotAsync());
        Assert.NotNull(source.LastFailure);
        Assert.StartsWith("TLS validation failed", source.LastFailure);
    }

    [Fact]
    public async Task UnparseablePayloadIsReportedAndSuccessClearsTheReason()
    {
        var handler = new SequenceHandler("not json at all", """{ "allPlayers": [], "gameData": {} }""");
        using var source = CreateSource(handler);

        Assert.Null(await source.GetSnapshotAsync());
        Assert.Contains("could not be parsed", source.LastFailure);

        Assert.NotNull(await source.GetSnapshotAsync());
        Assert.Null(source.LastFailure);
    }

    private static LiveClientDataSource CreateSource(HttpMessageHandler handler) =>
        new(handler, new Uri("https://127.0.0.1:2999"), ownsHandler: true);

    private static X509Certificate2 LoadPinned()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures", "riotgames.pem");
        return X509Certificate2.CreateFromPem(File.ReadAllText(path));
    }

    private static X509Certificate2 CreateSelfSigned(string subject)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-2), DateTimeOffset.UtcNow.AddDays(1));
    }

    /// <summary>
    /// Builds a throwaway authority with a private key and a pin that trusts only it, so chain
    /// validation can be exercised without Riot's (unavailable) signing key.
    /// </summary>
    private static (RiotCertificatePin Pin, X509Certificate2 Authority) CreatePinWithSyntheticAuthority()
    {
        var authority = CreateSelfSigned("CN=synthetic authority");
        return (new RiotCertificatePin(authority), authority);
    }

    private static X509Certificate2 CreateSignedBy(string subject, X509Certificate2 issuer, X509Certificate2 authorityForExtensions)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));

        var serial = new byte[8];
        RandomNumberGenerator.Fill(serial);

        // The leaf must not outlive the authority that signs it.
        using var signed = request.Create(
            issuer,
            DateTimeOffset.UtcNow.AddDays(-1),
            DateTimeOffset.UtcNow.AddHours(12),
            serial);

        return signed.CopyWithPrivateKey(key);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body;

        public StubHandler(HttpStatusCode status, string body)
        {
            _status = status;
            _body = body;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        private readonly Exception _exception;

        public ThrowingHandler(Exception? exception = null)
        {
            _exception = exception ?? new HttpRequestException("connection refused");
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw _exception;
    }

    private sealed class SequenceHandler : HttpMessageHandler
    {
        private readonly Queue<string> _bodies;

        public SequenceHandler(params string[] bodies)
        {
            _bodies = new Queue<string>(bodies);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_bodies.Count > 0 ? _bodies.Dequeue() : "{}"),
            });
    }
}
