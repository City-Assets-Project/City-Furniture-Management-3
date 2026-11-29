using CityAssets.Core.Interfaces;

namespace CityAssets.Infrastructure.Security;

/// <summary>BCrypt: a slow hash with a random salt inside the hash string, so equal passwords get different hashes.</summary>
public class BCryptPasswordHasher : IPasswordHasher
{
    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password);

    public bool Verify(string password, string passwordHash) => BCrypt.Net.BCrypt.Verify(password, passwordHash);
}
