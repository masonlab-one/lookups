import 'package:masonlab_lookups/masonlab_lookups.dart';
import 'package:test/test.dart';

import 'fake_transport.dart';

void main() {
  late FakeTransport transport;
  late LookupClient lookups;

  setUp(() {
    transport = FakeTransport();
    lookups = LookupClient('/api/lookups', transport: transport.call);
  });

  test('loads the catalogue and reads entries, labels and options', () async {
    transport.replies.add(
      catalogue('"v1"', {
        'priority': ['Low', 'Normal'],
      }),
    );

    await lookups.load();

    expect(lookups.loaded, isTrue);
    expect(lookups.eTag, '"v1"');
    expect(lookups.keys, ['priority']);
    expect(lookups.label('priority', 1), 'Normal');
    expect(lookups.options('priority').first, const LookupOption(value: '0', label: 'Low'));
    expect(lookups.enumOptions('priority').map((option) => option.value), ['low', 'normal']);
    expect(lookups.entries('unknown'), isEmpty);
    expect(transport.requests.single.eTag, isNull);
  });

  test('revalidates with the ETag held and keeps the sets on 304', () async {
    transport.replies.addAll([
      catalogue('"v1"', {
        'priority': ['Low'],
      }),
      null,
    ]);

    await lookups.load();
    await lookups.load();

    expect(transport.requests.map((request) => request.eTag), [null, '"v1"']);
    expect(lookups.label('priority', 0), 'Low');
  });

  test('a new catalogue replaces the sets and the ETag', () async {
    transport.replies.addAll([
      catalogue('"v1"', {
        'priority': ['Low'],
      }),
      catalogue('"v2"', {
        'status': ['Open'],
      }),
    ]);

    await lookups.load();
    await lookups.load();

    expect(lookups.eTag, '"v2"');
    expect(lookups.keys, ['status']);
    expect(lookups.entries('priority'), isEmpty);
  });

  test('callers at the same time share one request', () async {
    transport.hold = true;

    final first = lookups.load();
    final second = lookups.load();
    transport.complete(
      0,
      catalogue('"v1"', {
        'priority': ['Low'],
      }),
    );
    await Future.wait([first, second]);

    expect(transport.requests, hasLength(1));
  });

  test('a failure is kept, never thrown, and the sets held stay in use', () async {
    transport.replies.addAll([
      catalogue('"v1"', {
        'priority': ['Low'],
      }),
      const LookupRequestException(500, '/api/lookups'),
      null,
    ]);

    await lookups.load();
    await lookups.load();
    expect(lookups.error, isA<LookupRequestException>().having((error) => error.status, 'status', 500));
    expect(lookups.label('priority', 0), 'Low');

    await lookups.load();
    expect(lookups.error, isNull);
  });

  test('tells listeners and the changes stream after every load', () async {
    transport.replies.addAll([
      catalogue('"v1"', {
        'priority': ['Low'],
      }),
      null,
    ]);
    var calls = 0;
    final unsubscribe = lookups.subscribe(() => calls++);
    final events = <void>[];
    final subscription = lookups.changes.listen(events.add);

    await lookups.load();
    unsubscribe();
    await lookups.load();
    await subscription.cancel();
    await lookups.dispose();

    expect(calls, 1);
    expect(events, hasLength(2));
  });
}
