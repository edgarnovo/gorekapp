using System.Runtime.Serialization;

namespace GoRekapp.Models.Exceptions;

public class GoRekappException : Exception
{
    public GoRekappErrorCode ErrorCode { get; }
    public string? UserMessage { get; }
    public Dictionary<string, object>? AdditionalData { get; }

    public GoRekappException(GoRekappErrorCode errorCode, string message, string? userMessage = null)
        : base(message)
    {
        ErrorCode = errorCode;
        UserMessage = userMessage ?? GetDefaultUserMessage(errorCode);
    }

    public GoRekappException(GoRekappErrorCode errorCode, string message, Exception innerException, string? userMessage = null)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        UserMessage = userMessage ?? GetDefaultUserMessage(errorCode);
    }

    public GoRekappException(GoRekappErrorCode errorCode, string message, Dictionary<string, object>? additionalData = null, string? userMessage = null)
        : base(message)
    {
        ErrorCode = errorCode;
        AdditionalData = additionalData;
        UserMessage = userMessage ?? GetDefaultUserMessage(errorCode);
    }

    protected GoRekappException(SerializationInfo info, StreamingContext context) : base(info, context)
    {
        ErrorCode = (GoRekappErrorCode)info.GetInt32(nameof(ErrorCode));
        UserMessage = info.GetString(nameof(UserMessage));
    }

    public override void GetObjectData(SerializationInfo info, StreamingContext context)
    {
        base.GetObjectData(info, context);
        info.AddValue(nameof(ErrorCode), (int)ErrorCode);
        info.AddValue(nameof(UserMessage), UserMessage);
    }

    private static string GetDefaultUserMessage(GoRekappErrorCode errorCode) => errorCode switch
    {
        GoRekappErrorCode.InsufficientPermissions => "Please grant all the permissions to use GoRekapp.",
        GoRekappErrorCode.TokenExpired => "Your Strava connection has expired. Please reconnect your account.",
        GoRekappErrorCode.TokenNotFound => "No Strava connection found. Please connect your account first.",
        GoRekappErrorCode.StravaApiError => "Unable to connect to Strava. Please try again later.",
        GoRekappErrorCode.WeatherApiError => "Weather data is temporarily unavailable. Your activity will be updated once service resumes.",
        GoRekappErrorCode.ActivityNotFound => "The requested activity could not be found or is not accessible.",
        GoRekappErrorCode.InvalidActivityData => "Activity is missing required location or time information for weather lookup.",
        GoRekappErrorCode.DatabaseError => "A temporary error occurred. Please try again later.",
        GoRekappErrorCode.AuthenticationFailed => "Authentication with Strava failed. Please try connecting again.",
        GoRekappErrorCode.RateLimitExceeded => "Too many requests. Please wait a moment before trying again.",
        GoRekappErrorCode.ValidationError => "The provided data is invalid. Please check your input.",
        _ => "An unexpected error occurred. Please contact support if this persists."
    };
}

public enum GoRekappErrorCode
{
    // Authentication & Authorization (1000-1999)
    InsufficientPermissions = 1001,
    TokenExpired = 1002,
    TokenNotFound = 1003,
    AuthenticationFailed = 1004,

    // External API Errors (2000-2999)
    StravaApiError = 2001,
    WeatherApiError = 2002,
    RateLimitExceeded = 2003,

    // Data & Validation (3000-3999)
    ActivityNotFound = 3001,
    InvalidActivityData = 3002,
    ValidationError = 3003,

    // System & Infrastructure (4000-4999)
    DatabaseError = 4001,

    // General (9000-9999)
    UnknownError = 9999
}