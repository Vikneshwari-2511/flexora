# Step 44C — Isolation and gallery entitlement regression

Extended SessionsEnforceCsrfAndMembership in BrowserTests.cs using two
separately registered owners with different businesses and authenticated sessions.

- AC-004. Both owners list only their own business and can read its profile.
  Requests for the other profile, subscription, inbox and publish action return
  404. The second owner cannot use the first pricing token for the same feature
  selection (409), and their plan remains None.
- AC-005. An owner without a plan cannot upload a gallery photo (403).
  Basic subscribers at or above the 10-photo limit cannot upload more (409).
- AC-006/007. Upgrade makes the retained eleventh image public again without
  uploading it. Its bytes match the private original. Downgrade hides the
  public URL again while owner access retains the original bytes. Another
  business owner cannot fetch the private image. Seven history rows remain
  after the full plan cycle.

Release run on local flexora_test passed 330 unit and 5 integration tests
with zero skips. The existing fixture cleans up both businesses. No browser
run was needed for these API-only test edits.

Scope covers Basic Website and Extended Gallery. The other eight catalogue
add-ons are pricing simulations. This run does not establish enforcement
for future booking, commerce, staff, CRM, inventory, admin or AI operations.
