---
title: Publish an ASP.NET Core web API to Azure API Management with Visual Studio
ai-usage: ai-assisted
description: Learn how to publish an ASP.NET Core web API to Azure API Management using Visual Studio.
monikerRange: '>= aspnetcore-10.0'
ms.custom: devx-track-csharp
ms.date: 12/01/2026
---
# Publish an ASP.NET Core web API to Azure API Management with Visual Studio

By [Matt Soucoup](https://twitter.com/codemillmatt)

Use Azure API Management to provide a gateway for an ASP.NET Core web API hosted in Azure App Service. This tutorial shows how to create a .NET 10 controller-based API with built-in OpenAPI support, publish it with Visual Studio, and import its OpenAPI document into API Management.

## Set up

To complete the tutorial, you'll need:

* [Visual Studio 2026 or later](https://visualstudio.microsoft.com/downloads/) with the **ASP.NET and web development** and **Azure development** workloads.
* The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).
* An Azure account. Open a [free Azure account](https://azure.microsoft.com/pricing/purchase-options/azure-account?cid=msft_learn) if you don't have one.
* An [Azure API Management instance](/azure/api-management/get-started-create-service-instance).

## Create an ASP.NET Core web API

Visual Studio allows you to easily create a new ASP.NET Core web API project from a template. Follow these directions to create a new ASP.NET Core web API project:

* From the File menu, select **New** > **Project**.
* Enter **Web API** in the search box.
* Select the **ASP.NET Core Web API** template and select **Next**.
* In the **Configure your new project dialog**, name the project **WeatherAPI** and select **Next**.

In the **Additional information** dialog:

* Confirm the framework is **.NET 10.0 (Long Term Support)**.
* Confirm the checkbox for **Use controllers (uncheck to use Minimal APIs)** is checked.
* Confirm the checkbox for **Enable OpenAPI support** is checked.
* Select **Create**.

## Explore the code

An OpenAPI document describes the API's endpoints so that Azure API Management can import them. Selecting **Enable OpenAPI support** adds the `Microsoft.AspNetCore.OpenApi` package and the following service registration to `Program.cs`:

```csharp
builder.Services.AddOpenApi();
```

Replace that registration with the following code to generate an OpenAPI 3.0 document, which API Management supports for import:

```csharp
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_0;
});
```

### Make the OpenAPI document available for import

The template calls `app.MapOpenApi()` inside an `if (app.Environment.IsDevelopment())` block. For this tutorial, move the call outside the block so API Management can retrieve the document from the deployed app:

```csharp
app.MapOpenApi();
```

Place the call after `var app = builder.Build();` and before `app.Run();`. The document is available at `/openapi/v1.json`. The .NET 10 template doesn't include Swagger UI.

> [!IMPORTANT]
> This tutorial exposes the OpenAPI document publicly to simplify import. For a production app, [restrict access to the OpenAPI endpoint](../fundamentals/openapi/aspnetcore-openapi.md#limit-openapi-document-access-to-authorized-users), or import a downloaded document and keep the endpoint available only in development.

### Change the API routing

Change the URL structure needed to access the `Get` action of the `WeatherForecastController`. Complete the following steps:

1. Open the `WeatherForecastController.cs` file.
1. Replace the `[Route("[controller]")]` class-level attribute with `[Route("/")]`. The updated class definition :

    ```csharp
    [ApiController]
    [Route("/")]
    public class WeatherForecastController : ControllerBase
    ```

## Publish the web API

Complete the following steps to publish the ASP.NET Core web API to Azure API Management:

1. Publish the API app to Azure App Service.
1. Import the app's OpenAPI document into Azure API Management.

### Publish the API app to Azure App Service

Complete the following steps to publish the ASP.NET Core web API to Azure App Service:

1. In **Solution Explorer**, right-click the project and select **Publish**.    
1. In the **Publish** dialog, select **Azure** and select the **Next** button.    
1. Select **Azure App Service (Windows)** and select the **Next** button.
1. Select **Create a new Azure App Service**.

    The **Create App Service** dialog appears. The **App Name**, **Resource Group**, and **App Service Plan** entry fields are populated. You can keep these names or change them.

1. Select the **Create** button.
1. Once the app service is created, select **Finish** to create the publish profile.
1. The dialog closes and a summary screen appears with information about the publish. Select the **Publish** button.

    Visual Studio publishes the web API to Azure App Service.

1. Browse to `https://<app name>.azurewebsites.net/openapi/v1.json`, replacing `<app name>` with the app's default domain name prefix, and verify that the OpenAPI document is returned. Use the actual default domain shown in the Azure portal if it differs from this format.

### Import the API into Azure API Management

1. Open the [Azure portal](https://portal.azure.com/) and navigate to your API Management instance.
1. Under **APIs**, select **APIs**, and then select the **OpenAPI** tile.
1. Select **Full**. For **OpenAPI specification**, enter the deployed app's OpenAPI document URL from the preceding section.
1. Enter a **Display name** and a unique **Name** for the API, and set **API URL suffix** to `weather`.
1. Select **Create**.
1. On the imported API's **Settings** tab, verify that **Web service URL** is the deployed app's base URL, without `/openapi/v1.json`. Save any changes.

For more information, see [Import and publish an API](/azure/api-management/import-and-publish).

### Configure the published API name

To display the API as *Weather Forecasts* in API Management:

1. Select the imported API's **Settings** tab.
1. Set **Display name** to `Weather Forecasts`.
1. Select **Save**.
    
### Verify the web API is working

You can test the deployed ASP.NET Core web API in Azure API Management from the Azure portal with the following steps:

1. Open the **Test** tab.
1. Select **/** or the **Get** operation.
1. Select **Send**.

## Clean up

When you've finished testing the app, go to the [Azure portal](https://portal.azure.com/) and delete the app.

1. Select **Resource groups**, then select the resource group you created.

1. In the **Resource groups** page, select **Delete**.

1. Enter the name of the resource group and select **Delete**. Your app and all other resources created in this tutorial are now deleted from Azure.

## Related content

* [Azure API Management](/azure/api-management/api-management-key-concepts)
* [Azure App Service](/azure/app-service/app-service-web-overview)
