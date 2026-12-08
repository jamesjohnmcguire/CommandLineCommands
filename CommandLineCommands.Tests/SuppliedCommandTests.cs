/////////////////////////////////////////////////////////////////////////////
// <copyright file="SuppliedCommandTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System.Collections.Generic;
using System.Collections.ObjectModel;
using NUnit.Framework;

/// <summary>
/// Verifies commands an inference callback supplies for a registered name.
/// </summary>
internal sealed class SuppliedCommandTests
{
	/// <summary>
	/// Verifies the definition's required parameter count applies.
	/// </summary>
	[Test]
	public void ConstructorEnforcesDefinitionParameterCount()
	{
		Command definition = new("export", [], 2, "Export a file");
		Command supplied = new("export");

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Incorrect amount of parameters."));
	}

	/// <summary>
	/// Verifies a supplied command meeting the requirement is accepted as is.
	/// </summary>
	[Test]
	public void ConstructorAcceptsSufficientParameters()
	{
		Command definition = new("export", [], 2, "Export a file");
		Command supplied = new("export");
		string[] arguments = ["first.pst", "second.pst"];

		CommandLineInstance parsed =
			new([definition], arguments, (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command, Is.SameAs(supplied));
	}

	/// <summary>
	/// Verifies a supplied command can require more than the definition.
	/// </summary>
	[Test]
	public void ConstructorEnforcesStricterSuppliedCount()
	{
		Command definition = new("export");
		Command supplied = new("export", [], 2, "Export a file");

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Incorrect amount of parameters."));
	}

	/// <summary>
	/// Verifies values the callback prefills count toward the requirement.
	/// </summary>
	[Test]
	public void ConstructorCountsPrefilledParameters()
	{
		Command definition = new("export", [], 2, "Export a file");
		Command supplied = new("export", [], ["prefilled.pst"]);
		string[] expectedParameters = ["prefilled.pst", "first.pst"];

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies the supplied validator runs if the definition has none.
	/// </summary>
	[Test]
	public void ConstructorRunsSuppliedValidator()
	{
		Command definition = new("export");
		Command supplied = new("export");
		Command validatedCommand = null;
		supplied.Validator = command =>
		{
			validatedCommand = command;
			return "Supplied rejected.";
		};

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo("Supplied rejected."));
		Assert.That(validatedCommand, Is.SameAs(supplied));
		Assert.That(parsed.Command, Is.SameAs(supplied));
	}

	/// <summary>
	/// Verifies the definition's validator takes precedence over the supplied.
	/// </summary>
	[Test]
	public void ConstructorPrefersDefinitionValidator()
	{
		Command definition = new("export");
		definition.Validator = _ => "Definition rejected.";
		Command supplied = new("export");
		int suppliedCalls = 0;
		supplied.Validator = _ =>
		{
			suppliedCalls++;
			return "Supplied rejected.";
		};

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(parsed.ErrorMessage, Is.EqualTo("Definition rejected."));
		Assert.That(suppliedCalls, Is.Zero);
	}

	/// <summary>
	/// Verifies the instance validator runs after the supplied validator.
	/// </summary>
	/// <param name="reject">Whether the supplied validator rejects.</param>
	[TestCase(false)]
	[TestCase(true)]
	public void ConstructorRunsInstanceValidatorAfterSupplied(bool reject)
	{
		List<string> calls = [];
		Command definition = new("export");
		Command supplied = new("export");
		supplied.Validator = _ =>
		{
			calls.Add("supplied");

			string error = null;

			if (reject == true)
			{
				error = "Supplied rejected.";
			}

			return error;
		};
		CommandValidator instanceValidator = _ =>
		{
			calls.Add("instance");
			return null;
		};
		string[] expectedCalls = ["supplied", "instance"];

		if (reject == true)
		{
			expectedCalls = ["supplied"];
		}

		CommandLineInstance parsed = new(
			[definition],
			["first.pst"],
			(_, _) => supplied,
			instanceValidator);

		Assert.That(calls, Is.EqualTo(expectedCalls));
		Assert.That(parsed.ValidArguments, Is.EqualTo(reject == false));
	}

	/// <summary>
	/// Verifies a supplied validator is skipped after a built-in failure.
	/// </summary>
	[Test]
	public void ConstructorSkipsSuppliedValidatorAfterBuiltInFailure()
	{
		Command definition = new("export", [], 2, "Export a file");
		Command supplied = new("export");
		int suppliedCalls = 0;
		supplied.Validator = _ =>
		{
			suppliedCalls++;
			return null;
		};

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Incorrect amount of parameters."));
		Assert.That(suppliedCalls, Is.Zero);
	}

	/// <summary>
	/// Verifies fixed-size lists are replaced, leaving the originals intact.
	/// </summary>
	[Test]
	public void ConstructorAcceptsFixedSizeLists()
	{
		CommandOption verbose = new("v", "verbose");
		Command definition = new("export", [verbose], 0, "Export a file");
		CommandOption[] options = [];
		string[] parameters = ["prefilled.pst"];
		Command supplied = new("export", options, parameters);
		string[] arguments = ["first.pst", "-v"];
		string[] expectedParameters = ["prefilled.pst", "first.pst"];

		CommandLineInstance parsed =
			new([definition], arguments, (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command, Is.SameAs(supplied));
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));
		Assert.That(parsed.Command.DoesOptionExist("v", "verbose"), Is.True);
		Assert.That(options, Is.Empty);
		Assert.That(parameters, Has.Length.EqualTo(1));
	}

	/// <summary>
	/// Verifies read-only lists are replaced, leaving the originals intact.
	/// </summary>
	[Test]
	public void ConstructorAcceptsReadOnlyLists()
	{
		Command definition = new("export");
		List<string> values = [];
		ReadOnlyCollection<string> parameters = new(values);
		Command supplied = new("export", [], parameters);

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Parameters, Has.Count.EqualTo(1));
		Assert.That(values, Is.Empty);
	}

	/// <summary>
	/// Verifies writable lists on a supplied command are used directly.
	/// </summary>
	[Test]
	public void ConstructorKeepsWritableLists()
	{
		Command definition = new("export");
		List<CommandOption> options = [];
		List<string> parameters = [];
		Command supplied = new("export", options, parameters);

		CommandLineInstance parsed =
			new([definition], ["first.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(supplied.Options, Is.SameAs(options));
		Assert.That(supplied.Parameters, Is.SameAs(parameters));
		Assert.That(parameters, Has.Count.EqualTo(1));
	}

	/// <summary>
	/// Verifies reusing a supplied command accumulates parsed values.
	/// </summary>
	/// <remarks>
	/// This pins the documented contract: a supplied command for a registered
	/// name is modified, so callbacks return a new instance for each parse.
	/// </remarks>
	[Test]
	public void ReusedCommandAccumulatesValues()
	{
		Command definition = new("export");
		Command supplied = new("export");
		string[] expectedParameters = ["first.pst", "second.pst"];

		_ = new CommandLineInstance(
			[definition], ["first.pst"], (_, _) => supplied);
		CommandLineInstance second = new(
			[definition], ["second.pst"], (_, _) => supplied);

		Assert.That(
			second.Command.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies a registered help command's count does not reject help.
	/// </summary>
	/// <param name="argument">The help command or flag.</param>
	[TestCase("help")]
	[TestCase("--help")]
	public void ConstructorIgnoresRequiredCountForHelp(string argument)
	{
		Command definition = new("help", [], 1, "Show help");

		CommandLineInstance parsed = new([definition], [argument]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
	}
}
