USE PerformResearch;
GO
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ActivityEvents')
      AND name = N'IX_ActivityEvents_TransactionId_CreatedDate'
)
BEGIN
    CREATE INDEX IX_ActivityEvents_TransactionId_CreatedDate
    ON dbo.ActivityEvents(TransactionId, CreatedDate DESC)
    INCLUDE(EventType, EventStatus, EventDescription, ProcessedDate);
END;
GO
