// An example prints its results.
// ignore_for_file: avoid_print

import 'package:dio/dio.dart';
import 'package:masonlab_lookups_dio/masonlab_lookups_dio.dart';

Future<void> main() async {
  final dio = Dio(BaseOptions(baseUrl: 'https://api.example.com/api'));
  final lookups = LookupClient('/lookups', transport: dioLookupTransport(dio));

  await lookups.load();
  if (lookups.error != null) {
    print('Lookups could not load: ${lookups.error}');
    return;
  }

  print(lookups.label('priority', 5));
}
