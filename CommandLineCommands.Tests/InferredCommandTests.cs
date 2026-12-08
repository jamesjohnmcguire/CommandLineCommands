/////////////////////////////////////////////////////////////////////////////
// <copyright file="InferredCommandTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using NUnit.Framework;

/// <summary>
/// Verifies commands an inference callback supplies without registering them.
/// </summary>
/// <remarks>
/// With no registered definition, the supplied command is its own definition.
/// </remarks>
internal sealed class InferredCommandTests
{
	/// <summary>
	/// Verifies the supplied command's own options can be used.
	/// </summary>
	[Test]
	public void ConstructorAcceptsOwnOption()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command supplied = new("archive", [timeout], 0, "Archive a file");
		string[] arguments = ["source.pst", "--timeout", "30"];
		string[] expectedParameters = ["source.pst"];

		CommandLineInstance parsed = new([], arguments, (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("archive"));
		Assert.That(parsed.Command.Options, Has.Count.EqualTo(1));
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));

		CommandOption option = parsed.Command.GetOption("t", "timeout");
		Assert.That(option.Parameter, Is.EqualTo("30"));
	}

	/// <summary>
	/// Verifies an option the arguments omit is not reported as present.
	/// </summary>
	[Test]
	public void ConstructorOmitsOptionNotGiven()
	{
		CommandOption verbose = new("v", "verbose");
		Command supplied = new("archive", [verbose], 0, "Archive a file");

		CommandLineInstance parsed =
			new([], ["source.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.DoesOptionExist("v", "verbose"), Is.False);
	}

	/// <summary>
	/// Verifies an option the supplied command lacks is reported.
	/// </summary>
	[Test]
	public void ConstructorReportsUnknownOption()
	{
		Command supplied = new("archive");
		string[] arguments = ["source.pst", "--unknown"];

		CommandLineInstance parsed = new([], arguments, (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Unknown option:--unknown."));
		Assert.That(parsed.Command.Name, Is.EqualTo("archive"));
	}

	/// <summary>
	/// Verifies the supplied command's required parameter count applies.
	/// </summary>
	[Test]
	public void ConstructorEnforcesParameterCount()
	{
		Command supplied = new("archive", [], 2, "Archive a file");

		CommandLineInstance parsed =
			new([], ["source.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Incorrect amount of parameters."));
	}

	/// <summary>
	/// Verifies values the callback prefills remain ahead of parsed values.
	/// </summary>
	[Test]
	public void ConstructorKeepsPrefilledParameters()
	{
		Command supplied = new("archive", [], ["prefilled.pst"]);
		string[] expectedParameters = ["prefilled.pst", "source.pst"];

		CommandLineInstance parsed =
			new([], ["source.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies the supplied command's own validator runs.
	/// </summary>
	[Test]
	public void ConstructorRunsOwnValidator()
	{
		Command supplied = new("archive");
		supplied.Validator = _ => "Rejected.";

		CommandLineInstance parsed =
			new([], ["source.pst"], (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo("Rejected."));
	}

	/// <summary>
	/// Verifies reusing a supplied command keeps parses separate.
	/// </summary>
	/// <remarks>
	/// One instance is returned twice, to expose state shared between parses.
	/// </remarks>
	[Test]
	public void ReusedCommandKeepsParsesSeparate()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command supplied = new("archive", [timeout], 0, "Archive a file");
		string[] firstParameters = ["first.pst"];
		string[] secondParameters = ["second.pst"];

		CommandLineInstance first = new(
			[], ["first.pst", "-t", "30"], (_, _) => supplied);
		CommandLineInstance second = new(
			[], ["second.pst", "-t", "60"], (_, _) => supplied);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(
				first.Command.Parameters,
				Is.EqualTo(firstParameters));
			Assert.That(
				second.Command.Parameters,
				Is.EqualTo(secondParameters));
			Assert.That(
				first.Command.GetOption("t", "timeout").Parameter,
				Is.EqualTo("30"));
			Assert.That(
				second.Command.GetOption("t", "timeout").Parameter,
				Is.EqualTo("60"));
			Assert.That(supplied.Parameters, Is.Empty);
			Assert.That(supplied.Options, Has.Count.EqualTo(1));
			Assert.That(timeout.Parameter, Is.Null);
		}
	}

	/// <summary>
	/// Verifies fixed-size lists on a supplied command can be used.
	/// </summary>
	[Test]
	public void ConstructorAcceptsFixedSizeLists()
	{
		CommandOption[] options = [new("v", "verbose")];
		string[] parameters = [];
		Command supplied = new("archive", options, parameters);
		string[] arguments = ["source.pst", "-v"];

		CommandLineInstance parsed = new([], arguments, (_, _) => supplied);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.DoesOptionExist("v", "verbose"), Is.True);
	}
}
