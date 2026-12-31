using System;
using System.Globalization;

namespace SimpleCalculator
{
    /// <summary>
    /// Classifies the numeric result of an arithmetic operation so the console
    /// loop can tell a normal finite answer apart from an undefined power (NaN)
    /// or an overflow (Infinity). (Issue #21)
    /// </summary>
    internal enum ResultKind
    {
        Finite,
        NotDefined,
        Overflow
    }

    /// <summary>
    /// Pure calculation, parsing, and result-formatting logic extracted from
    /// Program.cs so it can be unit-tested directly without driving the console
    /// loop. (Issue #21)
    /// </summary>
    internal static class CalculatorCore
    {
        // Keep ten results by default and bound the user-selected size. (Issues #27, #36)
        internal const int HistorySize = 10;
        internal const int MaxHistorySize = 1000;

        // Exact hint shown when the user enters an unrecognized operator or
        // command, listing every valid operator and keyword. (Issue #25, #33)
        internal const string InvalidInputHint = "Invalid input. The possible inputs were: Add (+), Subtract (-), Multiply (*), Divide (/), Power (^), Modulo (%), History (history), Clear (clear), Ans (ans), Help (help), or Exit (exit).";

        /// <summary>
        /// Returns true if any command-line argument requests help via
        /// --help or -h (case-insensitive). (Issue #33)
        /// </summary>
        internal static bool HasHelpFlag(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (string.Equals(arg, "--help", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(arg, "-h", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Returns the shared usage and help text printed by both the
        /// --help / -h command-line flags and the in-session "help" keyword.
        /// Keeping it in one helper ensures both entry points stay in sync.
        /// (Issue #33)
        /// </summary>
        internal static string GetHelpText()
        {
            return string.Join(Environment.NewLine, new string[]
            {
                "CSharp-SimpleCalculator - Help",
                "",
                "How a calculation works:",
                "  1. Enter your first number (or type 'ans' to reuse the last result, or 'help').",
                "  2. Enter your second number.",
                "  3. Enter an operator symbol or an in-session command.",
                "",
                "Operators:",
                "  +         Add",
                "  -         Subtract",
                "  *         Multiply",
                "  /         Divide",
                "  ^         Power",
                "  %         Modulo",
                "",
                "In-session commands:",
                "  history   Show recent calculation results (oldest first)",
                "  clear     Clear remembered results and reset 'ans'",
                "  ans       Reuse the last finite result as the first number",
                "  help      Show this help message",
                "  exit      End the session",
                "",
                "Command-line options:",
                "  --history <n>, --history=<n>   Number of recent results to keep (positive integer, default " + HistorySize + ", maximum " + MaxHistorySize + ")",
                "  --help, -h                     Show this help message and exit"
            });
        }

        /// <summary>
        /// Parses a history buffer size from a string. Only strictly positive
        /// integers (1, 2, 3, ...) are valid; zero, negative numbers, decimals,
        /// non-numeric text, and blank strings are rejected. (Issue #32)
        /// </summary>
        internal static bool TryParseHistorySize(string input, out int size)
        {
            size = 0;
            int parsed;
            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) == false || parsed <= 0)
            {
                return false;
            }
            size = parsed;
            return true;
        }

        /// <summary>
        /// Limit the final choice once, whether it came from the command line
        /// or the retry prompt. Keep the notice out of normal sessions. (Issue #36)
        /// </summary>
        internal static int LimitHistorySize(int requested, out string notice)
        {
            if (requested > MaxHistorySize)
            {
                notice = "History size limited to " + MaxHistorySize + " results.";
                return MaxHistorySize;
            }

            notice = null;
            return requested;
        }

        /// <summary>
        /// Scans command-line arguments for an optional --history &lt;n&gt; or
        /// --history=&lt;n&gt; option. When no --history flag is present, returns
        /// true with <paramref name="hasHistoryFlag"/> set to false and
        /// <paramref name="size"/> set to <see cref="HistorySize"/>. When the
        /// flag is present with a missing or invalid value, returns false so
        /// the caller can re-prompt. (Issue #32)
        /// </summary>
        internal static bool TryParseHistoryArg(string[] args, out bool hasHistoryFlag, out int size)
        {
            hasHistoryFlag = false;
            size = HistorySize;

            if (args == null || args.Length == 0)
            {
                return true;
            }

            const string prefix = "--history=";
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];
                if (arg == null)
                {
                    continue;
                }

                if (string.Equals(arg, "--history", StringComparison.OrdinalIgnoreCase))
                {
                    hasHistoryFlag = true;
                    if (i + 1 >= args.Length)
                    {
                        size = 0;
                        return false;
                    }
                    int parsed;
                    if (TryParseHistorySize(args[i + 1], out parsed) == false)
                    {
                        size = 0;
                        return false;
                    }
                    size = parsed;
                    i++;
                }
                else if (arg.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    hasHistoryFlag = true;
                    string value = arg.Substring(prefix.Length);
                    int parsed;
                    if (TryParseHistorySize(value, out parsed) == false)
                    {
                        size = 0;
                        return false;
                    }
                    size = parsed;
                }
            }

            return true;
        }

        /// <summary>
        /// Parses a number the same way no matter which locale the program is
        /// running under. The default double.TryParse(input) follows the
        /// current culture, so under e.g. de_DE "5.5" is read as 55 (the dot is
        /// a thousands separator there) and "5,5" is read as 5.5. Forcing the
        /// invariant culture means the decimal point is always a dot, as
        /// documented in the README. (Issue #8)
        /// </summary>
        internal static bool TryParseNumber(string input, out double number)
        {
            number = 0;
            return double.TryParse(input, NumberStyles.Float | NumberStyles.AllowLeadingSign,
                                   CultureInfo.InvariantCulture, out number);
        }

        /// <summary>
        /// Applies one arithmetic operator (+, -, /, *, ^, %) to two numbers.
        /// Guards division by zero, modulo by zero, and unknown operators by
        /// returning false with the exact message to show the user. Non-finite
        /// results (NaN or Infinity) are still returned as true here so the
        /// caller can classify and format them via Classify and
        /// FormatResultLine. (Issue #21)
        /// </summary>
        internal static bool Evaluate(double num1, double num2, string op, out double result, out string errorMessage, out ResultKind kind)
        {
            result = 0;
            errorMessage = null;
            kind = ResultKind.Finite;

            switch (op)
            {
                case "+":
                {
                    result = num1 + num2;                               // A double is useful for storing decimals.
                    return true;
                }
                case "-":
                {
                    result = num1 - num2;
                    return true;
                }
                case "/":
                {
                    if (num2 == 0)                                      // Guards against division by zero, which would otherwise print "Infinity".
                    {
                        errorMessage = "Cannot divide by zero.";        // Tells the user the operation is invalid, in the same style as the other error messages.
                        return false;
                    }
                    result = num1 / num2;                               // A tiny divisor (1 / 1e-308) can still overflow; the caller checks Classify.
                    return true;
                }
                case "*":
                {
                    result = num1 * num2;
                    return true;
                }
                case "^":
                {
                    // C#'s '^' operator is bitwise XOR and is not defined for
                    // doubles, so exponentiation uses Math.Pow instead. The
                    // result can overflow (1e308 ^ 2) or be undefined
                    // ((-8) ^ 0.5); the caller checks Classify. (Issue #17)
                    result = Math.Pow(num1, num2);
                    return true;
                }
                case "%":
                {
                    // The double '%' operator returns NaN when the second
                    // operand is zero, so it is guarded the same way division
                    // is. (Issue #17)
                    if (num2 == 0)
                    {
                        errorMessage = "Cannot take the modulo of zero.";
                        return false;
                    }
                    result = num1 % num2;
                    return true;
                }
                default:                                                // Executes if the operator is none of "+", "-", "/", "*", "^", or "%".
                {
                    errorMessage = InvalidInputHint;
                    return false;
                }
            }
        }

        /// <summary>
        /// Determines whether a computed double is finite, undefined (NaN), or
        /// overflowed (Infinity). Valid finite inputs can still produce
        /// Infinity (e.g. 1e308 * 10) or NaN (e.g. (-8) ^ 0.5), and each case
        /// needs different handling. (Issue #14, refined by #22)
        /// </summary>
        internal static ResultKind Classify(double result)
        {
            if (double.IsNaN(result))
            {
                return ResultKind.NotDefined;
            }
            if (double.IsInfinity(result))
            {
                return ResultKind.Overflow;
            }
            return ResultKind.Finite;
        }

        /// <summary>
        /// Formats a computed result for display: undefined powers (NaN) get
        /// their own not-defined message, overflows (Infinity) get the
        /// "try smaller numbers" message, and finite numbers are formatted
        /// using the invariant culture so the decimal point is always a dot.
        /// (Issue #8, #14, #22)
        /// </summary>
        internal static string FormatResultLine(double result)
        {
            if (double.IsNaN(result))
            {
                return "This power is not defined for the given numbers.";
            }
            if (double.IsInfinity(result))
            {
                return "Result overflowed - the answer is too large for this calculator. Try smaller numbers.";
            }
            return result.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>
    /// A small ring buffer that remembers the last few results of a session so
    /// the user can type "history" to see them again. Only the last capacity
    /// results are kept; older ones are overwritten. A plain array is used (no
    /// List&lt;T&gt;) to stay at the same beginner level as the rest of the
    /// program. (Issue #19, extracted in #21)
    /// </summary>
    internal class RecentResults
    {
        readonly string[] history;
        int historyCount;   // How many results are stored (at most history.Length).
        int historyNext;    // Where the next result is written.

        /// <summary>
        /// Creates a ring buffer that keeps up to <paramref name="capacity"/>
        /// recent result strings.
        /// </summary>
        internal RecentResults(int capacity)
        {
            history = new string[capacity];
            historyCount = 0;
            historyNext = 0;
        }

        /// <summary>
        /// How many results are currently stored in the buffer.
        /// </summary>
        internal int Count
        {
            get { return historyCount; }
        }

        /// <summary>
        /// Remembers a result string so Entries() can return it later. Once the
        /// buffer is full, the oldest entry is overwritten. (Issue #19)
        /// </summary>
        internal void Add(string result)
        {
            history[historyNext] = result;
            historyNext = (historyNext + 1) % history.Length;
            if (historyCount < history.Length)
            {
                historyCount++;
            }
        }

        /// <summary>
        /// Returns the remembered results in chronological order (oldest first).
        /// The returned array always has length equal to Count. (Issue #19)
        /// </summary>
        internal string[] Entries()
        {
            string[] items = new string[historyCount];
            if (historyCount == 0)
            {
                return items;
            }
            int first = (historyNext - historyCount + history.Length) % history.Length;
            for (int i = 0; i < historyCount; i++)
            {
                items[i] = history[(first + i) % history.Length];
            }
            return items;
        }

        /// <summary>
        /// Empties the remembered results, for the "clear" command. Zeroing the
        /// count and the write pointer is enough for Entries(), but the slots
        /// are blanked too so a future change to how the buffer is read can
        /// never resurface old values. (Issue #23)
        /// </summary>
        internal void Clear()
        {
            for (int i = 0; i < history.Length; i++)
            {
                history[i] = "";
            }
            historyCount = 0;
            historyNext = 0;
        }
    }
}
