import json
import time
import hmac
import hashlib
import base64
import urllib.request

secret = b'B2A8V1Z6N3P7X9L0Q4W5M6H8S2J7K1C3'
header = json.dumps({'alg':'HS256','typ':'JWT'}).encode('utf-8')
payload = json.dumps({
    'sub':'10',
    'http://schemas.microsoft.com/ws/2008/06/identity/claims/mobilephone':'9588629955',
    'http://schemas.microsoft.com/ws/2008/06/identity/claims/name':'System Admin',
    'http://schemas.microsoft.com/ws/2008/06/identity/claims/role':'SuperAdmin',
    'markets':'1,2',
    'iss':'MandaiSystem',
    'aud':'MandaiSystem.Client',
    'exp': int(time.time()) + 3600,
    'iat': int(time.time())
}).encode('utf-8')

def b64(x):
    return base64.urlsafe_b64encode(x).rstrip(b'=')

token = b'.'.join([b64(header), b64(payload)])
sig = hmac.new(secret, token, hashlib.sha256).digest()
token = b'.'.join([token, b64(sig)]).decode('utf-8')
print('TOKEN', token)

url = 'http://127.0.0.1:5124/api/v1/receipts'
payload = {
    'marketId': 1,
    'receiptTypeId': 2,
    'customer': {'mobileNumber': '9999999999', 'fullName': 'Test Customer'},
    'property': {'otaGaleNo': 'TEST123'},
    'baseAmount': 100.0,
    'paymentMode': 'Cash'
}
req = urllib.request.Request(url, data=json.dumps(payload).encode('utf-8'), headers={
    'Authorization': f'Bearer {token}',
    'Content-Type': 'application/json'
}, method='POST')
try:
    with urllib.request.urlopen(req) as res:
        body = res.read().decode('utf-8')
        print('STATUS', res.status)
        print(body)
except urllib.error.HTTPError as e:
    print('ERR', e.code)
    print(e.read().decode('utf-8'))
except Exception as ex:
    print('EX', ex)
