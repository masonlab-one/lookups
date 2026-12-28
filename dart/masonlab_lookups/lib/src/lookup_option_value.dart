/// Which part of an entry a `LookupOption` binds.
///
/// See `lookupOptions`.
enum LookupOptionValue {
  /// The entry's value: an enum's number, a row's id.
  value,

  /// The entry's stable name, the form an API that reads enums by name expects.
  name,
}
