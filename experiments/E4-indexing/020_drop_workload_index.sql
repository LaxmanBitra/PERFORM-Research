USE PerformResearch;
GO
IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ActivityEvents')
      AND name = N'IX_ActivityEvents_TransactionId_CreatedDate'
)
    DROP INDEX IX_ActivityEvents_TransactionId_CreatedDate ON dbo.ActivityEvents;
GO
