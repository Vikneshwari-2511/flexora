# Step 36 · Local media and gallery

Reviewed AD-010 and the downgrade requirement. The ProfileGallery migration
adds an ordered UUID array with an empty default. Applied only to flexora_test.
Local storage uses tenant and media IDs. Each read checks live access.

Ran dotnet test Flexora.slnx --no-restore with the isolated PostgreSQL test
connection. All 317 unit tests and five integration tests passed on Windows.
The HTTP scenario uses a dedicated temporary directory and synthetic images.

- Invalid bytes labelled PNG returned 400. JPEG, PNG and WebP resize tests
  produced 512 by 128 WebP from a 1024 by 256 input.
- Replacing a logo invalidated the old URL. A second tenant could not
  upload, read or delete another tenant's images.
- Two requests competed for slot ten. Exactly one succeeded and one returned
  409. Unit tests covered both 10 and 50 item boundaries.
- An eleventh photo uploaded after upgrading remained stored after downgrade.
  The visitor could only see ten. Removing the first exposed the next retained
  photo and invalidated the deleted URL.
- Unpublishing and pausing blocked previously accessible logo URLs.

No paid storage provider or live customer files were used. Filesystem crash
recovery and multi-host storage were not tested.
