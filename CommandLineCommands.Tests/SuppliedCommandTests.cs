/////////////////////////////////////////////////////////////////////////////
// <copyright file="SuppliedCommandTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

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
