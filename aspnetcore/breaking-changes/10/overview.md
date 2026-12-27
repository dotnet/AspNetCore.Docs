---
title: Breaking changes in ASP.NET Core 10
description: Navigate to the breaking changes in ASP.NET Core 10.
ms.date: 09/09/2025
ai-usage: ai-assisted
no-loc: [Razor]
---
# Breaking changes in ASP.NET Core 10

If you're migrating an app to ASP.NET Core 10, the breaking changes listed here might affect you.

[!INCLUDE [binary-source-behavioral](../includes/binary-source-behavioral.md)]

| Title                                                                                             | Type of change      |
|---------------------------------------------------------------------------------------------------|---------------------|
| [Cookie login redirects disabled for known API endpoints](cookie-authentication-api-endpoints.md) | Behavioral change   |
| [Deprecation of WithOpenApi extension method](withopenapi-deprecated.md)                          | Source incompatible |
| [Exception diagnostics suppressed when TryHandleAsync returns true](exception-handler-diagnostics-suppressed.md) | Behavioral change |
| [IActionContextAccessor and ActionContextAccessor are obsolete](iactioncontextaccessor-obsolete.md) | Source incompatible/behavioral change |
| [IncludeOpenAPIAnalyzers property and MVC API analyzers are deprecated](openapi-analyzers-deprecated.md) | Source incompatible |
| [IPNetwork and ForwardedHeadersOptions.KnownNetworks are obsolete](ipnetwork-knownnetworks-obsolete.md) | Source incompatible |
| [Microsoft.Extensions.ApiDescription.Client package deprecated](apidescription-client-deprecated.md) | Source incompatible |
| [Razor runtime compilation is obsolete](razor-runtime-compilation-obsolete.md) | Source incompatible |
| [`UpperInvariantLookupNormalizer` rejects long non-ASCII inputs](../11/identity-normalization-length-limit.md) | Behavioral change |
| [WebHostBuilder, IWebHost, and WebHost are obsolete](webhostbuilder-deprecated.md) | Source incompatible |
