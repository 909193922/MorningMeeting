using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using MorningMeetingV2.Api.Middleware;
using MorningMeetingV2.Application.Options;
using MorningMeetingV2.Infrastructure;
using SqlSugar;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

var urls = builder.Configuration["Urls"];
if (!string.IsNullOrWhiteSpace(urls))
    builder.WebHost.UseUrls(urls);

builder.Services.AddControllers();
builder.Services.AddMorningMeetingV2Infrastructure(builder.Configuration);

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();

var wpfUpdateDir = Path.Combine(app.Environment.ContentRootPath, "update", "wpf");
Directory.CreateDirectory(wpfUpdateDir);
var clickOnceTypes = new FileExtensionContentTypeProvider();
clickOnceTypes.Mappings[".application"] = "application/x-ms-application";
clickOnceTypes.Mappings[".manifest"] = "application/x-ms-manifest";
clickOnceTypes.Mappings[".deploy"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(wpfUpdateDir),
    RequestPath = "/update/wpf",
    ContentTypeProvider = clickOnceTypes,
    ServeUnknownFileTypes = true,
    DefaultContentType = "application/octet-stream"
});

var appUpdateDir = Path.Combine(app.Environment.ContentRootPath, "update", "app");
Directory.CreateDirectory(appUpdateDir);
var appUpdateTypes = new FileExtensionContentTypeProvider();
appUpdateTypes.Mappings[".apk"] = "application/vnd.android.package-archive";
appUpdateTypes.Mappings[".json"] = "application/json";
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(appUpdateDir),
    RequestPath = "/update/app",
    ContentTypeProvider = appUpdateTypes,
    ServeUnknownFileTypes = true,
    DefaultContentType = "application/octet-stream",
    OnPrepareResponse = ctx =>
    {
        var name = Path.GetFileName(ctx.File.Name);
        if (!name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            return;
        var safeName = name.Replace("\"", "");
        ctx.Context.Response.Headers.ContentDisposition = $"attachment; filename=\"{safeName}\"";
    }
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (builder.Configuration.GetValue("Database:SeedOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();
    await DbSchema.EnsureAsync(db);
    await DbSeed.SeedIfEmptyAsync(db);
}

app.Run();
