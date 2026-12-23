-- CSAI 202 | Team 112 | Airline Management System
-- Phase 4 (Project Phase 1) - every query the application needs, grouped by user type.
-- Parameters start with @ and are filled from C# (ADO.NET SqlParameter), never by joining strings.
-- Q-numbers are used in the screens report. "T-SQL block" = several statements that run together in C#.
-- Prices: the ticket fare is BaseFare x class factor (Economy 1, Business 2.8) x (1 - discount), worked out in C#.
-- Switch to the AirlineDB database (run 01_AirlineDB_Create.sql first).
USE AirlineDB;
GO

-- ============================================================================
-- COMMON (all users)
-- ============================================================================

-- Q01 Login: find the account and the roles of the person
-- Params: @Username
SELECT u.UserID, u.PasswordHash, u.Role, p.PersonID, p.Name,
       CASE WHEN e.PersonID  IS NOT NULL THEN 1 ELSE 0 END AS IsEmployee,
       CASE WHEN ps.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsPassenger
FROM UserAccount u
JOIN Person p ON p.UserID = u.UserID
LEFT JOIN Employee  e  ON e.PersonID  = p.PersonID
LEFT JOIN Passenger ps ON ps.PersonID = p.PersonID
WHERE u.Username = @Username;

-- Q02 Sign up: is the username already used?
-- Params: @Username
SELECT COUNT(*) AS Used FROM UserAccount WHERE Username = @Username;

-- Q03 Sign up: is the passport already used?
-- Params: @Passport
SELECT COUNT(*) AS Used FROM Person WHERE Passport = @Passport;

-- Q04 Sign up: create the account, the person, the passenger and the loyalty account (T-SQL block)
-- Params: @Username, @PasswordHash, @Name, @Passport, @Contact
-- Start the sign-up transaction.
BEGIN TRANSACTION;
-- Insert the new login account.
INSERT INTO UserAccount (Username, PasswordHash, Role) VALUES (@Username, @PasswordHash, 'passenger');
-- Capture the generated UserID.
DECLARE @NewUserID INT = SCOPE_IDENTITY();
-- Insert the person linked to the new account.
INSERT INTO Person (Name, Passport, Contact, UserID) VALUES (@Name, @Passport, @Contact, @NewUserID);
-- Capture the generated PersonID.
DECLARE @NewPersonID INT = SCOPE_IDENTITY();
-- Make the person a passenger.
INSERT INTO Passenger (PersonID) VALUES (@NewPersonID);
-- Open a loyalty account with zero miles.
INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@NewPersonID, 0);
-- Commit the four inserts together.
COMMIT TRANSACTION;

-- Q05 Change password (the old password is checked in C# with Q01 first)
-- Params: @UserID, @NewPasswordHash
UPDATE UserAccount SET PasswordHash = @NewPasswordHash WHERE UserID = @UserID;

-- Q06 Staff or admin who wants to fly: add the passport once and create the passenger rows (T-SQL block)
-- Params: @PersonID, @Passport
-- Start the passenger upgrade transaction.
BEGIN TRANSACTION;
-- Set the passport once, only if the person has none.
UPDATE Person SET Passport = @Passport WHERE PersonID = @PersonID AND Passport IS NULL;
-- Make the existing person a passenger.
INSERT INTO Passenger (PersonID) VALUES (@PersonID);
-- Open a loyalty account with zero miles.
INSERT INTO LoyaltyAccount (PassengerID, MilesBalance) VALUES (@PersonID, 0);
-- Commit all three changes together.
COMMIT TRANSACTION;

-- Q07 My account page
-- Params: @PersonID
SELECT p.PersonID, p.Name, p.Passport, p.Contact, u.Username, u.Role, e.Position,
       CASE WHEN ps.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsPassenger
FROM Person p
JOIN UserAccount u ON u.UserID = p.UserID
LEFT JOIN Employee  e  ON e.PersonID  = p.PersonID
LEFT JOIN Passenger ps ON ps.PersonID = p.PersonID
WHERE p.PersonID = @PersonID;

-- ============================================================================
-- PASSENGER
-- ============================================================================

-- Q10 Airport drop-down lists
SELECT AirportID, Code, City, Name FROM Airport ORDER BY City;

-- Q11 Search flights by origin, destination and day (with the free seats left)
-- Params: @FromCode, @ToCode, @DayStart, @DayEnd
SELECT f.FlightID, f.FlightNumber, f.DepartureDateTime, f.ArrivalDateTime, f.Status,
       dep.Code AS FromCode, dep.City AS FromCity, arr.Code AS ToCode, arr.City AS ToCity,
       r.BaseFare, a.Model,
       (SELECT COUNT(*) FROM Seat s WHERE s.FlightID = f.FlightID)
       - (SELECT COUNT(*) FROM Ticket t WHERE t.FlightID = f.FlightID AND t.Status <> 'cancelled') AS FreeSeats
FROM Flight f
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
JOIN Aircraft a  ON a.AircraftID = f.AircraftID
WHERE dep.Code = @FromCode AND arr.Code = @ToCode
  AND f.DepartureDateTime >= @DayStart AND f.DepartureDateTime < @DayEnd
  AND f.Status <> 'cancelled'
ORDER BY f.DepartureDateTime;

-- Q12 Fares and free seats of one flight, per class
-- Params: @FlightID
SELECT fc.ClassName, r.BaseFare, COUNT(*) AS TotalSeats,
       SUM(CASE WHEN t.TicketID IS NULL THEN 1 ELSE 0 END) AS FreeSeats
FROM Seat s
JOIN FareClass fc ON fc.FareClassID = s.FareClassID
JOIN Flight f ON f.FlightID = s.FlightID
JOIN Route r ON r.RouteID = f.RouteID
LEFT JOIN Ticket t ON t.FlightID = s.FlightID AND t.SeatNumber = s.SeatNumber AND t.Status <> 'cancelled'
WHERE s.FlightID = @FlightID
GROUP BY fc.ClassName, r.BaseFare;

-- Q13 Seat map of one flight (taken or free)
-- Params: @FlightID
SELECT s.SeatNumber, fc.ClassName,
       CASE WHEN t.TicketID IS NULL THEN 1 ELSE 0 END AS IsFree
FROM Seat s
JOIN FareClass fc ON fc.FareClassID = s.FareClassID
LEFT JOIN Ticket t ON t.FlightID = s.FlightID AND t.SeatNumber = s.SeatNumber AND t.Status <> 'cancelled'
WHERE s.FlightID = @FlightID
ORDER BY s.SeatNumber;

-- Q14 Data needed to price one seat and count its miles
-- Params: @FlightID, @SeatNumber
SELECT r.BaseFare, r.Distance, fc.ClassName, fc.MilesRate, f.Status, f.DepartureDateTime
FROM Flight f
JOIN Route r ON r.RouteID = f.RouteID
JOIN Seat s ON s.FlightID = f.FlightID
JOIN FareClass fc ON fc.FareClassID = s.FareClassID
WHERE f.FlightID = @FlightID AND s.SeatNumber = @SeatNumber;

-- Q15 Miles balance and next history entry number
-- Params: @PassengerID
SELECT l.LoyaltyID, l.MilesBalance,
       COALESCE((SELECT MAX(m.EntryNo) FROM LoyaltyMiles m WHERE m.LoyaltyID = l.LoyaltyID), 0) + 1 AS NextEntryNo
FROM LoyaltyAccount l
WHERE l.PassengerID = @PassengerID;

-- Q16 Book seats: booking, tickets, bags, payment and miles in one transaction (T-SQL block)
-- The C# code repeats the Ticket and Baggage inserts once per chosen seat.
-- If two people take the same seat, the unique index UX_Ticket_ActiveSeat rejects the second one and the
-- transaction is rolled back. Staff use the same block for a counter booking (@PassengerID = the customer).
-- Params: @PassengerID, @FlightID, @SeatNumber, @FarePaid, @Total, @Method, @LoyaltyID, @EntryNo,
--         @MilesSpent, @MilesEarned, @Note
-- Start the booking transaction.
BEGIN TRANSACTION;
-- Create the booking.
INSERT INTO Booking (PassengerID) VALUES (@PassengerID);
-- Capture the generated BookingID.
DECLARE @BookingID INT = SCOPE_IDENTITY();

-- Create the ticket for the chosen seat.
INSERT INTO Ticket (FarePaid, BookingID, FlightID, SeatNumber) VALUES (@FarePaid, @BookingID, @FlightID, @SeatNumber);
-- Capture the generated TicketID.
DECLARE @TicketID INT = SCOPE_IDENTITY();
-- Create the bag tag from the TicketID.
INSERT INTO Baggage (TagNumber, TicketID) VALUES ('AR' + RIGHT('0000000' + CAST(@TicketID AS NVARCHAR(10)), 7), @TicketID);

-- Record the payment.
INSERT INTO Payment (Amount, Method, BookingID) VALUES (@Total, @Method, @BookingID);
-- Deduct spent miles from the history when any were used.
IF @MilesSpent > 0
    INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@LoyaltyID, @EntryNo, -@MilesSpent, @Note);
-- Record the earned miles in the history.
INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@LoyaltyID, @EntryNo + 1, @MilesEarned, @Note);
-- Apply the miles change to the balance.
UPDATE LoyaltyAccount SET MilesBalance = MilesBalance - @MilesSpent + @MilesEarned WHERE LoyaltyID = @LoyaltyID;
-- Commit the whole booking.
COMMIT TRANSACTION;

-- Q17 My bookings (upcoming and past) with every ticket
-- Params: @PassengerID
SELECT b.BookingID, b.BookingDate, b.Status AS BookingStatus,
       t.TicketID, t.SeatNumber, t.FarePaid, t.Status AS TicketStatus, fc.ClassName,
       f.FlightNumber, f.DepartureDateTime, f.ArrivalDateTime, f.Status AS FlightStatus,
       dep.Code AS FromCode, arr.Code AS ToCode
FROM Booking b
JOIN Ticket t    ON t.BookingID = b.BookingID
JOIN Seat s      ON s.FlightID = t.FlightID AND s.SeatNumber = t.SeatNumber
JOIN FareClass fc ON fc.FareClassID = s.FareClassID
JOIN Flight f    ON f.FlightID = t.FlightID
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
WHERE b.PassengerID = @PassengerID
ORDER BY f.DepartureDateTime DESC, b.BookingID DESC;

-- Q18 Total of a booking (a derived value, never stored)
-- Params: @BookingID
SELECT COALESCE(SUM(FarePaid), 0) AS TotalAmount
FROM Ticket WHERE BookingID = @BookingID AND Status <> 'cancelled';

-- Q19 Cancel a booking: only the owner, only before departure (T-SQL block)
-- Frees the seats (cancelled tickets leave the unique index), records the refund as a negative payment
-- and gives the miles back. Params: @BookingID, @PassengerID, @LoyaltyID, @EntryNo, @MilesChange, @Note
-- Start the cancellation transaction.
BEGIN TRANSACTION;
-- Cancel the booking only if owned, confirmed, and not yet departed.
UPDATE Booking SET Status = 'cancelled'
WHERE BookingID = @BookingID AND PassengerID = @PassengerID AND Status = 'confirmed'
  AND NOT EXISTS (SELECT 1 FROM Ticket t JOIN Flight f ON f.FlightID = t.FlightID
                  WHERE t.BookingID = @BookingID AND f.DepartureDateTime <= SYSDATETIME());
-- Continue only when the booking was cancelled.
IF @@ROWCOUNT = 1
BEGIN
-- Cancel the booking's tickets to free their seats.
    UPDATE Ticket SET Status = 'cancelled' WHERE BookingID = @BookingID;
-- Record the refund as a negative payment.
    INSERT INTO Payment (Amount, Method, BookingID)
    SELECT -SUM(Amount), MIN(Method), BookingID FROM Payment WHERE BookingID = @BookingID GROUP BY BookingID;
-- Write the miles reversal to the history.
    INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@LoyaltyID, @EntryNo, @MilesChange, @Note);
-- Apply the miles reversal without going below zero.
    UPDATE LoyaltyAccount SET MilesBalance = CASE WHEN MilesBalance + @MilesChange < 0 THEN 0 ELSE MilesBalance + @MilesChange END
    WHERE LoyaltyID = @LoyaltyID;
END;
-- Commit the cancellation.
COMMIT TRANSACTION;

-- Q20 Change seat inside the same class (passenger: @PassengerID = own id, staff: NULL) (T-SQL block)
-- A taken seat is rejected by the unique index. Params: @TicketID, @NewSeat, @PassengerID
UPDATE t SET t.SeatNumber = @NewSeat
FROM Ticket t
JOIN Booking b ON b.BookingID = t.BookingID
JOIN Seat oldSeat ON oldSeat.FlightID = t.FlightID AND oldSeat.SeatNumber = t.SeatNumber
JOIN Seat newSeat ON newSeat.FlightID = t.FlightID AND newSeat.SeatNumber = @NewSeat
                 AND newSeat.FareClassID = oldSeat.FareClassID
WHERE t.TicketID = @TicketID AND t.Status <> 'cancelled'
  AND (@PassengerID IS NULL OR b.PassengerID = @PassengerID);

-- Q24 Free seats of the same class as the seat of a ticket (change seat screen)
-- Params: @TicketID, @PassengerID
SELECT s2.SeatNumber
FROM Ticket t
JOIN Booking b ON b.BookingID = t.BookingID
JOIN Seat s1 ON s1.FlightID = t.FlightID AND s1.SeatNumber = t.SeatNumber
JOIN Seat s2 ON s2.FlightID = t.FlightID AND s2.FareClassID = s1.FareClassID
WHERE t.TicketID = @TicketID AND b.PassengerID = @PassengerID
  AND NOT EXISTS (SELECT 1 FROM Ticket x WHERE x.FlightID = s2.FlightID AND x.SeatNumber = s2.SeatNumber AND x.Status <> 'cancelled')
ORDER BY LEN(s2.SeatNumber), s2.SeatNumber;

-- Q25 Miles a booking added to the history (spent are negative, earned are positive); the cancel gives back the opposite
-- Params: @LoyaltyID, @Like  (the C# code sends 'Booking 12: %')
SELECT COALESCE(SUM(Miles), 0) AS NetMiles FROM LoyaltyMiles WHERE LoyaltyID = @LoyaltyID AND Note LIKE @Like;

-- Q21 Miles history of a passenger
-- Params: @PassengerID
SELECT m.EntryNo, m.EntryDate, m.Miles, m.Note
FROM LoyaltyMiles m
JOIN LoyaltyAccount l ON l.LoyaltyID = m.LoyaltyID
WHERE l.PassengerID = @PassengerID
ORDER BY m.EntryNo DESC;

-- Q22 My bags and where they are
-- Params: @PassengerID
SELECT g.BagID, g.TagNumber, g.Status, g.Weight, g.CurrentLocation,
       f.FlightNumber, f.DepartureDateTime, dep.Code AS FromCode, arr.Code AS ToCode
FROM Baggage g
JOIN Ticket t    ON t.TicketID = g.TicketID
JOIN Booking b   ON b.BookingID = t.BookingID
JOIN Flight f    ON f.FlightID = t.FlightID
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
WHERE b.PassengerID = @PassengerID
ORDER BY f.DepartureDateTime DESC, g.BagID;

-- Q23 Report a bag as lost (only my own bag)
-- Params: @BagID, @PassengerID
UPDATE Baggage SET Status = 'lost', CurrentLocation = NULL
WHERE BagID = @BagID
  AND EXISTS (SELECT 1 FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID
              WHERE t.TicketID = Baggage.TicketID AND b.PassengerID = @PassengerID);

-- ============================================================================
-- AIRLINE STAFF
-- ============================================================================

-- Q30 Find a booking by number
-- Params: @BookingID
SELECT b.BookingID, b.BookingDate, b.Status, p.PersonID AS PassengerID, p.Name, p.Passport,
       (SELECT COALESCE(SUM(t.FarePaid), 0) FROM Ticket t WHERE t.BookingID = b.BookingID AND t.Status <> 'cancelled') AS TotalAmount
FROM Booking b
JOIN Person p ON p.PersonID = b.PassengerID
WHERE b.BookingID = @BookingID;

-- Q31 Find bookings by passenger name (the C# code sends '%text%')
-- Params: @NamePattern
SELECT b.BookingID, b.BookingDate, b.Status, p.Name, p.Passport,
       (SELECT COUNT(*) FROM Ticket t WHERE t.BookingID = b.BookingID) AS Tickets
FROM Booking b
JOIN Person p ON p.PersonID = b.PassengerID
WHERE p.Name LIKE @NamePattern
ORDER BY b.BookingDate DESC;

-- Q32 Find a passenger for a counter booking (by name or passport)
-- Params: @NamePattern
SELECT p.PersonID, p.Name, p.Passport, p.Contact, l.MilesBalance
FROM Passenger ps
JOIN Person p ON p.PersonID = ps.PersonID
JOIN LoyaltyAccount l ON l.PassengerID = ps.PersonID
WHERE p.Name LIKE @NamePattern OR p.Passport LIKE @NamePattern
ORDER BY p.Name;

-- Q33 Passenger list of a flight
-- Params: @FlightID
SELECT t.SeatNumber, fc.ClassName, p.Name, p.Passport, t.TicketID, t.Status AS TicketStatus, b.BookingID,
       (SELECT COUNT(*) FROM Baggage g WHERE g.TicketID = t.TicketID) AS Bags
FROM Ticket t
JOIN Booking b ON b.BookingID = t.BookingID
JOIN Person p ON p.PersonID = b.PassengerID
JOIN Seat s ON s.FlightID = t.FlightID AND s.SeatNumber = t.SeatNumber
JOIN FareClass fc ON fc.FareClassID = s.FareClassID
WHERE t.FlightID = @FlightID AND t.Status <> 'cancelled'
ORDER BY fc.ClassName DESC, t.SeatNumber;

-- Q34 Check a passenger in
-- Params: @TicketID
UPDATE Ticket SET Status = 'checked in' WHERE TicketID = @TicketID AND Status = 'issued';

-- Q35 Register a checked bag
-- Params: @TagNumber, @Weight, @Location, @TicketID
INSERT INTO Baggage (TagNumber, Status, Weight, CurrentLocation, TicketID)
VALUES (@TagNumber, 'checked in', @Weight, @Location, @TicketID);

-- Q36 Mark a bag delayed, lost or delivered and set its location
-- Params: @BagID, @Status, @Location
UPDATE Baggage SET Status = @Status, CurrentLocation = @Location WHERE BagID = @BagID;

-- Q37 Set the status of a flight (on time, delayed, cancelled)
-- Params: @FlightID, @Status
UPDATE Flight SET Status = @Status WHERE FlightID = @FlightID;

-- Q38 Flights list for staff (flights that have not left yet)
-- Params: @Now
SELECT f.FlightID, f.FlightNumber, f.DepartureDateTime, f.Status, dep.Code AS FromCode, arr.Code AS ToCode,
       (SELECT COUNT(*) FROM Ticket t WHERE t.FlightID = f.FlightID AND t.Status <> 'cancelled') AS Passengers
FROM Flight f
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
WHERE f.DepartureDateTime >= @Now
ORDER BY f.DepartureDateTime;

-- ============================================================================
-- ADMINISTRATOR
-- ============================================================================

-- Q39 Find a passenger by username (counter booking)
-- Params: @Username
SELECT ps.PersonID
FROM Passenger ps
JOIN Person pe ON pe.PersonID = ps.PersonID
JOIN UserAccount u ON u.UserID = pe.UserID
WHERE u.Username = @Username;

-- Q40 Create a staff or admin account (T-SQL block)
-- Params: @Username, @PasswordHash, @Role, @Name, @Contact, @Position
-- Start the staff account transaction.
BEGIN TRANSACTION;
-- Insert the staff or admin login account.
INSERT INTO UserAccount (Username, PasswordHash, Role) VALUES (@Username, @PasswordHash, @Role);
-- Capture the generated UserID.
DECLARE @StaffUserID INT = SCOPE_IDENTITY();
-- Insert the person linked to the new account.
INSERT INTO Person (Name, Contact, UserID) VALUES (@Name, @Contact, @StaffUserID);
-- Capture the generated PersonID.
DECLARE @StaffPersonID INT = SCOPE_IDENTITY();
-- Insert the employee row with its position.
INSERT INTO Employee (PersonID, Position) VALUES (@StaffPersonID, @Position);
-- Commit all three inserts together.
COMMIT TRANSACTION;

-- Q41 All accounts
SELECT u.UserID, u.Username, u.Role, p.Name, e.Position,
       CASE WHEN ps.PersonID IS NOT NULL THEN 1 ELSE 0 END AS IsPassenger
FROM UserAccount u
JOIN Person p ON p.UserID = u.UserID
LEFT JOIN Employee  e  ON e.PersonID  = p.PersonID
LEFT JOIN Passenger ps ON ps.PersonID = p.PersonID
ORDER BY u.Role, u.Username;

-- Q42 Flights list for the admin
SELECT f.FlightID, f.FlightNumber, f.DepartureDateTime, f.ArrivalDateTime, f.Status,
       dep.Code AS FromCode, arr.Code AS ToCode, a.Model, a.SeatCount
FROM Flight f
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
JOIN Aircraft a  ON a.AircraftID = f.AircraftID
ORDER BY f.DepartureDateTime;

-- Q43 Add a flight; then the C# code adds one Seat row per seat of the aircraft (T-SQL block)
-- Params: @FlightNumber, @Departure, @Arrival, @RouteID, @AircraftID, and per seat: @SeatNumber, @FareClassID
INSERT INTO Flight (FlightNumber, DepartureDateTime, ArrivalDateTime, RouteID, AircraftID)
VALUES (@FlightNumber, @Departure, @Arrival, @RouteID, @AircraftID);
-- DECLARE @NewFlightID INT = SCOPE_IDENTITY();
-- INSERT INTO Seat (FlightID, SeatNumber, FareClassID) VALUES (@NewFlightID, @SeatNumber, @FareClassID);

-- Q44 Edit a flight (time, route, aircraft)
-- Params: @FlightID, @FlightNumber, @Departure, @Arrival, @RouteID, @AircraftID
UPDATE Flight
SET FlightNumber = @FlightNumber, DepartureDateTime = @Departure, ArrivalDateTime = @Arrival,
    RouteID = @RouteID, AircraftID = @AircraftID
WHERE FlightID = @FlightID;

-- Q45 Routes list
SELECT r.RouteID, dep.Code AS FromCode, dep.City AS FromCity, arr.Code AS ToCode, arr.City AS ToCity,
       r.Distance, r.BaseFare
FROM Route r
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
ORDER BY dep.Code, arr.Code;

-- Q46 Add a route
-- Params: @DepAirportID, @ArrAirportID, @Distance, @BaseFare
INSERT INTO Route (DepAirportID, ArrAirportID, Distance, BaseFare) VALUES (@DepAirportID, @ArrAirportID, @Distance, @BaseFare);

-- Q47 Change distance and base fare of a route
-- Params: @RouteID, @Distance, @BaseFare
UPDATE Route SET Distance = @Distance, BaseFare = @BaseFare WHERE RouteID = @RouteID;

-- Q48 Add an airport
-- Params: @Code, @Name, @City
INSERT INTO Airport (Code, Name, City) VALUES (@Code, @Name, @City);

-- Q49 Add an aircraft
-- Params: @Model, @SeatCount
INSERT INTO Aircraft (Model, SeatCount) VALUES (@Model, @SeatCount);

-- Q50 Aircraft list
SELECT AircraftID, Model, SeatCount FROM Aircraft ORDER BY Model;

-- Q51 Crew members
SELECT CrewID, Name, Role FROM CrewMember ORDER BY Role, Name;

-- Q52 Crew of one flight
-- Params: @FlightID
SELECT c.CrewID, c.Name, c.Role
FROM CrewAssignment ca
JOIN CrewMember c ON c.CrewID = ca.CrewID
WHERE ca.FlightID = @FlightID
ORDER BY c.Role, c.Name;

-- Q53 Crew members who are free during a flight (nobody works two overlapping flights)
-- Params: @FlightID
SELECT c.CrewID, c.Name, c.Role
FROM CrewMember c
WHERE NOT EXISTS (
    SELECT 1
    FROM CrewAssignment ca
    JOIN Flight other ON other.FlightID = ca.FlightID
    JOIN Flight target ON target.FlightID = @FlightID
    WHERE ca.CrewID = c.CrewID AND other.FlightID <> target.FlightID
      AND other.DepartureDateTime < target.ArrivalDateTime
      AND other.ArrivalDateTime > target.DepartureDateTime)
  AND NOT EXISTS (SELECT 1 FROM CrewAssignment x WHERE x.CrewID = c.CrewID AND x.FlightID = @FlightID)
ORDER BY c.Role, c.Name;

-- Q54 Assign a crew member to a flight
-- Params: @CrewID, @FlightID
INSERT INTO CrewAssignment (CrewID, FlightID) VALUES (@CrewID, @FlightID);

-- Q55 Remove a crew member from a flight
-- Params: @CrewID, @FlightID
DELETE FROM CrewAssignment WHERE CrewID = @CrewID AND FlightID = @FlightID;

-- Q56 Fare classes with their miles rate
SELECT FareClassID, ClassName, MilesRate FROM FareClass ORDER BY FareClassID;

-- Q57 Set how many miles a fare class earns per 100 km
-- Params: @FareClassID, @MilesRate
UPDATE FareClass SET MilesRate = @MilesRate WHERE FareClassID = @FareClassID;

-- Q58 Booking and cancellation history (filter by status, or NULL for all)
-- Params: @Status
SELECT b.BookingID, b.BookingDate, b.Status, p.Name AS Passenger,
       COUNT(t.TicketID) AS Tickets,
       COALESCE(SUM(t.FarePaid), 0) AS Amount
FROM Booking b
JOIN Person p ON p.PersonID = b.PassengerID
LEFT JOIN Ticket t ON t.BookingID = b.BookingID
WHERE (@Status IS NULL OR b.Status = @Status)
GROUP BY b.BookingID, b.BookingDate, b.Status, p.Name
ORDER BY b.BookingDate DESC;

-- ============================================================================
-- REPORTS (administrator)
-- ============================================================================

-- Q60 Revenue by route (active tickets only)
SELECT dep.Code AS FromCode, arr.Code AS ToCode,
       COUNT(t.TicketID) AS TicketsSold,
       SUM(t.FarePaid) AS Revenue
FROM Ticket t
JOIN Flight f    ON f.FlightID = t.FlightID
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
WHERE t.Status <> 'cancelled'
GROUP BY dep.Code, arr.Code
ORDER BY Revenue DESC;

-- Q61 How full each flight is
SELECT f.FlightNumber, f.DepartureDateTime, dep.Code AS FromCode, arr.Code AS ToCode, a.SeatCount,
       COUNT(t.TicketID) AS SeatsSold,
       ROUND(100.0 * COUNT(t.TicketID) / a.SeatCount, 1) AS FullPercent
FROM Flight f
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
JOIN Aircraft a  ON a.AircraftID = f.AircraftID
LEFT JOIN Ticket t ON t.FlightID = f.FlightID AND t.Status <> 'cancelled'
GROUP BY f.FlightID, f.FlightNumber, f.DepartureDateTime, dep.Code, arr.Code, a.SeatCount
ORDER BY FullPercent DESC;

-- Q62 The five routes that sell most
SELECT TOP 5 dep.Code AS FromCode, arr.Code AS ToCode, COUNT(t.TicketID) AS TicketsSold
FROM Ticket t
JOIN Flight f    ON f.FlightID = t.FlightID
JOIN Route r     ON r.RouteID = f.RouteID
JOIN Airport dep ON dep.AirportID = r.DepAirportID
JOIN Airport arr ON arr.AirportID = r.ArrAirportID
WHERE t.Status <> 'cancelled'
GROUP BY dep.Code, arr.Code
ORDER BY TicketsSold DESC, dep.Code, arr.Code;

-- Q63 Revenue per month (by booking date)
SELECT YEAR(b.BookingDate) AS Yr, MONTH(b.BookingDate) AS Mo, SUM(t.FarePaid) AS Revenue
FROM Booking b
JOIN Ticket t ON t.BookingID = b.BookingID
WHERE t.Status <> 'cancelled'
GROUP BY YEAR(b.BookingDate), MONTH(b.BookingDate)
ORDER BY Yr, Mo;

-- Q64 Crew list per flight (for the schedule screen)
SELECT f.FlightNumber, STRING_AGG(c.Name, ', ') AS Crew
FROM Flight f
JOIN CrewAssignment ca ON ca.FlightID = f.FlightID
JOIN CrewMember c ON c.CrewID = ca.CrewID
GROUP BY f.FlightID, f.FlightNumber
ORDER BY f.FlightNumber;
