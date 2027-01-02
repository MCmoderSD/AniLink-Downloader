using AniLink.Api.Helpers;
using DebridLinkSharp;
using DebridLinkSharp.Models.Downloader;

namespace AniLink.Api.DebridLink;

public sealed class DebridLinkService(DebridLinkClient client, PublicAddress publicAddress, DebridLinkOptions options, ILogger<DebridLinkService> logger)
{
    public const string FileClient = "DebridLinkFiles";

    private long _nextRequestAt;

    public async Task<DownloaderLink> AddAsync(string url, CancellationToken cancellationToken)
    {
        var ip = await publicAddress.GetAsync(cancellationToken);

        var wait = _nextRequestAt - Environment.TickCount64;
        if (wait > 0) await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken);

        _nextRequestAt = Environment.TickCount64 + options.RequestDelayMs;

        var links = await client.Downloader.AddAsync(url, ip: ip, cancellationToken: cancellationToken);

        if (links.Count > 1) throw new InvalidOperationException("This link is a folder with several files. Paste the links of the single files instead.");
        if (links.Count == 0) throw new InvalidOperationException("Debrid-Link answered without a file.");

        var link = links[0];

        // An IOException is tried again
        if (link.Expired) throw new IOException("Debrid-Link marked the link as expired right away.");
        if (link.IsProcessing) throw new IOException("Debrid-Link is still preparing the file.");
        if (string.IsNullOrWhiteSpace(link.DownloadUrl)) throw new InvalidOperationException("Debrid-Link answered without a download URL.");

        logger.LogInformation("Debrid-Link resolved {Name} ({Size} bytes) from {Host}", LogSafe.OneLine(link.Name), link.Size, link.Host);

        return link;
    }
}