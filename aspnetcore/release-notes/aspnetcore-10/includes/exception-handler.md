### Configure suppressing exception handler diagnostics

A new configuration option has been added to the [ASP.NET Core exception handler middleware](../../../fundamentals/error-handling.md?view=aspnetcore-10.0&preserve-view=true#exception-handler-page)  to control diagnostic output: `ExceptionHandlerOptions.SuppressDiagnosticsCallback`. This callback is passed context about the request and exception, allowing you to add logic that determines whether the middleware should write exception logs and other telemetry.

This setting is useful when you know an exception is transient or has been handled by the exception handler middleware, and you don't want error logs written to your observability platform.

The middleware's default behavior has also changed: it no longer writes exception diagnostics for exceptions handled by `IExceptionHandler`. Based on user feedback, logging handled exceptions at the error level was often undesirable when `IExceptionHandler.TryHandleAsync` returned `true`.

You can revert to the previous behavior by configuring `SuppressDiagnosticsCallback`:

```csharp
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    SuppressDiagnosticsCallback = context => false;
});
```

For more information about this breaking change, see https://github.com/aspnet/Announcements/issues/524.

In .NET 8 and 9, <xref:Microsoft.AspNetCore.Builder.ExceptionHandlerOptions.SuppressDiagnosticsCallback> isn't available. To suppress the middleware's unhandled exception log message in those versions, configure the logging level for `Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware` to <xref:Microsoft.Extensions.Logging.LogLevel.None?displayProperty=nameWithType> in logging configuration or `appsettings.json` (which suppresses all logs in that category, including unexpected failures not logged elsewhere).
