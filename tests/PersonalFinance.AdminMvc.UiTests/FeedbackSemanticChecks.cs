using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using PersonalFinance.AdminMvc.Services;
using PersonalFinance.AdminMvc.ViewModels;

internal static class FeedbackSemanticChecks
{
    public static async Task RunAsync()
    {
        var count = 0;
        void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); count++; }
        foreach (var type in new[] { "GoalMilestone", "GoalCompleted", "BillPaymentRecorded", "PasswordChanged" })
            Check(FeedbackPresentation.Notification(type) == FeedbackKind.Success, type + " must be success.");
        foreach (var type in new[] { "BillReminder", "BudgetAlert" })
            Check(FeedbackPresentation.Notification(type) == FeedbackKind.Warning, type + " must remain a warning.");
        Check(FeedbackPresentation.Notification("BillOverdue") == FeedbackKind.Error, "Overdue must remain urgent.");
        Check(FeedbackPresentation.Notification("MonthlySummary") == FeedbackKind.Information, "Summary is informational.");
        Check(FeedbackPresentation.Notification("FutureType") == FeedbackKind.Information, "Unknown events cannot imply success.");
        foreach (var status in new[] { 400, 401, 409, 500, 503 })
            Check(FeedbackPresentation.ReadResult(status) == FeedbackKind.Error, "Failed read action cannot turn green.");
        Check(FeedbackPresentation.ReadResult(204) == FeedbackKind.Success, "Confirmed read action is success.");
        Check(FeedbackPresentation.ReadResult(404) == FeedbackKind.Information, "Missing notice is not confirmed success.");
        var css = File.ReadAllText(MvcProject.FindFile("wwwroot", "css", "feedback.css"));
        foreach (var pair in new[] { ("success", "DCFCE7", "166534"), ("error", "FEE2E2", "991B1B"),
            ("warning", "FEF3C7", "92400E"), ("information", "DBEAFE", "1E40AF") })
            Check(css.Contains($"--feedback-{pair.Item1}-bg: #{pair.Item2}") && css.Contains($"--feedback-{pair.Item1}-fg: #{pair.Item3}"), "Requested semantic color pair missing.");
        Check(css.Contains("[data-theme=\"dark\"]") && css.Contains("--feedback-success-bg: #052E16"), "Dark theme needs dedicated feedback colors.");
        foreach (var pair in new[] { ("DCFCE7","166534"),("FEE2E2","991B1B"),("FEF3C7","92400E"),("DBEAFE","1E40AF"),
            ("052E16","BBF7D0"),("450A0A","FECACA"),("451A03","FDE68A"),("172554","BFDBFE") })
        {
            var a = Luminance(pair.Item1); var b = Luminance(pair.Item2);
            Check((Math.Max(a,b)+.05)/(Math.Min(a,b)+.05)>=4.5, "Feedback text must meet 4.5:1 contrast in both themes.");
        }

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ApplicationName = typeof(TransactionApiClient).Assembly.GetName().Name, EnvironmentName = "Testing" });
        builder.Services.AddControllersWithViews().AddApplicationPart(typeof(TransactionApiClient).Assembly);
        builder.Services.AddDataProtection().UseEphemeralDataProtectionProvider();
        builder.Services.AddSingleton<IUrlHelperFactory, UrlFactory>();
        await using var app = builder.Build(); using var scope = app.Services.CreateScope();
        async Task<string> Render<T>(string controller, T model, bool login = false)
        {
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
            var routes = new RouteData(); routes.Values["area"] = "Member"; routes.Values["controller"] = controller; routes.Values["action"] = "Index";
            var action = new ActionContext(context, routes, new ActionDescriptor { RouteValues = new Dictionary<string,string?> { ["area"] = "Member", ["controller"] = controller, ["action"] = "Index" } });
            var view = scope.ServiceProvider.GetRequiredService<IRazorViewEngine>().GetView(null, login ? "/Views/Account/Login.cshtml" : $"/Areas/Member/Views/{controller}/Index.cshtml", true);
            Check(view.Success, "Compiled feedback view missing: " + controller);
            using var writer = new StringWriter();
            var temp = new TempDataDictionary(context,new Temp());
            if (login) { temp["RegistrationNotice"]="Fixture registration ready."; temp["PasswordChangedNotice"]="Fixture password updated."; }
            await view.View!.RenderAsync(new ViewContext(action, view.View, new ViewDataDictionary<T>(new EmptyModelMetadataProvider(),new ModelStateDictionary()) { Model = model },temp,writer,new HtmlHelperOptions()));
            return WebUtility.HtmlDecode(writer.ToString());
        }
        var goal = await Render("SavingsGoals", new MemberSavingsGoalIndexViewModel { Notice = "Savings goal created.", Error = "Fixture error." });
        Check(goal.Contains("class=\"feedback feedback-success\" role=\"status\">Savings goal created."), "Reproduced goal success must render as success, not login error.");
        Check(goal.Contains("class=\"notice login-notice\" role=\"alert\">Fixture error."), "Error must stay an error.");
        Check(goal.IndexOf("feedback.css", StringComparison.Ordinal) > goal.IndexOf("member.css", StringComparison.Ordinal), "Shared feedback stylesheet must win the cascade.");
        foreach (var (controller,model) in new (string,object)[] {
            ("Activity", new ActivityIndexViewModel { Month="2026-12",Notice="Transaction updated." }),
            ("Budgets", new MemberBudgetIndexViewModel { Month="2026-12",Notice="Budget deleted." }),
            ("Bills", new MemberBillIndexViewModel { Notice="Payment recorded." }),
            ("Categories", new MemberCategoryIndexViewModel { Notice="Personal category created." }),
            ("Account", new MemberAccountViewModel { Notice="Profile updated." }) })
        {
            var html = await Render(controller, model);
            Check(html.Contains("feedback feedback-success"), controller + " confirmed operation must use shared success style.");
        }
        foreach (var kind in Enum.GetValues<FeedbackKind>())
        {
            var html = await Render("Notifications", new MemberNotificationIndexViewModel { Notice="Read action",NoticeKind=kind });
            Check(html.Contains("feedback " + FeedbackPresentation.Css(kind)), "Inbox action must retain explicit severity.");
        }
        var events = new[] { "GoalMilestone", "GoalCompleted", "BillPaymentRecorded", "PasswordChanged", "BillReminder", "BudgetAlert", "BillOverdue", "MonthlySummary", "Other" };
        var inbox = await Render("Notifications", new MemberNotificationIndexViewModel { Results = new NotificationPage(events.Select((type,i)=>new NotificationResponse(i+1,type,null,null,"Fixture event",true,DateTime.UtcNow)).ToArray(),1,20,9) });
        foreach (var (kind,expected) in new[] { (FeedbackKind.Success,4),(FeedbackKind.Warning,2),(FeedbackKind.Error,1),(FeedbackKind.Information,2) })
            Check(System.Text.RegularExpressions.Regex.Matches(inbox,"member-notification-icon "+FeedbackPresentation.Css(kind)).Count==expected,"Rendered Inbox must preserve event severity distinctions.");
        var account = await Render("Account",new LoginViewModel(),login:true);
        Check(account.Contains("success-notice feedback feedback-success\" role=\"status\">Fixture registration ready."),"Registration confirmation must render green.");
        Check(account.Contains("success-notice feedback feedback-success\" role=\"status\">Fixture password updated."),"Password confirmation must render green.");
        var expired = await Render("Account",new LoginViewModel { Message="Fixture expired.", MessageKind=FeedbackKind.Warning },login:true);
        Check(expired.Contains("login-notice feedback feedback-warning"),"Session-expiry warning must not use error styling.");
        Console.WriteLine($"Feedback semantic checks: {count} passed, 0 failed. Compiled Razor; no server/database started.");
    }
    private static double Luminance(string hex)
    {
        double Channel(int start) { var c=Convert.ToInt32(hex.Substring(start,2),16)/255d; return c<=.04045?c/12.92:Math.Pow((c+.055)/1.055,2.4); }
        return .2126*Channel(0)+.7152*Channel(2)+.0722*Channel(4);
    }
    private sealed class Temp : ITempDataProvider { public IDictionary<string,object> LoadTempData(HttpContext c)=>new Dictionary<string,object>(); public void SaveTempData(HttpContext c,IDictionary<string,object> d){} }
    private sealed class UrlFactory : IUrlHelperFactory { public IUrlHelper GetUrlHelper(ActionContext c)=>new Url(c); }
    private sealed class Url(ActionContext c) : IUrlHelper
    {
        public ActionContext ActionContext=>c;
        public string? Action(UrlActionContext c)=>"/fixture";
        public string? Content(string? p)=>p?.Replace("~/","/");
        public bool IsLocalUrl(string? u)=>u?.StartsWith('/')==true;
        public string? Link(string? r,object? v)=>"/fixture";
        public string? RouteUrl(UrlRouteContext r)=>"/fixture";
    }
}
