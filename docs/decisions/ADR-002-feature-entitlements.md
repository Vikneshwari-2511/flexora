# ADR-002 — Subscription-Based Feature Entitlements

## Status

Accepted for MVP implementation.

## Context

Flexora enables businesses to independently subscribe
to individual software modules.

Feature availability and usage limits vary between tenants.

## Decision

Implement a centralized domain service to calculate
effective subscription entitlements.

The application service will obtain verified tenant context,
subscription records and usage information.

## Entitlement Rules

- Tenant must be active.
- Subscription must belong to the tenant.
- Subscription must be active.
- Feature must be subscribed.
- Feature must be enabled.
- Required dependencies must be available.
- Applicable usage limits must be respected.

## Limit Resolution

When multiple active features define the same limit
with the same unit, use the highest applicable value.

Example:

- Basic Website includes 10 gallery images.
- Extended Gallery includes 50 gallery images.
- Effective gallery limit is 50 images.

## Alternatives Considered

### Frontend-only feature restrictions

Insufficient for enforcing backend access.

### Separate entitlement database projections

May improve performance at scale but introduce additional
synchronization and consistency requirements.

### Dynamic entitlement calculation

Selected for the MVP to simplify subscription consistency.

## Consequences

- Centralized business rules.
- Consistent feature eligibility calculations.
- Immediate response to subscription changes.
- Reduced duplication of entitlement data.
- Additional database loading requirements.

## Future Considerations

- Entitlement caching.
- Transactional quota enforcement.
- Automated usage tracking.
- Trial subscription support.
- Subscription expiry processing.

## Pending Verification

- Suspended tenant access.
- Cancelled subscription access.
- Feature dependency validation.
- Circular dependency handling.
- Gallery limit upgrades and downgrades.
- Cross-tenant subscription rejection.
- Concurrent usage enforcement.