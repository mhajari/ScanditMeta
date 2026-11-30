using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ScanditMeta.Core.Shopping
{
    /// <summary>
    /// What the shopper asked for, read from a transcript with simple rules (offline, instant, testable):
    /// gluten-free, a price limit in euros, and product types. "I need something gluten-free under 3 euros"
    /// → gluten-free, max 3.00 €, any type.
    /// </summary>
    public sealed class ShoppingRequest
    {
        private static readonly Regex GlutenFreeRx = new Regex(
            @"\bgluten[\s-]*(free|three|tree|fee|-free)\b|\b(no|without|zero)\s+gluten\b|\bc(o)?eliac\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PriceRx = new Regex(
            @"\b(under|below|less than|cheaper than|up to|at most|max(?:imum)?|no more than|not more than)\s*(?:€\s*)?(?<n>\d+(?:[.,]\d{1,2})?|one|two|three|four|five|six|seven|eight|nine|ten)\s*(?:euros?|€|eur)?" +
            @"|(?<n2>\d+(?:[.,]\d{1,2})?|one|two|three|four|five|six|seven|eight|nine|ten)\s*(?:euros?|€|eur)\s*(?:or less|or under|max(?:imum)?|tops)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Dictionary<string, decimal> NumberWords = new Dictionary<string, decimal>
        {
            { "one", 1 }, { "two", 2 }, { "three", 3 }, { "four", 4 }, { "five", 5 },
            { "six", 6 }, { "seven", 7 }, { "eight", 8 }, { "nine", 9 }, { "ten", 10 },
        };

        private readonly List<string> _types = new List<string>();

        public bool GlutenFree { get; private set; }

        /// <summary>Highest acceptable price in euros, or null for no limit.</summary>
        public decimal? MaxPrice { get; private set; }

        /// <summary>Product types asked for (normalized, see <see cref="ProductTypes"/>); empty means any.</summary>
        public IReadOnlyList<string> Types => _types;

        /// <summary>True when the text asks for at least one thing this app can filter on.</summary>
        public bool HasConstraints => GlutenFree || MaxPrice.HasValue || _types.Count > 0;

        public static ShoppingRequest Parse(string text)
        {
            var request = new ShoppingRequest();
            if (string.IsNullOrWhiteSpace(text))
            {
                return request;
            }

            request.GlutenFree = GlutenFreeRx.IsMatch(text);

            var price = PriceRx.Match(text);
            if (price.Success)
            {
                var n = price.Groups["n"].Success ? price.Groups["n"].Value : price.Groups["n2"].Value;
                request.MaxPrice = ParseNumber(n);
            }

            // The word "free" in "gluten free" or "gluten three" must not be read as anything else.
            var withoutGluten = GlutenFreeRx.Replace(text, " ");
            foreach (var type in ProductTypes.Find(withoutGluten))
            {
                if (!request._types.Contains(type))
                {
                    request._types.Add(type);
                }
            }

            return request;
        }

        /// <summary>Short description for the panel: "gluten-free, under 3.00 €, biscuits".</summary>
        public string Describe()
        {
            var parts = new List<string>();
            if (GlutenFree) parts.Add("gluten-free");
            if (MaxPrice.HasValue) parts.Add("under " + MaxPrice.Value.ToString("0.00", CultureInfo.InvariantCulture) + " €");
            if (_types.Count > 0) parts.Add(string.Join(" or ", _types));
            return parts.Count == 0 ? "anything" : string.Join(", ", parts);
        }

        private static decimal? ParseNumber(string value)
        {
            if (NumberWords.TryGetValue(value.ToLowerInvariant(), out var word))
            {
                return word;
            }

            return decimal.TryParse(value.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
                ? number
                : (decimal?)null;
        }
    }
}
