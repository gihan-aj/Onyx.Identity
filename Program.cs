using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Onyx.Identity.Data;
using Onyx.Identity.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// --- CONFIGURE DATABASE AND IDENTITY ---
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(connectionString);
    options.UseOpenIddict();
});
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

// --- CONFIGURE OPENIDDICT ---
builder.Services.AddOpenIddict()
    .AddCore(options =>
    {
        options.UseEntityFrameworkCore()
            .UseDbContext<ApplicationDbContext>();
    })
    .AddServer(options =>
    {
        options.SetAuthorizationEndpointUris("/connect/authorize")
            .SetTokenEndpointUris("/connect/token")
            .SetUserInfoEndpointUris("/connect/userinfo");

        // Most common and secure flow for web applications
        // TODO - flows like client credentials
        options.AllowAuthorizationCodeFlow();

        // Register the signing and encryption credentials.
        // For development, we use temporary keys. For production, a real certificate should be used.
        options.AddDevelopmentEncryptionCertificate()
            .AddDevelopmentSigningCertificate();

        // Regsiter the ASP.NET Core host and configure it to custom-fit OpenIddict.
        options.UseAspNetCore()
            .EnableAuthorizationEndpointPassthrough()
            .EnableTokenEndpointPassthrough()
            .EnableUserInfoEndpointPassthrough();
    })
    // This allows the API to accept tokens issued by this server.
    .AddValidation(options =>
    {
        // Import the configuration from the local OpenIddict server instance.
        options.UseLocalServer();
        // Register the ASP.NET Core host.
        options.UseAspNetCore();
    });

// --- CONFIGURE GENERAL SERVICES & PIPELINE ---
builder.Services.AddControllersWithViews();

builder.Services.AddTransient<TestData>();

var app = builder.Build();

// --- SEED THE DATABASE WITH TEST DATA ---
using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<TestData>();
    await seeder.SeedAsync();
}
    
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseDeveloperExceptionPage();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Required for serving login page CSS/JS

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapDefaultControllerRoute();

app.Run();