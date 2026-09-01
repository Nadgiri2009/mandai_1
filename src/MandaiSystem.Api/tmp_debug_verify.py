import json, base64, hmac, hashlib, time, urllib.request

def b64(data):
    return base64.urlsafe_b64encode(data).decode('utf-8').rstrip('=')

secret = b'B2A8V1Z6N3P7X9L0Q4W5M6H8S2J7K1C3'
header = json.dumps({'alg':'HS256','typ':'JWT'}).encode('utf-8')
payload = json.dumps({
    'sub': '10',
    'http://schemas.microsoft.com/ws/2008/06/identity/claims/mobilephone': '9588629955',
    'http://schemas.microsoft.com/ws/2008/06/identity/claims/name': 'System Admin',
    'http://schemas.microsoft.com/ws/2008/06/identity/claims/role': 'SuperAdmin',
    'markets': '1,2',
    'iss': 'MandaiSystem',
    'aud': 'MandaiSystem.Client',
    'exp': int(time.time()) + 3600,
    'iat': int(time.time())
}).encode('utf-8')

parts = [b64(header), b64(payload)]
message = '.'.join(parts).encode('utf-8')
 signature = b64(hmac.new(secret, message, hashlib.sha256).digest())
token = '.'.join(parts + [signature])
print('TOKEN', token)

url = 'http://127.0.0.1:5124/api/v1/receipts/by-number?receiptNumber=26%2F27-0017'
req = urllib.request.Request(url, headers={'Authorization': 'Bearer ' + token})
try:
    with urllib.request.urlopen(req) as res:
        print(res.status)
        print(res.read().decode('utf-8'))
except urllib.error.HTTPError as e:
    print('ERR', e.code)
    print(e.read().decode('utf-8'))
