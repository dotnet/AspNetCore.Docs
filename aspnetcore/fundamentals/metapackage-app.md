---
title: Microsoft.AspNetCore.App metapackage for ASP.NET Core
description: The Microsoft.AspNetCore.App shared framework
monikerRange: '>= aspnetcore-10.0'
ms.date: 09/24/2019
---
# Microsoft.AspNetCore.App for ASP.NET Core

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]


 The ASP.NET Core shared framework (`Microsoft.AspNetCore.App`) contains assemblies that are developed and supported by Microsoft. `Microsoft.AspNetCore.App` is installed when the [.NET SDK](https://dotnet.microsoft.com/download) is installed. The *shared framework* is the set of assemblies (`.dll` files) that are installed on the machine and includes a runtime component and a targeting pack.

* Projects that target the `Microsoft.NET.Sdk.Web` SDK implicitly reference the `Microsoft.AspNetCore.App` framework.

No additional references are required for these projects:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>
    ...
</Project>
```

The ASP.NET Core shared framework:

* Doesn't include third-party dependencies.
* Includes all supported packages by the ASP.NET Core team.
