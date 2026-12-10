using System.Diagnostics;
using System.Net;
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
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.None,
        UseCookies = false,
        EnableMultipleHttp2Connections = true,
        ActivityHeadersPropagator = new ReverseProxyPropagator(DistributedContextPropagator.Current),
        ConnectTimeout = TimeSpan.FromSeconds(15.0),
    }));

app.MapForwarder("/api/{**catch-all}", "https://api", ForwarderRequestConfig.Empty, 
    HttpTransformer.Default, httpClient);

app.Run();
