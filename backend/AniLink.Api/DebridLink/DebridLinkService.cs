using AniLink.Api.Data.Downloads;
using AniLink.Api.Helpers;
using DebridLinkSharp;
using DebridLinkSharp.Models.Downloader;
using DebridLinkException = AniLink.Api.Exceptions.DebridLink.DebridLinkException;

namespace AniLink.Api.DebridLink;

public sealed class DebridLinkService(DebridLinkClient client, DebridLinkOptions options, ILogger<DebridLinkService> logger)
{
    public const string FileClient = "DebridLinkFiles";

    private readonly SemaphoreSlim _turn = new(1, 1);
    private long _nextRequestAt;

    public async Task<DebridLinkFile> AddAsync(string url, CancellationToken cancellationToken)
    {
        await WaitForTurnAsync(cancellationToken);

        IReadOnlyList<DownloaderLink> links;

        try
        {
            links = await client.Downloader.AddAsync(url, cancellationToken: cancellationToken);
        }
        catch (DebridLinkApiException exception)
        {
            throw DebridLinkFailures.For(exception.ErrorCode);
        }
        catch (DebridLinkServiceException exception)
        {
            var (code, retryable) = exception.Error switch
            {
                DebridLinkServiceError.Unreachable => ("network", true),
                DebridLinkServiceError.Timeout => ("timeout", true),
                _ => ("badResponse", (int?)exception.StatusCode >= 500)
            };

            throw new DebridLinkException(code, LogSafe.OneLine(exception.Message), retryable, exception);
        }

        var file = SingleFile(links);
        logger.LogInformation("Debrid-Link resolved {Name} ({Size} bytes) from {Host}", LogSafe.OneLine(file.Name), file.Size, LogSafe.OneLine(file.Host));

        return file;
    }

    private async Task WaitForTurnAsync(CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);

        try
        {
            var wait = _nextRequestAt - Environment.TickCount64;
            if (wait > 0) await Task.Delay(TimeSpan.FromMilliseconds(wait), cancellationToken);

            _nextRequestAt = Environment.TickCount64 + options.RequestDelayMs;
        }
        finally
        {
            _turn.Release();
        }
    }

    private static DebridLinkFile SingleFile(IReadOnlyList<DownloaderLink> links)
    {
        if (links.Count > 1) throw new DebridLinkException("multipleLinks", "This link is a folder with several files. Paste the links of the single files instead.", false);
        if (links.Count == 0) throw new DebridLinkException("badResponse", "Debrid-Link answered without a file.", false);

        var link = links[0];

        if (link.Expired) throw new DebridLinkException("expired", "Debrid-Link marked the link as expired right away.", true);
        if (link.IsProcessing) throw new DebridLinkException("processing", "Debrid-Link is still preparing the file.", true);
        if (string.IsNullOrWhiteSpace(link.DownloadUrl)) throw new DebridLinkException("badResponse", "Debrid-Link answered without a download URL.", false);

        var host = link.Host is Hoster.Unknown ? null : link.Host.ToString().ToLowerInvariant();

        return new DebridLinkFile(link.Name ?? "", link.DownloadUrl, host, link.Size);
    }
}