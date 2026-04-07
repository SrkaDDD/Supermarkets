namespace SUPERMARKETS.Maui.Services
{
    public interface IAppleSignInService
    {
        bool IsSupported { get; }
        Task<AppleSignInResult?> SignInAsync();
    }

    public class AppleSignInResult
    {
        public string IdentityToken { get; set; } = "";
        public string? Email { get; set; }
        public string? GivenName { get; set; }
        public string? FamilyName { get; set; }
    }
}
