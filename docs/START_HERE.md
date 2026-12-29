# Local run guide

Use a disposable SQL Server 2025 instance with an empty database named PerformResearch, the .NET 10 SDK, and Grafana k6. Run shell commands from the repository root. The examples use a POSIX shell.

**Data loss warning.** The schema drops existing benchmark tables. The generator deletes their contents before loading data. Never point these scripts at shared or production databases.

1. In a SQL client that supports GO, run the following scripts in order on the isolated instance. Verify the selected database before each script.
   - `database/000_create_database.sql`
   - `database/001_schema.sql`
   - `database/002_enable_query_store.sql`
2. Set the environment variable `ConnectionStrings__PerformDb` for the generator and API using your local secret manager. Use the isolated database and access appropriate to your local installation. Keep the value outside the repository.
3. Build, seed and start the API.

```sh
dotnet build PERFORM.Research.sln -c Release
dotnet run --no-build -c Release --project src/PERFORM.Research.DataGenerator -- --accounts 20000 --transactions 100000 --resources-per-transaction 5 --activities-per-transaction 10 --batch-size 5000 --seed 42
dotnet run --no-build -c Release --project src/PERFORM.Research.Api -- --urls http://localhost:5000
```

4. In another terminal, run the following from the repository root.

```sh
curl -fsS http://localhost:5000/health
curl -i 'http://localhost:5000/api/v1/transactions/50000/summary?mode=projected'
mkdir -p loadtests/results
```

5. Compare the same IDs in baseline, consolidated and projected modes. Verify response contents and ordering. For the date endpoint compare both year filters. Record the index state before testing.
6. For an E1 example, apply `experiments/E1-round-trips/010_create_supporting_index.sql` to the test database. Run a warm-up and one measurement.

```sh
k6 run -e MODE=baseline -e VUS=10 -e DURATION=60s -e RUN_NAME=e1-10vu-baseline-warmup loadtests/transaction-summary.js
k6 run -e MODE=baseline -e VUS=10 -e DURATION=300s -e RUN_NAME=e1-10vu-baseline-r1 loadtests/transaction-summary.js
```

Each invocation writes to `loadtests/results/`. Give every invocation a unique RUN_NAME to prevent replacement. Follow the [protocol](EXPERIMENT_PROTOCOL.md) to complete each pair. Preserve original files for comparison. The archived data can be verified without executing any database scripts.
