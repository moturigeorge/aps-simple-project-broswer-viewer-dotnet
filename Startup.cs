using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

public class Startup
{
    public Startup(IConfiguration configuration)
    {
        Configuration = configuration;
    }

    public IConfiguration Configuration { get; }

    // This method gets called by the runtime. Use this method to add services to the container.
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddControllers();
        services.AddDistributedMemoryCache();
        services.AddSession();
        services.AddHttpClient();

        var clientID = Configuration["APS_CLIENT_ID"];
        var clientSecret = Configuration["APS_CLIENT_SECRET"];
        var bucket = Configuration["APS_BUCKET"]; // Optional
        var callbackUri = Configuration["APS_CALLBACK_URI"] ?? "http://localhost:8080/api/auth/callback";

        // Parse region configuration
        var regionString = Configuration["APS_DEFAULT_REGION"] ?? "US";
        if (!Enum.TryParse<OssRegion>(regionString, true, out var region))
        {
            region = OssRegion.US;
        }

        if (string.IsNullOrEmpty(clientID) || string.IsNullOrEmpty(clientSecret))
        {
            throw new ApplicationException("Missing required environment variables APS_CLIENT_ID or APS_CLIENT_SECRET.");
        }

        var apsInstance = new APS(clientID, clientSecret, callbackUri, bucket, region);
        services.AddSingleton<APS>(apsInstance);
        services.AddSingleton<IWebhookEventService>(new WebhookEventFileService(apsInstance));
    }

    // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
    public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseDeveloperExceptionPage();
        }
        app.UseDefaultFiles();
        app.UseStaticFiles(new StaticFileOptions
        {
            // Don't cache the SPA assets — avoids stale index.html/main.js/main.css
            // after updates (browser would otherwise serve an old cached copy).
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
                ctx.Context.Response.Headers["Pragma"] = "no-cache";
                ctx.Context.Response.Headers["Expires"] = "0";
            }
        });
        app.UseSession();
        app.UseRouting();
        app.UseEndpoints(endpoints =>
        {
            endpoints.MapControllers();
        });
    }
}
