# Business directory and sector workflows

Open Businesses on the homepage. Filter by category or search by business name or slug. Published sites with active website access appear separately from fictional examples. The gallery works even on an empty database. Use Explore designs to switch between three layout families and five theme presets in each sector.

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
- Browser checks on the Windows demo exercise all 105 gallery combinations at 375px, catalogue chat, and a pickup request through to the owner inbox. Admin browser responses are simulated.
- Only the bakery request was exercised end to end. The gallery checks verify selection and page width, not a visual review of every design.

![Bakery design gallery](../screenshots/industry-gallery.png)