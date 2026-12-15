using System.Globalization;
using System.Text.RegularExpressions;
using OpenUISharp.Lang.Values;

namespace OpenUISharp.Lang.Runtime;

/// <summary>
/// Form field validator implementing all 9 rules in OpenUI Lang spec section 5.4:
/// required, email, url, numeric, minLength, maxLength, min, max, pattern.
/// </summary>
public static partial class OpenUIValidator
{
    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    public static string? Validate(OpenUIValue? value, OpenUIObject? rules)
    {
        if (rules is null || rules.Properties.Count == 0) return null;

        value ??= OpenUIValue.Null;
        var isEmpty = IsEmptyValue(value);

        if (rules.Properties.TryGetValue("required", out var req) && req.ToBool() && isEmpty)
            return "This field is required.";

        // Every rule except `required` skips empty values (spec 5.4)
        if (isEmpty) return null;

        var str = value.ToDisplayString();

        if (rules.Properties.TryGetValue("email", out var email) && email.ToBool())
        {
            if (!EmailRegex().IsMatch(str))
                return "Please enter a valid email address.";
        }

        if (rules.Properties.TryGetValue("url", out var url) && url.ToBool())
        {
            if (!Uri.TryCreate(str, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
                return "Please enter a valid absolute URL.";
        }

        if (rules.Properties.TryGetValue("numeric", out var numeric) && numeric.ToBool())
        {
            if (!TryParseStrictNumber(value, out _))
                return "Please enter a numeric value.";
        }

        if (rules.Properties.TryGetValue("minLength", out var minLenVal))
        {
            var minLen = (int)minLenVal.ToNumber();
            if (str.Length < minLen)
                return $"Must be at least {minLen} characters.";
        }

        if (rules.Properties.TryGetValue("maxLength", out var maxLenVal))
        {
            var maxLen = (int)maxLenVal.ToNumber();
            if (str.Length > maxLen)
                return $"Must be at most {maxLen} characters.";
        }

        if (rules.Properties.TryGetValue("min", out var minVal))
        {
            if (!TryParseStrictNumber(value, out var num))
                return "Please enter a numeric value.";
            var min = minVal.ToNumber();
            if (num < min)
                return $"Must be at least {min.ToString(CultureInfo.InvariantCulture)}.";
        }

        if (rules.Properties.TryGetValue("max", out var maxVal))
        {
            if (!TryParseStrictNumber(value, out var num))
                return "Please enter a numeric value.";
            var max = maxVal.ToNumber();
            if (num > max)
                return $"Must be at most {max.ToString(CultureInfo.InvariantCulture)}.";
        }

        if (rules.Properties.TryGetValue("pattern", out var patternVal))
        {
            var pattern = patternVal.ToDisplayString();
            if (!string.IsNullOrEmpty(pattern))
            {
                try
                {
                    if (!Regex.IsMatch(str, pattern, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(200)))
                        return "Value does not match the required format.";
                }
                catch
                {
                    // Invalid regex pattern should not crash host
                }
            }
        }

        return null;
    }

    private static bool TryParseStrictNumber(OpenUIValue value, out double number)
    {
        while (value is OpenUIBinding b)
            value = b.CurrentValue;

        if (value is OpenUINumber n && double.IsFinite(n.Value))
        {
            number = n.Value;
            return true;
        }

        if (value is OpenUIString s)
        {
            var trimmed = s.Value.Trim();
            if (trimmed.Length > 0 &&
                double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) &&
                double.IsFinite(parsed))
            {
                number = parsed;
                return true;
            }
        }

        number = 0d;
        return false;
    }

    private static bool IsEmptyValue(OpenUIValue value) => value switch
    {
        OpenUINull => true,
        OpenUIString s => s.Value.Length == 0,
        OpenUIArray a => a.Items.Count == 0,
        OpenUIObject o => o.Properties.Count == 0,
        OpenUIBinding b => IsEmptyValue(b.CurrentValue),
        _ => false
    };
}
