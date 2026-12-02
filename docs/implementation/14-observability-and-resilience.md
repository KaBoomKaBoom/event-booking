# Observability and Resilience

## Correlation and logs

Accept a valid incoming correlation ID or generate one at the gateway. Propagate it through public and internal REST calls, notification message envelopes, notification outbox/consumer handlers and structured logs. Include trace/correlation ID, service, operation, entity IDs, outcome, duration and retry count. Redact credentials, tokens and sensitive provider data. NFR-23 requires every booking-flow log line to be correlatable.

## Health

Every service exposes `/health` for process/dependency health and `/ready` for readiness: database migrations/connectivity, internal REST destinations, RabbitMQ and Redis where required. Health probes must not leak connection strings. Gateway readiness includes configured destinations. Frontend nginx has a lightweight health response.

## Resilience policies

Use Polly around every transient internal REST boundary and provider simulation: 1-second per-call timeout, at most two bounded backoff retries for idempotent calls, circuit breaker after five consecutive failures, a clear response within five seconds when a dependency is down, and failure within 200ms once the circuit is open. Do not retry non-idempotent commands without an idempotency key. RabbitMQ retry/dead-letter handling applies only to notification messages. Notification outbox workers retry with backoff and preserve rows on failure.

## Metrics and diagnostics

Expose request and internal REST latency/status, reservation success/conflict, inventory release, cache hits/misses, quote/payment outcomes, notification outbox age/failures, processed-message duplicates, queue depth/dead letters, notification delivery/retry/failure, report freshness, and health state. Use logs and existing platform metrics; do not introduce an unapproved observability service. Dashboards/reports must identify NFR measurement windows.

## Failure isolation

Notification failure never rolls back Booking or Payment. Payment outage prevents or fails a quote clearly without corrupting a reservation; compensation and expiry release held units. A broker outage leaves committed notification outbox rows. REST retries and notification replay are idempotent.
