namespace Aerion.Data;

public record FareInfo(string Name, decimal MilesRate);

public record BookResult(bool Ok, string Message, int BookingId = 0);

// Booking rules live here so the passenger page and the staff counter page share them.
public class BookingService
{
    public const int MilesPerDiscount = 40;   // every 40 miles ...
    public const int DiscountPerUnit = 10;    // ... gives 10% off
    public const int MaxDiscountUnits = 3;    // up to 30%
    public const int StaffDiscountPercent = 10; // staff and admins who fly as passengers
    public const decimal BusinessFareFactor = 2.8m; // business seat = 2.8 x the route base fare

    private readonly Db _db;

    public BookingService(Db db)
    {
        _db = db;
    }

    // The price factor is a business rule, so it is not stored in the FareClass table.
    public static decimal PriceFactor(string className) => className == "Business" ? BusinessFareFactor : 1m;

    public Dictionary<string, FareInfo> FareClasses()
    {
        var list = _db.Query(
            "SELECT ClassName, MilesRate FROM FareClass",
            r => new FareInfo(r.Str("ClassName"), r.Dec("MilesRate")));
        return list.ToDictionary(f => f.Name);
    }

    public int MilesBalance(int passengerId)
    {
        return _db.Int("SELECT MilesBalance FROM LoyaltyAccount WHERE PassengerID = @p", ("@p", passengerId));
    }

    public BookResult Book(int flightId, int passengerId, List<string> seats, string method,
        int milesUnits, bool staffDiscount = false)
    {
        if (seats.Count == 0) return new BookResult(false, "Select at least one seat.");
        if (seats.Count > 9) return new BookResult(false, "You can book up to 9 seats at once.");
        if (method != "card" && method != "cash" && method != "bank transfer")
            return new BookResult(false, "Choose a valid payment method.");

        try
        {
            return _db.InTransaction(tx =>
            {
                var flight = tx.Query(
                    "SELECT f.Status, f.DepartureDateTime, r.BaseFare, r.Distance " +
                    "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID WHERE f.FlightID = @f",
                    r => new { Status = r.Str("Status"), Dep = r.Date("DepartureDateTime"), Fare = r.Dec("BaseFare"), Km = r.Int("Distance") },
                    ("@f", flightId)).FirstOrDefault();
                if (flight == null) return new BookResult(false, "Flight not found.");
                if (flight.Status == "cancelled" || flight.Dep <= DateTime.Now)
                    return new BookResult(false, "This flight is no longer open for booking.");

                // Discount from loyalty miles (only valid for the passenger's own balance).
                var loyalty = tx.Query(
                    "SELECT LoyaltyID, MilesBalance FROM LoyaltyAccount WITH (UPDLOCK, HOLDLOCK) WHERE PassengerID = @p",
                    r => new { Id = r.Int("LoyaltyID"), Balance = r.Int("MilesBalance") }, ("@p", passengerId)).FirstOrDefault();
                if (loyalty == null) return new BookResult(false, "Passenger profile not found.");
                int balance = loyalty.Balance;
                int units = Math.Max(0, Math.Min(milesUnits, Math.Min(MaxDiscountUnits, balance / MilesPerDiscount)));
                int discountPercent = units * DiscountPerUnit + (staffDiscount ? StaffDiscountPercent : 0);
                decimal discount = discountPercent / 100m;

                int bookingId = Convert.ToInt32(tx.Scalar(
                    "INSERT INTO Booking (PassengerID) OUTPUT INSERTED.BookingID VALUES (@p)", ("@p", passengerId)));

                decimal total = 0;
                int earned = 0;
                foreach (var seat in seats)
                {
                    var cls = tx.Query(
                        "SELECT fc.ClassName, fc.MilesRate FROM Seat s JOIN FareClass fc ON fc.FareClassID = s.FareClassID " +
                        "WHERE s.FlightID = @f AND s.SeatNumber = @s",
                        r => new { Name = r.Str("ClassName"), Miles = r.Dec("MilesRate") },
                        ("@f", flightId), ("@s", seat)).FirstOrDefault();
                    if (cls == null) throw new InvalidOperationException("Seat " + seat + " does not exist on this flight.");

                    // A seat is free when it has no active ticket. The unique index UX_Ticket_ActiveSeat
                    // is the last guard if two people book the same seat at the same moment.
                    int used = Convert.ToInt32(tx.Scalar(
                        "SELECT COUNT(*) FROM Ticket WHERE FlightID = @f AND SeatNumber = @s AND Status <> 'cancelled'",
                        ("@f", flightId), ("@s", seat)));
                    if (used > 0) throw new InvalidOperationException("Seat " + seat + " is no longer available.");

                    decimal paid = Math.Round(flight.Fare * PriceFactor(cls.Name) * (1 - discount), 2);
                    total += paid;
                    earned += (int)(flight.Km / 100m * cls.Miles);

                    int ticketId = Convert.ToInt32(tx.Scalar(
                        "INSERT INTO Ticket (FarePaid, BookingID, FlightID, SeatNumber) OUTPUT INSERTED.TicketID " +
                        "VALUES (@fare, @b, @f, @s)",
                        ("@fare", paid), ("@b", bookingId), ("@f", flightId), ("@s", seat)));
                    tx.Execute(
                        "INSERT INTO Baggage (TagNumber, TicketID) VALUES (@tag, @t)",
                        ("@tag", "AR" + ticketId.ToString("D7")), ("@t", ticketId));
                }

                tx.Execute("INSERT INTO Payment (Amount, Method, BookingID) VALUES (@a, @m, @b)",
                    ("@a", total), ("@m", method), ("@b", bookingId));

                // Miles: spend first, then earn on this booking.
                int entry = Convert.ToInt32(tx.Scalar("SELECT COALESCE(MAX(EntryNo), 0) + 1 FROM LoyaltyMiles WHERE LoyaltyID = @l", ("@l", loyalty.Id)));
                if (units > 0)
                {
                    tx.Execute("INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@l, @e, @m, @n)",
                        ("@l", loyalty.Id), ("@e", entry++), ("@m", -units * MilesPerDiscount), ("@n", $"Booking {bookingId}: {units * DiscountPerUnit}% discount"));
                }
                tx.Execute("INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@l, @e, @m, @n)",
                    ("@l", loyalty.Id), ("@e", entry), ("@m", earned), ("@n", $"Booking {bookingId}: miles earned"));
                tx.Execute("UPDATE LoyaltyAccount SET MilesBalance = MilesBalance + @d WHERE LoyaltyID = @l",
                    ("@d", earned - units * MilesPerDiscount), ("@l", loyalty.Id));

                string note = discountPercent > 0 ? $" ({discountPercent}% discount applied)" : "";
                int newBalance = balance + earned - units * MilesPerDiscount;
                string miles = $" Miles: used {units * MilesPerDiscount}, earned {earned}, balance {newBalance}.";
                return new BookResult(true,
                    $"Booking {bookingId} confirmed: seat{(seats.Count > 1 ? "s" : "")} {string.Join(", ", seats)}. Total ${total:N2}{note}.{miles}",
                    bookingId);
            });
        }
        catch (InvalidOperationException ex)
        {
            return new BookResult(false, ex.Message);
        }
        catch (SqlException)
        {
            return new BookResult(false, "Could not save the booking. A seat may have just been taken, please try again.");
        }
    }

    public BookResult Cancel(int bookingId, int? onlyPassengerId)
    {
        try
        {
            return _db.InTransaction(tx =>
            {
                var b = tx.Query(
                    "SELECT b.PassengerID, b.Status, MIN(f.DepartureDateTime) AS Dep FROM Booking b " +
                    "JOIN Ticket t ON t.BookingID = b.BookingID JOIN Flight f ON f.FlightID = t.FlightID " +
                    "WHERE b.BookingID = @b GROUP BY b.PassengerID, b.Status",
                    r => new { Pid = r.Int("PassengerID"), Status = r.Str("Status"), Dep = r.Date("Dep") },
                    ("@b", bookingId)).FirstOrDefault();
                if (b == null || (onlyPassengerId != null && b.Pid != onlyPassengerId))
                    return new BookResult(false, "Booking not found.");
                if (b.Status == "cancelled") return new BookResult(false, "This booking is already cancelled.");
                if (b.Dep <= DateTime.Now) return new BookResult(false, "A flight that already left cannot be cancelled.");

                // Only one request can flip the status, so miles are never refunded twice.
                int flipped = tx.Execute("UPDATE Booking SET Status = 'cancelled' WHERE BookingID = @b AND Status = 'confirmed'", ("@b", bookingId));
                if (flipped != 1) return new BookResult(false, "This booking is already cancelled.");

                // A cancelled ticket leaves the unique seat index, so its seat is free again.
                tx.Execute("UPDATE Ticket SET Status = 'cancelled' WHERE BookingID = @b", ("@b", bookingId));
                // The refund is stored as a negative payment.
                tx.Execute("INSERT INTO Payment (Amount, Method, BookingID) " +
                           "SELECT -SUM(Amount), MIN(Method), BookingID FROM Payment WHERE BookingID = @b GROUP BY BookingID", ("@b", bookingId));

                // Give back the spent miles and take back the earned ones (what this booking added to the history).
                var loyalty = tx.Query("SELECT LoyaltyID, MilesBalance FROM LoyaltyAccount WHERE PassengerID = @p",
                    r => new { Id = r.Int("LoyaltyID"), Balance = r.Int("MilesBalance") }, ("@p", b.Pid)).First();
                int net = Convert.ToInt32(tx.Scalar(
                    "SELECT COALESCE(SUM(Miles), 0) FROM LoyaltyMiles WHERE LoyaltyID = @l AND Note LIKE @like",
                    ("@l", loyalty.Id), ("@like", $"Booking {bookingId}: %")));
                int change = Math.Max(-net, -loyalty.Balance); // the balance never goes below zero
                int entry = Convert.ToInt32(tx.Scalar("SELECT COALESCE(MAX(EntryNo), 0) + 1 FROM LoyaltyMiles WHERE LoyaltyID = @l", ("@l", loyalty.Id)));
                tx.Execute("INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@l, @e, @m, @n)",
                    ("@l", loyalty.Id), ("@e", entry), ("@m", change), ("@n", $"Booking {bookingId} cancelled"));
                tx.Execute("UPDATE LoyaltyAccount SET MilesBalance = MilesBalance + @c WHERE LoyaltyID = @l",
                    ("@c", change), ("@l", loyalty.Id));
                return new BookResult(true, $"Booking {bookingId} cancelled and the payment was refunded.", bookingId);
            });
        }
        catch (SqlException)
        {
            return new BookResult(false, "Could not cancel the booking. Please try again.");
        }
    }

    // Move a ticket to another free seat of the same class (passenger "change" and staff move).
    public BookResult ChangeSeat(int ticketId, string newSeat, int? onlyPassengerId)
    {
        try
        {
            return _db.InTransaction(tx =>
            {
                var t = tx.Query(
                    "SELECT t.FlightID, t.SeatNumber, t.Status, b.PassengerID, s.FareClassID, f.DepartureDateTime " +
                    "FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
                    "JOIN Flight f ON f.FlightID = t.FlightID " +
                    "JOIN Seat s ON s.FlightID = t.FlightID AND s.SeatNumber = t.SeatNumber " +
                    "WHERE t.TicketID = @t",
                    r => new { Flight = r.Int("FlightID"), Seat = r.Str("SeatNumber"), Status = r.Str("Status"), Pid = r.Int("PassengerID"), Fc = r.Int("FareClassID"), Dep = r.Date("DepartureDateTime") },
                    ("@t", ticketId)).FirstOrDefault();
                if (t == null || (onlyPassengerId != null && t.Pid != onlyPassengerId))
                    return new BookResult(false, "Ticket not found.");
                if (t.Status == "cancelled") return new BookResult(false, "This ticket is cancelled.");
                if (t.Dep <= DateTime.Now) return new BookResult(false, "The flight already left.");
                if (t.Seat == newSeat) return new BookResult(false, "That is already your seat.");

                int sameClass = Convert.ToInt32(tx.Scalar(
                    "SELECT COUNT(*) FROM Seat s WHERE s.FlightID = @f AND s.SeatNumber = @s AND s.FareClassID = @c " +
                    "AND NOT EXISTS (SELECT 1 FROM Ticket x WHERE x.FlightID = s.FlightID AND x.SeatNumber = s.SeatNumber AND x.Status <> 'cancelled')",
                    ("@f", t.Flight), ("@s", newSeat), ("@c", t.Fc)));
                if (sameClass != 1) return new BookResult(false, "Pick a free seat in the same class.");

                tx.Execute("UPDATE Ticket SET SeatNumber = @s WHERE TicketID = @t", ("@s", newSeat), ("@t", ticketId));
                return new BookResult(true, $"Seat changed from {t.Seat} to {newSeat}.");
            });
        }
        catch (SqlException)
        {
            return new BookResult(false, "Could not change the seat. Please try again.");
        }
    }
}
