using CodeSearch.Components;
using CodeSearch.Models;
using CodeSearch.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Register file logging provider
var logPath = Path.Combine(builder.Environment.ContentRootPath, "logs", "app.log");
builder.Logging.AddProvider(new SimpleFileLoggerProvider(logPath));

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddControllers();

// Register AppDbContext with Npgsql and pgvector support
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        o => o.UseVector()));

// Register HttpClient for OllamaService
builder.Services.AddHttpClient<IOllamaService, OllamaService>(client =>
{
    var ollamaUrl = builder.Configuration["Ollama:BaseUrl"] ?? "http://ollama:11434";
    client.BaseAddress = new Uri(ollamaUrl);
});

// Register Search Service
builder.Services.AddScoped<ISearchService, SearchService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapControllers();

// Seed database on startup
using (var scope = app.Services.CreateScope())
{
    var searchService = scope.ServiceProvider.GetRequiredService<ISearchService>();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        await searchService.SeedDatabaseAsync();
        // Clear search cache on startup to remove any stale/empty cached queries
        await dbContext.Database.ExecuteSqlRawAsync("TRUNCATE TABLE search_cache;");
        Console.WriteLine("Search cache cleared successfully.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"An error occurred seeding the database/clearing cache: {ex.Message}");
    }
}

app.Run();

