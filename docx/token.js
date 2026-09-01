const crypto = require("crypto");
const header = { alg: "HS256", typ: "JWT" };
const payload = { sub: "1", iss: "MandaiSystem", aud: "MandaiSystem.Client", exp: Math.floor(Date.now()/1000) + 3600, role: "Admin" };
const encode = (obj) => Buffer.from(JSON.stringify(obj)).toString("base64url");
const signingInput = `${encode(header)}.${encode(payload)}`;
const key = 'CHANGE_ME_LOCALLY_MIN_32_CHARACTERS_LONG_RANDOM_STRING';
const sig = crypto.createHmac('sha256', key).update(signingInput).digest('base64url');
console.log(`${signingInput}.${sig}`);
