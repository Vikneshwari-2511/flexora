# Flexora — System Architecture

## 1. Architecture Overview

Flexora follows a modular monolith architecture with
Clean Architecture principles.

The system consists of a single Angular application,
an ASP.NET Core Web API and a PostgreSQL database.

## 2. Architecture Decisions

| ID | Decision | Selection |
|---|---|---|
| AD-001 | Application architecture | Modular Monolith |
| AD-002 | Backend structure | Clean Architecture |
| AD-003 | Database | PostgreSQL 17 |
| AD-004 | ORM | Entity Framework Core |
| AD-005 | Multi-tenancy | Shared database and shared schema |
| AD-006 | Authentication | ASP.NET Core Identity |
| AD-007 | Browser sessions | HTTP-only authentication cookies |
| AD-008 | Authorization | Role-based and policy-based |
| AD-009 | Frontend | Angular standalone components |
| AD-010 | Storage | Local filesystem for MVP |
| AD-011 | Billing | Simulated subscription billing |
| AD-012 | Website rendering | Configuration-driven templates |

## 3. System Architecture

```mermaid
flowchart TD
    A[Super Admin] --> D[Angular Application]
    B[Business Owner and Staff] --> D
    C[Public Customer] --> D

    D --> E[ASP.NET Core API]
    E --> F[Application Services]
    F --> G[Domain Model]

    F --> H[Application Interfaces]
    I[Infrastructure Implementations] -. Implements .-> H

    I --> J[(PostgreSQL)]
    I --> K[File Storage]
    I --> L[Identity Services]

    E --> I
```

## 4. Project Dependencies

```mermaid
flowchart TD
    API[Flexora.API] --> APP[Flexora.Application]
    API --> INF[Flexora.Infrastructure]
    INF --> APP
    INF --> DOM[Flexora.Domain]
    APP --> DOM
```

## 5. Backend Responsibilities

### Domain

- Business entities
- Value objects
- Domain rules
- Domain services

### Application

- Application use cases
- Service interfaces
- DTOs
- Validation
- Business workflow coordination

### Infrastructure

- Entity Framework Core
- Database persistence
- Identity implementation
- File storage
- External integrations

### API

- REST endpoints
- Authentication
- Authorization
- Middleware
- Dependency registration
- Request and response handling

## 6. Multi-Tenancy

The application uses a shared database and shared schema.

Tenant-owned records include a TenantId.

Tenant isolation is enforced through:

- Verified tenant membership
- Tenant-scoped data access
- EF Core global query filters
- Write validation
- Tenant-aware database constraints
- Automated isolation tests

Public business websites are identified using unique slugs.

Protected business operations require authenticated membership.
Public slugs alone never authorize administrative access.

## 7. Authentication and Authorization

ASP.NET Core Identity manages application users.

Browser sessions use HTTP-only authentication cookies.

Cookie-authenticated state-changing operations require
anti-forgery protection.

Authorization considers:

1. Authenticated identity
2. Tenant membership
3. Tenant activation status
4. Subscription entitlement
5. Required user permission

Platform administration uses separate authorization policies.

## 8. Subscription Architecture

The subscription engine manages:

- Feature definitions
- Configurable feature pricing
- Feature dependencies
- Subscription selections
- Subscription history
- Feature entitlements
- Usage limits

The backend calculates authoritative subscription totals.

The MVP uses simulated billing without real transactions.

## 9. Dynamic Website Rendering

Each business website uses stored configuration and
reusable Angular templates.

Website configuration includes:

- Business identity
- Theme selection
- Brand colours
- Website sections
- Gallery
- Catalogue
- Contact information
- Language preferences

Only published websites belonging to active tenants with
valid website entitlements are publicly accessible.

## 10. Storage Architecture

The MVP uses local filesystem storage.

- Generate application-controlled file identifiers.
- Separate files by tenant.
- Validate file type and size.
- Optimize uploaded images.
- Restrict access to private files.
- Keep uploaded content outside source control.
- Allow future migration to object storage.

## 11. Frontend Architecture

The Angular application contains three layouts:

- Platform administration
- Business administration
- Public storefront

Use feature-based organization, standalone components
and lazy-loaded routes where appropriate.

## 12. API Organization

| Route Prefix | Responsibility |
|---|---|
| /api/v1/auth | Authentication |
| /api/v1/platform | Platform administration |
| /api/v1/business | Business management |
| /api/v1/subscriptions | Subscription management |
| /api/v1/catalogue | Catalogue management |
| /api/v1/enquiries | Enquiry management |
| /api/v1/public | Public business websites |

## 13. Development Environment

| Component | Configuration |
|---|---|
| Database | PostgreSQL 17 |
| Database Port | 5433 |
| Development Database | flexora_dev |
| Angular Development Server | 4200 |
| Backend IDE | Visual Studio |
| Frontend IDE | VS Code |
| Development Budget | Zero |
| Development RAM | 8 GB |

## 14. Future Architecture Extensions

- Cloud object storage
- Background job processing
- Distributed caching
- Payment gateway integration
- AI provider integration
- Custom domains
- Dedicated tenant deployments
- Advanced observability

Extensions will be introduced based on validated requirements,
measured performance and operational needs.

## 15. Architecture Status

This is the original proposal. See the [runtime diagrams](runtime.md) for the implemented demo and the actual ports and access checks.

Decisions may be revised based on development findings,
customer research and performance measurements.