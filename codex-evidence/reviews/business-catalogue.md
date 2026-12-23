# Step 37 · Product and service catalogue

Reviewed FR-047 through FR-052 and the seeded five-item website entitlement.
Added tenant-filtered catalogue records and applied BusinessCatalogue to
flexora_test only. Reused the profile storage and subscription lock.

Ran dotnet test Flexora.slnx --no-restore. All 321 unit tests and five
integration tests passed. Four new unit cases check price boundaries and
the difference between zero and an unspecified price.

Extended the existing HTTP session scenario to cover product creation,
service editing, unavailable versus hidden states, denied cross-tenant
operations, cover upload and removal, public visibility and paused access.
Two creates competed for the last slot. One returned 201 and one returned
409. Deleting an item freed capacity. No live business data was used.
