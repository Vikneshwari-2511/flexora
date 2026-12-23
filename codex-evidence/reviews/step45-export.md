# Step 45 — Business data portability (FR-074 to FR-076)

Open Dashboard → Export data as an active business owner. A paid plan is
not required. GET /api/v1/business/{id}/profile/export/{file} returns:

- profile.json with version, publication flag and content including design,
  business contacts, hours and authenticated media references.
- catalogue.csv with all saved items including disabled entries and image IDs.
- enquiries.csv with contact details, messages, linked items and status.

Downloads include personal data. Store privately. Images are not bundled.
The server streams CSV with a UTF-8 BOM and quotes every data field. Formula-like
values including international phone numbers receive an apostrophe prefix.
The browser buffers each file before saving. Large exports have not been load tested.

Release tests on flexora_test passed 330 unit and 5 integration tests including
anonymous denial, cross-owner denial, empty second inbox, Tamil content,
price, phone text prefix and no-store headers. Angular production build passed.
An initial Chrome link download was cancelled. Switching to validated blob
responses let the dashboard report failures. The final Chrome run passed all
three scenarios in 33.2 seconds. The real owner flow read back three downloaded
files after cancellation against the isolated 7144 API. Admin responses were
simulated. Browser fixtures remain in the local test database.
