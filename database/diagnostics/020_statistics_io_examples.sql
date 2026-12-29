USE PerformResearch;
GO
SET STATISTICS IO ON;
SET STATISTICS TIME ON;
GO

DECLARE @TransactionId BIGINT = 50000;

SELECT TOP (20)
    ActivityEventId,
    EventType,
    EventStatus,
    EventDescription,
    CreatedDate,
    ProcessedDate
FROM dbo.ActivityEvents
WHERE TransactionId = @TransactionId
ORDER BY CreatedDate DESC;
GO

SET STATISTICS IO OFF;
SET STATISTICS TIME OFF;
GO
