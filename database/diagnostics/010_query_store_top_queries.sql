USE PerformResearch;
GO

SELECT TOP (25)
    q.query_id,
    p.plan_id,
    SUM(rs.count_executions) AS execution_count,
    CAST(SUM(rs.avg_cpu_time * rs.count_executions) / 1000.0 AS DECIMAL(18,2)) AS total_cpu_ms,
    CAST(SUM(rs.avg_duration * rs.count_executions) / 1000.0 AS DECIMAL(18,2)) AS total_duration_ms,
    CAST(SUM(rs.avg_logical_io_reads * rs.count_executions) AS BIGINT) AS total_logical_reads,
    qt.query_sql_text
FROM sys.query_store_query_text qt
JOIN sys.query_store_query q ON q.query_text_id = qt.query_text_id
JOIN sys.query_store_plan p ON p.query_id = q.query_id
JOIN sys.query_store_runtime_stats rs ON rs.plan_id = p.plan_id
GROUP BY q.query_id, p.plan_id, qt.query_sql_text
HAVING SUM(rs.count_executions) > 0
ORDER BY total_cpu_ms DESC;
