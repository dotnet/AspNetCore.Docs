---
title: "Breaking change: Output caching query keys are replaced"
ai-usage: ai-assisted
description: Learn about the breaking change in ASP.NET Core 12 where each SetVaryByQuery call replaces earlier query keys and an asterisk in a list varies the cache key by all query string keys.
ms.date: 12/17/2026
---
# Output caching query keys are replaced

Each call to <xref:Microsoft.AspNetCore.OutputCaching.OutputCachePolicyBuilder.SetVaryByQuery(System.String[])?displayProperty=nameWithType> now replaces the query string keys set by earlier calls instead of adding to them. An asterisk (`*`) in a list of query keys now varies the cache key by all query string keys, wherever it appears in the list. This change can affect apps that call `SetVaryByQuery` more than once, combine a base policy with an endpoint policy that varies by query, or combine a named policy with the `VaryByQueryKeys` property of the `[OutputCache]` attribute.

## Version introduced

ASP.NET Core 12

## Previous behavior

Each `SetVaryByQuery` call added its query string keys to the keys set by earlier policies. A `*` varied the cache key by all query string keys only when it was the sole entry in the list. When `*` appeared with other entries, it was compared as a literal query key name and had no effect on which query string values varied the cache key.

For example, `SetVaryByQuery("format")` followed by `SetVaryByQuery("*")` produced the keys `format` and `*`. Likewise, a named policy that calls `SetVaryByQuery("format")` combined with `[OutputCache(VaryByQueryKeys = new[] { "*" })]` produced the keys `format` and `*`.

## New behavior

Each `SetVaryByQuery` call replaces the query string keys set by earlier calls. For example, `SetVaryByQuery("format")` followed by `SetVaryByQuery("page")` varies the cache key by `page` only. The keys set by a base policy are also replaced when a later policy calls `SetVaryByQuery`.

When the list of query keys contains `*`, the cache key varies by all query string keys in the request. For example, `SetVaryByQuery("format")` followed by `SetVaryByQuery("*")` varies the cache key by all query string keys.

## Type of breaking change

This change is a [behavioral change](/dotnet/core/compatibility/categories#behavioral-change).

## Reason for change

The change makes each `SetVaryByQuery` call define the complete set of query keys, and it makes `*` work the same way regardless of the other entries in the list. Each call replaces the earlier query keys, as described in [aspnet/Announcements#492](https://github.com/aspnet/Announcements/issues/492).

## Recommended action

Review each endpoint and policy that calls `SetVaryByQuery`, including base policies and `VaryByQueryKeys` settings on the `[OutputCache]` attribute. Include every query key the cache key should vary by in the last policy that sets query keys for the endpoint. For example, use a single call such as `SetVaryByQuery("format", "page")` instead of two separate calls.

If an endpoint policy calls `SetVaryByQuery` and should keep varying by a key from a base policy, include that key in the endpoint policy's call. Previously, an `*` entry alongside other keys had no effect. Now the cache key varies by all query string keys, so remove the `*` entry if you want to vary by only the listed keys.

## Affected APIs

* <xref:Microsoft.AspNetCore.OutputCaching.OutputCachePolicyBuilder.SetVaryByQuery(System.String[])?displayProperty=fullName>
