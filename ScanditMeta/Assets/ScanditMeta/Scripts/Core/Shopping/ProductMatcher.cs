using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ScanditMeta.Core.Shopping
{
    /// <summary>Finds the catalog products that satisfy every part of a <see cref="ShoppingRequest"/>.</summary>
    public static class ProductMatcher
    {
        public static bool Matches(Product product, ShoppingRequest request)
        {
            if (request.GlutenFree && !product.GlutenFree)
            {
                return false;
            }

            // A product without a known price never satisfies a price limit.
            if (request.MaxPrice.HasValue && (!product.Price.HasValue || product.Price.Value > request.MaxPrice.Value))
            {
                return false;
            }

            if (request.Types.Count > 0)
            {
                var types = ProductTypes.Of(product);
                if (!request.Types.Any(types.Contains))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Matching products, cheapest first.</summary>
        public static List<Product> Find(IEnumerable<Product> catalog, ShoppingRequest request)
        {
            return catalog.Where(p => Matches(p, request))
                .OrderBy(p => p.Price ?? decimal.MaxValue)
                .ThenBy(p => p.Name)
                .ToList();
        }

        /// <summary>The panel text for a search result.</summary>
        public static string Answer(ShoppingRequest request, IReadOnlyList<Product> matches)
        {
            var looking = "Looking for " + request.Describe() + ".";
            if (matches.Count == 0)
            {
                return looking + "\nNothing on this shelf matches.";
            }

            var lines = new List<string> { looking + " " + (matches.Count == 1 ? "1 match" : matches.Count + " matches") + ", framed in green:" };
            foreach (var p in matches)
            {
                var price = p.Price.HasValue ? p.Price.Value.ToString("0.00", CultureInfo.InvariantCulture) + " €" : "no price";
                lines.Add("• " + p.Name + " (" + p.Brand + "), " + price);
            }

            return string.Join("\n", lines);
        }
    }
}
