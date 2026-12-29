# E1 — Excessive database round trips

## Baseline

`GET /api/v1/transactions/{id}/summary?mode=baseline`

The baseline intentionally performs fragmented retrieval and per-row fetches. Record `X-Db-Calls` together with latency and throughput.

## Intervention

`GET /api/v1/transactions/{id}/summary?mode=consolidated`

The intervention uses set-based collection retrieval while leaving wide `SELECT *` retrieval in place so E2 remains independently measurable.

## Primary metrics

- database calls/request
- average, p90, p95 latency
- throughput
- total database CPU
- logical reads
- error rate

## Isolation note

Apply `010_create_supporting_index.sql` before both variants so the ActivityEvents lookup does not dominate this experiment. Keep the index unchanged across the comparison, then remove it with `020_drop_supporting_index.sql` before E4.
