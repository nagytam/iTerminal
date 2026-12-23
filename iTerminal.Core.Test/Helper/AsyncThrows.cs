namespace iTerminal.Core.Test.Helper;

/// <summary>Asserts that an asynchronous action throws; the test framework in use has no asynchronous form of Assert.ThrowsException.</summary>
internal static class AsyncThrows
{
    public static async Task<T> ThrowsAsync<T>(Func<Task> action) where T : Exception
    {
        try
        {
            await action();
        }
        catch (T exception)
        {
            return exception;
        }

        Assert.Fail($"Expected {typeof(T).Name}.");
        return null!;
    }
}
