import 'package:masonlab_lookups/src/lookup_entry.dart';

/// The label for [value], matched by an entry's value or name. An unknown value shows [fallback], or else the value
/// itself, never a blank cell; null shows [fallback] or an empty string.
///
/// ```dart
/// lookupLabel(entries, 5); // "Normal"
/// lookupLabel(entries, 'Normal'); // "Normal"
/// lookupLabel(entries, 99); // "99"
/// ```
String lookupLabel(List<LookupEntry> entries, Object? value, {String? fallback}) {
  if (value == null) {
    return fallback ?? '';
  }

  final text = value is Enum ? value.name : '$value';
  for (final entry in entries) {
    if (entry.value == text || entry.name == text) {
      return entry.label;
    }
  }

  return fallback ?? text;
}
