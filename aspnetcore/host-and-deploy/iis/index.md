---
title: Host ASP.NET Core on Windows with IIS
description: Learn how to host ASP.NET Core apps on Windows Server Internet Information Services (IIS).
monikerRange: '>= aspnetcore-10.0'
ms.custom: sfi-ropc-nochange
ms.date: 04/23/2026
---
# Host ASP.NET Core on Windows with IIS

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]


Internet Information Services (IIS) is a flexible, secure, and manageable Web Server for hosting web apps, including ASP.NET Core.

## Supported platforms

The following operating systems are supported:

* Windows 7 or later
* Windows Server 2012 R2 or later

Apps published for 32-bit (x86) or 64-bit (x64) deployment are supported. Deploy a 32-bit app with a 32-bit (x86) .NET SDK unless the app:

* Requires the larger virtual memory address space available to a 64-bit app.
* Requires the larger IIS stack size.
* Has 64-bit native dependencies.

## Install the ASP.NET Core Module/Hosting Bundle

Download the latest installer using the following link:

[Current .NET Hosting Bundle installer (direct download)](https://dotnet.microsoft.com/permalink/dotnetcore-current-windows-runtime-bundle-installer)

For more details instructions on how to install the ASP.NET Core Module, or installing different versions, see [Install the .NET Hosting Bundle](hosting-bundle.md).

To download previous versions of the hosting bundle, see [this GitHub issue](https://github.com/dotnet/AspNetCore.Docs/issues/28642).

## Get started

For getting started with hosting a website on IIS, see our [getting started guide](../../tutorials/publish-to-iis.md).

For getting started with hosting a website on Azure App Services, see our [deploying to Azure App Service guide](../azure-apps/index.md).

## Configuration

For configuration guidance, see [Advanced configuration](advanced.md).

## Deployment resources for IIS administrators

* [IIS documentation](/iis)
* [Getting Started with the IIS Manager in IIS](/iis/get-started/getting-started-with-iis/getting-started-with-the-iis-manager-in-iis-7-and-iis-8)
* [.NET application deployment](/dotnet/core/deploying/)
* [ASP.NET Core Module (ANCM) for IIS](../aspnet-core-module.md)
* [ASP.NET Core directory structure](../directory-structure.md)
* [IIS modules with ASP.NET Core](modules.md)
* [Troubleshoot ASP.NET Core on Azure App Service and IIS](../../test/troubleshoot-azure-iis.md)
* [Common error troubleshooting for Azure App Service and IIS with ASP.NET Core](../azure-iis-errors-reference.md)

## Overlapped recycle

In general, we recommend using a pattern like [blue-green deployments](https://www.martinfowler.com/bliki/BlueGreenDeployment.html) for zero-downtime deployments. Features like Overlapped Recycle help, but don't guarantee that you can do a zero-downtime deployment. For more information, see [this GitHub issue](https://github.com/dotnet/aspnetcore/issues/10117).

## Optional client certificates

For information on apps that must protect a subset of the app with a certificate, see [Optional client certificates](../../security/authentication/certauth.md#use-optional-client-certificates).

## Additional resources

* [Troubleshoot and debug ASP.NET Core projects](../../test/troubleshoot.md)
* [Overview of ASP.NET Core](../../overview.md)
* [The Official Microsoft IIS Site](https://www.iis.net/)
* [Windows Server technical content library](/windows-server/windows-server)
* [HTTP/2 on IIS](/iis/get-started/whats-new-in-iis-10/http2-on-iis)
* [Transform web.config](transform-webconfig.md)
