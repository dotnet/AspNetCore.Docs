---
title: Request path normalization in ASP.NET Core
ai-usage: ai-assisted
author: DeagleGross
description: Learn how Kestrel and other ASP.NET Core servers decode and normalize the request path, how this differs from reverse proxies, and how to harden apps that make security decisions based on the path.
monikerRange: '>= aspnetcore-8.0'
ms.author: dmkorolev
ms.date: 12/03/2026
uid: fundamentals/servers/kestrel/request-path-normalization
---
# Request path normalization in ASP.NET Core

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]

The same resource can be addressed by many different request targets: `/docs/a.txt`, `/docs/./a.txt`, `/x/../docs/a.txt`, and `/docs/%61.txt` all name the same file. Before your app sees a request, the server decodes and normalizes the request target into <xref:Microsoft.AspNetCore.Http.HttpRequest.Path?displayProperty=nameWithType>. Routing, static files, path-based middleware branching, and your own code all work on that normalized value.

Path normalization matters for security whenever two components make decisions about the same request based on different representations of its path. For example, a reverse proxy might block `/admin` while the app behind it routes a slightly different request target to the `/admin` endpoint. It also matters when an app maps the path to the file system, where characters such as `\` and `:` have meanings that they don't have in a URL.

This article describes:

* How Kestrel turns the raw request target into `Request.Path`, and which inputs it accepts, rejects, or leaves unchanged.
* How HTTP.sys and IIS differ from Kestrel.
* How ASP.NET Core differs from common reverse proxies and web servers, and why those differences matter.
* How to use the framework safely for different kinds of apps.
* Middleware and helpers that apps can use to reject ambiguous request paths.

For other Kestrel security behavior, see [Security considerations for the ASP.NET Core Kestrel web server](security-considerations.md).

## The raw target and the request path

Every request has two representations of its target.

| Property | Example | Description |
|---|---|---|
| <xref:Microsoft.AspNetCore.Http.Features.IHttpRequestFeature.RawTarget?displayProperty=nameWithType> | `/a/%2e%2e/b%2Fc?x=1` | The request target exactly as the client sent it, including the query string. |
| `HttpRequest.Path.Value` | `/b%2Fc` | The path after the server decoded and normalized it. |

The framework makes all routing and matching decisions using `Request.Path`, not the raw target. Read the raw target from the request feature:

```csharp
var rawTarget = context.Features.Get<IHttpRequestFeature>()?.RawTarget;
```

## How Kestrel normalizes the request path

Kestrel processes the path the same way for HTTP/1.1, HTTP/2, and HTTP/3:

1. **Reject invalid input.** Kestrel rejects the request with `400 Bad Request` (HTTP/1.1) or resets the stream (HTTP/2 and HTTP/3) when the path contains:
   * A null character, either raw or encoded as `%00`.
   * Raw non-ASCII bytes. Non-ASCII characters must be percent-encoded as UTF-8.
   * For HTTP/2 and HTTP/3, any raw character outside the range `0x20`–`0x7E`.
1. **Percent-decode once.** Kestrel decodes each `%XX` sequence and interprets the result as UTF-8, with two exceptions:
   * `%2F` (`/`) is never decoded, because decoding it would turn data into a path separator.
   * Sequences that aren't valid UTF-8, such as overlong encodings like `%C0%AF`, are left encoded.
1. **Remove dot segments.** Kestrel removes `.` and `..` segments as described in [RFC 3986 section 5.2.4](https://www.rfc-editor.org/rfc/rfc3986#section-5.2.4). This step runs *after* decoding, so `%2e%2e` is treated the same as `..`. Only `/` is treated as a segment separator.

Kestrel doesn't perform any other normalization. In particular, it doesn't merge repeated slashes, change case, apply Unicode normalization, or give special meaning to `;` or `\`.

The following table shows the resulting `Request.Path.Value` for several origin-form request targets.

| Request target | `Request.Path.Value` | Notes |
|---|---|---|
| `/a/../b` | `/b` | Dot segment removed. |
| `/a/%2e%2e/b` | `/b` | Decoded first, then removed. |
| `/a/.%2e/b` | `/b` | Mixed encoded and unencoded dots are also removed. |
| `/../../x` | `/x` | The path can't move above the root. |
| `/a%2Fb` | `/a%2Fb` | Encoded slash stays encoded. |
| `/a%252Fb` | `/a%2Fb` | `%25` decodes to `%`, so the result looks like an encoded slash. |
| `/a/..%2Fb` | `/a/..%2Fb` | `..%2Fb` isn't a dot segment, so nothing is removed. |
| `/a%5C..%5Cb` or `/a\..\b` | `/a\..\b` | `\` is an ordinary character, not a separator. |
| `//admin` | `//admin` | Repeated slashes are preserved. |
| `/a//../b` | `/a/b` | `..` removes the empty segment between the slashes, not `a`. |
| `/a%0Ab` | `/a` + line feed + `b` | Encoded control characters are decoded. |
| `/caf%C3%A9` | `/café` | Valid UTF-8 is decoded. |
| `/a%C0%AFb` | `/a%C0%AFb` | Invalid UTF-8 stays encoded. |

### Absolute-form request targets

HTTP/1.1 clients can send the full URL as the request target, for example `GET http://contoso.com/a/b HTTP/1.1`. Clients normally send this form only to proxies, but servers must accept it.

Kestrel parses absolute-form targets with <xref:System.Uri?displayProperty=fullName> before it computes `Request.Path`, so the guarantees for origin-form targets don't necessarily apply. Depending on the version, `Request.Path` for an absolute-form target can differ from the equivalent origin-form target. For example:

* `%2F` can be decoded to `/`.
* `\` can be treated as a path separator, so `GET http://contoso.com/a\..\b HTTP/1.1` can produce `/b`, while `GET /a\..\b HTTP/1.1` produces `/a\..\b`.

Don't rely on absolute-form targets being normalized in the same way as origin-form targets. Apps that aren't proxies can reject or validate them. The middleware in [Reject ambiguous request paths](#reject-ambiguous-request-paths) validates both forms.

## Behaviors to be aware of

### Encoded slashes stay encoded

Because `%2F` isn't decoded, `/a%2Fb` and `/a/b` are different paths. Routing treats `/a%2Fb` as a single segment, and route values keep the encoded form. For the route template `/files/{name}`, a request to `/files/a%2Fb` matches and `name` is `a%2Fb`.

`Request.Path` can't tell you whether `%2F` came from the client as `%2F` or as `%252F`, because both produce the same value. If your app needs to distinguish them, inspect the raw target, or reject `%25` in the path.

### Backslashes are data, not separators

Kestrel treats `\` (and `%5C`, which decodes to `\`) as an ordinary character. However:

* Windows file APIs treat `\` as a directory separator.
* Some browsers and client libraries convert `\` to `/` before they send a request, while others don't.
* HTTP.sys and IIS can treat `\` as a separator when splitting `PathBase` from `Path`. For more information, see [Other ASP.NET Core servers](#other-aspnet-core-servers).

Code that compares a path to a prefix such as `/admin/` doesn't recognize `/admin\` or `/admin%5C` as being under that prefix. Code that passes the same path to the file system on Windows does.

### Empty segments are preserved

Kestrel doesn't merge `//` into `/`. An empty segment counts as a segment when dot segments are removed, so `/a//../b` becomes `/a/b`. Servers and proxies that merge slashes before they resolve `..` produce `/b` for the same request. Both results are valid, but a component that sees `/b` and a component that sees `/a/b` might make different decisions about the same request.

### The path is decoded exactly once

`Request.Path` has already been decoded. Decoding it again can produce characters that weren't in the request:

* `/a/%252e%252e/b` arrives as `/a/%2e%2e/b`. Decoding again produces `/a/../b`, which a file system or a downstream server resolves to `/b`.
* `/a%252Fb` arrives as `/a%2Fb`. Decoding again produces `/a/b`.

Don't decode `Request.Path` or route values again. APIs such as <xref:Microsoft.AspNetCore.Http.PathString.FromUriComponent*?displayProperty=nameWithType>, <xref:System.Uri.UnescapeDataString*?displayProperty=nameWithType>, and <xref:System.Net.WebUtility.UrlDecode*?displayProperty=nameWithType> all decode their input. Be careful with any code or configuration that reads the path, changes it, and assigns it back, such as URL rewrite rules or custom middleware. Each step that converts between the escaped and unescaped forms of the path can decode it again.

Use `Request.Path.Value` for comparisons and decisions. `Request.Path.ToString()` returns an escaped form that's intended for building URLs.

### Control characters

HTTP/1.1 requests can contain raw control characters such as `0x1B` (ESC) in the path. For more information, see [Request line validation](security-considerations.md#request-line-validation). For all protocols, percent-encoded control characters such as `%0A` are decoded into `Request.Path`. Treat the path as untrusted when you write it to logs, headers, or other output.

### Case sensitivity

Kestrel doesn't change the case of the path. Routing and <xref:Microsoft.AspNetCore.Http.PathString.StartsWithSegments*?displayProperty=nameWithType> compare paths case-insensitively by default, but <xref:System.String.StartsWith*?displayProperty=nameWithType> and `==` compare case-sensitively. A check such as `path.StartsWith("/admin")` doesn't match `/Admin`, but routing still sends `/Admin` to the `/admin` endpoint.

## Other ASP.NET Core servers

### HTTP.sys

HTTP.sys parses each request before the app sees it. HTTP.sys produces a canonicalized ("cooked") URL in which `%2F` is decoded to `/`. Because that changes the meaning of the path, the [HTTP.sys server](../httpsys.md) ignores the cooked path and builds `Request.Path` from the raw URL instead:

* It percent-decodes valid UTF-8 sequences, except `%2F`.
* It doesn't accept encoded null characters.
* It removes dot segments by using the same algorithm as Kestrel.

When the server splits `PathBase` from `Path` and the request doesn't start with the registered URL prefix exactly, it can treat `\` and `%2F` in the request as equivalent to `/` in the prefix.

HTTP.sys itself selects the request queue and applies its own validation based on its view of the URL, before the app runs.

### IIS

With [in-process hosting](../../../host-and-deploy/iis/in-process-hosting.md), the ASP.NET Core IIS server computes `Request.Path` from the raw URL in the same way as the HTTP.sys server. IIS native features run before the app and use the URL as IIS canonicalized it. These features include request filtering, URL authorization, `<location>` configuration, and the IIS URL Rewrite module. The URL that those features evaluate isn't always the same as `Request.Path`. For example, the IIS features see `%2F` as `/`.

With [out-of-process hosting](../../../host-and-deploy/iis/out-of-process-hosting.md), the ASP.NET Core Module forwards the request to Kestrel by using the URL as IIS canonicalized it, not the raw URL that the client sent. Kestrel then applies its own normalization to the forwarded URL. As a result, IIS native features and the app evaluate similar paths, but some information from the original request is lost before the app sees it. For example, `%2F` reaches the app as `/`, so the app can't distinguish an encoded slash from a path separator.

The same request can therefore produce a different `Request.Path` in in-process hosting than in out-of-process hosting. If you switch hosting models, retest any behavior that depends on the exact form of the path.

Don't use IIS URL-based configuration as the only protection for endpoints that the ASP.NET Core app serves. Use ASP.NET Core authorization instead.

### TestServer

`TestServer` doesn't run a server's request-target parser. Path handling in integration tests can differ from Kestrel, HTTP.sys, and IIS. Test path normalization behavior against the server that you deploy.

## Comparison with other web servers and proxies

Servers and proxies make different choices about path normalization. The following table summarizes the default behavior of some common servers at the time of writing. It illustrates how servers differ. It doesn't guarantee how any server behaves, and the behavior of servers other than ASP.NET Core can change in later versions or with different configuration.

| Server | `%2F` in the path | Dot segments | Repeated slashes | `\` |
|---|---|---|---|---|
| Kestrel | Kept encoded | Removed after decoding | Kept | Ordinary character |
| HTTP.sys and IIS in-process (ASP.NET Core `Request.Path`) | Kept encoded | Removed after decoding | Kept | Ordinary character in `Path` |
| [nginx](https://nginx.org/en/docs/http/ngx_http_core_module.html#location) | Decoded to `/` before `location` matching | Removed after decoding | Merged (`merge_slashes on`) | Ordinary character |
| [Apache HTTP Server](https://httpd.apache.org/docs/2.4/mod/core.html#allowencodedslashes) | Rejected with `404` (`AllowEncodedSlashes Off`) | Removed | Merged (`MergeSlashes ON`) | `%5C` rejected on Windows |
| [Apache Tomcat](https://tomcat.apache.org/tomcat-11.0-doc/config/http.html) | Rejected with `400` (`encodedSolidusHandling="reject"`) | Removed | — | Not a separator (`allowBackslash="false"`); `%5C` decoded |

Behavior marked with "—" isn't described in this article. For the behavior of a specific version, see the server's documentation.

### Parser differentials

A *parser differential* happens when two components interpret the same request differently. The most common example is a reverse proxy that enforces access rules on its normalized path but forwards the original request target to the app.

Consider nginx in front of an ASP.NET Core app:

```nginx
location /internal/ {
    deny all;
}

location / {
    proxy_pass http://127.0.0.1:5000;
}
```

When `proxy_pass` doesn't include a URI, nginx [forwards the request URI in the same form that the client sent it](https://nginx.org/en/docs/http/ngx_http_proxy_module.html#proxy_pass). For a request to `/internal//../reports`:

1. nginx merges the slashes and resolves `..`, producing `/reports`. That path doesn't match `location /internal/`, so nginx forwards the request.
1. Kestrel receives `/internal//../reports`. The `..` removes the empty segment, producing `/internal/reports`.

The deny rule in the proxy didn't apply to the request that the app processed.

To avoid parser differentials:

* Make access decisions in the app, on the same `Request.Path` that selects the endpoint. Treat proxy rules as an additional layer, not as the only layer.
* If the proxy must enforce path-based rules, configure it to forward the path that it evaluated. For nginx, specify a URI in `proxy_pass`, such as `proxy_pass http://127.0.0.1:5000/;`. This approach changes what the app receives. For example, nginx forwards `%2F` as `/`.
* Reject ambiguous request paths in both the proxy and the app. For an app-side implementation, see [Reject ambiguous request paths](#reject-ambiguous-request-paths).

## Guidance by app type

How strict an app needs to be depends on what it does with the path.

### APIs and apps that use the path only for routing

When the path only selects an endpoint, normalization differences can't change which file is read. They can still change which endpoint runs, or whether a path-based check applies.

* Apply authorization to endpoints with [ASP.NET Core authorization](../../../security/authorization/introduction.md), such as `[Authorize]` or <xref:Microsoft.AspNetCore.Builder.AuthorizationEndpointConventionBuilderExtensions.RequireAuthorization*>. Endpoint authorization runs after routing, so it applies to the endpoint that actually runs, whatever the request target looked like.
* Avoid middleware that allows or denies requests by comparing `Request.Path` to a string. If you need a path check, use <xref:Microsoft.AspNetCore.Http.PathString.StartsWithSegments*?displayProperty=nameWithType>, which compares whole segments and ignores case by default.
* Don't decode route values again. If a route value must contain `/`, either use a catch-all parameter (`{**path}`) or explicitly decode `%2F` in that one value.
* Consider rejecting dot segments, empty segments, encoded backslashes, and double encoding. Legitimate clients rarely send them: browsers and <xref:System.Net.Http.HttpClient> resolve dot segments before they send a request.

### Apps that map the path to the file system

Apps that serve files or build file system paths from the request need the strictest handling. In addition to the guidance for APIs:

* Serve files through <xref:Microsoft.Extensions.FileProviders.PhysicalFileProvider> or [static file middleware](../../static-files.md), not by passing the path to `File` APIs directly. `PhysicalFileProvider` rejects absolute paths and paths that leave the root directory, and by default it excludes hidden, system, and dot-prefixed files.
* If you must build a file system path yourself:
  * Use <xref:System.IO.Path.Join*?displayProperty=nameWithType>, not <xref:System.IO.Path.Combine*?displayProperty=nameWithType>. `Path.Combine` discards the root directory when the second argument is rooted, for example `/etc/passwd` or `C:\Windows`.
  * Canonicalize the result with <xref:System.IO.Path.GetFullPath*?displayProperty=nameWithType>, then confirm that it's under the root directory. For an example, see [Resolve file system paths safely](#resolve-file-system-paths-safely).
  * `GetFullPath` doesn't resolve symbolic links. Don't allow untrusted content to create links under the root directory.
* Reject `\` and `%5C`, because Windows treats `\` as a separator.
* On Windows, reject `:`. It selects a drive or an NTFS alternate data stream, for example `file.txt::$DATA`.
* Don't block files by name. On Windows, `secret.txt`, `SECRET.TXT`, `secret.txt.`, and `secret.txt::$DATA` can all open the same file. Use a list of allowed files or directories instead.

### Gateways and reverse proxies

Apps that forward requests, for example with [YARP](https://github.com/dotnet/yarp), must forward the same path that they authorized. If the gateway authorizes on `Request.Path` but forwards the raw target, or the reverse, the backend can see a different path. Reject ambiguous paths at the gateway so that the gateway and the backend can't disagree about them.

### Apps behind a proxy, WAF, or IIS URL rules

When an upstream component enforces path-based rules:

* Don't assume that the upstream component and the app normalize the path in the same way. Check the table in [Comparison with other web servers and proxies](#comparison-with-other-web-servers-and-proxies).
* Enforce authorization in the app as well.
* Reject ambiguous paths in the app, so that a request that passes the upstream rules because it was normalized differently is rejected in the app.

## Harden request path handling

ASP.NET Core doesn't include middleware that rejects ambiguous request paths. The following examples show how to implement it in an app. Adapt them to your app's requirements and test them against the server that you deploy.

### Reject ambiguous request paths

The following middleware inspects the raw request target and rejects requests whose path contains:

* `%2F` (encoded slash).
* `\` or `%5C`.
* `%25` (double encoding).
* Dot segments, such as `.`, `..`, `%2e`, or `.%2E`.
* Empty segments, such as `//`. A single trailing `/` is allowed.
* Control characters, either raw or percent-encoded, including Unicode control characters such as U+0085.

Each check can be turned off by using options.

```csharp
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

public sealed class RequestPathValidationOptions
{
    public bool RejectEncodedSlash { get; set; } = true;
    public bool RejectBackslash { get; set; } = true;
    public bool RejectEncodedPercent { get; set; } = true;
    public bool RejectDotSegments { get; set; } = true;
    public bool RejectEmptySegments { get; set; } = true;
    public bool RejectControlCharacters { get; set; } = true;
}

public sealed class RequestPathValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly RequestPathValidationOptions _options;

    public RequestPathValidationMiddleware(RequestDelegate next, IOptions<RequestPathValidationOptions> options)
    {
        _next = next;
        _options = options.Value;
    }

    public Task InvokeAsync(HttpContext context)
    {
        var rawTarget = context.Features.Get<IHttpRequestFeature>()?.RawTarget;

        if (!string.IsNullOrEmpty(rawTarget) && !IsValid(GetRawPath(rawTarget)))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return Task.CompletedTask;
        }

        return _next(context);
    }

    // Returns the path of an origin-form ("/a/b?q") or absolute-form ("http://host/a/b?q") request target.
    // Returns an empty span for asterisk-form (OPTIONS *) and authority-form (CONNECT) targets, which don't have a path.
    private static ReadOnlySpan<char> GetRawPath(string rawTarget)
    {
        var target = rawTarget.AsSpan();

        if (target[0] != '/')
        {
            var schemeEnd = target.IndexOf("://".AsSpan(), StringComparison.Ordinal);

            if (schemeEnd < 0)
            {
                return ReadOnlySpan<char>.Empty;
            }

            // '\' also ends the authority, so "http://host\a\..\b" is validated as "\a\..\b".
            target = target[(schemeEnd + 3)..];
            var authorityEnd = target.IndexOfAny("/\\?#".AsSpan());
            target = authorityEnd >= 0 && target[authorityEnd] is '/' or '\\' ? target[authorityEnd..] : "/".AsSpan();
        }

        // Split only at '?'. A server can treat '#' as part of the path, so the text after it must be validated too.
        var queryStart = target.IndexOf('?');
        return queryStart >= 0 ? target[..queryStart] : target;
    }

    private bool IsValid(ReadOnlySpan<char> rawPath)
    {
        if (rawPath.IsEmpty)
        {
            return true;
        }

        if (_options.RejectEncodedSlash && rawPath.Contains("%2F".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (_options.RejectBackslash &&
            (rawPath.Contains('\\') || rawPath.Contains("%5C".AsSpan(), StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (_options.RejectEncodedPercent && rawPath.Contains("%25".AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Decode a copy only to inspect it, so encoded control characters such as %0A and %C2%85 are found
        // even if a later step, such as dot-segment removal, would remove them. Don't use the decoded copy elsewhere.
        if (_options.RejectControlCharacters && ContainsControlCharacter(Uri.UnescapeDataString(rawPath.ToString())))
        {
            return false;
        }

        if (_options.RejectDotSegments || _options.RejectEmptySegments)
        {
            var remaining = rawPath[1..];

            while (true)
            {
                var slash = remaining.IndexOf('/');
                var segment = slash >= 0 ? remaining[..slash] : remaining;

                // An empty segment followed by '/' means "//". A single trailing '/' is allowed.
                if (_options.RejectEmptySegments && segment.IsEmpty && slash >= 0)
                {
                    return false;
                }

                if (_options.RejectDotSegments && IsDotSegment(segment))
                {
                    return false;
                }

                if (slash < 0)
                {
                    break;
                }

                remaining = remaining[(slash + 1)..];
            }
        }

        return true;
    }

    // Matches ".", "..", and their percent-encoded forms such as "%2e" and ".%2E".
    private static bool IsDotSegment(ReadOnlySpan<char> segment)
    {
        var dots = 0;

        while (!segment.IsEmpty)
        {
            if (segment[0] == '.')
            {
                segment = segment[1..];
            }
            else if (segment.StartsWith("%2E".AsSpan(), StringComparison.OrdinalIgnoreCase))
            {
                segment = segment[3..];
            }
            else
            {
                return false;
            }

            if (++dots > 2)
            {
                return false;
            }
        }

        return dots > 0;
    }

    // Matches C0 controls, DEL, and C1 controls such as U+0085 (NEXT LINE).
    private static bool ContainsControlCharacter(string value)
    {
        foreach (var c in value)
        {
            if (char.IsControl(c))
            {
                return true;
            }
        }

        return false;
    }
}
```

Register the middleware first in the pipeline, before middleware that reads or changes `Request.Path`, such as path base, URL rewriting, static files, and authorization:

```csharp
builder.Services.Configure<RequestPathValidationOptions>(options =>
{
    // Allow encoded slashes when route values can contain '/'.
    options.RejectEncodedSlash = false;
});

var app = builder.Build();

app.UseMiddleware<RequestPathValidationMiddleware>();
```

The middleware works with Kestrel, HTTP.sys, and IIS, because each server sets <xref:Microsoft.AspNetCore.Http.Features.IHttpRequestFeature.RawTarget?displayProperty=nameWithType>. The following table shows the result for some request targets with the default options.

| Request target | Result |
|---|---|
| `/api/orders/42` | Allowed |
| `/api/orders/` | Allowed |
| `/caf%C3%A9` | Allowed |
| `/api/../admin` | Rejected (dot segment) |
| `/api/%2e%2e/admin` | Rejected (dot segment) |
| `/api//admin` | Rejected (empty segment) |
| `/api/a%2Fb` | Rejected (encoded slash) |
| `/api/a%252Fb` | Rejected (double encoding) |
| `/api/a%5Cb` | Rejected (backslash) |
| `/api/a%0Ab` | Rejected (control character) |
| `/api/a%C2%85b` | Rejected (control character) |
| `/public#/../admin` | Rejected (dot segment) |
| `http://contoso.com\a\..\admin` | Rejected (backslash) |

Choose options based on the app type.

| Option | API | App that maps the path to files |
|---|---|---|
| `RejectEncodedSlash` | `true`, unless route values can contain `/` | `true` |
| `RejectBackslash` | `true` | `true` |
| `RejectEncodedPercent` | `true`, unless values can contain `%` | `true` |
| `RejectDotSegments` | `true` | `true` |
| `RejectEmptySegments` | `true` | `true` |
| `RejectControlCharacters` | `true` | `true` |

### Resolve file system paths safely

The following helper resolves a relative path under a root directory and returns `false` when the result would be outside the root directory:

```csharp
using System.Diagnostics.CodeAnalysis;

public static class SafeFilePath
{
    public static bool TryResolve(string rootDirectory, string relativePath, [NotNullWhen(true)] out string? fullPath)
    {
        fullPath = null;

        // On Windows, ':' selects a drive or an NTFS alternate data stream.
        if (string.IsNullOrEmpty(relativePath) || relativePath.Contains('\0') ||
            (OperatingSystem.IsWindows() && relativePath.Contains(':')))
        {
            return false;
        }

        var fullRoot = Path.GetFullPath(rootDirectory);

        // A file system root such as "/" or "C:\" already ends with a separator.
        var root = Path.EndsInDirectorySeparator(fullRoot) ? fullRoot : fullRoot + Path.DirectorySeparatorChar;

        // Path.Join always keeps root. Path.Combine discards root when relativePath is rooted.
        var candidate = Path.GetFullPath(Path.Join(root, relativePath));

        // Ordinal comparison is correct for case-sensitive file systems, and on case-insensitive file systems
        // it can only reject a path whose case differs from the root, never accept one outside the root.
        if (!candidate.StartsWith(root, StringComparison.Ordinal))
        {
            return false;
        }

        fullPath = candidate;
        return true;
    }
}
```

The following table shows the result with a root directory of `C:\app\files` on Windows.

| `relativePath` | Result |
|---|---|
| `sub/a.txt` | `C:\app\files\sub\a.txt` |
| `/etc/passwd` | `C:\app\files\etc\passwd` |
| `../x` or `..\x` | Rejected |
| `sub/../../x` | Rejected |
| `C:\Windows\win.ini` | Rejected |
| `a.txt:stream` | Rejected |

`TryResolve` doesn't decode its input. Pass it the value that you received, such as `Request.Path.Value` or a route value, without decoding it again.

## Additional resources

* [Security considerations for the ASP.NET Core Kestrel web server](security-considerations.md)
* [Routing in ASP.NET Core](../../routing.md)
* [Serve static files in ASP.NET Core apps](../../static-files.md)
* [File Providers in ASP.NET Core](../../file-providers.md)
* [URL rewriting middleware in ASP.NET Core](../../url-rewriting.md)
* [Configure ASP.NET Core to work with proxy servers and load balancers](../../../host-and-deploy/proxy-load-balancer.md)
* [RFC 3986: Uniform Resource Identifier (URI): Generic Syntax](https://www.rfc-editor.org/rfc/rfc3986)
