"""Offline structural checks for the specification and the used JSON Schema subset."""
from pathlib import Path
import hashlib
import datetime
import json
import re
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
OPENAPI = json.loads((ROOT / 'contracts/openapi.yaml').read_text())
EVENTS = json.loads((ROOT / 'contracts/events.schema.json').read_text())


def resolve(document, pointer):
    assert pointer.startswith('#/'), pointer
    target = document
    for token in pointer[2:].split('/'):
        target = target[token.replace('~1', '/').replace('~0', '~')]
    return target


def validate(value, schema, doc):
    """Validate constructs used by this package, with strict Python JSON types."""
    if '$ref' in schema:
        validate(value, resolve(doc, schema['$ref']), doc)
    if 'const' in schema:
        assert type(value) is type(schema['const']) and value == schema['const'], (value, schema)
    if 'enum' in schema:
        assert value in schema['enum'], (value, schema)
    kind = schema.get('type')
    types = {'object': dict, 'array': list, 'integer': int, 'string': str, 'null': type(None)}
    if kind:
        integral_float = kind == 'integer' and type(value) is float and value.is_integer()
        assert type(value) is types[kind] or integral_float, (value, schema)
    if schema.get('format') == 'date-time':
        datetime.datetime.fromisoformat(value)
    if 'pattern' in schema:
        assert re.fullmatch(schema['pattern'], value), (value, schema)
    if 'minimum' in schema:
        assert schema['minimum'] <= value <= schema['maximum'], (value, schema)
    if 'items' in schema:
        assert schema['minItems'] <= len(value) <= schema['maxItems']
        for item in value:
            validate(item, schema['items'], doc)
    if 'properties' in schema:
        fields = schema['properties']
        assert set(schema.get('required', [])) <= value.keys(), (value, schema)
        if schema.get('additionalProperties') is False:
            assert value.keys() <= fields.keys(), (value, schema)
        for name in fields.keys() & value.keys():
            validate(value[name], fields[name], doc)
    for option in schema.get('allOf', []):
        validate(value, option, doc)
    for combinator in ('oneOf', 'anyOf'):
        if combinator not in schema:
            continue
        matches = 0
        for option in schema[combinator]:
            try:
                validate(value, option, doc)
            except AssertionError:
                continue
            matches += 1
        assert matches == 1 if combinator == 'oneOf' else matches > 0, (value, schema)


def references(element, doc):
    if isinstance(element, dict):
        if '$ref' in element:
            resolve(doc, element['$ref'])
        for value in element.values():
            references(value, doc)
    if isinstance(element, list):
        for value in element:
            references(value, doc)


def bpmn(path):
    root = ET.parse(path).getroot()
    ns = dict(b='http://www.omg.org/spec/BPMN/20100524/MODEL',
              di='http://www.omg.org/spec/BPMN/20100524/DI',
              dc='http://www.omg.org/spec/DD/20100524/DC',
              d='http://www.omg.org/spec/DD/20100524/DI')
    tail = lambda node: node.tag.rsplit('}', 1)[-1]
    by_id = {}
    for node in root.iter():
        id_ = node.get('id')
        if id_:
            assert id_ not in by_id
            by_id[id_] = node

    for collaboration in root.findall('b:collaboration', ns):
        participants = {p.get('id'): p.get('processRef') for p in collaboration.findall('b:participant', ns)}
        def pool(id_):
            if id_ in participants:
                return id_
            matches = [p for p, process in participants.items() if process and by_id[id_] in list(by_id[process])]
            assert len(matches) == 1, id_
            return matches[0]
        for flow in collaboration.findall('b:messageFlow', ns):
            assert pool(flow.get('sourceRef')) != pool(flow.get('targetRef'))
        plane = root.find('.//di:BPMNPlane', ns)
        assert plane is not None and plane.get('bpmnElement') == collaboration.get('id')

    shapes = {x.get('bpmnElement'): x for x in root.findall('.//di:BPMNShape', ns)}
    edges = {x.get('bpmnElement'): x for x in root.findall('.//di:BPMNEdge', ns)}
    for process in root.findall('b:process', ns):
        flows = {f.get('id'): f for f in process.findall('b:sequenceFlow', ns)}
        nodes = {n.get('id'): n for n in process if tail(n) != 'laneSet' and tail(n) != 'sequenceFlow'}
        membership = [r.text for r in process.findall('b:laneSet/b:lane/b:flowNodeRef', ns)]
        assert sorted(membership) == sorted(nodes)
        for flow_id, flow in flows.items():
            src, dest = flow.get('sourceRef'), flow.get('targetRef')
            assert src in nodes and dest in nodes
            assert flow_id in [x.text for x in nodes[src].findall('b:outgoing', ns)]
            assert flow_id in [x.text for x in nodes[dest].findall('b:incoming', ns)]
        for node in nodes.values():
            if tail(node) == 'eventBasedGateway':
                after = [nodes[flows[x.text].get('targetRef')] for x in node.findall('b:outgoing', ns)]
                assert len(after) >= 2 and all(tail(x) in ('receiveTask', 'intermediateCatchEvent') for x in after)
            if tail(node) == 'boundaryEvent':
                assert tail(nodes[node.get('attachedToRef')]) in ('receiveTask', 'serviceTask', 'userTask')
            assert node.get('id') in shapes
    for id_, shape in shapes.items():
        bounds = shape.find('dc:Bounds', ns)
        assert id_ in by_id and float(bounds.get('width')) > 0 and float(bounds.get('height')) > 0
    assert set(edges) == {id_ for id_, node in by_id.items() if tail(node) in ('messageFlow','sequenceFlow')}
    for edge in edges.values():
        assert len(edge.findall('d:waypoint', ns)) >= 2
    ET.parse(path.with_suffix('.svg'))


def main():
    assert hashlib.sha256((ROOT / 'IMPLEMENTATION_PLAN.md').read_bytes()).hexdigest() ==         'e714e0ed1b4cdf116937c4481a963a5dc42ebdb42875bb31e8f366388f803a69'
    for manifest in ROOT.glob('evidence/independent/*/SHA256SUMS'):
        filenames = set()
        for line in manifest.read_text().splitlines():
            digest, name = line.split('  ', 1)
            target = manifest.parent / 'input' / name
            filenames.add(target.resolve())
            assert hashlib.sha256(target.read_bytes()).hexdigest() == digest, target
        assert filenames == {x.resolve() for x in (manifest.parent / 'input').rglob('*') if x.is_file()}
    print('PASS plan digest and frozen inputs')

    assert OPENAPI['openapi'] == '3.1.0'
    assert set(OPENAPI['components']['securitySchemes']) == {'DemoBearer'}
    references(OPENAPI, OPENAPI)
    references(EVENTS, EVENTS)
    for schema in OPENAPI['components']['schemas'].values():
        for example in schema.get('examples', []):
            validate(example, schema, OPENAPI)
    operations = []
    for route, methods in OPENAPI['paths'].items():
        for op in methods.values():
            operations.append(op['operationId'])
            actual = {p['name'] for p in op['parameters'] if p['in'] == 'path' and p['required']}
            assert actual == set(re.findall(r'\{(.*?)\}', route))
            for status, response in op['responses'].items():
                assert 'X-Correlation-Id' in response['headers'] and 'Cache-Control' in response['headers']
                assert len(response['content']) == 1 and status.isdigit()
    assert len(operations) == len(set(operations)) == 5
    for message in EVENTS['$defs'].values():
        assert message['properties']['schemaVersion']['const'] == 1
        assert {'eventId','aggregateVersion','occurredAt','correlationId'} <= set(message['required'])
    collection = json.loads((ROOT/'postman/p0.collection.json').read_text())
    postman_env = json.loads((ROOT/'postman/local.environment.json').read_text())
    for entry in postman_env['values']:
        if entry['key'].endswith('Token'):
            assert entry['value'] == ''
    for item in collection['item']:
        req = item['request']
        url = req['url']
        if url.startswith('{{testUrl}}'):
            continue
        path = url.removeprefix('{{baseUrl}}').split('?')[0].replace('{{id}}', '{id}')
        if path.startswith('/pharmacies/'):
            path = '/pharmacies/{id}/availability'
        op = OPENAPI['paths'][path][req['method'].lower()]
        if 'body' in req:
            validate(json.loads(req['body']['raw']), op['requestBody']['content']['application/json']['schema'], OPENAPI)
    print('PASS OpenAPI 3.1 structure, local refs, examples, event v1 shape and Postman request mapping')

    use_ids = re.findall(r'^## (PR\d{2})\b', (ROOT/'requirements/use-cases.md').read_text(), re.M)
    assert use_ids == [f'PR{i:02d}' for i in range(1,13)]
    rt = (ROOT/'requirements/traceability.md').read_text()
    req = (ROOT/'requirements/requirements.md').read_text()
    ids = lambda document: re.findall(r'^\| (R\d\d) \|', document, re.M)
    assert len(ids(req)) == len(set(ids(req))) and ids(req) == ids(rt)
    assert set(re.findall(r'\bPR\d\d\b', rt)) == set(use_ids)
    for op in operations:
        assert op in rt
    for filename in ('as-is','to-be'):
        bpmn(ROOT/'models/bpmn'/f'{filename}.bpmn')
    for path in ROOT.rglob('*.md'):
        if path.name == 'IMPLEMENTATION_PLAN.md' or 'bin' in path.parts or 'obj' in path.parts:
            continue
        for target in re.findall(r'\]\(([^ )]+)\)', path.read_text()):
            if ':' not in target and not target.startswith('#'):
                assert (path.parent / target.split('#')[0]).exists(), (path, target)
    print('PASS RTM, local links, BPMN scope, lane membership, flow references, DI and SVG')


if __name__ == '__main__':
    main()
