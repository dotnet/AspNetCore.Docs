---
title: Response caching in ASP.NET Core
description: Learn how to use response caching to lower bandwidth requirements and increase performance of ASP.NET Core apps.
monikerRange: '>= aspnetcore-10.0'
ms.date: 05/05/2026

# customer intent: As an ASP.NET developer, I want to use response caching in ASP.NET Core, so I can reduce bandwidth requirements and increase performance of my apps.
---
# Response caching in ASP.NET Core

By [Rick Anderson](https://twitter.com/RickAndMSFT) and [Kirk Larkin](https://twitter.com/serpent5)


Response caching reduces the number of requests a client or proxy makes to a web server. Response caching also reduces the amount of work the web server performs to generate a response. Response caching is set in headers.

The [ResponseCache attribute](#responsecache-attribute) sets response caching headers. Clients and intermediate proxies should honor the headers for caching responses under the [RFC 9111: HTTP Caching](https://www.rfc-editor.org/rfc/rfc9111) specification.

For server-side caching that follows the HTTP 1.1 Caching specification, use [response caching middleware](middleware.md). The middleware can use the <xref:Microsoft.AspNetCore.Mvc.ResponseCacheAttribute> properties to influence server-side caching behavior.

[!INCLUDE[](~/includes/response-caching-mid.md)]

[View or download sample code](https://github.com/dotnet/AspNetCore.Docs/tree/main/aspnetcore/performance/caching/response/samples) ([how to download](../../fundamentals/index.md#how-to-download-a-sample))

## HTTP-based response caching

The [RFC 9111: HTTP Caching](https://www.rfc-editor.org/rfc/rfc9111) specification describes how internet caches should behave. The primary HTTP header used for caching is [Cache-Control](https://www.rfc-editor.org/rfc/rfc9111#field.cache-control), which is used to specify cache directives. The directives control caching behavior as requests make their way from clients to servers and responses make their way from servers back to clients. Requests and responses move through proxy servers, and proxy servers must also conform to the HTTP 1.1 Caching specification.

Common `Cache-Control` directives are shown in the following table.

| Directive                                                                            | Action |
| ------------------------------------------------------------------------------------ | ------ |
| [public](https://www.rfc-editor.org/rfc/rfc9111#cache-response-directive.public)     | A cache can store the response. |
| [private](https://www.rfc-editor.org/rfc/rfc9111#cache-response-directive.private)   | A shared cache must not store the response. A private cache can store and reuse the response. |
| [max-age](https://www.rfc-editor.org/rfc/rfc9111#cache-response-directive.max-age)   | The client doesn't accept a response whose age is greater than the specified number of seconds. Examples: `max-age=60` (60 seconds), `max-age=2592000` (one month) |
| [no-cache](https://www.rfc-editor.org/rfc/rfc9111#cache-response-directive.no-cache) | **On requests**: A cache must not use a stored response to satisfy the request. The origin server regenerates the response for the client, and the middleware updates the stored response in its cache.<br><br>**On responses**: The response must not be used for a subsequent request without validation on the origin server. |
| [no-store](https://www.rfc-editor.org/rfc/rfc9111#cache-response-directive.no-store) | **On requests**: A cache must not store the request.<br><br>**On responses**: A cache must not store any part of the response. |

Other cache headers that play a role in caching are shown in the following table.

| Header                                                          | Function |
| --------------------------------------------------------------- | -------- |
| [Age](https://www.rfc-editor.org/rfc/rfc9111#field.age)         | Provides an estimate of the amount of time in seconds since the response was generated or successfully validated at the origin server. |
| [Expires](https://www.rfc-editor.org/rfc/rfc9111#field.expires) | Specifies the time after which the response is considered stale. |
| [Pragma](https://www.rfc-editor.org/rfc/rfc9111#field.pragma)   | Exists for backwards compatibility with HTTP 1.0 caches for setting `no-cache` behavior. If the `Cache-Control` header is present, the `Pragma` header is ignored. |
| [Vary](https://www.rfc-editor.org/rfc/rfc9110#field.vary)       | Specifies that a cached response must not be sent unless all of the `Vary` header fields match in both the cached response's original request and the new request. |

## HTTP-based caching respects request Cache-Control directives

The [RFC 9111: HTTP Caching (Section 5.2. Cache-Control)](https://www.rfc-editor.org/rfc/rfc9111#field.cache-control) specification requires a cache to honor a valid `Cache-Control` header sent by the client. A client can make requests with a `no-cache` header value and force the server to generate a new response for every request.

Always honoring client `Cache-Control` request headers makes sense if you consider the goal of HTTP caching. Under the official specification, caching is meant to reduce the latency and network overhead of satisfying requests across a network of clients, proxies, and servers. It isn't necessarily a way to control the load on an origin server.

There's no developer control over this caching behavior when using the [response caching middleware](middleware.md) because the middleware adheres to the official caching specification. .NET 7 and later includes support for *output caching* to better control server load. For more information, see [Output caching](overview.md#output-caching).

## ResponseCache attribute

The <xref:Microsoft.AspNetCore.Mvc.ResponseCacheAttribute> class specifies the parameters necessary for setting appropriate headers in response caching.

> [!WARNING]
> Disable caching for content that contains information for authenticated clients. Caching should only be enabled for content that doesn't change based on a user's identity or whether a user is signed in.

The <xref:Microsoft.AspNetCore.Mvc.CacheProfile.VaryByQueryKeys> property varies the stored response by the values of the given list of query keys. When a single value of the wildcard asterisk (`*`) is provided, the middleware varies responses by all request query string parameters.

[Response caching middleware](middleware.md) must be enabled to set the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.VaryByQueryKeys> property. Otherwise, a runtime exception is thrown. There isn't a corresponding HTTP header for the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.VaryByQueryKeys> property. The property is an HTTP feature handled by response caching middleware. For the middleware to serve a cached response, the query string and query string value must match a previous request. For example, consider the sequence of requests and results shown in the following table.

| Request                          | Returned from                    |
| -------------------------------- | ------------------------- |
| `http://example.com?key1=value1` | Server |
| `http://example.com?key1=value1` | Middleware |
| `http://example.com?key1=NewValue` | Server |

The server returns the first request and the middleware caches the request. The middleware returns the second request because the query string matches the previous (first) request. The third request isn't in the middleware cache because the query string value doesn't match a previous request.

The <xref:Microsoft.AspNetCore.Mvc.ResponseCacheAttribute> class is used to configure and create (via the <xref:Microsoft.AspNetCore.Mvc.Filters.IFilterFactory> interface) a `Microsoft.AspNetCore.Mvc.Internal.ResponseCacheFilter`. The `ResponseCacheFilter` performs the work of updating the appropriate HTTP headers and features of the response. The filter:

* Removes any existing headers for `Vary`, `Cache-Control`, and `Pragma`.
* Writes out the appropriate headers based on the properties set in the <xref:Microsoft.AspNetCore.Mvc.ResponseCacheAttribute>.
* Updates the response caching HTTP feature if the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.VaryByQueryKeys> property is set.

### Vary header

This header is only written when the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.VaryByHeader> property is set. The property is set to the `Vary` property's value. The following sample uses the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.VaryByHeader> property:

[!code-csharp[](response/samples/6.x/WebRC/Controllers/TimeController.cs?name=snippet)]

View the response headers with Fiddler or another tool. The response headers include:

```text
Cache-Control: public,max-age=30
Vary: User-Agent
```

The preceding code requires adding the response caching middleware services <xref:Microsoft.Extensions.DependencyInjection.ResponseCachingServicesExtensions.AddResponseCaching*> method to the service collection. The code configures the app to use the middleware with the <xref:Microsoft.AspNetCore.Builder.ResponseCachingExtensions.UseResponseCaching*> extension method. 

[!code-csharp[](response/samples/6.x/WebRC/Program.cs?name=snippet&highlight=4,13)]

### NoStore and Location.None properties

The <xref:Microsoft.AspNetCore.Mvc.CacheProfile.NoStore> property overrides most of the other properties. When this property is set to `true`, the `Cache-Control` header is set to `no-store`. If the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Location> property is set to `None`:

* The `Cache-Control` header is set to `no-store,no-cache`.
* The `Pragma` header is set to `no-cache`.

If the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.NoStore> property is set to `false` and the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Location> property is set to `None`, the `Cache-Control` and `Pragma` headers are set to `no-cache`.

The <xref:Microsoft.AspNetCore.Mvc.CacheProfile.NoStore> property is typically set to `true` for error pages. The following code produces response headers that instruct the client not to store the response.

[!code-csharp[](response/samples/6.x/WebRC/Controllers/TimeController.cs?name=snippet2)]

The preceding code includes the following headers in the response:

```text
Cache-Control: no-store,no-cache
Pragma: no-cache
```

To apply the <xref:Microsoft.AspNetCore.Mvc.ResponseCacheAttribute> to all of the app's MVC controller or Razor Pages page responses, add the attribute with an [MVC filter](../../mvc/controllers/filters.md) or [Razor Pages filter](../../razor-pages/filter.md).

In an MVC app, add the following code:

```csharp
builder.Services.AddControllersWithViews().AddMvcOptions(options => 
    options.Filters.Add(
        new ResponseCacheAttribute
        {
            NoStore = true, 
            Location = ResponseCacheLocation.None
        }));
```

For an approach that applies to Razor Pages apps, see [GitHub dotnet/aspnetcore issue #18890)](https://github.com/dotnet/aspnetcore/issues/18890#issuecomment-584290537) - _Adding ResponseCacheAttribute to MVC global filter list does not apply to Razor Pages_. The comment example in the issue applies to ASP.NET Core apps that predate the release of [Minimal APIs](../../fundamentals/minimal-apis.md) (ASP.NET Core version 6.0). For apps that target version 6.0 and later, change the service registration used in the example to `builder.Services.AddSingleton...` in the _Program.cs_ file.

### Location and Duration properties

To enable caching, the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Duration> property must be set to a positive value and <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Location> must be either `Any` (the default) or `Client`. The framework sets the `Cache-Control` header to the location value followed by the `max-age` of the response.

The <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Location> property options of `Any` and `Client` translate into `Cache-Control` header values of `public` and `private`, respectively. As noted in the [NoStore and Location.None](#nostore-and-locationnone-properties) section, setting the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Location> property to `None` sets both the `Cache-Control` and `Pragma` headers to `no-cache`.

The `Location.Any` (`Cache-Control` set to `public`) property setting indicates that the *client or any intermediate proxy* can cache the value, including [response caching middleware](middleware.md).

The `Location.Client` (`Cache-Control` set to `private`) property setting indicates that *only the client* can cache the value. No intermediate cache should cache the value, including [response caching middleware](middleware.md).

Cache control headers provide guidance to clients and intermediary proxies about when and how to cache responses. There's no guarantee that clients and proxies honor the [RFC 9111: HTTP Caching](https://www.rfc-editor.org/rfc/rfc9111) specification. [Response caching middleware](middleware.md) always follows the caching rules laid out by the specification.

The following example shows the headers produced by setting the <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Duration> property and leaving the default <xref:Microsoft.AspNetCore.Mvc.CacheProfile.Location> property value:

[!code-csharp[](response/samples/6.x/WebRC/Controllers/TimeController.cs?name=snippet3)]

The preceding code includes the following headers in the response:

```text
Cache-Control: public,max-age=10
```

### Cache profiles

Instead of duplicating response cache settings on many controller action attributes, cache profiles can be configured as options when setting up MVC pages or Razor Pages. Values found in a referenced cache profile are used as the defaults by the <xref:Microsoft.AspNetCore.Mvc.ResponseCacheAttribute>. Any properties specified on the attribute override the referenced cache profile values.

The following example shows a 30-second cache profile:

[!code-csharp[](response/samples/6.x/WebRC/Program.cs?name=snippet2&highlight=5-13,22)]

The following code references the `Default30` cache profile:

[!code-csharp[](response/samples/6.x/WebRC/Controllers/Time2Controller.cs?name=snippet&highlight=2)]

The resulting header response by the `Default30` cache profile includes:

```text
Cache-Control: public,max-age=30
```

You can apply the [[ResponseCache](xref:Microsoft.AspNetCore.Mvc.ResponseCacheAttribute)] attribute to Razor Pages, MVC controllers, and MVC action methods.

In Razor Pages, you can't apply attributes to handler methods because browsers used with UI apps prevent response caching. In an MVC action method, the method-level attributes override the settings specified in class-level attributes.

The following code applies the `[ResponseCache]` attribute at the controller level and method level:

[!code-csharp[](response/samples/6.x/WebRC/Controllers/TimeController.cs?name=snippet4&highlight=2,17)]

## Related content

* [Storing Responses in Caches - RFC 9111: HTTP Caching (Section 3)](https://www.rfc-editor.org/rfc/rfc9111.html#name-storing-responses-in-caches)
* [Cache-Control - RFC 9111: HTTP Caching (Section 5.2)](https://www.rfc-editor.org/rfc/rfc9111.html#field.cache-control)
* [Cache in-memory in ASP.NET Core](memory.md)
* [Distributed caching in ASP.NET Core](distributed.md)
* [Response caching middleware in ASP.NET Core](middleware.md)
