using System.Collections.Generic;

namespace ScanditMeta.Core.Shopping
{
    /// <summary>One product from the shelf catalog, identified by the barcode Scandit reads.</summary>
    public sealed class Product
    {
        public Product(string barcode, string brand, string name, string category, bool glutenFree,
            decimal? price, IEnumerable<string> tags = null)
        {
            Barcode = barcode;
            Brand = brand;
            Name = name;
            Category = category;
            GlutenFree = glutenFree;
            Price = price;
            Tags = new List<string>(tags ?? new string[0]);
        }

        public string Barcode { get; }
        public string Brand { get; }
        public string Name { get; }
        public string Category { get; }
        public bool GlutenFree { get; }

        /// <summary>Price in euros, or null when the shelf label shows none.</summary>
        public decimal? Price { get; }

        public IReadOnlyList<string> Tags { get; }
    }
}
