using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

public class ListingTests
{
    private static readonly DateTimeOffset Now = TestData.Now;

    [Fact]
    public void CreateDraft_StartsAsDraft()
    {
        var listing = Listing.CreateDraft(Guid.NewGuid(), TestData.Details(), Now);

        listing.Status.ShouldBe(ListingStatus.Draft);
        listing.Photos.ShouldBeEmpty();
    }

    [Fact]
    public void Publish_WithoutPhotos_Fails()
    {
        var listing = Listing.CreateDraft(Guid.NewGuid(), TestData.Details(), Now);

        listing.Publish([], Now).IsSuccess.ShouldBeFalse();
        listing.Status.ShouldBe(ListingStatus.Draft);
    }

    [Fact]
    public void Publish_WithoutFlags_MakesListingActive()
    {
        var listing = TestData.DraftWithPhoto();

        listing.Publish([], Now).IsSuccess.ShouldBeTrue();

        listing.Status.ShouldBe(ListingStatus.Active);
        listing.PublishedAt.ShouldBe(Now);
    }

    [Fact]
    public void Publish_WithFlags_SendsListingToReview()
    {
        var listing = TestData.DraftWithPhoto();

        listing.Publish([FraudRules.PriceTooLow], Now);

        listing.Status.ShouldBe(ListingStatus.PendingReview);
        listing.FraudFlags.ShouldBe(new[] { FraudRules.PriceTooLow });
    }

    [Fact]
    public void Publish_Twice_Fails()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Publish([], Now);

        listing.Publish([], Now).Error!.Kind.ShouldBe(RentalPlatform.SharedKernel.ErrorKind.Conflict);
    }

    [Fact]
    public void PauseResumeArchive_FollowTheLifecycle()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Resume(Now).IsSuccess.ShouldBeFalse();
        listing.Publish([], Now);

        listing.Pause(Now).IsSuccess.ShouldBeTrue();
        listing.Status.ShouldBe(ListingStatus.Paused);
        listing.Pause(Now).IsSuccess.ShouldBeFalse();
        listing.Resume(Now).IsSuccess.ShouldBeTrue();
        listing.Archive(Now).IsSuccess.ShouldBeTrue();
        listing.Status.ShouldBe(ListingStatus.Archived);
        listing.Archive(Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Update_OfArchivedListing_Fails()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Archive(Now);

        listing.Update(TestData.Details(30_000m), Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Update_ChangesDetailsAndTimestamp()
    {
        var listing = Listing.CreateDraft(Guid.NewGuid(), TestData.Details(), Now);
        var later = Now.AddHours(1);

        listing.Update(TestData.Details(30_000m), later).IsSuccess.ShouldBeTrue();

        listing.Details.PriceMonthThb.ShouldBe(30_000m);
        listing.UpdatedAt.ShouldBe(later);
    }

    [Fact]
    public void Hide_RequiresReason_AndApproveRestores()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Publish([], Now);

        listing.Hide(" ", Now).IsSuccess.ShouldBeFalse();
        listing.Hide("Scam report confirmed", Now).IsSuccess.ShouldBeTrue();
        listing.Status.ShouldBe(ListingStatus.Hidden);
        listing.HiddenReason.ShouldBe("Scam report confirmed");
        listing.Update(TestData.Details(), Now).IsSuccess.ShouldBeFalse();
        listing.Archive(Now).IsSuccess.ShouldBeFalse();

        listing.Approve(Now).IsSuccess.ShouldBeTrue();
        listing.Status.ShouldBe(ListingStatus.Active);
        listing.HiddenReason.ShouldBeNull();
    }

    [Fact]
    public void Approve_OfActiveListing_Fails()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Publish([], Now);

        listing.Approve(Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Hide_OfArchivedListing_Fails()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Archive(Now);

        listing.Hide("reason", Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void AddPhoto_StopsAtTwenty()
    {
        var listing = Listing.CreateDraft(Guid.NewGuid(), TestData.Details(), Now);
        for (var i = 0; i < Listing.MaxPhotos; i++)
        {
            listing.AddPhoto($"k{i}", "image/png", 1, $"h{i}", Now).IsSuccess.ShouldBeTrue();
        }

        listing.AddPhoto("k21", "image/png", 1, "h21", Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void ReorderPhotos_ChangesDisplayOrder()
    {
        var listing = Listing.CreateDraft(Guid.NewGuid(), TestData.Details(), Now);
        var a = listing.AddPhoto("a", "image/png", 1, "a", Now).Value!;
        var b = listing.AddPhoto("b", "image/png", 1, "b", Now).Value!;

        listing.ReorderPhotos([b.Id, a.Id], Now).IsSuccess.ShouldBeTrue();

        listing.Photos.Select(p => p.Id).ShouldBe(new[] { b.Id, a.Id });
    }

    [Fact]
    public void ReorderPhotos_WithMissingOrDuplicateIds_Fails()
    {
        var listing = Listing.CreateDraft(Guid.NewGuid(), TestData.Details(), Now);
        var a = listing.AddPhoto("a", "image/png", 1, "a", Now).Value!;
        listing.AddPhoto("b", "image/png", 1, "b", Now);

        listing.ReorderPhotos([a.Id], Now).IsSuccess.ShouldBeFalse();
        listing.ReorderPhotos([a.Id, a.Id], Now).IsSuccess.ShouldBeFalse();
        listing.ReorderPhotos([a.Id, Guid.NewGuid()], Now).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void RemovePhoto_RemovesIt()
    {
        var listing = Listing.CreateDraft(Guid.NewGuid(), TestData.Details(), Now);
        var a = listing.AddPhoto("a", "image/png", 1, "a", Now).Value!;

        listing.RemovePhoto(a.Id, Now).IsSuccess.ShouldBeTrue();
        listing.RemovePhoto(a.Id, Now).IsSuccess.ShouldBeFalse();
        listing.Photos.ShouldBeEmpty();
    }

    [Fact]
    public void AddPhoto_ToHiddenListing_Fails()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Publish([], Now);
        listing.Hide("reason", Now);

        listing.AddPhoto("x", "image/png", 1, "x", Now).IsSuccess.ShouldBeFalse();
    }
}
