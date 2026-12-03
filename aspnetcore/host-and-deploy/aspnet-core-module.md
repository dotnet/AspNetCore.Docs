---
title: ASP.NET Core Module (ANCM) for IIS
ai-usage: ai-assisted
description: Learn about the ASP.NET Core Module (ANCM) for hosting ASP.NET Core apps with IIS.
monikerRange: '>= aspnetcore-10.0'
ms.date: 04/20/2026
---

# ASP.NET Core Module (ANCM) for IIS

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]


The ASP.NET Core Module (ANCM) is a native IIS module that plugs into the IIS pipeline, allowing ASP.NET Core applications to work with IIS. Run ASP.NET Core apps with IIS by either:

* Hosting an ASP.NET Core app inside of the IIS worker process (`w3wp.exe`), called the [in-process hosting model](iis/in-process-hosting.md).
* Forwarding web requests to a backend ASP.NET Core app running the Kestrel server, called the [out-of-process hosting model](iis/out-of-process-hosting.md).

There are trade-offs between each of the hosting models. By default, the in-process hosting model is used due to better performance and diagnostics.

For more information and configuration guidance, see the following topics:
* [Web server implementations in ASP.NET Core](../fundamentals/servers/index.md)

## Install ASP.NET Core Module (ANCM)

The ASP.NET Core Module (ANCM) is installed with the .NET Core Runtime from the [.NET Core Hosting Bundle](iis/hosting-bundle.md). The ASP.NET Core Module is forward and backward compatible with [in-support releases of .NET](https://dotnet.microsoft.com/platform/support/policy/dotnet-core#lifecycle).

[!INCLUDE[](~/includes/announcements.md)]

Download the installer using the following link:

[Current .NET Core Hosting Bundle installer (direct download)](https://dotnet.microsoft.com/permalink/dotnetcore-current-windows-runtime-bundle-installer)

For more information, including installing an earlier version of the module, see [Hosting Bundle](iis/hosting-bundle.md).

For a tutorial experience on publishing an ASP.NET Core app to an IIS server, see [Publish an ASP.NET Core app to IIS](../tutorials/publish-to-iis.md).





## Related content

* [Host ASP.NET Core on Windows with IIS](iis/index.md)
* [Deploy ASP.NET Core apps to Azure App Service](azure-apps/index.md)
* [ASP.NET Core Module reference source [default branch (main)]](https://github.com/dotnet/aspnetcore/tree/main/src/Servers/IIS/AspNetCoreModuleV2): Use the **Branch** drop down list to select a specific release (for example, `release/3.1`).
* [IIS modules with ASP.NET Core](iis/modules.md)
