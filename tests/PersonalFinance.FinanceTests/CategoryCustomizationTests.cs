using System.Text.Json;
using PersonalFinance.Domain.Categories;
using PersonalFinance.Infrastructure.Finance.Contracts;

namespace PersonalFinance.FinanceTests;

internal static class CategoryCustomizationTests
{
    public static async Task RunAsync(Func<string, Func<FinanceFixture, Task>, Task> check)
    {
        void Assert(bool value, string message) { if (!value) throw new Exception(message); }
        await check("Category icon JSON distinguishes omitted, null and manual", _ => {
            var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
            var omitted = JsonSerializer.Deserialize<CategoryWriteRequest>("{\"name\":\"Test\",\"type\":\"Expense\"}", options)!;
            var automatic = JsonSerializer.Deserialize<CategoryWriteRequest>("{\"name\":\"Test\",\"type\":\"Expense\",\"iconKey\":null}", options)!;
            var manual = JsonSerializer.Deserialize<CategoryWriteRequest>("{\"name\":\"Test\",\"type\":\"Expense\",\"iconKey\":\"pill\"}", options)!;
            Assert(!omitted.IconKeySpecified && automatic.IconKeySpecified && automatic.IconKey is null && manual.IconKey == "pill", "Presence semantics lost");
            Assert(CategoryIconStorage.Store(null, false) is null && CategoryIconStorage.Store(null, true) == CategoryIconStorage.Automatic, "Automatic mode storage ambiguous");
            Assert(CategoryCatalog.Icons.Count == 44 && CategoryCatalog.Icons.Select(i => i.Key).Distinct().Count() == 44 && CategoryCatalog.Presets.Length == 16, "Catalog parity invalid");
            Assert(CategoryCatalog.Suggest("Personal care", "Expense") == "scissors" && CategoryCatalog.Suggest("Business", "Income") == "wallet" && CategoryCatalog.Suggest("Credit card", "Expense") == "card" && CategoryCatalog.Suggest("Transpo", "Expense") == "bus", "Shadowed mappings remain");
            return Task.CompletedTask;
        });
        await check("Category icon persistence, legacy rename, automatic reset and ownership", async f => {
            var bearer = f.Issue(1);
            var created = await f.SendAsync("POST", "/api/categories", new { name="Custom icon", type="Expense", colorHEX="#EAB308", iconKey="pill" }, bearer);
            Assert(created.Status == 201, created.Body);
            var id=JsonDocument.Parse(created.Body).RootElement.GetProperty("categoryId").GetInt32();
            async Task<JsonElement> Read() { var reply=await f.SendAsync("GET", $"/api/categories/{id}", bearer:bearer);Assert(reply.Status==200,reply.Body);return JsonDocument.Parse(reply.Body).RootElement; }
            Assert((await Read()).GetProperty("iconKey").GetString()=="pill", "GET lost stored icon");
            var legacy=await f.SendAsync("PUT",$"/api/categories/{id}",new {name="Renamed icon",type="Expense",colorHEX="#EAB308",isActive=true},bearer);
            Assert(legacy.Status==200 && (await Read()).GetProperty("iconKey").GetString()=="pill", "Old client erased icon");
            var foreign=await f.SendAsync("PUT",$"/api/categories/{id}",new {name="Foreign",type="Expense",iconKey="star"},f.Issue(2));
            Assert(foreign.Status is 403 or 404,"Foreign account changed icon");
            var reset=await f.SendAsync("PUT",$"/api/categories/{id}",new {name="Renamed icon",type="Expense",colorHEX="#EAB308",iconKey=(string?)null},bearer);
            Assert(reset.Status==200 && (await Read()).GetProperty("iconKey").ValueKind==JsonValueKind.Null,"Automatic reset failed");
            var headers=new Dictionary<string,string[]> { ["X-OWLI-Icon-Import"]=["if-empty"] };
            for(var retry=0;retry<2;retry++) {
                var import=await f.SendAsync("PUT",$"/api/categories/{id}",new {name="Stale device name",type="Income",colorHEX="#000000",iconKey="star"},bearer,headers:headers);
                Assert(import.Status==200,import.Body);
                var unchanged=await Read();
                Assert(unchanged.GetProperty("iconKey").ValueKind==JsonValueKind.Null && unchanged.GetProperty("name").GetString()=="Renamed icon" && unchanged.GetProperty("colorHEX").GetString()=="#EAB308","Import overwrote explicit automatic mode or other fields");
            }
            foreach(var key in new[]{"<svg>","Pill","~auto","unknown","pill "}) {
                var bad=await f.SendAsync("PUT",$"/api/categories/{id}",new {name="Renamed icon",type="Expense",iconKey=key},bearer);
                Assert(bad.Status==400,"Unsupported icon accepted: "+key);
            }
            var page=await f.SendAsync("GET","/api/categories?IncludeInactive=true",bearer:bearer);
            Assert(JsonDocument.Parse(page.Body).RootElement.GetProperty("items").EnumerateArray().Single(x=>x.GetProperty("categoryId").GetInt32()==id).GetProperty("iconKey").ValueKind==JsonValueKind.Null,"List projection exposes marker");
        });
    }
}
