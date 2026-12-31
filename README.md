# CSharp-SimpleCalculator

A simple command line calculator written in C#. You are asked for two numbers and
an operator, and it prints the result. It then loops back and asks for the next
calculation, so you can keep going until you type `exit`.

It was written as a first full program and GitHub repository, so it is
deliberately small and heavily commented — each line explains what is happening
and why.

## Requirements

Both the calculator (`SimpleCalc/`) and its unit tests (`SimpleCalc.Tests/`)
target **.NET 8.0**, so the full solution builds and runs cross-platform on
Linux, macOS, and Windows.

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (provides `dotnet`)

## Building

From the repository root:

```sh
dotnet build SimpleCalculator.sln
```

## Running

```sh
dotnet run --project SimpleCalc/SimpleCalculator.csproj
```

Or run the compiled assembly directly after building:

```sh
dotnet SimpleCalc/bin/Debug/net8.0/SimpleCalc.dll
```

Example session:

```
Enter your first number:
12
Enter your second number:
4
Enter your operator type's symbol (or type exit):
*
48
Enter your first number:
10
Enter your second number:
3
Enter your operator type's symbol (or type exit):
exit
Goodbye.
```

## Command-line options

| Option | Meaning |
|--------|---------|
| `--history <n>`, `--history=<n>` | Number of recent results to keep for `history` (positive integer, default `10`). Values above `1000` are limited to `1000` with a notice, including at the retry prompt. On a missing or invalid value, the calculator prints a usage hint and re-prompts until a valid positive integer is entered (falling back to `10` if stdin reaches EOF). |
| `--help`, `-h` | Print the help block (prompts, operators, in-session commands, and CLI options) and exit without starting a session. |

## Input

Two numbers (whole or decimal), then an operator. The accepted operators are:

| Symbol | Meaning     |
|--------|-------------|
| `+`    | Add         |
| `-`    | Subtract    |
| `*`    | Multiply    |
| `/`    | Divide      |
| `^`    | Power       |
| `%`    | Modulo      |
| `exit` | End the session |
| `history` | Show the results of the last 10 calculations (or the `--history` size) |
| `clear` | Forget all remembered results (including `ans`) |
| `ans`   | Use as a first number to reuse the last result |
| `help`  | Show usage, operators, commands, and CLI options |

Notes on edge cases:

- **Division by zero** is guarded — it prints `Cannot divide by zero.` rather than `Infinity`.
- **Modulo by zero** is guarded the same way — `1 % 0` prints
  `Cannot take the modulo of zero.` rather than `NaN`.
- **`NaN`, `Infinity` and `-Infinity`** are rejected as numbers even though
  `double.TryParse` accepts them, so they can never sneak into a result.
- **Overflowing results** are reported, not printed. Valid finite inputs can
  still overflow the arithmetic (`1e308 * 10`, `1e308 + 1e308`, `1e308 - -1e308`
  and `1e308 ^ 2` all exceed `double.MaxValue`, ~1.8e308); the program prints a
  friendly "result overflowed" message instead of `Infinity`.
- **Undefined powers** are reported separately from overflow. A fractional
  power of a negative base (for example `(-8) ^ 0.5`) is not a number that is
  *too large* — it is simply not defined, and `Math.Pow` reports it as `NaN`.
  The program prints "This power is not defined for the given numbers." for
  that case, keeping it distinct from the overflow message.
- **Invalid numbers or operators** print a message and simply re-prompt; they do
  not end the session.
- **End of input** (for example when the program is run from a pipe and the input
  runs out) ends the session cleanly instead of formatting an empty calculation.
- **Locale-independent numbers**: numbers are parsed and printed using the
  invariant culture, so the decimal point is always a dot no matter which
  locale the program runs under. Under e.g. `de_DE` the input `5.5` still means
  five-and-a-half (it is not read as the integer `55`), and `10 / 4` prints
  `2.5`, not `2,5`.
- **Operator input is forgiving**: the operator is trimmed before it is
  compared, so `+ ` with a stray space works. The exit keyword is matched
  case-insensitively, so `exit`, `Exit` and ` EXIT ` all end the session. The
  arithmetic operators themselves keep exact matching — `+` is still not the
  same as `&`.
- **Power (`^`)** uses `Math.Pow`, because C#'s `^` operator is bitwise XOR
  and is not defined for `double`. Like every other operation its result is
  routed through the overflow guard, so `1e308 ^ 2` is reported rather than
  printed as `Infinity`.

## History

Typing `history` (case-insensitive, like `exit`) where the operator is
expected prints recent results (ten by default), oldest first, and
then continues the session:

```
Enter your first number:
1
Enter your second number:
2
Enter your operator type's symbol (or type exit):
+
3
Enter your first number:
4
Enter your second number:
5
Enter your operator type's symbol (or type exit):
*
20
Enter your first number:
1
Enter your second number:
1
Enter your operator type's symbol (or type exit):
history
Recent results (oldest first):
3
20
```

Only successful, finite results are remembered — division/modulo by zero and
overflowing or undefined results are not. When the selected history size is reached,
each new result replaces the oldest one.

Typing `clear` (case-insensitive, like `history`) where the operator is
expected empties the remembered results and prints `History cleared.`:

```
Enter your first number:
1
Enter your second number:
2
Enter your operator type's symbol (or type exit):
+
3
Enter your first number:
1
Enter your second number:
1
Enter your operator type's symbol (or type exit):
clear
History cleared.
Enter your first number:
1
Enter your second number:
1
Enter your operator type's symbol (or type exit):
history
No results yet.
```

## Reusing the last result (`ans`)

Typing `ans` (case-insensitive, trimmed, like the other keywords) in place of
the *first* number reuses the last finite result as the first operand — like
the `Ans` key on a real calculator:

```
Enter your first number:
1
Enter your second number:
2
Enter your operator type's symbol (or type exit):
+
3
Enter your first number:
ans
Enter your second number:
10
Enter your operator type's symbol (or type exit):
*
30
```

A few edge cases:

- **Before any result exists**, `ans` is rejected with
  `No result to reuse yet - do a calculation first, or type a number.` and
  the session continues.
- **Non-finite results never become the reusable value** — an overflowing
  or undefined-power result is printed (or reported) but does not update
  `ans`, so `ans` after `1e308 * 10` still says there is nothing to reuse.
- **`clear` forgets it too** — clearing the history also resets `ans`, since
  clearing the remembered results means forgetting them for reuse as well.

## Running the tests

Unit tests for the calculator's pure logic live in `SimpleCalc.Tests/` as a
**.NET 8** xUnit project, and run in CI before the CLI smoke tests. From the
repository root:

```sh
dotnet test SimpleCalc.Tests/SimpleCalc.Tests.csproj
```

CI runs the full smoke suite and unit tests on Linux, and runs build and unit
tests on Windows.

## Tests

The [CI workflow](.github/workflows/ci.yml) builds the solution with
`dotnet build SimpleCalculator.sln`, runs the xUnit suite, and runs a set of
smoke tests (a normal calculation, division by zero, a multi-calc session,
`NaN`/`Infinity` rejection, a clean end-of-file exit, locale-independent number
parsing/printing under `de_DE`, forgiving operator input, power (`^`), modulo
(`%`) including modulo-by-zero, the `history` command, the `clear` command,
overflow results being reported rather than printed as `Infinity`, undefined
powers (`(-8) ^ 0.5`) getting their own not-defined message, the `--history`
flag, and `--help` / in-session `help`) using
`dotnet SimpleCalc/bin/Debug/net8.0/SimpleCalc.dll`. It also checks that the
invalid-input hint lists the `history`, `clear`, `ans` and `help` commands
(#25, #33), and that `ans` reuses the last finite result while staying out of
the way when there is nothing to reuse, after a non-finite result, and after
`clear` (#26).

To smoke-test the `--history` limit and notice after a Debug build, run
the following from the repository root with PowerShell.

```powershell
./SimpleCalc.Tests/HistoryLimit.ps1
```

## License

GPL-3.0 — see the [LICENSE](LICENSE) file.
