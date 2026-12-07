using Microsoft.Extensions.ServiceDiscovery.Http;
using Yarp.ReverseProxy.Forwarder;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServiceDiscovery();
builder.Services.AddHttpForwarderWithServiceDiscovery();

var app = builder.Build();

var factory = 
    app.Services.GetRequiredService<IServiceDiscoveryHttpMessageHandlerFactory>();

using var httpClient = 
    new HttpMessageInvoker(factory.CreateHandler(new SocketsHttpHandler
    {
        UseProxy = false,
        UseCookies = false,
        AllowAutoRedirect = false,
        ActivityHeadersPropagator = new ReverseProxyPropagator(
            System.Diagnostics.DistributedContextPropagator.Current),
        ConnectTimeout = TimeSpan.FromSeconds(15),
    }));

app.MapForwarder("/api/{**catch-all}", "https://api", ForwarderRequestConfig.Empty, 
    HttpTransformer.Default, httpClient);

app.Run();
