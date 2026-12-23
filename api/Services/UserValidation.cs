using System.Text.RegularExpressions;

namespace SmartLogin.Api.Services;

/// <summary>
/// The same rules the page has always enforced, applied on the server as well: a browser check is a
/// courtesy to the person typing, not a gate, and the API is reachable without the page.
/// </summary>
public static partial class UserValidation
{
    // The original rule wanted a capital first letter and then lower-case only, so it refused
    // "Ahmed Ali" - a second word had to be lower case. Every word is capitalised now, up to three.
    [GeneratedRegex(@"^[A-Z][a-z]{1,15}( [A-Z][a-z]{1,15}){0,2}$")]
    private static partial Regex NameRule();

    [GeneratedRegex(@"^(?=.*[0-9])(?=.*[!@#$%^&*])[a-zA-Z0-9!@#$%^&*]{6,16}$")]
    private static partial Regex PasswordRule();

    [GeneratedRegex(@"^[a-z]{2,}$")]
    private static partial Regex AlphabeticTld();

    /// <summary>Returns field name to message for everything that is wrong, so the page can show it.</summary>
    public static Dictionary<string, string> Check(string? name, string? email, string? password)
    {
        var errors = new Dictionary<string, string>();

        if (string.IsNullOrWhiteSpace(name)) errors["name"] = "Enter your name.";
        else if (!NameRule().IsMatch(name.Trim()))
            errors["name"] = "A name is one to three words, each starting with a capital letter.";

        var emailError = CheckEmail(email);
        if (emailError is not null) errors["email"] = emailError;

        if (string.IsNullOrEmpty(password)) errors["password"] = "Enter a password.";
        else if (!PasswordRule().IsMatch(password))
            errors["password"] = "A password is 6-16 characters and needs at least one digit and one of !@#$%^&*.";

        return errors;
    }

    /// <summary>Null when the address is usable, otherwise what is wrong with it.</summary>
    public static string? CheckEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "Enter your email.";
        var value = email.Trim();
        if (value.Length > 254) return "That email is too long.";
        var at = value.LastIndexOf('@');
        if (at <= 0 || at != value.IndexOf('@')) return "That is not an email address.";
        var domain = value[(at + 1)..];
        if (domain.Length is 0 or > 253 || !domain.Contains('.')) return "That is not an email address.";
        // [127.0.0.1] and the like are addresses for machines, not people, and no account uses one.
        if (domain.StartsWith('[') || domain.EndsWith(']')) return "That is not an email address.";
        if (value.Any(char.IsWhiteSpace)) return "That is not an email address.";
        var tld = domain[(domain.LastIndexOf('.') + 1)..];
        if (!AlphabeticTld().IsMatch(tld)) return "The email needs a real ending, like .com or .dev.";
        return null;
    }

    /// <summary>One stored form: trimmed, lower case. Two accounts cannot differ only by case.</summary>
    public static string NormaliseEmail(string email) => email.Trim().ToLowerInvariant();
}
