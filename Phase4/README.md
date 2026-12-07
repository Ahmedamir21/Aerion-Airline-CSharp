# Phase 4 - Implementation (Team 112)

CSAI 202 Airline Management System. This folder has the Phase 4 deliverables (Project Phase 1 and Project Phase 2).

## What is inside
- `Aerion/` the web project (ASP.NET Core Razor Pages, C#, ADO.NET). It works on the new AirlineDB database.
- `Database/01_AirlineDB_Create.sql` creates AirlineDB and the 18 tables from the Phase 3 schema report.
- `Database/02_AirlineDB_Data.sql` fills every table with random data (40 people, 36 flights, 62 bookings, 115 tickets, 125 bags, 8241 seats).
- `Database/03_AirlineDB_Queries.sql` has all the queries the application needs, numbered Q01 to Q64.
- `Report/CSAI202_F26_T112_Phase1_Screens.pdf` the report with every screen and what it does (Project Phase 1).
- `Report/CSAI202_F26_T112_Phase2_FullReport.pdf` one report with analysis, design, implementation and the workload distribution page (Project Phase 2).
- `Video/Demo_Video_Script.md` what to say and show in the 5 minute demo video.
- `Submission/` the two zip files named for the classroom. The `.bak` backup and the video are not here, the team adds them.

## How to run
1. Open SSMS and run `01_AirlineDB_Create.sql`, then `02_AirlineDB_Data.sql`.
2. Check the connection string in `Aerion/appsettings.json` (database name is AirlineDB).
3. In the `Aerion` folder run `dotnet run` and open the address shown in the console.
4. For the database backup file: in SSMS right click AirlineDB, Tasks, Back Up, and save the .bak.

## Demo logins
- admin1, admin2: `Admin@2026`
- staff1 to staff6: `Staff@123` (staff1 and staff4 also fly as passengers)
- passenger1 to passenger32: `Pass@123`

If the database has no users at all, the app creates only the first admin (`admin1`) on the first run. Its password comes from `Seed:AdminPassword` in appsettings or is printed once in the console.

## What changed from the main branch
The main branch used the old AerionAirline schema. In this branch the pages and `BookingService` use the Phase 3 schema (Person with Employee and Passenger under it, Ticket linked to Seat, LoyaltyMiles, CrewAssignment, and so on). The business fare factor (business = 2.8 x) is now a constant in `BookingService` because the FareClass table does not store a price. A seat is free when it has no active ticket, and the unique index on the ticket seat stops a double booking. A new report page shows the top 5 routes.
