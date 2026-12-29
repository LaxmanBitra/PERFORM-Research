import http from 'k6/http';
import { check } from 'k6';

const baseUrl = __ENV.BASE_URL || 'http://localhost:5000';
const mode = __ENV.MODE || 'nonsargable';
const year = Number(__ENV.YEAR || 2026);
const limit = Number(__ENV.LIMIT || 200);
const runName = __ENV.RUN_NAME || `activity-year-${mode}`;

export const options = {
  scenarios: {
    measured: {
      executor: 'constant-vus',
      vus: Number(__ENV.VUS || 10),
      duration: __ENV.DURATION || '5m',
    },
  },
  thresholds: { http_req_failed: ['rate<0.01'] },
};

export default function () {
  const res = http.get(`${baseUrl}/api/v1/activity/by-year/${year}?mode=${mode}&limit=${limit}`, {
    tags: { experiment: runName, mode },
  });
  check(res, { 'status is 200': (r) => r.status === 200 });
}

export function handleSummary(data) {
  return {
    stdout: `${runName} complete\n`,
    [`loadtests/results/${runName}.json`]: JSON.stringify(data, null, 2),
  };
}
