# Step 40 · Owner dashboard and storefront

Acceptance criteria: an owner can activate a plan, save business content,
publish a site, receive an enquiry from a separate visitor and take the site
offline again. The owner and visitor must both be able to use a phone viewport.

The Angular dashboard uses the existing HTTPS API. Visitor pages use the public
profile and catalogue endpoints. Owner previews hide disabled listings and
respect public display limits. No database migration was necessary.

Verified against the local flexora_test API with installed Chrome.
An initial development-server dependency reload interrupted registration.
The next run passed. Removed the newly introduced DatePipe import and used
browser date formatting. The production build and final two Playwright tests
passed. No deployment was attempted.

The expanded flow saved a description and hours, uploaded a logo, gallery photo
and product cover, published a test bakery, opened a separate mobile browser
session and sent a product enquiry. The owner marked it Contacted, verified it
on the overview and unpublished. Reloading the visitor page confirmed it was
unavailable. Checked 375px layout width on the storefront and dashboard.
The test removed sample media and listings. All three synthetic accounts and
their two businesses were removed from the isolated database after testing.

[Desktop](../screenshots/step40-dashboard.png) · [Mobile](../screenshots/step40-mobile.png)
