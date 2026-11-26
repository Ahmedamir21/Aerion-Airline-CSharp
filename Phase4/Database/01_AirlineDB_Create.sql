-- CSAI 202 | Team 112 | Airline Management System
-- Phase 4 (Project Phase 1) - AirlineDB create script, Microsoft SQL Server
-- 18 tables, same names and columns as the Database Schema Report (Phase 3).
-- Run order: 01_AirlineDB_Create.sql, 02_AirlineDB_Data.sql, 03_AirlineDB_Queries.sql (reference only).

IF DB_ID('AirlineDB') IS NULL CREATE DATABASE AirlineDB;
GO
USE AirlineDB;
GO

-- 1
CREATE TABLE UserAccount (
    UserID       INT IDENTITY(1,1) PRIMARY KEY,
    Username     NVARCHAR(50)  NOT NULL UNIQUE,
    PasswordHash NVARCHAR(200) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CHECK (Role IN ('passenger','staff','admin'))
);

-- 2  Super-entity: every person has exactly one user account
CREATE TABLE Person (
    PersonID INT IDENTITY(1,1) PRIMARY KEY,
    Name     NVARCHAR(100) NOT NULL,
    Passport NVARCHAR(20)  NULL,
    Contact  NVARCHAR(200) NULL,
    UserID   INT NOT NULL UNIQUE REFERENCES UserAccount(UserID)
);
CREATE UNIQUE INDEX UX_Person_Passport ON Person(Passport) WHERE Passport IS NOT NULL;

-- 3  Sub-entity (staff or admin)
CREATE TABLE Employee (
    PersonID INT NOT NULL PRIMARY KEY REFERENCES Person(PersonID),
    Position NVARCHAR(50) NOT NULL
);

-- 4  Sub-entity (a person can be in both Employee and Passenger)
CREATE TABLE Passenger (
    PersonID INT NOT NULL PRIMARY KEY REFERENCES Person(PersonID)
);

-- 5
CREATE TABLE LoyaltyAccount (
    LoyaltyID    INT IDENTITY(1,1) PRIMARY KEY,
    PassengerID  INT NOT NULL UNIQUE REFERENCES Passenger(PersonID),
    MilesBalance INT NOT NULL DEFAULT 0 CHECK (MilesBalance >= 0)
);

-- 6  Multivalued attribute MilesHistory
CREATE TABLE LoyaltyMiles (
    LoyaltyID INT NOT NULL REFERENCES LoyaltyAccount(LoyaltyID),
    EntryNo   INT NOT NULL,
    EntryDate DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Miles     INT NOT NULL,
    Note      NVARCHAR(100) NULL,
    PRIMARY KEY (LoyaltyID, EntryNo)
);

-- 7
CREATE TABLE Airport (
    AirportID INT IDENTITY(1,1) PRIMARY KEY,
    Code      NVARCHAR(5)   NOT NULL UNIQUE,
    Name      NVARCHAR(100) NOT NULL,
    City      NVARCHAR(60)  NOT NULL
);

-- 8
CREATE TABLE Route (
    RouteID      INT IDENTITY(1,1) PRIMARY KEY,
    DepAirportID INT NOT NULL REFERENCES Airport(AirportID),
    ArrAirportID INT NOT NULL REFERENCES Airport(AirportID),
    Distance     INT NOT NULL CHECK (Distance > 0),
    BaseFare     DECIMAL(10,2) NOT NULL CHECK (BaseFare > 0),
    CONSTRAINT UQ_Route UNIQUE (DepAirportID, ArrAirportID),
    CONSTRAINT CK_Route_Diff CHECK (DepAirportID <> ArrAirportID)
);

-- 9
CREATE TABLE Aircraft (
    AircraftID INT IDENTITY(1,1) PRIMARY KEY,
    Model      NVARCHAR(50) NOT NULL,
    SeatCount  INT NOT NULL CHECK (SeatCount BETWEEN 20 AND 500)
);

-- 10
CREATE TABLE Flight (
    FlightID          INT IDENTITY(1,1) PRIMARY KEY,
    FlightNumber      NVARCHAR(10) NOT NULL,
    DepartureDateTime DATETIME2 NOT NULL,
    ArrivalDateTime   DATETIME2 NOT NULL,
    Status            NVARCHAR(20) NOT NULL DEFAULT 'on time' CHECK (Status IN ('on time','delayed','cancelled')),
    RouteID           INT NOT NULL REFERENCES Route(RouteID),
    AircraftID        INT NOT NULL REFERENCES Aircraft(AircraftID),
    CONSTRAINT CK_Flight_Times CHECK (ArrivalDateTime > DepartureDateTime)
);

-- 11
CREATE TABLE FareClass (
    FareClassID INT IDENTITY(1,1) PRIMARY KEY,
    ClassName   NVARCHAR(20) NOT NULL UNIQUE,
    MilesRate   DECIMAL(4,2) NOT NULL CHECK (MilesRate > 0)
);

-- 12  Weak entity: identified by the flight and the seat number
CREATE TABLE Seat (
    FlightID    INT NOT NULL REFERENCES Flight(FlightID),
    SeatNumber  NVARCHAR(5) NOT NULL,
    FareClassID INT NOT NULL REFERENCES FareClass(FareClassID),
    PRIMARY KEY (FlightID, SeatNumber)
);

-- 13
CREATE TABLE Booking (
    BookingID   INT IDENTITY(1,1) PRIMARY KEY,
    BookingDate DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    Status      NVARCHAR(20) NOT NULL DEFAULT 'confirmed' CHECK (Status IN ('confirmed','cancelled')),
    PassengerID INT NOT NULL REFERENCES Passenger(PersonID)
);

-- 14  The flight of a ticket comes from its seat (FlightID, SeatNumber)
CREATE TABLE Ticket (
    TicketID   INT IDENTITY(1,1) PRIMARY KEY,
    Status     NVARCHAR(20) NOT NULL DEFAULT 'issued' CHECK (Status IN ('issued','checked in','cancelled')),
    FarePaid   DECIMAL(10,2) NOT NULL CHECK (FarePaid >= 0),
    BookingID  INT NOT NULL REFERENCES Booking(BookingID),
    FlightID   INT NOT NULL,
    SeatNumber NVARCHAR(5) NOT NULL,
    FOREIGN KEY (FlightID, SeatNumber) REFERENCES Seat(FlightID, SeatNumber)
);
-- A seat is held by at most one active ticket (a cancelled ticket frees its seat)
CREATE UNIQUE INDEX UX_Ticket_ActiveSeat ON Ticket(FlightID, SeatNumber) WHERE Status <> 'cancelled';

-- 15  A refund is stored as a negative payment
CREATE TABLE Payment (
    PaymentID   INT IDENTITY(1,1) PRIMARY KEY,
    Amount      DECIMAL(10,2) NOT NULL,
    Method      NVARCHAR(20) NOT NULL CHECK (Method IN ('card','cash','bank transfer')),
    PaymentDate DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    BookingID   INT NOT NULL REFERENCES Booking(BookingID)
);

-- 16
CREATE TABLE Baggage (
    BagID           INT IDENTITY(1,1) PRIMARY KEY,
    TagNumber       NVARCHAR(20) NOT NULL UNIQUE,
    Status          NVARCHAR(20) NOT NULL DEFAULT 'not checked in'
                    CHECK (Status IN ('not checked in','checked in','loaded','delayed','lost','delivered')),
    Weight          DECIMAL(5,1) NOT NULL DEFAULT 0,
    CurrentLocation NVARCHAR(100) NULL,
    TicketID        INT NOT NULL REFERENCES Ticket(TicketID)
);

-- 17
CREATE TABLE CrewMember (
    CrewID INT IDENTITY(1,1) PRIMARY KEY,
    Name   NVARCHAR(100) NOT NULL,
    Role   NVARCHAR(30)  NOT NULL CHECK (Role IN ('pilot','co-pilot','cabin crew'))
);

-- 18  M:N Assigned to
CREATE TABLE CrewAssignment (
    CrewID   INT NOT NULL REFERENCES CrewMember(CrewID),
    FlightID INT NOT NULL REFERENCES Flight(FlightID),
    PRIMARY KEY (CrewID, FlightID)
);
GO
