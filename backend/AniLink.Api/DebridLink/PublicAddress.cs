using System.Net;
using System.Net.Sockets;

namespace AniLink.Api.DebridLink;

// The public IPv4 address of this server, sent with a new link so that Debrid-Link picks a download server for it
public sealed class PublicAddress(IHttpClientFactory httpClients, ILogger<PublicAddress> logger)
{
    public const string Client = "PublicAddress";

    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private string? _address;
    private long _expiresAt;

    public async Task<string?> GetAsync(CancellationToken cancellationToken)
    {
        if (Environment.TickCount64 < _expiresAt) return _address;

        try
        {
            var text = (await httpClients.CreateClient(Client).GetStringAsync("https://api.ipify.org", cancellationToken)).Trim();

            // TryParse alone also takes short forms such as "1"
            _address = IPAddress.TryParse(text, out var address) && address.AddressFamily is AddressFamily.InterNetwork && address.ToString() == text ? text : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            _address = null;
        }

        if (_address is null) logger.LogWarning("The public IPv4 address is unknown, links are created without it");

        // A failure is kept as long as an address, so an outage does not delay every link
        _expiresAt = Environment.TickCount64 + (long)Lifetime.TotalMilliseconds;

        return _address;
    }
}