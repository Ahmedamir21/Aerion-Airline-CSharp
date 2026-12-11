<p align="center"><img src="docs/banner.svg" alt="Aerion" width="100%"></p>

# Aerion - Airline Management System (C#)

CSAI 202 database project. ASP.NET Core Razor Pages, C# and SQL Server through ADO.NET, with plain HTML and CSS for the pages (same look as the first Flask version). Built only with what the labs covered: Razor syntax, handler methods (`OnGet`, `OnPost`, named handlers), `ViewData`, forms and tag helpers.

## Users
- **Passenger**: sign up, log in, change password, search flights, pick a seat on the cabin map, pay, see and cancel bookings, change seat, see miles, track bags and report a lost bag.
- **Staff**: find a booking by number or name, book at the counter for a passenger, check in, move a seat, register bags and mark them delayed or lost, set flight status, passenger list.
- **Staff and admin as passengers**: they add their passport once (same login) and then get the passenger pages too, with a 10% staff discount that adds to the miles discount.
- **Admin**: create staff and admin accounts, add or edit flights, routes, airports, aircraft, assign crew, set miles per class, booking history, reports (revenue by route, how full each flight is).

Loyalty: every 40 miles gives 10% off (up to 30%). Business seats earn double miles and cost 2.8x the economy fare.

## ER diagram
<p align="center"><img src="docs/er-diagram.svg" alt="ER diagram" width="100%"></p>

The editable version is `docs/er-diagram.drawio` (open in draw.io).

## Run it
1. Install the .NET 8 SDK and SQL Server (LocalDB comes with Visual Studio).
2. In SSMS run `Database/01_AirlineDB_Create.sql`, then `Database/02_AirlineDB_Data.sql`. They create `AirlineDB`, its 18 tables, the keys and constraints, and the demo rows (40 people, 36 flights, 8241 seats). The create script does not drop an existing database, so use a clean SQL Server instance. With `sqlcmd` add `-I`: the filtered indexes need `QUOTED_IDENTIFIER ON`.
3. `Database/03_AirlineDB_Queries.sql` has every query the app runs, numbered Q01 to Q64. It is reference only; the app sends the same statements through ADO.NET.
4. Check the connection string in `Aerion/appsettings.json`.
5. From the `Aerion` folder run `dotnet run`.

Demo accounts from the data script: `admin1 / Admin@2026`, `staff1 / Staff@123`, `passenger1 / Pass@123`.

## Notes
- All database access goes through the `Db` class (parameterised ADO.NET commands).
- Passwords are stored as PBKDF2 hashes, never as text.
- A booking runs in one SQL transaction. The seat is taken with `UPDATE ... WHERE IsAvailable = 1`, so two people cannot get the same seat.
- Pages check the role in `AppPage`; a passenger cannot open staff or admin pages.

## Supabase copy
The course stack is SQL Server, which Supabase does not run. A separate Supabase project (`Aerion-CSharp-DB`, its own database, not shared with any other repo) holds a PostgreSQL copy of the same tables and demo data so the data can be browsed online. The app itself still connects to SQL Server. Row level security is on for every table and no public policies exist.

## Branches
- `main` the full working project.
- `Phase1`, `Phase2`, `Phase3`, `Phase4` only the files submitted for that phase.
- `Extras` reports, screenshots, demo video script, old submission zips and the database backup.
