namespace Aerion.Data;

public class BookResult
{
    public bool Ok { get; set; }
    public string Message { get; set; } = "";
    public int BookingId { get; set; }

    public BookResult(bool ok, string message, int bookingId = 0)
    {
        Ok = ok;
        Message = message;
        BookingId = bookingId;
    }
}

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
    public static decimal PriceFactor(string className)
    {
        if (className == "Business") return BusinessFareFactor;
        return 1m;
    }

    public int MilesBalance(int passengerId)
    {
        Dictionary<string, object?> ps = new Dictionary<string, object?>();
        ps.Add("@p", passengerId);
        return _db.Int("SELECT MilesBalance FROM LoyaltyAccount WHERE PassengerID = @p", ps);
    }

    public BookResult Book(int flightId, int passengerId, List<string> seats, string method,
        int milesUnits, bool staffDiscount = false)
    {
        if (seats.Count == 0) return new BookResult(false, "Select at least one seat.");
        if (seats.Count > 9) return new BookResult(false, "You can book up to 9 seats at once.");
        if (method != "card" && method != "cash" && method != "bank transfer")
            return new BookResult(false, "Choose a valid payment method.");

        DbTransaction? tx = null;
        try
        {
            tx = _db.BeginTransaction();

            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@f", flightId);
            DataTable flights = tx.Select(
                "SELECT f.Status, f.DepartureDateTime, r.BaseFare, r.Distance " +
                "FROM Flight f JOIN Route r ON r.RouteID = f.RouteID WHERE f.FlightID = @f", ps);
            if (flights.Rows.Count == 0)
            {
                tx.Rollback();
                return new BookResult(false, "Flight not found.");
            }
            DataRow flight = flights.Rows[0];
            string status = Row.Str(flight, "Status");
            DateTime dep = Row.Date(flight, "DepartureDateTime");
            decimal fare = Row.Dec(flight, "BaseFare");
            int km = Row.Int(flight, "Distance");
            if (status == "cancelled" || dep <= DateTime.Now)
            {
                tx.Rollback();
                return new BookResult(false, "This flight is no longer open for booking.");
            }

            // Discount from loyalty miles (only valid for the passenger's own balance).
            Dictionary<string, object?> psLoyalty = new Dictionary<string, object?>();
            psLoyalty.Add("@p", passengerId);
            DataTable loyaltyRows = tx.Select(
                "SELECT LoyaltyID, MilesBalance FROM LoyaltyAccount WITH (UPDLOCK, HOLDLOCK) WHERE PassengerID = @p", psLoyalty);
            if (loyaltyRows.Rows.Count == 0)
            {
                tx.Rollback();
                return new BookResult(false, "Passenger profile not found.");
            }
            DataRow loyalty = loyaltyRows.Rows[0];
            int loyaltyId = Row.Int(loyalty, "LoyaltyID");
            int balance = Row.Int(loyalty, "MilesBalance");

            int units = Math.Max(0, Math.Min(milesUnits, Math.Min(MaxDiscountUnits, balance / MilesPerDiscount)));
            int discountPercent = units * DiscountPerUnit + (staffDiscount ? StaffDiscountPercent : 0);
            decimal discount = discountPercent / 100m;

            Dictionary<string, object?> psBooking = new Dictionary<string, object?>();
            psBooking.Add("@p", passengerId);
            int bookingId = Convert.ToInt32(tx.Scalar(
                "INSERT INTO Booking (PassengerID) OUTPUT INSERTED.BookingID VALUES (@p)", psBooking));

            decimal total = 0;
            int earned = 0;
            foreach (string seat in seats)
            {
                Dictionary<string, object?> psSeat = new Dictionary<string, object?>();
                psSeat.Add("@f", flightId);
                psSeat.Add("@s", seat);
                DataTable classes = tx.Select(
                    "SELECT fc.ClassName, fc.MilesRate FROM Seat s JOIN FareClass fc ON fc.FareClassID = s.FareClassID " +
                    "WHERE s.FlightID = @f AND s.SeatNumber = @s", psSeat);
                if (classes.Rows.Count == 0) throw new InvalidOperationException("Seat " + seat + " does not exist on this flight.");
                DataRow cls = classes.Rows[0];

                // A seat is free when it has no active ticket. The unique index UX_Ticket_ActiveSeat
                // is the last guard if two people book the same seat at the same moment.
                int used = Convert.ToInt32(tx.Scalar(
                    "SELECT COUNT(*) FROM Ticket WHERE FlightID = @f AND SeatNumber = @s AND Status <> 'cancelled'", psSeat));
                if (used > 0) throw new InvalidOperationException("Seat " + seat + " is no longer available.");

                decimal paid = Math.Round(fare * PriceFactor(Row.Str(cls, "ClassName")) * (1 - discount), 2);
                total += paid;
                earned += (int)(km / 100m * Row.Dec(cls, "MilesRate"));

                Dictionary<string, object?> psTicket = new Dictionary<string, object?>();
                psTicket.Add("@fare", paid);
                psTicket.Add("@b", bookingId);
                psTicket.Add("@f", flightId);
                psTicket.Add("@s", seat);
                int ticketId = Convert.ToInt32(tx.Scalar(
                    "INSERT INTO Ticket (FarePaid, BookingID, FlightID, SeatNumber) OUTPUT INSERTED.TicketID " +
                    "VALUES (@fare, @b, @f, @s)", psTicket));

                Dictionary<string, object?> psBag = new Dictionary<string, object?>();
                psBag.Add("@tag", "AR" + ticketId.ToString("D7"));
                psBag.Add("@t", ticketId);
                tx.Execute("INSERT INTO Baggage (TagNumber, TicketID) VALUES (@tag, @t)", psBag);
            }

            Dictionary<string, object?> psPayment = new Dictionary<string, object?>();
            psPayment.Add("@a", total);
            psPayment.Add("@m", method);
            psPayment.Add("@b", bookingId);
            tx.Execute("INSERT INTO Payment (Amount, Method, BookingID) VALUES (@a, @m, @b)", psPayment);

            // Miles: spend first, then earn on this booking.
            Dictionary<string, object?> psMax = new Dictionary<string, object?>();
            psMax.Add("@l", loyaltyId);
            int entry = Convert.ToInt32(tx.Scalar("SELECT COALESCE(MAX(EntryNo), 0) + 1 FROM LoyaltyMiles WHERE LoyaltyID = @l", psMax));
            if (units > 0)
            {
                Dictionary<string, object?> psSpend = new Dictionary<string, object?>();
                psSpend.Add("@l", loyaltyId);
                psSpend.Add("@e", entry);
                psSpend.Add("@m", -units * MilesPerDiscount);
                psSpend.Add("@n", $"Booking {bookingId}: {units * DiscountPerUnit}% discount");
                tx.Execute("INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@l, @e, @m, @n)", psSpend);
                entry++;
            }
            Dictionary<string, object?> psEarn = new Dictionary<string, object?>();
            psEarn.Add("@l", loyaltyId);
            psEarn.Add("@e", entry);
            psEarn.Add("@m", earned);
            psEarn.Add("@n", $"Booking {bookingId}: miles earned");
            tx.Execute("INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@l, @e, @m, @n)", psEarn);

            Dictionary<string, object?> psBalance = new Dictionary<string, object?>();
            psBalance.Add("@d", earned - units * MilesPerDiscount);
            psBalance.Add("@l", loyaltyId);
            tx.Execute("UPDATE LoyaltyAccount SET MilesBalance = MilesBalance + @d WHERE LoyaltyID = @l", psBalance);

            tx.Commit();

            string note = discountPercent > 0 ? $" ({discountPercent}% discount applied)" : "";
            int newBalance = balance + earned - units * MilesPerDiscount;
            string miles = $" Miles: used {units * MilesPerDiscount}, earned {earned}, balance {newBalance}.";
            return new BookResult(true,
                $"Booking {bookingId} confirmed: seat{(seats.Count > 1 ? "s" : "")} {string.Join(", ", seats)}. Total ${total:N2}{note}.{miles}",
                bookingId);
        }
        catch (InvalidOperationException ex)
        {
            if (tx != null) tx.Rollback();
            return new BookResult(false, ex.Message);
        }
        catch (SqlException)
        {
            if (tx != null) tx.Rollback();
            return new BookResult(false, "Could not save the booking. A seat may have just been taken, please try again.");
        }
        finally
        {
            if (tx != null) tx.Close();
        }
    }

    public BookResult Cancel(int bookingId, int? onlyPassengerId)
    {
        DbTransaction? tx = null;
        try
        {
            tx = _db.BeginTransaction();

            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@b", bookingId);
            DataTable bookings = tx.Select(
                "SELECT b.PassengerID, b.Status, MIN(f.DepartureDateTime) AS Dep FROM Booking b " +
                "JOIN Ticket t ON t.BookingID = b.BookingID JOIN Flight f ON f.FlightID = t.FlightID " +
                "WHERE b.BookingID = @b GROUP BY b.PassengerID, b.Status", ps);
            if (bookings.Rows.Count == 0)
            {
                tx.Rollback();
                return new BookResult(false, "Booking not found.");
            }
            DataRow b = bookings.Rows[0];
            int passengerId = Row.Int(b, "PassengerID");
            string bookingStatus = Row.Str(b, "Status");
            DateTime dep = Row.Date(b, "Dep");
            if (onlyPassengerId != null && passengerId != onlyPassengerId)
            {
                tx.Rollback();
                return new BookResult(false, "Booking not found.");
            }
            if (bookingStatus == "cancelled")
            {
                tx.Rollback();
                return new BookResult(false, "This booking is already cancelled.");
            }
            if (dep <= DateTime.Now)
            {
                tx.Rollback();
                return new BookResult(false, "A flight that already left cannot be cancelled.");
            }

            // Only one request can flip the status, so miles are never refunded twice.
            int flipped = tx.Execute("UPDATE Booking SET Status = 'cancelled' WHERE BookingID = @b AND Status = 'confirmed'", ps);
            if (flipped != 1)
            {
                tx.Rollback();
                return new BookResult(false, "This booking is already cancelled.");
            }

            // A cancelled ticket leaves the unique seat index, so its seat is free again.
            tx.Execute("UPDATE Ticket SET Status = 'cancelled' WHERE BookingID = @b", ps);
            // The refund is stored as a negative payment.
            tx.Execute("INSERT INTO Payment (Amount, Method, BookingID) " +
                       "SELECT -SUM(Amount), MIN(Method), BookingID FROM Payment WHERE BookingID = @b GROUP BY BookingID", ps);

            // Give back the spent miles and take back the earned ones (what this booking added to the history).
            Dictionary<string, object?> psLoyalty = new Dictionary<string, object?>();
            psLoyalty.Add("@p", passengerId);
            DataTable loyalties = tx.Select("SELECT LoyaltyID, MilesBalance FROM LoyaltyAccount WHERE PassengerID = @p", psLoyalty);
            DataRow loyalty = loyalties.Rows[0];
            int loyaltyId = Row.Int(loyalty, "LoyaltyID");
            int balance = Row.Int(loyalty, "MilesBalance");

            Dictionary<string, object?> psNet = new Dictionary<string, object?>();
            psNet.Add("@l", loyaltyId);
            psNet.Add("@like", $"Booking {bookingId}: %");
            int net = Convert.ToInt32(tx.Scalar(
                "SELECT COALESCE(SUM(Miles), 0) FROM LoyaltyMiles WHERE LoyaltyID = @l AND Note LIKE @like", psNet));
            int change = Math.Max(-net, -balance); // the balance never goes below zero

            Dictionary<string, object?> psMax = new Dictionary<string, object?>();
            psMax.Add("@l", loyaltyId);
            int entry = Convert.ToInt32(tx.Scalar("SELECT COALESCE(MAX(EntryNo), 0) + 1 FROM LoyaltyMiles WHERE LoyaltyID = @l", psMax));

            Dictionary<string, object?> psEntry = new Dictionary<string, object?>();
            psEntry.Add("@l", loyaltyId);
            psEntry.Add("@e", entry);
            psEntry.Add("@m", change);
            psEntry.Add("@n", $"Booking {bookingId} cancelled");
            tx.Execute("INSERT INTO LoyaltyMiles (LoyaltyID, EntryNo, Miles, Note) VALUES (@l, @e, @m, @n)", psEntry);

            Dictionary<string, object?> psBalance = new Dictionary<string, object?>();
            psBalance.Add("@c", change);
            psBalance.Add("@l", loyaltyId);
            tx.Execute("UPDATE LoyaltyAccount SET MilesBalance = MilesBalance + @c WHERE LoyaltyID = @l", psBalance);

            tx.Commit();
            return new BookResult(true, $"Booking {bookingId} cancelled and the payment was refunded.", bookingId);
        }
        catch (SqlException)
        {
            if (tx != null) tx.Rollback();
            return new BookResult(false, "Could not cancel the booking. Please try again.");
        }
        finally
        {
            if (tx != null) tx.Close();
        }
    }

    // Move a ticket to another free seat of the same class (passenger "change" and staff move).
    public BookResult ChangeSeat(int ticketId, string newSeat, int? onlyPassengerId)
    {
        DbTransaction? tx = null;
        try
        {
            tx = _db.BeginTransaction();

            Dictionary<string, object?> ps = new Dictionary<string, object?>();
            ps.Add("@t", ticketId);
            DataTable tickets = tx.Select(
                "SELECT t.FlightID, t.SeatNumber, t.Status, b.PassengerID, s.FareClassID, f.DepartureDateTime " +
                "FROM Ticket t JOIN Booking b ON b.BookingID = t.BookingID " +
                "JOIN Flight f ON f.FlightID = t.FlightID " +
                "JOIN Seat s ON s.FlightID = t.FlightID AND s.SeatNumber = t.SeatNumber " +
                "WHERE t.TicketID = @t", ps);
            if (tickets.Rows.Count == 0)
            {
                tx.Rollback();
                return new BookResult(false, "Ticket not found.");
            }
            DataRow t = tickets.Rows[0];
            int flightId = Row.Int(t, "FlightID");
            string oldSeat = Row.Str(t, "SeatNumber");
            string ticketStatus = Row.Str(t, "Status");
            int passengerId = Row.Int(t, "PassengerID");
            int fareClassId = Row.Int(t, "FareClassID");
            DateTime dep = Row.Date(t, "DepartureDateTime");

            if (onlyPassengerId != null && passengerId != onlyPassengerId)
            {
                tx.Rollback();
                return new BookResult(false, "Ticket not found.");
            }
            if (ticketStatus == "cancelled")
            {
                tx.Rollback();
                return new BookResult(false, "This ticket is cancelled.");
            }
            if (dep <= DateTime.Now)
            {
                tx.Rollback();
                return new BookResult(false, "The flight already left.");
            }
            if (oldSeat == newSeat)
            {
                tx.Rollback();
                return new BookResult(false, "That is already your seat.");
            }

            Dictionary<string, object?> psSeat = new Dictionary<string, object?>();
            psSeat.Add("@f", flightId);
            psSeat.Add("@s", newSeat);
            psSeat.Add("@c", fareClassId);
            int sameClass = Convert.ToInt32(tx.Scalar(
                "SELECT COUNT(*) FROM Seat s WHERE s.FlightID = @f AND s.SeatNumber = @s AND s.FareClassID = @c " +
                "AND NOT EXISTS (SELECT 1 FROM Ticket x WHERE x.FlightID = s.FlightID AND x.SeatNumber = s.SeatNumber AND x.Status <> 'cancelled')",
                psSeat));
            if (sameClass != 1)
            {
                tx.Rollback();
                return new BookResult(false, "Pick a free seat in the same class.");
            }

            Dictionary<string, object?> psUpdate = new Dictionary<string, object?>();
            psUpdate.Add("@s", newSeat);
            psUpdate.Add("@t", ticketId);
            tx.Execute("UPDATE Ticket SET SeatNumber = @s WHERE TicketID = @t", psUpdate);

            tx.Commit();
            return new BookResult(true, $"Seat changed from {oldSeat} to {newSeat}.");
        }
        catch (SqlException)
        {
            if (tx != null) tx.Rollback();
            return new BookResult(false, "Could not change the seat. Please try again.");
        }
        finally
        {
            if (tx != null) tx.Close();
        }
    }
}
