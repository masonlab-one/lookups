/// One choice for a dropdown or a filter: the [value] to bind and the [label] to show.
final class LookupOption {
  /// An option binding [value] and showing [label].
  const LookupOption({required this.value, required this.label});

  /// The value to bind.
  final String value;

  /// The text to show.
  final String label;

  @override
  bool operator ==(Object other) => other is LookupOption && other.value == value && other.label == label;

  @override
  int get hashCode => Object.hash(value, label);

  @override
  String toString() => 'LookupOption($value, $label)';
}
