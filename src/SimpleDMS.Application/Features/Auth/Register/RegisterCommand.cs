using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Exceptions;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Application.Features.Auth.Common;
using SimpleDMS.Domain.Entities;
using SimpleDMS.Domain.Enums;

namespace SimpleDMS.Application.Features.Auth.Register;

public sealed record RegisterCommand(
    string Email,
    string Password,
    string FullName) : IRequest<AuthResultDto>;

public sealed class RegisterCommandHandler(
    IApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator)
    : IRequestHandler<RegisterCommand, AuthResultDto>
{
    public async Task<AuthResultDto> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var exists = await dbContext.Users
            .AnyAsync(u => u.Email == email, cancellationToken);

        if (exists)
        {
            throw new ConflictException($"Email '{email}' is already registered.");
        }

        var user = new User
        {
            Email = email,
            PasswordHash = passwordHasher.Hash(request.Password),
            FullName = request.FullName.Trim(),
            Role = UserRole.User
        };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);

        var token = jwtTokenGenerator.GenerateToken(user);

        return new AuthResultDto(
            user.Id,
            user.Email,
            user.FullName,
            user.Role.ToString(),
            token,
            DateTimeOffset.UtcNow.AddHours(1));
    }
}
