# Step 48 — Profile and catalogue loading

The owner workspace and public storefront now request includeCatalogue=true.
Each response reuses one profile and plan lookup. Separate endpoints remain
available. Owner membership and public visibility rules are unchanged.
Dashboard inbox loading overlaps the profile request. Catalogue and editor
thumbnails use native lazy loading and asynchronous decoding.

## Local measurement

Run the Chrome suite against a seeded test Release API on localhost 7144 with
FLEXORA_RELEASE_TEST=1, FLEXORA_PERF=1 and a new FLEXORA_E2E_SLUG. The owner
scenario compares two parallel GETs with a combined GET in the same process.
Playwright times requests through body consumption. Each group discards three
warmups and takes the median of nine samples. The existing pair runs first.

| Data | Parallel pair | Combined |
| --- | ---: | ---: |
| Owner profile and catalogue | 34.0 ms | 25.5 ms |
| Public site and catalogue | 26.4 ms | 20.8 ms |

The separate pre-change run measured 30.5 and 26.8 ms respectively. These
small local samples do not estimate production performance, rendering time,
peak memory or total page requests. The initial Angular bundle was 291.69 kB.

Release .NET tests and Angular production build passed. Four Chrome scenarios
passed including the owner and visitor flows. Admin responses were simulated.
The integration fixture updates one item in place. An initial count assertion
was corrected to check its exact ID, owner retention and public exclusion
when disabled. Test browser runs leave synthetic businesses in flexora_test.
Restart the development API before loading the updated Angular client.
