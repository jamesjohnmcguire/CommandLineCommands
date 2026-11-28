/////////////////////////////////////////////////////////////////////////////
// <copyright file="InstanceValidationTests.cs"
// company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// Verifies the validation callback supplied to a command-line instance.
/// </summary>
internal sealed class InstanceValidationTests
{
	/// <summary>
	/// Verifies the instance validator receives the parsed invocation.
	/// </summary>
	/// <param name="reject">Whether the instance validator rejects it.</param>
	[TestCase(false)]
	[TestCase(true)]
	public void ConstructorRunsValidatorsInOrder(bool reject)
	{
		string expectedError = null;
		if (reject == true)
		{
			expectedError = "Timeout must be an integer.";
		}

		Command definition = new("export", [], 1, "Export a file");
		List<string> calls = [];
		Command validatedCommand = null;
		definition.Validator = _ =>
		{
			calls.Add("command");
			return null;
		};
		CommandValidator validator = command =>
		{
			calls.Add("instance");
			validatedCommand = command;
			return expectedError;
		};

		CommandLineInstance parsed = new(
			[definition], ["export", "archive.pst"], null, validator);

		string[] expectedCalls = ["command", "instance"];
		string[] expectedParameters = ["archive.pst"];
		bool expectedValidity = expectedError == null;
		Assert.That(calls, Is.EqualTo(expectedCalls));
		Assert.That(parsed.ValidArguments, Is.EqualTo(expectedValidity));
		Assert.That(parsed.ErrorMessage, Is.EqualTo(expectedError));
		Assert.That(validatedCommand, Is.SameAs(parsed.Command));
		Assert.That(
			validatedCommand.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies that help and earlier errors bypass instance validation.
	/// </summary>
	/// <param name="argument">The command or help switch.</param>
	/// <param name="requiredParameters">The required parameter count.</param>
	/// <param name="expectedError">The previous validation error, if any.</param>
	[TestCase("--help", 0, null)]
	[TestCase("export", 1, "Incorrect amount of parameters.")]
	[TestCase("export", 0, "Command validation failed.")]
	public void ConstructorSkipsInstanceValidation(
		string argument, int requiredParameters, string expectedError)
	{
		Command definition = new("export", [], requiredParameters, "Export");
		definition.Validator = _ => "Command validation failed.";
		CommandsSet commands = new([definition]);
		int calls = 0;
		CommandValidator validator = _ =>
		{
			calls++;
			return "Instance validation failed.";
		};

		CommandLineInstance parsed = new(
			commands, [argument], null, validator);

		bool expectedValidity = expectedError == null;
		Assert.That(parsed.ValidArguments, Is.EqualTo(expectedValidity));
		Assert.That(parsed.ErrorMessage, Is.EqualTo(expectedError));
		Assert.That(calls, Is.Zero);
	}
}
