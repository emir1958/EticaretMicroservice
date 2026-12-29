import http from 'k6/http';
import { check } from 'k6';

// Önbellek ölçümü: aynı arama terimleri tekrar tekrar gelir (sıcak sorgular). Regex taraması pahalı olduğu için
// önbellek faydası burada görünür. Çalıştırma: docker run --rm -e RATE=200 -v "...\loadtests\k6:/scripts" grafana/k6 run /scripts/catalog-search.js
const BASE_URL = __ENV.BASE_URL || 'http://host.docker.internal:5000';

const TERMS = ['masa', 'sandalye', 'lamba', 'çanta', 'ayna', 'kupa', 'tencere', 'yastık', 'halı', 'vazo',
  'saat', 'defter', 'kalem', 'abajur', 'şemsiye', 'bardak', 'tabak', 'kilim', 'raf', 'dolap',
  'ahşap', 'metal', 'seramik', 'deri', 'minimal', 'klasik', 'modern', 'rustik', 'mutfak', 'banyo'];

export const options = {
  scenarios: {
    search: {
      executor: 'constant-arrival-rate',
      rate: Number(__ENV.RATE || 200),
      timeUnit: '1s',
      duration: __ENV.DURATION || '60s',
      preAllocatedVUs: 50,
      maxVUs: 300,
    },
  },
};

export default function () {
  const term = TERMS[Math.floor(Math.random() * TERMS.length)];
  const res = http.get(`${BASE_URL}/api/products/search?q=${encodeURIComponent(term)}&page=1&pageSize=20`);
  check(res, { 'arama 200': (r) => r.status === 200 });
}
