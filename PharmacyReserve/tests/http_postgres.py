"""P0 integration suite. Requires a fresh disposable PostgreSQL DB and a built API."""
import concurrent.futures
import http.client
import json
import os
import shutil
from pathlib import Path
import subprocess
import tempfile
import threading
import time
import urllib.error
import urllib.request
import uuid

from validate_docs import OPENAPI, validate

ROOT = Path(__file__).resolve().parents[1]
USERS = {'a': 'buyer-a', 'b': 'buyer-b', 'c': 'clerk-1', 'd': 'clerk-2', 't': 'test-operator'}
START = '2030-01-01T00:00:00.000Z'
BEFORE = '2030-01-01T00:29:59.999Z'
EXPIRES = '2030-01-01T00:30:00.000Z'
NO_BODY = object()


def uid():
    return str(uuid.uuid4())


class Harness:
    def __init__(self):
        if os.environ.get('PHARMACY_DISPOSABLE') != 'YES':
            raise SystemExit('Set PHARMACY_DISPOSABLE=YES only for a disposable database')
        if not __debug__:
            raise SystemExit('Run with Python assertions enabled')
        self.dsn = os.environ['PHARMACY_PSQL_DSN']
        self.env = os.environ.copy()
        database = self.env['PHARMACY_DB'].rstrip(';')
        self.application_name = 'pharmacy-p0-it-' + uuid.uuid4().hex
        self.env['Database'] = database + ';Pooling=true;Application Name=' + self.application_name
        self.env.update(Profile='TEST', PublicPort='5080', TestPort='5081', TtlSeconds='1800')
        self.env.update({f'Credentials__{name}': uid() for name in USERS.values()})
        self.process = None
        self.log = tempfile.TemporaryFile(mode='w+')
        try:
            self.start()
        except Exception:
            self.close()
            raise

    def start(self):
        dll = ROOT / 'reference-api/bin/Debug/net10.0/ReferenceApi.dll'
        self.process = subprocess.Popen(['dotnet', str(dll)], env=self.env, stdout=self.log, stderr=self.log)
        deadline = time.monotonic() + 15
        while time.monotonic() < deadline:
            if self.process.poll() is not None:
                self.log.seek(0)
                raise RuntimeError(self.log.read())
            try:
                with urllib.request.urlopen('http://127.0.0.1:5080/ready', timeout=.5) as response:
                    if response.status == 204:
                        same_database = self.sql(f"""
                            SELECT EXISTS (
                                SELECT 1 FROM pg_stat_activity
                                WHERE application_name='{self.application_name}'
                                AND datname=current_database() AND usename=current_user
                            )
                        """)
                        if same_database != 't':
                            raise RuntimeError('API and SQL checks must use the same PostgreSQL database and user')
                        return
            except OSError:
                time.sleep(.1)
        raise TimeoutError('readiness')

    def close(self):
        if self.process and self.process.poll() is None:
            self.process.terminate()
            self.process.wait(10)
        self.log.close()

    def sql(self, query):
        return subprocess.check_output(['psql', self.dsn, '-XAt', '-v', 'ON_ERROR_STOP=1', '-c', query],
                                       text=True, timeout=5).strip()

    def check_invariants(self):
        rows = subprocess.check_output(
            ['psql', self.dsn, '-XqAt', '-v', 'ON_ERROR_STOP=1', '-f', str(ROOT / 'sql/invariants.sql')],
            text=True, timeout=5)
        assert not rows.strip(), rows

    def check_stock(self, on_hand, held, product='A'):
        assert self.sql(f"SELECT on_hand||'/'||held FROM stock WHERE pharmacy_id='P1' AND product_id='{product}'") == f'{on_hand}/{held}'
        assert self.sql("""
            SELECT count(*) FROM stock s WHERE s.held <> (
              SELECT coalesce(sum(qty),0) FROM allocation a
              WHERE a.pharmacy_id=s.pharmacy_id AND a.product_id=s.product_id AND a.lifecycle='ACTIVE')
              OR s.held<0 OR s.held>s.on_hand
        """) == '0'

    def wait_for_locks(self, sql_fragment, count):
        deadline = time.monotonic() + 3
        while time.monotonic() < deadline:
            waiting = int(self.sql(f"""
                SELECT count(*) FROM pg_stat_activity
                WHERE application_name='{self.application_name}' AND wait_event_type='Lock'
                AND query LIKE '%{sql_fragment}%FOR UPDATE%'
            """))
            if waiting >= count:
                return
            time.sleep(.025)
        raise AssertionError(f'Expected {count} concurrent API lock waits on {sql_fragment}')

    def request(self, method, path, actor='a', body=NO_BODY, code=200, key=None, correlation=None, internal=False):
        headers = {}
        if actor:
            headers['Authorization'] = 'Bearer ' + self.env[f'Credentials__{USERS[actor]}']
        if key:
            headers['Idempotency-Key'] = key
        if correlation:
            headers['X-Correlation-Id'] = correlation
        data = None
        if body is not NO_BODY:
            headers['Content-Type'] = 'application/json'
            data = json.dumps(body).encode()
        request = urllib.request.Request(f'http://127.0.0.1:{5081 if internal else 5080}{path}',
                                         method=method, headers=headers, data=data)
        try:
            response = urllib.request.urlopen(request, timeout=8)
        except urllib.error.HTTPError as error:
            response = error
        with response:
            value = json.load(response)
            expected = (code,) if isinstance(code, int) else code
            assert response.status in expected, (method, path, code, response.status, value)
            code = response.status
            assert response.headers['Cache-Control'] == 'no-store'
            if not internal:
                path_no_query = path.split('?')[0]
                template = path_no_query
                if path_no_query.startswith('/pharmacies/'):
                    template = '/pharmacies/{id}/availability'
                if path_no_query.startswith('/reservations/'):
                    parts = path_no_query.split('/')
                    template = '/reservations/{id}' + (f'/{parts[3]}' if len(parts) == 4 else '')
                description = OPENAPI['paths'][template][method.lower()]['responses'][str(code)]
                media = response.headers.get_content_type()
                validate(value, description['content'][media]['schema'], OPENAPI)
                for name, schema in description['headers'].items():
                    if schema.get('required') or name in response.headers:
                        validate(response.headers[name], schema['schema'], OPENAPI)
                if code >= 400:
                    assert value['correlationId'] == response.headers['X-Correlation-Id']
            return value, response.headers

    def ctl(self, operation, body=None, method='PUT'):
        return self.request(method, '/internal/test/' + operation, 't',
                            NO_BODY if method == 'GET' else body, internal=True)[0]

    def reset(self):
        self.ctl('reset', {}, 'POST')

    def stock(self, on_hand, price='10.00'):
        self.ctl('stock', dict(pharmacyId='P1', productId='A', onHand=on_hand, unitPrice=price))

    def create(self, products=(('A', 1),), actor='a', key=None, code=201, correlation=None):
        return self.request('POST', '/reservations', actor,
                            dict(pharmacyId='P1', lines=[dict(productId=p, qty=q) for p, q in products]),
                            code, key or uid(), correlation)

    def read(self, id_, **kwargs):
        return self.request('GET', f'/reservations/{id_}', **kwargs)[0]

    def act(self, id_, name, actor, code=200, body=NO_BODY):
        return self.request('POST', f'/reservations/{id_}/{name}', actor, body, code)[0]

    def collect(self, obj, code=200, actor='c', event_id=None, version=None):
        return self.act(obj['id'], 'collect', actor, code,
                        {'eventId': event_id or uid(), 'expectedVersion': obj['version'] if version is None else version})

    def race(self, *actions):
        barrier = threading.Barrier(len(actions))
        def run(action):
            barrier.wait(5)
            return action()
        with concurrent.futures.ThreadPoolExecutor(max_workers=len(actions)) as pool:
            return [f.result() for f in [pool.submit(run, x) for x in actions]]


def cases(h):
    yield 'PR01'
    r, _ = h.create((('A', 2), ('B', 1)))
    assert r['status'] == 'CONFIRMED' and r['expiresAt'] == EXPIRES
    assert [x['priceSnapshot']['unitPrice'] for x in r['lines']] == ['10.00', '20.00']
    h.check_stock(5, 2)
    h.check_stock(3, 1, 'B')
    assert h.create((('A', 0),), code=400)[0]['code'] == 'VALIDATION_ERROR'
    assert h.create((('Z', 1),), code=404)[0]['code'] == 'NOT_FOUND'
    assert h.request('GET', '/reservations/' + r['id'], actor=None, code=401)[0]['code'] == 'UNAUTHENTICATED'

    yield 'PR02'
    h.stock(1)
    shared_key = uid()
    def competing(actor):
        value, _ = h.create(actor=actor, key=shared_key, code=(201,409))
        if 'reservationId' not in value:
            return value
        assert value['code'] == 'INSUFFICIENT_STOCK'
        return h.read(value['reservationId'], actor=actor)
    with subprocess.Popen(['psql', h.dsn, '-XqAt', '-v', 'ON_ERROR_STOP=1'],
                          stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True) as lock:
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
            try:
                lock.stdin.write("BEGIN; SELECT product_id FROM stock WHERE pharmacy_id='P1' AND product_id='A' FOR UPDATE;\n")
                lock.stdin.flush()
                assert lock.stdout.readline().strip() == 'A'
                first, second = pool.submit(competing, 'a'), pool.submit(competing, 'b')
                h.wait_for_locks('FROM stock WHERE', 2)
            finally:
                lock.stdin.write('ROLLBACK;\n')
                lock.stdin.flush()
            assert sorted(f.result()['status'] for f in (first, second)) == ['CONFIRMED', 'REJECTED']
    h.check_stock(1, 1)
    key = uid()
    corr = uid()
    replies = h.race(lambda: h.create((('B',1),), key=key, correlation=corr),
                     lambda: h.create((('B',1),), key=key, correlation=corr))
    assert replies[0][0] == replies[1][0]
    assert replies[0][1]['Location'] == replies[1][1]['Location']
    h.check_stock(3, 1, 'B')

    yield 'PR03'
    h.stock(1)
    path = '/pharmacies/P1/availability?productId=A'
    assert h.request('GET', path)[0]['available'] == 1
    h.create()
    assert h.create(actor='b', code=409)[0]['code'] == 'INSUFFICIENT_STOCK'
    assert h.request('GET', path)[0]['available'] == 0
    h.check_stock(1, 1)

    yield 'PR04'
    key = uid()
    old, _ = h.create(key=key)
    assert h.act(old['id'], 'cancel', 'a')['status'] == 'CANCELLED'
    assert h.create((('A', 2),), key=key, code=409)[0]['code'] == 'IDEMPOTENCY_MISMATCH'
    new, _ = h.create((('A', 2),))
    assert old['id'] != new['id']
    h.check_stock(5, 2)

    yield 'PR05'
    r, _ = h.create()
    h.ctl('clock', {'now': BEFORE})
    assert h.read(r['id'])['status'] == 'CONFIRMED'
    h.ctl('clock', {'now': EXPIRES})
    effective = h.read(r['id'])
    assert effective['status'] == 'EXPIRED' and effective['terminalAt'] is None and effective['version'] == 1
    assert h.collect(r, 409)['code'] == 'RESERVATION_EXPIRED'
    h.check_stock(5, 1)
    assert h.ctl('tick', {'worker':'expiry'}, 'POST')['attempted'] == 1
    assert h.ctl('tick', {'worker':'expiry'}, 'POST')['attempted'] == 0
    assert h.read(r['id'])['terminalAt'] == EXPIRES
    h.check_stock(5, 0)

    yield 'PR06'
    r, _ = h.create()
    for actor in ('b', 'd'):
        hidden = h.read(r['id'], actor=actor, code=404)
        missing = h.read(uid(), actor=actor, code=404)
        assert hidden.keys() == missing.keys()
        assert all(hidden[k] == missing[k] for k in hidden if k != 'correlationId')
    assert h.read(r['id'], actor='c')['id'] == r['id']
    assert h.act(r['id'], 'cancel', 'b', 404)['code'] == 'NOT_FOUND'
    a = h.act(r['id'], 'cancel', 'a')
    assert a == h.act(r['id'], 'cancel', 'a')
    assert h.collect(r, 409)['code'] == 'STATE_CONFLICT'
    h.check_stock(5, 0)

    yield 'PR07'
    key, correlation = uid(), uid()
    h.ctl('adapter', {'mode':'UNAVAILABLE'})
    assert h.create(key=key, code=503)[0]['code'] == 'SERVICE_UNAVAILABLE'
    h.ctl('adapter', {'mode':'UNKNOWN'})
    pending, _ = h.create(key=key, code=202, correlation=correlation)
    assert h.act(pending['id'], 'cancel', 'a', 409)['code'] == 'STATE_CONFLICT'
    h.ctl('tick', {'worker':'pending'}, 'POST')
    assert h.read(pending['id'])['status'] == 'PENDING'
    h.check_stock(5, 0)
    h.ctl('adapter', {'mode':'UNAVAILABLE'})
    assert h.ctl('tick', {'worker':'pending'}, 'POST')['attempted'] == 1
    assert h.read(pending['id']) == pending
    h.ctl('clock', {'now': EXPIRES})
    h.process.terminate()
    h.process.wait(10)
    h.start()
    assert h.read(pending['id']) == pending
    h.check_invariants()
    h.ctl('adapter', {'mode':'READY'})
    h.ctl('tick', {'worker':'pending'}, 'POST')
    confirmed = h.read(pending['id'])
    assert confirmed['status'] == 'CONFIRMED' and confirmed['version'] == 2
    assert confirmed['confirmedAt'] == EXPIRES and confirmed['expiresAt'] == '2030-01-01T01:00:00.000Z'
    assert h.sql(f"SELECT count(*) FROM audit WHERE reservation_id='{pending['id']}' AND correlation_id='{correlation}'") == '2'
    replay, headers = h.create(key=key, code=202, correlation=uid())
    assert replay == pending and headers['X-Correlation-Id'] == correlation
    h.check_stock(5, 1)
    h.check_invariants()
    h.reset()
    h.ctl('adapter', {'mode':'UNKNOWN'})
    pending, _ = h.create((('A', 1), ('C', 1)), key=key, code=202)
    h.ctl('adapter', {'mode':'READY'})
    assert h.ctl('tick', {'worker':'pending'}, 'POST')['attempted'] == 1
    rejected = h.read(pending['id'])
    assert rejected['status'] == 'REJECTED' and rejected['version'] == 2
    assert all(line['priceSnapshot'] is None for line in rejected['lines'])
    assert h.create((('A', 1), ('C', 1)), key=key, code=202)[0] == pending
    h.check_stock(5, 0)

    yield 'PR08'
    r, _ = h.create()
    assert h.collect(r,403,actor='a')['code'] == 'FORBIDDEN'
    assert h.collect(r,404,actor='d')['code'] == 'NOT_FOUND'
    assert h.collect(r,409,version=2)['code'] == 'STALE_VERSION'
    event = uid()
    collected = h.collect(r,event_id=event)
    assert collected == h.collect(r,event_id=event)
    assert h.collect(r,409,event_id=event,version=2)['code'] == 'EVENT_MISMATCH'
    assert h.collect(r,404,actor='d',event_id=event)['code'] == 'NOT_FOUND'
    other, _ = h.create((('B', 1),), actor='b')
    assert h.collect(other,409,event_id=event,version=2)['code'] == 'EVENT_MISMATCH'
    h.check_stock(3, 1, 'B')
    assert h.collect(r,409)['code'] == 'STATE_CONFLICT'
    h.check_stock(4, 0)
    h.check_invariants()
    h.reset()
    first, _ = h.create()
    second, _ = h.create(actor='b')
    event = uid()
    results = h.race(lambda: h.collect(first, (200,409), event_id=event),
                     lambda: h.collect(second, (200,409), event_id=event))
    assert sorted(result.get('code', result.get('status')) for result in results) == ['COLLECTED','EVENT_MISMATCH']
    assert h.sql('SELECT count(*) FROM processed_event') == '1'
    h.check_stock(4, 1)

    yield 'PR09'
    key = uid()
    rejected, hdrs = h.create((('A',1),('C',1)), key=key, code=409)
    replay, replay_hdrs = h.create((('C',1),('A',1)), key=key, code=409)
    assert rejected == replay and hdrs['Location'] == replay_hdrs['Location']
    assert h.read(rejected['reservationId'])['reason'] == 'INSUFFICIENT_STOCK'
    h.check_stock(5, 0)
    h.check_stock(0, 0, 'C')

    yield 'PR10'
    old, _ = h.create()
    h.stock(5, '12.00')
    new, _ = h.create()
    assert h.read(old['id'])['lines'][0]['priceSnapshot']['unitPrice'] == '10.00'
    assert new['lines'][0]['priceSnapshot']['unitPrice'] == '12.00'
    h.check_stock(5, 2)

    yield 'PR11'
    r, _ = h.create()
    def settle(action):
        value = action()
        if 'code' in value:
            assert value['code'] == 'STATE_CONFLICT'
            return 'conflict'
        return value['status']
    result = h.race(lambda: settle(lambda: h.act(r['id'],'cancel','a',(200,409))),
                    lambda: settle(lambda: h.collect(r,(200,409))),
                    lambda: h.ctl('tick', {'worker':'expiry'}, 'POST')['attempted'])
    assert result[2] == 0 and result[:2].count('conflict') == 1
    terminal = h.read(r['id'])['status']
    assert terminal in ('CANCELLED','COLLECTED')
    h.check_stock(4 if terminal == 'COLLECTED' else 5, 0)
    h.reset()
    r, _ = h.create()
    h.ctl('clock', {'now': EXPIRES})
    errors = h.race(lambda: h.act(r['id'],'cancel','a',409), lambda: h.collect(r,409),
                    lambda: h.ctl('tick',{'worker':'expiry'},'POST'))
    assert all(x['code'] == 'RESERVATION_EXPIRED' for x in errors[:2])
    assert h.read(r['id'])['status'] == 'EXPIRED'
    h.check_stock(5, 0)
    h.reset()
    r, _ = h.create()
    h.ctl('clock', {'now': BEFORE})
    lock = subprocess.Popen(['psql', h.dsn, '-XqAt', '-v', 'ON_ERROR_STOP=1'],
                            stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True)
    try:
        lock.stdin.write(f"BEGIN; SELECT id FROM reservation WHERE id='{r['id']}' FOR UPDATE;\n")
        lock.stdin.flush()
        assert lock.stdout.readline().strip() == r['id']
        # A foreign row must be excluded before the FOR UPDATE wait.
        assert h.act(r['id'], 'cancel', 'b', 404)['code'] == 'NOT_FOUND'
        assert h.collect(r, 404, actor='d')['code'] == 'NOT_FOUND'
        with concurrent.futures.ThreadPoolExecutor(max_workers=1) as pool:
            later = pool.submit(h.collect, r, 409)
            try:
                h.wait_for_locks('FROM reservation WHERE id=', 1)
                h.ctl('clock', {'now': EXPIRES})
            finally:
                lock.stdin.write('ROLLBACK;\n')
                lock.stdin.flush()
            assert later.result()['code'] == 'RESERVATION_EXPIRED'
        assert h.sql(f"SELECT status FROM reservation WHERE id='{r['id']}'") == 'CONFIRMED'
        h.ctl('tick', {'worker':'expiry'}, 'POST')
        h.check_stock(5, 0)
    finally:
        lock.stdin.close()
        lock.wait(5)

    h.reset()
    blocked, _ = h.create()
    h.ctl('clock', {'now': '2030-01-01T00:00:00.001Z'})
    independent, _ = h.create((('B', 1),))
    h.ctl('clock', {'now': independent['expiresAt']})
    with subprocess.Popen(['psql', h.dsn, '-XqAt', '-v', 'ON_ERROR_STOP=1'],
                          stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True) as lock:
        lock.stdin.write(f"BEGIN; SELECT id FROM reservation WHERE id='{blocked['id']}' FOR UPDATE;\n")
        lock.stdin.flush()
        assert lock.stdout.readline().strip() == blocked['id']
        try:
            h.ctl('workers', {'enabled': True})
            deadline = time.monotonic() + 4
            while time.monotonic() < deadline:
                if h.read(independent['id'])['terminalAt'] is not None:
                    break
                time.sleep(.05)
            else:
                raise AssertionError('Expiry stalled behind a locked unrelated reservation')
            assert h.read(blocked['id'])['terminalAt'] is None
        finally:
            lock.stdin.write('ROLLBACK;\n')
            lock.stdin.flush()
            h.ctl('workers', {'enabled': False})
    h.ctl('tick', {'worker':'expiry'}, 'POST')
    h.check_stock(5, 0)
    h.check_stock(3, 0, 'B')

    yield 'PR12'
    for point, accepted in [('P0_BEFORE_COMMIT', False), ('P0_AFTER_COMMIT', True)]:
        h.reset()
        key, original_correlation = uid(), uid()
        h.ctl('fault', {'point':point,'mode':'CRASH','aggregateId':None})
        try:
            h.create(key=key,correlation=original_correlation)
        except (http.client.RemoteDisconnected, ConnectionResetError):
            pass
        else:
            raise AssertionError('fault returned HTTP instead of exiting')
        assert h.process.wait(10) == 97
        h.start()
        assert h.ctl('fault', method='GET') == {'point':point,'hit':True}
        h.check_stock(5, int(accepted))
        h.check_invariants()
        assert h.sql('SELECT count(*) FROM reservation') == str(int(accepted))
        other_correlation = uid()
        r, hdr = h.create(key=key,correlation=other_correlation)
        assert hdr['X-Correlation-Id'] == (original_correlation if accepted else other_correlation)
        assert h.read(r['id']) == r
        h.check_stock(5, 1)
    h.reset()
    r, _ = h.create()
    event = uid()
    h.ctl('fault', {'point':'P0_AFTER_COMMIT','mode':'DROP_RESPONSE','aggregateId':r['id']})
    try:
        h.collect(r, event_id=event)
    except (http.client.RemoteDisconnected, ConnectionResetError):
        pass
    else:
        raise AssertionError('DROP_RESPONSE returned HTTP')
    assert h.process.poll() is None and h.ctl('fault', method='GET')['hit']
    assert h.collect(r, event_id=event)['status'] == 'COLLECTED'
    h.check_stock(4, 0)
    assert h.sql('SELECT count(*) FROM processed_event') == '1'
    h.check_invariants()
    h.reset()
    r, _ = h.create()
    h.ctl('clock', {'now': EXPIRES})
    h.ctl('fault', {'point':'P0_BEFORE_COMMIT','mode':'CRASH','aggregateId':r['id']})
    try:
        h.ctl('tick', {'worker':'expiry'}, 'POST')
    except (http.client.RemoteDisconnected, ConnectionResetError):
        pass
    else:
        raise AssertionError('expiry fault returned HTTP instead of exiting')
    assert h.process.wait(10) == 97
    h.start()
    assert h.read(r['id'])['terminalAt'] is None
    h.check_stock(5, 1)
    h.check_invariants()
    assert h.ctl('tick', {'worker':'expiry'}, 'POST')['attempted'] == 1
    assert h.ctl('tick', {'worker':'expiry'}, 'POST')['attempted'] == 0
    assert h.read(r['id'])['terminalAt'] == EXPIRES
    h.check_stock(5, 0)

    yield 'CR-01'
    old, _ = h.create()
    h.process.terminate()
    h.process.wait(10)
    h.env['TtlSeconds'] = '2700'
    h.start()
    new, _ = h.create()
    assert old['expiresAt'] == EXPIRES
    assert new['expiresAt'] == '2030-01-01T00:45:00.000Z'
    h.ctl('clock', {'now': EXPIRES})
    assert h.read(old['id'])['status'] == 'EXPIRED'
    assert h.read(new['id'])['status'] == 'CONFIRMED'
    h.ctl('tick', {'worker':'expiry'}, 'POST')
    h.check_stock(5, 1)
    h.ctl('clock', {'now': '2030-01-01T00:44:59.999Z'})
    assert h.read(new['id'])['status'] == 'CONFIRMED'
    h.ctl('clock', {'now': new['expiresAt']})
    assert h.collect(new, 409)['code'] == 'RESERVATION_EXPIRED'
    h.ctl('tick', {'worker':'expiry'}, 'POST')
    h.check_stock(5, 0)


if __name__ == '__main__':
    missing = [name for name in ('PHARMACY_DISPOSABLE', 'PHARMACY_DB', 'PHARMACY_PSQL_DSN')
               if not os.environ.get(name)]
    if shutil.which('psql') is None:
        missing.append('psql executable')
    if missing:
        raise SystemExit('Missing prerequisites: ' + ', '.join(missing))
    h = Harness()
    try:
        runner = cases(h)
        name = next(runner, None)
        while name is not None:
            h.reset()
            print('RUN', name, flush=True)
            name = next(runner, None)
            h.check_invariants()
        print('Completed PR01–PR12 and CR-01 against disposable PostgreSQL')
    finally:
        h.close()
