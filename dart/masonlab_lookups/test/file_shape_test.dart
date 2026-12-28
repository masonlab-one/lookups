@TestOn('vm')
library;

import 'dart:io';

import 'package:test/test.dart';

// One public top-level type or function per file in lib/src, the file named after it in snake_case.
void main() {
  test('every source file holds one public declaration named like the file', () {
    final declaration = RegExp(
      r'^(?:(?:abstract|base|final|sealed|interface)\s+)*(?:class|mixin|enum|typedef|extension type)\s+([A-Z]\w*)|^[A-Za-z][\w<>?, ]*\s+([a-z]\w*)\(',
      multiLine: true,
    );
    final problems = <String>[];
    for (final file in Directory('lib/src').listSync().whereType<File>().where((f) => f.path.endsWith('.dart'))) {
      final names = declaration
          .allMatches(file.readAsStringSync())
          .map((match) => match.group(1) ?? match.group(2)!)
          .where((name) => !name.startsWith('_'))
          .toSet();
      final expected = file.uri.pathSegments.last.replaceAll('.dart', '');
      final snake = names.map(
        (name) => name.replaceAllMapped(RegExp('(?<=[a-z0-9])([A-Z])'), (m) => '_${m[1]}').toLowerCase(),
      );
      if (names.length != 1 || snake.single != expected) {
        problems.add('${file.path}: $names');
      }
    }

    expect(problems, isEmpty);
  });
}
