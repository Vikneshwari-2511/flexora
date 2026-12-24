# Codex task briefs

Retrospective summaries of developer requests and subsequent work. These are paraphrases, not verbatim prompt transcripts.

| Developer direction | Codex contribution | Verification |
| --- | --- | --- |
| Let a business start small and select only the facilities it needs. | Helped turn the idea into a base plan, optional features, quote calculation and acceptance examples. | [Pricing review](../reviews/subscription-pricing.md) |
| Review the existing .NET solution and continue from database integration using only a test database. | Reviewed mappings, configured PostgreSQL and checked persistence and tenant boundaries. | [Database review](../reviews/postgres-integration.md) |
| Test the app directly. | Used isolated Chrome sessions to check registration, session persistence, storefront publication, visitor enquiries and exports. | [Session checks](../reviews/step42-regression.md) · [Exports](../reviews/step45-export.md) |
| Keep the challenge demo free to run. | Packaged Angular with ASP.NET Core, a local database launcher and a checksum. | [Release review](../reviews/step50-windows-demo.md) |

The developer supplied the business problem, budget, technology preferences and test-only database boundary. The workflow began with guided manual steps. Later the developer delegated implementation, testing and local commits. Publishing remained a separate step.
