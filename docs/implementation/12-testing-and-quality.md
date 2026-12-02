# Testing and Quality Scope

Automated testing is explicitly out of scope for the current project phase. Do not create test projects, test fixtures, CI test jobs, performance-test scripts, security-test scripts, or test-package references.

## Deferred source requirements

The source architecture's xUnit, Moq/NSubstitute, Testcontainers, NetArchTest, k6, OWASP ZAP, coverage, and automated acceptance targets remain recorded in [requirements traceability](01-requirements-traceability.md), but are deferred and must not be represented as completed. NFR-18 and NFR-19 are explicitly not implemented in this phase.

## Manual implementation review

Reviewers may inspect code and configuration manually for database ownership, cookie attributes, REST routes, service credentials, idempotency, inventory transactions, notification outbox behavior, correlation IDs, health endpoints, and architecture boundaries. Manual review is not a substitute for claiming automated test results.

## Deferred scenarios

The following source scenarios are documented for future work but are not implemented or executed now: 200 parallel reservations against 50 units, reservation expiry timing, payment failure compensation timing, notification replay, broker recovery, container recovery, REST resilience measurements, load testing, and OWASP scanning.

## Completion statement

This document intentionally records a scope exclusion. Do not claim that the platform meets testing, coverage, load, security-scan, or automated verification targets until a later phase reintroduces the required tooling and executes the documented scenarios.
