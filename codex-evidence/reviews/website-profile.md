# Step 35 · Business profiles and publication · 2026-12-23

Reviewed business profile value objects, publication rules BR-012 and BR-013,
and subscription entitlements. Added is_published with default false.
Applied WebsitePublication to local flexora_test only. No website was deployed.

Extended the existing HTTP integration scenario with an anonymous visitor.
Verified owner preview, Tamil text, working hours, address, HTTPS validation,
WhatsApp link formatting, denied cross-tenant edits and publication, private
defaults, unpublish, and blocked public reads while a subscription is paused.
The public payload excluded the test owner's login address and tenant ID.

The first test build exposed two incorrectly cased anonymous object properties.
After correcting them, dotnet test Flexora.slnx --no-restore passed all 314
unit tests and both PostgreSQL integration tests with no skips.
Browser rendering and media uploads are outside this test.
