namespace ResolutionSwitcher.Display;

public sealed record DisplayOperationResult(bool IsSuccess, string Message)
{
    public static DisplayOperationResult Success(string message) => new(true, message);

    public static DisplayOperationResult Failure(string message) => new(false, message);
}
