# PERFORM

Reference implementation and benchmark data for *PERFORM: A Practical Performance Engineering Framework for Mission-Critical Enterprise Applications*.

**Laxman Kumar Bitra** · Independent Researcher · [ORCID](https://orcid.org/0009-0007-3328-8353)

## Check the results

[Download the benchmark data](data/PERFORM_Benchmark_Data.zip) or run this command from the repository root with Python 3.10 or later. The script reads the ZIP directly using only the standard library.

```sh
python3 analysis/verify.py
```

The archive contains 160 measured k6 run summaries, 10 excluded attempts in a separate directory, 16 comparisons and a guide to the fields. Each comparison uses five measured runs per condition at a fixed load. The four load levels were 10, 25, 50 and 100 virtual users.

| Experiment | Intervention | Reduction in mean request latency |
|---|---|---:|
| E1 | Consolidate repeated database calls | 73.51–77.32% |
| E2 | Retrieve fewer columns | 0.65–1.97% |
| E3 | Replace a year function with a date range | 16.54–20.45% |
| E4 | Add a covering index for the workload | 97.73–98.70% |

These values describe one synthetic workload. Each range spans the four tested loads. Results depend on hardware, data distribution, query plans and concurrency. The analysis uses full-precision group means and rounds the final percentages.

## Run the reference application

Follow the [setup guide](docs/START_HERE.md) and the [experiment protocol](docs/EXPERIMENT_PROTOCOL.md). Use a dedicated, disposable SQL Server instance. The schema and generator reset the benchmark tables.

- `src/` contains the .NET 10 API and synthetic data generator.
- `database/` contains SQL Server setup and diagnostic queries.
- `experiments/` contains index scripts and [sample E4 evidence](experiments/E4-indexing/evidence/).
- `loadtests/` contains the k6 workloads.
- `analysis/` contains the comparison verifier and a utility for exporting new run summaries.

## Version and citation

Use the [citation metadata](CITATION.cff) and identify the release used in any analysis. The distribution omits local connection settings and compiled files. The generator requires external configuration and includes safeguards for database selection and first-time identity initialization. The benchmark summaries retain the measurements from the original experiments.
