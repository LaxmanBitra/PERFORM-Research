USE PerformResearch;
GO
IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.ActivityEvents')
      AND name = N'IX_ActivityEvents_TransactionId_Support'
)
    DROP INDEX IX_ActivityEvents_TransactionId_Support ON dbo.ActivityEvents;
GO
