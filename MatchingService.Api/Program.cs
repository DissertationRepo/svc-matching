using MatchingService.Api.Services;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.Configure<EmbeddingServiceOptions>(
    builder.Configuration.GetSection("EmbeddingService"));

builder.Services.AddHttpClient<IEmbeddingSimilarityClient, EmbeddingSimilarityClient>((serviceProvider, httpClient) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<EmbeddingServiceOptions>>().Value;

    if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
    {
        throw new InvalidOperationException("EmbeddingService:BaseUrl must be an absolute URL.");
    }

    httpClient.BaseAddress = baseUri;
    httpClient.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapControllers();

app.Run();
