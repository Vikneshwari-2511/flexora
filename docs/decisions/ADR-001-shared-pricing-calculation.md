# ADR-001 — Shared Subscription Pricing Calculation

## Status

Accepted for MVP implementation.

## Context

Flexora allows businesses to preview subscription changes
before confirming them.

The displayed estimate and the confirmed subscription amount
must follow consistent pricing rules.

## Alternatives Considered

### Separate preview and confirmation calculations

Simple initial implementation, with a risk of duplicated logic
and inconsistent results.

### Shared pricing calculation

Centralizes feature validation, pricing decisions and
subscription item selection.

## Decision

Use a shared pricing calculation method for both preview
and subscription confirmation.

Preview operations must leave the existing subscription unchanged.

Existing subscription items retain their accepted prices.
New features use the applicable current price.

## Consequences

- Consistent pricing rules.
- Reduced duplication.
- Support for upgrades and downgrades.
- Transparent feature-level price differences.
- Easier pricing regression testing.

## Pending Verification

- Preview must not modify subscription state.
- Preview and confirmation must produce matching totals
  when pricing inputs remain unchanged.
- Existing subscription prices must be preserved.
- Invalid feature dependencies must be rejected.
- Changed prices must require customer reconfirmation
  during API integration.