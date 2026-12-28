/// One choice in a lookup set. Branch on [name], never on [label], which may be reworded. [attributes] carries
/// per-entry facets (a colour, a group), and is null when the entry has none.
final class LookupEntry {
  /// An entry with its [value], [name], [label] and optional [attributes].
  const LookupEntry({required this.value, required this.name, required this.label, this.attributes});

  /// Reads an entry from the JSON the server sends: `{ "value", "name", "label", "attributes"? }`.
  ///
  /// Throws a [FormatException] when a member is missing or not a string.
  factory LookupEntry.fromJson(Object? json) {
    if (json is! Map<String, Object?>) {
      throw FormatException('A lookup entry must be a JSON object.', json);
    }

    final attributes = json['attributes'];
    if (attributes != null && attributes is! Map<String, Object?>) {
      throw FormatException('A lookup entry\'s attributes must be a JSON object.', json);
    }

    return LookupEntry(
      value: _text(json, 'value'),
      name: _text(json, 'name'),
      label: _text(json, 'label'),
      attributes: attributes == null
          ? null
          : Map<String, String>.unmodifiable({
              for (final MapEntry(:key, :value) in (attributes as Map<String, Object?>).entries)
                key: value is String ? value : throw FormatException('Attribute "$key" must be a string.', json),
            }),
    );
  }

  /// The value stored or sent: an enum's number, a row's id, a code.
  final String value;

  /// A stable name for code to branch on: an enum member's name, a row's code.
  final String name;

  /// The text to show.
  final String label;

  /// Per-entry facets, or null.
  final Map<String, String>? attributes;

  /// The entry as the server sends it.
  Map<String, Object?> toJson() => {
    'value': value,
    'name': name,
    'label': label,
    if (attributes != null) 'attributes': attributes,
  };

  @override
  bool operator ==(Object other) =>
      other is LookupEntry &&
      other.value == value &&
      other.name == name &&
      other.label == label &&
      _sameAttributes(other.attributes, attributes);

  @override
  int get hashCode => Object.hash(
    value,
    name,
    label,
    attributes == null ? null : Object.hashAllUnordered(attributes!.entries.map((e) => Object.hash(e.key, e.value))),
  );

  @override
  String toString() => 'LookupEntry($value, $name, $label)';

  static String _text(Map<String, Object?> json, String member) => switch (json[member]) {
    final String text => text,
    _ => throw FormatException('A lookup entry\'s "$member" must be a string.', json),
  };

  static bool _sameAttributes(Map<String, String>? a, Map<String, String>? b) {
    if (a == null || b == null) {
      return a == b;
    }

    return a.length == b.length && a.entries.every((entry) => b[entry.key] == entry.value);
  }
}
