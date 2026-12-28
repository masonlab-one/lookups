import 'dart:async';

/// The change notification both clients share: plain callbacks for any app, and a broadcast stream for
/// `StreamBuilder`. Not exported.
mixin LookupListeners {
  final List<void Function()> _listeners = [];
  StreamController<void>? _changes;

  /// Calls [listener] after every change. Returns a function that unsubscribes.
  void Function() subscribe(void Function() listener) {
    _listeners.add(listener);
    return () => _listeners.remove(listener);
  }

  /// An event after every change, for `StreamBuilder`. A broadcast stream: listen as often as needed.
  Stream<void> get changes => (_changes ??= StreamController<void>.broadcast(sync: true)).stream;

  /// Tells every listener that something changed.
  void notifyListeners() {
    for (final listener in List.of(_listeners)) {
      listener();
    }

    _changes?.add(null);
  }

  /// Stops [changes] and drops every listener. The client must not be used afterwards.
  Future<void> dispose() async {
    _listeners.clear();
    await _changes?.close();
  }
}
