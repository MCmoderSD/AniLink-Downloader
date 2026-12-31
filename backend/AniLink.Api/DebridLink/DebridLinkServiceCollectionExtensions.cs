using DebridLinkSharp;

namespace AniLink.Api.DebridLink;

public static class DebridLinkServiceCollectionExtensions
{
    public static IServiceCollection AddAniLinkDebridLink(this IServiceCollection services, DebridLinkOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton(new DebridLinkClient(options.ApiKey, new DebridLinkClientOptions { BaseUrl = new Uri(options.BaseUrl) }));

        services.AddHttpClient(DebridLinkService.FileClient, client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                ConnectTimeout = TimeSpan.FromSeconds(30),
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            });

        services.AddSingleton<LinkPace>();
        services.AddSingleton<DebridLinkService>();

        return services;
    }
}