import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:masonlab_lookups_dio/masonlab_lookups_dio.dart';
import 'package:test/test.dart';

/// Answers every request with [answer] and records what was sent.
final class FakeAdapter implements HttpClientAdapter {
  FakeAdapter(this.answer);

  final ResponseBody Function(RequestOptions options) answer;
  final List<RequestOptions> requests = [];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<Uint8List>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    requests.add(options);
    return answer(options);
  }

  @override
  void close({bool force = false}) {}
}

ResponseBody json(String body, int status) => ResponseBody.fromBytes(
  utf8.encode(body),
  status,
  headers: {
    Headers.contentTypeHeader: ['application/json; charset=utf-8'],
  },
);

void main() {
  const body = '{"eTag":"\\"v1\\"","sets":[{"key":"city","entries":[{"value":"1","name":"LHE","label":"Lahore"}]}]}';

  Dio dioWith(FakeAdapter adapter) =>
      Dio(BaseOptions(baseUrl: 'https://api.example.com/api'))..httpClientAdapter = adapter;

  test('a 200 is the catalogue; a relative URL resolves against the base URL', () async {
    final adapter = FakeAdapter((_) => json(body, 200));

    final catalogue = await dioLookupTransport(dioWith(adapter))(const LookupRequest(url: '/lookups'));

    expect(catalogue!.sets.single.entries.single.name, 'LHE');
    expect(adapter.requests.single.uri.toString(), 'https://api.example.com/api/lookups');
    expect(adapter.requests.single.headers['Accept'], 'application/json');
    expect(adapter.requests.single.headers.containsKey('If-None-Match'), isFalse);
  });

  test('sends the ETag held and reads 304 as unchanged, not as an error', () async {
    final adapter = FakeAdapter((_) => ResponseBody.fromString('', 304));

    final catalogue = await dioLookupTransport(dioWith(adapter))(const LookupRequest(url: '/lookups', eTag: '"v1"'));

    expect(catalogue, isNull);
    expect(adapter.requests.single.headers['If-None-Match'], '"v1"');
  });

  test('any other status is a LookupRequestException', () async {
    final adapter = FakeAdapter((_) => json('{"title":"Forbidden"}', 403));

    await expectLater(
      dioLookupTransport(dioWith(adapter))(const LookupRequest(url: '/lookups')),
      throwsA(isA<LookupRequestException>().having((error) => error.status, 'status', 403)),
    );
  });

  test('requests pass through the interceptors, so authentication applies', () async {
    final adapter = FakeAdapter((_) => json(body, 200));
    final dio = dioWith(adapter)
      ..interceptors.add(
        InterceptorsWrapper(
          onRequest: (options, handler) {
            options.headers['Authorization'] = 'Bearer token';
            handler.next(options);
          },
        ),
      );

    await dioLookupTransport(dio)(const LookupRequest(url: '/lookups'));

    expect(adapter.requests.single.headers['Authorization'], 'Bearer token');
  });

  test('a connection failure reaches the client as the DioException', () async {
    final adapter = FakeAdapter(
      (options) => throw DioException.connectionError(requestOptions: options, reason: 'offline'),
    );
    final lookups = LookupClient('/lookups', transport: dioLookupTransport(dioWith(adapter)));

    await lookups.load();

    expect(lookups.error, isA<DioException>());
    expect(lookups.loaded, isFalse);
  });
}
