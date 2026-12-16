---
title: Make an ASP.NET Core app's content localizable
ai-usage: ai-assisted
description: Learn how to make an ASP.NET Core app's content localizable to prepare the app for localizing content into different languages and cultures.
monikerRange: '>= aspnetcore-10.0'
ms.date: 12/16/2026
---
# Make an ASP.NET Core app's content localizable

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]

By [Hisham Bin Ateya](https://twitter.com/hishambinateya), [Damien Bowden](https://github.com/damienbod), [Bart Calixto](https://twitter.com/bartmax), and [Nadeem Afana](https://afana.me/)

This article explains how to wrap localizable content with code that facilitates replacing that content for different cultures.

## `IStringLocalizer`

<xref:Microsoft.Extensions.Localization.IStringLocalizer> and <xref:Microsoft.Extensions.Localization.IStringLocalizer`1> were architected to improve productivity when developing localized apps. `IStringLocalizer` uses the <xref:System.Resources.ResourceManager> and <xref:System.Resources.ResourceReader> to provide culture-specific resources at run time. The interface has an indexer and an `IEnumerable` for returning localized strings. `IStringLocalizer` doesn't require storing the default language strings in a resource file. You can develop an app targeted for localization and not need to create resource files early in development.

The following code example shows how to wrap the string ":::no-loc text="About Title":::" for localization.

[!code-csharp[](~/fundamentals/localization/samples/10.x/Localization/Controllers/AboutController.cs)]

In the preceding code, the `IStringLocalizer<T>` implementation comes from [dependency injection (DI)](~/fundamentals/dependency-injection.md). If the localized value of "About Title" isn't found, then the indexer key is returned, that is, the string ":::no-loc text="About Title":::."

You can leave the default language literal strings in the app and wrap them in the localizer, so that you can focus on developing the app. You develop an app with your default language and prepare it for the localization step without first creating a default resource file.

Alternatively, you can use the traditional approach and provide a key to retrieve the default language string. For many developers, the new workflow of not having a default language `.resx` file and simply wrapping the string literals can reduce the overhead of localizing an app. Other developers prefer the traditional work flow as it can be easier to work with long string literals and easier to update localized strings.

## `IHtmlLocalizer`

<xref:Microsoft.AspNetCore.Mvc.Localization.IHtmlLocalizer> is the base non-generic interface that defines HTML-aware localization behavior, while <xref:Microsoft.AspNetCore.Mvc.Localization.IHtmlLocalizer`1> is a generic wrapper interface that inherits from `IHtmlLocalizer` and tells the DI container which `.resx` resource file to load.

The framework HTML-encodes arguments that are formatted in the resource string but doesn't HTML-encode the resource string itself. In the following highlighted code, only the value of the `name` parameter is HTML-encoded:

[!code-csharp[](~/fundamentals/localization/samples/10.x/Localization/Controllers/BookController.cs?highlight=3,5,20&start=1&end=24)]

Generally, we recommend only localizing text, not HTML.

## `IStringLocalizerFactory`

At the lowest level, <xref:Microsoft.Extensions.Localization.IStringLocalizerFactory> can be retrieved from of DI. The following code demonstrates both of the factory overload <xref:Microsoft.Extensions.Localization.IStringLocalizerFactory.Create*> methods:

[!code-csharp[](~/fundamentals/localization/samples/10.x/Localization/Controllers/TestController.cs?highlight=6-12&name=snippet_1)]

## Shared resources

Partition localized strings by controller or area, or have just one container. In the sample app, a marker class named `SharedResource` is used for shared resources. The marker class is never called:

[!code-csharp[](~/fundamentals/localization/samples/10.x/Localization/SharedResource.cs)]

In the following sample, the `InfoController` and the `SharedResource` localizers are used:

[!code-csharp[](~/fundamentals/localization/samples/10.x/Localization/Controllers/InfoController.cs?name=snippet_1)]

For Blazor guidance, see [ASP.NET Core Blazor globalization and localization: Shared resources](../../blazor/globalization-localization.md#shared-resources).

## View localization

The <xref:Microsoft.AspNetCore.Mvc.Localization.IViewLocalizer> service provides localized strings for a [view](../../mvc/views/overview.md). The `ViewLocalizer` class implements this interface and finds the resource location from the view file path. The following code shows how to use the default implementation of `IViewLocalizer`:

[!code-cshtml[](~/fundamentals/localization/samples/10.x/Localization/Views/Home/About.cshtml)]

The default implementation of `IViewLocalizer` finds the resource file based on the view's file name. There's no option to use a global shared resource file. `ViewLocalizer` implements the localizer using `IHtmlLocalizer`, so Razor doesn't HTML-encode the localized string. You can parameterize resource strings, and `IViewLocalizer` HTML-encodes the parameters but not the resource string. Consider the following Razor markup:

```cshtml
@Localizer["<i>Hello</i> <b>{0}!</b>", UserManager.GetUserName(User)]
```

A French resource file could contain the following values:

| Key                        | Value                         |
| -------------------------- | ----------------------------- |
| `<i>Hello</i> <b>{0}!</b>` | `<i>Bonjour</i> <b>{0} !</b>` |

The rendered view contains the HTML markup from the resource file.

Generally, ***only localize text***, not HTML.

To use a shared resource file in a view, inject <xref:Microsoft.AspNetCore.Mvc.Localization.IHtmlLocalizer`1>:

[!code-cshtml[](~/fundamentals/localization/samples/10.x/Localization/Views/Test/About.cshtml?highlight=5,12)]

## Data annotations localization

Data annotations error messages are localized with <xref:Microsoft.Extensions.Localization.IStringLocalizer`1>. Using the option `ResourcesPath = "Resources"`, the error messages in `RegisterViewModel` can be stored in either of the following paths:

* `Resources/ViewModels.Account.RegisterViewModel.fr.resx`
* `Resources/ViewModels/Account/RegisterViewModel.fr.resx`

[!code-csharp[](~/fundamentals/localization/samples/10.x/Localization/ViewModels/Account/RegisterViewModel.cs)]

Non-validation attributes are localized.

### How to use one resource string for multiple classes

The following code shows how to use one resource string for validation attributes with multiple classes:

```csharp
services.AddMvc()
    .AddDataAnnotationsLocalization(options => {
        options.DataAnnotationLocalizerProvider = (type, factory) =>
            factory.Create(typeof(SharedResource));
    });
```

In the preceding code, `SharedResource` is the class corresponding to the `.resx` file where the validation messages are stored. With this approach, data annotations only use `SharedResource`, rather than the resource for each class.

:::moniker range=">= aspnetcore-11.0"

## Data annotations localization in Minimal APIs and Blazor

Validation error messages and the display names of validated members are localized by <xref:Microsoft.Extensions.Validation?displayProperty=fullName>, which is the validation pipeline used by Minimal APIs and Blazor forms.

Localization activates automatically when an <xref:Microsoft.Extensions.Localization.IStringLocalizerFactory> is registered. Call <xref:Microsoft.Extensions.DependencyInjection.LocalizationServiceCollectionExtensions.AddLocalization*> together with <xref:Microsoft.Extensions.DependencyInjection.ValidationServiceCollectionExtensions.AddValidation*>:

```csharp
builder.Services.AddLocalization();
builder.Services.AddValidation();
```

For the message lookup key conventions, shared resource files, custom message formatting, and the full set of options, see [Validation in ASP.NET Core](../validation.md#localize-validation-messages).

The integration doesn't apply to MVC and Razor Pages apps. For those frameworks, see [Model validation in ASP.NET Core MVC](../../mvc/models/validation.md).

:::moniker-end

## Configure localization services

Localization services are configured in `Program.cs`:

[!code-csharp[](~/fundamentals/localization/samples/10.x/Localization/Program.cs?name=snippet_LocalizationConfigurationServices)]

* <xref:Microsoft.Extensions.DependencyInjection.LocalizationServiceCollectionExtensions.AddLocalization*> adds the localization services to the services container, including implementations for <xref:Microsoft.Extensions.Localization.IStringLocalizer`1> and <xref:Microsoft.Extensions.Localization.IStringLocalizerFactory>. The preceding code also sets the resources path to "Resources".

* <xref:Microsoft.Extensions.DependencyInjection.MvcLocalizationMvcBuilderExtensions.AddViewLocalization*> adds support for localized view files. In this sample, view localization is based on the view file suffix. For example "`fr`" in the `Index.fr.cshtml` file.

* <xref:Microsoft.Extensions.DependencyInjection.MvcDataAnnotationsMvcBuilderExtensions.AddDataAnnotationsLocalization*> adds support for localized <xref:Microsoft.AspNetCore.Mvc.DataAnnotations> validation messages through <xref:Microsoft.Extensions.Localization.IStringLocalizer> abstractions.

[!INCLUDE[](~/includes/localization/currency.md)]

## Related content

* [Provide localized resources for the languages and cultures the app supports](provide-resources.md)
* [Implement a strategy to select the language/culture for each request](select-language-culture.md)
* [Globalization and localization in ASP.NET Core: Related content](overview.md#related-content)
