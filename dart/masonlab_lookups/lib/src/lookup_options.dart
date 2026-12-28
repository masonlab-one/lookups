import 'package:masonlab_lookups/src/lookup_entry.dart';
import 'package:masonlab_lookups/src/lookup_option.dart';
import 'package:masonlab_lookups/src/lookup_option_value.dart';

/// A set's entries as dropdown options, bound by each entry's value (the default) or its stable name.
List<LookupOption> lookupOptions(List<LookupEntry> entries, {LookupOptionValue by = LookupOptionValue.value}) =>
    List.unmodifiable(
      entries.map(
        (entry) => LookupOption(value: by == LookupOptionValue.name ? entry.name : entry.value, label: entry.label),
      ),
    );
