using System.Globalization;
using SimpleCalculator;
using Xunit;

namespace SimpleCalc.Tests
{
    /// <summary>
    /// Unit tests for CalculatorCore: invariant number parsing, operator
    /// evaluation, non-finite classification/formatting, and the invalid-input
    /// hint text. (Issue #21)
    /// </summary>
    public class CalculatorCoreTests
    {
        [Theory]
        [InlineData("5", 5.0)]
        [InlineData("5.5", 5.5)]
        [InlineData("-3.5", -3.5)]
        public void TryParseNumber_ValidInput_ReturnsTrueAndParsedValue(string input, double expected)
        {
            double actual;
            bool parsed = CalculatorCore.TryParseNumber(input, out actual);

            Assert.True(parsed);
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("1,5")]
        public void TryParseNumber_InvalidInput_ReturnsFalse(string input)
        {
            double actual;
            bool parsed = CalculatorCore.TryParseNumber(input, out actual);

            Assert.False(parsed);
        }

        [Fact]
        public void TryParseNumber_UnderGermanCulture_ParsesDotAsDecimalPoint()
        {
            // Under de-DE the dot is a thousands separator, so culture-sensitive
            // double.TryParse would read "5.5" as 55 instead of 5.5. (Issue #8)
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                double actual;
                bool parsed = CalculatorCore.TryParseNumber("5.5", out actual);

                Assert.True(parsed);
                Assert.Equal(5.5, actual);
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Theory]
        [InlineData(1.0, 2.0, "+", 3.0)]
        [InlineData(10.0, 4.0, "-", 6.0)]
        [InlineData(6.0, 7.0, "*", 42.0)]
        [InlineData(8.0, 2.0, "/", 4.0)]
        [InlineData(9.0, 2.5, "%", 1.5)]
        [InlineData(9.0, 4.0, "%", 1.0)]
        public void Evaluate_BasicOperators_ReturnsExpectedResult(double num1, double num2, string op, double expected)
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(num1, num2, op, out result, out errorMessage, out kind);

            Assert.True(ok);
            Assert.Null(errorMessage);
            Assert.Equal(ResultKind.Finite, kind);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Evaluate_PowerOperator_ComputesExponentiation()
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(2.0, 10.0, "^", out result, out errorMessage, out kind);

            Assert.True(ok);
            Assert.Null(errorMessage);
            Assert.Equal(ResultKind.Finite, kind);
            Assert.Equal(1024.0, result, 10);
        }

        [Fact]
        public void Evaluate_DivisionByZero_ReturnsFalseWithGuardMessage()
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(1.0, 0.0, "/", out result, out errorMessage, out kind);

            Assert.False(ok);
            Assert.Equal(0.0, result);
            Assert.Equal(ResultKind.Finite, kind);
            Assert.Equal("Cannot divide by zero.", errorMessage);
        }

        [Fact]
        public void Evaluate_ModuloByZero_ReturnsFalseWithGuardMessage()
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(1.0, 0.0, "%", out result, out errorMessage, out kind);

            Assert.False(ok);
            Assert.Equal(0.0, result);
            Assert.Equal(ResultKind.Finite, kind);
            Assert.Equal("Cannot take the modulo of zero.", errorMessage);
        }

        [Fact]
        public void Evaluate_InvalidOperator_ReturnsFalseWithInvalidInputHint()
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(1.0, 2.0, "&", out result, out errorMessage, out kind);

            Assert.False(ok);
            Assert.Equal(0.0, result);
            Assert.Equal(ResultKind.Finite, kind);
            Assert.Equal(CalculatorCore.InvalidInputHint, errorMessage);
        }

        [Fact]
        public void Evaluate_OverflowingMultiplication_ReturnsPositiveInfinity()
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(1e308, 10.0, "*", out result, out errorMessage, out kind);

            Assert.True(ok);
            Assert.Null(errorMessage);
            Assert.True(double.IsPositiveInfinity(result));
        }

        [Fact]
        public void Evaluate_OverflowingPower_ReturnsPositiveInfinity()
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(1e308, 2.0, "^", out result, out errorMessage, out kind);

            Assert.True(ok);
            Assert.Null(errorMessage);
            Assert.True(double.IsPositiveInfinity(result));
        }

        [Fact]
        public void Evaluate_FractionalPowerOfNegativeBase_ReturnsNaN()
        {
            double result;
            string errorMessage;
            ResultKind kind;

            bool ok = CalculatorCore.Evaluate(-8.0, 0.5, "^", out result, out errorMessage, out kind);

            Assert.True(ok);
            Assert.Null(errorMessage);
            Assert.True(double.IsNaN(result));
        }

        [Fact]
        public void ClassifyAndFormatResultLine_NaN_ReturnsNotDefinedAndMessage()
        {
            Assert.Equal(ResultKind.NotDefined, CalculatorCore.Classify(double.NaN));
            Assert.Equal(
                "This power is not defined for the given numbers.",
                CalculatorCore.FormatResultLine(double.NaN));
        }

        [Fact]
        public void ClassifyAndFormatResultLine_PositiveInfinity_ReturnsOverflowAndMessage()
        {
            Assert.Equal(ResultKind.Overflow, CalculatorCore.Classify(double.PositiveInfinity));
            Assert.Equal(
                "Result overflowed - the answer is too large for this calculator. Try smaller numbers.",
                CalculatorCore.FormatResultLine(double.PositiveInfinity));
        }

        [Fact]
        public void ClassifyAndFormatResultLine_NegativeInfinity_ReturnsOverflowAndMessage()
        {
            Assert.Equal(ResultKind.Overflow, CalculatorCore.Classify(double.NegativeInfinity));
            Assert.Equal(
                "Result overflowed - the answer is too large for this calculator. Try smaller numbers.",
                CalculatorCore.FormatResultLine(double.NegativeInfinity));
        }

        [Fact]
        public void ClassifyAndFormatResultLine_FiniteNumber_ReturnsFiniteAndInvariantString()
        {
            // Verify invariant formatting even when the thread uses a comma-decimal culture.
            CultureInfo originalCulture = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("de-DE");

                Assert.Equal(ResultKind.Finite, CalculatorCore.Classify(1.5));
                Assert.Equal("1.5", CalculatorCore.FormatResultLine(1.5));
            }
            finally
            {
                CultureInfo.CurrentCulture = originalCulture;
            }
        }

        [Fact]
        public void InvalidInputHint_MatchesExactExpectedText()
        {
            Assert.Equal(
                "Invalid input. The possible inputs were: Add (+), Subtract (-), Multiply (*), Divide (/), Power (^), Modulo (%), History (history), Clear (clear), Ans (ans), Help (help), or Exit (exit).",
                CalculatorCore.InvalidInputHint);
        }

        [Theory]
        [InlineData("5", 5)]
        [InlineData("1", 1)]
        [InlineData(" 5 ", 5)]
        public void TryParseHistorySize_PositiveInteger_ReturnsTrueAndSize(string input, int expected)
        {
            int size;
            bool parsed = CalculatorCore.TryParseHistorySize(input, out size);

            Assert.True(parsed);
            Assert.Equal(expected, size);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("0")]
        [InlineData("-5")]
        [InlineData("5.5")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void TryParseHistorySize_InvalidInput_ReturnsFalse(string input)
        {
            int size;
            bool parsed = CalculatorCore.TryParseHistorySize(input, out size);

            Assert.False(parsed);
            Assert.Equal(0, size);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(10)]
        [InlineData(1000)]
        public void LimitHistorySize_WithinLimit_KeepsSizeWithoutNotice(int requested)
        {
            int size = CalculatorCore.LimitHistorySize(requested, out string notice);

            Assert.Equal(requested, size);
            Assert.Null(notice);
        }

        [Theory]
        [InlineData(1001)]
        [InlineData(1000000)]
        [InlineData(int.MaxValue)]
        public void LimitHistorySize_AboveLimit_CapsSizeWithNotice(int requested)
        {
            int size = CalculatorCore.LimitHistorySize(requested, out string notice);

            Assert.Equal(1000, size);
            Assert.Equal("History size limited to 1000 results.", notice);
        }

        [Fact]
        public void TryParseHistoryArg_NoArgs_ReturnsDefaultHistorySize()
        {
            bool hasFlag;
            int size;
            bool ok = CalculatorCore.TryParseHistoryArg(new string[0], out hasFlag, out size);

            Assert.True(ok);
            Assert.False(hasFlag);
            Assert.Equal(CalculatorCore.HistorySize, size);
        }

        [Fact]
        public void TryParseHistoryArg_SeparateValue_ReturnsParsedSize()
        {
            bool hasFlag;
            int size;
            bool ok = CalculatorCore.TryParseHistoryArg(new[] { "--history", "5" }, out hasFlag, out size);

            Assert.True(ok);
            Assert.True(hasFlag);
            Assert.Equal(5, size);
        }

        [Fact]
        public void TryParseHistoryArg_EqualsForm_ReturnsParsedSize()
        {
            bool hasFlag;
            int size;
            bool ok = CalculatorCore.TryParseHistoryArg(new[] { "--history=5" }, out hasFlag, out size);

            Assert.True(ok);
            Assert.True(hasFlag);
            Assert.Equal(5, size);
        }

        [Theory]
        [InlineData(new object[] { new string[] { "--history" } })]
        [InlineData(new object[] { new string[] { "--history=" } })]
        [InlineData(new object[] { new string[] { "--history", "0" } })]
        [InlineData(new object[] { new string[] { "--history=0" } })]
        [InlineData(new object[] { new string[] { "--history", "-3" } })]
        [InlineData(new object[] { new string[] { "--history=-3" } })]
        [InlineData(new object[] { new string[] { "--history", "abc" } })]
        [InlineData(new object[] { new string[] { "--history=abc" } })]
        public void TryParseHistoryArg_InvalidOrMissingValue_ReturnsFalse(string[] args)
        {
            bool hasFlag;
            int size;
            bool ok = CalculatorCore.TryParseHistoryArg(args, out hasFlag, out size);

            Assert.False(ok);
            Assert.True(hasFlag);
            Assert.Equal(0, size);
        }

        [Theory]
        [InlineData(new object[] { new string[] { "--help" } })]
        [InlineData(new object[] { new string[] { "-h" } })]
        [InlineData(new object[] { new string[] { "--HELP" } })]
        [InlineData(new object[] { new string[] { "-H" } })]
        [InlineData(new object[] { new string[] { "--history", "5", "--help" } })]
        public void HasHelpFlag_HelpFlagPresent_ReturnsTrue(string[] args)
        {
            Assert.True(CalculatorCore.HasHelpFlag(args));
        }

        [Theory]
        [InlineData(new object[] { new string[0] })]
        [InlineData(new object[] { new string[] { "--history", "5" } })]
        [InlineData(new object[] { new string[] { "--history=5" } })]
        [InlineData(new object[] { new string[] { "help" } })]
        public void HasHelpFlag_NoHelpFlag_ReturnsFalse(string[] args)
        {
            Assert.False(CalculatorCore.HasHelpFlag(args));
        }

        [Fact]
        public void GetHelpText_ContainsPromptsOperatorsCommandsAndOptions()
        {
            string help = CalculatorCore.GetHelpText();

            Assert.Contains("first number", help);
            Assert.Contains("second number", help);
            Assert.Contains("+", help);
            Assert.Contains("-", help);
            Assert.Contains("*", help);
            Assert.Contains("/", help);
            Assert.Contains("^", help);
            Assert.Contains("%", help);
            Assert.Contains("history", help);
            Assert.Contains("clear", help);
            Assert.Contains("ans", help);
            Assert.Contains("help", help);
            Assert.Contains("exit", help);
            Assert.Contains("--history <n>", help);
            Assert.Contains(CalculatorCore.HistorySize.ToString(), help);
        }
    }
}
