# Step 44 — MVP gap review

The [PRD](../../docs/requirements/PRD.md) lists 85 functional requirements.
This review maps the 45 P0 requirements to implementation areas. A code path
alone does not establish acceptance. P1 and P2 remain outside this pass.

| FR identifiers | Implementation and open checks |
| --- | --- |
| 001–004 | AuthController, SessionSetup and owner role checks. Registration and session tests exist. Check staff workflows separately. |
| 008–010 | BusinessController, WebsiteAccess and tenant filters. BrowserTests covers duplicate slug and other-user denial. Repeat with two business owners for AC-004. |
| 011–012 | PlatformController now supports explicit deactivation and restoration alongside suspension. Admin action retains records and stores DeactivatedAt. |
| 015–019, 021–022 | ProfileInput, ProfileController and editor cover name, description, contact, address, logo, social links and category. Verify optional fields round-trip in browser. |
| 023–031 | SubscriptionsController, Studio, subscription history and entitlement services. Tests cover ₹199 to ₹248 and back, gallery limits and history count. Verify each advertised add-on against protected actions. |
| 032 | Gap. Subscription.Cancel exists but owner API and UI are missing. Cancelled plans reject pricing previews. Cover access loss, history, data retention and subsequent re-subscription before enabling the action. |
| 036–039, 041–043 | Website designer, gallery, storefront and publish controls. See step 41 and 42 evidence. |
| 047–052 | Catalogue endpoints and workspace controls. Verify image replacement and visibility changes with a separate visitor. |
| 055–057 | Enquiry submission, owner inbox and status update covered by browser flow. |
| 068–070 | Studio, platform and subscription summary. Live admin session still needs verification. |

## Verification

Release .NET run passed 330 unit and 5 integration tests with no skips.
The HTTP test checks owner denial, deactivation timestamp, blocked business
access, duplicate deactivation conflict, restoration and timestamp clearing.
Angular production build and the targeted mocked platform Chrome test passed.
No real business was deactivated. AC-010 still needs a clean-machine release run.
