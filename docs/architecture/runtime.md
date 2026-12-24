# Runtime architecture

The [original architecture plan](system-architecture.md) records design intent. The following diagrams describe the Windows demo at commit `1b56299`.

```mermaid
flowchart LR
    Owner[Business owner] --> Web
    Guest[Public visitor] --> Web
    Admin[Platform operator] --> Web
    Web["Angular 22 on localhost:7443"] --> API[ASP.NET Core controllers]
    API --> Session[Identity and CSRF checks]
    API --> Scope[Membership or published slug]
    API --> Rules[Pricing and feature access]
    Scope --> EF[EF Core]
    API --> EF
    EF --> DB[("PostgreSQL 17 on port 55435")]
    API --> Files[Local WebP storage]
```

The API serves the Angular production build in LocalDemo. During development Angular uses port 4200 and proxies API calls to port 7123. Development tests use a separate database on 55433.

## Reading a storefront

```mermaid
sequenceDiagram
    participant V as Visitor
    participant API as ProfileController
    participant DB as PostgreSQL
    V->>API: GET public slug with includeCatalogue
    API->>DB: Find published profile for active business
    API->>DB: Read subscription and limits
    alt Missing, unpublished or no website access
        API-->>V: 404
    else Visible
        API->>DB: Read enabled items up to plan limit
        API-->>V: Profile and visible catalogue
    end
```

Owner operations resolve authenticated membership before binding tenant scope. Public routes check publication and active tenant status directly. Platform aggregates use a separate operator ID check. The [isolation review](../../codex-evidence/reviews/step44c-isolation.md) describes the two-owner tests.

## Changing a plan

The [subscription endpoint](../../backend/Flexora/Flexora.API/Controllers/SubscriptionsController.cs) previews current prices with a time-limited quote. Confirmation serializes changes for that business and compares the submitted quote with the current calculation. Cancellation records history and removes access. An explicit new confirmation restores the plan.

- [Shared pricing calculation](../decisions/ADR-001-shared-pricing-calculation.md)
- [Feature entitlements](../decisions/ADR-002-feature-entitlements.md)
- [Database relationships](../database/ERD.md)
