using FluentValidation;

namespace SimpleDMS.Application.Features.Documents.UploadVersion;

public sealed class UploadDocumentVersionCommandValidator : AbstractValidator<UploadDocumentVersionCommand>
{
    public UploadDocumentVersionCommandValidator()
    {
        RuleFor(command => command.DocumentId)
            .NotEmpty();

        RuleFor(command => command.FileName)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(command => command.FileSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(50 * 1024 * 1024)
            .WithMessage("File size must not exceed 50MB.");

        RuleFor(command => command.ContentType)
            .NotEmpty();

        RuleFor(command => command.FileStream)
            .NotNull()
            .WithMessage("File is required.");
    }
}
