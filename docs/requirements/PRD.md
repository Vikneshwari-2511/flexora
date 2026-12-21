# Product Requirements Document (PRD)

# Flexora by AGAM

| Property | Details |
|---|---|
| Document Version | 1.0 |
| Product Version | MVP 1.0 |
| Document Status | Draft |
| Product Type | Multi-Tenant Modular SaaS |
| Development Model | Solo Development |
| Development Timeline | One Month |
| Development Budget | Zero |

## 1. Product Overview

Flexora is a modular SaaS platform that enables small business
owners to establish and manage their digital presence with minimal
upfront investment.

Businesses can independently choose their required features,
customize their websites and expand their subscriptions as
their operational needs evolve.

## 2. Product Goals

- Reduce upfront digital infrastructure investment.
- Enable self-service website creation.
- Provide flexible feature-based subscriptions.
- Support multiple independent businesses.
- Reduce routine developer dependency.
- Maintain tenant data isolation.
- Support business growth and data portability.

## 3. User Roles

### 3.1 Super Admin

Responsible for managing the SaaS platform.

Capabilities:

- Manage registered businesses.
- Approve or reject business registrations.
- Activate and deactivate tenants.
- Manage available subscription features.
- Configure feature pricing.
- View platform-level statistics.
- Review platform audit logs.

### 3.2 Business Owner

Responsible for managing an individual business.

Capabilities:

- Manage business information.
- Customize website appearance.
- Manage products and services.
- Select subscription features.
- Upgrade and downgrade subscriptions.
- Manage staff and permissions.
- Manage customer enquiries.
- Manage appointments.
- Export business data.

### 3.3 Business Staff

Responsible for assigned operational activities.

Capabilities depend on assigned permissions.

Examples:

- View customer enquiries.
- Update appointment status.
- Manage catalogue items.
- View permitted reports.

### 3.4 Customer

Public user visiting a business website.

Capabilities:

- View business information.
- Browse products and services.
- View portfolio images.
- Submit enquiries.
- Request appointments.
- Access business contact information.

## 4. Functional Requirements

### Module 01 — Identity and Access Management

| ID | Requirement | Priority |
|---|---|---|
| FR-001 | User registration | P0 |
| FR-002 | User authentication | P0 |
| FR-003 | User logout | P0 |
| FR-004 | Role-based authorization | P0 |
| FR-005 | Permission-based authorization | P1 |
| FR-006 | Password recovery | P1 |
| FR-007 | Multi-factor authentication | P2 |

### Module 02 — Tenant Management

| ID | Requirement | Priority |
|---|---|---|
| FR-008 | Business registration | P0 |
| FR-009 | Unique business identifier | P0 |
| FR-010 | Tenant data isolation | P0 |
| FR-011 | Business activation | P0 |
| FR-012 | Business deactivation | P0 |
| FR-013 | Business approval workflow | P1 |
| FR-014 | Multiple staff memberships | P1 |

### Module 03 — Business Profile

| ID | Requirement | Priority |
|---|---|---|
| FR-015 | Manage business name | P0 |
| FR-016 | Manage business description | P0 |
| FR-017 | Manage contact information | P0 |
| FR-018 | Upload business logo | P0 |
| FR-019 | Configure business address | P0 |
| FR-020 | Configure working hours | P1 |
| FR-021 | Manage social media links | P0 |
| FR-022 | Select business category | P0 |

### Module 04 — Subscription Management

| ID | Requirement | Priority |
|---|---|---|
| FR-023 | View available features | P0 |
| FR-024 | Select individual features | P0 |
| FR-025 | Calculate subscription pricing | P0 |
| FR-026 | Validate feature dependencies | P0 |
| FR-027 | Activate subscription | P0 |
| FR-028 | Upgrade subscription | P0 |
| FR-029 | Downgrade subscription | P0 |
| FR-030 | Maintain subscription history | P0 |
| FR-031 | Enforce feature entitlements | P0 |
| FR-032 | Cancel subscription | P0 |
| FR-033 | Pause and resume subscription | P1 |
| FR-034 | Generate invoices | P2 |
| FR-035 | Recurring payment processing | P2 |

### Module 05 — Website Builder

| ID | Requirement | Priority |
|---|---|---|
| FR-036 | Generate business-specific website | P0 |
| FR-037 | Select website template | P0 |
| FR-038 | Customize branding colours | P0 |
| FR-039 | Manage website gallery | P0 |
| FR-040 | Configure website sections | P1 |
| FR-041 | Preview website | P0 |
| FR-042 | Publish website | P0 |
| FR-043 | Unpublish website | P0 |
| FR-044 | Tamil and English content | P1 |
| FR-045 | Custom domain mapping | P2 |
| FR-046 | Drag-and-drop website editor | P2 |

### Module 06 — Catalogue Management

| ID | Requirement | Priority |
|---|---|---|
| FR-047 | Create products and services | P0 |
| FR-048 | Update products and services | P0 |
| FR-049 | Remove catalogue items | P0 |
| FR-050 | Manage pricing | P0 |
| FR-051 | Manage catalogue images | P0 |
| FR-052 | Enable or disable catalogue items | P0 |
| FR-053 | Manage categories | P1 |
| FR-054 | Inventory management | P2 |

### Module 07 — Customer Management

| ID | Requirement | Priority |
|---|---|---|
| FR-055 | Customer enquiry submission | P0 |
| FR-056 | View customer enquiries | P0 |
| FR-057 | Update enquiry status | P0 |
| FR-058 | Customer contact history | P1 |
| FR-059 | Follow-up reminders | P1 |
| FR-060 | Customer segmentation | P2 |

### Module 08 — Appointment Management

| ID | Requirement | Priority |
|---|---|---|
| FR-061 | Configure appointment slots | P1 |
| FR-062 | Request appointments | P1 |
| FR-063 | Approve appointments | P1 |
| FR-064 | Reject appointments | P1 |
| FR-065 | Cancel appointments | P1 |
| FR-066 | Prevent double booking | P1 |
| FR-067 | Automated appointment reminders | P2 |

### Module 09 — Dashboard and Reporting

| ID | Requirement | Priority |
|---|---|---|
| FR-068 | Business dashboard | P0 |
| FR-069 | Platform administration dashboard | P0 |
| FR-070 | Subscription summary | P0 |
| FR-071 | Enquiry statistics | P1 |
| FR-072 | Advanced analytics | P2 |
| FR-073 | Report export | P2 |

### Module 10 — Data Portability

| ID | Requirement | Priority |
|---|---|---|
| FR-074 | Export business profile | P1 |
| FR-075 | Export catalogue data | P1 |
| FR-076 | Export customer enquiries | P1 |
| FR-077 | Independent application migration request | P2 |

### Module 11 — Future Capabilities

| ID | Requirement | Priority |
|---|---|---|
| FR-078 | AI business assistant | P2 |
| FR-079 | Business-specific knowledge base | P2 |
| FR-080 | AI-assisted onboarding | P2 |
| FR-081 | E-Commerce | P2 |
| FR-082 | Online payment integration | P2 |
| FR-083 | WhatsApp Business integration | P2 |
| FR-084 | Mobile application | P2 |
| FR-085 | Independent tenant deployment | P2 |

## 5. Priority Definitions

| Priority | Definition |
|---|---|
| P0 | Essential MVP requirements |
| P1 | Secondary requirements subject to available time |
| P2 | Future commercial development |

## 6. Proposed Subscription Features

| Feature Code | Feature | Monthly Price |
|---|---|---:|
| WEBSITE | Basic Website | ₹199 |
| ADVANCED_ADMIN | Advanced Admin | ₹99 |
| EXTENDED_GALLERY | Extended Gallery | ₹49 |
| BOOKING | Appointment Booking | ₹149 |
| CRM | Customer Management | ₹99 |
| STAFF | Staff Management | ₹99 |
| INVENTORY | Inventory Management | ₹149 |
| PAYMENT | Payment Integration | ₹99 |
| ECOMMERCE | E-Commerce | ₹299 |
| AI | AI Receptionist | ₹299 onwards |

Pricing is indicative and subject to customer validation
and operational cost analysis.

## 7. Basic Website Subscription

The proposed starting subscription includes:

- Business website
- Business information
- Business logo
- Contact details
- Social media links
- WhatsApp contact link
- Basic editing controls
- Ten gallery images
- Five catalogue items
- Standard website templates
- Basic customer enquiry form
- Subscription management

## 8. Business Rules

| Rule ID | Business Rule |
|---|---|
| BR-001 | Every business must have a unique identifier |
| BR-002 | Tenant-owned data must remain isolated |
| BR-003 | Business website slugs must be unique |
| BR-004 | Only authorized users may manage business data |
| BR-005 | Subscription pricing must be calculated server-side |
| BR-006 | Duplicate subscription features are prohibited |
| BR-007 | Feature dependencies must be validated |
| BR-008 | Disabled features must be inaccessible through protected APIs |
| BR-009 | Subscription changes must maintain historical records |
| BR-010 | Feature deactivation must not immediately delete existing data |
| BR-011 | Basic editing must remain available to active website subscribers |
| BR-012 | Only published websites may be publicly accessible |
| BR-013 | Inactive tenants must not expose public business content |
| BR-014 | Staff access must respect assigned permissions |
| BR-015 | Subscription prices must be configurable |
| BR-016 | Previously accepted subscription prices must remain auditable |
| BR-017 | Feature limits must be enforced on the server |
| BR-018 | Confirmed appointments must not overlap for the same resource |
| BR-019 | Customer data must not be shared across tenants without authorization |
| BR-020 | Demo billing must never initiate real financial transactions |

## 9. Subscription Lifecycle

```text
Registration
     |
     v
Plan Selection
     |
     v
Price Calculation
     |
     v
Subscription Confirmation
     |
     v
Active Subscription
     |
     +---- Upgrade
     |
     +---- Downgrade
     |
     +---- Pause
     |
     +---- Cancel
```

### MVP Billing Rules

- Use simulated subscription activation.
- Do not collect payment credentials.
- Do not initiate real payment transactions.
- Apply confirmed plan changes immediately in demo mode.
- Display the updated monthly estimate.
- Record previous and current subscription details.
- Exclude real invoicing and payment reconciliation.

## 10. Feature Dependency Rules

| Feature | Dependency |
|---|---|
| Extended Gallery | Website |
| Advanced Admin | Website |
| Appointment Booking | Website |
| Customer Management | Website |
| E-Commerce | Website and product catalogue |
| Online Payment | Compatible payment-enabled workflow |
| AI Assistant | Website and business knowledge |

The system must explain missing dependencies and additional
costs before subscription confirmation.

## 11. Non-Functional Requirements

### Security

- Enforce authentication and authorization.
- Maintain tenant isolation.
- Protect credentials and customer information.
- Validate incoming requests.
- Restrict file uploads.
- Maintain relevant audit records.

### Performance

- Use pagination for large datasets.
- Optimize database queries.
- Optimize uploaded images.
- Measure API response times.
- Establish reproducible performance tests.

### Usability

- Support responsive layouts.
- Provide clear navigation.
- Display transparent subscription pricing.
- Provide meaningful validation messages.
- Support non-technical business owners.

### Maintainability

- Follow modular architecture.
- Maintain automated tests.
- Document architectural decisions.
- Maintain consistent coding standards.
- Use version-controlled database migrations.

### Reliability

- Handle application failures gracefully.
- Maintain transactional consistency.
- Prevent duplicate operations.
- Provide repeatable application setup instructions.

## 12. MVP Acceptance Criteria

### AC-001 — Business Onboarding

Given a new business owner,
when registration and onboarding are completed,
then an independent business environment is created.

### AC-002 — Subscription Calculation

Given a business owner selects a ₹199 website
and a ₹49 extended gallery,
when the subscription is calculated,
then the monthly estimate must be ₹248.

### AC-003 — Website Publishing

Given an active business with a valid website subscription,
when the owner publishes the website,
then customers can access its public URL.

### AC-004 — Tenant Isolation

Given two independent businesses,
when an owner attempts to access another business's
private records,
then the operation must be denied.

### AC-005 — Feature Entitlement

Given a business without an active paid add-on,
when a protected add-on operation is requested,
then access must be denied.

### AC-006 — Subscription Upgrade

Given an active website subscription,
when the owner activates an additional feature,
then the feature becomes available and the price updates.

### AC-007 — Subscription Downgrade

Given an active extended gallery,
when the owner removes the add-on,
then the basic gallery limit is enforced without
immediately deleting existing images.

### AC-008 — Customer Enquiry

Given a published business website,
when a customer submits a valid enquiry,
then the enquiry appears only in the correct
business dashboard.

### AC-009 — Subscription History

Given a subscription change,
when the change is confirmed,
then the system records the previous and updated
subscription details.

### AC-010 — Local Release

Given a clean supported development environment,
when the documented setup instructions are followed,
then the application can run without paid external services.

## 13. Success Metrics

| Metric | Target |
|---|---|
| Upfront setup charge | ₹0 |
| Proposed starter subscription | ₹199/month |
| Business onboarding | Under 10 minutes |
| Feature activation | Under 1 minute |
| Demonstration businesses | Minimum 3 |
| Initial customer interviews | 5 |
| Pilot users | 2 |
| Critical tenant isolation tests | All passing |
| Mandatory paid development services | Zero |

## 14. MVP Demonstration Businesses

| Business | Primary Capability |
|---|---|
| Bridal Makeup Studio | Services and portfolio |
| Bakery | Product catalogue |
| Rental Jewellery | Collections and enquiries |

Use synthetic business and customer information unless
explicit permission is obtained.

## 15. Out of Scope for Initial Release

- Real payment processing
- Production subscription billing
- Full e-commerce checkout
- Native mobile applications
- Advanced inventory management
- Paid AI integrations
- Independent tenant deployments
- Production custom domain provisioning

## 16. Release Deliverables

- Public GitHub repository
- Meaningful Git commit history
- AGENTS.md
- Codex Evidence Pack
- Database migrations
- Sample business data
- Automated tests
- CI workflow
- Local installation instructions
- Runnable application release
- Product demonstration