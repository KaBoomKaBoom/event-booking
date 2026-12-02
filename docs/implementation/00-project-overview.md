# Project Overview

## Purpose

The Event Booking & Ticketing Platform lets organizers publish events and ticket types and lets attendees discover events, reserve inventory, pay, receive tickets, and use them. Administrators manage platform accounts and statistics. External payment and messaging providers are local simulations only; no real card data is processed or stored.

## Confirmed scope

The four business services are Catalog & Identity, Booking, Payment, and Notification & Reporting. The API Gateway and React frontend are separate components. Backend technology is current .NET LTS, ASP.NET Core Web API and C#. Persistence is PostgreSQL through EF Core/Npgsql, caching is Redis/StackExchange.Redis, messaging is a durable RabbitMQ notification queue, gateway is YARP, resilience is Polly, and deployment is Docker Compose.

The architecture is microservices by capability, database-per-service, REST-first with an orchestrated Booking saga, and hexagonal inside each service. RabbitMQ is limited to notification messages consumed only by Notification & Reporting. Inventory is strongly consistent in Booking; catalog availability is fetched from Booking over REST and cached briefly.

## Actors and terms

| Term | Definition |
|---|---|
| Attendee | Registered user who browses, reserves, pays for and uses tickets. |
| Organizer | User who manages events, ticket types and reports. |
| Administrator | User who manages users/accounts and platform-wide statistics. |
| Event | Published or draft experience with schedule, venue and ticket types. |
| Ticket type | A sellable category such as Standard or VIP, with price, quantity and sales period. |
| Inventory | Authoritative Booking-owned sellable units: quantities or numbered seats. |
| Reservation | Temporary hold of inventory for a booking, ten minutes by default. |
| Booking | Aggregate representing the attendee purchase attempt and lifecycle. |
| Payment | Payment attempt and its provider result, independent of booking state. |
| Ticket | Issued entitlement with a unique QR code; can be scanned once. |
| Refund | Reversal through the original payment method, subject to configured policy. |
| Festival | Composite catalog object containing events/sub-events and sold as one unit. |

## Priorities

Must requirements form the vertical-slice core. Should requirements are implemented after the core and Could requirements are explicitly optional. The roadmap must never displace Must work with optional features.

## Reference environment

Unless an NFR says otherwise, measurements use one 4-vCPU/8-GB machine, Docker Compose, 10,000 seeded events and 100,000 bookings. Targets are project verification targets, not production capacity claims.

## Quality invariants

- Money is `decimal(18,2)` plus an explicit ISO currency code.
- No service reads another service's database.
- Every protected request is authenticated at the gateway and authorized in the owning service.
- Inventory reservation and seat uniqueness are decided in one Booking transaction.
- Every notification message produced by Catalog or Booking is persisted to a local outbox in the same transaction as the state change.
- Every retryable REST command uses an idempotency key; Notification deduplicates queue messages by message identifier/idempotency key.
- Every request/event carries a correlation identifier.
