using HGW.Core;
using NUnit.Framework;

namespace HGW.Tests
{
    public sealed class SeededRandomSourceTests
    {
        [Test]
        public void SameSeedProducesSameSequence()
        {
            var first = new SeededRandomSource(42);
            var second = new SeededRandomSource(42);

            for (var index = 0; index < 20; index++)
            {
                Assert.That(first.NextInt(0, 1000), Is.EqualTo(second.NextInt(0, 1000)));
            }
        }
    }
}
