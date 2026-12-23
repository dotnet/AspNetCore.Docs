---
title: Integrate ASP.NET Core Razor components with MVC or Razor Pages
ai-usage: ai-assisted
description: Learn about Razor component integration scenarios for MVC or Razor Pages, including prerendering of Razor components on the server.
monikerRange: '>= aspnetcore-10.0'
ms.date: 12/23/2026
---
# Integrate ASP.NET Core Razor components with MVC or Razor Pages

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]

Razor components can be integrated into Razor Pages or MVC apps. When the page or view is rendered, components can be prerendered at the same time.

> [!IMPORTANT]
> Framework changes across ASP.NET Core releases led to different sets of instructions in this article. Before using this article's guidance, confirm that the document version selector at the top of this article matches the version of ASP.NET Core that you intend to use for your app.


Prerendering can improve [Search Engine Optimization (SEO)](https://developer.mozilla.org/docs/Glossary/SEO) by rendering content for the initial HTTP response that search engines can use to calculate page rank.

:::moniker range=">= aspnetcore-12.0"

This article explains how to render interactive server-side (Interactive Server) and client-side (Interactive WebAssembly) components with the Blazor script used by Blazor Web Apps (`blazor.web.js`). To move an app that uses the `blazor.server.js` script, see the [Migrate from the `blazor.server.js` script](#migrate-from-the-blazorserverjs-script) section.

:::moniker-end

After [configuring the project](#configuration), use the guidance in the following sections depending on the project's requirements:

* For components that are directly routable from user requests. Follow this guidance when visitors should be able to make an HTTP request in their browser for a component with an [`@page`](../../mvc/views/razor.md#page) directive.
  * [Use routable components in a Razor Pages app](#use-routable-components-in-a-razor-pages-app)
  * [Use routable components in an MVC app](#use-routable-components-in-an-mvc-app)
* For components that aren't directly routable from user requests, see the [Render components from a page or view](#render-components-from-a-page-or-view) section. Follow this guidance when the app embeds components into existing pages or views with the [Component Tag Helper](../../mvc/views/tag-helpers/built-in/component-tag-helper.md).

:::moniker range=">= aspnetcore-12.0"

For components that run in the browser on WebAssembly, also see the [Render WebAssembly components](#render-webassembly-components) section.

:::moniker-end

## Configuration

Use the following guidance to integrate Razor components into pages or views of an existing Razor Pages or MVC app.

:::moniker range=">= aspnetcore-12.0"

1. Add an imports file to the root folder of the project with the following content. Change the `{APP NAMESPACE}` placeholder to the namespace of the project.

   `_Imports.razor`:

   ```razor
   @using System.Net.Http
   @using Microsoft.AspNetCore.Authorization
   @using Microsoft.AspNetCore.Components.Authorization
   @using Microsoft.AspNetCore.Components.Forms
   @using Microsoft.AspNetCore.Components.Routing
   @using Microsoft.AspNetCore.Components.Web
   @using Microsoft.AspNetCore.Components.Web.Virtualization
   @using Microsoft.JSInterop
   @using {APP NAMESPACE}
   ```

1. In the project's layout file (`Pages/Shared/_Layout.cshtml` in Razor Pages apps or `Views/Shared/_Layout.cshtml` in MVC apps):

   * Add the following `<base>` tag and <xref:Microsoft.AspNetCore.Components.Web.HeadOutlet> component Tag Helper to the `<head>` element:

     ```cshtml
     <base href="~/" />
     <component type="typeof(Microsoft.AspNetCore.Components.Web.HeadOutlet)" 
         render-mode="ServerPrerendered" />
     ```

     The `href` value (the *app base path*) in the preceding example assumes that the app resides at the root URL path (`/`). If the app is a sub-application, see [ASP.NET Core Blazor app base path](../host-and-deploy/app-base-path.md).

     The <xref:Microsoft.AspNetCore.Components.Web.HeadOutlet> component is used to render head (`<head>`) content for page titles (<xref:Microsoft.AspNetCore.Components.Web.PageTitle> component) and other head elements (<xref:Microsoft.AspNetCore.Components.Web.HeadContent> component) set by Razor components. For more information, see [Control head content in ASP.NET Core Blazor apps](control-head-content.md).

   * Add the following `<script>` tags for the Blazor script (`blazor.web.js`) immediately before the `Scripts` render section (`@await RenderSectionAsync(...)`):

     ```html
     <script src="_framework/blazor.web.js" autostart="false"></script>
     <script>
       Blazor.start({
         ssr: { disableDomPreservation: true }
       });
     </script>
     ```

     The framework adds the `blazor.web.js` script to the app. There's no need to manually add a `blazor.web.js` script file to the app.

     Setting `disableDomPreservation` to `true` turns off [enhanced navigation and form handling](../fundamentals/navigation.md#enhanced-navigation-and-form-handling), which is designed for pages rendered by Blazor Web Apps. Without this setting, each link click and each call to <xref:Microsoft.AspNetCore.Components.NavigationManager.NavigateTo*> requests the target page or view twice: first for enhanced navigation, then as a full page load. Error pages are also merged into the current page instead of loading. For more information, see [Disable enhanced navigation and form handling](../fundamentals/startup.md#disable-enhanced-navigation-and-form-handling).

   > [!NOTE]
   > Typically, the layout loads via a `_ViewStart.cshtml` file.
   >
   > The Blazor script is included by the framework if the project contains at least one Razor component file (`.razor`). If your app requires the Blazor script but doesn't contain at least one component, add the following MSBuild property to the app's project file to force unconditional script inclusion:
   >
   > ```xml
   > <RequiresAspNetWebAssets>true</RequiresAspNetWebAssets>
   > ```

1. Register the services for Razor components and interactive server-side rendering in `Program.cs` where services are registered:

   ```csharp
   builder.Services.AddRazorComponents()
       .AddInteractiveServerComponents();
   ```

1. Add the Blazor Hub endpoint to the endpoints of `Program.cs` where routes are mapped. Place the following line after the call to `MapRazorPages` (Razor Pages) or `MapControllerRoute` (MVC):

   ```csharp
   app.MapBlazorHub();
   ```

1. Integrate components into any page or view. For example, add a `Counter` component to the project's `Shared` folder.

   `Pages/Shared/Counter.razor` (Razor Pages) or `Views/Shared/Counter.razor` (MVC):

   ```razor
   <h1>Counter</h1>

   <p>Current count: @currentCount</p>

   <button class="btn btn-primary" @onclick="IncrementCount">Click me</button>

   @code {
       private int currentCount = 0;

       private void IncrementCount()
       {
           currentCount++;
       }
   }
   ```

   **Razor Pages**:

   In the project's `Index` page of a Razor Pages app, add the `Counter` component's namespace and embed the component into the page. When the `Index` page loads, the `Counter` component is prerendered in the page. In the following example, replace the `{APP NAMESPACE}` placeholder with the project's namespace.

   `Pages/Index.cshtml`:

   ```cshtml
   @page
   @using {APP NAMESPACE}.Pages.Shared
   @model IndexModel
   @{
       ViewData["Title"] = "Home page";
   }

   <component type="typeof(Counter)" render-mode="ServerPrerendered" />
   ```

   **MVC**:

   In the project's `Index` view of an MVC app, add the `Counter` component's namespace and embed the component into the view. When the `Index` view loads, the `Counter` component is prerendered in the page. In the following example, replace the `{APP NAMESPACE}` placeholder with the project's namespace.

   `Views/Home/Index.cshtml`:

   ```cshtml
   @using {APP NAMESPACE}.Views.Shared
   @{
       ViewData["Title"] = "Home Page";
   }

   <component type="typeof(Counter)" render-mode="ServerPrerendered" />
   ```

:::moniker-end

:::moniker range="< aspnetcore-12.0"

1. Add an imports file to the root folder of the project with the following content. Change the `{APP NAMESPACE}` placeholder to the namespace of the project.

   `_Imports.razor`:

   ```razor
   @using System.Net.Http
   @using Microsoft.AspNetCore.Authorization
   @using Microsoft.AspNetCore.Components.Authorization
   @using Microsoft.AspNetCore.Components.Forms
   @using Microsoft.AspNetCore.Components.Routing
   @using Microsoft.AspNetCore.Components.Web
   @using Microsoft.AspNetCore.Components.Web.Virtualization
   @using Microsoft.JSInterop
   @using {APP NAMESPACE}
   ```

1. In the project's layout file (`Pages/Shared/_Layout.cshtml` in Razor Pages apps or `Views/Shared/_Layout.cshtml` in MVC apps):

   * Add the following `<base>` tag and <xref:Microsoft.AspNetCore.Components.Web.HeadOutlet> component Tag Helper to the `<head>` element:

     ```cshtml
     <base href="~/" />
     <component type="typeof(Microsoft.AspNetCore.Components.Web.HeadOutlet)" 
         render-mode="ServerPrerendered" />
     ```

     The `href` value (the *app base path*) in the preceding example assumes that the app resides at the root URL path (`/`). If the app is a sub-application, see [ASP.NET Core Blazor app base path](../host-and-deploy/app-base-path.md).

     The <xref:Microsoft.AspNetCore.Components.Web.HeadOutlet> component is used to render head (`<head>`) content for page titles (<xref:Microsoft.AspNetCore.Components.Web.PageTitle> component) and other head elements (<xref:Microsoft.AspNetCore.Components.Web.HeadContent> component) set by Razor components. For more information, see [Control head content in ASP.NET Core Blazor apps](control-head-content.md).

   * Add a `<script>` tag for the `blazor.server.js` script immediately before the `Scripts` render section (`@await RenderSectionAsync(...)`):

     ```html
     <script src="_framework/blazor.server.js"></script>
     ```

     The framework adds the `blazor.server.js` script to the app. There's no need to manually add a `blazor.server.js` script file to the app.

   > [!NOTE]
   > Typically, the layout loads via a `_ViewStart.cshtml` file.

1. Register the Blazor Server services in `Program.cs` where services are registered:

   ```csharp
   builder.Services.AddServerSideBlazor();
   ```

1. Add the Blazor Hub endpoint to the endpoints of `Program.cs` where routes are mapped. Place the following line after the call to `MapRazorPages` (Razor Pages) or `MapControllerRoute` (MVC):

   ```csharp
   app.MapBlazorHub();
   ```

1. Integrate components into any page or view. For example, add a `Counter` component to the project's `Shared` folder.

   `Pages/Shared/Counter.razor` (Razor Pages) or `Views/Shared/Counter.razor` (MVC):

   ```razor
   <h1>Counter</h1>

   <p>Current count: @currentCount</p>

   <button class="btn btn-primary" @onclick="IncrementCount">Click me</button>

   @code {
       private int currentCount = 0;

       private void IncrementCount()
       {
           currentCount++;
       }
   }
   ```

   **Razor Pages**:

   In the project's `Index` page of a Razor Pages app, add the `Counter` component's namespace and embed the component into the page. When the `Index` page loads, the `Counter` component is prerendered in the page. In the following example, replace the `{APP NAMESPACE}` placeholder with the project's namespace.

   `Pages/Index.cshtml`:

   ```cshtml
   @page
   @using {APP NAMESPACE}.Pages.Shared
   @model IndexModel
   @{
       ViewData["Title"] = "Home page";
   }

   <component type="typeof(Counter)" render-mode="ServerPrerendered" />
   ```

   **MVC**:

   In the project's `Index` view of an MVC app, add the `Counter` component's namespace and embed the component into the view. When the `Index` view loads, the `Counter` component is prerendered in the page. In the following example, replace the `{APP NAMESPACE}` placeholder with the project's namespace.

   `Views/Home/Index.cshtml`:

   ```cshtml
   @using {APP NAMESPACE}.Views.Shared
   @{
       ViewData["Title"] = "Home Page";
   }

   <component type="typeof(Counter)" render-mode="ServerPrerendered" />
   ```

:::moniker-end

For more information, see the [Render components from a page or view](#render-components-from-a-page-or-view) section.

## Use routable components in a Razor Pages app

*This section pertains to adding components that are directly routable from user requests.*

To support routable Razor components in Razor Pages apps:

1. Follow the guidance in the [Configuration](#configuration) section.

1. Add an `App` component to the project root with the following content.

   `App.razor`:

   ```razor
   @using Microsoft.AspNetCore.Components.Routing

   <Router AppAssembly="typeof(App).Assembly">
       <Found Context="routeData">
           <RouteView RouteData="routeData" />
       </Found>
       <NotFound>
           <PageTitle>Not found</PageTitle>
           <p role="alert">Sorry, there's nothing at this address.</p>
       </NotFound>
   </Router>
   ```

1. Add a `_Host` page to the project with the following content. Replace the `{APP NAMESPACE}` placeholder with the app's namespace.

   `Pages/_Host.cshtml`:

   ```cshtml
   @page
   @addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers

   <component type="typeof(App)" render-mode="ServerPrerendered" />
   ```

   > [!NOTE]
   > The preceding example assumes that the <xref:Microsoft.AspNetCore.Components.Web.HeadOutlet> component and the Blazor script are rendered by the app's layout. For more information, see the [Configuration](#configuration) section.
   >
   > In .NET 10 or later, the Blazor script is included by the framework if the project contains at least one Razor component file (`.razor`). If your app requires the Blazor script but doesn't contain at least one component, add the following MSBuild property to the app's project file to force unconditional script inclusion:
   >
   > ```xml
   > <RequiresAspNetWebAssets>true</RequiresAspNetWebAssets>
   > ```
  
   <xref:Microsoft.AspNetCore.Mvc.Rendering.RenderMode> configures whether the `App` component:

   * Is prerendered into the page.
   * Is rendered as static HTML on the page or if it includes the necessary information to bootstrap a Blazor app from the user agent.

   For more information on the Component Tag Helper, including passing parameters and <xref:Microsoft.AspNetCore.Mvc.Rendering.RenderMode> configuration, see [Component Tag Helper in ASP.NET Core](../../mvc/views/tag-helpers/built-in/component-tag-helper.md).

1. In the `Program.cs` endpoints, add a low-priority route for the `_Host` page as the last endpoint:

   ```csharp
   app.MapFallbackToPage("/_Host");
   ```

1. Add routable components to the project. The following example is a `RoutableCounter` component based on the `Counter` component in the Blazor project templates.

   `Pages/RoutableCounter.razor`:

   ```razor
   @page "/routable-counter"

   <PageTitle>Routable Counter</PageTitle>

   <h1>Routable Counter</h1>

   <p>Current count: @currentCount</p>

   <button class="btn btn-primary" @onclick="IncrementCount">Click me</button>

   @code {
       private int currentCount = 0;

       private void IncrementCount()
       {
           currentCount++;
       }
   }
   ```

1. Run the project and navigate to the routable `RoutableCounter` component at `/routable-counter`.

For more information on namespaces, see the [Component namespaces](#component-namespaces) section.

## Use routable components in an MVC app

*This section pertains to adding components that are directly routable from user requests.*

To support routable Razor components in MVC apps:

1. Follow the guidance in the [Configuration](#configuration) section.

1. Add an `App` component to the project root with the following content.

   `App.razor`:

   ```razor
   @using Microsoft.AspNetCore.Components.Routing

   <Router AppAssembly="typeof(App).Assembly">
       <Found Context="routeData">
           <RouteView RouteData="routeData" />
       </Found>
       <NotFound>
           <PageTitle>Not found</PageTitle>
           <p role="alert">Sorry, there's nothing at this address.</p>
       </NotFound>
   </Router>
   ```

1. Add a `_Host` view to the project with the following content. Replace the `{APP NAMESPACE}` placeholder with the app's namespace.

   `Views/Home/_Host.cshtml`:

   ```cshtml
   @addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers

   <component type="typeof(App)" render-mode="ServerPrerendered" />
   ```

   > [!NOTE]
   > The preceding example assumes that the <xref:Microsoft.AspNetCore.Components.Web.HeadOutlet> component and the Blazor script are rendered by the app's layout. For more information, see the [Configuration](#configuration) section.
   >
   > In .NET 10 or later, the Blazor script is included by the framework if the project contains at least one Razor component file (`.razor`). If your app requires the Blazor script but doesn't contain at least one component, add the following MSBuild property to the app's project file to force unconditional script inclusion:
   >
   > ```xml
   > <RequiresAspNetWebAssets>true</RequiresAspNetWebAssets>
   > ```

   <xref:Microsoft.AspNetCore.Mvc.Rendering.RenderMode> configures whether the `App` component:

   * Is prerendered into the page.
   * Is rendered as static HTML on the page or if it includes the necessary information to bootstrap a Blazor app from the user agent.

   For more information on the Component Tag Helper, including passing parameters and <xref:Microsoft.AspNetCore.Mvc.Rendering.RenderMode> configuration, see [Component Tag Helper in ASP.NET Core](../../mvc/views/tag-helpers/built-in/component-tag-helper.md).

1. Add an action to the Home controller.

   `Controllers/HomeController.cs`:

   ```csharp
   public IActionResult Blazor()
   {
      return View("_Host");
   }
   ```

1. In the `Program.cs` endpoints, add a low-priority route for the controller action that returns the `_Host` view:

   ```csharp
   app.MapFallbackToController("Blazor", "Home");
   ```

1. Create a `Pages` folder in the MVC app and add routable components. The following example is a `RoutableCounter` component based on the `Counter` component in the Blazor project templates.

   `Pages/RoutableCounter.razor`:

   ```razor
   @page "/routable-counter"

   <PageTitle>Routable Counter</PageTitle>

   <h1>Routable Counter</h1>

   <p>Current count: @currentCount</p>

   <button class="btn btn-primary" @onclick="IncrementCount">Click me</button>

   @code {
       private int currentCount = 0;

       private void IncrementCount()
       {
           currentCount++;
       }
   }
   ```

1. Run the project and navigate to the routable `RoutableCounter` component at `/routable-counter`.

For more information on namespaces, see the [Component namespaces](#component-namespaces) section.

## Render components from a page or view

*This section pertains to adding components to pages or views, where the components aren't directly routable from user requests.*

To render a component from a page or view, use the [Component Tag Helper](../../mvc/views/tag-helpers/built-in/component-tag-helper.md).

### Render stateful interactive components

Stateful interactive components can be added to a Razor page or view.

When the page or view renders:

* The component is prerendered with the page or view.
* The initial component state used for prerendering is lost.
* New component state is created when the SignalR connection is established.

The following Razor page renders a `Counter` component:

```cshtml
<h1>Razor Page</h1>

<component type="typeof(Counter)" render-mode="ServerPrerendered" 
    param-InitialValue="InitialValue" />

@functions {
    [BindProperty(SupportsGet=true)]
    public int InitialValue { get; set; }
}
```

For more information, see [Component Tag Helper in ASP.NET Core](../../mvc/views/tag-helpers/built-in/component-tag-helper.md).

### Render noninteractive components

In the following Razor page, the `Counter` component is statically rendered with an initial value that's specified using a form. Since the component is statically rendered, the component isn't interactive:

```cshtml
<h1>Razor Page</h1>

<form>
    <input type="number" asp-for="InitialValue" />
    <button type="submit">Set initial value</button>
</form>

<component type="typeof(Counter)" render-mode="Static" 
    param-InitialValue="InitialValue" />

@functions {
    [BindProperty(SupportsGet=true)]
    public int InitialValue { get; set; }
}
```

For more information, see [Component Tag Helper in ASP.NET Core](../../mvc/views/tag-helpers/built-in/component-tag-helper.md).

:::moniker range=">= aspnetcore-12.0"

## Render WebAssembly components

*This section pertains to components that run in the browser on WebAssembly.*

Components rendered with the `WebAssembly` or `WebAssemblyPrerendered` render mode run in the browser. Their code must be in a Blazor WebAssembly project that the app references. The project is set up like the `.Client` project of a Blazor Web App.

1. Add a Blazor WebAssembly project to the solution with the following project file. Replace the `{VERSION}` placeholder with the version of the `Microsoft.AspNetCore.Components.WebAssembly` package that matches the app's framework version.

   `{CLIENT PROJECT}.csproj`:

   ```xml
   <Project Sdk="Microsoft.NET.Sdk.BlazorWebAssembly">

     <PropertyGroup>
       <TargetFramework>net12.0</TargetFramework>
       <Nullable>enable</Nullable>
       <ImplicitUsings>enable</ImplicitUsings>
       <NoDefaultLaunchSettingsFile>true</NoDefaultLaunchSettingsFile>
       <StaticWebAssetProjectMode>Default</StaticWebAssetProjectMode>
     </PropertyGroup>

     <ItemGroup>
       <PackageReference Include="Microsoft.AspNetCore.Components.WebAssembly" Version="{VERSION}" />
     </ItemGroup>

   </Project>
   ```

   Add a `Program.cs` file to the project:

   ```csharp
   using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

   var builder = WebAssemblyHostBuilder.CreateDefault(args);

   await builder.Build().RunAsync();
   ```

1. Add a reference to the client project in the app's project file. In the following example, replace the `{CLIENT PROJECT}` placeholder with the name of the client project.

   ```xml
   <ItemGroup>
     <ProjectReference Include="..\{CLIENT PROJECT}\{CLIENT PROJECT}.csproj" />
   </ItemGroup>
   ```

1. In the app's `Program.cs` file, add the services for interactive WebAssembly rendering with <xref:Microsoft.Extensions.DependencyInjection.WebAssemblyRazorComponentsBuilderExtensions.AddInteractiveWebAssemblyComponents*>:

   ```csharp
   builder.Services.AddRazorComponents()
       .AddInteractiveServerComponents()
       .AddInteractiveWebAssemblyComponents();
   ```

   If the app doesn't render Server components, remove the call to <xref:Microsoft.Extensions.DependencyInjection.ServerRazorComponentsBuilderExtensions.AddInteractiveServerComponents*> and the call to <xref:Microsoft.AspNetCore.Builder.ComponentEndpointRouteBuilderExtensions.MapBlazorHub*>.

   The app serves the client project's framework files (`_framework`) with the endpoints mapped by <xref:Microsoft.AspNetCore.Builder.StaticAssetsEndpointRouteBuilderExtensions.MapStaticAssets*>, which the Razor Pages and MVC project templates call.

1. Add components to the client project and render them with the `WebAssemblyPrerendered` or `WebAssembly` render mode. In the following example, the `Counter` component is in the root folder of the client project, and the `{CLIENT PROJECT NAMESPACE}` placeholder is the namespace of the client project.

   ```cshtml
   @using {CLIENT PROJECT NAMESPACE}

   <component type="typeof(Counter)" render-mode="WebAssemblyPrerendered" />
   ```

A page or view can render either Server components or WebAssembly components, but not both. If the layout renders the <xref:Microsoft.AspNetCore.Components.Web.HeadOutlet> component, use the render mode of the page's components. For example, in an app that only renders WebAssembly components:

```cshtml
<component type="typeof(Microsoft.AspNetCore.Components.Web.HeadOutlet)" 
    render-mode="WebAssemblyPrerendered" />
```

To make the state used during prerendering available to the components in the browser, see the [Persist prerendered state](#persist-prerendered-state) section.

## JavaScript initializers

[JavaScript (JS) initializers](../fundamentals/startup.md#javascript-initializers) run on pages and views that render interactive components:

* For Server components, the `beforeServerStart` and `afterServerStarted` callbacks of the app and the libraries that it references run. For modules that don't export them, the `beforeStart` and `afterStarted` callbacks run instead.
* For WebAssembly components, the `beforeWebAssemblyStart` and `afterWebAssemblyStarted` callbacks of the client project and the libraries that it references run. For modules that don't export them, the `beforeStart` and `afterStarted` callbacks run instead.

The `beforeWebStart` and `afterWebStarted` callbacks don't run on pages and views.

:::moniker-end

## Component namespaces

When using a custom folder to hold the project's Razor components, add the namespace representing the folder to either the page/view or to the `_ViewImports.cshtml` file. In the following example:

* Components are stored in the `Components` folder of the project.
* The `{APP NAMESPACE}` placeholder is the project's namespace. `Components` represents the name of the folder.

```cshtml
@using {APP NAMESPACE}.Components
```

The `_ViewImports.cshtml` file is located in the `Pages` folder of a Razor Pages app or the `Views` folder of an MVC app.

For more information, see [ASP.NET Core Razor components](index.md#component-name-class-name-and-namespace).

## Persist prerendered state

Without persisting prerendered state, state used during prerendering is lost and must be recreated when the app is fully loaded. If any state is setup asynchronously, the UI may flicker as the prerendered UI is replaced with temporary placeholders and then fully rendered again.

To persist state for prerendered components, use the [Persist Component State Tag Helper](../../mvc/views/tag-helpers/built-in/persist-component-state.md) ([reference source](https://github.com/dotnet/aspnetcore/blob/main/src/Mvc/Mvc.TagHelpers/src/PersistComponentStateTagHelper.cs)). Add the Tag Helper's tag, `<persist-component-state />`, inside the closing `</body>` tag of the `_Host` page in an app that prerenders components.

[!INCLUDE[](~/includes/aspnetcore-repo-ref-source-links.md)]

In `Pages/_Host.cshtml` of Blazor apps that are `ServerPrerendered` in a Blazor Server app:

```cshtml
<body>
    ...

    <persist-component-state />
</body>
```



Decide what state to persist using the <xref:Microsoft.AspNetCore.Components.PersistentComponentState> service. The [`[PersistentState]` attribute](xref:Microsoft.AspNetCore.Components.PersistentStateAttribute) applied to a `public` property registers a callback to persist the state during prerendering and loads it when the component renders interactively or the service is instantiated.

In the following example, the `{TYPE}` placeholder represents the type of data to persist (for example, `WeatherForecast[]`).

```razor
@code {
    [PersistentState]
    public {TYPE} Data { get; set; }

    protected override async Task OnInitializedAsync()
    {
        Data ??= await ...;
    }
}
```

In the following example, the `WeatherForecastPreserveState` component persists weather forecast state during prerendering and then retrieves the state to initialize the component. The [Persist Component State Tag Helper](../../mvc/views/tag-helpers/built-in/persist-component-state.md) persists the component state after all component invocations.

`WeatherForecastPreserveState.razor`:

```razor
@page "/weather-forecast-preserve-state"
@using BlazorSample.Shared
@inject IWeatherForecastService WeatherForecastService

<PageTitle>Weather Forecast</PageTitle>

<h1>Weather forecast</h1>

<p>This component demonstrates fetching data from the server.</p>

@if (Forecasts == null)
{
    <p><em>Loading...</em></p>
}
else
{
    <table class="table">
        <thead>
            <tr>
                <th>Date</th>
                <th>Temp. (C)</th>
                <th>Temp. (F)</th>
                <th>Summary</th>
            </tr>
        </thead>
        <tbody>
            @foreach (var forecast in Forecasts)
            {
                <tr>
                    <td>@forecast.Date.ToShortDateString()</td>
                    <td>@forecast.TemperatureC</td>
                    <td>@forecast.TemperatureF</td>
                    <td>@forecast.Summary</td>
                </tr>
            }
        </tbody>
    </table>
}

@code {
    [PersistentState]
    public WeatherForecast[]? Forecasts { get; set; }

    protected override async Task OnInitializedAsync()
    {
        Forecasts ??= await WeatherForecastService.GetForecastAsync(
            DateOnly.FromDateTime(DateTime.Now));
    }
}
```




By initializing components with the same state used during prerendering, any expensive initialization steps are only executed once. The rendered UI also matches the prerendered UI, so no flicker occurs in the browser.

The persisted prerendered state is transferred to the client, where it's used to restore the component state. [ASP.NET Core Data Protection](../../security/data-protection/introduction.md) ensures that the data is transferred securely in Blazor Server apps.

## Prerendered state size and SignalR message size limit

A large prerendered state size may exceed Blazor's SignalR circuit message size limit, which results in the following:

* The SignalR circuit fails to initialize with an error on the client: :::no-loc text="Circuit host not initialized.":::
* The reconnection UI on the client appears when the circuit fails. Recovery isn't possible.

To resolve the problem, use ***either*** of the following approaches:

* Reduce the amount of data that you are putting into the prerendered state.
* Increase the [SignalR message size limit](../fundamentals/signalr.md#server-side-circuit-handler-options). ***WARNING***: Increasing the limit may increase the risk of Denial of Service (DoS) attacks.

:::moniker range=">= aspnetcore-12.0"

## Migrate from the `blazor.server.js` script

Apps that follow the guidance for earlier versions of this article use the `blazor.server.js` script. To use the `blazor.web.js` script instead:

1. In `Program.cs`, replace the call to <xref:Microsoft.Extensions.DependencyInjection.ComponentServiceCollectionExtensions.AddServerSideBlazor*> with the following code:

   ```csharp
   builder.Services.AddRazorComponents()
       .AddInteractiveServerComponents();
   ```

   Circuit options passed to `AddServerSideBlazor` can be passed to <xref:Microsoft.Extensions.DependencyInjection.ServerRazorComponentsBuilderExtensions.AddInteractiveServerComponents*> instead. Calls to `AddCircuitOptions` and `AddHubOptions` can be chained to `AddInteractiveServerComponents`.

1. Keep the call to <xref:Microsoft.AspNetCore.Builder.ComponentEndpointRouteBuilderExtensions.MapBlazorHub*>.

1. In the layout, replace the `blazor.server.js` script with the `blazor.web.js` script and the `Blazor.start` call shown in the [Configuration](#configuration) section.

1. If the app passes options to `Blazor.start`, move the circuit options under the `circuit` property. For example, the following options for the `blazor.server.js` script:

   ```javascript
   Blazor.start({
     reconnectionOptions: {
       maxRetries: 3
     }
   });
   ```

   Become the following options for the `blazor.web.js` script:

   ```javascript
   Blazor.start({
     circuit: {
       reconnectionOptions: {
         maxRetries: 3
       }
     },
     ssr: { disableDomPreservation: true }
   });
   ```

   For more information, see [ASP.NET Core Blazor startup](../fundamentals/startup.md).

1. Check that the app's [JavaScript initializers](#javascript-initializers) use callbacks that run on pages and views.

With the `blazor.web.js` script, calling <xref:Microsoft.AspNetCore.Components.NavigationManager.NavigateTo*> with a URL of the app loads the requested page or view. With the `blazor.server.js` script, the URL changes but the page or view isn't loaded unless `forceLoad` is `true` or a router component handles the URL.

:::moniker-end

## Additional Blazor Server resources

* [State management: Protected browser storage: Handle prerendering](../state-management/protected-browser-storage.md#handle-prerendering)
* Razor component lifecycle subjects that pertain to prerendering
  * [Component initialization (`OnInitialized{Async}`)](lifecycle.md#component-initialization-oninitializedasync)
  * [After component render (`OnAfterRender{Async}`)](lifecycle.md#after-component-render-onafterrenderasync)
  * [Stateful reconnection after prerendering](lifecycle.md#stateful-reconnection-after-prerendering)
  * [Prerendering with JavaScript interop](lifecycle.md#prerendering-with-javascript-interop)
* [Authentication and authorization: General aspects](../security/index.md#aspnet-core-blazor-authentication-and-authorization)
* [Handle Errors: Prerendering](../fundamentals/handle-errors.md#prerendering)
* [Host and deploy ASP.NET Core server-side Blazor apps](../host-and-deploy/server/index.md)
* [Threat mitigation: Cross-site scripting (XSS)](../security/interactive-server-side-rendering.md#cross-site-scripting-xss)
* <xref:Microsoft.AspNetCore.Components.Routing.Router.OnNavigateAsync> is executed *twice* when prerendering: [Handle asynchronous navigation events with `OnNavigateAsync`](../fundamentals/routing.md#handle-asynchronous-navigation-events-with-onnavigateasync)
