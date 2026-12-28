import 'package:masonlab_lookups/masonlab_lookups.dart';
import 'package:test/test.dart';

import 'fake_transport.dart';

void main() {
  late FakeTransport transport;
  late ScopedLookupClient teams;

  setUp(() {
    transport = FakeTransport();
    teams = ScopedLookupClient('/api/organization-lookups/', scope: 'org-1', transport: transport.call);
  });

  test('fetches the missing sets in one request, keys sorted and encoded', () async {
    transport.replies.add(
      catalogue('"s"', {
        'team': ['Sales'],
        'ledger': ['Main'],
      }),
    );

    await teams.load(['team', 'ledger', 'team']);
    await teams.load(['ledger']);

    expect(transport.requests.single.url, '/api/organization-lookups/ledger,team');
    expect(transport.requests.single.eTag, isNull);
    expect(teams.label('team', 0), 'Sales');
    expect(teams.options('ledger').single.label, 'Main');
    expect(teams.enumOptions('team').single.value, 'sales');
  });

  test('outside a scope it asks for nothing', () async {
    teams.reset(null);

    await teams.load(['team']);

    expect(transport.requests, isEmpty);
    expect(teams.entries('team'), isEmpty);
  });

  test('callers asking for the same sets in another order share one request', () async {
    transport.hold = true;

    final first = teams.load(['team', 'ledger']);
    final second = teams.load(['ledger', 'team']);
    transport.complete(
      0,
      catalogue('"s"', {
        'team': ['Sales'],
        'ledger': ['Main'],
      }),
    );
    await Future.wait([first, second]);

    expect(transport.requests, hasLength(1));
  });

  test('an answer for a scope the session has left is ignored', () async {
    transport.hold = true;

    final late = teams.load(['team']);
    teams.reset('org-2');
    transport.complete(
      0,
      catalogue('"s"', {
        'team': ['Other organization'],
      }),
    );
    await late;

    expect(teams.scope, 'org-2');
    expect(teams.entries('team'), isEmpty);
  });

  test('a failure for a scope the session has left is ignored too', () async {
    transport.replies.add(const LookupRequestException(403, '/x'));
    final calls = <String?>[];
    teams.subscribe(() => calls.add(teams.scope));

    final failing = teams.load(['team']);
    teams.reset('org-2');
    await failing;

    expect(teams.error, isNull);
    expect(calls, ['org-2']);
  });

  test('forget drops sets so the next load fetches them again', () async {
    transport.replies.addAll([
      catalogue('"s"', {
        'team': ['Sales'],
      }),
      catalogue('"s2"', {
        'team': ['Sales', 'Support'],
      }),
    ]);

    await teams.load(['team']);
    teams.forget(['team']);
    expect(teams.entries('team'), isEmpty);
    await teams.load(['team']);

    expect(teams.entries('team'), hasLength(2));
  });

  test('a failure is kept in error', () async {
    transport.replies.add(const LookupRequestException(500, '/x'));

    await teams.load(['team']);

    expect(teams.error, isA<LookupRequestException>());
  });
}
