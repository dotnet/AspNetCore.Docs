---
title: Provide localized resources for languages and cultures in an ASP.NET Core app
description: Learn how to provide localized resources for localizing content of an ASP.NET Core app into different languages and cultures.
monikerRange: '>= aspnetcore-10.0'
ms.date: 12/15/2026
---
# Provide localized resources for languages and cultures in an ASP.NET Core app

[!INCLUDE[](~/includes/not-latest-version-without-not-supported-content.md)]

By [Rick Anderson](https://twitter.com/RickAndMSFT), [Damien Bowden](https://github.com/damienbod), [Bart Calixto](https://twitter.com/bartmax), [Nadeem Afana](https://afana.me/), and [Hisham Bin Ateya](https://twitter.com/hishambinateya)

This article explains how to provide localized strings in resource files.

## `SupportedCultures` and `SupportedUICultures`

ASP.NET Core has two collections of culture values, <xref:Microsoft.AspNetCore.Builder.RequestLocalizationOptions.SupportedCultures> and <xref:Microsoft.AspNetCore.Builder.RequestLocalizationOptions.SupportedUICultures>. The <xref:System.Globalization.CultureInfo> object for `SupportedCultures` determines the results of culture-dependent functions, such as date, time, number, and currency formatting. `SupportedCultures` also determines the sorting order of text, casing conventions, and string comparisons. See <xref:System.StringComparer.CurrentCulture?displayProperty=nameWithType> for more information on how the server gets the culture. The `SupportedUICultures` determines which translated strings (from `.resx` files) are looked up by the <xref:System.Resources.ResourceManager>. The `ResourceManager` looks up culture-specific strings that are determined by `CurrentUICulture`. Every thread in .NET has `CurrentCulture` and `CurrentUICulture` objects. ASP.NET Core inspects these values when rendering culture-dependent functions. For example, if the current thread's culture is set to `en-US` (English, United States), `DateTime.Now.ToLongDateString()` displays "Thursday, February 18, 2016," but if `CurrentCulture` is set to `es-ES` (Spanish, Spain) the output is "jueves, 18 de febrero de 2016."

## Resource files

A resource file is a useful mechanism for separating localizable strings from code. Translated strings for the non-default language are isolated in *.resx* resource files. For example, you might want to create a Spanish resource file named *Welcome.es.resx* containing translated strings. "es" is the language code for Spanish. To create this resource file in Visual Studio:

1. In **Solution Explorer**, right-click on the folder where you're placing the resource file and select **Add** > **New Item**.

   ![Nested contextual menu: In Solution Explorer, a contextual menu is open for Resources. A second contextual menu is open for Add showing the New Item command highlighted.](~/fundamentals/localization/_static/newi.png)

1. In the **Search installed templates** box, enter "resource" and name the file.

   ![Add New Item dialog](~/fundamentals/localization/_static/res.png)

1. Enter the key value (native string) in the **Name** column and the translated string in the **Value** column.

   ![Welcome.es.resx file (the Welcome resource file for Spanish) with the word Hello in the Name column and the word Hola (Hello in Spanish) in the Value column](~/fundamentals/localization/_static/hola.png)

   Visual Studio shows the `Welcome.es.resx` file.

   ![Solution Explorer showing the Welcome Spanish (es) resource file](~/fundamentals/localization/_static/se.png)

> [!NOTE]
> [Tim Heuer's ResX Viewer and Editor](https://marketplace.visualstudio.com/items?itemName=TimHeuer.resx-editor) provides an alternate mechanism to work with resource files when using Visual Studio Code.

## Resource file naming

Resources are named for the full type name of their class minus the assembly name. For example, a French resource in a project whose main assembly is `LocalizationWebsite.Web.dll` for the class `LocalizationWebsite.Web.Startup` is named `Startup.fr.resx`. A resource for the class `LocalizationWebsite.Web.Controllers.HomeController` is named `Controllers.HomeController.fr.resx`. If the targeted class's namespace isn't the same as the assembly name, the full type name is required. In the sample project, a resource for the type `ExtraNamespace.Tools` is named `ExtraNamespace.Tools.fr.resx`.

In the sample project, the `ConfigureServices` method sets the `ResourcesPath` to "`Resources`", so the project relative path for the `Home` controller's French resource file is `Resources/Controllers.HomeController.fr.resx`. Alternatively, use folders to organize resource files. For the `Home` controller, the path is `Resources/Controllers/HomeController.fr.resx`. If you don't use the `ResourcesPath` option, the `.resx` file goes in the project's base directory. The resource file for `HomeController` is named `Controllers.HomeController.fr.resx`. Whether to use the dot naming convention or path naming convention to organize your files is up to you.

| Resource name | Dot or path naming |
| --- | --- |
| `Resources/Controllers.HomeController.fr.resx` | Dot |
| `Resources/Controllers/HomeController.fr.resx` | Path |

Resource files using `@inject IViewLocalizer` in Razor views follow a similar pattern. The resource file for a view can be named using either dot-naming or path-naming. Razor view resource files mimic the path of their associated view file. Assuming the `ResourcesPath` is set to "`Resources`," the French resource file associated with the `Views/Home/About.cshtml` view could be either of the following:

* `Resources/Views/Home/About.fr.resx`
* `Resources/Views.Home.About.fr.resx`

If you don't use the `ResourcesPath` option, the `.resx` file for a view is located in the same folder as the view.

## RootNamespaceAttribute 

The <xref:Microsoft.Extensions.Localization.RootNamespaceAttribute> attribute provides the root namespace of an assembly when the root namespace of an assembly is different than the assembly name. 

> [!WARNING]
> This can occur when a project's name is not a valid .NET identifier. For instance `my-project-name.csproj` uses the root namespace `my_project_name` and the assembly name `my-project-name` leading to this error. 

If the root namespace of an assembly is different than the assembly name:

* Localization doesn't work by default.
* Localization fails due to the way resources are searched for within the assembly. `RootNamespace` is a build-time value which isn't available to the executing process. 

If the `RootNamespace` is different from the `AssemblyName`, include the following in `AssemblyInfo.cs` (with parameter values replaced with the actual values):

```csharp
using System.Reflection;
using Microsoft.Extensions.Localization;

[assembly: ResourceLocation("Resource Folder Name")]
[assembly: RootNamespace("App Root Namespace")]
```

The preceding code enables the successful resolution of `.resx` files.

## Culture fallback behavior

When searching for a resource, localization engages in *culture fallback*. Starting from the requested culture, if not found, it reverts to the parent culture of that culture. As an aside, the <xref:System.Globalization.CultureInfo.Parent?displayProperty=nameWithType> property represents the parent culture. This usually (but not always) means removing the national signifier from the language-and-culture code. For example, the dialect of Spanish spoken in Mexico is `es-MX` with the parent `es`, which is non-specific Spanish.

Imagine your site receives a request for a "`Welcome`" resource using culture `fr-CA`. The localization system looks for the following resources, in order, and selects the first match:

* `Welcome.fr-CA.resx`
* `Welcome.fr.resx`
* `Welcome.resx` (if the `NeutralResourcesLanguage` is `fr-CA`)

As an example, if you remove the `.fr` culture designator and you have the culture set to French, the default resource file is read and strings are localized. The <xref:System.Resources.ResourceManager> designates a default or fallback resource for when nothing meets your requested culture. If you want to just return the key when missing a resource for the requested culture, you must not have a default resource file.

## Generate resource files with Visual Studio

If you create a resource file in Visual Studio without a culture in the file name (for example, `Welcome.resx`), Visual Studio creates a C# class with a property for each string. That's usually not what you want when developing an app in ASP.NET Core. You typically don't have a default `.resx` resource file (a `.resx` file without the culture name). We recommend creating the `.resx` file with a culture name (for example `Welcome.fr.resx`). When you create a `.resx` file with a culture name, Visual Studio doesn't generate the class file.

### Add other cultures

Each language and culture combination (other than the default language) requires a unique resource file. You create resource files for different cultures and locales by creating new resource files in which the language codes are part of the file name (for example, **`en-us`**, **`fr-ca`**, and **`en-gb`**). These codes are placed between the file name and the `.resx` file extension, as in `Welcome.es-MX.resx` (Spanish/Mexico).

## Related content

* [Make the app's content localizable](make-content-localizable.md)
* [Implement a strategy to select the language/culture for each request](select-language-culture.md)
* [Globalization and localization in ASP.NET Core: Related content](overview.md#related-content)
