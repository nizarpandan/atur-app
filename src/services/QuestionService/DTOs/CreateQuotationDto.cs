namespace QuestionService.DTOs;

public record class CreateQuotationDto(string Title, string Content, List<string> Tags);
