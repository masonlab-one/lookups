/// A lookup request the server answered with a status other than 2xx or 304.
final class LookupRequestException implements Exception {
  /// The request to [url] failed with HTTP [status].
  const LookupRequestException(this.status, this.url);

  /// The HTTP status code.
  final int status;

  /// The URL that was asked.
  final String url;

  @override
  String toString() => 'LookupRequestException: the lookup request to $url failed with HTTP $status.';
}
