-- Aerion Airline Management - SQL Server schema (CSAI 202)
IF DB_ID('AerionAirline') IS NULL CREATE DATABASE AerionAirline;
GO
USE AerionAirline;
GO

CREATE TABLE UserAccount (
    UserID       INT IDENTITY PRIMARY KEY,
    Username     NVARCHAR(50)  NOT NULL UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CHECK (Role IN ('passenger','staff','admin'))
);

CREATE TABLE Passenger (
    PassengerID    INT IDENTITY PRIMARY KEY,
    UserID         INT NOT NULL UNIQUE REFERENCES UserAccount(UserID),
    Name           NVARCHAR(100) NOT NULL,
    PassportNumber NVARCHAR(20)  NOT NULL UNIQUE,
    Contact        NVARCHAR(200) NULL
);

CREATE TABLE Employee (
    EmployeeID INT IDENTITY PRIMARY KEY,
    UserID     INT NOT NULL UNIQUE REFERENCES UserAccount(UserID),
    Name       NVARCHAR(100) NOT NULL,
    Position   NVARCHAR(50)  NOT NULL
);

CREATE TABLE CrewMember (
    CrewID    INT IDENTITY PRIMARY KEY,
    Name      NVARCHAR(100) NOT NULL,
    CrewRole  NVARCHAR(30)  NOT NULL CHECK (CrewRole IN ('pilot','co-pilot','cabin crew')),
    LicenseNo NVARCHAR(30)  NULL
);

CREATE TABLE Airport (
    AirportID INT IDENTITY PRIMARY KEY,
    Code      NVARCHAR(5)   NOT NULL UNIQUE,
    Name      NVARCHAR(100) NOT NULL,
    City      NVARCHAR(60)  NOT NULL,
    Country   NVARCHAR(60)  NOT NULL
);

CREATE TABLE Route (
    RouteID            INT IDENTITY PRIMARY KEY,
    DepartureAirportID INT NOT NULL REFERENCES Airport(AirportID),
    ArrivalAirportID   INT NOT NULL REFERENCES Airport(AirportID),
    DistanceKm         INT NOT NULL CHECK (DistanceKm > 0),
    BaseFare           DECIMAL(10,2) NOT NULL CHECK (BaseFare > 0),
    CONSTRAINT UQ_Route UNIQUE (DepartureAirportID, ArrivalAirportID),
    CONSTRAINT CK_Route_Diff CHECK (DepartureAirportID <> ArrivalAirportID)
);

CREATE TABLE Aircraft (
    AircraftID         INT IDENTITY PRIMARY KEY,
    RegistrationNumber NVARCHAR(20) NOT NULL UNIQUE,
    Model              NVARCHAR(50) NOT NULL,
    TotalSeats         INT NOT NULL CHECK (TotalSeats BETWEEN 20 AND 500)
);

CREATE TABLE FareClass (
    FareClassID     INT IDENTITY PRIMARY KEY,
    ClassName       NVARCHAR(20) NOT NULL UNIQUE,
    PriceMultiplier DECIMAL(4,2) NOT NULL CHECK (PriceMultiplier > 0),
    MilesRate DECIMAL(4,2) NOT NULL CHECK (MilesRate > 0)
);

CREATE TABLE Flight (
    FlightID      INT IDENTITY PRIMARY KEY,
    RouteID       INT NOT NULL REFERENCES Route(RouteID),
    AircraftID    INT NOT NULL REFERENCES Aircraft(AircraftID),
    FlightNumber  NVARCHAR(10) NOT NULL,
    DepartureDateTime DATETIME2 NOT NULL,
    ArrivalDateTime   DATETIME2 NOT NULL,
    Status        NVARCHAR(20) NOT NULL DEFAULT 'on time' CHECK (Status IN ('on time','delayed','cancelled')),
    CONSTRAINT CK_Flight_Times CHECK (ArrivalDateTime > DepartureDateTime)
);

CREATE TABLE FlightCrew (
    FlightID INT NOT NULL REFERENCES Flight(FlightID),
    CrewID   INT NOT NULL REFERENCES CrewMember(CrewID),
    PRIMARY KEY (FlightID, CrewID)
);

CREATE TABLE Seat (
    SeatID      INT IDENTITY PRIMARY KEY,
    FlightID    INT NOT NULL REFERENCES Flight(FlightID),
    SeatNumber  NVARCHAR(5) NOT NULL,
    FareClassID INT NOT NULL REFERENCES FareClass(FareClassID),
    IsAvailable BIT NOT NULL DEFAULT 1,
    CONSTRAINT UQ_Seat UNIQUE (FlightID, SeatNumber)
);

CREATE TABLE Booking (
    BookingID          INT IDENTITY PRIMARY KEY,
    PassengerID        INT NOT NULL REFERENCES Passenger(PassengerID),
    FlightID           INT NOT NULL REFERENCES Flight(FlightID),
    BookedByEmployeeID INT NULL REFERENCES Employee(EmployeeID),
    BookingDate        DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Status             NVARCHAR(20) NOT NULL DEFAULT 'confirmed' CHECK (Status IN ('confirmed','cancelled')),
    DiscountPercent    INT NOT NULL DEFAULT 0,
    MilesRedeemed      INT NOT NULL DEFAULT 0,
    MilesEarned        INT NOT NULL DEFAULT 0,
    CancelledAt        DATETIME2 NULL
);

CREATE TABLE Ticket (
    TicketID   INT IDENTITY PRIMARY KEY,
    BookingID  INT NOT NULL REFERENCES Booking(BookingID),
    FlightID   INT NOT NULL REFERENCES Flight(FlightID),
    SeatNumber NVARCHAR(5) NULL,
    FarePaid   DECIMAL(10,2) NOT NULL,
    Status     NVARCHAR(20) NOT NULL DEFAULT 'issued' CHECK (Status IN ('issued','checked in','cancelled'))
);

CREATE TABLE Payment (
    PaymentID INT IDENTITY PRIMARY KEY,
    BookingID INT NOT NULL REFERENCES Booking(BookingID),
    Amount    DECIMAL(10,2) NOT NULL,
    Method    NVARCHAR(20) NOT NULL CHECK (Method IN ('card','cash','bank transfer')),
    Status    NVARCHAR(20) NOT NULL DEFAULT 'paid' CHECK (Status IN ('paid','refunded')),
    PaidAt    DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);

CREATE TABLE Baggage (
    BaggageID INT IDENTITY PRIMARY KEY,
    TicketID  INT NOT NULL REFERENCES Ticket(TicketID),
    TagNumber NVARCHAR(20) NOT NULL UNIQUE,
    WeightKg  DECIMAL(5,1) NOT NULL DEFAULT 0,
    Status    NVARCHAR(20) NOT NULL DEFAULT 'not checked in'
              CHECK (Status IN ('not checked in','checked in','loaded','delayed','lost','delivered')),
    CurrentLocation NVARCHAR(100) NULL
);

CREATE TABLE LoyaltyAccount (
    LoyaltyID    INT IDENTITY PRIMARY KEY,
    PassengerID  INT NOT NULL UNIQUE REFERENCES Passenger(PassengerID),
    MilesBalance INT NOT NULL DEFAULT 0 CHECK (MilesBalance >= 0)
);

CREATE TABLE LoyaltyTransaction (
    TransactionID INT IDENTITY PRIMARY KEY,
    LoyaltyID     INT NOT NULL REFERENCES LoyaltyAccount(LoyaltyID),
    Miles         INT NOT NULL,
    Reason        NVARCHAR(100) NOT NULL,
    CreatedAt     DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO
CREATE UNIQUE INDEX UX_Ticket_Seat ON Ticket(FlightID, SeatNumber) WHERE SeatNumber IS NOT NULL;
GO

-- Role rules: an employee (staff or admin) may also be a passenger on the same account,
-- but a passenger account can never become an employee.
CREATE TRIGGER TR_Employee_Role ON Employee AFTER INSERT, UPDATE AS
BEGIN
    IF EXISTS (SELECT 1 FROM inserted i JOIN UserAccount u ON u.UserID = i.UserID WHERE u.Role = 'passenger')
        THROW 50001, 'A passenger account cannot be an employee.', 1;
END;
GO
CREATE TRIGGER TR_UserAccount_PassengerRole ON UserAccount AFTER UPDATE AS
BEGIN
    IF UPDATE(Role) AND EXISTS (SELECT 1 FROM inserted i JOIN Employee e ON e.UserID = i.UserID WHERE i.Role = 'passenger')
        THROW 50002, 'An employee account cannot be changed to a passenger account.', 1;
END;
GO

-- Tables that exist in the Python version and were missing here
CREATE TABLE EmployeeQualification (
    QualificationID        INT IDENTITY PRIMARY KEY,
    EmployeeID             INT NOT NULL REFERENCES Employee(EmployeeID),
    QualificationName      NVARCHAR(50) NOT NULL,
    AuthorizedAircraftType NVARCHAR(50) NULL,
    IssuedDate             DATETIME2 NULL,
    ExpiryDate             DATETIME2 NULL
);

CREATE TABLE EmployeeShift (
    ShiftID      INT IDENTITY PRIMARY KEY,
    EmployeeID   INT NOT NULL REFERENCES Employee(EmployeeID),
    ShiftDate    DATE NOT NULL,
    ShiftType    NVARCHAR(20) NOT NULL,
    Status       NVARCHAR(20) NOT NULL DEFAULT 'assigned',
    AssignedTask NVARCHAR(100) NULL
);

CREATE TABLE MaintenanceWorkOrder (
    WorkOrderID          INT IDENTITY PRIMARY KEY,
    AircraftID           INT NOT NULL REFERENCES Aircraft(AircraftID),
    Description          NVARCHAR(200) NOT NULL,
    Severity             NVARCHAR(20) NOT NULL,
    Status               NVARCHAR(20) NOT NULL DEFAULT 'pending',
    ReportedDate         DATETIME2 NOT NULL,
    ResolvedDate         DATETIME2 NULL,
    AssignedTechnicianID INT NULL REFERENCES Employee(EmployeeID),
    ApprovedByID         INT NULL REFERENCES Employee(EmployeeID),
    ApprovalDate         DATETIME2 NULL
);

CREATE TABLE AircraftDefect (
    DefectID           INT IDENTITY PRIMARY KEY,
    AircraftID         INT NOT NULL REFERENCES Aircraft(AircraftID),
    Description        NVARCHAR(200) NOT NULL,
    Severity           NVARCHAR(20) NOT NULL,
    Status             NVARCHAR(20) NOT NULL DEFAULT 'reported',
    ReportedDate       DATETIME2 NOT NULL,
    ResolvedDate       DATETIME2 NULL,
    RelatedWorkOrderID INT NULL REFERENCES MaintenanceWorkOrder(WorkOrderID)
);

-- Simulated refunds, no payment gateway is connected
CREATE TABLE Refund (
    RefundID      INT IDENTITY PRIMARY KEY,
    BookingID     INT NOT NULL REFERENCES Booking(BookingID),
    PaymentID     INT NOT NULL UNIQUE REFERENCES Payment(PaymentID),
    Amount        DECIMAL(10,2) NOT NULL,
    RefundDate    DATETIME2 NOT NULL,
    Reason        NVARCHAR(200) NOT NULL,
    TransactionID NVARCHAR(60) NOT NULL UNIQUE,
    Status        NVARCHAR(20) NOT NULL DEFAULT 'simulated'
);

CREATE TABLE AuditLog (
    AuditID       INT IDENTITY PRIMARY KEY,
    ActorUserID   INT NULL REFERENCES UserAccount(UserID),
    ActorUsername NVARCHAR(50) NOT NULL DEFAULT 'system',
    Action        NVARCHAR(100) NOT NULL,
    EntityType    NVARCHAR(80) NOT NULL,
    EntityID      NVARCHAR(80) NULL,
    Details       NVARCHAR(MAX) NULL,
    CreatedAt     DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
CREATE INDEX IX_AuditLog_CreatedAt ON AuditLog(CreatedAt);

CREATE TABLE SavedFilter (
    FilterID    INT IDENTITY PRIMARY KEY,
    UserID      INT NOT NULL REFERENCES UserAccount(UserID),
    Name        NVARCHAR(80) NOT NULL,
    QueryString NVARCHAR(1000) NOT NULL DEFAULT '',
    CreatedAt   DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_SavedFilter UNIQUE (UserID, Name)
);

CREATE TABLE RouteWaypoint (
    WaypointID        INT IDENTITY PRIMARY KEY,
    RouteID           INT NOT NULL REFERENCES Route(RouteID),
    Sequence          INT NOT NULL,
    Label             NVARCHAR(100) NOT NULL,
    Latitude          FLOAT NOT NULL,
    Longitude         FLOAT NOT NULL,
    PlannedAltitudeFt INT NOT NULL DEFAULT 30000,
    PlannedSpeedKts   INT NOT NULL DEFAULT 450,
    StopAirportID     INT NULL REFERENCES Airport(AirportID),
    CONSTRAINT UQ_RouteWaypoint UNIQUE (RouteID, Sequence)
);

CREATE TABLE ImportBatch (
    BatchID          INT IDENTITY PRIMARY KEY,
    UploadedByUserID INT NULL REFERENCES UserAccount(UserID),
    FileName         NVARCHAR(255) NOT NULL,
    TotalRows        INT NOT NULL DEFAULT 0,
    ImportedRows     INT NOT NULL DEFAULT 0,
    RejectedRows     INT NOT NULL DEFAULT 0,
    Status           NVARCHAR(20) NOT NULL DEFAULT 'validated',
    CreatedAt        DATETIME2 NOT NULL DEFAULT SYSDATETIME()
);
GO
