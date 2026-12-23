# Step 47 — API security review

## Decisions

- Require authentication by default on mapped controllers. Explicit public actions
  serve registration, login, CSRF token issuance and published storefronts.
  Removed the template weather endpoint. The HTTP sample checks development readiness.
- Use separate fixed windows per remote IP per API instance. Registration permits
  5 requests per minute, login 15 and public enquiries 10. Rejections return 429.
  Registration and login each accept at most 16 KiB. Existing Identity lockout remains.
- Send nosniff, no-referrer and DENY framing headers on HTTPS API responses.
  Enable HSTS in Production. The frontend host needs its own response policy.
- Reviewed session cookies, CSRF validation, owner membership, platform ID checks,
  export access, upload limits, image decoding and tenant-scoped media storage.
  No tracked secret files matched the filename checks. This does not cover
  embedded values or repository history.

## Before public deployment

Configure allowed host names, TLS termination and trusted proxy addresses for
the chosen host. Without client IP forwarding, visitors behind a proxy share
the same quotas. Review these limits with real traffic. Multi-instance deployments
need coordinated throttling. Keep the Angular development proxy and its disabled
upstream certificate check local. Never ship the test DB connection or local keys.

## Verification

Release tests passed on the local test setup (330 unit and 7 integration, none
skipped). ApiPolicyTests uses an in-process server for production headers,
anonymous access denial, absent development routes and separate rate limits.
The quota test sends empty requests without credentials. BrowserTests uses
the dedicated PostgreSQL test database to verify normal authenticated and
public workflows. No public deployment or independent penetration test was performed.

Four Chrome scenarios passed in 26.5 seconds. The owner flow ran against the
isolated Release API. Platform admin UI responses were simulated. A synthetic
business remains in the local test database.
