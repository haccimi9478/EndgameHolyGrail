using HGW.Story;
using NUnit.Framework;

namespace HGW.Tests
{
    public sealed class CampaignContentTests
    {
        [Test]
        public void VerticalSliceExposesValidMapEvents()
        {
            var campaign = DemoCampaignFactory.CreateVolatileCampaign();

            Assert.That(campaign.StartingCards.Count, Is.EqualTo(4));
            Assert.That(campaign.EventSequence.Count, Is.EqualTo(3));
            foreach (var eventDefinition in campaign.EventSequence)
            {
                Assert.That(eventDefinition.MapLocation, Is.Not.Empty);
                Assert.That(eventDefinition.MapPosition.x, Is.InRange(0f, 1f));
                Assert.That(eventDefinition.MapPosition.y, Is.InRange(0f, 1f));
            }
        }
    }
}
