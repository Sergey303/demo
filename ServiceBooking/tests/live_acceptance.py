import concurrent.futures as futures
import http.server
import json
import os
from pathlib import Path
import secrets
import socket
import subprocess as sp
import tempfile
import threading
import time
import urllib.request as req
import urllib.error as err

root=Path(__file__).resolve().parents[1]
dll=root/'generated/backend/bin/Debug/net10.0/ServiceBooking.Persistence.dll'
sql=root/'generated/backend/Migrations/AppForgeGeneratedMigrations.idempotent.sql'
checks=[]
def check(name,value):
    assert value,name
    checks.append(name); print('PASS',name,flush=True)
def port():
    with socket.socket() as s:s.bind(('127.0.0.1',0));return s.getsockname()[1]
received={}; guard=threading.Lock()
class Receiver(http.server.BaseHTTPRequestHandler):
    def do_POST(self):
        event=json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        eid=event['eventId']
        with guard:
            received[eid]=received.get(eid,0)+1
            first=sum(received.values())==1
        self.send_response(503 if first else 200);self.end_headers()
    def log_message(self,*args):pass
with tempfile.TemporaryDirectory(prefix='servicebooking-live-') as td:
    tmp=Path(td)
    password=secrets.token_hex(24); name='servicebooking-live-'+secrets.token_hex(5)
    network=os.environ.get('BOOKING_DOCKER_NETWORK'); apiport=port();base=f'http://127.0.0.1:{apiport}'
    def psql(query=None):
        args=['docker','exec','-i',name,'psql','-U','booking','-d','postgres','-v','ON_ERROR_STOP=1']
        if query is not None:args+=['-Atc',query]
        return sp.run(args,input=sql.read_text() if query is None else None,text=True,env=os.environ|{'PGPASSWORD':password},check=True,capture_output=True).stdout.strip()
    api=None; started=False
    httpd=http.server.ThreadingHTTPServer(('127.0.0.1',0),Receiver)
    threading.Thread(target=httpd.serve_forever,daemon=True).start()
    try:
        sp.run(['docker','run','--rm','-d','--name',name,'-e','POSTGRES_PASSWORD','-e','POSTGRES_USER=booking','-e','POSTGRES_DB=postgres',*( ['--network',network] if network else ['-p','127.0.0.1::5432'] ),'postgres:17-alpine'],env=os.environ|{'POSTGRES_PASSWORD':password},check=True,stdout=sp.DEVNULL);started=True
        for _ in range(60):
            if sp.run(['docker','exec',name,'pg_isready','-h','127.0.0.1','-U','booking'],stdout=sp.DEVNULL).returncode==0:break
            time.sleep(.5)
        else:raise RuntimeError('PostgreSQL not ready')
        dbhost,pgport=(name,5432) if network else ('127.0.0.1',int(sp.check_output(['docker','port',name,'5432/tcp'],text=True).strip().rsplit(':',1)[1]))
        psql()
        env=os.environ|{'ASPNETCORE_URLS':base,'Cors__AllowedOrigins__0':'https://localhost','ForwardedHeaders__KnownProxies__0':'127.0.0.1','AppForge__Email__Mode':'Smtp','AppForge__Email__Smtp__Host':'127.0.0.1','AppForge__Email__Smtp__Port':'1','AppForge__Email__Smtp__From':'booking@example.invalid','AppForge__Email__Smtp__EnableSsl':'true','ConnectionStrings__Default':f'Host={dbhost};Port={pgport};Database=postgres;Username=booking;Password={password}','AppForge__Auth__CodeDigestKey':secrets.token_hex(32),'Booking__EnableDemoPhoneAuth':'true','Booking__WebhookUrl':f'http://127.0.0.1:{httpd.server_port}/booking','ASPNETCORE_HOSTINGSTARTUPASSEMBLIES':'ServiceBooking.Persistence','RateLimiting__Api__PermitLimit':'500'}
        with (tmp/'api.log').open('wb') as log:
            api=sp.Popen(['dotnet',str(dll)],env=env,cwd=dll.parent,stdout=log,stderr=sp.STDOUT)
        def call(method,path,body=None,token=None,expect=200):
            h={'Accept':'application/json'}
            if token:h['Authorization']='Bearer '+token
            if body is not None:h['Content-Type']='application/json'
            msg=req.Request(base+path,headers=h,data=json.dumps(body).encode() if body is not None else None,method=method)
            try:
                with req.urlopen(msg,timeout=12) as response: status,raw=response.status,response.read()
            except err.HTTPError as e:status,raw=e.code,e.read()
            if expect is not None and status!=expect:raise AssertionError(f'{method} {path} expected {expect} got {status}: {raw[:300]!r}')
            try: res=json.loads(raw) if raw else None
            except ValueError:res=raw.decode(errors='replace')
            return res if expect is not None else (status,res)
        for _ in range(60):
            try:call('GET','/health/ready');break
            except OSError:time.sleep(.25)
        else:raise RuntimeError('API did not start')
        def login(n):
            phone='+10000000'+str(n).zfill(3)
            call('POST','/api/auth/request-code',{'phone':phone})
            result=call('POST','/api/auth/verify-code',{'phone':phone,'code':'0000','firstName':'Test','lastName':f'User{n}'})
            assert result['user']['roles']==[]
            return result['accessToken']
        call('POST','/api/auth/verify-code',{'phone':'+10000000001','code':'1234','firstName':'Test','lastName':'User'},expect=401)
        owner, other, c1, c2, c3=map(login,range(1,6))
        check('phone auth issued tokens without internal roles',all([owner,other,c1,c2,c3]))
        call('GET','/api/bookingaccounts',token=c1,expect=403)
        check('generated internal admin denied to phone user',True)
        b=call('POST','/api/business',{'name':'Studio A','timeZoneId':'Asia/Novosibirsk'},owner)
        b2=call('POST','/api/business',{'name':'Studio B','timeZoneId':'Asia/Novosibirsk'},other)
        check('distinct generated calendar links',b['slug']!=b2['slug'])
        rules=[{'weekday':i,'startMinute':600,'endMinute':660,'mode':'Individual','capacity':1} for i in range(1,8)]+[{'weekday':i,'startMinute':660,'endMinute':720,'mode':'Group','capacity':2} for i in range(1,8)]
        invalid={'rules':[rules[0],rules[0]]}
        call('PUT','/api/business/schedule',invalid,owner,expect=400)
        for t in (owner,other):call('PUT','/api/business/schedule',{'rules':rules},t)
        cal=f'/api/calendar/{b["slug"]}';cal2=f'/api/calendar/{b2["slug"]}'
        slots=call('GET',cal)['slots']
        a=next(x for x in slots if x['mode']=='Individual')
        g=next(x for x in slots if x['mode']=='Group')
        check('public calendar contains individual and group',a['available']==1 and g['available']==2)
        def book(t,slot,path=cal): return call('POST',path+'/bookings',{'slotId':slot},t,expect=None)
        with futures.ThreadPoolExecutor(2) as pool:results=list(pool.map(lambda t:book(t,a['id']),[c1,c2]))
        check('concurrent last-seat race returns one success and one conflict',sorted(x[0] for x in results)==[200,409])
        winner=[c1,c2][next(i for i,x in enumerate(results) if x[0]==200)];loser=c2 if winner==c1 else c1
        winning=next(x[1] for x in results if x[0]==200)
        check('replay returns same booking',book(winner,a['id'])[1]['id']==winning['id'])
        cancel=f'/api/me/bookings/{winning["id"]}/cancel'
        call('POST',cancel,token=loser,expect=404)
        call('POST',cancel,token=winner)
        check('cancel frees capacity',next(x for x in call('GET',cal)['slots'] if x['id']==a['id'])['available']==1)
        check('another client can reserve released seat',book(loser,a['id'])[0]==200)
        with futures.ThreadPoolExecutor(3) as pool:results=list(pool.map(lambda t:book(t,g['id']),[c1,c2,c3]))
        check('group capacity enforced under concurrency',sorted(x[0] for x in results)==[200,200,409])
        slot2=call('GET',cal2)['slots'][0]
        call('POST',cal2+'/bookings',{'slotId':g['id']},c1,expect=404)
        check('cross-business slot rejected',True)
        check('customer can book another business',book(loser,slot2['id'],cal2)[0]==200)
        my=call('GET','/api/me/bookings',token=loser)['bookings']
        check('client sees multiple businesses',len(set(x['slug'] for x in my))>=2)
        roster=call('GET','/api/business/bookings',token=owner)['bookings']
        check('owner roster scoped and excludes other business',all(x['slotId']!=slot2['id'] for x in roster))
        for _ in range(40):
            if psql("""SELECT count(*) FROM "WebhookDeliveries" WHERE "Status" <> 'Delivered'""")=='0':break
            time.sleep(.5)
        check('webhooks delivered via actual HTTP receiver with retry',psql("""SELECT count(*) FROM "WebhookDeliveries" WHERE "Status" = 'Delivered'""")=='5' and len(received)==5 and max(received.values())>=2)
        print('ALL PASS',len(checks))
        (root/'evidence/workflow-live.json').write_text(json.dumps({'passed':len(checks),'assertions':checks,'webhookUniqueEvents':len(received)},indent=2))
    except BaseException:
        if (tmp/'api.log').exists():
            print('API LAST LOGS', (tmp/'api.log').read_text(errors='replace')[-6500:])
        raise
    finally:
        if api:api.terminate();api.wait(timeout=10)
        httpd.shutdown();httpd.server_close()
        if started:sp.run(['docker','stop',name],check=True,stdout=sp.DEVNULL)
