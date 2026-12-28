import 'dart:convert';

import 'package:http/http.dart' as http;
import 'package:http/testing.dart';
import 'package:masonlab_lookups_http/masonlab_lookups_http.dart';
import 'package:test/test.dart';

void main() {
  const body = '{"eTag":"\\"v1\\"","sets":[{"key":"city","entries":[{"value":"1","name":"LHE","label":"لاہور"}]}]}';

  test('a 200 is the catalogue, read as UTF-8 whatever the content type says', () async {
    final seen = <http.Request>[];
    final transport = httpLookupTransport(
      client: MockClient((request) async {
        seen.add(request);
        return http.Response.bytes(utf8.encode(body), 200, headers: {'content-type': 'application/json'});
      }),
      headers: {'X-Api-Version': '2'},
    );

    final catalogue = await transport(const LookupRequest(url: 'https://api.example.com/api/lookups'));

    expect(catalogue!.eTag, '"v1"');
    expect(catalogue.sets.single.entries.single.label, 'لاہور');
    expect(seen.single.method, 'GET');
    expect(seen.single.headers['Accept'], 'application/json');
    expect(seen.single.headers['X-Api-Version'], '2');
    expect(seen.single.headers.containsKey('If-None-Match'), isFalse);
  });

  test('sends the ETag held and reads 304 as unchanged', () async {
    String? sent;
    final transport = httpLookupTransport(
      client: MockClient((request) async {
        sent = request.headers['If-None-Match'];
        return http.Response('', 304);
      }),
    );

    final catalogue = await transport(const LookupRequest(url: 'https://api.example.com/api/lookups', eTag: '"v1"'));

    expect(catalogue, isNull);
    expect(sent, '"v1"');
  });

  test('any other status is a LookupRequestException with the status and URL', () async {
    final transport = httpLookupTransport(client: MockClient((_) async => http.Response('', 401)));

    await expectLater(
      transport(const LookupRequest(url: 'https://api.example.com/api/lookups')),
      throwsA(
        isA<LookupRequestException>()
            .having((error) => error.status, 'status', 401)
            .having((error) => error.url, 'url', 'https://api.example.com/api/lookups'),
      ),
    );
  });

  test('works end to end with a LookupClient', () async {
    var calls = 0;
    final lookups = LookupClient(
      'https://api.example.com/api/lookups',
      transport: httpLookupTransport(
        client: MockClient((request) async {
          calls++;
          return request.headers['If-None-Match'] == '"v1"'
              ? http.Response('', 304)
              : http.Response.bytes(utf8.encode(body), 200);
        }),
      ),
    );

    await lookups.load();
    await lookups.load();

    expect(calls, 2);
    expect(lookups.label('city', 'LHE'), 'لاہور');
    expect(lookups.error, isNull);
  });
}
