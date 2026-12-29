import 'package:masonlab_lookups/src/lookup_entry.dart';

/// Whether the server kept [entry] only for labels: an enum member marked `"retired": "true"`.
bool isRetiredLookup(LookupEntry entry) => entry.attributes?['retired'] == 'true';
