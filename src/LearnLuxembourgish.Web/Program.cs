using LearnLuxembourgish.Web;
using LearnLuxembourgish.Web.Components;
using LearnLuxembourgish.Web.Services;
using LearnLuxembourgish.Shared.Services;
using LearnLuxembourgish.Shared.Http;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using LearnLuxembourgish.Shared.Models;
var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Add MudBlazor services
builder.Services.AddMudServices();

// Add cascading authentication state for interactive components
builder.Services.AddCascadingAuthenticationState();

// Register server-side token storage (scoped = per Blazor circuit/SignalR connection)
builder.Services.AddScoped<LearnLuxembourgish.Shared.Services.TokenProvider>();

// Per-circuit user settings (grammar provider, Mistral API key from UI)
builder.Services.AddScoped<LearnLuxembourgish.Shared.Services.UserSettingsService>();

// HttpClient for API calls with Aspire service discovery (no auth handler - handled by ApiClient)
builder.Services.AddHttpClient("api", client =>
{
    client.BaseAddress = new Uri("http://api");
})
.AddServiceDiscovery();

// ApiClient is scoped and shares the same DI scope as TokenProvider (same Blazor circuit)
// This avoids the IHttpClientFactory handler scope isolation problem
builder.Services.AddScoped<ApiClient>(sp =>
{
    var httpClient = sp.GetRequiredService<IHttpClientFactory>().CreateClient("api");
    var tokenProvider = sp.GetRequiredService<LearnLuxembourgish.Shared.Services.TokenProvider>();
    var logger = sp.GetRequiredService<ILogger<ApiClient>>();
    return new ApiClient(httpClient, tokenProvider, logger);
});

// sproochmaschinn.lu TTS client (called from the web tier, not the API server)
builder.Services.AddHttpClient<ISproochmaschinnService, SproochmaschinnService>();

builder.Services.Configure<PronunciationComparisonOptions>(
    builder.Configuration.GetSection(PronunciationComparisonOptions.SectionName));

builder.Services.AddSingleton<AudioPreprocessingService>();
builder.Services.AddSingleton<LocalPronunciationScoringService>();
builder.Services.AddSingleton<ReferenceAudioPreparationService>();
builder.Services.AddSingleton<PronunciationRecordingValidationService>();
builder.Services.AddSingleton<PronunciationSemanticPolicyService>();
builder.Services.AddSingleton<PronunciationComparisonInputNormalizationService>();
builder.Services.AddSingleton<MicrophonePermissionGuidanceService>();
builder.Services.AddScoped<PronunciationAttemptHistoryService>();
builder.Services.AddScoped<PronunciationReplayService>();
builder.Services.AddScoped<PronunciationComparisonOrchestrator>();
builder.Services.AddSingleton<IReferenceAudioCacheService, ReferenceAudioCacheService>();
builder.Services.AddSingleton<IReferenceAudioSourceService, DSproochmaschinnReferenceAudioSourceService>();
builder.Services.AddScoped<IPronunciationComparisonService, PronunciationComparisonService>();

builder.Services.AddScoped<WebRecordingCaptureService>();
builder.Services.AddScoped<IRecordingCaptureService>(sp => sp.GetRequiredService<WebRecordingCaptureService>());
builder.Services.AddScoped<IMicrophonePermissionService>(sp => sp.GetRequiredService<WebRecordingCaptureService>());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.MapDefaultEndpoints();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddAdditionalAssemblies(typeof(LearnLuxembourgish.Shared.Components.Pages.Translate).Assembly);

app.Run();

public partial class Program;
