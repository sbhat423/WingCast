namespace WingCast.Services;

public sealed class UpstreamServiceUnavailableException(string provider, HttpRequestException innerException)
    : Exception($"{provider} is unavailable.", innerException)
{
    public string Provider { get; } = provider;
}
