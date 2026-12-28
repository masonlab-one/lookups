import 'package:dio/dio.dart';
import 'package:masonlab_lookups/masonlab_lookups.dart';

/// A [LookupTransport] over [dio]: sends `If-None-Match`, returns null on `304`, the catalogue on a 2xx, and throws a
/// [LookupRequestException] on any other status. A relative URL resolves against `dio.options.baseUrl`, and the
/// request passes through every interceptor, so authentication and logging apply. Network failures are rethrown as
/// the `DioException` Dio raised.
LookupTransport dioLookupTransport(Dio dio) => (request) async {
  final response = await dio.get<Object?>(
    request.url,
    options: Options(
      headers: {'Accept': 'application/json', 'If-None-Match': ?request.eTag},
      responseType: ResponseType.json,
      // Every status comes back here, so 304 is not an error and other statuses carry the URL that was asked.
      validateStatus: (_) => true,
    ),
  );
  final status = response.statusCode ?? 0;
  if (status == 304) {
    return null;
  }

  if (status < 200 || status >= 300) {
    throw LookupRequestException(status, request.url);
  }

  return LookupCatalogue.fromJson(response.data);
};
