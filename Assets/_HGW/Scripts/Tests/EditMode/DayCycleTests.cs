using HGW.Core;
using HGW.Turns;
using NUnit.Framework;

namespace HGW.Tests
{
    public sealed class DayCycleTests
    {
        [Test]
        public void AdvanceDayRestoresActionPointsAndMana()
        {
            var state = new GameState
            {
                Day = 1,
                MasterActionPoints = 0,
                ServantActionPoints = 0,
                Mana = 6
            };

            var result = new AdvanceDayCommandHandler().Handle(
                new AdvanceDayCommand(),
                state,
                7);

            Assert.That(result.IsValid, Is.True);
            Assert.That(state.Day, Is.EqualTo(2));
            Assert.That(state.MasterActionPoints, Is.EqualTo(2));
            Assert.That(state.ServantActionPoints, Is.EqualTo(2));
            Assert.That(state.Mana, Is.EqualTo(8));
            Assert.That(state.History.Count, Is.EqualTo(1));
        }

        [Test]
        public void ManaRestoreIsCapped()
        {
            var state = new GameState
            {
                Day = 3,
                Mana = 9
            };

            new AdvanceDayCommandHandler().Handle(new AdvanceDayCommand(), state, 7);

            Assert.That(state.Day, Is.EqualTo(4));
            Assert.That(state.Mana, Is.EqualTo(AdvanceDayCommandHandler.MaxMana));
        }

        [Test]
        public void AdvanceDayStopsAtClosingDay()
        {
            var state = new GameState
            {
                Day = 7,
                MasterActionPoints = 1,
                ServantActionPoints = 1,
                Mana = 4
            };

            var result = new AdvanceDayCommandHandler().Handle(
                new AdvanceDayCommand(),
                state,
                7);

            Assert.That(result.IsValid, Is.False);
            Assert.That(state.Day, Is.EqualTo(7));
            Assert.That(state.MasterActionPoints, Is.EqualTo(1));
            Assert.That(state.ServantActionPoints, Is.EqualTo(1));
            Assert.That(state.Mana, Is.EqualTo(4));
        }
    }
}
