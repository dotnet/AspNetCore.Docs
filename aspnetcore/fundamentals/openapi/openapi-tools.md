---
title: .NET OpenAPI tool command reference and installation
ai-usage: ai-assisted
description: Command reference for the `Microsoft.dotnet-openapi` tool, which adds and manages OpenAPI references that generate clients to consume OpenAPI documents. The tool isn't supported in ASP.NET Core 12 and later.
monikerRange: '>= aspnetcore-10.0'
ms.date: 12/16/2026
---
# .NET OpenAPI tool command reference and installation

:::moniker range=">= aspnetcore-12.0"

The `Microsoft.dotnet-openapi` tool isn't supported in ASP.NET Core 12 and later. The tool depended on the `Microsoft.Extensions.ApiDescription.Client` package, which .NET 10 deprecated and which has been removed. To generate clients from an OpenAPI document, use a generator-specific tool, such as NSwag, Kiota, or OpenAPI Generator.

To update an existing project:

* Remove any `<PackageReference Include="Microsoft.Extensions.ApiDescription.Client" />` and `<OpenApiReference />` items from the project file.
* Run the generator's own command-line tool or configuration to generate client code. For example, install Kiota with `dotnet tool install -g Microsoft.OpenApi.Kiota` and run `kiota generate`.
* Commit the generated client code, or run generation in a custom pre-build step that doesn't depend on the removed package.

:::moniker-end

:::moniker range="< aspnetcore-12.0"

[Microsoft.dotnet-openapi](https://www.nuget.org/packages/Microsoft.dotnet-openapi) is a [.NET Global Tool](/dotnet/core/tools/global-tools) that adds and manages `<OpenApiReference />` entries in a project file. These references let a project generate a strongly typed client from an existing [OpenAPI](https://github.com/OAI/OpenAPI-Specification) document so the app can call the described API.

This tool addresses the *consumer* side of OpenAPI. For guidance on generating and using an OpenAPI document for your own ASP.NET Core API, see the following articles:

* [Overview of OpenAPI support in ASP.NET Core API apps](overview.md)
* [Generate OpenAPI documents](aspnetcore-openapi.md)
* [Use the generated OpenAPI documents](using-openapi-documents.md)

## Installation

To install `Microsoft.dotnet-openapi`, run the following command:

```dotnetcli
dotnet tool install -g Microsoft.dotnet-openapi
```

[!INCLUDE[](~/includes/dotnet-tool-install-arch-options.md)]

## Add

Adding an OpenAPI reference using any of the commands on this page adds an `<OpenApiReference />` element similar to the following to the `.csproj` file:

```xml
<OpenApiReference Include="openapi.json" />
```

The preceding reference is required for the app to call the generated client code.

<!-- TODO: Restore after https://github.com/dotnet/AspNetCore/issues/12738
### Add Project

#### Options

| Short option | Long option | Description | Example |
|-------|------|-------|---------|
| -p|--project | The project to operate on. |dotnet openapi add project *--project .\Ref.csproj* ../Ref/ProjRef.csproj |

#### Arguments

|  Argument  | Description | Example |
|-------------|-------------|---------|
| source-file | The source to create a reference from. Must be a project file. |dotnet openapi add project *../Ref/ProjRef.csproj* | -->

### Add File

#### Options

| Short option| Long option| Description | Example |
|-------|------|-------|---------|
| -p|--updateProject | The project to operate on. |dotnet openapi add file *--updateProject .\Ref.csproj* .\OpenAPI.json |
| -c|--code-generator| The code generator to apply to the reference. Options are `NSwagCSharp` and `NSwagTypeScript`. If `--code-generator` is not specified the tooling defaults to `NSwagCSharp`.|dotnet openapi add file .\OpenApi.json --code-generator
| -h|--help|Show help information|dotnet openapi add file --help|

#### Arguments

|  Argument  | Description | Example |
|-------------|-------------|---------|
| source-file | The source to create a reference from. Must be an OpenAPI file. |dotnet openapi add file *.\OpenAPI.json* |

### Add URL

#### Options

| Short option| Long option| Description | Example |
|-------|------|-------------|---------|
| -p|--updateProject | The project to operate on. |dotnet openapi add url *--updateProject .\Ref.csproj* `https://contoso.com/openapi.json` |
| -o|--output-file | Where to place the local copy of the OpenAPI file. |dotnet openapi add url `https://contoso.com/openapi.json` *--output-file myclient.json* |
| -c|--code-generator| The code generator to apply to the reference. Options are `NSwagCSharp` and `NSwagTypeScript`. |dotnet openapi add url `https://contoso.com/openapi.json` --code-generator
| -h|--help|Show help information|dotnet openapi add url --help|

#### Arguments

|  Argument  | Description | Example |
|-------------|-------------|---------|
| source-URL | The source to create a reference from. Must be a URL. |dotnet openapi add url `https://contoso.com/openapi.json` |

> [!IMPORTANT]
> You must NOT run this command with an untrusted URL.

## Remove

Removes the OpenAPI reference matching the given filename from the `.csproj` file. When the OpenAPI reference is removed, clients won't be generated. Local `.json` and `.yaml` files are deleted.

### Options

| Short option| Long option| Description| Example |
|-------|------|------------|---------|
| -p|--updateProject | The project to operate on. |dotnet openapi remove *--updateProject .\Ref.csproj* .\OpenAPI.json |
| -h|--help|Show help information|dotnet openapi remove --help|

### Arguments

| Argument    | Description                            | Example                                |
|-------------|----------------------------------------|----------------------------------------|
| source-file | The source to remove the reference to. | dotnet openapi remove *.\OpenAPI.json* |

## Refresh

Refreshes the local version of a file that was downloaded using the latest content from the download URL.

### Options

| Short option| Long option| Description | Example |
|-------|------|-------------|---------|
| -p|--updateProject | The project to operate on. | dotnet openapi refresh *--updateProject .\Ref.csproj* `https://contoso.com/openapi.json` |
| -h|--help|Show help information|dotnet openapi refresh --help|

### Arguments

|  Argument  | Description | Example |
| ------------|-------------|---------|
| source-URL | The URL to refresh the reference from. | dotnet openapi refresh `https://contoso.com/openapi.json` |

## Next steps

After adding an OpenAPI reference and generating a client, see the following resources to generate code, test pages, and UIs that consume an API described by an OpenAPI document:

* [Use the generated OpenAPI documents](using-openapi-documents.md)
* [Tutorial: Create a controller-based web API with ASP.NET Core](../../tutorials/first-web-api.md)
* [Tutorial: Create a Minimal API with ASP.NET Core](../../tutorials/min-web-api.md)

When you generate an OpenAPI document, avoid exposing it in production, because it reveals details of the API that you might not want to make public. The preceding articles show how to make the OpenAPI document and related UI available only in the development environment.

:::moniker-end
