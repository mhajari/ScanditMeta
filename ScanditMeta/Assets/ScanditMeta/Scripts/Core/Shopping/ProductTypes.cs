using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ScanditMeta.Core.Shopping
{
    /// <summary>
    /// The product types a shopper can ask for, and the words that mean them ("cookies" = biscuits,
    /// "crisps" = chips). Request words and catalog categories/tags are both mapped through this, so
    /// they meet on the same names.
    /// </summary>
    public static class ProductTypes
    {
        private static readonly (string Type, Regex Words)[] Vocabulary =
        {
            ("biscuits", Words("biscuits?", "cookies?")),
            ("crackers", Words("crackers?", "crispbreads?")),
            ("rice cakes", Words("rice ?cakes?")),
            ("chips", Words("chips?", "crisps?", "tortilla chips?")),
            ("pasta", Words("pasta", "noodles?", "spaghetti")),
            ("bread", Words("breads?", "loaf", "loaves")),
            ("cereal", Words("cereals?", "muesli", "granola", "breakfast")),
            ("snack", Words("snacks?", "nibbles?")),
            ("sweet", Words("sweet", "chocolate")),
            ("salty", Words("salty", "savou?ry")),
        };

        /// <summary>All types mentioned in <paramref name="text"/>, in vocabulary order.</summary>
        public static IEnumerable<string> Find(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                yield break;
            }

            foreach (var (type, words) in Vocabulary)
            {
                if (words.IsMatch(text))
                {
                    yield return type;
                }
            }
        }

        /// <summary>The types a product belongs to, from its category and tags.</summary>
        public static HashSet<string> Of(Product product)
        {
            var types = new HashSet<string>();
            foreach (var t in Find(product.Category)) types.Add(t);
            foreach (var tag in product.Tags)
            {
                foreach (var t in Find(tag)) types.Add(t);
            }

            return types;
        }

        private static Regex Words(params string[] patterns)
        {
            return new Regex(@"\b(" + string.Join("|", patterns) + @")\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        }
    }
}
