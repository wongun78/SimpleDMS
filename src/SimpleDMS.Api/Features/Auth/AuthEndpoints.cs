using MediatR;
using Microsoft.AspNetCore.Mvc;
using SimpleDMS.Api.Common;
using SimpleDMS.Application.Features.Auth.Login;
using SimpleDMS.Application.Features.Auth.Register;

namespace SimpleDMS.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth")
            .WithTags("Auth");

        group.MapPost("/register", RegisterAsync);
        group.MapPost("/login", LoginAsync);

        return endpoints;
    }

    private static async Task<IResult> RegisterAsync(
        [FromBody] RegisterRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new RegisterCommand(request.Email, request.Password, request.FullName),
            cancellationToken);

        return Results.Ok(ApiResponse<object>.Ok(result, "Registration successful."));
    }

    private static async Task<IResult> LoginAsync(
        [FromBody] LoginRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new LoginCommand(request.Email, request.Password),
            cancellationToken);

        return Results.Ok(ApiResponse<object>.Ok(result, "Login successful."));
    }

    public sealed record RegisterRequest(string Email, string Password, string FullName);
    public sealed record LoginRequest(string Email, string Password);
}
