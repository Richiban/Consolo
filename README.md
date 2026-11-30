Consolo
====

Consolo is a library that makes it super easy to define command line interfaces in C#.

It offers all the features you'd expect from a command-line library (such as routing the arguments to the correct command, converting command-line arguments to the correct type, and auto-generated help) but, since it's based on a source generator, it offers a number of advantages over existing solutions like [`System.CommandLine`](https://www.nuget.org/packages/System.CommandLine):
* **No need to define a `Main` method**: Consolo will generate this for you.
* **Almost no extra code**: All you need is to decorate your actual application code with a few attributes and Consolo will generate all the code you need to turn it into a console app
* **Compile-time errors**: Misconfiguration of your commands will result in compiler errors, rather than exceptions at runtime
* **Fast**: Since most of the work is being done during the build, there's no runtime overhead like reflection. Consolo ensures that the resulting application is as fast as it's possible to be

# Requirements

- .NET SDK 6.0 or later
- C# 10 or later

# Installation

To get started, simply install the `Consolo` package in your console application:

```bash
dotnet add package Consolo
```

> Note that to make use of Consolo your console app must **not** have a `Main` method or any top-level statements; Consolo will generate these for you.

## Params parameters

A `params` parameter takes all remaining positional arguments, converting each one using the usual rules. It may be empty.

```cs
[Consolo]
public static void Echo(string prefix, params string[] words) { }
// echo p a b c  ->  prefix = "p", words = ["a", "b", "c"]
// echo p        ->  words = []
```

A `--` ends the options: every argument after it is a positional value, even one that starts with `-`, and a `--help` after it is a value too.

```
echo p -- -a --b  ->  prefix = "p", words = ["-a", "--b"]
```

`params` arrays work with any language version. With C# 13 or later, params collections such as `params IEnumerable<T>`, `params List<T>` and `params ReadOnlySpan<T>` are supported too.

## Repeated options

A collection parameter that isn't `params` is an option that may be given any number of times. It takes the value of each, in order, converting each one using the usual rules. Given no times, it is its default value, if it has one, or else empty.

```cs
[Consolo]
public static void Tag(string name, [Consolo("tag", Alias = "t")] string[] tags) { }
// tag n --tag a -t b --tag=c  ->  tags = ["a", "b", "c"]
// tag n                       ->  tags = []

[Consolo]
public static void Allow(string[]? dir = null) { }
// allow  ->  dir = null
```

Its help says it may be given more than once. Arrays work with any language version. With C# 12 or later, `List<T>`, `IEnumerable<T>`, `IReadOnlyCollection<T>`, `IReadOnlyList<T>`, `ICollection<T>` and `IList<T>` are supported too. Other collection types, such as `HashSet<T>`, are not.

## File-based apps

Consolo also works in a single C# file-based app. This requires the .NET 10 SDK or later:

```cs
#:package Consolo@0.26.0

using Consolo;

public static class Program
{
    [Consolo("")]
    public static void PrintFileContents(string message, PrintMode mode = PrintMode.Normal)
    {
        Console.Write("From Consolo: ");
        Console.WriteLine(mode == PrintMode.Uppercase ? message.ToUpper() : message);
    }
}

public enum PrintMode
{
    Normal,
    Uppercase
}
```

Save the code as `Program.cs` and run it with:

```bash
$ dotnet run .\Main.cs -- "Hello world" --mode uppercase
From Consolo: HELLO WORLD
```

[Optional, but highly-recommended] If you want your XML comments to flow through to the generated code, you will need to add the following to your `csproj` file:

```xml
<PropertyGroup>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
</PropertyGroup>
```

[Optional] If you want to see the code that Consolo generates, you can add the following to your `csproj` file:

```xml
<PropertyGroup>
    <EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>
</PropertyGroup>
```

You'll then find the generated code in the `obj` folder of your project, e.g. `/obj/Debug/net8.0/generated/Consolo/Consolo.ConsoloSourceGenerator/Program.g.cs`

# Quick Start

Create a class with a command method and build your project:

```cs
using System;
using Consolo;

namespace Samples;

class Commands
{
    [Consolo]
    public static void Greet(string name)
    {
        Console.WriteLine($"Hello, {name}");
    }
}
```

Then run it:

```bash
dotnet run -- greet Alex
```

# Samples

See the sample project in [Consolo.Samples](Consolo.Samples) for a working app that uses Consolo end-to-end.

# Benchmarks

Run the generated command benchmarks in Release mode with:

```bash
dotnet run --configuration Release --project Consolo.TestBench.Runner -- --filter '*CommandBenchmarks*'
```

The benchmarks compare a direct command call with Consolo's generated command dispatch. BenchmarkDotNet reports execution time and, with its memory diagnoser, allocations.

# A Hello World example

What you write:

```cs
using System;
using Consolo;

namespace Samples;

class Commands
{
    /// <summary>
    /// A function that greets a person by name.
    /// 
    /// Use it to say Hello!
    /// </summary>
    /// <param name="name">The name of the person you would like to greet</param>
    [Consolo]
    public static void Greet(string name)
    {
        Console.WriteLine($"Hello, {name}");
    }
}
```

A sample of what gets generated (some sections omitted for brevity):

```cs
if (args.Length >= 1 && args[0] == "greet")
{
    if (!isHelp)
    {
        if (args.Length >= 2 && args.Length <= 2)
        {
            var name = args[1];
            Samples.Commands.GreetPerson(name);
            return;
        }

        if (args.Length < 2)
        {
            // Handle missing arguments...
        }

        if (args.Length > 2)
        {
            // Handle extraneous arguments...
        }
    }

    // Auto-generated help for the 'greet' command...
}

// Auto-generated help for the application...

```

As you can see, the code above that gets would be very tedious to write by hand, but Consolo generates it all for you.

We can then call our application with the `greet` command (the command name `greet` is inferred from the method name):

```
> sample-app greet Alex
Hello, Alex!
```

Note that we also get auto-generated help similar to that of System.CommandLine, with the XML comments for the method and its parameters flowing through to the generated code:

```
> sample-app greet --help
greet
    A function that can greet a person by name.

    Use it to say Hello!

Usage:
  Consolo.Samples greet <name> [options]

Arguments:
  name  The name of the person you would like to greet

Options:
  -h | --help  Show help and usage information
```

# More complex examples

You can define commands with multiple arguments, options, and subcommands; you can also override the command name or argument name by passing a string argument to the `Consolo` attribute. Here's an example of a command that uses an optional parameter:

```cs
using System;
using Consolo;

namespace Consolo.Samples;

class Program
{
    /// <summary>
    /// A function that can greet a person by name, with an optional title.
    /// 
    /// Use it to say Hello!
    /// </summary>
    /// <param name="name">The name of the person you would like to greet</param>
    /// <param name="title">The title of the person you would like to greet</param>
    [Consolo("greet")]
    public static void GreetPersonWithTitle(string name, string title = "Mr")
    {
        Console.WriteLine($"Hello, {title} {name}");
    }
}
```

Let's see the help that we get for this command:

```bash
> sample-app greet --help
greet
    A function that can greet a person by name, with an optional title.

    Use it to say Hello!

Usage:
  Consolo.Samples [options] greet <name> [<title>]

Arguments:
  <name>   The name of the person you would like to greet
  <title>  The title of the person you would like to greet [default: Mr]

Options:
  -? | -h | --help  Show help and usage information
```

We can see how it looks when we make use of "options" or "flags" in our command:

```cs
/// <summary>
/// A function that greets a person with the appropriate formality
/// </summary>
/// <param name="name">The name of the person you would like to greet</param>
/// <param name="formal">"true" means the person will be greeted very formally</param>
[Consolo("greet")]
public static void GreetPersonWithTitle(string name, [Consolo(Alias = "f")] bool formal)
{
    if (formal)
    {
        Console.WriteLine($"Good day to you, {name}!");
    }
    else
    {
        Console.WriteLine($"Hey, {name}!");
    }
}
```

```
greet
  A function that greets a person with the appropriate formality

Usage:
  Consolo.Samples greet <name> [options]

Arguments:
  <name>  The name of the person you would like to greet

Options:
  -f | --formal  "true" means the person will be greeted very formally
  -h | --help    Show help and usage information
```

# Arguments and auto-conversion

Consolo will automatically convert your arguments to the correct type, so arguments can be of any type that can be converted from a string. Specifically, any type that is not `System.String` needs to have at least one of the following:
* A `Parse` method that takes a single `System.String` argument
* A cast operator (whether implicit or explicit) that takes a single `System.String` argument
* A constructor that takes a single `System.String` argument

> Note: The conversion strategy will go through the possibilities in the order listed above. If none of these are available, a compiler error will be given stating that the parameter type is not supported.

For example, you can define a command that takes an integer argument:

```cs
[Consolo("double")]
public static void DoubleMe(int number)
{
    Console.WriteLine($"The number you provided was {number}, and double that is {number * 2}");
}
```

And Consolo will use this in the generated code:

```cs
var number = System.Int32.Parse(args[1]);
Samples.Commands.DoubleMe(number);
```

Or a command that takes a `DateTime`:

```cs
[Consolo("date")]
public static void PrintDate(DateTime date)
{
    Console.WriteLine($"The date you provided was {date.ToShortDateString()}");
}
```

Or a `FileInfo`: 

```cs
[Consolo("file")]
public static void PrintFileInfo(FileInfo file)
{
    Console.WriteLine($"The file you provided was '{file.FullName}', and it has {file.Length} bytes");
}
```

Enums are also supported:

```cs
public enum Operation
{
    /// <summary>
    /// Adds two numbers together
    /// </summary>
    Add, 
    /// <summary>
    /// Subtracts one number from another
    /// </summary>
    Subtract,
    /// <summary>
    /// Multiplies two numbers together
    /// </summary>
    Multiply,
    /// <summary>
    /// Divides one number by another
    /// </summary>
    Divide
}

/// <summary>
/// Performs a mathematical operation on two numbers
/// </summary>
[Consolo("")]
public static void Maths(Operation op, int x, int y)
{
    switch (op)
    {
        case Operation.Add:
            Console.WriteLine($"{x} + {y} = {x + y}");
            break;
        case Operation.Subtract:
            Console.WriteLine($"{x} - {y} = {x - y}");
            break;
        case Operation.Multiply:
            Console.WriteLine($"{x} * {y} = {x * y}");
            break;
        case Operation.Divide:
            Console.WriteLine($"{x} / {y} = {x / y}");
            break;
    }
}
```

You can see that the possible enum values are reflected in the help, as well as the XML comments for each value:

```
Consolo.Samples
    Performs a mathematical operation on two numbers

Usage:
    Consolo.Samples <op> <x> <y> [options]

Parameters:
    op: Add|Subtract|Multiply|Divide  Operation
                                        - Add: Adds two numbers together
                                        - Subtract: Subtracts one number from another
                                        - Multiply: Multiplies two numbers together
                                        - Divide: Divides one number by another
    x                                 Int32
    y                                 Int32

Options:
    -h | --help  Show help and usage information    

```

# Exit codes

The generated `Main` exits with `1` when the command line can't be parsed. Otherwise the exit code comes from your command:

- A command returning `int` or `Task<int>` exits with the returned value.
- A command returning `void` or `Task` exits with `Environment.ExitCode`, so you can set that to signal failure.

```csharp
[Consolo]
public static int Build(string path) => Compile(path) ? 0 : 1;
```

If any command returns `Task` or `Task<int>`, the generated `Main` is `async` and awaits it, so exceptions surface unwrapped rather than as `AggregateException`. Async `Main` needs C# 7.1 or later; on older language versions the generated `Main` stays synchronous and blocks on the task instead.

# Troubleshooting

**Build error about a `Main` method or top-level statements**

Consolo generates `Main` for you. Remove your `Main` method or top-level statements and rebuild.

**Help text is missing XML comments**

Ensure `<GenerateDocumentationFile>true</GenerateDocumentationFile>` is set in your project file.

**I can't find the generated code**

Enable `<EmitCompilerGeneratedFiles>true</EmitCompilerGeneratedFiles>` and look under `obj/Debug/<tfm>/generated/Consolo/`.