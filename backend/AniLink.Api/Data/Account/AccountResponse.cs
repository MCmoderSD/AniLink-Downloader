using System.Text.Json.Serialization;
using DebridLinkSharp.Models.Account;
using DebridLinkSharp.Models.Downloader;
using JetBrains.Annotations;

namespace AniLink.Api.Data.Account;

// Not AccountInfo itself: its avatar and upgrade links are meant for the owner only, and this API has no login
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public sealed record AccountResponse(
    string Username,
    string Email,
    bool EmailVerified,
    [property: JsonConverter(typeof(JsonStringEnumConverter<AccountType>))] AccountType AccountType,
    long PremiumSecondsLeft,
    long Points,
    DateOnly RegisterDate,
    AccountSettings Settings,
    DownloaderLimits Limits
) {
    public static AccountResponse From(AccountInfo account, DownloaderLimits limits)
    {
        return new AccountResponse(
            account.Username,
            account.Email,
            account.EmailVerified,
            account.AccountType,
            (long)account.PremiumLeft.TotalSeconds,
            account.Points,
            account.RegisterDate,
            account.Settings,
            new DownloaderLimits
            {
                UsagePercent = limits.UsagePercent,
                NextReset = limits.NextReset,
                Hosters = [.. limits.Hosters.Where(hoster => hoster.DaySize.Current > 0 || hoster.DayCount.Current > 0)]
            });
    }
}