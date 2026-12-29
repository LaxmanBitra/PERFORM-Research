USE PerformResearch;
GO
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ActivityEvents')
      AND name = N'IX_ActivityEvents_CreatedDate'
)
BEGIN
    CREATE INDEX IX_ActivityEvents_CreatedDate
    ON dbo.ActivityEvents(CreatedDate DESC)
    INCLUDE(TransactionId, EventType, EventStatus);
END;
GO
