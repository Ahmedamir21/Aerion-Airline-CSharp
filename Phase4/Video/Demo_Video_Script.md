# Demo video script (5 minutes max)

Record the screen with the app running (OBS or the Windows Game Bar). Each member can read one part. Keep it under 5 minutes.
Before recording: run both SQL scripts, run the project, open the browser on the home page, log out.

## 0:00 - 0:30  Intro (Ahmed)
"Hello, we are Team 112. This is our Airline Management System for CSAI 202. It works on AirlineDB in SQL Server with 18 tables, and the website is built with ASP.NET Core Razor Pages and ADO.NET. It has three types of users: passenger, staff and admin."

## 0:30 - 1:00  Database (show SSMS)
- Object Explorer: the 18 tables of AirlineDB.
- Open one table (Flight or Ticket) to show the sample data.
- "The database is filled with random sample data, and the scripts and the backup are in the submission."

## 1:00 - 2:15  Passenger
1. Home page, search flights from Cairo to Dubai with a date.
2. Sign up a new passenger. Show a wrong input first (short password) to show the validation message, then a correct one.
3. Open Book: the seat map, choose two seats, choose payment, book.
4. My bookings: the new booking. Change one seat, then cancel the booking and say "the seat is free again, the refund is stored and the miles go back".
5. My bags and Loyalty miles pages.

## 2:15 - 3:30  Staff
1. Log in as staff1 (Staff@123).
2. Staff counter: search the booking by number, check the passenger in, move the seat.
3. Update a bag to delayed with a location.
4. Flight status: set a flight to delayed and open its passenger list.
5. Say: "A staff member can add a passport once and fly with the same login with a 10% discount."

## 3:30 - 4:40  Admin
1. Log in as admin1 (Admin@2026).
2. Accounts: create a new staff account.
3. Flights: add a flight (the seats are created automatically).
4. Network: add an airport, a route, an aircraft.
5. Crew: assign a crew member, show that a crew member who is busy is not offered.
6. Fare classes and Booking history.
7. Reports: revenue per route, top routes, how full each flight is.

## 4:40 - 5:00  Closing (Ahmed)
"All the data goes through parameterised queries, bookings are saved in one transaction, and the database also checks the rules, for example a seat cannot be booked twice. Thank you."

## Tips
- Say the name of every screen when you open it.
- Do not show passwords you changed. Keep the browser zoom at 110% so the text is readable.
- If a step takes long, cut it in the editor. Export as MP4.
