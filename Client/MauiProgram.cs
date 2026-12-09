using Client.Services;
using Microsoft.Extensions.Logging;

namespace Client
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

            var configuredApiUrl = Environment.GetEnvironmentVariable("SYNTAX_API_BASE_URL");
            var apiBaseAddress = Uri.TryCreate(configuredApiUrl?.TrimEnd('/') + "/", UriKind.Absolute, out var configuredUri)
                && configuredUri.Scheme is "http" or "https"
                ? configuredUri
                : new Uri("http://localhost:5000/");

            builder.Services.AddSingleton(new HttpClient { BaseAddress = apiBaseAddress });
            builder.Services.AddSingleton<SyntaxApiClient>();

#if DEBUG
    		builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
