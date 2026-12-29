# Bridal payment sync | 2026-12-29

Chrome, Nila Bridal Studio, Tara QA, Razorpay Test Mode. Cancelled an unintended unpaid full-package test link before retrying. With no manual verification or page refresh after checkout, the dashboard showed INR 3000 received and 9000 due, then 12000 received and zero due. Total receipts reached 36000 including previous bookings. No real money moved.

Local Chrome exercised provider polling. Direct provider webhook delivery still needs a public API and webhook configuration. The PostgreSQL integration suite passed 7/7 including simulated signed webhook checks for signature, amount and duplicate delivery.
