/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandValidationTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using Newtonsoft.Json;
using NUnit.Framework;

/// <summary>
/// Verifies validation registered on a command definition.
/// </summary>
internal sealed class CommandValidationTests
{
	/// <summary>
	/// Verifies the validator receives the parsed options and parameters.
	/// </summary>
	/// <param name="useInference">Whether to resolve the command by alias.</param>
	[TestCase(false)]
	[TestCase(true)]
	public void ConstructorAcceptsValidatedCommand(bool useInference)
	{
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 1, "Export a file");
		Command validatedCommand = null;
		int validationCalls = 0;
		definition.Validator = command =>
		{
			validatedCommand = command;
			validationCalls++;
			return null;
		};

		string commandName = "export";
		InferCommand infer = null;
		if (useInference == true)
		{
			commandName = "alias";

			// Resolve an alias that has no registered definition of its own.
			infer = (_, _) => definition;
		}

		string[] arguments = [commandName, "--timeout", "30", "archive.pst"];

		CommandLineInstance parsed = new([definition], arguments, infer);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(validationCalls, Is.EqualTo(1));
		Assert.That(validatedCommand, Is.SameAs(parsed.Command));
		string[] expectedParameters = ["archive.pst"];
		Assert.That(
			validatedCommand.Parameters,
			Is.EqualTo(expectedParameters));
		CommandOption option = validatedCommand.GetOption("t", "timeout");
		Assert.That(option.Parameter, Is.EqualTo("30"));
	}

	/// <summary>
	/// Verifies a validation error is exposed alongside the parsed command.
	/// </summary>
	[Test]
	public void ConstructorReportsValidationError()
	{
		const string errorMessage = "Timeout must be an integer.";
		CommandOption timeout = new("t", "timeout", true);
		Command definition = new("export", [timeout], 0, "Export a file");
		definition.Validator = _ => errorMessage;

		CommandLineInstance parsed = new(
			[definition], ["export", "--timeout", "abc"]);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo(errorMessage));
		Assert.That(parsed.Command.Name, Is.EqualTo("export"));
	}

	/// <summary>
	/// Verifies help and built-in failures bypass custom validation.
	/// </summary>
	/// <param name="argument">The first command-line token.</param>
	/// <param name="expectedError">The built-in error, if applicable.</param>
	[TestCase("help", null)]
	[TestCase("--help", null)]
	[TestCase("export", "Incorrect amount of parameters.")]
	public void ConstructorSkipsValidation(string argument, string expectedError)
	{
		int validationCalls = 0;
		CommandValidator validator = _ =>
		{
			validationCalls++;
			return null;
		};
		Command help = new("help");
		help.Validator = validator;
		Command export = new("export", [], 1, "Export a file");
		export.Validator = validator;

		CommandLineInstance parsed = new([help, export], [argument]);

		bool expectedValidity = expectedError == null;
		Assert.That(parsed.ValidArguments, Is.EqualTo(expectedValidity));
		Assert.That(parsed.ErrorMessage, Is.EqualTo(expectedError));
		Assert.That(validationCalls, Is.Zero);
	}

	/// <summary>
	/// Verifies registering a callback leaves the command JSON shape intact.
	/// </summary>
	[Test]
	public void SerializationOmitsValidator()
	{
		Command definition = new("export");
		string expected = JsonConvert.SerializeObject(definition);
		definition.Validator = _ => null;

		string actual = JsonConvert.SerializeObject(definition);

		Assert.That(actual, Is.EqualTo(expected));
		Assert.That(actual, Does.Not.Contain(nameof(Command.Validator)));
	}
}
