# Step 38 · Customer enquiries

Reviewed FR-055 through FR-057 and AC-008. Applied CustomerEnquiries only to
the local flexora_test database. The public slug identifies an active published
website. No tenant role is granted to the visitor. Owner operations check
active membership and use the tenant query filter.

Ran dotnet test Flexora.slnx --no-restore with the test connection.
326 unit cases and five integration cases passed. The existing browser
scenario now exercises general and product-specific requests, contact validation,
CSRF rejection, filtering, status changes, cross-account denial, hidden items,
unpublished sites, paused plans, honeypot suppression and 429 responses.
Only two intended enquiries were stored before fixture cleanup.
The original item name remained available after catalogue removal.

The test uses in-process HTTP clients. No real messages or customer data
were used. Angular rendering and distributed rate limiting were not tested.
