import 'dart:convert';

import 'package:http/http.dart' as http;
import 'package:masonlab_lookups/masonlab_lookups.dart';

/// A [LookupTransport] over `package:http`: sends `If-None-Match`, returns null on `304`, the decoded catalogue on a
/// 2xx, and throws a [LookupRequestException] on any other status. Network failures are rethrown as they come.
///
/// Pass [client] to go through one that adds authentication or retries; a new `http.Client` is used otherwise.
/// [headers] are sent with every request, such as an API version; `Accept` and `If-None-Match` are set here.
LookupTransport httpLookupTransport({http.Client? client, Map<String, String> headers = const {}}) {
  final sender = client ?? http.Client();
  return (request) async {
    final response = await sender.get(
      Uri.parse(request.url),
      headers: {...headers, 'Accept': 'application/json', 'If-None-Match': ?request.eTag},
    );
    if (response.statusCode == 304) {
      return null;
    }

    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw LookupRequestException(response.statusCode, request.url);
    }

    return LookupCatalogue.fromJson(jsonDecode(utf8.decode(response.bodyBytes)));
  };
}
