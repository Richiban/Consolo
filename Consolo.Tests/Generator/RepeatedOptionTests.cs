using System.IO;
using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Consolo.Tests.Generator;

internal class RepeatedOptionTests : GeneratorTests
{
    private const string Source =
        """
        using System;
        using System.Collections.Generic;
        using Consolo;

        namespace RepeatedTests;

        public enum Colour { Red, Green, Blue }

        public static class Commands
        {
            public static string Result = "";

            [Consolo]
            public static void Tag(string name, [Consolo("tag", Alias = "t")] string[] tags)
            {
                Result = name + ":" + string.Join(",", tags);
            }

            [Consolo]
            public static void Allow(string[]? dir = null)
            {
                Result = dir is null ? "none" : string.Join(",", dir);
            }

            [Consolo]
            public static void Sum(List<int> number)
            {
                Result = number.GetType().Name + ":" + System.Linq.Enumerable.Sum(number);
            }

            [Consolo]
            public static void Paint(IReadOnlyList<Colour> colour, params string[] things)
            {
                Result = string.Join(",", colour) + ":" + string.Join(",", things);
            }

            [Consolo]
            public static void Each(IEnumerable<string> item)
            {
                Result = "items:" + string.Join(",", item);
            }
        }
        """;

    private static (int ExitCode, string Result, string Error, string Output) Run(
        string source,
        LanguageVersion languageVersion,
        params string[] args)
    {
        var (compilation, diagnostics) = RunGenerator(source, languageVersion: languageVersion);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        using var stream = new MemoryStream();
        var emitResult = compilation.Emit(stream);

        emitResult.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ShouldBeEmpty();

        var assembly = Assembly.Load(stream.ToArray());
        var main = assembly.GetType("Consolo.TestSource.g.Program")!.GetMethod("Main")!;
        var commands = assembly.GetType("RepeatedTests.Commands")!;

        var originalOut = Console.Out;
        var originalError = Console.Error;
        var output = new StringWriter();
        var error = new StringWriter();

        try
        {
            Console.SetOut(output);
            Console.SetError(error);

            var exitCode = (int)main.Invoke(null, [args])!;
            var result = (string)commands.GetField("Result")!.GetValue(null)!;

            return (exitCode, result, error.ToString(), output.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    private static (int ExitCode, string Result, string Error, string Output) Run(params string[] args) =>
        Run(Source, LanguageVersion.CSharp12, args);

    [Test]
    public void ARepeatedOptionTakesEachValueItIsGiven_InOrder()
    {
        var (exitCode, result, error, _) = Run("tag", "n", "--tag", "a", "-t", "b", "--tag:c", "--tag=d");

        error.ShouldBeEmpty();
        exitCode.ShouldBe(0);
        result.ShouldBe("n:a,b,c,d");
    }

    [Test]
    public void ARepeatedOptionGivenOnceHasOneValue()
    {
        var (exitCode, result, _, _) = Run("tag", "--tag", "a", "n");

        exitCode.ShouldBe(0);
        result.ShouldBe("n:a");
    }

    [Test]
    public void ARepeatedOptionWithNoDefaultGivenNoTimesIsEmpty()
    {
        var (exitCode, result, _, _) = Run("tag", "n");

        exitCode.ShouldBe(0);
        result.ShouldBe("n:");
    }

    [Test]
    public void ARepeatedOptionGivenNoTimesKeepsItsDefault()
    {
        var (_, none, _, _) = Run("allow");
        none.ShouldBe("none");

        var (exitCode, result, _, _) = Run("allow", "--dir", "a", "--dir", "b");
        exitCode.ShouldBe(0);
        result.ShouldBe("a,b");
    }

    [Test]
    public void ARepeatedOptionsValuesAreConverted()
    {
        var (exitCode, result, _, _) = Run("sum", "--number", "1", "--number", "2", "--number", "3");

        exitCode.ShouldBe(0);
        result.ShouldBe("List`1:6");
    }

    [Test]
    public void ARepeatedOptionMayBeAnInterfaceAndSitBesideParams()
    {
        var (exitCode, result, _, _) = Run("paint", "a", "--colour", "red", "b", "--colour", "blue");

        exitCode.ShouldBe(0);
        result.ShouldBe("Red,Blue:a,b");

        var (_, items, _, _) = Run("each", "--item", "x", "--item", "y");
        items.ShouldBe("items:x,y");
    }

    [Test]
    public void ARepeatedOptionWithNoValueIsAnError()
    {
        var (exitCode, _, error, _) = Run("tag", "n", "--tag", "a", "--tag");

        exitCode.ShouldBe(1);
        error.ShouldStartWith("Missing value for option '--tag'");
    }

    [Test]
    public void ARepeatedOptionDoesNotTakeAValueAfterEndOfOptions()
    {
        var (exitCode, _, error, _) = Run("tag", "n", "--tag", "--", "a");

        exitCode.ShouldBe(1);
        error.ShouldStartWith("Missing value for option '--tag'");
    }

    [Test]
    public void HelpSaysARepeatedOptionMayBeGivenMoreThanOnce()
    {
        var (_, _, _, output) = Run("allow", "--help");

        output.ShouldContain("--dir <dir>");
        output.ShouldContain("(may be given more than once)");
        output.ShouldNotContain("(default:");
    }

    [Test]
    public void ARepeatedArrayOptionCompilesWithoutCollectionExpressions()
    {
        const string source =
            """
            using Consolo;

            namespace RepeatedTests
            {
                public static class Commands
                {
                    public static string Result = "";

                    [Consolo]
                    public static void Tag(string[] tag)
                    {
                        Result = string.Join(",", tag);
                    }
                }
            }
            """;

        var (exitCode, result, _, _) = Run(source, LanguageVersion.CSharp7_3, "tag", "--tag", "a", "--tag", "b");

        exitCode.ShouldBe(0);
        result.ShouldBe("a,b");
    }
}
