# Flexora — Entity Relationship Diagram

## Database Overview

- Database Engine — PostgreSQL 17
- Database Name — flexora_dev
- Architecture — Shared database and shared schema
- ORM — Entity Framework Core
- Primary Keys — UUID
- Timestamps — UTC
- Monetary Precision — numeric(12,2)

## Entity Relationship Diagram

```mermaid
erDiagram

    USERS ||--o{ TENANT_MEMBERS : joins
    TENANTS ||--o{ TENANT_MEMBERS : contains

    TENANTS ||--o| BUSINESS_PROFILES : owns
    BUSINESS_CATEGORIES ||--o{ BUSINESS_PROFILES : categorizes

    TENANTS ||--o| SUBSCRIPTIONS : subscribes

    FEATURES ||--o{ FEATURE_PRICES : priced
    FEATURES ||--o{ FEATURE_LIMITS : defines
    FEATURES ||--o{ FEATURE_DEPENDENCIES : requires
    FEATURES ||--o{ FEATURE_DEPENDENCIES : prerequisite

    SUBSCRIPTIONS ||--o{ SUBSCRIPTION_ITEMS : contains
    FEATURES ||--o{ SUBSCRIPTION_ITEMS : selected
    FEATURE_PRICES ||--o{ SUBSCRIPTION_ITEMS : references
    SUBSCRIPTIONS ||--o{ SUBSCRIPTION_HISTORY : records

    TENANTS ||--o| WEBSITES : operates
    THEMES ||--o{ WEBSITES : styles

    TENANTS ||--o{ MEDIA_ASSETS : stores
    TENANTS ||--o{ CATALOGUE_CATEGORIES : defines
    TENANTS ||--o{ CATALOGUE_ITEMS : manages

    CATALOGUE_CATEGORIES o|--o{ CATALOGUE_ITEMS : groups
    MEDIA_ASSETS o|--o{ CATALOGUE_ITEMS : illustrates

    TENANTS ||--o{ CUSTOMER_ENQUIRIES : receives
    CATALOGUE_ITEMS o|--o{ CUSTOMER_ENQUIRIES : concerns

    TENANTS o|--o{ AUDIT_LOGS : generates
    USERS o|--o{ AUDIT_LOGS : performs

    USERS {
        uuid id PK
        string email
    }

    TENANTS {
        uuid id PK
        string name
        string slug UK
        string status
        datetime created_at
    }

    TENANT_MEMBERS {
        uuid id PK
        uuid tenant_id FK
        uuid user_id FK
        string role
        boolean is_active
    }

    BUSINESS_CATEGORIES {
        uuid id PK
        string code UK
        string name
        boolean is_active
    }

    BUSINESS_PROFILES {
        uuid id PK
        uuid tenant_id FK
        uuid business_category_id FK
        string description
        string phone
        string email
        string address
        jsonb working_hours
        jsonb social_links
    }

    FEATURES {
        uuid id PK
        string code UK
        string name
        boolean is_base_feature
        boolean is_active
    }

    FEATURE_PRICES {
        uuid id PK
        uuid feature_id FK
        decimal amount
        string currency
        string billing_cycle
        datetime effective_from
        datetime effective_to
    }

    FEATURE_DEPENDENCIES {
        uuid id PK
        uuid feature_id FK
        uuid required_feature_id FK
    }

    FEATURE_LIMITS {
        uuid id PK
        uuid feature_id FK
        string limit_code
        long limit_value
        string unit
    }

    SUBSCRIPTIONS {
        uuid id PK
        uuid tenant_id FK
        string status
        string billing_cycle
        decimal total_amount
        string currency
    }

    SUBSCRIPTION_ITEMS {
        uuid id PK
        uuid tenant_id FK
        uuid subscription_id FK
        uuid feature_id FK
        uuid feature_price_id FK
        decimal unit_price
        datetime activated_at
        datetime deactivated_at
    }

    SUBSCRIPTION_HISTORY {
        uuid id PK
        uuid tenant_id FK
        uuid subscription_id FK
        string action
        decimal previous_amount
        decimal new_amount
        jsonb previous_features
        jsonb new_features
        datetime changed_at
    }

    THEMES {
        uuid id PK
        string code UK
        string name
        jsonb default_settings
    }

    WEBSITES {
        uuid id PK
        uuid tenant_id FK
        uuid theme_id FK
        string title
        string primary_color
        string secondary_color
        jsonb settings
        boolean is_published
    }

    MEDIA_ASSETS {
        uuid id PK
        uuid tenant_id FK
        string storage_key
        string content_type
        long file_size_bytes
    }

    CATALOGUE_CATEGORIES {
        uuid id PK
        uuid tenant_id FK
        string name
    }

    CATALOGUE_ITEMS {
        uuid id PK
        uuid tenant_id FK
        uuid category_id FK
        uuid cover_media_id FK
        string name
        string item_type
        decimal price
        string pricing_type
        boolean is_active
    }

    CUSTOMER_ENQUIRIES {
        uuid id PK
        uuid tenant_id FK
        uuid catalogue_item_id FK
        string customer_name
        string phone
        string email
        string status
    }

    AUDIT_LOGS {
        uuid id PK
        uuid tenant_id FK
        uuid user_id FK
        string action
        string entity_name
        jsonb details
        datetime created_at
    }
```

## Database Design Rules

1. Use UUID primary keys.
2. Use snake_case database identifiers.
3. Store timestamps in UTC.
4. Use numeric(12,2) for monetary values.
5. Include tenant_id on tenant-owned entities.
6. Apply tenant-aware foreign keys for tenant-owned relationships.
7. Enforce uniqueness of business slugs.
8. Prevent duplicate tenant memberships.
9. Maintain subscription pricing history.
10. Prevent duplicate active subscription items.
11. Validate feature dependencies.
12. Prevent overlapping pricing periods.
13. Use soft deletion where recovery is required.
14. Store file metadata in PostgreSQL.
15. Store uploaded files outside source control.
16. Maintain audit records for significant operations.
17. Apply database changes using EF Core migrations.
18. Maintain separate development and testing databases.

## Proposed Module Ownership

| Module | Tables |
|---|---|
| Identity | ASP.NET Core Identity tables |
| Tenant | tenants, tenant_members |
| Business | business_categories, business_profiles |
| Subscription | features, feature_prices, feature_dependencies, feature_limits, subscriptions, subscription_items, subscription_history |
| Website | websites, themes, media_assets |
| Catalogue | catalogue_categories, catalogue_items |
| Customer | customer_enquiries |
| Audit | audit_logs |

## Tenant Isolation Strategy

- Resolve authenticated tenant membership.
- Apply EF Core global query filters.
- Validate tenant ownership during writes.
- Use tenant-aware composite foreign keys.
- Scope private media access to authorized tenants.
- Validate isolation through automated integration tests.

## Subscription Entitlement Strategy

Effective feature access is derived from the active tenant,
subscription status, active subscription items and applicable
feature limits.

A separate entitlement projection may be introduced if measured
performance requirements justify it.

## Future Database Extensions

- Customers
- Appointments
- Appointment resources
- Inventory
- Orders
- Payments
- Invoices
- AI knowledge documents
- Conversations
- Notifications

## Design Status

Initial logical database design.

The diagram shows selected columns and relationships.
EF Core entity configurations and migrations will define
the complete physical database schema.