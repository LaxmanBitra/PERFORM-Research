#!/usr/bin/env python3
from __future__ import annotations
import csv
import json
import sys
from pathlib import Path


def metric_value(metrics, name, key, default=None):
    m = metrics.get(name, {})
    values = m.get("values", {})
    return values.get(key, default)


def parse_file(path: Path):
    data = json.loads(path.read_text(encoding="utf-8"))
    metrics = data.get("metrics", {})
    return {
        "run": path.stem,
        "requests": metric_value(metrics, "http_reqs", "count"),
        "req_per_sec": metric_value(metrics, "http_reqs", "rate"),
        "avg_ms": metric_value(metrics, "http_req_duration", "avg"),
        "p50_ms": metric_value(metrics, "http_req_duration", "med"),
        "p90_ms": metric_value(metrics, "http_req_duration", "p(90)"),
        "p95_ms": metric_value(metrics, "http_req_duration", "p(95)"),
        "p99_ms": metric_value(metrics, "http_req_duration", "p(99)"),
        "error_rate": metric_value(metrics, "http_req_failed", "rate"),
        "avg_db_calls": metric_value(metrics, "perform_db_calls", "avg"),
        "avg_response_bytes": metric_value(metrics, "perform_response_bytes", "avg"),
        "correctness_rate": metric_value(metrics, "perform_correctness", "rate"),
    }


def main():
    directory = Path(sys.argv[1] if len(sys.argv) > 1 else "loadtests/results")
    files = sorted(directory.glob("*.json"))
    if not files:
        raise SystemExit(f"No JSON summaries found in {directory}")
    rows = [parse_file(p) for p in files]
    out = directory / "summary.csv"
    with out.open("w", newline="", encoding="utf-8") as f:
        writer = csv.DictWriter(f, fieldnames=rows[0].keys())
        writer.writeheader(); writer.writerows(rows)
    print(f"Wrote {out}")
    for row in rows:
        print(row)

if __name__ == "__main__":
    main()
