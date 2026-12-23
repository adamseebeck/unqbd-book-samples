public static class PaginationExtensions
{
    public static void AppendPaginationHeaders<T>(
        this HttpResponse response,
        PagedResponse<T> pagedData,
        LinkGenerator linkGenerator,
        HttpContext httpContext,
        string routeName,
        object routeValues)
    {
        var links = new List<string>();

        var selfUri = linkGenerator.GetUriByName(httpContext, routeName,
            new RouteValueDictionary(routeValues) { ["pageNumber"] = pagedData.PageNumber });
        if (selfUri != null)
            links.Add($"<{selfUri}>; rel=\"self\"");

        var firstUri = linkGenerator.GetUriByName(httpContext, routeName,
            new RouteValueDictionary(routeValues) { ["pageNumber"] = 1 });
        if (firstUri != null)
            links.Add($"<{firstUri}>; rel=\"first\"");

        if (pagedData.HasNextPage)
        {
            var nextUri = linkGenerator.GetUriByName(httpContext, routeName,
                new RouteValueDictionary(routeValues) { ["pageNumber"] = pagedData.PageNumber + 1 });
            if (nextUri != null)
                links.Add($"<{nextUri}>; rel=\"next\"");
        }

        if (pagedData.HasPreviousPage)
        {
            var prevUri = linkGenerator.GetUriByName(httpContext, routeName,
                new RouteValueDictionary(routeValues) { ["pageNumber"] = pagedData.PageNumber - 1 });
            if (prevUri != null)
                links.Add($"<{prevUri}>; rel=\"prev\"");
        }

        if (links.Any())
        {
            response.Headers.Append("Link", string.Join(", ", links));
        }
        response.Headers.Append("X-Total-Count", pagedData.TotalCount.ToString());
    }
}
