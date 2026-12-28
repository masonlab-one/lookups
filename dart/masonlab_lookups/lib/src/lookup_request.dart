/// One request a `LookupTransport` sends: the URL, and the ETag of the sets held, if any.
final class LookupRequest {
  /// A request for [url], revalidating [eTag] when it is not null.
  const LookupRequest({required this.url, this.eTag});

  /// The URL to GET.
  final String url;

  /// Sent as `If-None-Match` when not null, so an unchanged catalogue answers `304 Not Modified`.
  final String? eTag;
}
