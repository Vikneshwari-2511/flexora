Flexora by AGAM | Windows x64 local demo

1. Install the .NET 10 SDK and PostgreSQL 17 including command-line tools.
   No database service setup, Visual Studio, npm or cloud account is needed.
2. Extract the complete ZIP. Run dotnet dev-certs https --trust once in
   PowerShell and approve the local ASP.NET certificate if prompted.
3. Double-click Start-Flexora.cmd. Keep the console open during the demo.
   For a custom PostgreSQL path run this from the extracted folder:
   .\Start-Flexora.cmd -PgBin "D:\Software\PostgreSQL\17\bin"
   If Windows marks downloaded files, verify the source and checksum before
   unblocking the ZIP in Properties and extracting it again. PowerShell
   script execution must be permitted by your Windows policy.
4. Visit https://localhost:7443/ and register with a test account.
   Use a unique password of at least 12 characters with uppercase and
   lowercase letters, a number and a symbol. No real payments are taken.
5. Press Enter in the console to stop the app and its database. Avoid
   closing the window directly. Repeat step 3 to keep using the same data.

Sample walkthrough
Create Little Crumb, choose Bakery and use little-crumb as the address.
Preview Basic Website (INR 199). Add Extended Gallery for INR 248 total.
Confirm the demo plan. Add your description, a product and opening hours.
Choose a template and publish. Open /site/little-crumb in another browser,
send an enquiry and review it in the owner inbox. Try Export data.
Only categories and features are seeded. No default credentials are shipped.

Local data
App files are read from the extracted folder. The private database, media,
logs and Windows user-protected database key stay in %LOCALAPPDATA%\AGAM\FlexoraDemo.
Use synthetic data only. Ports 7443 and 55435 must be available.
If the console was closed unexpectedly and PostgreSQL remains running,
use PostgreSQL 17 pg_ctl.exe with the following arguments from PowerShell:
-D "$env:LOCALAPPDATA\AGAM\FlexoraDemo\postgres" -m fast -w stop
Do not stop an unrelated database. This package is for local evaluation only.
