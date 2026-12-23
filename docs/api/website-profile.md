# Business profile and publication

Use [browser authentication](browser-onboarding.md) and send the CSRF header on every
PUT and POST. The business owner can preview at GET /api/v1/business/{id}/profile.
The response includes categoryId, isPublished, websiteEnabled and content. Use
GET /api/v1/business/categories for available category IDs.

PUT /api/v1/business/{id}/profile replaces the editable fields. Omitted optional
fields are cleared. Use the actual category ID returned by the API.

```json
{
  "name": "Chennai Studio",
  "categoryId": "11111111-1111-1111-1111-111111111111",
  "description": "வணக்கம்",
  "email": "studio@example.com",
  "phone": "+919000000001",
  "whatsAppNumber": "+919000000002",
  "address": { "city": "Chennai", "country": "India" },
  "socialLinks": { "website": "https://example.com" },
  "timeZone": "Asia/Kolkata",
  "workingHours": [
    { "day": 1, "openingTime": "09:00:00", "closingTime": "17:00:00" },
    { "day": 0, "isClosed": true }
  ]
}
```

Use international WhatsApp numbers including the country code. The API builds
a click-to-chat URL. It sends no messages. Social links require HTTPS.
Days run from Sunday (0) through Saturday (6), one entry per day.

- POST /api/v1/business/{id}/profile/publish makes the saved content public.
- POST /api/v1/business/{id}/profile/unpublish hides it without deleting the data.
- GET /api/v1/public/{slug} returns public JSON without authentication.

Every profile starts private. All fields in content, including address and contact
information, are public once published. Edits to a published profile are live
immediately. Unpublish first to edit privately. Editing and publishing require
WEBSITE entitlement. Owners may still preview and unpublish a paused plan.
Inactive tenants, unavailable plans and unpublished profiles return 404 publicly.
Restoring access can make previously published content visible again.
The browser website renderer and media uploads are separate features.
