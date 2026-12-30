using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Consolo.Tests.Generator;

internal class SnapshotTests : GeneratorTests
{
    [Test]
    public void ConsoloAttributeFileTest()
    {
        var source =
            """
            using Consolo;

            namespace TestProgram;

            public static class TestClass
            {
                [Consolo]
                public static void TestMethod()
                {
                }
            }
            """;

        var (outputCompilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        {
            var fileNames = string.Join(
                ",\n",
                outputCompilation.SyntaxTrees.Select(s => s.FilePath));

            Assert.That(
                outputCompilation.SyntaxTrees.Count,
                Is.EqualTo(expected: 3),
                $"We expected four syntax trees: the original one plus the three we generated. Found: {fileNames}");
        }

        var ConsoloAttributeFile = GetConsoloAttributeFile(outputCompilation);

        var src = ConsoloAttributeFile.GetText().ToString();

        src.ShouldMatchSnapshot("ConsoloAttribute.g");
    }

    [Test]
    public void StaticMethodWithAutoName()
    {
        var source =
            """
            using Consolo;

            namespace TestSamples;

            public class TestClass
            {
                [Consolo]
                public static void TestMethod()
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void ArgsAreNormalizedOnlyWhenNeeded()
    {
        var source =
            """
            using Consolo;

            public static class TestClass
            {
                [Consolo]
                public static void TestMethod()
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldContain("var normalizeArgs = false;");
        programText.ShouldContain("normalizedArgs.Add($\"-{arg[j]}\");");
        programText.ShouldContain("var isHelp = false;");
        programText.ShouldContain("for (var i = (endOfOptions < 0 ? args.Length : endOfOptions) - 1; i >= 0; i--)");
        programText.ShouldNotContain("using System.Linq;");
        programText.ShouldNotContain(".Any(");
        programText.ShouldNotContain(".Select");
        programText.ShouldNotContain(".Skip(");
        programText.ShouldNotContain(".Contains(");
    }

    [Test]
    public void OptionNamesArePassedToMatchersWithoutAllocatingArrays()
    {
        var source =
            """
            using Consolo;

            public static class TestClass
            {
                [Consolo]
                public static void TestMethod(
                    [Consolo("verbose")] bool verbose = false,
                    [Consolo("output", Alias = "o")] string output = "",
                    [Consolo] bool x = false)
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldContain("MatchNextFlag(args, \"--verbose\", \"\",");
        programText.ShouldContain("MatchNextOption(args, \"--output\", \"-o\",");
        programText.ShouldContain("MatchNextFlag(args, \"-x\", \"\",");
        programText.ShouldNotContain("args, new []");
    }

    [Test]
    public void InvalidAssemblyNameProducesValidGeneratedNamespace()
    {
        var source =
            """
            using Consolo;

            namespace TestSamples;

            public static class TestClass
            {
                [Consolo]
                public static void TestMethod()
                {
                }
            }
            """;

        var (compilation, diagnostics) =
            RunGenerator(source, assemblyName: "Invalid Project-Name");

        diagnostics.WarningsAndErrors().ShouldBeEmpty();
        compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        GetProgramSyntaxTree(compilation).GetText().ToString()
            .ShouldContain("namespace Invalid_Project_Name.g");
    }

    [Test]
    public void AsyncMainMethod()
    {
        var source =
            """
            using Consolo;
            using System.Threading.Tasks;

            namespace TestSamples;

            public class TestClass
            {
                [Consolo]
                public static async Task TestMethod()
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void IntReturningMethodsSupplyExitCode()
    {
        var source =
            """
            using Consolo;
            using System.Threading.Tasks;

            namespace TestSamples;

            public class TestClass
            {
                [Consolo]
                public static int SyncMethod() => 3;

                [Consolo]
                public static async Task<int> AsyncMethod() => await Task.FromResult(4);
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();
        compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldContain("public static async global::System.Threading.Tasks.Task<int> Main(string[] args)");
        programText.ShouldContain("return TestSamples.TestClass.SyncMethod();");
        programText.ShouldContain("return await TestSamples.TestClass.AsyncMethod();");
    }

    [Test]
    public void SyncOnlyCommandsKeepSynchronousMain()
    {
        var source =
            """
            using Consolo;

            namespace TestSamples;

            public class TestClass
            {
                [Consolo]
                public static void TestMethod()
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        GetProgramSyntaxTree(compilation).GetText().ToString()
            .ShouldContain("public static int Main(string[] args)");
    }

    [Test]
    public void TaskReturningCommandsBlockWhenLanguageVersionPredatesAsyncMain()
    {
        var source =
            """
            using Consolo;
            using System.Threading.Tasks;

            namespace TestSamples
            {
                public class TestClass
                {
                    [Consolo]
                    public static Task TestMethod() => Task.CompletedTask;

                    [Consolo]
                    public static Task<int> TestMethodWithResult() => Task.FromResult(4);
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source, languageVersion: LanguageVersion.CSharp7);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldContain("public static int Main(string[] args)");
        programText.ShouldContain("TestSamples.TestClass.TestMethod().GetAwaiter().GetResult();");
        programText.ShouldContain("return TestSamples.TestClass.TestMethodWithResult().GetAwaiter().GetResult();");
    }

    [Test]
    public void ExplicitNameChangesCommandName()
    {
        var source =
            """
            using System;
            using Consolo;

            namespace TestSamples
            {
                public class TestClass
                {
                    [Consolo("explicit")]
                    public static void TestMethod()
                    {
                    }
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void NestedAttributeUsage()
    {
        var source =
            """
            using Consolo;
            namespace TestSamples;
        
            [Consolo]
            public class OuterTest
            {
                [Consolo]
                public class InnerTest1
                {        
                    [Consolo]
                    public static void TestMethod1()
                    {
                    } 

                    [Consolo]
                    public static void TestMethod2(string arg1, string arg2)
                    {
                    }
                }

                [Consolo]
                public class InnerTest2
                {
                    [Consolo]
                    public static void TestMethod3()
                    {
                    }
                }
            }
            """;

        var (outputCompilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programSource =
            GetProgramSyntaxTree(outputCompilation).GetText().ToString();

        programSource.ShouldMatchSnapshot();
    }

    [Test]
    public void InferredClassNameGroupsSubcommands()
    {
        var source =
            """
            using Consolo;
            namespace TestSamples;
        
            [Consolo]
            public class Fancy
            {
                [Consolo("table")]
                public static void Table()
                {
                }

                [Consolo]
                public static void Choice()
                {
                }

                [Consolo]
                public static void Throw()
                {
                }
            }
            """;

        var (outputCompilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programSource =
            GetProgramSyntaxTree(outputCompilation).GetText().ToString();

        programSource.ShouldMatchSnapshot();
    }

    [Test]
    public void EmptyCommandNameResultsInShortenedPath()
    {
        var source =
            """
            using Consolo;

            namespace TestSamples;
            
            [Consolo("aaa")
            public class TestClass
            {
                [Consolo("")]
                public static void TestMethodA()
                {
                }

                [Consolo("bbb")]
                public static void TestMethodB()
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void RootWithCommandHandlerTest()
    {
        var source =
            """
            using System;
            using Consolo;

            namespace TestSamples;
            
            public class RootContainer
            {
                [Consolo("")]
                public static void RootMethod()
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void LargeExampleInvolvingNestedAttributesEmptyAttributesAndRootCommand()
    {
        var source = """
            using System;
            using Consolo;

            namespace Consolo.Samples;
        
            [Consolo("remote")]
            public class SampleProgram
            {
                [Consolo("")]
                public static void ListRemotes()
                {
                    Console.WriteLine(""Listing remotes"");
                }
                    
                [Consolo("remove")]
                public static void RemoveRemote(string remoteName)
                {
                    Console.WriteLine(
                        $"Removing remote '{remoteName}'");
                }
                
                [Consolo("add")]
                public static void AddRemote(string remoteName, string url)
                {
                    Console.WriteLine(
                        $"Adding remote '{remoteName}' with url '{url}'");
                }
            }
            
            [Consolo("branch")]
            public class BranchActions
            {
                [Consolo("")]
                public static void ListBranches()
                {
                    Console.WriteLine("Listing branches");
                }
            }
            
            public class Root
            {
                [Consolo("")]
                public static void MainRoot()
                {
                    Console.WriteLine("In the root command");
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void ParamDefaultValueIsRespected()
    {
        var source = """
                     using System;
                     using Consolo;

                     namespace Consolo.Samples;

                     public class SampleProgram
                     {
                         [Consolo]
                         public static void DefaultValueTest(TestEnum arg = TestEnum.B)
                         {
                             Console.WriteLine($""arg = {arg}"");
                         }
                     }
                     
                     public enum TestEnum
                     {
                         A, B
                     }
                     """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void OptionDefaultValuesAreShownInHelp()
    {
        var source = """
                     using Consolo;

                     namespace Consolo.Samples;

                     public class SampleProgram
                     {
                         [Consolo]
                         public static void DefaultValueTest(
                             string text = "a \"quote\"",
                             int count = 42,
                             bool enabled = false)
                         {
                         }
                     }
                     """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();
        compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldContain("""Console.WriteLine("String (default: a \"quote\")");""");
        programText.ShouldContain("""Console.WriteLine("Int32 (default: 42)");""");
        programText.ShouldContain("""Console.WriteLine("Boolean (default: false)");""");
    }

    [Test]
    public void BooleanParameterNamesAreKebabCased()
    {
        var source =
            """
            using Consolo;

            namespace TestSamples;

            public static class TestClass
            {
                [Consolo]
                public static void TestMethod(
                    bool someOption = false,
                    [Consolo("other-name")] bool anotherOption = false)
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldContain("--some-option");
        programText.ShouldContain("--other-name");
        programText.ShouldNotContain("--someOption");
        programText.ShouldNotContain("--another-option");
    }

    [Test]
    public void RequiredBooleanParameterIsParsed()
    {
        var source =
            """
            using Consolo;

            namespace TestSamples;

            public static class TestClass
            {
                [Consolo]
                public static void TestMethod(bool enabled)
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();
        compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();
        GetProgramSyntaxTree(compilation).GetText().ToString()
            .ShouldContain("bool.Parse(s)");
    }

    [Test]
    public void SpaceSeparatedCommandNameCreatesNestedStructure()
    {
        var source =
            """
            using System;
            using Consolo;

            namespace TestSamples;

            public static class Actions
            {
                [Consolo("a b act")]
                public static void Action()
                {
                    Console.WriteLine("Action executed");
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void MixedSpaceBasedAndNestingBasedDefinitionsMergeUnderSameParent()
    {
        var source =
            """
            using System;
            using Consolo;

            namespace TestSamples;

            public static class Actions1
            {
                [Consolo("a b")]
                public static void MyMethod()
                {
                    Console.WriteLine("Hello, World, from B!");
                }
            }

            [Consolo("a")]
            public static class Actions2
            {
                [Consolo("c")]
                public static void MyMethod()
                {
                    Console.WriteLine("Hello, World, from C!");
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();

        programText.ShouldMatchSnapshot();
    }

    [Test]
    public void ConsoleColorSetupIsDeferredUntilHelpOrErrorPaths()
    {
        var source =
            """
            using Consolo;

            namespace TestSamples;

            public static class TestClass
            {
                [Consolo]
                public static void Quiet()
                {
                }
            }
            """;

        var (compilation, diagnostics) = RunGenerator(source);

        diagnostics.WarningsAndErrors().ShouldBeEmpty();
        compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ShouldBeEmpty();

        var programText = GetProgramSyntaxTree(compilation).GetText().ToString();
        var dispatchIndex = programText.IndexOf("TestSamples.TestClass.Quiet();", StringComparison.Ordinal);
        var firstColorReadIndex = programText.IndexOf("Console.ForegroundColor", StringComparison.Ordinal);

        dispatchIndex.ShouldBeGreaterThan(0);
        firstColorReadIndex.ShouldBeGreaterThan(dispatchIndex);
        programText.ShouldNotContain("var helpTextColor");
        programText.ShouldNotContain("var commandNameColor");
    }
}
