import base64
import hmac
import hashlib
import json
import time

def b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode('utf-8')

# Configuration: change as needed
signing_key = "B2A8V1Z6N3P7X9L0Q4W5M6H8S2J7K1C3"
issuer = "MandaiSystem"
audience = "MandaiSystem.Client"

now = int(time.time())
exp = now + 3600  # 1 hour

header = {"alg": "HS256", "typ": "JWT"}

# Claims mirror JwtTokenService: sub, mobile, name, role, markets
payload = {
    "sub": "1",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/mobilephone": "9999999999",
    "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name": "Test Admin",
    "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "Admin",
    "markets": "1",
    "iss": issuer,
    "aud": audience,
    "iat": now,
    "nbf": now,
    "exp": exp
}

header_b64 = b64url(json.dumps(header, separators=(',', ':')).encode('utf-8'))
payload_b64 = b64url(json.dumps(payload, separators=(',', ':')).encode('utf-8'))

signing_input = f"{header_b64}.{payload_b64}".encode('utf-8')
sig = hmac.new(signing_key.encode('utf-8'), signing_input, hashlib.sha256).digest()
sig_b64 = b64url(sig)

token = f"{header_b64}.{payload_b64}.{sig_b64}"
print(token)
print()
print("# expires_at_unix:", exp)
