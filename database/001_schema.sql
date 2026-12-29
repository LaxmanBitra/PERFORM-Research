USE PerformResearch;
GO

DROP TABLE IF EXISTS dbo.ActivityEvents;
DROP TABLE IF EXISTS dbo.Resources;
DROP TABLE IF EXISTS dbo.TransactionAccount;
DROP TABLE IF EXISTS dbo.Transactions;
DROP TABLE IF EXISTS dbo.Accounts;
GO

CREATE TABLE dbo.Accounts
(
    AccountId      BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Accounts PRIMARY KEY,
    AccountCode    VARCHAR(50) NOT NULL,
    Category       VARCHAR(50) NOT NULL,
    Region         VARCHAR(50) NOT NULL,
    CreatedDate    DATETIME2(3) NOT NULL,
    CONSTRAINT UQ_Accounts_AccountCode UNIQUE (AccountCode)
);

CREATE TABLE dbo.Transactions
(
    TransactionId   BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Transactions PRIMARY KEY,
    TransactionType VARCHAR(50) NOT NULL,
    Status          VARCHAR(30) NOT NULL,
    Amount          DECIMAL(18,2) NOT NULL,
    CreatedDate     DATETIME2(3) NOT NULL,
    ModifiedDate    DATETIME2(3) NOT NULL,
    AuxiliaryPayload VARCHAR(500) NULL
);

CREATE TABLE dbo.TransactionAccount
(
    TransactionAccountId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TransactionAccount PRIMARY KEY,
    TransactionId        BIGINT NOT NULL,
    AccountId            BIGINT NOT NULL,
    RelationshipType     VARCHAR(30) NOT NULL,
    CreatedDate          DATETIME2(3) NOT NULL,
    CONSTRAINT FK_TransactionAccount_Transactions FOREIGN KEY (TransactionId) REFERENCES dbo.Transactions(TransactionId),
    CONSTRAINT FK_TransactionAccount_Accounts FOREIGN KEY (AccountId) REFERENCES dbo.Accounts(AccountId)
);

CREATE TABLE dbo.Resources
(
    ResourceId      BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Resources PRIMARY KEY,
    TransactionId   BIGINT NOT NULL,
    ResourceType    VARCHAR(50) NOT NULL,
    ResourceName    VARCHAR(200) NOT NULL,
    ResourceValue   VARCHAR(500) NOT NULL,
    CreatedDate     DATETIME2(3) NOT NULL,
    AuxiliaryPayload VARCHAR(500) NULL,
    CONSTRAINT FK_Resources_Transactions FOREIGN KEY (TransactionId) REFERENCES dbo.Transactions(TransactionId)
);

CREATE TABLE dbo.ActivityEvents
(
    ActivityEventId  BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ActivityEvents PRIMARY KEY,
    TransactionId    BIGINT NOT NULL,
    EventType        VARCHAR(50) NOT NULL,
    EventStatus      VARCHAR(30) NOT NULL,
    EventDescription VARCHAR(1000) NOT NULL,
    CreatedDate      DATETIME2(3) NOT NULL,
    ProcessedDate    DATETIME2(3) NULL,
    AuxiliaryPayload VARCHAR(500) NULL,
    CONSTRAINT FK_ActivityEvents_Transactions FOREIGN KEY (TransactionId) REFERENCES dbo.Transactions(TransactionId)
);
GO

-- Keep only relationship-supporting indexes in the initial schema.
-- ActivityEvents intentionally has no TransactionId/CreatedDate performance index;
-- E4 introduces that bounded intervention later.
CREATE INDEX IX_TransactionAccount_TransactionId
ON dbo.TransactionAccount(TransactionId)
INCLUDE(AccountId, RelationshipType);

CREATE INDEX IX_Resources_TransactionId
ON dbo.Resources(TransactionId);
GO
