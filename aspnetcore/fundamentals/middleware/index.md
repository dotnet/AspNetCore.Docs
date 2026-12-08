---
title: ASP.NET Core middleware
ai-usage: ai-assisted
description: ASP.NET Core middleware handles requests and responses through a configurable pipeline. Learn how to use Run, Map, and Use delegates, branch pipelines, and order middleware correctly.
monikerRange: '>= aspnetcore-10.0'
ms.date: 12/08/2026
---
# ASP.NET Core middleware

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]

Middleware is software that's assembled into an app pipeline to handle requests and responses. Each middleware:

* Chooses whether to pass the request to the next middleware in the pipeline.
* Can perform work before and after the next middleware in the pipeline.

Request delegates are used to build the request pipeline. The request delegates handle each HTTP request.

Configure request delegates by using the <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*>, <xref:Microsoft.AspNetCore.Builder.MapExtensions.Map*>, and <xref:Microsoft.AspNetCore.Builder.UseExtensions.Use*> extension methods. You can specify an individual request delegate inline as an anonymous method (called inline middleware) or define it in a reusable class. These inline anonymous methods or reusable classes are called *middleware* or *middleware components*. Each middleware in the request pipeline is responsible for invoking the next middleware in the pipeline or short-circuiting the pipeline. When a middleware short-circuits, it's called a *terminal middleware* because it prevents further middleware from processing the request.

For more information about the difference between request pipelines in ASP.NET Core and ASP.NET 4.x with additional middleware samples, see [Migrate HTTP modules to ASP.NET Core middleware](../../migration/fx-to-core/areas/http-modules.md).

## Role of middleware by app type

Server-side Blazor, Razor Pages, and MVC process browser requests on the server with middleware. The guidance in this article applies to these types of apps.

Standalone Blazor WebAssembly apps run entirely on the client and don't process requests with a middleware pipeline. The guidance in this article doesn't apply to standalone Blazor WebAssembly apps.

## Middleware code analysis

For more information about ASP.NET Core's compiler platform analyzers that inspect app code for quality, see [Diagnostic Code Analysis in ASP.NET Core Apps](../../diagnostics/code-analysis.md).


## Create a middleware pipeline with `WebApplication`

The ASP.NET Core request pipeline consists of a sequence of request delegates, called one after the other. The following diagram demonstrates the concept. The thread of execution follows the black arrows.

![Request processing pattern showing a request arriving, processing through three middlewares, and the response leaving the app. Each middleware runs its logic and hands off the request to the next middleware at the next() statement. After the third middleware processes the request, the request passes back through the prior two middlewares in reverse order for additional processing after their next() statements before leaving the app as a response to the client.](~/fundamentals/middleware/index/_static/request-delegate-pipeline.png)

Each delegate can perform operations before and after the next delegate. Exception-handling delegates should be called early in the pipeline, so they can catch exceptions that occur in later stages of the pipeline.

> [!NOTE]
> To experiment locally with the code examples in this section, create an ASP.NET Core app using the **ASP.NET Core Empty** project template. If using the .NET CLI, the template short name is `web` (`dotnet new web`).

The simplest ASP.NET Core app calls <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*> to set up a single terminal middleware as an anonymous function request delegate to handle requests without a request pipeline.

In the following example:

* The call to <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*?displayProperty=nameWithType> is invoked on every request and writes ":::no-loc text="Hello world!":::" to the response.
* The call to <xref:Microsoft.AspNetCore.Builder.WebApplication.Run*?displayProperty=nameWithType> at the end of the code block runs the app and blocks the calling thread until host shutdown.

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Run(async context =>
{
    await context.Response.WriteAsync("Hello world!");
});

app.Run();
```

Response when accessing the app in a browser at its launch URL:

> :::no-loc text="Hello world!":::

Chain multiple request delegates together with <xref:Microsoft.AspNetCore.Builder.UseExtensions.Use*>. The `next` parameter represents the next delegate in the pipeline. You can typically perform actions both before and after the `next` delegate.

The following example demonstrates:

* Two <xref:Microsoft.AspNetCore.Builder.UseExtensions.Use*> calls, each writing to the console:
  * Where work can be performed that can write to the response (`context.Response`, <xref:Microsoft.AspNetCore.Http.HttpResponse>).
  * Where work can be performed that doesn't write to the response after the `next` parameter is invoked.
* A terminal request delegate with a call to <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*?displayProperty=nameWithType> that writes ":::no-loc text="Hello world!":::" to the response.
* A final <xref:Microsoft.AspNetCore.Builder.UseExtensions.Use*> call, which never executes because it follows the <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*> terminal request delegate.
* A call to <xref:Microsoft.AspNetCore.Builder.WebApplication.Run*?displayProperty=nameWithType> at the end of the code block to run the app and block the calling thread until host shutdown.

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Use(async (context, next) =>
{
    Console.WriteLine("Work that can write to the response. (1)");
    await next.Invoke(context);
    Console.WriteLine("Work that doesn't write to the response. (1)");
});

app.Use(async (context, next) =>
{
    Console.WriteLine("Work that can write to the response. (2)");
    await next.Invoke(context);
    Console.WriteLine("Work that doesn't write to the response. (2)");
});

app.Run(async context =>
{
    await context.Response.WriteAsync("Hello world!");
});

app.Use(async (context, next) =>
{
    Console.WriteLine("This statement isn't reached. (3)");
    await next.Invoke(context);
    Console.WriteLine("This statement isn't reached. (3)");
});

app.Run();
```

In the app's console window when the app is run:

<!-- DOC AUTHOR NOTE: Two spaces at the ends of the first three lines
                      for newlines in the rendered article. -->

> :::no-loc text="Work that can write to the response. (1)":::
> :::no-loc text="Work that can write to the response. (2)":::
> :::no-loc text="Work that doesn't write to the response. (2)":::
> :::no-loc text="Work that doesn't write to the response. (1)":::

*Short-circuiting* the request pipeline is often desirable because it avoids unnecessary work. For example, [static file middleware](../static-files.md) can act as a *terminal middleware* by processing a request for a static file and short-circuiting the rest of the pipeline. Middleware added to the pipeline before the terminal middleware still processes code after their `next.Invoke` statements. If you don't plan to call `next.Invoke` because your goal is to terminate the pipeline, use a [`Run` delegate](#run-delegate) instead of calling the <xref:Microsoft.AspNetCore.Builder.UseExtensions.Use*> extension method.

Don't call `next.Invoke` during or after the response is sent to the client. After an <xref:Microsoft.AspNetCore.Http.HttpResponse> is started, changes result in an exception. For example, [setting headers or a response status code throw an exception](../best-practices.md#do-not-modify-the-status-code-or-headers-after-the-response-body-has-started) after the response starts. Writing to the response body after calling `next` may:

* Cause a protocol violation, such as writing more bytes to the response than the stated response's content length (`Content-Length` header value).
* Corrupt the body format, such as writing an HTML footer to a CSS file.

To determine if the response has started, check the value of <xref:Microsoft.AspNetCore.Http.HttpResponse.HasStarted>.

For more information, see [Short-circuit middleware after routing](../routing.md#short-circuit-middleware-after-routing).

## `Run` delegate

A <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*> delegate doesn't receive a `next` parameter. The first `Run` delegate always terminates the pipeline. `Run` is also a convention, and some middleware might expose `Run` methods that execute at the end of the pipeline.

Any <xref:Microsoft.AspNetCore.Builder.UseExtensions.Use*> or <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*> delegates after the first <xref:Microsoft.AspNetCore.Builder.RunExtensions.Run*> delegate aren't called.

## Branch the middleware pipeline

<xref:Microsoft.AspNetCore.Builder.MapExtensions.Map*> extensions are used as a convention to branch the request processing pipeline. <xref:Microsoft.AspNetCore.Builder.MapExtensions.Map*> branches the request pipeline based on matches of the given request path. If the request path starts with the given path, the branch executes.

In the following example, `HandleMap1` is called for requests to `/map1`, and `HandleMap2` is called for requests to `/map2`:

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Map("/map1", HandleMap1);
app.Map("/map2", HandleMap2);

app.Run(async context =>
{
    await context.Response.WriteAsync("Hello from the non-Map delegate!");
});

app.Run();

private static void HandleMap1(IApplicationBuilder app)
{
    app.Run(async context =>
    {
        await context.Response.WriteAsync("Map 1");
    });
}

private static void HandleMap2(IApplicationBuilder app)
{
    app.Run(async context =>
    {
        await context.Response.WriteAsync("Map 2");
    });
}
```

The following table shows the requests and responses using the preceding code.

Request | Response
--- | ---
`/` | :::no-loc text="Hello from the non-Map delegate.":::
`/map1` | :::no-loc text="Map 1":::
`/map2` | :::no-loc text="Map 2":::
`/map3` | :::no-loc text="Hello from the non-Map delegate.":::

When <xref:Microsoft.AspNetCore.Builder.MapExtensions.Map*> is used, the matched path segments are removed from <xref:Microsoft.AspNetCore.Http.HttpRequest.Path?displayProperty=nameWithType> and appended to <xref:Microsoft.AspNetCore.Http.HttpRequest.PathBase?displayProperty=nameWithType> for each request.

<xref:Microsoft.AspNetCore.Builder.MapExtensions.Map*> can match multiple segments at once:

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Map("/map1/segment1", HandleMultipleSegments);

app.Run(async context =>
{
    await context.Response.WriteAsync("Hello from the non-Map delegate.");
});

app.Run();

private static void HandleMultipleSegments(IApplicationBuilder app)
{
    app.Run(async context =>
    {
        await context.Response.WriteAsync("Processing '/map1/segment1'");
    });
}
```

The following table shows the requests and responses using the preceding code.

Request | Response
--- | ---
`/` | :::no-loc text="Hello from the non-Map delegate.":::
`/map1/segment1` | :::no-loc text="Processing '/map1/segment1'":::

<xref:Microsoft.AspNetCore.Builder.MapExtensions.Map*> supports nesting:

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.Map("/level1", level1App => {
    level1App.Map("/level2a", level2AApp => {
        level2AApp.Run(async context =>
        {
            await context.Response.WriteAsync("Processing '/level1/level2a'");
        });
    });
    level1App.Map("/level2b", level2BApp => {
        level2BApp.Run(async context =>
        {
            await context.Response.WriteAsync("Processing '/level1/level2b'");
        });
    });
});

app.Run(async context =>
{
    await context.Response.WriteAsync("Hello from the non-Map delegate!");
});

app.Run();
```

The following table shows the requests and responses using the preceding code.

Request | Response
--- | ---
`/` | :::no-loc text="Hello from the non-Map delegate.":::
`/level1/level2a` | :::no-loc text="Processing '/level1/level2a'":::
`/level1/level2b` | :::no-loc text="Processing '/level1/level2b'":::

<xref:Microsoft.AspNetCore.Builder.MapWhenExtensions.MapWhen*> branches the request pipeline based on the result of the given predicate. Any predicate of type `Func<HttpContext, bool>` can be used to map requests to a new branch of the pipeline. In the following example, a predicate is used to detect the presence of a query string variable named "`branch`":

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapWhen(context => context.Request.Query.ContainsKey("branch"), HandleBranch);

app.Run(async context =>
{
    await context.Response.WriteAsync("Hello from the non-Map delegate.");
});

app.Run();

private static void HandleBranch(IApplicationBuilder app)
{
    app.Run(async context =>
    {
        var branchVer = context.Request.Query["branch"];
        await context.Response.WriteAsync($"Branch used = '{branchVer}'");
    });
}
```

The following table shows the requests and responses using the preceding code.

Request | Response
--- | ---
`/` | :::no-loc text="Hello from the non-Map delegate.":::
`/?branch=main` | :::no-loc text="Branch used = 'main'":::

<xref:Microsoft.AspNetCore.Builder.UseWhenExtensions.UseWhen*> can branch the request pipeline based on the result of the given predicate. Unlike <xref:Microsoft.AspNetCore.Builder.MapWhenExtensions.MapWhen*>, the branch is rejoined to the main pipeline if it doesn't contain a terminal middleware:

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.UseWhen(context => context.Request.Query.ContainsKey("branch"),
    appBuilder => HandleBranchAndRejoin(appBuilder));

app.Run(async context =>
{
    await context.Response.WriteAsync("Hello from the non-Map delegate.");
});

app.Run();

void HandleBranchAndRejoin(IApplicationBuilder app)
{
    var logger = app.ApplicationServices.GetRequiredService<ILogger<Program>>();

    app.Use(async (context, next) =>
    {
        var branchVer = context.Request.Query["branch"];
        logger.LogInformation("Branch used = {branchVer}", branchVer.ToString());

        Console.WriteLine("Work that can write to the response.");
        await next.Invoke(context);
        Console.WriteLine("Work that doesn't write to the response.");
    });
}
```

In the preceding example, a response of ":::no-loc text="Hello from the non-Map delegate.":::" is written for all requests. If the request includes a query string variable named "`branch`," its value is logged before the main pipeline is rejoined.




## Middleware added automatically by `WebApplication`

[!INCLUDE[](~/fundamentals/middleware/includes/middleware8.md)]


## Middleware order


The order that middleware appears in the app's `Program` file defines the order in which middleware are invoked on a request with the reverse order for the response.

You have full control over the order of middleware and the ability to add custom middleware for request processing scenarios, keeping in mind that the order of middleware can be critical for security, performance, and functionality.

The following examples demonstrate middleware order for common app scenarios. Each middleware extension method is exposed on <xref:Microsoft.AspNetCore.Builder.WebApplicationBuilder> through the <xref:Microsoft.AspNetCore.Builder?displayProperty=fullName> namespace:

1. Exception and error handling
   * When the app runs in the `Development` environment:
     * Developer exception page middleware (<xref:Microsoft.AspNetCore.Builder.DeveloperExceptionPageExtensions.UseDeveloperExceptionPage*>) reports app runtime errors.
     * Database error page middleware (<xref:Microsoft.AspNetCore.Builder.DatabaseErrorPageExtensions.UseDatabaseErrorPage*>) reports database runtime errors.
   * When the app runs in the `Production` environment:
     * Exception handler middleware (<xref:Microsoft.AspNetCore.Builder.ExceptionHandlerExtensions.UseExceptionHandler*>) catches exceptions thrown in the following middlewares.
     * HTTP Strict Transport Security (HSTS) protocol middleware (<xref:Microsoft.AspNetCore.Builder.HstsBuilderExtensions.UseHsts*>) adds the `Strict-Transport-Security` header.
1. HTTPS redirection middleware (<xref:Microsoft.AspNetCore.Builder.HttpsPolicyBuilderExtensions.UseHttpsRedirection*>) redirects HTTP requests to HTTPS.
1. Static file middleware (if required, <xref:Microsoft.AspNetCore.Builder.StaticFileExtensions.UseStaticFiles*>) returns static files and short-circuits further request processing.
1. Cookie policy middleware (<xref:Microsoft.AspNetCore.Builder.CookiePolicyAppBuilderExtensions.UseCookiePolicy*>) conforms the app to the EU General Data Protection Regulation (GDPR).
1. Routing middleware (<xref:Microsoft.AspNetCore.Builder.EndpointRoutingApplicationBuilderExtensions.UseRouting*>) to route requests.
1. Authentication middleware (<xref:Microsoft.AspNetCore.Builder.AuthAppBuilderExtensions.UseAuthentication*>) attempts to authenticate the user before they're allowed access to secure resources.
1. Authorization middleware (<xref:Microsoft.AspNetCore.Builder.AuthorizationAppBuilderExtensions.UseAuthorization*>) authorizes a user to access secure resources.
1. Antiforgery middleware (<xref:Microsoft.AspNetCore.Builder.AntiforgeryApplicationBuilderExtensions.UseAntiforgery*>) adds antiforgery middleware to the pipeline <xref:Microsoft.AspNetCore.Builder.AntiforgeryApplicationBuilderExtensions.UseAntiforgery*> must be placed after calls to <xref:Microsoft.AspNetCore.Builder.AuthAppBuilderExtensions.UseAuthentication*> and <xref:Microsoft.AspNetCore.Builder.AuthorizationAppBuilderExtensions.UseAuthorization*>.
1. Session middleware (Razor Pages and MVC only, <xref:Microsoft.AspNetCore.Builder.SessionMiddlewareExtensions.UseSession*>) establishes and maintains session state. If the app uses session state, call session middleware after cookie policy middleware and before Razor Pages/MVC middleware.
1. Endpoint routing middleware
  * <xref:Microsoft.AspNetCore.Builder.RazorComponentsEndpointRouteBuilderExtensions.MapRazorComponents*> to add Razor component endpoints to the request pipeline.
  * <xref:Microsoft.AspNetCore.Builder.RazorPagesEndpointRouteBuilderExtensions.MapRazorPages*> to add Razor Pages endpoints to the request pipeline.
  * <xref:Microsoft.AspNetCore.Builder.ControllerEndpointRouteBuilderExtensions.MapControllerRoute*> to add controller endpoints to the request pipeline.


Typical Blazor Web App middleware pipeline:

```csharp
app.UseWebAssemblyDebugging(); // Development environment with client-side rendering
app.UseMigrationsEndPoint(); // Development environment with ASP.NET Core Identity

app.UseExceptionHandler("/Error", createScopeForErrors: true); // Non-Development environment
app.UseHsts(); // Non-Development environment with HTTPS protocol

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseHttpsRedirection(); // With HTTPS protocol

app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>(); // With additional extension methods for render modes

app.MapAdditionalIdentityEndpoints(); // With ASP.NET Core Identity

app.Run();
```

Typical Razor Pages/MVC middleware pipeline:

```csharp
app.UseMigrationsEndPoint(); // Development environment with ASP.NET Core Identity

app.UseExceptionHandler("/Error"); // Non-Development environment
app.UseHsts(); // Non-Development environment with HTTPS protocol

app.UseHttpsRedirection(); // With HTTPS protocol

// app.UseCookiePolicy();
app.UseRouting(); // If not called, runs at the beginning of the pipeline by default
// app.UseRateLimiter();
// app.UseRequestLocalization();
// app.UseCors();

// app.UseAuthentication(); // Called internally for ASP.NET Core Identity
app.UseAuthorization();
// app.UseSession();
// app.UseResponseCompression();
// app.UseResponseCaching();

app.MapStaticAssets();

app.MapControllerRoute(...); // For MVC controllers

app.MapRazorPages(); // For Razor Pages pages

app.MapControllers(); // With authentication in a Razor Pages app

app.Run();
```

In the preceding code:

* CORS middleware (<xref:Microsoft.AspNetCore.Builder.CorsMiddlewareExtensions.UseCors*>), authentication middleware (<xref:Microsoft.AspNetCore.Builder.AuthAppBuilderExtensions.UseAuthentication*>), and authorization middleware (<xref:Microsoft.AspNetCore.Builder.AuthorizationAppBuilderExtensions.UseAuthorization*>) must appear in the order shown.
* CORS middleware (<xref:Microsoft.AspNetCore.Builder.CorsMiddlewareExtensions.UseCors*>) must appear before response caching middleware (<xref:Microsoft.AspNetCore.Builder.ResponseCachingExtensions.UseResponseCaching*>) to add CORS headers on every request, including cached responses. For more information, see [It is not clear that UseCORS must come before UseResponseCaching (`dotnet/aspnetcore` #23218](https://github.com/dotnet/aspnetcore/issues/23218).
* Request localization middleware (<xref:Microsoft.AspNetCore.Builder.ApplicationBuilderExtensions.UseRequestLocalization*>) must appear before any middleware that might check the request culture, for example, static file middleware (<xref:Microsoft.AspNetCore.Builder.StaticFileExtensions.UseStaticFiles*>).
* Rate-limiting middleware (<xref:Microsoft.AspNetCore.Builder.RateLimiterApplicationBuilderExtensions.UseRateLimiter*>) must be called after routing middleware (<xref:Microsoft.AspNetCore.Builder.EndpointRoutingApplicationBuilderExtensions.UseRouting*>) when rate limiting endpoint-specific APIs are used. For example, if the [`[EnableRateLimiting]` attribute](xref:Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute) is used, rate-limiting middleware must be called after routing middleware. When calling only global limiters, rate-limiting middleware can be called before routing middleware.

In some scenarios, middleware has different ordering. For example, caching and compression ordering depends on the app's specification. In the following order, CPU usage might be reduced by caching the compressed response, but the app might end up caching multiple representations of a resource using different compression algorithms, such as Gzip or Brotli:

```csharp
app.UseResponseCaching();
app.UseResponseCompression();
```

Static assets are typically served early in the pipeline so that the app can short-circuit request processing to improve performance.

Authentication doesn't short-circuit unauthenticated requests. Although authentication middleware authenticates requests, authorization occurs after the framework selects a Razor component in a Blazor Web App, a page in a Razor Pages app, or a controller and action in an MVC app.





For information about Single Page Applications, see the guides for the [React](../../client-side/spa/react.md) and [Angular](../../client-side/spa/angular.md) project templates.

## Authentication and authorization middleware order

Authorization middleware evaluates the policies of the endpoint selected by routing against the user established by authentication. Calling the middleware in a different order doesn't produce an error at startup, but it changes how requests are authorized:

* <xref:Microsoft.AspNetCore.Builder.AuthorizationAppBuilderExtensions.UseAuthorization*> must be called after <xref:Microsoft.AspNetCore.Builder.EndpointRoutingApplicationBuilderExtensions.UseRouting*> and before <xref:Microsoft.AspNetCore.Builder.EndpointRoutingApplicationBuilderExtensions.UseEndpoints*>. If authorization middleware runs before routing, no endpoint is selected, so endpoint authorization metadata isn't evaluated, and requests to endpoints with authorization metadata throw an <xref:System.InvalidOperationException>. The [ASP0001](../../diagnostics/asp0001.md) analyzer warns about this configuration.
* <xref:Microsoft.AspNetCore.Builder.AuthAppBuilderExtensions.UseAuthentication*> must be called before `UseAuthorization`. If authorization middleware runs first, policies are evaluated against an unauthenticated <xref:Microsoft.AspNetCore.Http.HttpContext.User?displayProperty=nameWithType>. Built-in requirements, such as <xref:Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder.RequireAuthenticatedUser*>, fail and the request is challenged. Custom requirements that succeed for unauthenticated users allow the request, and authentication runs afterward. ASP0001 doesn't detect this configuration.
* When an app uses <xref:Microsoft.AspNetCore.Builder.WebApplication>, call both `UseAuthentication` and `UseAuthorization`, or call neither. `WebApplication` [adds each middleware automatically](#middleware-added-automatically-by-webapplication) only when the app doesn't call it, so calling only `UseAuthentication` can result in automatically added authorization middleware that runs before the app's authentication middleware. In ASP.NET Core 10, if the app calls `UseRouting` without calling `UseAuthorization`, the automatically added authorization middleware runs before routing, and requests to endpoints with authorization metadata throw an <xref:System.InvalidOperationException>.

Policies that specify authentication schemes with <xref:Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder.AddAuthenticationSchemes*> authenticate the request with those schemes during authorization, independently of where authentication middleware is placed.

## `UseCors` and `UseStaticFiles` order

For more information on ordering <xref:Microsoft.AspNetCore.Builder.CorsMiddlewareExtensions.UseCors*> and <xref:Microsoft.AspNetCore.Builder.StaticFileExtensions.UseStaticFiles*>, see [Enable Cross-Origin Requests (CORS) in ASP.NET Core](../../security/cors.md#usecors-and-usestaticfiles-order).

## Forwarded headers middleware order

Run forwarded headers middleware before other middleware to ensure that the middleware relying on forwarded headers information can consume the header values for processing. To run forwarded headers middleware after diagnostics and error handling middleware, see [forwarded headers middleware order](../../host-and-deploy/proxy-load-balancer.md#forwarded-headers-middleware-order).

## Built-in middleware

The latest release of ASP.NET Core includes the following middleware. The *UI stack* column shows the typical UI stack where the middleware is used: [All, Blazor Web App (BWA), Razor Pages and MVC (RP/MVC)]. The *Order* column provides notes on middleware placement in the request processing pipeline and under what conditions the middleware might stop request processing. When a middleware short-circuits the request processing pipeline and prevents further downstream middleware from processing a request, it's called a *terminal middleware*. For more information about short-circuiting, see the [Create a middleware pipeline with `WebApplication`](#create-a-middleware-pipeline-with-webapplication) section.

<!-- REVIEWER NOTE: I have "All" for the *UI stack* entries except:

                    MVC: RP/MVC
                    OWIN: RP/MVC
                    Output Caching: RP/MVC
                    Response Caching: RP/MVC
                    Session: RP/MVC
                    Blazor WebAssembly Debugging: Blazor Web App (CSR)
-->

| Middleware | Description | UI stack | Order |
|------------|-------------|----------|-------|
| [Antiforgery](../../security/anti-request-forgery.md) | Provides anti-request-forgery support. | All | After authentication and authorization, before endpoints. |
| [Authentication](../../security/authentication/identity.md) | Provides authentication support. | All | Before `HttpContext.User` is required. Terminal for OAuth callbacks. |
| [Authorization](xref:Microsoft.AspNetCore.Builder.AuthorizationAppBuilderExtensions.UseAuthorization*) | Provides authorization support. | All | Immediately after the authentication middleware. |
| [Cookie Policy](../../security/gdpr.md) | Tracks consent from users for storing personal information and enforces minimum standards for cookie fields, such as `secure` and `SameSite`. | All | Before middleware that issues cookies. Examples: Authentication, Session, MVC (TempData). |
| [CORS](../../security/cors.md) | Configures Cross-Origin Resource Sharing. | All | Before middleware that use CORS. <xref:Microsoft.AspNetCore.Builder.CorsMiddlewareExtensions.UseCors*> must go before <xref:Microsoft.AspNetCore.Builder.ResponseCachingExtensions.UseResponseCaching*>. For more information, see [It is not clear that UseCORS must come before UseResponseCaching (`dotnet/aspnetcore` #23218](https://github.com/dotnet/aspnetcore/issues/23218). |
| [Developer Exception Page](xref:Microsoft.AspNetCore.Diagnostics.DeveloperExceptionPageMiddleware) | Generates a page with error information that's intended for use only in the `Development` environment. | All | Before middleware that generate errors. The project templates automatically register this middleware as the first middleware in the pipeline when the environment is `Development`. |
| [Diagnostics](../error-handling.md) | Several separate middlewares that provide a developer exception page, exception handling, status code pages, and the default web page for new apps. | All | Before middleware that generate errors. Terminal for exceptions or serving the default web page for new apps. |
| [Forwarded Headers](../../host-and-deploy/proxy-load-balancer.md) | Forwards proxied headers onto the current request. | All | Before middleware that consume the updated fields. Examples: scheme, host, client IP, method. |
| [Health Check](../../host-and-deploy/health-checks.md) | Checks the health of an ASP.NET Core app and its dependencies, such as checking database availability. | All | Terminal if a request matches a health check endpoint. |
| [Header Propagation](../http-requests.md#use-header-propagation-middleware) | Propagates HTTP headers from the incoming request to the outgoing HTTP Client requests. |
| All |
| [HTTP Logging](../http-logging/index.md) | Logs HTTP Requests and Responses. | All | At the beginning of the middleware pipeline. |
| [HTTP Method Override](xref:Microsoft.AspNetCore.Builder.HttpMethodOverrideExtensions) | Allows an incoming POST request to override the method. | All | Before middleware that consume the updated method. |
| [HTTPS Redirection](../../security/enforcing-ssl.md#require-https) | Redirects all HTTP requests to HTTPS. | All | Before middleware that consume the URL. |
| [HTTP Strict Transport Security (HSTS)](../../security/enforcing-ssl.md#http-strict-transport-security-hsts-protocol) | Security enhancement middleware that adds a special response header. | All | Before responses are sent and after middleware that modify requests. Examples: Forwarded Headers, URL Rewriting. |
| [MVC](../../mvc/overview.md) | Processes requests with MVC and Razor Pages. | RP/MVC | Terminal if a request matches a route. |
| [OWIN](../owin.md) | Interop with OWIN-based apps, servers, and middleware. | RP/MVC | Terminal if the OWIN middleware fully processes the request. |
| [Output Caching](../../performance/caching/output.md) | Provides support for caching responses based on configuration. | RP/MVC | Before middleware that require caching. <xref:Microsoft.AspNetCore.Builder.EndpointRoutingApplicationBuilderExtensions.UseRouting*>, <xref:Microsoft.AspNetCore.Builder.CorsMiddlewareExtensions.UseCors*>, <xref:Microsoft.AspNetCore.Builder.AuthAppBuilderExtensions.UseAuthentication*>, and <xref:Microsoft.AspNetCore.Builder.AuthorizationAppBuilderExtensions.UseAuthorization*> must come before <xref:Microsoft.AspNetCore.Builder.OutputCacheApplicationBuilderExtensions.UseOutputCache*>. |
| [Response Caching](../../performance/caching/middleware.md) | Provides support for caching responses. This middleware requires client participation to work. Use output caching for complete server control. | RP/MVC | Before middleware that require caching. <xref:Microsoft.AspNetCore.Builder.CorsMiddlewareExtensions.UseCors*> must come before <xref:Microsoft.AspNetCore.Builder.ResponseCachingExtensions.UseResponseCaching*>. Response caching isn't typically beneficial for UI apps, such as Razor Pages, because browsers generally set request headers that prevent caching. [Output caching](../../performance/caching/output.md) benefits UI apps. |
| [Request Decompression](request-decompression.md) | Provides support for decompressing requests. | All | Before middleware that read the request body. |
| [Response Compression](../../performance/response-compression.md) | Provides support for compressing responses. | All | Before middleware that require compression. |
| [Request Localization](../localization.md) | Provides localization support. | All | Before localization sensitive middleware. Must appear after routing middleware when using <xref:Microsoft.AspNetCore.Localization.Routing.RouteDataRequestCultureProvider>. |
| [Request Timeouts](../../performance/timeouts.md) | Provides support for configuring request timeouts, global and per endpoint. | All | <xref:Microsoft.AspNetCore.Builder.RequestTimeoutsIApplicationBuilderExtensions.UseRequestTimeouts*> must come after <xref:Microsoft.AspNetCore.Builder.ExceptionHandlerExtensions.UseExceptionHandler*>, <xref:Microsoft.AspNetCore.Builder.DeveloperExceptionPageExtensions.UseDeveloperExceptionPage*>, and <xref:Microsoft.AspNetCore.Builder.EndpointRoutingApplicationBuilderExtensions.UseRouting*>. |
| [Endpoint Routing](../routing.md). | Defines and constrains request routes. | All | Terminal for matching routes. |
| [SPA](xref:Microsoft.AspNetCore.Builder.SpaApplicationBuilderExtensions.UseSpa*) | Handles all requests from this point in the middleware chain by returning the default page for the Single Page Application (SPA). | All | Appears late in the pipeline, so other middleware for serving static files, such as MVC actions, take precedence. |
| [Session](../app-state.md) | Provides support for managing user sessions. | RP/MVC | Before middleware that require Session. |
| [Static File](../static-files.md) | Provides support for serving static files and directory browsing. | All | Terminal if a request matches a file. |
| [URL Rewrite](../url-rewriting.md) | Provides support for rewriting URLs and redirecting requests. | All | Before middleware that consume the URL. |
| [W3C Logging](../w3c-logger/index.md) | Generates server access logs in the [W3C Extended Log File Format](https://www.w3.org/TR/WD-logfile.html). | All | At the beginning of the middleware pipeline. |
| [Blazor WebAssembly Debugging](../../blazor/debug.md) | Debugs Blazor Web Apps that use client-side rendering (CSR) inside Chromium developer tools. | BWA | At the beginning of the middleware pipeline. |
| [WebSockets](../websockets.md) | Enables the WebSockets protocol. | All | Before middleware that are required to accept WebSocket requests. |

## Related content

* [Lifetime and registration options (includes middleware sample)](../dependency-injection.md#lifetime-and-registration-options)
* [Write custom ASP.NET Core middleware](write.md)
* [Test ASP.NET Core middleware](../../test/middleware.md)
* [Configure gRPC-Web in ASP.NET Core](../../grpc/browser.md#grpc-web)
* [Migrate HTTP modules to ASP.NET Core middleware](../../migration/fx-to-core/areas/http-modules.md)
* [App startup in ASP.NET Core](../startup.md)
* [Request Features in ASP.NET Core](../request-features.md)
* [Factory-based middleware activation in ASP.NET Core](extensibility.md)
* [Middleware activation with a third-party container in ASP.NET Core](extensibility-third-party-container.md)
* [APIs overview](../apis.md)
