using System.ComponentModel.DataAnnotations;

namespace UserService.DTOs;

public record RegisterRequest(
    [Required][EmailAddress] string Email,
    [Required][MinLength(6)] string Password,
    [Required] string FirstName,
    [Required] string LastName,
    string? PhoneNumber
);

public record LoginRequest(
    [Required][EmailAddress] string Email,
    [Required] string Password
);

public record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    string? PhoneNumber
);

public record UserResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string Role,
    DateTime CreatedAt
);

public record AuthResponse(
    string Token,
    UserResponse User,
    DateTime ExpiresAt
);
