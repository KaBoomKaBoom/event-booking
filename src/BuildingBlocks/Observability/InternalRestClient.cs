using EventBooking.BuildingBlocks.Contracts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;

namespace EventBooking.BuildingBlocks.Observability;

public static class InternalRestClientExtensions
{
    /// <summary>
    /// Registers a typed internal-REST client (<c>HttpClientFactory</c>) with the correlation and
    /// service-credential handlers plus the resilience policy required by every remote call
    /// (docs/implementation/14-observability-and-resilience.md): 1s timeout, at most 2 retries with
    /// backoff, circuit breaker after repeated failures, fast failure once open.
    /// <para>
    /// Retries only apply to calls safe to repeat: GET/HEAD/OPTIONS (always safe), or a request that
    /// carries <see cref="CorrelationHeaders.IdempotencyKey"/> (the caller has already made the write
    /// idempotent server-side). A POST/PUT/DELETE without that header is never retried by this handler,
    /// even on a transient failure, because the handler cannot know whether the server already applied
    /// the effect of the first attempt.
    /// </para>
    /// </summary>
    public static IHttpClientBuilder AddInternalRestClient<TClient, TImplementation>(
        this IServiceCollection services,
        IConfiguration configuration,
        string baseUrlConfigKey)
        where TClient : class
        where TImplementation : class, TClient
    {
        var baseUrl = configuration[baseUrlConfigKey];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                $"Missing internal REST destination configuration '{baseUrlConfigKey}'.");
        }

        var httpClientBuilder = services
            .AddHttpClient<TClient, TImplementation>(client => client.BaseAddress = new Uri(baseUrl))
            .AddHttpMessageHandler<CorrelationPropagationHandler>()
            .AddHttpMessageHandler<InternalServiceCredentialHandler>();

        httpClientBuilder.AddResilienceHandler("internal-rest-policy", builder =>
        {
            builder.AddTimeout(TimeSpan.FromSeconds(1));

            builder.AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                MaxRetryAttempts = 2,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromMilliseconds(200),
                ShouldHandle = args =>
                {
                    var isTransientFailure = IsTimeoutOrTransientFailure(args.Outcome.Exception)
                        || (args.Outcome.Result is { } response && (int)response.StatusCode >= 500);

                    return ValueTask.FromResult(isTransientFailure && IsSafeToRetry(args.Context));
                },
            });

            // Polly v8 breaks on a failure ratio over a sampling window rather than a raw consecutive
            // count. MinimumThroughput=5 + FailureRatio=1.0 approximates "breaker opens after 5
            // consecutive failures" - confirmed by live failure injection (H6, 2026-12-03): a stopped
            // dependency fails each call clearly within ~1.2s (NFR-13's 5s target), and once this predicate
            // was corrected (see IsTimeoutOrTransientFailure), 5 consecutive timeouts open the breaker and
            // the 6th call fails in <5ms via BrokenCircuitException instead of waiting out another 1s timeout.
            builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
            {
                FailureRatio = 1.0,
                MinimumThroughput = 5,
                SamplingDuration = TimeSpan.FromSeconds(10),
                BreakDuration = TimeSpan.FromSeconds(30),
                ShouldHandle = args =>
                    ValueTask.FromResult(IsTimeoutOrTransientFailure(args.Outcome.Exception)
                        || (args.Outcome.Result is { } response && (int)response.StatusCode >= 500)),
            });
        });

        return httpClientBuilder;
    }

    /// <summary>
    /// Polly's <c>AddTimeout</c> strategy is documented to throw <see cref="TimeoutRejectedException"/>,
    /// but measured live (H6, 2026-12-03) against <c>HttpClient</c>/<c>SocketsHttpHandler</c>, a 1-second
    /// timeout against an unreachable dependency actually surfaces as <see cref="TaskCanceledException"/>
    /// (the socket layer observes the linked cancellation token before Polly's wrapper does). Matching
    /// only <see cref="TimeoutRejectedException"/> meant a hung/unreachable dependency - the exact case
    /// NFR-13's circuit breaker exists for - was never counted as a failure, so the breaker never opened.
    /// </summary>
    private static bool IsTimeoutOrTransientFailure(Exception? exception) =>
        exception is HttpRequestException or TimeoutRejectedException or TaskCanceledException;

    /// <summary>GET/HEAD/OPTIONS are always safe; any other method must carry an idempotency key to be retried.</summary>
    private static bool IsSafeToRetry(ResilienceContext context)
    {
        var request = context.GetRequestMessage();
        if (request is null)
        {
            return true;
        }

        return request.Method == HttpMethod.Get
            || request.Method == HttpMethod.Head
            || request.Method == HttpMethod.Options
            || request.Headers.Contains(CorrelationHeaders.IdempotencyKey);
    }
}
