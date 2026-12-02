# Shared REST Contracts and Notification Messaging

## Communication rule

Inter-service business communication is synchronous REST/JSON over internal `/api/internal/*` endpoints. The gateway never routes these endpoints. Each call uses `HttpClientFactory`, a service-to-service credential, a correlation ID, an idempotency key for retryable commands, OpenAPI DTOs, and Polly policies from [observability and resilience](14-observability-and-resilience.md).

The only asynchronous communication is a durable RabbitMQ queue for notification messages. Catalog and Booking are producers; Notification & Reporting is the sole consumer. Payment does not consume or publish queue messages.

## Notification message envelope

Notification messages use a small versioned envelope. They are not a general integration-event bus and must not be used to coordinate the booking or payment saga.

```json
{
  "messageId": "uuid",
  "messageType": "TicketIssued",
  "version": 1,
  "occurredAt": "2026-01-01T12:00:00Z",
  "producer": "booking",
  "correlationId": "uuid",
  "idempotencyKey": "ticket-issued:{ticketId}",
  "payload": {}
}
```

`messageId` is globally unique. Notification persists it or the idempotency key before applying delivery effects. Duplicate delivery is acknowledged after the existing effect is confirmed. Unknown versions are dead-lettered or handled by a compatible reader.

## Notification message catalogue

| Message | Producer | Consumer | Required payload (proposed field names) |
|---|---|---|---|
| `UserRegistered` | Catalog | Notification | userId, email, displayName, preferences |
| `EventCancelled` | Catalog | Notification | eventId, title, reason, cancelledAt |
| `TicketIssued` | Booking | Notification | bookingId, eventId, ticketId, qrCode, ticketTypeId |
| `BookingCancelled` | Booking | Notification | bookingId, eventId, reason, refundRequired |
| `PaymentFailed` | Booking | Notification | bookingId, paymentId, reasonCode, failedAt |
| `RefundCompleted` | Booking | Notification | bookingId, paymentId, amount, currency, completedAt |

Payment success, payment failure, ticket issuance, cancellation and refund are resolved by REST responses in the Booking saga. Only the resulting notification messages cross the RabbitMQ boundary. Payloads contain IDs and display data needed by Notification, not shared entities.

## RabbitMQ notification topology

Use one durable queue (proposed name `platform.notifications.v1`) consumed only by Notification & Reporting. Messages are persistent. Producers publish through local notification outboxes. Notification acknowledges only after delivery/projection database effects and processed-message recording commit. Transient failures retry with bounded backoff; exhausted messages go to a durable dead-letter queue with original metadata. Operators can replay after correction using the original message ID/idempotency key.

## Notification outbox

A Catalog or Booking state-changing transaction writes its notification outbox row in the same local transaction. A publisher claims unpublished rows, publishes with publisher confirms, then marks them published. A crash may publish twice, therefore Notification must deduplicate. Outbox rows include message ID, type/version, payload, attempts, next-attempt time, created/published times and last error.

## Notification processing

A Notification transaction inserts the message ID into `ProcessedNotificationMessages` with a unique constraint, applies delivery/log/projection effects, and commits. If insertion conflicts, the handler acknowledges without duplicating the effect. If the transaction rolls back, the message is not acknowledged and will retry. REST calls made while processing use their own correlation and idempotency rules.

## Reliability rules

Broker outage pauses notification publication/consumption without losing committed outbox rows. Notification being down for five minutes leaves messages durable and delivers them after restart. Notification failures cannot roll back Booking. Correlation IDs are copied to logs and REST calls. No exactly-once delivery claim is permitted; idempotent notification effects are required.

## Contract tests

REST contract tests validate internal routes, service credentials, correlation headers, idempotency behavior, status/error schemas and timeout behavior. Notification publisher/consumer tests cover valid messages, unknown fields, duplicate delivery ten times, malformed message dead-lettering, retryable/non-retryable errors, broker restart and replay. Maintain a compatibility fixture for every notification message version.
