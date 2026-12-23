# Customer enquiries

Use HTTPS and [the browser CSRF flow](browser-onboarding.md). Anonymous visitors
can GET /api/v1/auth/csrf and send the response token in X-XSRF-TOKEN with the
matching cookie. An account is unnecessary for submitting the form.

POST /api/v1/public/{slug}/enquiries

```json
{
  "name": "Priya",
  "phone": "+919000000000",
  "message": "Can I collect my order on Saturday?"
}
```

Name (100 characters) and message (2000) are required. Supply an email address
or 7–15 phone digits with optional leading +. Add itemId from the business's
public catalogue to ask about a specific product or service. Visible sold-out
items accept enquiries. The server preserves the submitted item's name even
after removal. Render all visitor text as plain text.

The site must be active, published and entitled to WEBSITE. The slug determines
the destination. Unknown, hidden or out-of-plan items return 404. A successful
request returns 204 without revealing customer details. Leave the optional
honeypot field website blank. A filled value returns 204 without saving.
Submissions have a 32 KiB request limit and a fixed 10-attempt window per minute
per remote IP across sites on one API instance. Excess attempts return 429.
This in-memory counter resets on restart. Configure trusted proxy handling
before deploying behind a reverse proxy.

## Active business owner

- GET /api/v1/enquiries/{businessId}?status=New&page=1&size=20 returns total,
  page, size and items, newest first. Omit status to include all. Maximum size is 100.
- PATCH /api/v1/enquiries/{businessId}/{enquiryId}/status with
  {"status":"Contacted"} returns 204. Allowed values are New, Contacted,
  Converted and Closed. Owners may correct a status or reopen a conversation.

An active owner retains access to existing enquiries after unpublishing or
pausing the plan. Submissions are stored in PostgreSQL. No notifications are sent.
Apply the CustomerEnquiries migration before running the API.
