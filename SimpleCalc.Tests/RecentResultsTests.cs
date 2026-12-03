using SimpleCalculator;
using Xunit;

namespace SimpleCalc.Tests
{
    /// <summary>
    /// Unit tests for RecentResults, the ring buffer backing the calculator's
    /// "history" and "clear" commands. (Issue #21)
    /// </summary>
    public class RecentResultsTests
    {
        [Fact]
        public void Add_MoreThanCapacityTen_KeepsLastTenAndDropsOldest()
        {
            RecentResults history = new RecentResults(CalculatorCore.HistorySize);

            // Add 11 results ("3" through "13"), mirroring the CI smoke test.
            for (int i = 1; i <= 11; i++)
            {
                history.Add((i + 2).ToString());
            }

            Assert.Equal(10, history.Count);
            Assert.Equal(
                new[] { "4", "5", "6", "7", "8", "9", "10", "11", "12", "13" },
                history.Entries());
        }

        [Fact]
        public void Add_FewerThanCapacity_ReturnsAllEntriesOldestFirst()
        {
            RecentResults history = new RecentResults(CalculatorCore.HistorySize);

            history.Add("3");
            history.Add("20");
            history.Add("42");

            Assert.Equal(3, history.Count);
            Assert.Equal(new[] { "3", "20", "42" }, history.Entries());
        }

        [Fact]
        public void Clear_EmptiesBufferAndAllowsSubsequentAdds()
        {
            RecentResults history = new RecentResults(CalculatorCore.HistorySize);
            history.Add("3");
            history.Add("20");

            history.Clear();

            Assert.Equal(0, history.Count);
            Assert.Empty(history.Entries());

            history.Add("7");

            Assert.Equal(1, history.Count);
            Assert.Equal(new[] { "7" }, history.Entries());
        }

        [Fact]
        public void Add_SmallCapacityTwoWithFourAdds_KeepsLastTwoOldestFirst()
        {
            RecentResults history = new RecentResults(2);

            history.Add("10");
            history.Add("20");
            history.Add("30");
            history.Add("40");

            Assert.Equal(2, history.Count);
            Assert.Equal(new[] { "30", "40" }, history.Entries());
        }
    }
}
