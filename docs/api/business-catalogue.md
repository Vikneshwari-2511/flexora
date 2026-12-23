# Business product and service catalogue

This is the business's customer-facing collection. Flexora subscription pricing
remains at /api/v1/subscriptions/catalogue. Use [browser authentication](browser-onboarding.md)
and the CSRF header for all owner writes.

Owner base path: /api/v1/business/{id}/catalogue

| Method | Relative path | Result |
|---|---|---|
| GET | base | Plan limit and all stored items including hidden entries |
| POST | base | Create a product or service, returning 201 with its ID |
| PUT | /{itemId} | Replace all editable fields, preserving the image |
| DELETE | /{itemId} | Permanently remove the item and its cover |
| POST | /{itemId}/image | Upload or replace a multipart file named file |
| GET | /{itemId}/image | Owner preview |
| DELETE | /{itemId}/image | Remove only the cover |

Example JSON for create and replace

```json
{
  "kind": "Product",
  "name": "Chocolate cake",
  "description": "500 g",
  "price": 499.50,
  "isEnabled": true,
  "isAvailable": false
}
```

Use Product or Service. Prices are in INR with up to two decimal places.
Null means contact for price and zero means free. Disabled items are private.
An enabled but unavailable item remains visible. Each item has one optional
[cover image](media.md), independent of the gallery count.

The effective MAX_CATALOGUE_ITEMS entitlement limits stored entries, including
disabled ones. Basic Website includes five. A full catalogue returns 409.
A plan change does not erase data. The public list shows the earliest enabled
items up to the current limit. Owners can review or remove retained data while
their plan is paused. Creation, edits and uploads require website access.

GET /api/v1/public/{slug}/catalogue returns an array of public cards with
imageUrl when present. The list and image routes require a published profile,
active business and website entitlement. Each image request checks visibility.
Apply the BusinessCatalogue migration before running against a new database.
