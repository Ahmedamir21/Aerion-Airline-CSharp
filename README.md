# Phase 4 - Database (Team 112)

This branch holds only the Phase 4 submission, the database scripts:

- `01_AirlineDB_Create.sql` creates `AirlineDB` and its 18 tables.
- `02_AirlineDB_Data.sql` fills the demo data.
- `03_AirlineDB_Queries.sql` every query the application needs (reference only).

Run the first two on a clean SQL Server instance, in order:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -I -b -i "01_AirlineDB_Create.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -d AirlineDB -I -b -i "02_AirlineDB_Data.sql"
```

`-I` is required because the filtered unique indexes need `QUOTED_IDENTIFIER ON`. The create script does not drop an existing database.

The full application and the complete instructions are on `main` and `Phase5`. See the [main README](https://github.com/Ahmedamir21/Aerion-Airline-CSharp/blob/main/README.md).

## Workload distribution
Each member covers the database, the C# logic and the pages for their part.

| Member | Tasks |
|---|---|
| Ahmed Amir Ibrahim | Accounts and login, database schema, putting the project together |
| Badr Mostafa | Passenger: flight search, booking, payment, loyalty miles |
| Youssef Mahmoud Essmat | Staff: check-in, baggage, flight status |
| Philopateer Victor | Admin: flights, aircraft, crew, reports |
