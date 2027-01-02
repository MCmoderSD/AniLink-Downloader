using DebridLinkSharp;

namespace AniLink.Api.DebridLink;

public static class DebridLinkServiceCollectionExtensions
{
    public static IServiceCollection AddAniLinkDebridLink(this IServiceCollection services, DebridLinkOptions options)
    {
        services.AddSingleton(options);
        services.AddSingleton(new DebridLinkClient(options.ApiKey));

        services.AddHttpClient(DebridLinkService.FileClient, client => client.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                ConnectTimeout = TimeSpan.FromSeconds(30),
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            });

        services.AddHttpClient(PublicAddress.Client, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
            client.MaxResponseContentBufferSize = 64;
        });

        services.AddSingleton<PublicAddress>();
        services.AddSingleton<LinkPace>();
        services.AddSingleton<DebridLinkService>();

        return services;
    }
}