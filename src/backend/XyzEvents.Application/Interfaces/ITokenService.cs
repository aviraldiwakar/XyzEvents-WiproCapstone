using XyzEvents.Domain.Entities;

namespace XyzEvents.Application.Interfaces;

public interface ITokenService
{
    string GenerateToken(ApplicationUser user, IList<string> roles);
}