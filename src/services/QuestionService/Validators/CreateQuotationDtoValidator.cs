using FluentValidation;
using QuestionService.Data;
using Microsoft.EntityFrameworkCore;
using QuestionService.DTOs;

namespace QuestionService.Validators;

public class CreateQuotationDtoValidator : AbstractValidator<CreateQuotationDto>
{
    public CreateQuotationDtoValidator(QuestionDbContext dbContext)
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required")
            .Length(3, 200).WithMessage("Title must be between 3 and 200 characters");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required")
            .MinimumLength(10).WithMessage("Content must be at least 10 characters");

        RuleFor(x => x.Tags)
            .NotNull().WithMessage("Tags list cannot be null")
            .Must(x => x.Count > 0).WithMessage("At least one tag is required")
            .CustomAsync(async (tags, context, cancellationToken) =>
            {
                var existingTagSlugs = await dbContext.Tags
                    .Where(t => tags.Contains(t.Slug))
                    .Select(t => t.Slug)
                    .ToListAsync(cancellationToken);

                var missingTags = tags.Except(existingTagSlugs).ToList();
                if (missingTags.Count > 0)
                {
                    context.AddFailure($"The following tags do not exist: {string.Join(", ", missingTags)}");
                }
            })
            .Must(x => x.All(tag => !string.IsNullOrWhiteSpace(tag))).WithMessage("Tags cannot be empty or whitespace");
    }
}
