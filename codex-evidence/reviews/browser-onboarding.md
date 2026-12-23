# Step 33 · Browser onboarding · 2026-12-23

Reviewed the architecture decision for cookie sessions, onboarding requirements,
existing Identity model, tenant filters and audit interceptors.

Implemented account registration, session endpoints, active membership lookup
and atomic business creation. Added an explicit category seed command.

The first HTTP test found that a missing CSRF token resulted in 500. Registering
MVC view services supplied the antiforgery filter required by the controller policy.
The rerun verified 400 for missing tokens, 401 for anonymous access or a wrong
password, successful sign-in, owner creation, duplicate slug rejection, no access
from a second user, membership revocation and logout.

Verification used dotnet test Flexora.slnx --no-restore with a local PostgreSQL
test connection. 313 unit tests and two integration tests passed. The browser
test uses two in-process HTTP clients with separate cookie containers.
Angular browser automation and production email verification are outside this step.
