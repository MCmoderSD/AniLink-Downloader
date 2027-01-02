using System.Net;
using System.Net.Sockets;
using AniLink.Api.Helpers;
using DebridLinkSharp;
using DebridLinkSharp.Models.Downloader;

namespace AniLink.Api.DebridLink;

public sealed class DebridLinkService(DebridLinkClient client, IHttpClientFactory httpClients, DebridLinkOptions options, ILogger<DebridLinkService> logger)
{
    public const string FileClient = "DebridLinkFiles";
    public const string AddressClient = "PublicAddress";

    private long _nextRequestAt;

    public async Task<DownloaderLink> AddAsync(string url, CancellationToken cancellationToken)
    {
        var ip = await GetPublicAddressAsync(cancellationToken);

        var wait = _nextRequestAt - Environment.TickCount64;
        if (wait > 0) await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken);

        _nextRequestAt = Environment.TickCount64 + options.RequestDelayMs;

        var links = await client.Downloader.AddAsync(url, ip: ip, cancellationToken: cancellationToken);

        switch (links.Count)
        {
            case > 1:
                throw new InvalidOperationException("This link is a folder with several files. Paste the links of the single files instead.");
            case 0:
                throw new InvalidOperationException("Debrid-Link answered without a file.");
        }

        var link = links[0];

        if (link.Expired) throw new IOException("Debrid-Link marked the link as expired right away.");
        if (link.IsProcessing) throw new IOException("Debrid-Link is still preparing the file.");
        if (string.IsNullOrWhiteSpace(link.DownloadUrl)) throw new InvalidOperationException("Debrid-Link answered without a download URL.");

        logger.LogInformation("Debrid-Link resolved {Name} ({Size} bytes) from {Host}", LogSafe.OneLine(link.Name), link.Size, link.Host);

        return link;
    }

    private async Task<string?> GetPublicAddressAsync(CancellationToken cancellationToken)
    {
        try
        {
            var text = (await httpClients.CreateClient(AddressClient).GetStringAsync("https://api.ipify.org", cancellationToken)).Trim();

            return IPAddress.TryParse(text, out var address) && address.AddressFamily is AddressFamily.InterNetwork && address.ToString() == text ? text : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The public IPv4 address could not be looked up, the link is created without it");

            return null;
        }
    }
}