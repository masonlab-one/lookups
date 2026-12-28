import 'package:masonlab_lookups/masonlab_lookups.dart';
import 'package:test/test.dart';

enum Priority { low, normal }

void main() {
  const entries = [
    LookupEntry(value: '0', name: 'low', label: 'Low'),
    LookupEntry(value: '5', name: 'normal', label: 'Normal'),
  ];

  test('matches by value, by name, and an enum by its name', () {
    expect(lookupLabel(entries, 5), 'Normal');
    expect(lookupLabel(entries, '0'), 'Low');
    expect(lookupLabel(entries, 'normal'), 'Normal');
    expect(lookupLabel(entries, Priority.low), 'Low');
  });

  test('an unknown value shows the fallback, or else itself; null shows the fallback or nothing', () {
    expect(lookupLabel(entries, 99), '99');
    expect(lookupLabel(entries, 99, fallback: 'Unknown'), 'Unknown');
    expect(lookupLabel(entries, null), '');
    expect(lookupLabel(entries, null, fallback: '-'), '-');
  });

  test('options bind the value, or the name', () {
    expect(lookupOptions(entries), const [
      LookupOption(value: '0', label: 'Low'),
      LookupOption(value: '5', label: 'Normal'),
    ]);
    expect(lookupOptions(entries, by: LookupOptionValue.name).map((option) => option.value), ['low', 'normal']);
  });

  test('retired entries still give their label but are left out of the options', () {
    const withRetired = [
      ...entries,
      LookupEntry(value: '9', name: 'critical', label: 'Critical', attributes: {'retired': 'true'}),
    ];

    expect(lookupLabel(withRetired, 9), 'Critical');
    expect(lookupOptions(withRetired).map((option) => option.value), ['0', '5']);
    expect(lookupOptions(withRetired, by: LookupOptionValue.name).map((option) => option.value), ['low', 'normal']);
    expect(isRetiredLookup(withRetired[2]), isTrue);
    expect(
      isRetiredLookup(const LookupEntry(value: '2', name: 'two', label: 'Two', attributes: {'retired': 'false'})),
      isFalse,
    );
  });
}
