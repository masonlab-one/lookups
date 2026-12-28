import 'package:masonlab_lookups/src/lookup_catalogue.dart';
import 'package:masonlab_lookups/src/lookup_request.dart';

/// Sends a [LookupRequest] and returns the catalogue, or null when the server answered `304 Not Modified`. Throws on
/// any other failure, such as a `LookupRequestException`.
///
/// `masonlab_lookups_http` and `masonlab_lookups_dio` give one for `package:http` and for Dio, with your client's
/// authentication; write your own for anything else.
typedef LookupTransport = Future<LookupCatalogue?> Function(LookupRequest request);
