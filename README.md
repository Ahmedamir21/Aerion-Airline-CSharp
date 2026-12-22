<p align="center"><img src="docs/banner.svg" alt="Aerion" width="100%"></p>

# Aerion - Airline Management System (C#)

CSAI 202 database project, Team 112. ASP.NET Core Razor Pages, C# and SQL Server through ADO.NET, with plain HTML and CSS for the pages. Built only with what the labs covered: Razor syntax, handler methods (`OnGet`, `OnPost`, named handlers), `ViewData`, forms and tag helpers.

**Stack:** .NET 8, ASP.NET Core Razor Pages, ADO.NET (`Microsoft.Data.SqlClient`), SQL Server (LocalDB by default).

## Team 112
Zewail City of Science, Technology and Innovation, School of Computational Sciences and Artificial Intelligence
CSAI 202 Introduction to Database Systems, Fall 2026. Project: Aerion Airline Management System, Phase 5 (final web application).

| Name | ID |
|---|---|
| Ahmed Amir Ibrahim (team leader) | 202507440 |
| Badr Mostafa | 202507541 |
| Youssef Mahmoud Essmat | 202506278 |
| Philopateer Victor | 202509259 |

### Who did what

**Phase 1: Proposal**

| Member | Tasks |
|---|---|
| Ahmed Amir Ibrahim | Put the proposal together and submitted it, airline idea |
| Badr Mostafa | Passenger functions |
| Youssef Mahmoud Essmat | Staff functions |
| Philopateer Victor | Admin functions |

**Phase 2: Initial ER diagram**

| Member | Tasks |
|---|---|
| Ahmed Amir Ibrahim | Accounts, putting the diagram together |
| Badr Mostafa | Booking, payment and loyalty miles |
| Youssef Mahmoud Essmat | Baggage and check-in |
| Philopateer Victor | Flights, aircraft and crew |

**Phase 3: Database design**

| Member | Tasks |
|---|---|
| Ahmed Amir Ibrahim | Final ER diagram and mapping it to the schema |
| Badr Mostafa | Passenger tables |
| Youssef Mahmoud Essmat | Staff tables |
| Philopateer Victor | Admin tables |

**Phase 4: Database**

| Member | Tasks |
|---|---|
| Ahmed Amir Ibrahim | Create script, putting the files together |
| Badr Mostafa | Passenger data and queries |
| Youssef Mahmoud Essmat | Staff data and queries |
| Philopateer Victor | Admin data and queries |

**Phase 5: Application**

| Member | Tasks |
|---|---|
| Ahmed Amir Ibrahim | Login and accounts, connecting the project |
| Badr Mostafa | Passenger pages |
| Youssef Mahmoud Essmat | Staff pages |
| Philopateer Victor | Admin pages and reports |

Contact: database.project112@gmail.com. December 2026.

## Contents
| Path | What it is |
|---|---|
| `Aerion/` | the web application |
| `Database/01_AirlineDB_Create.sql` | creates `AirlineDB`, its 18 tables, keys, constraints and indexes |
| `Database/02_AirlineDB_Data.sql` | demo data: 40 people, 36 flights, 62 bookings, 115 tickets, 125 bags, 8241 seats |
| `Database/03_AirlineDB_Queries.sql` | every query the app runs, numbered Q01 to Q64 (reference only) |
| `docs/` | banner, ER diagram (SVG) and the editable draw.io file |

## Requirements
- Windows 10/11. The commands below use LocalDB; any SQL Server 2019 or newer works too.
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Check with `dotnet --version`.
- SQL Server: LocalDB comes with Visual Studio 2022, or install [SQL Server Express](https://www.microsoft.com/sql-server/sql-server-downloads).
- Optional: [SQL Server Management Studio (SSMS)](https://learn.microsoft.com/sql/ssms/download-sql-server-management-studio-ssms).

## 1. Get the code
With Git:
```powershell
git clone https://github.com/Ahmedamir21/Aerion-Airline-CSharp.git
cd Aerion-Airline-CSharp
```

Without Git: open the repository on GitHub, click **Code > Download ZIP**, extract it, then open a terminal in the extracted folder. Direct link: [main.zip](https://github.com/Ahmedamir21/Aerion-Airline-CSharp/archive/refs/heads/main.zip).

The full project is on `main`. The final submission copy is on `Phase5`, with the same files.

## 2. Create the database
Run the two scripts in order. `01` creates the database and the 18 tables; `02` fills the demo data.

**SSMS:** connect to `(localdb)\MSSQLLocalDB`, open `Database/01_AirlineDB_Create.sql`, press F5, then do the same with `02_AirlineDB_Data.sql`.

**sqlcmd** (from the repository root):
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -I -b -i "Database\01_AirlineDB_Create.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d AirlineDB -I -b -i "Database\02_AirlineDB_Data.sql"
```

`-I` is required because the filtered unique indexes need `QUOTED_IDENTIFIER ON`. `-b` stops on the first error.

Check that it worked (expect `18` tables and `36` flights):
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -d AirlineDB -I -Q "SELECT COUNT(*) AS Tables FROM sys.tables; SELECT COUNT(*) AS Flights FROM Flight;"
```

The create script does not drop an existing database. If `AirlineDB` already exists and has tables, drop it first and rerun step 2:
```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -I -Q "IF DB_ID('AirlineDB') IS NOT NULL BEGIN ALTER DATABASE AirlineDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE AirlineDB; END"
```

`Database/03_AirlineDB_Queries.sql` is reference only. The app sends the same statements through ADO.NET, so you do not need to run that file.

## 3. Check the connection string
`Aerion/appsettings.json`:
```json
"Server=(localdb)\\MSSQLLocalDB;Database=AirlineDB;Trusted_Connection=True;TrustServerCertificate=True"
```
- SQL Server Express: `Server=.\SQLEXPRESS;Database=AirlineDB;Trusted_Connection=True;TrustServerCertificate=True`
- SQL login: replace `Trusted_Connection=True` with `User Id=...;Password=...`

## 4. Run the app
```powershell
cd Aerion
dotnet restore
dotnet run --urls http://localhost:5080
```
Open <http://localhost:5080>. Without `--urls`, Kestrel uses <http://localhost:5000>.

### Demo accounts
| Role | Username | Password |
|---|---|---|
| Passenger | `passenger1` | `Pass@123` |
| Staff | `staff1` | `Staff@123` |
| Admin | `admin1` | `Admin@2026` |

## Troubleshooting
| Problem | Fix |
|---|---|
| `Cannot open database "AirlineDB"` | step 2 did not run or failed; run it again |
| Filtered index error / `QUOTED_IDENTIFIER` | add `-I` to sqlcmd, or run the scripts in SSMS |
| `There is already an object named ...` | the database is not empty; drop it (step 2) and rerun |
| `dotnet` is not recognized | install the .NET 8 SDK and reopen the terminal |
| `Failed to bind to address ... address already in use` | pick another port, for example `--urls http://localhost:5081` |
| Invalid username or password | run `02_AirlineDB_Data.sql`; the demo users come from it |

## Branches
- `main` the full working project (this README).
- `Phase1` the proposal.
- `Phase2` the initial ER diagram.
- `Phase3` the database schema, final ER diagrams and design report.
- `Phase4` the three database scripts that were submitted.
- `Phase5` the final web application submission (same files as `main`).
- `Extras` reports, screenshots, demo video script, older submission zips and a full database backup.

## Users
- **Passenger**: sign up, log in, change password, search flights, pick a seat on the cabin map, pay, see and cancel bookings, change seat, see miles, track bags and report a lost bag.
- **Staff**: find a booking by number or name, book at the counter for a passenger, check in, move a seat, register bags and mark them delayed or lost, set flight status, passenger list.
- **Staff and admin as passengers**: they add their passport once (same login) and then get the passenger pages too, with a 10% staff discount that adds to the miles discount.
- **Admin**: create staff and admin accounts, add or edit flights, routes, airports, aircraft, assign crew, set miles per class, booking history, reports (revenue by route, how full each flight is).

Loyalty: every 40 miles gives 10% off (up to 30%). Business seats earn double miles and cost 2.8x the economy fare.

## ER diagram
<p align="center"><img src="docs/er-diagram.svg" alt="ER diagram" width="100%"></p>

The editable version is `docs/er-diagram.drawio` (open in draw.io).

## Notes
- All database access goes through the `Db` class (parameterised ADO.NET commands).
- Passwords are stored as PBKDF2 hashes, never as text.
- A booking runs in one SQL transaction. A filtered unique index (`UX_Ticket_ActiveSeat`) rejects a second active ticket on the same seat, so a double booking rolls back and the user is asked to try again.
- Pages check the role in `AppPage`; a passenger cannot open staff or admin pages.

## Supabase copy
The course stack is SQL Server, which Supabase does not run. A separate Supabase project (`Aerion-CSharp-DB`, its own database, not shared with any other repo) holds a PostgreSQL copy of the same tables and demo data so the data can be browsed online. The app itself still connects to SQL Server. Row level security is on for every table and no public policies exist.
