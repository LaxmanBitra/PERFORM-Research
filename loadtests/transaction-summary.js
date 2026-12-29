import http from 'k6/http';
import { check, sleep } from 'k6';
import { Trend, Rate } from 'k6/metrics';

const baseUrl = __ENV.BASE_URL || 'http://localhost:5000';
const mode = __ENV.MODE || 'baseline';
const txMin = Number(__ENV.TRANSACTION_MIN || 1);
const txMax = Number(__ENV.TRANSACTION_MAX || 100000);
const runName = __ENV.RUN_NAME || `transaction-summary-${mode}`;

const dbCalls = new Trend('perform_db_calls');
const responseBytes = new Trend('perform_response_bytes');
const correctness = new Rate('perform_correctness');

export const options = {
  scenarios: {
    measured: {
      executor: 'constant-vus',
      vus: Number(__ENV.VUS || 10),
      duration: __ENV.DURATION || '5m',
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    perform_correctness: ['rate>0.99'],
  },
};

export default function () {
  const id = Math.floor(Math.random() * (txMax - txMin + 1)) + txMin;
  const res = http.get(`${baseUrl}/api/v1/transactions/${id}/summary?mode=${mode}`, {
    tags: { experiment: runName, mode },
  });

  const ok = check(res, {
    'status is 200': (r) => r.status === 200,
    'body has transaction': (r) => r.status === 200 && r.body && r.body.includes('transactionId'),
  });
  correctness.add(ok);

  const calls = Number(res.headers['X-Db-Calls'] || res.headers['X-Db-Calls'.toLowerCase()] || 0);
  dbCalls.add(calls);
  responseBytes.add((res.body || '').length);
  sleep(Number(__ENV.THINK_TIME_SECONDS || 0));
}

export function handleSummary(data) {
  return {
    stdout: `${runName} complete\n`,
    [`loadtests/results/${runName}.json`]: JSON.stringify(data, null, 2),
  };
}
