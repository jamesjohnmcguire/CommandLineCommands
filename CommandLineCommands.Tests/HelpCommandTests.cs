/////////////////////////////////////////////////////////////////////////////
// <copyright file="HelpCommandTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using NUnit.Framework;

/// <summary>
/// Verifies how help requests are parsed.
/// </summary>
internal sealed class HelpCommandTests
{
	/// <summary>
	/// Verifies help parses the same whether or not it is registered.
	/// </summary>
	/// <remarks>
	/// Comparing the two results keeps the test about registration, rather
	/// than about what any particular help request should return.
	/// </remarks>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	[TestCase("export", "--help")]
	[TestCase("export", "-h")]
	[TestCase("export", "-?")]
	[TestCase("export", "--HELP")]
	[TestCase("help", "--unknown")]
	[TestCase("HELP", "-x")]
	[TestCase("--help", "--unknown")]
	public void ConstructorMatchesRegisteredHelpWhenUnregistered(
		string first, string second)
	{
		string[] arguments = [first, second];
		Command helpDefinition = new("help");
		Command export = new("export");

		CommandLineInstance registered =
			new([helpDefinition, export], arguments);
		CommandLineInstance unregistered = new([export], arguments);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(
				unregistered.ValidArguments,
				Is.EqualTo(registered.ValidArguments));
			Assert.That(
				unregistered.ErrorMessage,
				Is.EqualTo(registered.ErrorMessage));
			Assert.That(unregistered.Command.Name, Is.EqualTo("help"));
		}
	}

	/// <summary>
	/// Verifies a help flag after a command is a valid help request.
	/// </summary>
	/// <param name="flag">The help flag.</param>
	[TestCase("--help")]
	[TestCase("-h")]
	[TestCase("-?")]
	[TestCase("--HELP")]
	public void ConstructorExposesHelpForFlagAfterCommand(string flag)
	{
		Command helpDefinition = new("help");
		Command export = new("export", [], 1, "Export a file");

		CommandLineInstance parsed =
			new([helpDefinition, export], ["export", flag]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.ErrorMessage, Is.Null);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

	/// <summary>
	/// Verifies options that help cannot parse do not reject a help request.
	/// </summary>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument.</param>
	/// <param name="third">The third argument.</param>
	[TestCase("help", "--unknown", "-x")]
	[TestCase("--help", "--unknown", "-x")]
	[TestCase("HELP", "-x", "-y")]
	[TestCase("export", "--unknown", "--help")]
	[TestCase("export", "--help", "--unknown")]
	public void ConstructorExposesHelpWithUnknownOptions(
		string first, string second, string third)
	{
		Command helpDefinition = new("help");
		Command export = new("export");
		string[] arguments = [first, second, third];

		CommandLineInstance parsed =
			new([helpDefinition, export], arguments);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
		Assert.That(parsed.Command.Options, Is.Empty);
	}

	/// <summary>
	/// Verifies a help option missing its value does not reject the request.
	/// </summary>
	[Test]
	public void ConstructorExposesHelpWithMissingOptionValue()
	{
		CommandOption topic = new("t", "topic", true);
		Command helpDefinition = new("help", [topic], 0, "Show help");

		CommandLineInstance parsed =
			new([helpDefinition], ["help", "--topic"]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Options, Is.Empty);
	}

	/// <summary>
	/// Verifies registered help options parse alongside unknown options.
	/// </summary>
	[Test]
	public void ConstructorKeepsHelpOptionBesideUnknownOption()
	{
		CommandOption all = new("a", "all");
		Command helpDefinition = new("help", [all], 0, "Show help");
		string[] arguments = ["help", "--unknown", "--all"];

		CommandLineInstance parsed = new([helpDefinition], arguments);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.DoesOptionExist("a", "all"), Is.True);
	}

	/// <summary>
	/// Verifies a topic given with a help request remains available.
	/// </summary>
	/// <param name="first">The help command or flag.</param>
	[TestCase("help")]
	[TestCase("--help")]
	public void ConstructorKeepsHelpTopic(string first)
	{
		string[] expectedParameters = ["export"];

		CommandLineInstance parsed =
			new([new Command("help")], [first, "--unknown", "export"]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(
			parsed.Command.Parameters,
			Is.EqualTo(expectedParameters));
	}

	/// <summary>
	/// Verifies a help flag after a command skips all validators.
	/// </summary>
	[Test]
	public void ConstructorSkipsValidatorsForFlagAfterCommand()
	{
		int calls = 0;
		CommandValidator validator = _ =>
		{
			calls++;
			return "Rejected.";
		};
		Command export = new("export");
		export.Validator = validator;

		CommandLineInstance parsed = new(
			[export], ["export", "--help"], null, validator);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(calls, Is.Zero);
	}

	/// <summary>
	/// Verifies help matching ignores case when the registered name differs.
	/// </summary>
	[Test]
	public void ConstructorSelectsHelpWhenRegisteredNameDiffersInCase()
	{
		Command helpDefinition = new("Help");

		CommandLineInstance parsed = new([helpDefinition], ["HELP", "-x"]);

		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

	/// <summary>
	/// Verifies a registered help command keeps its own options.
	/// </summary>
	[Test]
	public void ConstructorKeepsOptionsOfRegisteredHelp()
	{
		CommandOption all = new("a", "all");
		Command helpDefinition = new("help", [all], 0, "Show help");

		CommandLineInstance parsed = new([helpDefinition], ["help", "--all"]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.DoesOptionExist("a", "all"), Is.True);
	}
}
