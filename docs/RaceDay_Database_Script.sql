/*
   RaceDay System — Database Creation Script
   Module:  PROG6212 (Programming 2B) — Part 1: System Planning
   Author:  Jensen Rajah (ST10442661)

   Run this script in SQL Server Management Studio (SSMS) against
   a clean SQL Server instance. It creates the RaceDayDB database,
   the full schema described in the accompanying ERD (docs/RaceDay_ERD.png),
   and seeds it with sample data based on real Durban-area events
   (Westville Eco Trail, Durban Beachfront Run, Comrades Marathon),
   spanning small, medium, and large event scale.

   This script matches the ERD exactly: 8 entities, same attribute
   names, same relationships. One naming note for the video: the ERD
   box is labelled "Event Sponsors" for readability, but SQL Server
   identifiers cannot contain spaces, so the table is created here as
   EventSponsors — same entity, no structural difference.
*/

-- 1. Create and select the database
IF DB_ID('RaceDayDB') IS NULL
BEGIN
    CREATE DATABASE RaceDayDB;
END
GO

USE RaceDayDB;
GO

-- 2. Drop existing tables (children before parents) so this script
--    can be re-run safely during development 
IF OBJECT_ID('dbo.EventSponsors', 'U') IS NOT NULL DROP TABLE dbo.EventSponsors;
IF OBJECT_ID('dbo.Sponsors', 'U')      IS NOT NULL DROP TABLE dbo.Sponsors;
IF OBJECT_ID('dbo.Results', 'U')       IS NOT NULL DROP TABLE dbo.Results;
IF OBJECT_ID('dbo.Enrolments', 'U')    IS NOT NULL DROP TABLE dbo.Enrolments;
IF OBJECT_ID('dbo.Categories', 'U')    IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID('dbo.Events', 'U')        IS NOT NULL DROP TABLE dbo.Events;
IF OBJECT_ID('dbo.EventTypes', 'U')    IS NOT NULL DROP TABLE dbo.EventTypes;
IF OBJECT_ID('dbo.Users', 'U')         IS NOT NULL DROP TABLE dbo.Users;
GO

-- 3. Create tables 

CREATE TABLE dbo.Users (
    UserId            INT IDENTITY(1,1) PRIMARY KEY,
    FullName          NVARCHAR(150)   NOT NULL,
    DateOfBirth       DATE            NULL,
    Email             NVARCHAR(200)   NOT NULL,
    PasswordHash      NVARCHAR(500)   NOT NULL,
    Role              NVARCHAR(20)    NOT NULL,
    PhoneNumber       NVARCHAR(20)    NULL,
    ProfilePictureUrl NVARCHAR(500)   NULL,
    CreatedAt         DATETIME2       NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Role  CHECK (Role IN ('Organiser', 'Participant'))
);
GO

CREATE TABLE dbo.EventTypes (
    EventTypeId INT IDENTITY(1,1) PRIMARY KEY,
    TypeName    NVARCHAR(20) NOT NULL,
    CONSTRAINT UQ_EventTypes_TypeName UNIQUE (TypeName),
    CONSTRAINT CK_EventTypes_TypeName CHECK (TypeName IN ('Run', 'Walk', 'Cycle'))
);
GO

CREATE TABLE dbo.Events (
    EventID        INT IDENTITY(1,1) PRIMARY KEY,
    OrganiserId    INT             NOT NULL,
    EventTypeId    INT             NOT NULL,
    Name           NVARCHAR(150)   NOT NULL,
    Description    NVARCHAR(MAX)   NULL,
    EventDate      DATETIME2       NOT NULL,
    Location       NVARCHAR(200)   NOT NULL,
    DistanceKm     DECIMAL(6,2)    NOT NULL,
    BannerImageUrl NVARCHAR(500)   NULL,
    CONSTRAINT FK_Events_Organiser FOREIGN KEY (OrganiserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Events_EventType FOREIGN KEY (EventTypeId) REFERENCES dbo.EventTypes(EventTypeId),
    CONSTRAINT CK_Events_DistanceKm CHECK (DistanceKm > 0)
);
GO

CREATE TABLE dbo.Categories (
    CategoryId INT IDENTITY(1,1) PRIMARY KEY,
    EventId    INT           NOT NULL,
    Name       NVARCHAR(100) NOT NULL,
    MinAge     INT           NULL,
    MaxAge     INT           NULL,
    DistanceKm DECIMAL(6,2)  NULL,
    CONSTRAINT FK_Categories_Event FOREIGN KEY (EventId) REFERENCES dbo.Events(EventID),
    CONSTRAINT UQ_Categories_EventName UNIQUE (EventId, Name),
    CONSTRAINT CK_Categories_AgeRange CHECK (MinAge IS NULL OR MaxAge IS NULL OR MinAge <= MaxAge)
);
GO

CREATE TABLE dbo.Enrolments (
    EnrolmentId   INT IDENTITY(1,1) PRIMARY KEY,
    ParticipantId INT           NOT NULL,
    EventId       INT           NOT NULL,
    CategoryId    INT           NOT NULL,
    EnrolmentDate DATETIME2     NOT NULL DEFAULT SYSDATETIME(),
    Status        NVARCHAR(20)  NOT NULL DEFAULT 'Pending',
    CONSTRAINT FK_Enrolments_Participant FOREIGN KEY (ParticipantId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Enrolments_Event       FOREIGN KEY (EventId) REFERENCES dbo.Events(EventID),
    CONSTRAINT FK_Enrolments_Category    FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(CategoryId),
    CONSTRAINT UQ_Enrolments_ParticipantEvent UNIQUE (ParticipantId, EventId),
    CONSTRAINT CK_Enrolments_Status CHECK (Status IN ('Pending', 'Confirmed', 'Cancelled'))
);
GO

CREATE TABLE dbo.Results (
    ResultId          INT IDENTITY(1,1) PRIMARY KEY,
    EnrolmentId       INT       NOT NULL,
    FinishTimeSeconds INT       NULL,
    FinishPosition    INT       NULL,
    TotalFinishers    INT       NULL,
    CapturedByUserId  INT       NULL,
    CapturedAt        DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    CONSTRAINT FK_Results_Enrolment  FOREIGN KEY (EnrolmentId) REFERENCES dbo.Enrolments(EnrolmentId) ON DELETE CASCADE,
    CONSTRAINT FK_Results_CapturedBy FOREIGN KEY (CapturedByUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_Results_Enrolment UNIQUE (EnrolmentId),
    CONSTRAINT CK_Results_FinishTime     CHECK (FinishTimeSeconds IS NULL OR FinishTimeSeconds >= 0),
    CONSTRAINT CK_Results_FinishPosition CHECK (FinishPosition IS NULL OR FinishPosition > 0)
);
GO

CREATE TABLE dbo.Sponsors (
    SponsorId  INT IDENTITY(1,1) PRIMARY KEY,
    Name       NVARCHAR(150) NOT NULL,
    Email      NVARCHAR(200) NULL,
    PhoneNumber NVARCHAR(20) NULL,
    LogoUrl    NVARCHAR(500) NULL,
    TaxNumber  NVARCHAR(50)  NULL,
    CONSTRAINT UQ_Sponsors_Name UNIQUE (Name)
);
GO

CREATE TABLE dbo.EventSponsors (
    EventSponsorshipId INT IDENTITY(1,1) PRIMARY KEY,
    EventId       INT           NOT NULL,
    SponsorId     INT           NOT NULL,
    Amount        DECIMAL(12,2) NULL,
    GearProvided  NVARCHAR(300) NULL,
    CONSTRAINT FK_EventSponsors_Event   FOREIGN KEY (EventId) REFERENCES dbo.Events(EventID),
    CONSTRAINT FK_EventSponsors_Sponsor FOREIGN KEY (SponsorId) REFERENCES dbo.Sponsors(SponsorId),
    CONSTRAINT UQ_EventSponsors_EventSponsor UNIQUE (EventId, SponsorId),
    CONSTRAINT CK_EventSponsors_Amount CHECK (Amount IS NULL OR Amount >= 0)
);
GO

-- 4. Seed data 

-- Users: 2 Organisers, 2 Participants
-- NOTE: PasswordHash values are placeholders only. A real registration
-- endpoint (Part 2) will generate genuine hashes - plain-text passwords
-- are never stored.
INSERT INTO dbo.Users (FullName, DateOfBirth, Email, PasswordHash, Role, PhoneNumber)
VALUES
('Sarah Naidoo',  NULL,         'sarah.naidoo@raceday.co.za',  'AQAAAAIAAYagAAAAEPlaceholderHash001==', 'Organiser',   '0831234567'),
('Thabo Mokoena', NULL,         'thabo.mokoena@raceday.co.za', 'AQAAAAIAAYagAAAAEPlaceholderHash002==', 'Organiser',   '0827654321'),
('Lindiwe Zulu',  '1995-03-14', 'lindiwe.zulu@example.com',    'AQAAAAIAAYagAAAAEPlaceholderHash003==', 'Participant', '0731239876'),
('Kevin Pillay',  '1988-07-22', 'kevin.pillay@example.com',    'AQAAAAIAAYagAAAAEPlaceholderHash004==', 'Participant', '0791237654');
GO

-- Event Types
INSERT INTO dbo.EventTypes (TypeName) VALUES ('Run'), ('Walk'), ('Cycle');
GO

-- Events: 3 events, deliberately spanning small / medium / large scale,
-- across the two Organisers. Real Durban-area events, chosen to show a
-- genuine range rather than generic placeholder data.
INSERT INTO dbo.Events (OrganiserId, EventTypeId, Name, Description, EventDate, Location, DistanceKm)
VALUES
(1, (SELECT EventTypeId FROM dbo.EventTypes WHERE TypeName = 'Walk'),
 'Westville Eco Trail', 'A small-scale community trail hosted at Westville Country Club, popular with IIE Varsity College/Emeris students and local schools getting their weekly run/walk in.', '2026-10-10 06:30:00', 'Westville Country Club, Westville, Durban', 5.00),
(1, (SELECT EventTypeId FROM dbo.EventTypes WHERE TypeName = 'Run'),
 'Durban Beachfront 10km Run', 'A medium-scale scenic seafront road race along Durban''s Golden Mile.', '2026-11-08 06:00:00', 'Durban Beachfront, KwaZulu-Natal', 10.00),
(2, (SELECT EventTypeId FROM dbo.EventTypes WHERE TypeName = 'Run'),
 'Comrades Marathon', 'South Africa''s iconic large-scale ultra-marathon between Pietermaritzburg and Durban.', '2027-06-13 05:30:00', 'Pietermaritzburg to Durban, KwaZulu-Natal', 87.00);
GO

-- Categories per event
INSERT INTO dbo.Categories (EventId, Name, MinAge, MaxAge, DistanceKm)
VALUES
(1, '5km Open',              NULL, NULL, 5.00),
(1, '5km Student',           NULL, NULL, 5.00),
(2, '10km Open',             20,   NULL, 10.00),
(2, '10km Under 20',         NULL, 19,   10.00),
(3, 'Comrades Open',         20,   NULL, 87.00),
(3, 'Comrades Masters 40+',  40,   NULL, 87.00);
GO

-- Sample enrolments
INSERT INTO dbo.Enrolments (ParticipantId, EventId, CategoryId, Status)
VALUES
(3, 2, 3, 'Confirmed'),  -- Lindiwe enrols in the Beachfront 10km Open category
(4, 2, 3, 'Pending'),    -- Kevin enrols in the Beachfront 10km Open category
(3, 3, 5, 'Confirmed');  -- Lindiwe also enrols in Comrades Open
GO

-- Sample result for a completed enrolment
INSERT INTO dbo.Results (EnrolmentId, FinishTimeSeconds, FinishPosition, TotalFinishers, CapturedByUserId)
VALUES
(1, 2718, 47, 312, 1); -- Lindiwe's Beachfront 10km result: 45:18, 47th of 312, captured by Sarah
GO

-- Sample sponsors and event sponsorships.
-- Note: the Westville Eco Trail deliberately has NO sponsor row - this
-- demonstrates that the Events-EventSponsors relationship is genuinely
-- optional (0..*), not every event needs a sponsor.
INSERT INTO dbo.Sponsors (Name, Email, PhoneNumber, LogoUrl, TaxNumber)
VALUES
('ABSA', 'sponsorships@absa.africa',       '0860111111', NULL, '9000000001'),
('Bluff Meat Supply', 'info@bluffmeat.co.za', '0313451234', NULL, '9000000002');
GO

INSERT INTO dbo.EventSponsors (EventId, SponsorId, Amount, GearProvided)
VALUES
(3, 1, 2000000.00, 'Start/finish banners, MC stage branding, branded finisher medals'),
(2, 2, 15000.00,   'Post-race refreshments branding at the Beachfront finish line');
GO

