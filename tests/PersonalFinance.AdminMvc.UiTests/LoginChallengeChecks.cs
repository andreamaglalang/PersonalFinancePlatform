using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using PersonalFinance.AdminMvc.Authentication;

internal static class LoginChallengeChecks
{
    public static async Task RunAsync()
    {
        // Exercise the real cookie event: expired saves must not become GETs to
        // POST-only endpoints, and safe navigation must retain its original query.
        foreach (var expired in new[] { false, true })
        foreach (var method in new[] { "POST", "PUT", "DELETE", "PATCH", "GET", "HEAD" })
        {
            var http = new DefaultHttpContext();
            http.Request.Method = method;
            if (expired) http.Items[AdminCookieEvents.FailureItem] = PersonalFinance.AdminMvc.Services.ApiFailure.Unauthorized;
            var options = new CookieAuthenticationOptions { ReturnUrlParameter = "ReturnUrl" };
            var target = "/Member/Notifications/MarkRead?id=17";
            var context = new RedirectContext<CookieAuthenticationOptions>(http,
                new AuthenticationScheme("test", null, typeof(CookieAuthenticationHandler)), options,
                new AuthenticationProperties(), QueryHelpers.AddQueryString("https://localhost/Account/Login", "ReturnUrl", target));
            await new AdminCookieEvents(null!).RedirectToLogin(context);
            var query = QueryHelpers.ParseQuery(new Uri(http.Response.Headers.Location.ToString()).Query);
            var safe = method is "GET" or "HEAD";
            if (http.Response.StatusCode != 302 || (safe
                ? query["ReturnUrl"] != target
                : query.ContainsKey("ReturnUrl")))
                throw new InvalidOperationException($"Login challenge return destination failed: {method}, expired={expired}");
            if (expired && query["expired"] != "true")
                throw new InvalidOperationException("Expired-session notice must survive the redirect.");
        }
        Console.WriteLine("PASS: 12 login challenge cases preserve safe navigation and discard mutation return addresses without replay.");
    }
}
