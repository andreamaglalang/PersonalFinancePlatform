using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using System.Text.Json;
using PersonalFinance.AdminMvc.Services;
using PersonalFinance.AdminMvc.Services.Contracts;
using PersonalFinance.AdminMvc.ViewModels;

internal static class CategoryCustomizationChecks
{
    public static async Task RunAsync()
    {
        var count = 0;
        void Check(bool ok, string reason) { if (!ok) throw new InvalidOperationException(reason); count++; }
        var handler = new Capture();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://fixture.invalid/") };
        var client = new CategoryApiClient(http);
        CategoryWriteRequest Draft() => new() { Name = "Example", Type = "Expense", ColorHEX = "#123ABC", IsActive = true };
        var kept = new CategoryCustomizationInput { IconMode = "Keep", IconKey = "pill" }.Customize(Draft());
        await client.UpdateMemberAsync(7, kept, "synthetic-token", default);
        Check(!handler.Body!.RootElement.TryGetProperty("iconKey", out _), "An unchanged MVC edit must omit iconKey.");
        var automatic = new CategoryCustomizationInput { IconMode = "Auto", IconKey = "pill" }.Customize(Draft());
        await client.UpdateMemberAsync(7, automatic, "synthetic-token", default);
        Check(handler.Body!.RootElement.GetProperty("iconKey").ValueKind == JsonValueKind.Null, "Automatic mode must send explicit null.");
        var manual = new CategoryCustomizationInput { IconMode = "Manual", IconKey = "pill" }.Customize(Draft());
        var saved = await client.CreateMemberAsync(manual, "synthetic-token", default);
        Check(handler.Body!.RootElement.GetProperty("iconKey").GetString() == "pill", "Manual mode must persist its identifier.");
        Check(saved.Value?.IconKey == "pill", "MVC must read the shared API icon preference.");
        foreach (var key in new[] { "<svg>", "Pill", "~auto", "unknown", "pill " }) {
            var model = new CategoryCustomizationInput { IconMode = "Manual", IconKey = key };
            Check(!Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true), "Unsupported icon accepted by MVC validation.");
        }
        foreach (var key in PersonalFinance.Domain.Categories.CategoryCatalog.Icons.Select(i => i.Key)) {
            var model = new CategoryCustomizationInput { IconMode = "Manual", IconKey = key };
            Check(Validator.TryValidateObject(model, new ValidationContext(model), new List<ValidationResult>(), true), "Canonical icon rejected by MVC validation.");
        }
        Console.WriteLine($"Category customization MVC checks: {count} passed, 0 failed (fake HTTP; no operational writes).");
    }
    private sealed class Capture : HttpMessageHandler
    {
        public JsonDocument? Body { get; private set; }
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Body?.Dispose(); Body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            return new HttpResponseMessage(request.Method == HttpMethod.Post ? HttpStatusCode.Created : HttpStatusCode.OK) {
                Content = new StringContent("{\"categoryId\":7,\"name\":\"Example\",\"type\":\"Expense\",\"colorHEX\":\"#123ABC\",\"isActive\":true,\"isSystemDefault\":false,\"iconKey\":\"pill\"}", Encoding.UTF8, "application/json")
            };
        }
    }
}
