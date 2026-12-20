---
title: "Breaking change: GetPasskeysAsync omits attestation data"
ai-usage: ai-assisted
description: "Learn about the breaking change in ASP.NET Core where GetPasskeysAsync omits passkey attestation data."
ms.date: 12/15/2026
---

# `GetPasskeysAsync` omits attestation data

The ASP.NET Core Identity Entity Framework Core store no longer populates attestation data when it lists passkeys.

## Version introduced

ASP.NET Core 10 and 11 December 2026 servicing updates.

## Previous behavior

Previously, the Entity Framework Core store populated <xref:Microsoft.AspNetCore.Identity.UserPasskeyInfo.AttestationObject> and <xref:Microsoft.AspNetCore.Identity.UserPasskeyInfo.ClientDataJson> on each passkey returned by <xref:Microsoft.AspNetCore.Identity.UserManager`1.GetPasskeysAsync*>.

## New behavior

Starting in ASP.NET Core 10 and 11 servicing updates, the Entity Framework Core store omits these properties from passkeys returned by `GetPasskeysAsync`. Accessing either property on a returned passkey throws <xref:System.InvalidOperationException>. This change doesn't alter custom passkey stores.

## Type of breaking change

This change is a [behavioral change](/dotnet/core/compatibility/categories#behavioral-change).

## Reason for change

To avoid unnecessary materialization of potentially large data, the store no longer reads the attestation object and client data JSON when it lists passkeys.

## Recommended action

Avoid accessing the omitted properties on passkeys returned by `GetPasskeysAsync`. If you need the data for a particular passkey, use <xref:Microsoft.AspNetCore.Identity.UserManager`1.GetPasskeyAsync*> with the user's credential ID to retrieve that passkey. Limit access to the data to what your app needs.

If your app requires the previous list behavior, set the following switch at startup, before the Entity Framework Core store first lists passkeys:

```csharp
AppContext.SetSwitch("Microsoft.AspNetCore.Identity.InsecurePopulateFullPasskeyInfo", true);
```

The switch restores the full data for every listed passkey. It isn't recommended when passkey data comes from untrusted users because the data can be large.

## Affected APIs

* <xref:Microsoft.AspNetCore.Identity.UserManager`1.GetPasskeysAsync*>
* <xref:Microsoft.AspNetCore.Identity.IUserPasskeyStore`1.GetPasskeysAsync*>
