namespace SUPERMARKETS.Core.Interfaces
{
    public interface IJwtService
    {
        string GenerateToken(int accountId, string username, string email);
        string GenerateToken(string accountId, string username, string email); // Google users
    }
}