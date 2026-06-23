namespace SimpleDMS.Application.Common.Exceptions;

public sealed class ConflictException(string message) : Exception(message);
