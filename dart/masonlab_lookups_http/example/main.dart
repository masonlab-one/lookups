// An example prints its results.
// ignore_for_file: avoid_print

import 'package:masonlab_lookups_http/masonlab_lookups_http.dart';

Future<void> main() async {
  final lookups = LookupClient('https://api.example.com/api/lookups', transport: httpLookupTransport());

  await lookups.load();
  if (lookups.error != null) {
    print('Lookups could not load: ${lookups.error}');
    return;
  }

  print(lookups.label('priority', 5));
}
