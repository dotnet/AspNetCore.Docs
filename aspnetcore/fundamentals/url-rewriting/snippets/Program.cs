using Microsoft.AspNetCore.Rewrite;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var options = new RewriteOptions();

// Unsafe: $1 can contain "://host".
options.AddRewrite("^arch/(.*)$", "/archive/$1", skipRemainingRules: true);

// Safer for this rule: $1 can't contain ':'.
options.AddRewrite("^arch/([^:]*)$", "/archive/$1", skipRemainingRules: true);

// Unsafe: $1 can supply the complete absolute URL.
options.AddRewrite("^(.*)/$", "$1", skipRemainingRules: true);

// Safer for this rule: $1 can't contain ':'.
options.AddRewrite("^([^:]*)/$", "$1", skipRemainingRules: true);

app.UseRewriter(options);
app.Run();
