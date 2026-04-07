using AuthenticationServices;
using Foundation;
using UIKit;
using SUPERMARKETS.Maui.Services;

namespace SUPERMARKETS.Maui.Platforms.iOS
{
    public class AppleSignInService : IAppleSignInService
    {
        public bool IsSupported => true;

        public Task<AppleSignInResult?> SignInAsync()
        {
            var tcs = new TaskCompletionSource<AppleSignInResult?>();

            var provider = new ASAuthorizationAppleIdProvider();
            var request = provider.CreateRequest();
            request.RequestedScopes = new[]
            {
                ASAuthorizationScope.Email,
                ASAuthorizationScope.FullName
            };

            var controller = new ASAuthorizationController(new ASAuthorizationRequest[] { request });
            var handler = new AppleAuthHandler(tcs);
            controller.Delegate = handler;
            controller.PresentationContextProvider = handler;
            controller.PerformRequests();

            return tcs.Task;
        }
    }

    internal class AppleAuthHandler : NSObject,
        IASAuthorizationControllerDelegate,
        IASAuthorizationControllerPresentationContextProviding
    {
        private readonly TaskCompletionSource<AppleSignInResult?> _tcs;

        public AppleAuthHandler(TaskCompletionSource<AppleSignInResult?> tcs)
            => _tcs = tcs;

        [Export("authorizationController:didCompleteWithAuthorization:")]
        public void DidComplete(ASAuthorizationController controller, ASAuthorization authorization)
        {
            if (authorization.GetCredential<ASAuthorizationAppleIdCredential>() is { } credential)
            {
                var tokenData = credential.IdentityToken;
                if (tokenData == null)
                {
                    _tcs.TrySetResult(null);
                    return;
                }

                var token = NSString.FromData(tokenData, NSStringEncoding.UTF8);
                _tcs.TrySetResult(new AppleSignInResult
                {
                    IdentityToken = token ?? "",
                    Email = credential.Email,
                    GivenName = credential.FullName?.GivenName,
                    FamilyName = credential.FullName?.FamilyName
                });
            }
            else
            {
                _tcs.TrySetResult(null);
            }
        }

        [Export("authorizationController:didCompleteWithError:")]
        public void DidComplete(ASAuthorizationController controller, NSError error)
        {
            if (error.Code == (long)ASAuthorizationError.Canceled)
                _tcs.TrySetResult(null); // korisnik odustao
            else
                _tcs.TrySetException(new Exception(error.LocalizedDescription));
        }

        public UIWindow GetPresentationAnchor(ASAuthorizationController controller)
        {
            var window = UIApplication.SharedApplication.ConnectedScenes
                .OfType<UIWindowScene>()
                .SelectMany(s => s.Windows)
                .FirstOrDefault(w => w.IsKeyWindow);
            return window!;
        }
    }
}
