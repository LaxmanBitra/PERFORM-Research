# E4 — Workload-aligned index

Use the `projected` transaction summary mode before and after applying the composite index.

## Baseline

Ensure `IX_ActivityEvents_TransactionId_CreatedDate` does not exist.

## Intervention

Apply `010_create_workload_index.sql`.

## Keep constant

- API mode (`projected`)
- transaction-id distribution
- dataset and seed
- load profile
- host configuration

## Primary evidence

- actual execution plan
- logical reads
- CPU time
- elapsed time
- p90 / p95 endpoint latency
- throughput
- write overhead discussion
