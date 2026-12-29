# E3 — Non-sargable date filtering

1. Apply `010_create_supporting_index.sql`.
2. Compare the same year and row limit:
   - `/api/v1/activity/by-year/2026?mode=nonsargable&limit=200`
   - `/api/v1/activity/by-year/2026?mode=sargable&limit=200`
3. Capture actual execution plans and `STATISTICS IO/TIME` for both forms.
4. Roll back with `020_drop_supporting_index.sql` before unrelated experiments if needed.

The index is deliberately constant across both variants. The only intended treatment is predicate form.
