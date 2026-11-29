namespace CityAssets.Core.Interfaces;

/// <summary>Hashes and checks passwords. The plain password is never stored.</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
