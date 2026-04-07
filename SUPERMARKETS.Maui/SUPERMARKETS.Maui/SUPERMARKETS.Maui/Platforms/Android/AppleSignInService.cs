using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Platforms.Android
{
    public class AppleSignInService : IAppleSignInService
    {
        public bool IsSupported => false;
        public Task<AppleSignInResult?> SignInAsync() => Task.FromResult<AppleSignInResult?>(null);
    }
}
