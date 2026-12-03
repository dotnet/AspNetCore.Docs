---
title: Use ASP.NET Core APIs in a class library
ai-usage: ai-assisted
description: Learn how to use ASP.NET Core APIs in a class library.
monikerRange: '>= aspnetcore-10.0'
ms.date: 12/01/2026
---
# Use ASP.NET Core APIs in a class library

By [Scott Addie](https://github.com/scottaddie)

Use ASP.NET Core APIs in a class library to share Razor components, MVC features, and other web functionality across apps. This article explains how to reference the shared framework and configure libraries for supported ASP.NET Core versions. For all other library guidance, see [Open-source library guidance](/dotnet/standard/library-guidance/).

## Determine which ASP.NET Core versions to support

ASP.NET Core adheres to the [.NET and .NET Core support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core). Consult the support policy when determining which ASP.NET Core versions to support in a library. A library should:

* Make an effort to support all ASP.NET Core versions classified as *Long-Term Support* (LTS).
* Not feel obligated to support ASP.NET Core versions classified as *End of Life* (EOL).

As preview releases of ASP.NET Core are made available, breaking changes are posted in the [aspnet/Announcements](https://github.com/aspnet/Announcements/issues) GitHub repository. Compatibility testing of libraries can be conducted as framework features are being developed.

## Use the ASP.NET Core shared framework

With the release of .NET Core 3.0, many ASP.NET Core assemblies are no longer published to NuGet as packages. Instead, the assemblies are included in the `Microsoft.AspNetCore.App` shared framework, which is installed with the .NET SDK and runtime installers.

As of .NET Core 3.0, projects using the `Microsoft.NET.Sdk.Web` MSBuild SDK implicitly reference the shared framework. Projects using the `Microsoft.NET.Sdk` or `Microsoft.NET.Sdk.Razor` SDK must reference ASP.NET Core to use ASP.NET Core APIs in the shared framework.

To reference ASP.NET Core, add the following `<FrameworkReference>` element to your project file:

[!code-xml[](target-aspnetcore/samples/single-tfm/net10.0-basic-library.csproj?highlight=8)]

## Include Blazor extensibility

Blazor supports creating [Razor components](../blazor/components/index.md) class libraries for server-side and client-side apps. To support Razor components in a class library, the class library must use the [Microsoft.NET.Sdk.Razor SDK](../razor-pages/sdk.md).

### Support server-side and client-side apps

To support Razor component consumption by server-side and client-side apps from a single library, use the following instructions for your editor.

# [Visual Studio](#tab/visual-studio)

Use the **Razor Class Library** project template.

> [!NOTE]
> Do ***not*** select the **Support pages and views** checkbox. Selecting the checkbox results in a class library that only supports server-side apps.

# [Visual Studio Code / .NET CLI](#tab/visual-studio-code+net-cli)

Run the following command in the integrated terminal (VS Code) or a command shell (.NET CLI):

```dotnetcli
dotnet new razorclasslib
```

> [!NOTE]
> Do ***not*** add the `-s|--support-pages-and-views` option to the `dotnet new` command. Applying the option results in a class library that only supports server-side apps.

---

The library generated from the project template:

* Targets the current .NET framework based on the installed SDK.
* Enables browser compatibility checks for platform dependencies by including `browser` as a supported platform with the `SupportedPlatform` MSBuild item.
* Adds a NuGet package reference for [Microsoft.AspNetCore.Components.Web](https://www.nuget.org/packages/Microsoft.AspNetCore.Components.Web).

[`RazorClassLibrary-CSharp.csproj` (reference source)](https://github.com/dotnet/aspnetcore/blob/main/src/ProjectTemplates/Web.ProjectTemplates/RazorClassLibrary-CSharp.csproj.in)

[!INCLUDE[](~/includes/aspnetcore-repo-ref-source-links.md)]

### Support multiple framework versions

If the library must support features added to Blazor in the current release while also supporting one or more earlier releases, multi-target the library. Provide a semicolon-separated list of [Target Framework Monikers (TFMs)](/dotnet/standard/frameworks) in the `TargetFrameworks` MSBuild property:

```xml
<TargetFrameworks>net10.0;net11.0</TargetFrameworks>
```

The preceding example targets .NET 10 and .NET 11.

### Only support server-side consumption

Class libraries are rarely built to only support server-side apps. If the class library only requires server-side-specific features, such as access to <xref:Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler> or <xref:Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage>, or uses ASP.NET Core-specific features, such as middleware, MVC controllers, or Razor Pages, use **one** of the following approaches:

* Specify that the library supports pages and views when the library is created with the **Support pages and views** checkbox (Visual Studio) or the `-s|--support-pages-and-views` option with the `dotnet new` command:

  ```dotnetcli
  dotnet new razorclasslib -s
  ```

* Only provide a framework reference to ASP.NET Core in the library's project file in addition to any other required MSBuild properties:

  ```xml
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>
  ```

For more information on libraries containing Razor components, see [Consume ASP.NET Core Razor components from a Razor class library (RCL)](../blazor/components/class-libraries.md).

## Include MVC extensibility

This section outlines recommendations for libraries that include:

* [Razor views or Razor Pages](#razor-views-or-razor-pages)
* [Tag Helpers](#tag-helpers)
* [View components](#view-components)

For guidance on multi-targeting, see [Support multiple framework versions](#support-multiple-framework-versions).

### Razor views or Razor Pages

A project that includes [Razor views](../mvc/views/overview.md) or [Razor Pages](../razor-pages/index.md) must use the [Microsoft.NET.Sdk.Razor SDK](../razor-pages/sdk.md).

The project requires:

* An `AddRazorSupportForMvc` MSBuild property set to `true`.
* A `<FrameworkReference>` element for the shared framework.

The **Razor Class Library** project template satisfies the preceding requirements for ASP.NET Core projects. Use the following instructions for your editor.

# [Visual Studio](#tab/visual-studio)

Use the **Razor Class Library** project template. The template's **Support pages and views** checkbox should be selected.

# [Visual Studio Code / .NET CLI](#tab/visual-studio-code+net-cli)

Run the following command in the integrated terminal (VS Code) or a command shell (.NET CLI):

```dotnetcli
dotnet new razorclasslib -s
```

---

For example:

[!code-xml[](target-aspnetcore/samples/single-tfm/net10.0-razor-views-pages-library.csproj)]

### Tag Helpers

A project that includes [Tag Helpers](../mvc/views/tag-helpers/intro.md) should use the `Microsoft.NET.Sdk` SDK. Add a `<FrameworkReference>` element for the shared framework. For example:

[!code-xml[](target-aspnetcore/samples/single-tfm/net10.0-basic-library.csproj)]

### View components

A project that includes [View components](../mvc/views/view-components.md) should use the `Microsoft.NET.Sdk` SDK. Add a `<FrameworkReference>` element for the shared framework. For example:

[!code-xml[](target-aspnetcore/samples/single-tfm/net10.0-basic-library.csproj)]

## Use an API removed from the shared framework

To use an ASP.NET Core assembly that was removed from the shared framework, add the appropriate package reference.

For example, to add the web API client:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
  </PropertyGroup>

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNet.WebApi.Client" Version="5.2.7" />
  </ItemGroup>

</Project>
```

## Related content

* [Reusable Razor UI in class libraries with ASP.NET Core](../razor-pages/ui-class.md)
* [Consume ASP.NET Core Razor components from a Razor class library (RCL)](../blazor/components/class-libraries.md)
* [.NET implementation support](/dotnet/standard/net-standard#net-implementation-support)
* [.NET support policies](https://dotnet.microsoft.com/platform/support/policy)
