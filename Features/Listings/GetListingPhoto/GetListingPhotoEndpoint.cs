using CampusMarket.Features.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Net.Http.Headers;

namespace CampusMarket.Features.Listings.GetListingPhoto;

public static class GetListingPhotoEndpoint
{
    public static void Map(RouteGroupBuilder group) => group.MapGet("/{id:guid}/photos/{photoId:guid}", Handle).AllowAnonymous()
        .WithSummary("Get a listing photo")
        .WithDescription("Returns the image bytes of one photo of a listing, with its content type. A photo never changes once uploaded, so the response can be cached for good. No token is needed.")
        .Produces(StatusCodes.Status200OK, typeof(Stream), "image/jpeg", "image/png", "image/webp")
        .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<Results<FileStreamHttpResult, ProblemHttpResult>> Handle(
        Guid id,
        Guid photoId,
        HttpResponse response,
        IQueryHandler<GetListingPhotoQuery, ListingPhotoContent> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetListingPhotoQuery(id, photoId), cancellationToken);

        if (result.IsFailure)
            return result.Error.ToProblem();

        response.Headers[HeaderNames.CacheControl] = "public, max-age=31536000, immutable";
        response.Headers[HeaderNames.XContentTypeOptions] = "nosniff";
        return TypedResults.Stream(result.Value.Content, result.Value.ContentType);
    }
}
