# Step 39 · Angular onboarding

Built an Angular 22 standalone client with reactive forms, local fonts and an
original storefront SVG. The home page estimates demo pricing. Account actions
use the same-origin HTTPS proxy, Identity cookies and fresh antiforgery tokens.

Acceptance checks against the seeded flexora_test API and installed Chrome:

- npm run build completed successfully.
- The pricing calculator changed from INR 199 to INR 248. The 375 pixel layout
  had no horizontal overflow.
- The browser registered an account, onboarded a bakery, previewed and confirmed
  INR 248, logged out, signed in and verified an active plan with Extended Gallery.
- Both Playwright cases passed again after formatting. The two generated test
  businesses and users were removed after verification.

[Desktop](../screenshots/step39-desktop.png) · [Mobile](../screenshots/step39-mobile.png)

The test used the local development certificate with Playwright's local HTTPS
exception. No deployment or real payment took place. Profile editing, media,
catalogue, enquiry and public storefront screens are separate work.
