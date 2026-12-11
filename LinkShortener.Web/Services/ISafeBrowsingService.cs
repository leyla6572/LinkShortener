
using System.Threading;
using System.Threading.Tasks;

namespace LinkShortener.Web.Services;

public enum SafeBrowsingCheckStatus
{
    Safe,
    Threat,
    Failed
}

public sealed record SafeBrowsingCheckResult(SafeBrowsingCheckStatus Status);

public interface ISafeBrowsingService
{
    Task<SafeBrowsingCheckResult> CheckUrlAsync(
        string url,
        CancellationToken cancellationToken = default);
}
