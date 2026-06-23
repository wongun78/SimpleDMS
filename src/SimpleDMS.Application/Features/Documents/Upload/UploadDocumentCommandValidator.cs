using FluentValidation;

namespace SimpleDMS.Application.Features.Documents.Upload;

public sealed class UploadDocumentCommandValidator : AbstractValidator<UploadDocumentCommand>
{
    private static readonly string[] AllowedContentTypes =
    [
        "application/pdf",
        "application/msword",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        "application/vnd.ms-excel",
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        "application/vnd.ms-powerpoint",
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        "text/plain",
        "image/jpeg",
        "image/png",
        "image/gif",
        "application/zip",
        "application/x-rar-compressed"
    ];

    public UploadDocumentCommandValidator()
    {
        RuleFor(command => command.Title)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(command => command.Description)
            .MaximumLength(2000);

        RuleFor(command => command.FileName)
            .NotEmpty()
            .MaximumLength(500);

        RuleFor(command => command.FileSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(50 * 1024 * 1024)
            .WithMessage("File size must not exceed 50MB.");

        RuleFor(command => command.ContentType)
            .NotEmpty()
            .Must(ct => AllowedContentTypes.Contains(ct))
            .WithMessage("File type is not allowed.");

        RuleFor(command => command.FileStream)
            .NotNull()
            .WithMessage("File is required.");
    }
}
