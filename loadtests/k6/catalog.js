import http from 'k6/http';
import { check } from 'k6';

// Yerel yük testi: gateway üzerinden katalog okuma akışı (arama + ürün detayı).
// Çalıştırma (PowerShell, repo kökünden): docker run --rm -e RATE=100 -v "C:\...\loadtests\k6:/scripts" grafana/k6 run /scripts/catalog.js
const BASE_URL = __ENV.BASE_URL || 'http://host.docker.internal:5000';

export const options = {
  scenarios: {
    catalog: {
      executor: 'constant-arrival-rate',
      rate: Number(__ENV.RATE || 100),
      timeUnit: '1s',
      duration: '60s',
      preAllocatedVUs: 50,
      maxVUs: 200,
    },
  },
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<500'],
  },
};

export function setup() {
  const res = http.get(`${BASE_URL}/api/products/search?page=1&pageSize=20`);
  check(res, { 'setup: arama 200': (r) => r.status === 200 });
  const ids = res.json('items').map((item) => item.id);
  if (ids.length === 0) {
    throw new Error('Katalogda ürün yok; önce seed verisini kontrol edin.');
  }
  return { ids };
}

export default function (data) {
  if (Math.random() < 0.6) {
    const page = Math.floor(Math.random() * 3) + 1;
    const res = http.get(`${BASE_URL}/api/products/search?page=${page}&pageSize=10`);
    check(res, { 'arama 200': (r) => r.status === 200 });
  } else {
    const id = data.ids[Math.floor(Math.random() * data.ids.length)];
    const res = http.get(`${BASE_URL}/api/products/${id}`);
    check(res, { 'detay 200': (r) => r.status === 200 });
  }
}
