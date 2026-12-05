namespace RentalPlatform.SharedKernel.Tests;

public class ResultTests
{
    [Fact]
    public void Success_CarriesValue()
    {
        var result = Result.Success(42);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Failure_CarriesError()
    {
        var result = Result.Failure<int>(AppError.NotFound("missing"));

        result.IsSuccess.ShouldBeFalse();
        result.Error.ShouldBe(new AppError(ErrorKind.NotFound, "missing"));
    }

    [Fact]
    public void AppError_ConvertsImplicitlyToAFailedResult()
    {
        Result<string> result = AppError.Conflict("busy");

        result.IsSuccess.ShouldBeFalse();
        result.Error!.Kind.ShouldBe(ErrorKind.Conflict);
    }

    [Fact]
    public void ErrorFactories_SetTheKind()
    {
        AppError.Validation("v").Kind.ShouldBe(ErrorKind.Validation);
        AppError.Forbidden("f").Kind.ShouldBe(ErrorKind.Forbidden);
    }

    [Fact]
    public void Ok_IsASuccessWithoutPayload()
    {
        var ok = Result.Ok();

        ok.IsSuccess.ShouldBeTrue();
        ok.Value.ShouldBe(Unit.Value);
    }

    [Fact]
    public void Page_KeepsPagingInfo()
    {
        var page = new Page<int>([1, 2], 2, 2, 5);

        page.Items.Count.ShouldBe(2);
        page.TotalCount.ShouldBe(5);
    }
}
