---
title: Dependency injection into views in ASP.NET Core
ai-usage: ai-assisted
description: Learn how ASP.NET Core supports dependency injection into MVC views.
monikerRange: '>= aspnetcore-10.0'
ms.date: 10/14/2016
---
# Dependency injection into views in ASP.NET Core

ASP.NET Core supports [dependency injection](../../fundamentals/dependency-injection.md) into views. This can be useful for view-specific services, such as localization or data required only for populating view elements. Most of the data views display should be passed in from the controller.

[View or download sample code](https://github.com/dotnet/AspNetCore.Docs/tree/main/aspnetcore/mvc/views/dependency-injection/samples/6.0) ([how to download](../../fundamentals/index.md#how-to-download-a-sample))

## Configuration injection

The values in settings files, such as `appsettings.json` and `appsettings.Development.json`, can be injected into a view. Consider the `appsettings.Development.json` from the [sample code](https://github.com/dotnet/AspNetCore.Docs/tree/main/aspnetcore/mvc/views/dependency-injection/samples/6.0):

[!code-json[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/appsettings.Development.json?highlight=8-11)]

The following markup displays the configuration value in a Razor Pages view:

[!code-cshtml[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Pages/Privacy.cshtml?highlight=3,4,13)]

The following markup displays the configuration value in a MVC view:

[!code-cshtml[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Views/Home/Privacy.cshtml?highlight=1-2,11)]

For more information, see [Configuration in ASP.NET Core](../../fundamentals/configuration/index.md)

## Service injection

A service can be injected into a view using the `@inject` directive.

[!code-cshtml[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Views/ToDo/Index.cshtml?highlight=4,5,15,16,17)]

This view displays a list of `ToDoItem` instances, along with a summary showing overall statistics. The summary is populated from the injected `StatisticsService`. This service is registered for dependency injection in `ConfigureServices` in `Program.cs`:

[!code-csharp[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Program.cs?highlight=11,12)]

The `StatisticsService` performs some calculations on the set of `ToDoItem` instances, which it accesses via a repository:

[!code-csharp[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Models/Services/StatisticsService.cs?highlight=15,20,25)]

The sample repository uses an in-memory collection. An in-memory implementation shouldn't be used for large, remotely accessed data sets.

The sample displays data from the model bound to the view and the service injected into the view:

![To Do view listing total items, completed items, average priority, and a list of tasks with their priority levels and boolean values indicating completion.](dependency-injection/_static/screenshot.png)

## Populating Lookup Data

View injection can be useful to populate options in UI elements, such as dropdown lists. Consider a user profile form that includes options for specifying gender, state, and other preferences. Rendering such a form using a standard approach might require the controller or Razor Page to:

* Request data access services for each of the sets of options.
* Populate a model or `ViewBag` with each set of options to be bound.

An alternative approach injects services directly into the view to obtain the options. This minimizes the amount of code required by the controller or razor Page, moving this view element construction logic into the view itself. The controller action or Razor Page to display a profile editing form only needs to pass the form the profile instance:

[!code-csharp[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Controllers/ProfileController.cs)]

The HTML form used to update the preferences includes dropdown lists for three of the properties:

![Update Profile view with a form allowing the entry of name, gender, state, and favorite Color.](dependency-injection/_static/updateprofile.png)

These lists are populated by a service that has been injected into the view:

[!code-cshtml[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Views/Profile/Index.cshtml?highlight=4,16,17,21,22,26,27)]

The `ProfileOptionsService` is a UI-level service designed to provide just the data needed for this form:

[!code-csharp[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Models/Services/ProfileOptionsService.cs)]

Note an unregistered type throws an exception at runtime because the service provider is internally queried via <xref:Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService*>.

## Overriding Services

In addition to injecting new services, this technique can be used to override previously injected services on a page. The figure below shows all of the fields available on the page used in the first example:

![Intellisense contextual menu on a typed @ symbol listing Html, Component, StatsService, and Url fields](dependency-injection/_static/razor-fields.png)

The default fields include `Html`, `Component`, and `Url`. To replace the default HTML Helpers with a custom version, use `@inject`:

[!code-cshtml[](~/mvc/views/dependency-injection/samples/6.0/WebViewInject/Views/Helper/Index.cshtml?highlight=3,11)]

## See Also

* Simon Timms Blog: [Getting Lookup Data Into Your View](https://blog.simontimms.com/2015/06/09/getting-lookup-data-into-you-view/)
