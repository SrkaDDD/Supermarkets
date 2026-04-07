namespace SUPERMARKETS.Maui.Services;

/// <summary>
/// HTTP delegating handler — automatski dodaje breadcrumb za svaki API poziv.
/// Nema potrebe da se modifikuje svaka metoda u ApiService.
/// </summary>
public class BreadcrumbHandler : DelegatingHandler
{
    public BreadcrumbHandler() : base(new HttpClientHandler()) { }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri?.PathAndQuery ?? "?";
        BreadcrumbTracker.Instance.Add($"{request.Method} {path}");
        return base.SendAsync(request, cancellationToken);
    }
}
