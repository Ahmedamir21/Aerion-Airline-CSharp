CREATE TABLE UserAccount (
    UserID INT PRIMARY KEY IDENTITY(1,1),
    Username VARCHAR(50) UNIQUE NOT NULL,
    PasswordHash VARCHAR(255) NOT NULL,
    Role VARCHAR(20) NOT NULL
);

CREATE TABLE Person (
    PersonID INT PRIMARY KEY IDENTITY(1,1),
    Name VARCHAR(100) NOT NULL,
    Passport VARCHAR(20),
    Contact VARCHAR(200),
    UserID INT UNIQUE NOT NULL,
    FOREIGN KEY (UserID) REFERENCES UserAccount(UserID)
);

CREATE TABLE Employee (
    PersonID INT PRIMARY KEY,
    Position VARCHAR(50) NOT NULL,
    FOREIGN KEY (PersonID) REFERENCES Person(PersonID)
);

CREATE TABLE Passenger (
    PersonID INT PRIMARY KEY,
    FOREIGN KEY (PersonID) REFERENCES Person(PersonID)
);

CREATE TABLE LoyaltyAccount (
    LoyaltyID INT PRIMARY KEY IDENTITY(1,1),
    PassengerID INT UNIQUE NOT NULL,
    MilesBalance INT NOT NULL,
    FOREIGN KEY (PassengerID) REFERENCES Passenger(PersonID)
);

CREATE TABLE LoyaltyMiles (
    LoyaltyID INT,
    EntryNo INT,
    EntryDate DATE NOT NULL,
    Miles INT NOT NULL,
    Note VARCHAR(200),
    PRIMARY KEY (LoyaltyID, EntryNo),
    FOREIGN KEY (LoyaltyID) REFERENCES LoyaltyAccount(LoyaltyID)
);

CREATE TABLE Airport (
    AirportID INT PRIMARY KEY IDENTITY(1,1),
    Code VARCHAR(10) UNIQUE NOT NULL,
    Name VARCHAR(100) NOT NULL,
    City VARCHAR(50) NOT NULL
);

CREATE TABLE Route (
    RouteID INT PRIMARY KEY IDENTITY(1,1),
    DepAirportID INT NOT NULL,
    ArrAirportID INT NOT NULL,
    Distance INT NOT NULL,
    BaseFare DECIMAL(10,2) NOT NULL,
    FOREIGN KEY (DepAirportID) REFERENCES Airport(AirportID),
    FOREIGN KEY (ArrAirportID) REFERENCES Airport(AirportID)
);

CREATE TABLE Aircraft (
    AircraftID INT PRIMARY KEY IDENTITY(1,1),
    Model VARCHAR(50) NOT NULL,
    SeatCount INT NOT NULL
);

CREATE TABLE Flight (
    FlightID INT PRIMARY KEY IDENTITY(1,1),
    FlightNumber VARCHAR(10) UNIQUE NOT NULL,
    DepartureDateTime DATETIME NOT NULL,
    ArrivalDateTime DATETIME NOT NULL,
    Status VARCHAR(20) NOT NULL,
    RouteID INT NOT NULL,
    AircraftID INT NOT NULL,
    FOREIGN KEY (RouteID) REFERENCES Route(RouteID),
    FOREIGN KEY (AircraftID) REFERENCES Aircraft(AircraftID)
);

CREATE TABLE FareClass (
    FareClassID INT PRIMARY KEY IDENTITY(1,1),
    ClassName VARCHAR(30) UNIQUE NOT NULL,
    MilesRate DECIMAL(5,2) NOT NULL
);

CREATE TABLE Seat (
    FlightID INT,
    SeatNumber VARCHAR(10),
    FareClassID INT NOT NULL,
    PRIMARY KEY (FlightID, SeatNumber),
    FOREIGN KEY (FlightID) REFERENCES Flight(FlightID),
    FOREIGN KEY (FareClassID) REFERENCES FareClass(FareClassID)
);

CREATE TABLE Booking (
    BookingID INT PRIMARY KEY IDENTITY(1,1),
    BookingDate DATETIME NOT NULL,
    Status VARCHAR(20) NOT NULL,
    PassengerID INT NOT NULL,
    FOREIGN KEY (PassengerID) REFERENCES Passenger(PersonID)
);

CREATE TABLE Ticket (
    TicketID INT PRIMARY KEY IDENTITY(1,1),
    Status VARCHAR(20) NOT NULL,
    FarePaid DECIMAL(10,2) NOT NULL,
    BookingID INT NOT NULL,
    FlightID INT NOT NULL,
    SeatNumber VARCHAR(10) NOT NULL,
    FOREIGN KEY (BookingID) REFERENCES Booking(BookingID),
    FOREIGN KEY (FlightID, SeatNumber) REFERENCES Seat(FlightID, SeatNumber)
);

CREATE TABLE Payment (
    PaymentID INT PRIMARY KEY IDENTITY(1,1),
    Amount DECIMAL(10,2) NOT NULL,
    Method VARCHAR(20) NOT NULL,
    PaymentDate DATETIME NOT NULL,
    BookingID INT NOT NULL,
    FOREIGN KEY (BookingID) REFERENCES Booking(BookingID)
);

CREATE TABLE Baggage (
    BagID INT PRIMARY KEY IDENTITY(1,1),
    TagNumber VARCHAR(20) UNIQUE NOT NULL,
    Status VARCHAR(20) NOT NULL,
    Weight DECIMAL(5,2),
    CurrentLocation VARCHAR(100),
    TicketID INT NOT NULL,
    FOREIGN KEY (TicketID) REFERENCES Ticket(TicketID)
);

CREATE TABLE CrewMember (
    CrewID INT PRIMARY KEY IDENTITY(1,1),
    Name VARCHAR(100) NOT NULL,
    Role VARCHAR(50) NOT NULL
);

CREATE TABLE CrewAssignment (
    CrewID INT,
    FlightID INT,
    PRIMARY KEY (CrewID, FlightID),
    FOREIGN KEY (CrewID) REFERENCES CrewMember(CrewID),
    FOREIGN KEY (FlightID) REFERENCES Flight(FlightID)
);