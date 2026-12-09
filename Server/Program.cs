using DotNetEnv;
using Npgsql;

using Server.Data;
using Microsoft.EntityFrameworkCore;
using Server.Services;

namespace Server
{
    public class Program
    {
        public static void Main(string[] args)
        {
            if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") != "true")
                Env.TraversePath().Load();

            var builder = WebApplication.CreateBuilder(args);

            var connectionString = new NpgsqlConnectionStringBuilder
            {
                Host = Environment.GetEnvironmentVariable("POSTGRES_HOST") ?? "localhost",
                Port = int.Parse(Environment.GetEnvironmentVariable("POSTGRES_PORT") ?? "5432"),
                Database = Environment.GetEnvironmentVariable("POSTGRES_DB") ?? "syntaxdb",
                Username = Environment.GetEnvironmentVariable("POSTGRES_USER") ?? "postgres",
                Password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD") ?? "realpassword",
            }.ConnectionString;

            // Add services to the container.
            builder.Services.AddControllers();

            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

            builder.Services.AddScoped<ITagService, TagService>();
            builder.Services.AddScoped<IFileService, FileService>();
            builder.Services.AddScoped<IGraphService, GraphService>();
            builder.Services.AddScoped<IFileStorageService, FileStorageService>();

            builder.Services.AddSingleton<ILoggerService>(provider =>
                new LoggerService("server_logs.txt"));


            var app = builder.Build();

            app.UseSwagger();
            app.UseSwaggerUI();

            using (var scope = app.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                db.Database.Migrate();
            }

            app.MapControllers();
            app.Run();
        }
    }
}