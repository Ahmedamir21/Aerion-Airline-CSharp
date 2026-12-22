# Extras - Team 112

Files produced during the course that are not part of a phase submission.

## What is inside
- `Reports/CSAI202_F26_T112_Phase1_Screens.pdf` every screen of the app and what it does.
- `Reports/CSAI202_F26_T112_Phase2_FullReport.pdf` analysis, design, implementation and workload distribution.
- `Screenshots/CSAI202_F26_T112_AppScreenshots.zip` 19 screenshots at 1440 px.
- `Video/Demo_Video_Script.md` what to show and say in the demo video.
- `SubmissionZips/CSAI202_F26_T112_Phase4_Database.zip` the three database scripts only.
- `SubmissionZips/CSAI202_F26_T112_Phase4_ProjectPhase1.zip` and `ProjectPhase2.zip` older bundles that also contain the app.
- `Backup/CSAI202_F26_T112_AirlineDB.bak` full SQL Server backup of the seeded database.

## Where is the project
The full working project is on `main`; the final application is on `Phase5`. See the [main README](https://github.com/Ahmedamir21/Aerion-Airline-CSharp/blob/main/README.md) for requirements, database setup and run commands.

## Restore the backup
The backup contains the same 18 tables and demo rows as `Database/02_AirlineDB_Data.sql`.

In SSMS: right-click **Databases > Restore Database...**, choose **Device**, select `CSAI202_F26_T112_AirlineDB.bak`, open the **Files** page, point both rows to a folder on your machine, and click **OK**.

On a different machine the scripts on `Phase4` are the safer option, because they do not depend on file paths.

## Workload distribution
Each member covers the database, the C# logic and the pages for their part.

| Member | Tasks |
|---|---|
| Ahmed Amir Ibrahim | Accounts and login, database schema, putting the project together |
| Badr Mostafa | Passenger: flight search, booking, payment, loyalty miles |
| Youssef Mahmoud Essmat | Staff: check-in, baggage, flight status |
| Philopateer Victor | Admin: flights, aircraft, crew, reports |
