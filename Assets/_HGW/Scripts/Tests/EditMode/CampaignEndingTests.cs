using System.Collections.Generic;
using HGW.Story;
using NUnit.Framework;

namespace HGW.Tests
{
    public sealed class CampaignEndingTests
    {
        [Test]
        public void SealedGrailAndTruthReachesCycleBreaker()
        {
            var flags = new HashSet<string> { "grail_sealed", "clock_truth" };

            var ending = CampaignEndingResolver.Resolve(flags);

            Assert.That(ending.Id, Is.EqualTo("cycle_breaker"));
            Assert.That(ending.Title, Is.EqualTo("断轮者"));
        }

        [Test]
        public void SealedGrailOnlyReachesWisher()
        {
            var flags = new HashSet<string> { "grail_sealed" };

            var ending = CampaignEndingResolver.Resolve(flags);

            Assert.That(ending.Id, Is.EqualTo("wisher"));
        }

        [Test]
        public void NoCriticalFlagsReachesEndlessNight()
        {
            var ending = CampaignEndingResolver.Resolve(new HashSet<string>());

            Assert.That(ending.Id, Is.EqualTo("endless_night"));
        }
    }
}
