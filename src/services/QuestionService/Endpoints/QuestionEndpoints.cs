using Microsoft.EntityFrameworkCore;
using QuestionService.Data;
using QuestionService.DTOs;
using QuestionService.Models;
using System.Security.Claims;
using FluentValidation;

namespace QuestionService.Endpoints;

public class QuestionEndpoints
{
    public void MapQuestionEndpoints(WebApplication app)
    {
        var group = app.MapGroup("/api/questions")
            .WithName("Questions")
            .RequireAuthorization();

        group.MapGet("", GetQuestionsByTag)
            .WithName("GetQuestionsByTag")
            .WithSummary("Get questions by tag")
            .WithDescription("Returns questions associated with a specific tag");

        group.MapGet("/{id}", GetQuestionsById)
            .WithName("GetQuestionsById")
            .WithSummary("Get question by ID")
            .WithDescription("Returns a question by its ID");

        group.MapPost("/", CreateQuestion)
            .WithName("CreateQuestion")
            .WithSummary("Create a new question")
            .WithDescription("Creates a new question and returns it");

        group.MapPut("/{id}", UpdateQuestion)
            .WithName("UpdateQuestion")
            .WithSummary("Update a question")
            .WithDescription("Updates an existing question");

        group.MapDelete("/{id}", DeleteQuestion)
            .WithName("DeleteQuestion")
            .WithSummary("Delete a question")
            .WithDescription("Deletes a question by its ID");
    }

    private async Task<IResult> GetQuestionsByTag(
        string? tag,
        HttpContext httpContext,
        QuestionDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Questions.AsQueryable();

        if (!string.IsNullOrEmpty(tag))
        {
            query = query.Where(q => q.TagSlugs.Contains(tag));
        }

        var questions = await query.OrderByDescending(q => q.CreatedAt).ToListAsync(cancellationToken);
        return Results.Ok(questions);
    }

    private async Task<IResult> GetQuestionsById(
        string id,
        HttpContext httpContext,
        QuestionDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var question = await dbContext.Questions.FindAsync(id, cancellationToken);

        if (question is null)
        {
            return Results.NotFound();
        }

        await dbContext.Questions.Where(x => x.Id == id)
            .ExecuteUpdateAsync(setters =>
                setters
                    .SetProperty(q => q.ViewCount, q => q.ViewCount + 1),
                cancellationToken);

        return Results.Ok(question);
    }

    private async Task<IResult> CreateQuestion(
        CreateQuotationDto dto,
        IValidator<CreateQuotationDto> validator,
        HttpContext httpContext,
        QuestionDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(dto, cancellationToken);

        if (!result.IsValid)
            return Results.ValidationProblem(result.ToDictionary());

        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var name = httpContext.User.FindFirstValue("name");

        if (userId is null || name is null)
        {
            return Results.Unauthorized();
        }

        var question = new Question
        {
            Title = dto.Title,
            Content = dto.Content,
            TagSlugs = dto.Tags,
            AskerId = userId,
            AskerDisplayName = name,
        };

        dbContext.Questions.Add(question);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Created($"/api/questions/{question.Id}", question);
    }

    private async Task<IResult> UpdateQuestion(
        string id,
        CreateQuotationDto dto,
        IValidator<CreateQuotationDto> validator,
        HttpContext httpContext,
        QuestionDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var question = await dbContext.Questions.FindAsync(id, cancellationToken);

        if (question is null)
        {
            return Results.NotFound();
        }

        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (question.AskerId != userId)
        {
            return Results.Forbid();
        }

        var result = await validator.ValidateAsync(dto, cancellationToken);

        if (!result.IsValid)
            return Results.ValidationProblem(result.ToDictionary());

        question.Title = dto.Title;
        question.Content = dto.Content;
        question.TagSlugs = dto.Tags;
        question.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private async Task<IResult> DeleteQuestion(
        string id,
        HttpContext httpContext,
        QuestionDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var question = await dbContext.Questions.FindAsync(id, cancellationToken);

        if (question is null)
        {
            return Results.NotFound();
        }

        var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (question.AskerId != userId)
        {
            return Results.Forbid();
        }

        dbContext.Questions.Remove(question);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}
