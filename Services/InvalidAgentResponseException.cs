namespace WingCast.Services;

public sealed class InvalidAgentResponseException(string message, Exception? innerException = null)
    : Exception(message, innerException);
