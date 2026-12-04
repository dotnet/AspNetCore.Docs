---
title: Account confirmation and password recovery
ai-usage: ai-assisted
description: Learn how to build an ASP.NET Core app with email confirmation and password reset.
ms.custom: sfi-image-nochange
monikerRange: '>= aspnetcore-10.0'
ms.date: 05/11/2026

# customer intent: As an ASP.NET developer, I want to confirm user accounts and recover passwords, so I can verify user email addresses and allow password resets in my ASP.NET Core app.
---
# Account confirmation and password recovery in ASP.NET Core

By [Rick Anderson](https://twitter.com/RickAndMSFT), [Ponant](https://github.com/Ponant), and [Joe Audette](https://twitter.com/joeaudette)

This tutorial shows how to build an ASP.NET Core app with email confirmation and password reset. This tutorial is **not** a beginning article. You should be familiar with:

* [Razor Pages in ASP.NET Core](../../tutorials/razor-pages/razor-pages-start.md)
* [Authentication](identity.md)
* [Entity Framework Core](/ef/core/)


For Blazor guidance, which adds to or supersedes the guidance in this article, see the following resources:

* [Account confirmation and password recovery in ASP.NET Core Blazor](../../blazor/security/account-confirmation-and-password-recovery.md)
* [Account confirmation and password recovery in ASP.NET Core Blazor WebAssembly with ASP.NET Core Identity](../../blazor/security/webassembly/standalone-with-identity/account-confirmation-and-password-recovery.md)


<!-- see Dropbox/wrk/Code/SendGridConsole/Program.cs -->


## Prerequisites

* [.NET 6 or later SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
* Successfully [send email from a C# console app by using the SendGrid API (Twilio)](https://www.twilio.com/blog/send-emails-using-the-sendgrid-api-with-dotnetnet-6-and-csharp)

## Create and test a web app with authentication

Run the following commands to create a web app with authentication:

```dotnetcli
dotnet new webapp -au Individual -o WebPWrecover
cd WebPWrecover
dotnet run
```

### Register a user with simulated email confirmation

Run the app, select the **Register** link, and register a user.

After registration completes, you're redirected to the `/Identity/Account/RegisterConfirmation` page, which contains a link to simulate email confirmation.

1. Select the `Click here to confirm your account` link.

1. Select the **Login** link and sign-in with the same credentials.

1. Select the `Hello YourEmail@provider.com!` link, which redirects to the `/Identity/Account/Manage/PersonalData` page.

1. Select the **Personal data** tab, and then select **Delete**.

The `Click here to confirm your account` link displays because the [IEmailSender](https://github.com/dotnet/aspnetcore/blob/1dcf7acfacf0fe154adcc23270cb0da11ff44ace/src/Identity/UI/src/Areas/Identity/Services/EmailSender.cs) interface isn't yet implemented and registered with the [dependency injection container](../../fundamentals/dependency-injection.md). For more information, see the [RegisterConfirmation source](https://github.com/dotnet/aspnetcore/blob/main/src/Identity/UI/src/Areas/Identity/Pages/V4/Account/RegisterConfirmation.cshtml.cs#L71-L74).

[!INCLUDE[](~/includes/aspnetcore-repo-ref-source-links.md)]

### Configure an email provider

<!-- Locale identifier (en-us) required in next link -->

In this tutorial, Twilio [SendGrid](https://www.twilio.com/en-us/sendgrid) is used to send email. A SendGrid account and key are required to send email. We recommend using SendGrid or another email service to send email rather than SMTP. SMTP is difficult to secure and set up correctly.

The SendGrid account might require [adding a Sender](https://sendgrid.com/docs/ui/sending-email/senders/).

Create a class to fetch the secure email key. For this sample, create the _Services/AuthMessageSenderOptions.cs_ file:

[!code-csharp[](accconfirm/samples/WebPWrecover60/Services/AuthMessageSenderOptions.cs)]

#### Configure SendGrid user secrets

Set the `SendGridKey` value with the [secret-manager tool](../app-secrets.md). For example:

```dotnetcli
dotnet user-secrets set SendGridKey <key>

Successfully saved SendGridKey to the secret store.
```

On Windows, Secret Manager stores keys/value pairs in a _secrets.json_ file in the `%APPDATA%/Microsoft/UserSecrets/<WebAppName-userSecretsId>` directory.

The contents of the _secrets.json_ file aren't encrypted. The following markup shows the _secrets.json_ file. The `SendGridKey` value is removed from the example.

```json
{
  "SendGridKey": "<key removed>"
}
```

For more information, see the [Options pattern](../../fundamentals/configuration/options.md) and [Configuration in ASP.NET Core](../../fundamentals/configuration/index.md).

### Install SendGrid

This tutorial shows how to add email notifications through [SendGrid](https://sendgrid.com/), but other email providers can be used.

Install the `SendGrid` NuGet package:

# [Visual Studio](#tab/visual-studio)

From the Package Manager Console, enter the following command:

```powershell
Install-Package SendGrid
```

# [.NET CLI](#tab/net-cli)

From the console, enter the following command:

```dotnetcli
dotnet add package SendGrid
```

---

To register for a free SendGrid account, [start sending with a free SendGrid Email API trial](https://www.twilio.com/en-us/products/email-api/pricing).

### Implement IEmailSender

To implement the `IEmailSender` interface, create the _Services/EmailSender.cs_ file with code similar to the following example:

[!code-csharp[](accconfirm/samples/WebPWrecover60/Services/EmailSender.cs)]

### Configure the app to support email

Add the following code to the _Program.cs_ file, which performs the following tasks:

* Adds the `EmailSender` instance as a transient service.
* Registers the `AuthMessageSenderOptions` configuration instance.

[!code-csharp[](accconfirm/samples/WebPWrecover60/Program.cs?name=snippet1&highlight=2,5,18-22)]

[!INCLUDE[Disable default account verification for scaffolded RegisterConfirmation](~/includes/disableVer6.md)]

## Register, confirm email, and reset password

Run the web app, and test the account confirmation and password recovery flow.

1. Run the app and register a new user.

1. Check your email for the account confirmation link. If you don't receive the email, see the [Debug email](#debug-email) section for troubleshooting.

1. Select the link and confirm your email.

1. Sign in with your email and password.

1. Sign out.

### Test password reset

1. If you're signed in, select **Logout**.

1. Select the **Log in** link, and then select the **Forgot your password?** link.

1. Enter the email you used to register the account. The app sends an email with a link to reset your password.

1. Go to the sent email message.

1. Select the link and reset your password.

After your password successfully resets, you can sign in with your email and new password.

## Resend email confirmation

This section describes the code that supports the email confirmation process and related tasks.

* Start by selecting the **Resend email confirmation** link on the **Login** page.

### Change email and activity timeout

The default inactivity timeout is 14 days. The following code sets the inactivity timeout to five days:

[!code-csharp[](accconfirm/samples/WebPWrecover60/Program.cs?name=snippet_timeout&highlight=21-24)]

### Change all data protection token lifespans

The following code changes the timeout period for all data protection tokens to three hours:

[!code-csharp[](accconfirm/samples/WebPWrecover60/Program.cs?name=snippet_dpt&highlight=21-22)]

The built-in Identity user tokens (see the [AspNetCore/src/Identity/Extensions.Core/src/TokenOptions.cs](https://github.com/dotnet/AspNetCore/blob/v2.2.2/src/Identity/Extensions.Core/src/TokenOptions.cs) source) have a [one day timeout](https://github.com/dotnet/AspNetCore/blob/v2.2.2/src/Identity/Core/src/DataProtectionTokenProviderOptions.cs).

### Change the email token lifespan

The default token lifespan of [the Identity user tokens](https://github.com/dotnet/AspNetCore/blob/v2.2.2/src/Identity/Extensions.Core/src/TokenOptions.cs) is [one day](https://github.com/dotnet/AspNetCore/blob/v2.2.2/src/Identity/Core/src/DataProtectionTokenProviderOptions.cs).

The following code shows how to change the email token lifespan.

Add a custom <xref:Microsoft.AspNetCore.Identity.DataProtectorTokenProvider`1> class and <xref:Microsoft.AspNetCore.Identity.DataProtectionTokenProviderOptions> class:

[!code-csharp[](accconfirm/samples/WebPWrecover60/TokenProviders/CustomTokenProvider.cs?name=snippet1)]

Add the custom provider to the service container:

[!code-csharp[](accconfirm/samples/WebPWrecover60/Program.cs?name=snippet_etl&highlight=18-24)]

### Debug email

If the email process isn't working as expected, try these troubleshooting steps:

* Set a breakpoint in the `EmailSender.Execute` method and verify the `SendGridClient.SendEmailAsync` method is called.

* Create a [console app to send email](https://www.twilio.com/docs/sendgrid/for-developers/sending-email/v2-csharp-code-example) by using similar code to `EmailSender.Execute`.

* Review the [Email Activity](https://www.twilio.com/docs/sendgrid/ui/analytics-and-reporting/email-activity-feed) page.

* Check your spam folder.

* Try another email alias on a different email provider, such as Microsoft, Yahoo, Gmail, and so on.

* Try sending to different email accounts.

> [!TIP]
> **A security best practice** is to **not** use production secrets in test and development. If you publish the app to Azure, set the SendGrid secrets as application settings in the Azure Web App portal. The configuration system is set up to read keys from environment variables.

## Combine social and local login accounts

To complete this section, you must first enable an external authentication provider. For more information, see [Using external login providers with Identity in ASP.NET Core](social/index.md).

In this sequence, the email address `RickAndMSFT@gmail.com` is first created as a local login. However, you can create the account as a social login first, and then add a local login.

1. To combine local and social accounts, select the email address link.

   :::image type="content" source="accconfirm/_static/rick.png" border="false" alt-text="Screenshot that shows how to select the email address link for the authenticated user in the web app.":::

1. In the **Manage your account** page, select the **Manage** link.

   Notice there are currently zero (0) external (social logins) associated with the authenticated account.

   :::image type="content" source="accconfirm/_static/manage.png" border="false" alt-text="Screenshot that shows zero external (social logins) associated with the authenticated account. The Management link is highlighted.":::

1. In the **Manage your external logins** page, select the link to another login service. Follow the service prompts and accept the app requests.

   In the following image, Facebook is added as an external authentication provider:

   :::image type="content" source="accconfirm/_static/fb.png" border="false" alt-text="Screenshot that shows Facebook added as an external (social) login for the authenticated account.":::

Authentication for the user email address now combines local and external (social) accounts. The user can sign in with either account.

> [!TIP]
> It's a good practice to recommend your users to add a local account to your app. This approach can help ensure continued access in case their social login authentication service is down, or they lose access to their social account.

## Enable account confirmation after a site has users

If you enable account confirmation on a site with existing users, you lock them out because their accounts aren't confirmed.

To work around the issue of existing user lockout, use one of the following approaches:

* Update the database to mark all existing users as confirmed.

* Confirm existing users. For example, batch-send emails with confirmation links.



## Related content

* [Razor Pages in ASP.NET Core](../../tutorials/razor-pages/razor-pages-start.md)
* [Authentication](identity.md)
* [Entity Framework Core](/ef/core/)
