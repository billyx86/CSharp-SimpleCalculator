using System;

namespace SimpleCalculator
{
    internal class Program
    {
        // The last finite result, so the user can type "ans" in place of the
        // first number to reuse it in the next calculation — like the Ans key
        // on a real calculator (issue #26). Reset by "clear", since clearing
        // the history means forgetting the remembered results too.
        static double lastResult = 0;
        static bool haveLastResult = false;

        // Prints the remembered results, oldest first, for the "history"
        // command. (Issue #19)
        static void ShowHistory(RecentResults recentResults)
        {
            if (recentResults.Count == 0)
            {
                Console.WriteLine("No results yet.");
                return;
            }
            Console.WriteLine("Recent results (oldest first):");
            string[] entries = recentResults.Entries();
            for (int i = 0; i < entries.Length; i++)
            {
                Console.WriteLine(entries[i]);
            }
        }

        // Empties the remembered results, for the "clear" command. Without
        // it the ring buffer keeps showing stale results for the whole
        // session — once a user has run a few unrelated calculations,
        // "history" is a mix they can only reset by restarting the program.
        // (Issue #23)
        static void ClearHistory(RecentResults recentResults)
        {
            recentResults.Clear();
            // "clear" forgets the remembered results, so the reusable Ans
            // value goes with them (issue #26): the next "ans" must not
            // resurrect a result the user just cleared away.
            haveLastResult = false;
            lastResult = 0;
            Console.WriteLine("History cleared.");
        }

        // Prints the shared help block for both --help / -h and the
        // in-session "help" command. (Issue #33)
        static void ShowHelp()
        {
            Console.WriteLine(CalculatorCore.GetHelpText());
        }

        static void Main(string[] args)
        {
            // If --help or -h is passed anywhere on the command line, print the
            // shared help block and exit without starting a session. (Issue #33)
            if (CalculatorCore.HasHelpFlag(args))
            {
                ShowHelp();
                return;
            }
            // Parse an optional --history <n> / --history=<n> CLI flag before
            // creating the history ring buffer so the chosen size is honored
            // from the start. On a missing or invalid value, show the usage
            // hint and re-prompt until a positive integer is given, falling
            // back to the default size if stdin ends (EOF). (Issue #32)
            bool hasHistoryFlag;
            int historySize;
            if (CalculatorCore.TryParseHistoryArg(args, out hasHistoryFlag, out historySize) == false)
            {
                Console.WriteLine("Invalid history size. Usage: --history <n> where n is a positive integer.");
                while (true)
                {
                    Console.WriteLine("Enter a positive integer for the history size: ");
                    string sizeInput = Console.ReadLine();
                    if (sizeInput == null)
                    {
                        historySize = CalculatorCore.HistorySize;
                        Console.WriteLine("No more input - falling back to default history size of " + CalculatorCore.HistorySize + ".");
                        break;
                    }
                    if (CalculatorCore.TryParseHistorySize(sizeInput.Trim(), out historySize))
                    {
                        break;
                    }
                    Console.WriteLine("Invalid history size. Usage: --history <n> where n is a positive integer.");
                }
            }

            // Check the size before allocating the history array. (Issue #36)
            string notice;
            historySize = CalculatorCore.LimitHistorySize(historySize, out notice);
            if (notice != null)
            {
                Console.WriteLine(notice);
            }

            // A small ring buffer that remembers the last few results of a session
            // so the user can type "history" to see them again. The buffer itself
            // lives in CalculatorCore.cs so it can be unit-tested directly.
            // (Issue #19, extracted in #21, configurable via --history in #32)
            RecentResults recentResults = new RecentResults(historySize);
            // Loop so the user can do as many calculations as they like in one session.
            // The loop keeps going until the user types "exit" as the operator, or until
            // there is no more input to read (for example, when the program is run from a
            // pipe and the input runs out).
            while (true)
            {
                Console.WriteLine("Enter your first number: ");
                string firstInput = Console.ReadLine();
                if (firstInput == null)                          // A null means the input ran out (end of file), e.g. when running from a pipe.
                {
                    Console.WriteLine("No more input - goodbye.");  // Friendly message instead of silently doing nothing.
                    break;
                }
                double num1;
                if (string.Equals(firstInput.Trim(), "help", StringComparison.OrdinalIgnoreCase))
                {
                    // "help" prints the same help block as --help and continues
                    // the session. (Issue #33)
                    ShowHelp();
                    continue;
                }
                else if (string.Equals(firstInput.Trim(), "ans", StringComparison.OrdinalIgnoreCase))
                {
                    // "ans" reuses the last finite result as the first number, like
                    // the Ans key on a real calculator (issue #26). It is matched
                    // case-insensitively and trimmed, like the operator keywords.
                    if (haveLastResult == false)
                    {
                        Console.WriteLine("No result to reuse yet - do a calculation first, or type a number.");
                        continue;                                               // Re-prompt rather than ending the session.
                    }
                    num1 = lastResult;
                }
                else if (CalculatorCore.TryParseNumber(firstInput, out num1) == false || double.IsNaN(num1) || double.IsInfinity(num1))   // Converts the string into the double "num1". It also rejects "NaN", "Infinity" and "-Infinity", which TryParse would otherwise happily accept as numbers.
                {
                    Console.WriteLine("Invalid number. The possible inputs were real numbers, for example 5 or -3.5.");  // Tells the user the number is not a real number.
                    continue;                                               // Skip to the next calculation rather than ending the whole session.
                }

                Console.WriteLine("Enter your second number: ");
                string secondInput = Console.ReadLine();
                if (secondInput == null)                            // Same end-of-file check, for the second number.
                {
                    Console.WriteLine("No more input - goodbye.");
                    break;
                }
                double num2;
                if (CalculatorCore.TryParseNumber(secondInput, out num2) == false || double.IsNaN(num2) || double.IsInfinity(num2))   // Same process, but with the second number.
                {
                    Console.WriteLine("Invalid number. The possible inputs were real numbers, for example 5 or -3.5.");
                    continue;
                }

                Console.WriteLine("Enter your operator type's symbol (or type exit): ");
                string op = Console.ReadLine();
                if (op == null)                                      // The input ran out before an operator was given.
                {
                    Console.WriteLine("No more input - goodbye.");
                    break;
                }
                op = op.Trim();                                      // A stray space around the operator (e.g. "+ ") shouldn't count as invalid input.

                // The exit keyword is matched case-insensitively ("Exit",
                // "EXIT", " exit " all work), which a string switch on the
                // raw operator can't express, so it is checked first.
                if (string.Equals(op, "exit", StringComparison.OrdinalIgnoreCase))
                {
                    break;                                                             // Leave the loop and end the session.
                }

                // "history" is a command, not an operator: it prints the
                // results of the last few calculations and continues the
                // session. Like exit it is matched case-insensitively. (Issue #19)
                if (string.Equals(op, "history", StringComparison.OrdinalIgnoreCase))
                {
                    ShowHistory(recentResults);
                    continue;                                                          // Loop back and ask for the next calculation.
                }

                // "clear" empties the remembered results, like "history" it
                // is a command rather than an operator and is matched
                // case-insensitively. (Issue #23)
                if (string.Equals(op, "clear", StringComparison.OrdinalIgnoreCase))
                {
                    ClearHistory(recentResults);
                    continue;                                                          // Loop back and ask for the next calculation.
                }

                // "help" prints the same help block as --help and continues
                // the session. Like history and clear it is matched
                // case-insensitively. (Issue #33)
                if (string.Equals(op, "help", StringComparison.OrdinalIgnoreCase))
                {
                    ShowHelp();
                    continue;                                                          // Loop back and ask for the next calculation.
                }

                // Delegate the arithmetic and operator validation to
                // CalculatorCore so the same logic is covered by unit tests.
                // (Issue #21)
                double numResult;
                string errorMessage;
                ResultKind kind;
                if (CalculatorCore.Evaluate(num1, num2, op, out numResult, out errorMessage, out kind) == false)
                {
                    Console.WriteLine(errorMessage);
                }
                else
                {
                    // Classify the computed double and print either the
                    // invariant-formatted number or a friendly message for
                    // undefined powers (NaN) and overflows (Infinity).
                    // (Issue #14, refined by #22)
                    kind = CalculatorCore.Classify(numResult);
                    string formattedResult = CalculatorCore.FormatResultLine(numResult);
                    Console.WriteLine(formattedResult);
                    if (kind == ResultKind.Finite)
                    {
                        recentResults.Add(formattedResult);
                        // Also remember the result so the user can reuse it with
                        // "ans" (issue #26). Only the finite branch does this: an
                        // overflow or undefined-power result never becomes the
                        // reusable value.
                        lastResult = numResult;
                        haveLastResult = true;
                    }
                }
            }

            Console.WriteLine("Goodbye.");
        }
    }
}

/*
 * A simple text-based calculator. This is my first full program and repository on GitHub, and although basic it has taught me
 * the basics of C# and how to create a working program.
 *
 * If you happen to find this repository somehow while you are trying to learn C#, keep in mind that I am a beginner as of writing
 * this and there's most probably ways to simplify this code. Feel free to use anything I have written here to teach yourself the
 * basics of C#, and I wish you luck on your goal to learn this wonderful language. */
