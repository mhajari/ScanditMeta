using System.Linq;
using NUnit.Framework;
using ScanditMeta.Core.Shopping;
using ScanditMeta.Core.Voice;

namespace ScanditMeta.Tests
{
    public class ShoppingTests
    {
        // The ShelfWise test shelf (same data as Resources/ShelfCatalog.json).
        private static readonly Product[] Shelf =
        {
            new Product("2000000000015", "Nordic Crunch", "Rice Crackers Sea Salt", "crackers", true, 2.29m, new[] { "rice", "salty", "snack" }),
            new Product("2000000000022", "Sol Maíz", "Corn Tortilla Chips", "chips", true, 1.99m, new[] { "corn", "salty", "snack" }),
            new Product("2000000000039", "Tatar Mill", "Buckwheat Pasta", "pasta", true, 2.79m, new[] { "buckwheat" }),
            new Product("2000000000046", "Leipomo Koski", "Rye Bread, Wholegrain", "bread", false, 2.49m, new[] { "rye" }),
            new Product("2000000000053", "Morning Field", "Oat Granola Honey", "cereal", false, 2.89m, new[] { "oat", "breakfast", "sweet" }),
            new Product("2000000000060", "Kide", "Wheat Crispbread", "crispbread", false, 1.79m, new[] { "wheat", "crackers" }),
            new Product("2000000000077", "Pure Valley", "Gluten-free Muesli Premium", "cereal", true, 4.95m, new[] { "breakfast" }),
            new Product("2000000000084", "Kevyt", "Puffed Rice Cakes", "rice cakes", true, null, new[] { "rice", "snack", "crackers" }),
            new Product("2000000000091", "Sweet Leaf", "Chocolate Cookies GF", "biscuits", true, 2.59m, new[] { "chocolate", "cookies", "sweet" }),
            new Product("2000000000107", "Old Grain", "Spelt Crackers", "crackers", false, 2.19m, new[] { "spelt", "salty", "snack" }),
            new Product("2000000000114", "Saaristo", "Potato Crisps Plain", "chips", true, 1.49m, new[] { "potato", "salty", "snack" }),
        };

        private static string[] Find(string said)
        {
            return ProductMatcher.Find(Shelf, ShoppingRequest.Parse(said)).Select(p => p.Name).ToArray();
        }

        [Test]
        public void GlutenFreeUnderThreeEuros()
        {
            CollectionAssert.AreEquivalent(
                new[] { "Potato Crisps Plain", "Corn Tortilla Chips", "Rice Crackers Sea Salt", "Chocolate Cookies GF", "Buckwheat Pasta" },
                Find("I need to find something gluten-free under 3 euros."));
        }

        [Test]
        public void CheapestFirst()
        {
            Assert.AreEqual("Potato Crisps Plain", Find("gluten free under 3 euros").First());
        }

        [Test]
        public void GlutenFreeBiscuitUnderThreeEuros()
        {
            CollectionAssert.AreEqual(new[] { "Chocolate Cookies GF" }, Find("a gluten-free biscuit under 3 €"));
        }

        [TestCase("something gluten three under three euros")]
        [TestCase("no gluten, less than 3 euros")]
        [TestCase("without gluten, 3 euros or less")]
        public void VariantsMeanTheSame(string said)
        {
            Assert.AreEqual(5, Find(said).Length);
        }

        [Test]
        public void ProductWithoutPriceNeverMeetsAPriceLimit()
        {
            Assert.IsFalse(Find("gluten free under 10 euros").Contains("Puffed Rice Cakes"));
            Assert.IsTrue(Find("gluten free crackers").Contains("Puffed Rice Cakes"));
        }

        [Test]
        public void ChipsMeansCrispsToo()
        {
            CollectionAssert.AreEquivalent(new[] { "Potato Crisps Plain", "Corn Tortilla Chips" }, Find("show me chips"));
        }

        [Test]
        public void DecimalPrices()
        {
            Assert.AreEqual(2.5m, ShoppingRequest.Parse("under 2,50 euros").MaxPrice);
            Assert.AreEqual(1.99m, ShoppingRequest.Parse("below 1.99 €").MaxPrice);
        }

        [Test]
        public void NothingMatches()
        {
            var request = ShoppingRequest.Parse("gluten free bread");
            var answer = ProductMatcher.Answer(request, ProductMatcher.Find(Shelf, request));
            StringAssert.Contains("Nothing on this shelf matches", answer);
        }

        [Test]
        public void AnswerListsMatchesWithPrices()
        {
            var request = ShoppingRequest.Parse("gluten-free biscuit under 3 euros");
            var answer = ProductMatcher.Answer(request, ProductMatcher.Find(Shelf, request));
            StringAssert.Contains("Looking for gluten-free, under 3.00 €, biscuits.", answer);
            StringAssert.Contains("Chocolate Cookies GF (Sweet Leaf), 2.59 €", answer);
        }

        [Test]
        public void PlainSentenceHasNoConstraints()
        {
            Assert.IsFalse(ShoppingRequest.Parse("can you pass me the milk").HasConstraints);
        }

        [Test]
        public void WakeWordWithShoppingRequestIsASearch()
        {
            var meaning = UtteranceInterpreter.Interpret("Hey Scandit, I need something gluten-free under 3 euros.", false);
            Assert.IsNotNull(meaning.Search);
            Assert.IsNull(meaning.Command);
            Assert.AreEqual(3m, meaning.Search.MaxPrice);
        }

        [Test]
        public void NoGlutenIsASearchNotCancel()
        {
            var meaning = UtteranceInterpreter.Interpret("Hey Scandit, something with no gluten", false);
            Assert.IsNotNull(meaning.Search);
            Assert.IsNull(meaning.Command);
        }

        [Test]
        public void ShoppingRequestWithoutWakeWordIsIgnored()
        {
            Assert.IsTrue(UtteranceInterpreter.Interpret("I need something gluten-free under 3 euros", false).IsIgnored);
        }

        [Test]
        public void ClearEndsTheSearch()
        {
            var meaning = UtteranceInterpreter.Interpret("Hey Scandit, clear.", false);
            Assert.IsTrue(meaning.ClearSearch);
            Assert.IsNull(meaning.Search);
        }

        [Test]
        public void StopIsStillACommand()
        {
            var meaning = UtteranceInterpreter.Interpret("Hey Scandit, stop.", false);
            Assert.AreEqual(VoiceCommand.StopScanning, meaning.Command);
            Assert.IsNull(meaning.Search);
        }
    }
}
