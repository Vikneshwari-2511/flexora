# Step 41 · Website design

Owners can customize the website in Dashboard → Website. Save design updates
a published site immediately. Mobile preview uses a narrow container. Studio
uses a split hero with a photo, Market prioritizes the catalogue, and Classic
centres the introduction. A gallery photo is eligible only within the plan limit.

PUT /api/v1/business/{id}/profile/design accepts template, brandColor,
headingFont, headline, tamilHeadline, tamilDescription and bannerId. Use the
owner cookie and CSRF token. The WebsiteDesign migration defaults existing
profiles to Classic, Modern and #006958. Apply it before running the new API.

Tamil mode switches storefront labels and owner-supplied hero content.
Blank translations fall back to the original text. No machine translation
is applied to business names, categories or product descriptions.

Verification on the local test database included 330 unit and five integration
tests, a production Angular build and two Chrome Playwright scenarios. Initial
development-server reload and registration timeouts interrupted early runs.
Removed the new lazy interop import and increased the registration wait.
Final runs verified Market selection, Studio persistence, Tamil switching,
375px width, banner selection, publishing, enquiries and unpublishing.
Removed the synthetic accounts after verification. No deployment was made.

[Designer](../screenshots/step41-designer.png) · [Tamil mobile](../screenshots/step41-tamil.png)
