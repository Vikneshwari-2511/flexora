# Flexora Development Log

## Day 01 — Project Foundation

**Date:** 2026-12-21

### Objective

Define the product vision, identify the business problem,
evaluate technology choices and establish development standards.

### Business Problem

During previous freelance customer discussions, some potential
business owners postponed website development.

The working hypothesis is that uncertain business viability
and upfront development costs discourage early investment.

Further customer research is required to validate this hypothesis.

### Proposed Solution

Build a modular SaaS platform that allows businesses to:

- Establish a digital presence with minimal investment.
- Subscribe to individually selected features.
- Upgrade and downgrade according to business needs.
- Retain flexibility for future independent applications.

### Technology Decisions

| Decision | Selection |
|---|---|
| Parent Brand | AGAM |
| Product Name | Flexora |
| Backend | ASP.NET Core Web API |
| Frontend | Angular |
| Database | PostgreSQL 17 |
| ORM | Entity Framework Core |
| Architecture | Modular Monolith |
| Development Budget | Zero |

### Alternatives Considered

#### Rust Backend

Considered for memory safety, performance and learning value.

Deferred because of the current development timeline,
existing .NET experience and the need to minimize delivery risk.

#### Microservices

Deferred because of additional operational complexity,
limited development resources and current product scope.

### Codex Contribution

- Product idea evaluation.
- Technology comparison.
- Business model exploration.
- Subscription pricing estimates.
- Architecture recommendations.
- Repository structure recommendations.
- Documentation assistance.

### Developer Contribution

- Identified the original business problem.
- Provided previous freelance customer observations.
- Proposed modular feature-based subscriptions.
- Defined business flexibility requirements.
- Selected the product identity and technology stack.
- Established development constraints.

### Repository Initialization

- [x] Initialize Git repository.
- [x] Configure .gitignore.
- [x] Prepare README.md.
- [x] Prepare AGENTS.md.
- [x] Initialize Codex Evidence Pack.
- [ ] Create initial Git commit.
- [ ] Publish GitHub repository.

### Verification

Pending developer verification.

### Git Commit

Pending.

## Day 01 — Tenant Domain Testing

### Objective

Verify tenant lifecycle and membership business rules
using automated unit tests.

### Testing Framework

- xUnit
- .NET 10
- Visual Studio Test Explorer
- .NET CLI

### Test Results

| Test Class | Passed | Failed |
|---|---:|---:|
| TenantTests | 26 | 0 |
| TenantMemberTests | 13 | 0 |
| Total | 39 | 0 |

### Verification

- All 39 tests passed.
- Zero skipped tests.
- CLI build succeeded.
- CLI test duration: 2.5 seconds.
- Verified through Visual Studio and .NET CLI.

### Business Rules Verified

- Tenant creation and validation
- Business name normalization
- Slug validation
- Tenant lifecycle transitions
- Duplicate membership prevention in memory
- Role validation
- Multiple tenant memberships

### Evidence

- [Visual Studio Test Explorer](./screenshots/D01-002-tenant-unit-tests.png)
- [CLI Test Execution](./screenshots/D01-003-tenant-cli-tests.png)

### Limitations

Database-level tenant isolation and API authorization
remain subject to integration testing.
## Subsequent milestones

This retrospective supplements the Day 01 notes. See the [stage map](lifecycle/README.md) for commits.

- [Persistence](reviews/postgres-integration.md) and [pricing](reviews/subscription-pricing.md) connected the domain to the API.
- [Website design](reviews/website-design.md) and [owner onboarding](reviews/browser-onboarding.md) brought the product into Chrome.
- [Two-owner verification](reviews/step44c-isolation.md) covered the database isolation and HTTP authorization work pending in the early notes.
- [Cancellation](reviews/step44b-subscriptions.md) and [exports](reviews/step45-export.md) tested how a business can leave.
- [API review](reviews/step47-api-security.md), [measurements](reviews/step48-performance.md), [CI](reviews/step49-ci.md) and [packaging](reviews/step50-windows-demo.md) prepared the local release.
