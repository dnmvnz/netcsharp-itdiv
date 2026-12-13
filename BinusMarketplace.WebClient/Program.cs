var builder = WebApplication.CreateBuilder(args);

// Razor Pages UI only. No EF Core, no DbContext, no database connection:
// every piece of data is fetched from the Backend API over HTTP from the browser.
builder.Services.AddRazorPages();

var app = builder.Build();

// Expose the API base URL to client-side JS via a tiny config endpoint,
// so pages never hard-code it.
var apiBaseUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5000";

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// bm-config.js is generated so the API base URL lives in one place (appsettings).
app.MapGet("/bm-config.js", (HttpContext ctx) =>
{
    ctx.Response.ContentType = "application/javascript";
    return ctx.Response.WriteAsync($"window.BM_API_BASE = {System.Text.Json.JsonSerializer.Serialize(apiBaseUrl)};");
});

// Root redirects to Login; the client sends authenticated users on to Home.
app.MapGet("/", () => Results.Redirect("/Login"));

app.MapRazorPages();

app.Run();
