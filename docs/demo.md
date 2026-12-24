# Demo guide · Little Crumb

Start with the [Windows instructions](../scripts/release/README.txt). Use one window for the owner and a private window for the visitor. All payments are simulated.

| Step | Action | Expected result |
| --- | --- | --- |
| 1 | Open Explore pricing and select Extended gallery | The monthly estimate changes from ₹199 to ₹248 |
| 2 | Register, enter Little Crumb, choose Bakery and pick an unused slug such as little-crumb | A new business workspace opens |
| 3 | Select Extended Gallery, preview the quote and confirm the demo plan | The plan becomes active. No payment is taken |
| 4 | Add a description and a product such as Banana bread at ₹180. Choose a template in Website and save the design | Preview shows the business and product |
| 5 | Publish and open /site/little-crumb in the visitor window, using your actual slug | The visitor sees the storefront without signing in |
| 6 | Send “Is pickup available?” with synthetic contact details. Open Enquiries as the owner and set Contacted | The owner sees and updates the visitor's message |
| 7 | Cancel the subscription and refresh the visitor window | The public site becomes unavailable |
| 8 | Open Export data and download enquiries.csv | The earlier message remains available to the owner |
| 9 | Preview and confirm a new plan, then refresh the visitor window | The previously published site returns |

## Optional gallery demonstration

While Extended Gallery is active, upload 11 small images you have permission to use. Switch to the base plan. The first ten remain public and the owner retains the eleventh. Re-enable Extended Gallery to restore it. The [automated test](../codex-evidence/reviews/step44c-isolation.md) compares the restored bytes with the original.

## Before sharing a recording

Use fake contact details, hide local paths and keep credentials out of the recording. Show the pricing change, visitor experience and post-cancellation download. Describe the pricing-only add-ons as future work.
