# Business logo and gallery

Use the [profile API](website-profile.md) with the owner's session and CSRF token.
The base path is /api/v1/business/{id}/profile.

| Method | Relative path | Result |
|---|---|---|
| POST | /media/logo | Replace the current logo |
| POST | /media/gallery | Append one photo in display order |
| GET | /media/{mediaId} | Owner-only WebP preview |
| DELETE | /media/{mediaId} | Remove a logo or photo |
| GET | (profile root) | logoMediaId, gallery IDs, galleryLimit and preview URLs in content |

Send multipart/form-data with one field named file. Success returns 201 with
mediaId and url. Uploads require an active WEBSITE entitlement. The logo does
not consume a gallery slot. A full gallery returns 409. Owners can still
preview and delete their own files after a plan pause.

Accept still JPEG, PNG or WebP up to 5 MiB, 12 million pixels, and 8192 pixels
per dimension. Validate by decoding the contents. Re-encode as WebP, fitting
the long side to 512 pixels for logos or 1600 for gallery photos without
enlarging. The original file and filename are not stored.

GET /api/v1/public/{slug} includes logoUrl and galleryUrls. Each public URL
rechecks publication, tenant status, entitlement and gallery position.
Unpublishing blocks further requests. Copies already downloaded cannot be revoked.
Changes to published content are immediately visible. Downgrading retains the
full gallery privately. Only the first permitted images are public. Removing
a visible photo promotes the next retained image into the visible set.

## Operations

Apply the ProfileGallery migration before starting the API. Windows defaults
to %LOCALAPPDATA%\AGAM\Flexora\media. Override Media__Root with an absolute,
private, writable directory outside the repository and any static web root.
Use a separate directory per environment. Back up the database and this
directory together. PostgreSQL stores IDs, not image bytes.

Writes share the tenant transaction lock with plan confirmation. File storage
and PostgreSQL cannot commit atomically. A crash or filesystem error may leave
an unreferenced file. Review cleanup warnings and compare stored IDs against
current profile references before any manual cleanup. The storage interface
can be replaced for multi-host deployments. The tested runtime is Windows.
Linux deployments need matching SkiaSharp native assets.
