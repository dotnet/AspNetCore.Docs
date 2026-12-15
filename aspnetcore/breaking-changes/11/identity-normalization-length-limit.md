---
title: "Breaking change: `UpperInvariantLookupNormalizer` rejects long non-ASCII inputs"
ai-usage: ai-assisted
description: "Learn about the breaking change in ASP.NET Core 2.3, 10, and 11 where UpperInvariantLookupNormalizer rejects inputs longer than 256 characters that contain non-ASCII characters."
ms.date: 12/15/2026
---
# `UpperInvariantLookupNormalizer` rejects long non-ASCII inputs

To avoid expensive Unicode normalization, <xref:Microsoft.AspNetCore.Identity.UpperInvariantLookupNormalizer>, the default implementation of <xref:Microsoft.AspNetCore.Identity.ILookupNormalizer> in ASP.NET Core Identity, now rejects inputs that contain any non-ASCII characters and exceed 256 characters in length. This change can affect apps that normalize long user names, role names, or email addresses.

## Version introduced

ASP.NET Core 2.3, 10, and 11 (December 2026 servicing releases).

## Previous behavior

Previously, `UpperInvariantLookupNormalizer` imposed no input length restriction, regardless of whether the input contained non-ASCII characters.

## New behavior

Starting in ASP.NET Core 2.3, 10, and 11 with the December 2026 servicing releases, `UpperInvariantLookupNormalizer` rejects inputs that meet both of the following conditions:

* The input length exceeds 256 UTF-16 code units, as measured by `string.Length`.
* The input contains at least one non-ASCII character.

Inputs of 256 UTF-16 code units or fewer and ASCII-only inputs aren't rejected by this limit. For example, an input of 257 ASCII letters isn't rejected by this limit, but an input of 256 ASCII letters followed by `é` is rejected.

## Type of breaking change

This change is a [behavioral change](/dotnet/core/compatibility/categories#behavioral-change).

## Reason for change

To avoid expensive Unicode normalization on large inputs, Identity limits the length of inputs that require non-ASCII normalization. For more information, see [aspnet/Announcements#540](https://github.com/aspnet/Announcements/issues/540).

## Recommended action

To retain the protection, ensure that inputs with non-ASCII characters don't exceed 256 UTF-16 code units before Identity normalizes them. An increase to database column lengths doesn't bypass this limit.

If your app must restore the previous behavior, set the `Microsoft.AspNetCore.Identity.InsecureAllowArbitraryLengthNormalization` AppContext switch to `true` at startup, before the app uses `UpperInvariantLookupNormalizer`:

```csharp
AppContext.SetSwitch(
    "Microsoft.AspNetCore.Identity.InsecureAllowArbitraryLengthNormalization",
    true);
```

> [!WARNING]
> This switch removes the protection against expensive Unicode normalization. Don't enable it if your app is exposed to untrusted users.

## Affected APIs

* <xref:Microsoft.AspNetCore.Identity.UpperInvariantLookupNormalizer>
