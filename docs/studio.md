# Flexora Studio

Use synthetic data only. In Development, open /swagger/index.html on the API. Start with the dedicated database described in [local Postgres](database/local-postgres.md). Run the test setup after pulling new migrations and categories.

## Owner walkthrough

1. Choose a category and preview three designs with five pastel and five solid palettes each. Non-bakery sectors share the underlying layout families.
2. Select Website (₹199), add Payment Integration (₹298 total), or include Advanced Admin (₹397 total). Preview and confirm the simulated subscription. Gallery count is unrestricted by plan. Per-file validation and available storage still apply.
3. Publish with a WhatsApp number and an available priced item. Submit an enquiry from a private window. Check the owner inbox.
4. Under Business tools send a brief and HTTPS URL or attach an image or HTML up to 5 MiB. The operator uses /admin/login with the account configured by Platform:AdminUserId. In /platform open Review requests. Treat downloads as untrusted. Assign Arch or Spread with an accent, or reject. An assignment updates that tenant's website. Uploaded HTML never runs. A bespoke implementation beyond these layouts requires developer work.
5. In a healthcare category enable Appointment Booking separately. Offer a future slot, book from the public page, then confirm another request for that time fails. Times use the browser time zone. Keep health information out of messages.
6. Finance owners can record amounts and due dates and mark entries collected. Dashboard summaries cover the latest 500 activity rows by due date.

## Optional integrations

In Visual Studio use Manage User Secrets on Flexora.API. Set Razorpay:KeyId (rzp_test_ prefix) and Razorpay:KeySecret locally and restart. All tenants share this sandbox gateway. For bridal bookings, create separate advance and balance links from Business tools. Pending bookings are checked automatically. Subscription billing remains simulated. Never commit credentials.

Run ./scripts/install-assistant.ps1 and restart the API for local English intent matching using [quantized MiniLM](https://huggingface.co/Xenova/all-MiniLM-L6-v2). The model selects supported FAQ topics. Responses use predefined text. The fallback works without a model. The Windows demo archive excludes weights.

### Razorpay Test Mode webhook

Set Razorpay:WebhookSecret in API user secrets to a dedicated random secret, restart, then configure the same secret in the Razorpay Test Mode dashboard. Subscribe to payment_link.paid at https://YOUR-PUBLIC-API/api/v1/webhooks/razorpay. Localhost cannot receive direct provider deliveries. Keep API keys and webhook secrets out of Git.

A matching signed event updates the pending payment even with the dashboard closed. Verify delivery via HTTP 204 and a paid receipt with Business tools closed to isolate webhook delivery. Repeat delivery must leave totals unchanged. Without a configured secret the endpoint returns 503. While visible, bridal Business tools checks one pending booking every 12 seconds in rotation and on tab return, consulting the provider if still pending.
