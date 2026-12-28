import 'package:masonlab_lookups/src/lookup_set.dart';

/// Lookup sets under one ETag, as the server sends them.
final class LookupCatalogue {
  /// A catalogue of [sets] under [eTag].
  const LookupCatalogue({required this.eTag, required this.sets});

  /// Reads a catalogue from the decoded JSON body: `{ "eTag", "sets": [...] }`.
  ///
  /// Throws a [FormatException] when the shape is wrong.
  factory LookupCatalogue.fromJson(Object? json) => switch (json) {
    {'eTag': final String eTag, 'sets': final List<Object?> sets} => LookupCatalogue(
      eTag: eTag,
      sets: List.unmodifiable(sets.map(LookupSet.fromJson)),
    ),
    _ => throw FormatException('A lookup catalogue must be a JSON object with "eTag" and "sets".', json),
  };

  /// The version of the sets, sent back as `If-None-Match`.
  final String eTag;

  /// The sets.
  final List<LookupSet> sets;
}
