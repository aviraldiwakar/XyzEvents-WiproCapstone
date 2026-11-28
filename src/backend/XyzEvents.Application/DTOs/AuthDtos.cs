using System.ComponentModel.DataAnnotations;

namespace XyzEvents.Application.DTOs;

public record RegisterRequest(
    [Required, MaxLength(100)] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password
);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password
);

public record AuthResponse(
    string Token,
    string UserId,
    string FullName,
    string Email,
    IList<string> Roles
);

public record UpdateProfileRequest(
    [Required, MaxLength(100)] string FullName,
    string? PhoneNumber
);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(6)] string NewPassword
);