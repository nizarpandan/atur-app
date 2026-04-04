using Microsoft.EntityFrameworkCore;
using QuestionService.Data;

namespace QuestionService.Endpoints;

public class TagEndpoints
{
    public void MapTagEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/api/tags")
            .WithName("Tags")
            .RequireAuthorization();

        group.MapGet("", GetAllTags)
            .WithName("GetAllTags")
            .WithSummary("Get all tags")
            .WithDescription("Returns a list of all tags");
    }

    private async Task<IResult> GetAllTags(
        QuestionDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var tags = await dbContext.Tags.OrderBy(t => t.Name).ToListAsync(cancellationToken);
        return Results.Ok(tags);
    }
}
