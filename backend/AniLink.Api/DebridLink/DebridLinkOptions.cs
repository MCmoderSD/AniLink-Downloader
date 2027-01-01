using AniLink.Api.Helpers;

namespace AniLink.Api.DebridLink;

public sealed class DebridLinkOptions
{
    public string ApiKey { get; private init; } = "";

    public int RequestDelayMs { get; private init; }

    public static DebridLinkOptions From(IConfiguration configuration)
    {
        var section = configuration.GetSection("DebridLink");

        var apiKey = configuration.GetRequiredValue("DebridLink:ApiKey", "Debrid-Link private API key, created at https://debrid-link.com/webapp/apikey", "Debrid_ApiKey");
        var delay = section.GetValue("RequestDelayMs", 500);

        if (delay is < 0 or > 60_000)
        {
            throw new InvalidOperationException($"Debrid_Request_Delay (DebridLink:RequestDelayMs) must be between 0 and 60000 milliseconds, got {delay}.");
        }

        return new DebridLinkOptions
        {
            ApiKey = apiKey.Trim(),
            RequestDelayMs = delay
        };
    }
}