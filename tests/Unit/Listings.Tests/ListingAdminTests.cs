using RentalPlatform.Listings.Application;
using RentalPlatform.Listings.Domain;

namespace RentalPlatform.Listings.Tests;

/// <summary>E12-1: suspension for banned owners and moderator soft delete.</summary>
public class ListingAdminTests
{
    private static readonly DateTimeOffset Now = TestData.Now;

    private static Listing Active()
    {
        var listing = TestData.DraftWithPhoto();
        listing.Publish([], Now);
        return listing;
    }

    [Fact]
    public void Suspension_HidesTheListing_AndLiftingIt_KeepsItsOwnStatus()
    {
        var listing = Active();
        listing.Pause(Now);
        listing.Suspend(Now);

        listing.IsPublic.ShouldBeFalse();
        listing.LiftSuspension(Now);
        listing.Status.ShouldBe(ListingStatus.Paused);
        listing.Resume(Now);
        listing.IsPublic.ShouldBeTrue();
    }

    [Fact]
    public void Delete_NeedsAReason_HidesFromOwner_AndRestoreUndoesIt()
    {
        var listing = Active();
        var owner = new Viewer(listing.OwnerId, IsModerator: false);
        var moderator = new Viewer(Guid.NewGuid(), IsModerator: true);

        listing.Delete("  ", Now).IsSuccess.ShouldBeFalse();
        listing.Delete("Duplicate", Now).IsSuccess.ShouldBeTrue();
        listing.Delete("Again", Now).IsSuccess.ShouldBeFalse();

        listing.IsPublic.ShouldBeFalse();
        owner.CanSee(listing).ShouldBeFalse();
        Viewer.Anonymous.CanSee(listing).ShouldBeFalse();
        moderator.CanSee(listing).ShouldBeTrue();
        listing.DeletedReason.ShouldBe("Duplicate");

        listing.Restore(Now).IsSuccess.ShouldBeTrue();
        listing.Restore(Now).IsSuccess.ShouldBeFalse();
        listing.IsPublic.ShouldBeTrue();
        owner.CanSee(listing).ShouldBeTrue();
    }

    [Fact]
    public void PublicExpression_MatchesIsPublic()
    {
        var check = Listing.Public.Compile();
        var active = Active();
        var suspended = Active();
        suspended.Suspend(Now);
        var draft = TestData.DraftWithPhoto();

        new[] { active, suspended, draft }.Select(check).ShouldBe(new[] { active, suspended, draft }.Select(l => l.IsPublic));
    }
}
