/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandValidationTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System;
using System.Collections.Generic;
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
	/// <param name="useInference">Whether to infer the command.</param>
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

		string[] arguments = ["export", "--timeout", "30", "archive.pst"];
		InferCommand infer = null;
		if (useInference == true)
		{
			arguments = ["archive.pst", "--timeout", "30"];
			infer = (_, _) => definition;
		}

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
	/// Verifies a validator can replace the required parameter count check.
	/// </summary>
	/// <remarks>
	/// With a parameter count of zero, the built-in check always passes. This
	/// is the documented way to express a rule that a count cannot, such as
	/// needing either a path or an option.
	/// </remarks>
	/// <param name="argument">The argument after the command, if any.</param>
	/// <param name="expected">Whether the command is accepted.</param>
	[TestCase("archive.pst", true)]
	[TestCase("--all", true)]
	[TestCase(null, false)]
	public void ValidatorReplacesParameterCountCheck(
		string argument, bool expected)
	{
		const string errorMessage = "Give a path, or use --all.";
		CommandOption all = new("a", "all");
		Command definition = new("export", [all], 0, "Export files");
		definition.Validator = command =>
		{
			string error = null;
			bool hasAll = command.DoesOptionExist("a", "all");

			if (hasAll == false && command.Parameters.Count == 0)
			{
				error = errorMessage;
			}

			return error;
		};
		string[] arguments = ["export"];

		if (argument != null)
		{
			arguments = ["export", argument];
		}

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.EqualTo(expected));

		if (expected == false)
		{
			Assert.That(parsed.ErrorMessage, Is.EqualTo(errorMessage));
		}
	}

	/// <summary>
	/// Verifies the checks run in the documented order.
	/// </summary>
	/// <param name="argument">The argument after the command, if any.</param>
	/// <param name="expectedError">The error reported first.</param>
	/// <param name="expectedCalls">The validators that ran.</param>
	[TestCase("--unknown", "Unknown option:--unknown.", "")]
	[TestCase(null, "Incorrect amount of parameters.", "")]
	[TestCase("archive.pst", "Rejected by command.", "command")]
	public void ConstructorRunsChecksInDocumentedOrder(
		string argument, string expectedError, string expectedCalls)
	{
		List<string> calls = [];
		Command definition = new("export", [], 1, "Export a file");
		definition.Validator = _ =>
		{
			calls.Add("command");
			return "Rejected by command.";
		};
		CommandValidator instanceValidator = _ =>
		{
			calls.Add("instance");
			return "Rejected by instance.";
		};
		string[] arguments = ["export"];

		if (argument != null)
		{
			arguments = ["export", argument];
		}

		CommandLineInstance parsed = new(
			[definition], arguments, null, instanceValidator);

		Assert.That(parsed.ErrorMessage, Is.EqualTo(expectedError));
		Assert.That(string.Join(",", calls), Is.EqualTo(expectedCalls));
	}

	/// <summary>
	/// Verifies an exception from a validator propagates from the constructor.
	/// </summary>
	[Test]
	public void ConstructorPropagatesValidatorException()
	{
		Command definition = new("export");
		definition.Validator = _ => throw new InvalidOperationException("Failed.");

		Assert.That(
			() => new CommandLineInstance([definition], ["export"]),
			Throws.InvalidOperationException);
	}

	/// <summary>
	/// Verifies a blank result rejects the command, with a usable message.
	/// </summary>
	/// <remarks>
	/// Only null accepts a command, so a validator returning a blank message
	/// by mistake cannot let an invalid command through.
	/// </remarks>
	/// <param name="blank">The blank validator result.</param>
	[TestCase("")]
	[TestCase(" ")]
	[TestCase("\t")]
	public void ConstructorReportsBlankValidationError(string blank)
	{
		Command definition = new("export");
		definition.Validator = _ => blank;

		CommandLineInstance parsed = new([definition], ["export"]);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Command validation failed."));
		Assert.That(parsed.Command.Name, Is.EqualTo("export"));
	}

	/// <summary>
	/// Verifies a blank instance validator result is also given a message.
	/// </summary>
	[Test]
	public void ConstructorReportsBlankInstanceValidationError()
	{
		Command definition = new("export");

		CommandLineInstance parsed = new(
			[definition], ["export"], null, _ => string.Empty);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Command validation failed."));
	}

	/// <summary>
	/// Verifies a blank command result stops the instance validator running.
	/// </summary>
	[Test]
	public void ConstructorSkipsInstanceValidatorAfterBlankResult()
	{
		Command definition = new("export");
		definition.Validator = _ => string.Empty;
		int instanceCalls = 0;
		CommandValidator instanceValidator = _ =>
		{
			instanceCalls++;
			return null;
		};

		CommandLineInstance parsed = new(
			[definition], ["export"], null, instanceValidator);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(instanceCalls, Is.Zero);
	}

	/// <summary>
	/// Verifies a validator's own message is reported exactly as returned.
	/// </summary>
	[Test]
	public void ConstructorKeepsValidationMessageUnchanged()
	{
		const string errorMessage = "  Timeout must be an integer.  ";
		Command definition = new("export");
		definition.Validator = _ => errorMessage;

		CommandLineInstance parsed = new([definition], ["export"]);

		Assert.That(parsed.ErrorMessage, Is.EqualTo(errorMessage));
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
