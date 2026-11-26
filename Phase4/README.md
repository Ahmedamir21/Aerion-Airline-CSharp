# Phase 4 - AirlineDB (Team 112)

CSAI 202 Airline Management System. This folder has only the Phase 4 files.

## Files
- `Database/01_AirlineDB_Create.sql` creates the AirlineDB database and the 18 tables from the Phase 3 schema report.
- `Database/02_AirlineDB_Data.sql` fills every table with random sample data (40 people, 36 flights, 62 bookings, 115 tickets, 125 bags).
- `Database/03_AirlineDB_Queries.sql` has every query the app needs for passenger, staff and admin, plus the three reports.

## How to run
1. Open SSMS on SQL Server Express.
2. Run the three files in order (01, then 02). File 03 is for reference, its parameters start with @.

## Demo logins
- admin1, admin2: `Admin@2026`
- staff1 to staff6: `Staff@123` (staff1 and staff4 also fly as passengers)
- passenger1 to passenger32: `Pass@123`

Passwords are stored as PBKDF2 hashes in the same format as the app.
