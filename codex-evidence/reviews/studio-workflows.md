# Studio verification · 28 December 2026

- Release tests against dedicated PostgreSQL passed 330 unit and 7 integration tests. BrowserTests includes the platform login requirement, cross-tenant reference access, stale approval, gallery retention, duplicate slot, duplicate booking and one-way collection checks.
- The first booking check exposed an outdated enquiry count. One accepted appointment adds one enquiry. A second submission for the same time returns conflict. The expected subscription history now includes the two booking plan changes.
- Playwright passed 5 scenarios including 360 mobile gallery combinations. An earlier registration timeout did not recur on two full reruns. Browser platform controls use simulated responses. API integration tests exercise real authorization.
- Development Swagger and the OpenAPI document responded successfully. Local MiniLM matched “When do you close today?” to hours.
- Built the Windows x64 archive. External Razorpay checkout needs a pair of test keys and remains unverified. The ZIP was built without model weights.
