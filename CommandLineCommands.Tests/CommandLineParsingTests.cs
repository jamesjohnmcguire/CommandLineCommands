/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandLineParsingTests.cs"
// company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using NUnit.Framework;

/// <summary>
/// Verifies the public command-line parsing contract.
/// </summary>
internal sealed class CommandLineParsingTests
{
	/// <summary>
	/// Verifies a registered command name bypasses inference.
	/// </summary>
	[Test]
	public void ConstructorBypassesInferenceForRegisteredCommand()
	{
		Command migrate = new("eml-to-pst", [], 2, "Migrate mail");
		Command other = new("other");
		int inferenceCalls = 0;

		// A different result makes an accidental override observable.
		InferCommand infer = (_, _) =>
		{
			inferenceCalls++;
			return other;
		};

		string[] arguments = ["eml-to-pst", "sample.eml", "output.pst"];
		string[] expectedParameters = ["sample.eml", "output.pst"];

		CommandLineInstance parsed = new([migrate, other], arguments, infer);

		Assert.That(inferenceCalls, Is.Zero);
		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("eml-to-pst"));
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies a callback can supply the command for an invocation.
	/// </summary>
	/// <remarks>
	/// The supplied command already has a positional value. Option
	/// definitions still come from the registered command of the same name.
	/// </remarks>
	[Test]
	public void ConstructorExposesCallbackSuppliedCommand()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 1, "Export a file");
		Command suppliedCommand = new("export", [], ["inferred.pst"]);

		// Supply an invocation with a prefilled positional value.
		InferCommand infer = (_, _) => suppliedCommand;
		string[] arguments = ["source.pst", "--timeout", "30", "explicit.pst"];
		string[] expectedParameters =
			["inferred.pst", "source.pst", "explicit.pst"];

		CommandLineInstance parsed = new([definition], arguments, infer);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command, Is.SameAs(suppliedCommand));
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));

		CommandOption option = parsed.Command.GetOption("t", "timeout");
		Assert.That(option, Is.Not.Null);
		Assert.That(option.Parameter, Is.EqualTo("30"));
	}

	/// <summary>
	/// Verifies a constructor exposes the parsed options and parameters.
	/// </summary>
	[Test]
	public void ConstructorExposesExplicitCommand()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 1, "Export a file");

		CommandLineInstance parsed = new(
			[definition], ["export", "--timeout", "30", "archive.pst"]);

		CommandOption option = parsed.Command.GetOption("t", "timeout");
		string parameter = option.Parameter;

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.ErrorMessage, Is.Null);
		Assert.That(parsed.Command.Name, Is.EqualTo("export"));
		Assert.That(parsed.Command.Parameters, Does.Contain("archive.pst"));
		Assert.That(parameter, Is.EqualTo("30"));
	}

	/// <summary>
	/// Verifies both help forms bypass the application's inference callback.
	/// </summary>
	/// <param name="argument">The help command or switch.</param>
	[TestCase("help")]
	[TestCase("--help")]
	public void ConstructorExposesHelp(string argument)
	{
		int inferenceCalls = 0;

		// Count calls so the test can detect inference during help.
		InferCommand infer = (_, _) =>
		{
			inferenceCalls++;
			return null;
		};

		CommandsSet commands = new([]);
		CommandLineInstance parsed = new(commands, [argument], infer);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
		Assert.That(inferenceCalls, Is.Zero);
	}

	/// <summary>
	/// Verifies the source that triggers inference reaches the selected command.
	/// </summary>
	[Test]
	public void ConstructorExposesInferredCommand()
	{
		Command migrate = new("eml-to-pst", [], 2, "Migrate mail");
		int inferenceCalls = 0;
		string[] arguments = ["sample.eml", "output.pst"];

		InferCommand infer = (_, _) =>
		{
			inferenceCalls++;
			return migrate;
		};

		CommandLineInstance parsed = new([migrate], arguments, infer);

		Assert.That(inferenceCalls, Is.EqualTo(1));
		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("eml-to-pst"));
		Assert.That(parsed.Command.Parameters, Is.EqualTo(arguments));
	}

	/// <summary>
	/// Verifies an unknown option leaves earlier parsed values available.
	/// </summary>
	/// <remarks>
	/// The trailing filename detects a parser that continues consuming
	/// arguments after encountering the first error.
	/// </remarks>
	[Test]
	public void ConstructorPreservesCommandOnUnknownOption()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 1, "Export a file");
		string[] arguments =
			["export", "--timeout", "30", "first.pst", "--unknown", "last.pst"];
		string[] expectedParameters = ["first.pst"];

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Unknown option:--unknown."));
		Assert.That(parsed.Command, Is.Not.Null);
		Assert.That(parsed.Command.Name, Is.EqualTo("export"));
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));

		CommandOption option = parsed.Command.GetOption("t", "timeout");
		Assert.That(option, Is.Not.Null);
		Assert.That(option.Parameter, Is.EqualTo("30"));
	}

	/// <summary>
	/// Verifies parser failures are available immediately after construction.
	/// </summary>
	/// <param name="command">The command token.</param>
	/// <param name="extra">An optional second token.</param>
	/// <param name="expectedError">The built-in parser error.</param>
	[TestCase("export", null, "Incorrect amount of parameters.")]
	[TestCase("export", "--unknown", "Unknown option:--unknown.")]
	[TestCase("export", "--timeout", "Option --timeout requires a value.")]
	public void ConstructorReportsBuiltInError(
		string command, string extra, string expectedError)
	{
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 1, "Export a file");
		string[] arguments = [command];

		if (extra != null)
		{
			arguments = [command, extra];
		}

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo(expectedError));
	}

	/// <summary>
	/// Verifies option detection is not misled by invisible characters.
	/// </summary>
	/// <remarks>
	/// Culture-sensitive comparisons ignore these characters, which would make
	/// the value appear to start with a dash.
	/// </remarks>
	/// <param name="value">The value, starting with an invisible character.
	/// </param>
	[TestCase("­-file.pst")]
	[TestCase("‍-file.pst")]
	[TestCase("﻿-file.pst")]
	public void ConstructorTreatsInvisiblePrefixAsParameter(string value)
	{
		Command definition = new("export", [], 1, "Export a file");
		string[] expectedParameters = [value];

		CommandLineInstance parsed = new([definition], ["export", value]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies a known option missing its value is reported as such.
	/// </summary>
	/// <remarks>
	/// The next option stays a separate option, rather than becoming a value.
	/// </remarks>
	/// <param name="option">The option, in the form the user gave it.</param>
	/// <param name="next">The next argument, if any.</param>
	[TestCase("--timeout", null)]
	[TestCase("-t", null)]
	[TestCase("--timeout", "--verbose")]
	[TestCase("-t", "-v")]
	[TestCase("--timeout", "--unknown")]
	public void ConstructorReportsMissingOptionValue(string option, string next)
	{
		CommandOption timeout = new("t", "timeout", true);
		CommandOption verbose = new("v", "verbose");
		Command definition = new(
			"export", [timeout, verbose], 0, "Export a file");
		string[] arguments = ["export", option];

		if (next != null)
		{
			arguments = ["export", option, next];
		}

		string expected = "Option " + option + " requires a value.";

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo(expected));
		Assert.That(parsed.Command.Options, Is.Empty);
	}

	/// <summary>
	/// Verifies an option the command does not define is still unknown.
	/// </summary>
	[Test]
	public void ConstructorReportsUnknownOptionWithFollowingValue()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 0, "Export a file");
		string[] arguments = ["export", "--unknown", "30"];

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Unknown option:--unknown."));
	}

	/// <summary>
	/// Verifies an empty argument is a parameter, instead of an option.
	/// </summary>
	[Test]
	public void ConstructorTreatsEmptyArgumentAsParameter()
	{
		Command definition = new("export", [], 1, "Export a file");
		string[] expectedParameters = [string.Empty];

		CommandLineInstance parsed =
			new([definition], ["export", string.Empty]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies a failed command lookup leaves the active command unset.
	/// </summary>
	[Test]
	public void ConstructorReportsUnknownCommand()
	{
		Command definition = new("export");
		CommandLineInstance parsed = new([definition], ["missing"]);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo("Unknown command."));
		Assert.That(parsed.Command, Is.Null);
	}

	/// <summary>
	/// Verifies a second explicit parse keeps the first option value intact.
	/// </summary>
	/// <remarks>
	/// Both invocations deliberately reuse the same definitions. Building a
	/// fresh command set for each parse would hide shared option state.
	/// </remarks>
	[Test]
	public void ExplicitParsesKeepSeparateOptionValues()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 0, "Export a file");
		CommandsSet commands = new([definition]);

		CommandLineInstance first = new(
			commands, ["export", "--timeout", "30"]);
		CommandLineInstance second = new(
			commands, ["export", "--timeout", "60"]);

		Assert.That(first.ValidArguments, Is.True, first.ErrorMessage);
		Assert.That(second.ValidArguments, Is.True, second.ErrorMessage);

		CommandOption optionFirst = first.Command.GetOption("t", "timeout");
		string parameterFirst = optionFirst.Parameter;

		CommandOption optionSecond = second.Command.GetOption("t", "timeout");
		string parameterSecond = optionSecond.Parameter;

		using (Assert.EnterMultipleScope())
		{
			Assert.That(parameterFirst, Is.EqualTo("30"));
			Assert.That(parameterSecond, Is.EqualTo("60"));
			Assert.That(timeout.Parameter, Is.Null);
		}
	}

	/// <summary>
	/// Verifies inference keeps parsed values separate from the definition.
	/// </summary>
	/// <remarks>
	/// The callback returns the same registered command twice. Its parameter
	/// label belongs to the help text and should stay out of parsed results.
	/// </remarks>
	[Test]
	public void InferredParsesKeepSeparatePositionalValues()
	{
		Command definition = new("export", [], 1, "Export a file");
		definition.Parameters.Add("source");
		CommandsSet commands = new([definition]);

		// Reuse one definition to expose state shared between parses.
		InferCommand infer = (_, _) => definition;

		string[] firstParameters = ["first.pst"];
		string[] secondParameters = ["second.pst"];
		string[] labels = ["source"];

		CommandLineInstance first = new(
			commands, firstParameters, infer);
		CommandLineInstance second = new(
			commands, secondParameters, infer);

		Assert.That(first.ValidArguments, Is.True, first.ErrorMessage);
		Assert.That(second.ValidArguments, Is.True, second.ErrorMessage);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(
				first.Command.Parameters,
				Is.EqualTo(firstParameters));
			Assert.That(
				second.Command.Parameters,
				Is.EqualTo(secondParameters));
			Assert.That(definition.Parameters, Is.EqualTo(labels));
		}
	}
}
