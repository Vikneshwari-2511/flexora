# Step 50 — Local Windows demo

The LocalDemo environment serves Angular and the API over HTTPS on localhost
port 7443. It restricts automatic migrations to the dedicated local database
flexora_demo_test on port 55435. The launcher creates a private PostgreSQL
cluster, stores its database key protected by the current Windows user, seeds
features and categories and stops both services when Enter is pressed.

The initial ZIP launched with a new database. Removed other platform binaries
and debug symbols from the package. Extracted the final ZIP to a different
folder, verified its SHA256, started it against the persisted demo cluster and
repeated all four Chrome scenarios with certificate validation enabled.
The admin UI scenario used simulated responses. The real owner flow included
registration, publishing, enquiry, downloads and re-subscription. Synthetic
records remain in the local demo database only, outside the ZIP.

Release .NET tests passed (330 unit, 7 integration). Local packaging reused
installed dependencies. The manual GitHub packaging job and installation on
a second Windows machine are unverified. No public release was uploaded.

To repeat the browser tests, start the extracted demo and set
FLEXORA_PACKAGED_DEMO=1 and FLEXORA_E2E_SLUG to a fresh slug in the frontend
test shell. Leave FLEXORA_RELEASE_TEST unset and run npm test.
