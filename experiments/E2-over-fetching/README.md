# E2 — Over-fetching / projection

Compare:

- `mode=consolidated` — set-based but intentionally wide retrieval
- `mode=projected` — set-based with narrow projections

Keep the database/index state identical between both runs.

Primary metrics:

- response bytes
- p90 / p95 latency
- application CPU/memory if available
- database CPU / duration
- logical reads

## Isolation note

Apply `010_create_supporting_index.sql` before both variants so the ActivityEvents lookup does not dominate this experiment. Keep the index unchanged across the comparison, then remove it with `020_drop_supporting_index.sql` before E4.
