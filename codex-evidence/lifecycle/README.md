# Eight stages of Flexora

This retrospective uses project labels for the intermediate stages. The links connect decisions to work in the repository. Short hashes can be inspected with `git show <hash>`.

| Stage | What changed and why | Evidence | Commit |
| --- | --- | --- | --- |
| 1. Understand | A freelancer heard owners delay buying a website. The working hypothesis was reluctance to invest while testing demand. Interviews remain open. | [Problem](../../docs/research/problem-statement.md) · [Interview guide](../../docs/research/customer-interview.md) | `7c235f4` |
| 2. Plan | Translate flexibility into testable outcomes. A website plus gallery must total ₹248. Downgrading must retain photos. | [PRD and acceptance criteria](../../docs/requirements/PRD.md) | `6dcbf56` |
| 3. Design | Keep preview and confirmation on one pricing calculation. Treat feature access separately from user roles. | [Pricing decision](../../docs/decisions/ADR-001-shared-pricing-calculation.md) · [Access decision](../../docs/decisions/ADR-002-feature-entitlements.md) | `fb62fe6` |
| 4. Build | Connect tenant-scoped persistence, cookie sessions, subscriptions and the public site. Add owner exports after cancellation. | [Runtime](../../docs/architecture/runtime.md) · [Portability](../reviews/step45-export.md) | `b21164d`, `a93c09a`, `aed81f3`, `3c869f8` |
| 5. Test | Create two independently owned businesses. Check foreign access, the gallery limit and restoration of identical photo bytes. | [Isolation tests](../reviews/step44c-isolation.md) · [Test code](../../backend/Flexora/Flexora.IntegrationTests/BrowserTests.cs) | `bb33253` |
| 6. Debug | Resolve overlapping browser confirmation handlers and ambiguous status selection. After a download failed, read the exported bytes back in Chrome. | [Cancellation](../reviews/step44b-subscriptions.md) · [Export](../reviews/step45-export.md) | `3872d26`, `3c869f8` |
| 7. Review | Inspect phone layouts, tighten API defaults and compare profile queries with the same local data. | [UI](../reviews/step46-ui.md) · [API](../reviews/step47-api-security.md) · [Timing](../reviews/step48-performance.md) | `f2a18d0`, `945ae46`, `9c56793` |
| 8. Automate | Build both applications, check TRX results and package the demo. Local validation is recorded. Hosted execution awaits a run URL. | [Workflow](../../.github/workflows/ci.yml) · [CI checks](../reviews/step49-ci.md) · [ZIP verification](../reviews/step50-windows-demo.md) | `c7922b4`, `1b56299` |

## One decision across stages

An owner should be able to stop paying without losing business information. The subscription records keep prior changes. The API blocks visitor access after cancellation while the owner can still export enquiries. The browser scenario cancels, refreshes, reads the exported enquiry, then confirms a fresh plan and checks the public site again.
