using System.Security.Cryptography.X509Certificates;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

// API'yi aynı origin üzerinden vekille (HTTPS + kamera için)
builder.Services.AddReverseProxy()
    .LoadFromMemory(
        new[]
        {
            new Yarp.ReverseProxy.Configuration.RouteConfig
            {
                RouteId = "api",
                ClusterId = "apiCluster",
                Match = new Yarp.ReverseProxy.Configuration.RouteMatch { Path = "/api/{**catch-all}" }
            }
        },
        new[]
        {
            new Yarp.ReverseProxy.Configuration.ClusterConfig
            {
                ClusterId = "apiCluster",
                Destinations = new Dictionary<string, Yarp.ReverseProxy.Configuration.DestinationConfig>
                {
                    ["d1"] = new() { Address = "http://127.0.0.1:5027/" }
                }
            }
        });

var pfxPath = Path.Combine(builder.Environment.ContentRootPath, "certs", "kantin.pfx");
if (File.Exists(pfxPath))
{
    builder.WebHost.ConfigureKestrel(options =>
    {
        options.ListenAnyIP(5011); // HTTP (PC)
        options.ListenAnyIP(7159, listen =>
        {
            listen.UseHttps(X509CertificateLoader.LoadPkcs12FromFile(pfxPath, "kantin123"));
        });
    });
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseRouting();
app.UseAuthorization();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        if (ctx.File.Name.EndsWith(".js", StringComparison.OrdinalIgnoreCase))
            ctx.Context.Response.ContentType = "application/javascript; charset=utf-8";
    }
});
app.MapStaticAssets();
app.MapReverseProxy();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
