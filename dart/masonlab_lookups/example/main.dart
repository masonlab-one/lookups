// An example prints its results.
// ignore_for_file: avoid_print

import 'package:masonlab_lookups/masonlab_lookups.dart';

/// A transport that answers from memory, standing in for `httpLookupTransport` or `dioLookupTransport`.
Future<LookupCatalogue?> inMemory(LookupRequest request) async => request.eTag == '"v1"'
    ? null
    : const LookupCatalogue(
        eTag: '"v1"',
        sets: [
          LookupSet(
            key: 'priority',
            entries: [
              LookupEntry(value: '0', name: 'Low', label: 'Low'),
              LookupEntry(value: '5', name: 'Normal', label: 'Normal'),
            ],
          ),
        ],
      );

Future<void> main() async {
  final lookups = LookupClient('/api/lookups', transport: inMemory);
  lookups.subscribe(() => print('lookups changed, version ${lookups.eTag}'));

  await lookups.load();
  print(lookups.label('priority', 5)); // Normal
  print(lookups.options('priority').map((option) => option.label).join(', ')); // Low, Normal

  await lookups.load(); // 304: the sets stay, the listener still hears it
}
