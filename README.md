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

## Who did what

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
