using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
    /// Limitation (documented, not silently resolved): the retry policy below applies uniformly to every
    /// call made through <typeparamref name="TClient"/>. Per docs/implementation/03-solution-structure-and-conventions.md
    /// and 04-shared-contracts-and-messaging.md, only idempotent calls (reads, or writes carrying an
    /// idempotency key) may be safely retried. Callers issuing a non-idempotent command without an
    /// idempotency key must not rely on this helper's retry behavior being safe; this will be revisited
    /// once business internal endpoints exist (roadmap phase 4+) and should move to a per-request opt-out
    /// (e.g. a resilience context flag) rather than being silently assumed safe.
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
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .Handle<TimeoutRejectedException>()
                    .HandleResult(response => (int)response.StatusCode >= 500),
            });

            // Polly v8 breaks on a failure ratio over a sampling window rather than a raw consecutive
            // count. MinimumThroughput=5 + FailureRatio=1.0 approximates "breaker opens after 5
            // consecutive failures" and is a documented proposed default pending measurement
            // (automated resilience testing is out of scope for this project phase).
            builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions<HttpResponseMessage>
            {
                FailureRatio = 1.0,
                MinimumThroughput = 5,
                SamplingDuration = TimeSpan.FromSeconds(10),
                BreakDuration = TimeSpan.FromSeconds(30),
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .Handle<TimeoutRejectedException>()
                    .HandleResult(response => (int)response.StatusCode >= 500),
            });
        });

        return httpClientBuilder;
    }
}
