/// Lookup sets for Dart and Flutter: a [LookupClient] that holds the shared catalogue and revalidates it by ETag, a
/// [ScopedLookupClient] for per-tenant sets, and the labels and dropdown options read from them.
///
/// Send requests with `masonlab_lookups_http`, `masonlab_lookups_dio`, or a [LookupTransport] of your own.
library;

export 'src/is_retired_lookup.dart';
export 'src/lookup_catalogue.dart';
export 'src/lookup_client.dart';
export 'src/lookup_entry.dart';
export 'src/lookup_label.dart';
export 'src/lookup_option.dart';
export 'src/lookup_option_value.dart';
export 'src/lookup_options.dart';
export 'src/lookup_request.dart';
export 'src/lookup_request_exception.dart';
export 'src/lookup_set.dart';
export 'src/lookup_transport.dart';
export 'src/scoped_lookup_client.dart';
