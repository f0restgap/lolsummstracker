using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace LoLSummTracker.Core.LiveClient;

/// <summary>
/// Trusts the game client's certificate by pinning Riot's published root certificate as a custom
/// chain anchor. Validation is never switched off, and never applies to a non-loopback host.
/// </summary>
/// <remarks>
/// The game serves a <c>CN=rclient</c> leaf <em>signed by</em> Riot's "LoL Game Engineering
/// Certificate Authority", which is not installed in the Windows trust store, so the platform reports
/// <see cref="SslPolicyErrors.RemoteCertificateChainErrors"/> with a single-element chain. Comparing
/// thumbprints against the pinned root therefore never matches. Building a chain with
/// <see cref="X509ChainTrustMode.CustomRootTrust"/> validates the signature against the pinned root,
/// which is both correct and still rejects unrelated certificates.
/// </remarks>
public sealed class RiotCertificatePin
{
    private const string ResourceName = "LoLSummTracker.Core.Resources.riotgames.pem";

    private readonly X509Certificate2 _pinned;

    public RiotCertificatePin(X509Certificate2 pinnedCertificate)
    {
        _pinned = pinnedCertificate;
    }

    public static RiotCertificatePin FromEmbeddedResource()
    {
        using var stream = typeof(RiotCertificatePin).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' is missing.");

        using var reader = new StreamReader(stream);
        var certificate = X509Certificate2.CreateFromPem(reader.ReadToEnd());
        return new RiotCertificatePin(certificate);
    }

    public string Thumbprint => _pinned.Thumbprint;

    public string Subject => _pinned.Subject;

    public bool IsTrusted(X509Certificate2? certificate, X509Chain? chain, SslPolicyErrors errors)
    {
        if (certificate is null)
        {
            return false;
        }

        if (errors == SslPolicyErrors.None)
        {
            return true;
        }

        return ChainsToPinnedRoot(certificate);
    }

    public bool ChainsToPinnedRoot(X509Certificate2 certificate)
    {
        using var validation = new X509Chain();
        validation.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        validation.ChainPolicy.CustomTrustStore.Add(_pinned);
        validation.ChainPolicy.ExtraStore.Add(_pinned);
        validation.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        validation.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;

        return validation.Build(certificate);
    }

    public static bool IsLoopbackHost(string? host) =>
        string.Equals(host, "127.0.0.1", StringComparison.Ordinal)
        || string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)
        || string.Equals(host, "::1", StringComparison.Ordinal);
}
