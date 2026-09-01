const crypto = require('crypto');
const fetch = globalThis.fetch ?? require('node-fetch');

const header = { alg: 'HS256', typ: 'JWT' };
const payload = { sub: '1', iss: 'MandaiSystem', aud: 'MandaiSystem.Client', exp: Math.floor(Date.now()/1000) + 3600, role: 'Admin' };
const encode = (obj) => Buffer.from(JSON.stringify(obj)).toString('base64url');
const signingInput = `${encode(header)}.${encode(payload)}`;
const key = 'CHANGE_ME_LOCALLY_MIN_32_CHARACTERS_LONG_RANDOM_STRING';
const sig = crypto.createHmac('sha256', key).update(signingInput).digest('base64url');
const token = `${signingInput}.${sig}`;

(async () => {
  const url = 'http://localhost:5000/api/v1/receipts/by-number?receiptNumber=' + encodeURIComponent('0001/2026-27/00006');
  console.log('REQUEST URL:', url);
  console.log('TOKEN:', token);
  const res = await fetch(url, { headers: { Authorization: `Bearer ${token}`, Accept: 'application/json' } });
  console.log('STATUS:', res.status);
  const body = await res.text();
  console.log('BODY:', body);
})();
