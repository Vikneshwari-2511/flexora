# Flexora
### by AGAM

> Choose What You Need. Pay for What You Use.

Flexora is a modular, multi-tenant SaaS platform designed to help small
businesses establish and manage their digital presence with minimal
upfront investment.

Business owners can select the features they need, manage their
subscriptions and expand their digital capabilities as their businesses
grow.

## Windows demo

The local demo uses the .NET 10 SDK and PostgreSQL 17 tools on Windows x64.
No cloud account or subscription payment is required. See the
[launch guide and sample bakery walkthrough](scripts/release/README.txt).

To package from the repository root with PowerShell 7.3+, Node 24 and the
.NET 10 SDK, run:

```powershell
./scripts/build-demo.ps1
```

The build uses npm ci and dotnet restore. Use a clean checkout or stop
the Angular dev server first. The ZIP and SHA256 file appear in artifacts/.
Alternatively, manually dispatch Flexora CI and download the windows demo
artifact after all jobs succeed. Extract the inner ZIP before launching.

## Project Status

🚧 Under Active Development

## Problem Statement

Many aspiring entrepreneurs and small business owners hesitate to
invest in custom websites or applications during the early stages of
their businesses.

Common challenges include:

- High upfront development costs.
- Uncertainty about long-term business viability.
- Paying for unnecessary software features.
- Dependency on developers for routine content updates.
- Difficulty expanding existing digital infrastructure.
- Limited technical knowledge.

These challenges can delay the adoption of digital business tools.

## Proposed Solution

Flexora enables business owners to:

- Create a business website with minimal initial investment.
- Customize their digital presence without coding.
- Subscribe to individual features.
- Upgrade or downgrade their subscriptions.
- Manage business operations from a centralized dashboard.
- Export their business data.
- Transition to an independent application when required.

## Product Vision

Start small. Grow at your own pace.

Flexora aims to provide entrepreneurs with the flexibility to adopt
digital tools according to their current business needs and financial
capacity.

## Core Modules

| Module | Description | Status |
|---|---|---|
| Identity | Authentication and authorization | Planned |
| Tenant Management | Independent business environments | Planned |
| Subscription Engine | Modular subscriptions and pricing | Planned |
| Website Builder | Configurable business websites | Planned |
| Business Management | Business profiles and settings | Planned |
| Catalogue | Products and services | Planned |
| Customer Management | Customer records and enquiries | Planned |
| Booking | Appointment management | Planned |
| Feature Entitlements | Subscription-based feature access | Planned |
| AI Assistant | Business-specific customer assistance | Future |
| E-Commerce | Product ordering and checkout | Future |
| Payments | Payment gateway integration | Future |

## Target Businesses

- Bridal Makeup Studios
- Bakeries
- Rental Jewellery Stores
- Boutiques
- Travel Agencies
- Vehicle Service Centres
- Freelancers
- Other Small and Medium Businesses

## Technology Stack

| Layer | Technology |
|---|---|
| Backend | ASP.NET Core Web API |
| Frontend | Angular |
| Programming Languages | C#, TypeScript |
| Database | PostgreSQL 17 |
| ORM | Entity Framework Core |
| Authentication | ASP.NET Core Identity |
| Architecture | Modular Monolith |
| Backend Design | Clean Architecture principles |
| API Style | REST |
| Version Control | Git and GitHub |
| CI/CD | GitHub Actions |
| Development Assistant | OpenAI Codex |

## Architecture

```text
           Angular Application
                    |
              REST API
                    |
           ASP.NET Core API
                    |
            Application Layer
                    |
              Domain Layer

          Infrastructure Layer
                    |
           Entity Framework Core
                    |
              PostgreSQL
```

## Repository Structure

```text
Flexora/
├── backend/
├── frontend/
├── docs/
├── codex-evidence/
├── scripts/
├── .github/
├── AGENTS.md
├── README.md
└── .gitignore
```

## Development Principles

- Tenant data isolation
- Modular and maintainable architecture
- Secure application development
- Server-side authorization
- Subscription-based feature entitlements
- Automated testing
- Transparent pricing
- Data portability
- Cost-efficient infrastructure

## Development Roadmap

- [ ] Problem research and requirements analysis
- [ ] System architecture and database design
- [ ] Project initialization
- [ ] Authentication and authorization
- [ ] Multi-tenant architecture
- [ ] Business onboarding
- [ ] Subscription and pricing engine
- [ ] Dynamic business websites
- [ ] Business administration
- [ ] Customer enquiries and appointments
- [ ] Automated testing
- [ ] CI/CD automation
- [ ] Runnable release

## Development with Codex

This project is being developed as part of the
Codex 1-Month Build Challenge.

Development decisions, Codex usage, model selection,
reasoning-effort choices, testing results and lifecycle evidence
will be documented in the `codex-evidence` directory.

## Getting Started

Installation instructions, database configuration and local
development setup will be added as implementation progresses.

## Documentation

- [Development Documentation](./docs/)
- [Codex Evidence Pack](./codex-evidence/)
- [Codex Instructions](./AGENTS.md)

---

**Flexora by AGAM**

Empowering small businesses to start small and grow independently.