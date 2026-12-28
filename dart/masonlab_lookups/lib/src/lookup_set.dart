import 'package:masonlab_lookups/src/lookup_entry.dart';

/// A named lookup set: the choices of one dropdown, filter or badge, in display order.
final class LookupSet {
  /// A set named [key] with its [entries].
  const LookupSet({required this.key, required this.entries});

  /// Reads a set from the JSON the server sends: `{ "key", "entries": [...] }`.
  ///
  /// Throws a [FormatException] when the shape is wrong.
  factory LookupSet.fromJson(Object? json) => switch (json) {
    {'key': final String key, 'entries': final List<Object?> entries} => LookupSet(
      key: key,
      entries: List.unmodifiable(entries.map(LookupEntry.fromJson)),
    ),
    _ => throw FormatException('A lookup set must be a JSON object with "key" and "entries".', json),
  };

  /// The set's key.
  final String key;

  /// The entries, in display order.
  final List<LookupEntry> entries;
}
