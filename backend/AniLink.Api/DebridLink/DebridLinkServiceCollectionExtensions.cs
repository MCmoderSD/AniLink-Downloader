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

        services.AddHttpClient(DebridLinkService.AddressClient, client =>
        {
            // Short, because every link waits for it while ipify hangs
            client.Timeout = TimeSpan.FromSeconds(2);
            client.MaxResponseContentBufferSize = 64;
        });

        services.AddSingleton<LinkPace>();
        services.AddSingleton<DebridLinkService>();

        return services;
    }
}