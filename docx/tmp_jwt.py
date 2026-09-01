import base64, json, hmac, hashlib, time
secret = b"B2A8V1Z6N3P7X9L0Q4W5M6H8S2J7K1C3"
header = {"alg":"HS256", "typ":"JWT"}
payload = {
  "sub": "10",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/mobilephone": "9588629955",
  "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name": "System Admin",
  "http://schemas.microsoft.com/ws/2008/06/identity/claims/role": "SuperAdmin",
  "markets": "1,2",
  "iss": "MandaiSystem",
  "aud": "MandaiSystem.Client",
  "exp": int(time.time()) + 3600,
  "iat": int(time.time())
}

def b64(data):
    return base64.urlsafe_b64encode(data).decode().rstrip("=")

h = b64(json.dumps(header, separators=(",", ":")).encode())
p = b64(json.dumps(payload, separators=(",", ":")).encode())
sig = b64(hmac.new(secret, f"{h}.{p}".encode(), hashlib.sha256).digest())
print(f"{h}.{p}.{sig}")
