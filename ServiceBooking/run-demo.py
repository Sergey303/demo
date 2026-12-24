#!/usr/bin/env python3
"""Start the standalone demo; requires Python 3.9+, Docker, .NET 10 SDK, Node 20.19+/22.12+."""
import argparse
import http.server
import json
import os
from pathlib import Path
import secrets
import socket
import subprocess as sp
import threading
import time
import urllib.request
import sys

ROOT=Path(__file__).resolve().parent
P=argparse.ArgumentParser(description=__doc__)
P.add_argument('--network',help='Optional Docker network reachable by this machine (e.g. nested RDC)')
P.add_argument('--port',default=5179,type=int)
P.add_argument('--check',action='store_true',help='Run Playwright smoke test then stop')
P.add_argument('--no-build',action='store_true',help='Use previously built API and UI')
args=P.parse_args()
def sh(*cmd,**kw):return sp.run(cmd,check=True,**kw)
def free_port():
    with socket.socket() as s:s.bind(('127.0.0.1',0));return s.getsockname()[1]
def wait_http(url,process):
    for _ in range(100):
        if process.poll() is not None:raise RuntimeError('Service terminated: '+url)
        try:
            with urllib.request.urlopen(url,timeout=1) as r:
                if r.status==200:return
        except OSError:pass
        time.sleep(.3)
    raise RuntimeError('Service did not become ready: '+url)
class Receiver(http.server.BaseHTTPRequestHandler):
    def do_POST(self):
        event=json.loads(self.rfile.read(int(self.headers['Content-Length'])))
        print('Webhook received:',event.get('eventId'),flush=True)
        self.send_response(200);self.end_headers()
    def log_message(self,*args):pass
if not args.no_build:
    sh('dotnet','build',str(ROOT/'generated/backend/ServiceBooking.Persistence.csproj'))
    if not (ROOT/'client/node_modules').exists():sh('npm','ci',cwd=ROOT/'client')
    sh('npm','run','build',cwd=ROOT/'client')
name='servicebooking-demo-'+secrets.token_hex(5)
password=secrets.token_hex(24); apiport=free_port()
base=f'http://127.0.0.1:{args.port}'; apiurl=f'http://127.0.0.1:{apiport}'
env=os.environ|{'POSTGRES_PASSWORD':password}
receiver=http.server.ThreadingHTTPServer(('127.0.0.1',0),Receiver)
threading.Thread(target=receiver.serve_forever,daemon=True).start()
api=ui=None;started=False
try:
    opts=['--network',args.network] if args.network else ['-p','127.0.0.1::5432']
    sh('docker','run','--rm','-d','--name',name,'-e','POSTGRES_PASSWORD','-e','POSTGRES_USER=booking','-e','POSTGRES_DB=postgres',*opts,'postgres:17-alpine',env=env,stdout=sp.DEVNULL);started=True
    for _ in range(60):
        if sp.run(['docker','exec',name,'pg_isready','-h','127.0.0.1','-U','booking'],stdout=sp.DEVNULL).returncode==0:break
        time.sleep(.5)
    else:raise RuntimeError('PostgreSQL not ready')
    dbhost,dbport=(name,5432) if args.network else ('127.0.0.1',int(sh('docker','port',name,'5432/tcp',capture_output=True,text=True).stdout.strip().rsplit(':',1)[1]))
    with (ROOT/'generated/backend/Migrations/AppForgeGeneratedMigrations.idempotent.sql').open() as sql:
        sh('docker','exec','-i',name,'psql','-U','booking','-d','postgres','-v','ON_ERROR_STOP=1',stdin=sql,stdout=sp.DEVNULL)
    cfg={'ASPNETCORE_URLS':apiurl,'Cors__AllowedOrigins__0':'https://localhost','ForwardedHeaders__KnownProxies__0':'127.0.0.1','AppForge__Email__Mode':'Smtp','AppForge__Email__Smtp__Host':'127.0.0.1','AppForge__Email__Smtp__Port':'1','AppForge__Email__Smtp__From':'booking@example.invalid','AppForge__Email__Smtp__EnableSsl':'true','ConnectionStrings__Default':f'Host={dbhost};Port={dbport};Database=postgres;Username=booking;Password={password}','AppForge__Auth__CodeDigestKey':secrets.token_hex(32),'Booking__EnableDemoPhoneAuth':'true','Booking__WebhookUrl':f'http://127.0.0.1:{receiver.server_port}/booking','ASPNETCORE_HOSTINGSTARTUPASSEMBLIES':'ServiceBooking.Persistence','RateLimiting__Api__PermitLimit':'500'}
    dll=ROOT/'generated/backend/bin/Debug/net10.0/ServiceBooking.Persistence.dll'
    (ROOT/'evidence').mkdir(exist_ok=True)
    with (ROOT/'evidence/demo-api.log').open('wb') as log:
        api=sp.Popen(['dotnet',str(dll)],env=os.environ|cfg,cwd=dll.parent,stdout=log,stderr=sp.STDOUT)
    wait_http(apiurl+'/health/ready',api)
    ui=sp.Popen(['node','node_modules/vite/bin/vite.js','preview','--host','127.0.0.1','--port',str(args.port),'--strictPort'],cwd=ROOT/'client',env=os.environ|{'BOOKING_API_URL':apiurl})
    wait_http(base,ui)
    print('\nDEMO READY:',base,'(demo OTP: 0000; data is temporary)\n',flush=True)
    if args.check:sh('npm','run','test:browser',cwd=ROOT/'client',env=os.environ|{'BOOKING_DEMO_URL':base})
    else:
        while api.poll() is None and ui.poll() is None:time.sleep(1)
        raise RuntimeError('A demo process exited')
except KeyboardInterrupt:pass
finally:
    for proc in (ui,api):
        if proc and proc.poll() is None:
            proc.terminate()
            try:proc.wait(timeout=10)
            except sp.TimeoutExpired:proc.kill();proc.wait()
    receiver.shutdown();receiver.server_close()
    if started:sp.run(['docker','stop',name],stdout=sp.DEVNULL)
