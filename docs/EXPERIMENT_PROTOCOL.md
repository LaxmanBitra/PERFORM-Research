# Benchmark protocol

Use the [run log](RUN_LOG_TEMPLATE.md) to record host specifications, software versions, seed, index state, timing, anomalies and cache policy. Hold the host, API, request distribution and data constant within comparisons. The supplied generator defaults to seed 42, 20,000 accounts and 100,000 transactions with five resources and ten activity events per transaction.

## Conditions

Use transaction-summary.js for E1, E2 and E4. Set MODE as indicated below and keep the transaction range from 1 to 100000. E3 uses activity-year.js with YEAR=2026 and LIMIT=200.

- E1 compares baseline with consolidated. Apply the E1 supporting index to both.
- E2 compares consolidated with projected. Keep the E2 supporting index in both conditions. E1 and E2 share the same supporting index definition.
- E3 compares nonsargable with sargable. Apply the E3 date index to both.
- E4 uses projected throughout. Remove earlier experiment indexes with the matching 020 scripts. Start each load level without the E4 index. Measure the baseline block, apply the E4 010 script, then measure the indexed block. Restore the baseline before testing another load level. The fixed order may introduce order effects.

## Measurements

Use 10, 25, 50 and 100 virtual users. Warm up for 60 seconds per condition and load. Exclude warm-ups from the analysis. Measure five 300-second runs per condition and load with 60 seconds between measured runs. Alternate condition order for E1–E3. Record failed requests in otherwise valid runs. Document any infrastructure stall and preserve invalidated attempts separately. The archived README describes replacement pairs.

## Interpretation

For each set of five summaries compute the arithmetic mean and sample standard deviation of run-level average latency and throughput. Give every run equal weight. The verification script recomputes these quantities and the relative effects. Compare the median, p90, p95 and failure rates separately when examining individual summaries. The transaction script checks status and the presence of a field. The date script checks status only. Assess full response equivalence separately.

For E4, compare the two sample responses and headers in the evidence folder. The SQL statistics are a separate single-query diagnostic for transaction 50000. They cannot measure the logical reads for every request in the load test.
