using Microsoft.AspNetCore.Rewrite;

var options = new RewriteOptions();

// <snippet_rewrite_rule_safety>
// Unsafe: $1 can contain "://host".
options.AddRewrite("^arch/(.*)$", "/archive/$1", skipRemainingRules: true);

// Safer for this rule: $1 can't contain ':'.
options.AddRewrite("^arch/([^:]*)$", "/archive/$1", skipRemainingRules: true);

// Unsafe: $1 can supply the complete absolute URL.
options.AddRewrite("^(.*)/$", "$1", skipRemainingRules: true);

// Safer for this rule: $1 can't contain ':'.
options.AddRewrite("^([^:]*)/$", "$1", skipRemainingRules: true);
// </snippet_rewrite_rule_safety>
