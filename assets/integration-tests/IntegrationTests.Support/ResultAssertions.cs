using Application.Common.Results;
using Shouldly;

namespace IntegrationTests.Support;

public static class ResultAssertions
{
    /// <summary>Asserts success and returns the value. A failure reports the error so that the cause is visible.</summary>
    public static T ShouldSucceed<T>(this Result<T> result)
    {
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? $"{result.Error.Code}: {result.Error.Description}" : string.Empty);
        return result.Value;
    }

    public static async Task<T> ShouldSucceedAsync<T>(this Task<Result<T>> result) => (await result).ShouldSucceed();

    public static void ShouldFailWith<T>(this Result<T> result, string errorCode)
    {
        result.IsFailure.ShouldBeTrue("The operation was expected to fail.");
        result.Error.Code.ShouldBe(errorCode);
    }
}
