using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Infrastructure.Persistence;

// Sample data for local development only (Program.cs runs it when the environment is Development).
// Idempotent: it does nothing once any member exists. Everything is built through the domain factories,
// so the seeded data obeys the same rules as data created through the API.
public static class DevelopmentSeeder
{
    public const string Password = "campus-pass-123";

    public static async Task SeedAsync(
        CampusMarketDbContext db,
        IPasswordHasher passwords,
        TimeProvider clock,
        CancellationToken cancellationToken = default)
    {
        if (await db.Members.AnyAsync(cancellationToken))
            return;

        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var hash = passwords.Hash(Domain.Members.Password.Create(Password).Value);

        var seller = Member.Create("Ana Pop", Email.Create("ana.pop@campus.ro").Value, hash, now).Value;
        var buyer = Member.Create("Ion Rusu", Email.Create("ion.rusu@campus.ro").Value, hash, now).Value;

        var calculus = NewListing(seller, "Calculus I", "Barely used, no notes inside.",
            ListingCategory.Textbook, ItemCondition.Good, 45m, now, 90m, today.AddMonths(-8));
        var laptop = NewListing(seller, "ThinkPad X1", "8 GB RAM, new battery.",
            ListingCategory.Laptop, ItemCondition.Worn, 1500m, now, 4200m, today.AddMonths(-30));
        var problemSet = NewListing(seller, "Physics II problem set", "Solved exercises for the midterm.",
            ListingCategory.ProblemSet, ItemCondition.New, 20m, now, 20m, today.AddMonths(-1));

        // Cannot fail: both listings were just created by Listing.Create, so they are Drafts.
        _ = calculus.Publish();
        _ = laptop.Publish();

        db.Members.AddRange(seller, buyer);
        db.Listings.AddRange(calculus, laptop, problemSet);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Listing NewListing(
        Member seller, string title, string description,
        ListingCategory category, ItemCondition condition, decimal price, DateTimeOffset now,
        decimal originalPrice, DateOnly purchasedOn) =>
        Listing.Create(seller.Id, title, description, category, condition, Money.Create(price).Value, now,
            originalPrice: Money.Create(originalPrice).Value, purchasedOn: purchasedOn).Value;
}
