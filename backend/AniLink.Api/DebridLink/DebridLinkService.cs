using System.Net;
using System.Net.Sockets;
using AniLink.Api.Helpers;
using DebridLinkSharp;
using DebridLinkSharp.Models.Account;
using DebridLinkSharp.Models.Downloader;

namespace AniLink.Api.DebridLink;

public sealed class DebridLinkService(DebridLinkClient client, IHttpClientFactory httpClients, DebridLinkOptions options, ILogger<DebridLinkService> logger)
{
    public const string FileClient = "DebridLinkFiles";
    public const string AddressClient = "PublicAddress";

    private readonly SemaphoreSlim _turn = new(1, 1);
    private long _nextRequestAt;

    public async Task<DownloaderLink> AddAsync(string url, CancellationToken cancellationToken)
    {
        var ip = await GetPublicAddressAsync(cancellationToken);
        await WaitForTurnAsync(cancellationToken);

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

    public async Task<AccountInfo> GetAccountAsync(CancellationToken cancellationToken)
    {
        await WaitForTurnAsync(cancellationToken);

        return await client.Account.GetInfoAsync(cancellationToken);
    }

    public async Task<DownloaderLimits> GetLimitsAsync(CancellationToken cancellationToken)
    {
        await WaitForTurnAsync(cancellationToken);

        return await client.Downloader.GetLimitsAsync(all: true, cancellationToken);
    }

    // The library lists and removes in several requests, so the turn is held until all of them are done
    public async Task<int> RemoveAllLinksAsync(CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);

        try
        {
            await PauseAsync(cancellationToken);

            var removed = await client.Downloader.RemoveAllAsync(cancellationToken);
            logger.LogInformation("Removed {Count} links from the Debrid-Link account", removed.Count);

            return removed.Count;
        }
        finally
        {
            _nextRequestAt = Environment.TickCount64 + options.RequestDelayMs;
            _turn.Release();
        }
    }

    private async Task WaitForTurnAsync(CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);

        try
        {
            await PauseAsync(cancellationToken);
            _nextRequestAt = Environment.TickCount64 + options.RequestDelayMs;
        }
        finally
        {
            _turn.Release();
        }
    }

    private async Task PauseAsync(CancellationToken cancellationToken)
    {
        var wait = _nextRequestAt - Environment.TickCount64;
        if (wait > 0) await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken);
    }

    // The public IPv4 of this server goes with a new link, so that Debrid-Link picks a download server for it
    private async Task<string?> GetPublicAddressAsync(CancellationToken cancellationToken)
    {
        try
        {
            var text = (await httpClients.CreateClient(AddressClient).GetStringAsync("https://api.ipify.org", cancellationToken)).Trim();

            // TryParse alone also takes short forms such as "1"
            return IPAddress.TryParse(text, out var address) && address.AddressFamily is AddressFamily.InterNetwork && address.ToString() == text ? text : null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("The public IPv4 address could not be looked up, the link is created without it");

            return null;
        }
    }
}