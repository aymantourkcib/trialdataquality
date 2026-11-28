using CIBDataQuality.Api.Middleware;
using CIBDataQuality.Api.Services;
using CIBDataQuality.Application.Interfaces;
using CIBDataQuality.Application.Options;
using CIBDataQuality.Application.Services;
using CIBDataQuality.Infrastructure.Audit;
using CIBDataQuality.Infrastructure.Background;
using CIBDataQuality.Infrastructure.Excel;
using CIBDataQuality.Infrastructure.Presistence;
using CIBDataQuality.Infrastructure.Queue;
using CIBDataQuality.Infrastructure.Teradata;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Server.IISIntegration;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Text.Json.Serialization;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ---------- Logging (Serilog, configured in appsettings.json) ----------
    builder.Host.UseSerilog((context, services, config) => config
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

    // ---------- Options ----------
    builder.Services.Configure<TeradataOptions>(builder.Configuration.GetSection(TeradataOptions.SectionName));
    builder.Services.Configure<ProfilingOptions>(builder.Configuration.GetSection(ProfilingOptions.SectionName));

    // ---------- SQL Server (results database) ----------
    builder.Services.AddDbContextFactory<AppDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("ResultsDb")));
    builder.Services.AddScoped<IAppDbContext>(sp =>
        sp.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext());

    // ---------- Windows authentication through IIS (no login screen) ----------
    builder.Services.AddAuthentication(IISDefaults.AuthenticationScheme);
    builder.Services.AddAuthorization(options =>
        options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    builder.Services.AddHttpContextAccessor();

    // ---------- CORS for the Angular app (origins in appsettings.json) ----------
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(options => options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()
        .WithExposedHeaders("Content-Disposition")));

    // ---------- Application services ----------
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    builder.Services.AddScoped<IAuditService, AuditService>();

    builder.Services.AddSingleton<ITeradataConnectionFactory, TeradataConnectionFactory>();
    builder.Services.AddScoped<ITeradataMetadataReader, TeradataMetadataReader>();
    builder.Services.AddScoped<ITeradataProfiler, TeradataProfiler>();

    builder.Services.AddSingleton<IProfileRunQueue, ProfileRunQueue>();
    builder.Services.AddSingleton<IRunCancellationRegistry, RunCancellationRegistry>();
    builder.Services.AddScoped<IExcelExporter, ExcelExporter>();

    builder.Services.AddScoped<IMetadataService, MetadataService>();
    builder.Services.AddScoped<IProfileRunService, ProfileRunService>();
    builder.Services.AddScoped<IProfileExecutor, ProfileExecutor>();
    builder.Services.AddScoped<IScheduleService, ScheduleService>();

    // ---------- Background workers ----------
    builder.Services.AddHostedService<ProfileRunWorker>();
    builder.Services.AddHostedService<ScheduleWorker>();

    // ---------- API ----------
    builder.Services.AddControllers()
        .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();

    var app = builder.Build();

    app.UseMiddleware<ExceptionHandlingMiddleware>();

    // Logs every HTTP request with the Windows user, status and duration.
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath}{QueryString} by {UserName} responded {StatusCode} in {Elapsed:0.0} ms";
        options.EnrichDiagnosticContext = (diagnostics, http) =>
        {
            diagnostics.Set("UserName", http.User.Identity?.Name ?? "anonymous");
            diagnostics.Set("QueryString", http.Request.QueryString.Value ?? string.Empty);
        };
    });

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseCors("Frontend");
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    Log.Information("CDE Data Quality API starting");
    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "CDE Data Quality API terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}