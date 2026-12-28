import 'dart:convert';

import 'package:masonlab_lookups/masonlab_lookups.dart';
import 'package:test/test.dart';

void main() {
  const body = '''
{
  "eTag": "\\"abc\\"",
  "sets": [
    { "key": "priority", "entries": [
      { "value": "0", "name": "Low", "label": "Low" },
      { "value": "5", "name": "Normal", "label": "Normal", "attributes": { "colour": "blue" } }
    ] }
  ]
}''';

  test('reads the catalogue the server sends', () {
    final catalogue = LookupCatalogue.fromJson(jsonDecode(body));

    expect(catalogue.eTag, '"abc"');
    expect(catalogue.sets.single.key, 'priority');
    expect(catalogue.sets.single.entries, [
      const LookupEntry(value: '0', name: 'Low', label: 'Low'),
      const LookupEntry(value: '5', name: 'Normal', label: 'Normal', attributes: {'colour': 'blue'}),
    ]);
  });

  test('an entry writes back the JSON it was read from', () {
    final entry = LookupEntry.fromJson(jsonDecode('{"value":"5","name":"Normal","label":"Normal"}'));

    expect(entry.toJson(), {'value': '5', 'name': 'Normal', 'label': 'Normal'});
  });

  test('entries are equal by value, name, label and attributes', () {
    const a = LookupEntry(value: '1', name: 'A', label: 'A', attributes: {'x': '1', 'y': '2'});
    const b = LookupEntry(value: '1', name: 'A', label: 'A', attributes: {'y': '2', 'x': '1'});
    const c = LookupEntry(value: '1', name: 'A', label: 'A');

    expect(a, b);
    expect(a.hashCode, b.hashCode);
    expect(a, isNot(c));
  });

  test('a body of another shape is a FormatException', () {
    expect(() => LookupCatalogue.fromJson({'sets': <Object?>[]}), throwsFormatException);
    expect(() => LookupCatalogue.fromJson(<Object?>[]), throwsFormatException);
    expect(
      () => LookupSet.fromJson({
        'key': 'k',
        'entries': [
          {'value': 1, 'name': 'A', 'label': 'A'},
        ],
      }),
      throwsFormatException,
    );
    expect(
      () => LookupEntry.fromJson({
        'value': '1',
        'name': 'A',
        'label': 'A',
        'attributes': {'x': 1},
      }),
      throwsFormatException,
    );
  });
}
