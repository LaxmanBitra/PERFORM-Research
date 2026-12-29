USE PerformResearch;
GO
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ActivityEvents')
      AND name = N'IX_ActivityEvents_TransactionId_Support'
)
BEGIN
    CREATE INDEX IX_ActivityEvents_TransactionId_Support
    ON dbo.ActivityEvents(TransactionId, CreatedDate DESC);
END;
GO
