using System.Globalization;
using CampusMarket.Domain.Listings;

namespace CampusMarket.Features.Listings.GetListings;

// Free-text search over a listing's title and description. Every term must appear in one of them,
// ignoring case and diacritics, so "carti calcul" finds "Cărți de Calcul". A blank search matches everything.
public sealed class ListingTextSearch
{
    public const int MaxLength = 100;

    private const CompareOptions Comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    private static readonly CompareInfo Compare = CultureInfo.InvariantCulture.CompareInfo;

    private readonly string[] _terms;

    private ListingTextSearch(string[] terms) => _terms = terms;

    public static ListingTextSearch Parse(string? search) =>
        new(search?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries) ?? []);

    public bool Matches(Listing listing) =>
        _terms.All(term => Contains(listing.Title, term) || Contains(listing.Description, term));

    private static bool Contains(string text, string term) => Compare.IndexOf(text, term, Comparison) >= 0;
}
