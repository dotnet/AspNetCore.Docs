---
title: Persist Component State Tag Helper in ASP.NET Core
description: Learn how to use the ASP.NET Core Persist Component State Tag Helper to persist state when prerendering components.
monikerRange: '>= aspnetcore-10.0'
ms.date: 09/25/2023
---
# Persist Component State Tag Helper in ASP.NET Core

The Persist Component State Tag Helper saves the state of non-routable Razor components rendered in a page or view of a Razor Pages or MVC app.

## Prerequisites


Follow the guidance in the *Use non-routable components in pages or views* section of the [Integrate ASP.NET Core Razor components with MVC or Razor Pages](../../../../blazor/components/integration.md#render-components-from-a-page-or-view) article.



## Persist state for prerendered components


To persist state for prerendered components, use the [Persist Component State Tag Helper](persist-component-state.md) ([reference source](https://github.com/dotnet/aspnetcore/blob/main/src/Mvc/Mvc.TagHelpers/src/PersistComponentStateTagHelper.cs)). Add the Tag Helper's tag, `<persist-component-state />`, inside the closing `</body>` tag of the layout in an app that prerenders components.

[!INCLUDE[](~/includes/aspnetcore-repo-ref-source-links.md)]

In `Pages/Shared/_Layout.cshtml` for embedded components that are either WebAssembly prerendered (`WebAssemblyPrerendered`) or server prerendered (`ServerPrerendered`):

```cshtml
<body>
    ...

    <persist-component-state />
</body>
```

Decide what state to persist using the <xref:Microsoft.AspNetCore.Components.PersistentComponentState> service. [`PersistentComponentState.RegisterOnPersisting`](xref:Microsoft.AspNetCore.Components.PersistentComponentState.RegisterOnPersisting*) registers a callback to persist the component state before the app is paused. The state is retrieved when the application resumes.

For more information and examples, see [ASP.NET Core Blazor prerendered state persistence](../../../../blazor/state-management/prerendered-state-persistence.md).



## Related content


* [Component Tag Helper in ASP.NET Core](component-tag-helper.md)
* [Prerender ASP.NET Core Razor components](../../../../blazor/components/prerender.md)
* <xref:Microsoft.AspNetCore.Mvc.TagHelpers.ComponentTagHelper>
* [Tag Helpers in ASP.NET Core](../intro.md)
* [ASP.NET Core Razor components](../../../../blazor/components/index.md)
