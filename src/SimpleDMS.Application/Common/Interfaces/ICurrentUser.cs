namespace SimpleDMS.Application.Common.Interfaces;

public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Role { get; }
}
