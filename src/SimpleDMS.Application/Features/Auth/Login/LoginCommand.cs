using MediatR;
using Microsoft.EntityFrameworkCore;
using SimpleDMS.Application.Common.Interfaces;
using SimpleDMS.Application.Features.Auth.Common;

namespace SimpleDMS.Application.Features.Auth.Login;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResultDto>;

public sealed class LoginCommandHandler(
    IApplicationDbContext dbContext,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator)
    : IRequestHandler<LoginCommand, AuthResultDto>
{
    public async Task<AuthResultDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();

        var user = await dbContext.Users
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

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
