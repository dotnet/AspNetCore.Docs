---
title: Customize the behavior of AuthorizationMiddleware
ai-usage: ai-assisted
description: This article explains how to customize the result handling of AuthorizationMiddleware.
monikerRange: '>= aspnetcore-10.0'
ms.date: 07/21/2026
---
# Customize the behavior of authorization middleware

  
Apps can register an <xref:Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler> to customize how <xref:Microsoft.AspNetCore.Authorization.AuthorizationMiddleware> handles authorization results. Apps can use `IAuthorizationMiddlewareResultHandler` to:

* Return customized responses.
* Enhance the default challenge or forbid responses.

The following code shows an example implementation of `IAuthorizationMiddlewareResultHandler` that returns a custom response for specific authorization failures:

:::code language="csharp" source="customizingauthorizationmiddlewareresponse/samples/snapshot/6.x/SampleAuthorizationMiddlewareResultHandler.cs":::

Register this implementation of `IAuthorizationMiddlewareResultHandler` in `Program.cs`:

:::code language="csharp" source="customizingauthorizationmiddlewareresponse/samples/snapshot/6.x/Program.cs" id="snippet_Register":::
