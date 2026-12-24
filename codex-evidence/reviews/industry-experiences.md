# Business directory and sector workflows

Open Businesses on the homepage. Filter by category or search by business name or slug. Published sites with active website access appear separately from fictional examples. The gallery works even on an empty database. Use Explore designs to switch between three layout families and five solid and five pastel presets in each sector.

The owner designer persists the existing template, font and colour fields. This keeps older custom colours usable. The layouts share structure across sectors, with category illustrations, composition, catalogue and request controls. Motion respects reduced-motion preferences.

| Business | Visitor request |
| --- | --- |
| Bakery | Pickup date, quantity and preferences |
| Bridal makeup | Date, venue and ceremony |
| Jewellery rental | Rental dates and selection |
| Travel | Date, route and passengers |
| Bike shop | Date, bike model and service |
| Finance | Callback date, time and topic |
| Other | Date, location and requirements |

The request travels as a labelled enquiry message. Owners review availability and respond manually. No bookings, stock reservations, transfers or messages are sent automatically. The Help assistant matches keywords locally against public data. It has no AI provider or external chat service.

## Verification

- Release tests passed with 330 unit and 7 integration cases, including directory visibility after subscription cancellation.
- Browser checks on the Windows demo exercise all 210 gallery combinations at 375px, catalogue chat, and a pickup request through to the owner inbox. Admin browser responses are simulated.
- Only the bakery request was exercised end to end. The gallery checks verify selection and page width, not a visual review of every design.

![Bakery design gallery](../screenshots/industry-gallery.png)
## Bakery design 1 — Maavu

The first Bakery layout uses the existing Classic key. Choose Butter to reproduce the yellow reference or select any other preset. Existing sites keep their saved colour. The source bakery HTML supplied by the project owner provided the pastry and photography assets. Fonts are bundled locally. The Angular implementation uses the owner catalogue, hours, gallery and enquiry pipeline. The sample cart, checkout, newsletter, fixed opening claims and branch addresses are excluded.

[Butter](../screenshots/maavu1200.png) · [Blush](../screenshots/maavu1180.png) · [Mobile](../screenshots/maavu375.png)

## Bakery design 2 — Sweet Bakery

Choose Bakery → Sweet Bakery in the design gallery. Studio is the saved layout key. The design adapts the supplied cream and blue reference with a curved photo, bakery logo and menu search. The cupcake photograph comes from the supplied Maavu HTML. No remote assets are required.

A merchant banner takes priority. Otherwise the first available item with an image is featured, with a price only when that item has a listed price. A decorative cupcake fallback has no price. Search filters the public catalogue by name and description. Show all restores the menu without changing the enquiry form.

[Desktop](../screenshots/sweet1200.png) · [Mobile](../screenshots/sweet375.png) · [Blush](../screenshots/sweet1180.png)
