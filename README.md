# Flexora by AGAM

**A small business website that can grow, shrink or go offline without losing its content.**

A bakery can start with a ₹199 monthly website, add ₹49 for a larger gallery during wedding season, then return to the basic plan. The eleventh photo disappears from public view on downgrade. Upgrade again and the same photo returns without another upload.

[Run the demo](#run-the-demo) · [Business directory and design gallery](codex-evidence/reviews/industry-experiences.md) · [Judge walkthrough](docs/demo.md) · [Codex evidence](codex-evidence/README.md) · [Architecture](docs/architecture/runtime.md) · [AGENTS.md](AGENTS.md)

![Flexora landing page with an illustrated bakery](codex-evidence/screenshots/step46-landing.png)

## Why this exists

In freelance conversations, prospective owners sometimes postponed a website because they were unsure how long the business would last. Flexora explores whether a small monthly commitment and an easy exit make that first step easier. The prices are demo values. Willingness to pay still needs [customer research](docs/research/problem-statement.md).

## Run the demo

Use Windows x64 with the .NET 10 SDK, PostgreSQL 17 command-line tools and a browser. The packaged app serves Angular and the API together. No paid services or card are required.

1. Get the Windows ZIP from the project author or [build it from source](#build-the-windows-zip). Extract the complete folder.
2. Run `dotnet dev-certs https --trust` once for local HTTPS.
3. Open `Start-Flexora.cmd`. If PostgreSQL is installed outside the standard folder, follow the [launcher instructions](scripts/release/README.txt).
4. Visit [Flexora on localhost](https://localhost:7443/), register a test account and try the [sample bakery](docs/demo.md).
5. Press Enter in the launcher console to stop the app and its private database. Data stays under `%LOCALAPPDATA%\AGAM\FlexoraDemo`.

Use synthetic records. The launcher initializes its own database on loopback port 55435. It seeds categories and feature prices. You create the business and account.

## What the demo covers

| Area | Working behaviour |
| --- | --- |
| Owner workspace | Register, create businesses, edit details, upload media and manage a catalogue |
| Website builder | Pick a template, colour, font and banner. Preview layouts, add Tamil content, publish or unpublish |
| Customer enquiries | Submit a question from a public site and track it in the owner's inbox |
| Subscription | Preview a server-calculated quote, change gallery access, cancel and re-subscribe |
| Data portability | Download profile JSON, catalogue CSV and enquiry CSV even after cancelling. Save image files separately |
| Platform administration | View aggregate metrics, suspend, deactivate or restore a business with [explicit operator access](codex-evidence/reviews/platform-admin.md) |

Billing is simulated. Basic Website and Extended Gallery have working access limits. The other eight add-ons are pricing demonstrations. Live payments, AI services, bookings and independent hosting are outside this release.

## Build the Windows ZIP

From a clean checkout with PowerShell 7.3+, Node.js 24, npm and the .NET 10 SDK, run from the repository root:

```powershell
./scripts/build-demo.ps1
```

The build runs npm ci and restores .NET packages. It writes `artifacts/Flexora-Windows-x64.zip` and a SHA256 file. A manual dispatch of [Flexora CI](.github/workflows/ci.yml) also defines a packaging job after both build jobs pass. The binaries are excluded from Git.

## Engineering and verification

Angular 22, ASP.NET Core 10, EF Core, Identity and PostgreSQL 17. A shared database uses tenant-scoped queries and write checks. The local demo stores processed images on disk.

- [Architecture and request flow](docs/architecture/runtime.md) · [Schema](docs/database/ERD.md) · [API notes](docs/api/)
- [Test database setup](docs/database/local-postgres.md) · [Test results and reproduction](docs/testing/verification.md)
- [Requirements](docs/requirements/PRD.md) · [Design decisions](docs/decisions/) · [Development history](codex-evidence/development-log.md)

The last local release checks passed 330 unit tests, 7 integration tests and 4 Chrome scenarios. One Chrome scenario uses simulated admin responses. Hosted CI and a second-machine install still need verification.
