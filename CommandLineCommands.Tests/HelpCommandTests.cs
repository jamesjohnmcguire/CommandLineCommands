/////////////////////////////////////////////////////////////////////////////
// <copyright file="HelpCommandTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// Verifies how help requests are parsed.
/// </summary>
internal sealed class HelpCommandTests
{
	/// <summary>
	/// Verifies help as a command is valid, registered or not.
	/// </summary>
	/// <param name="registerHelp">Whether to register a help command.</param>
	/// <param name="first">The first argument.</param>
	/// <param name="second">The second argument, if any.</param>
	[TestCase(true, "help", null)]
	[TestCase(false, "help", null)]
	[TestCase(true, "HELP", null)]
	[TestCase(false, "HELP", null)]
	[TestCase(true, "help", "export")]
	[TestCase(false, "help", "export")]
	[TestCase(true, "help", "help")]
	[TestCase(false, "help", "help")]
	[TestCase(true, "help", "-h")]
	[TestCase(false, "help", "-h")]
	[TestCase(true, "help", "--help")]
	[TestCase(false, "help", "--help")]
	public void ConstructorExposesHelpCommand(
		bool registerHelp, string first, string second)
	{
		CommandOption host = new("h", "host", true);
		Command export = new("export", [host], 1, "Export a file");
		List<Command> commands = [export];

		if (registerHelp == true)
		{
			Command helpDefinition = new("help");
			commands.Add(helpDefinition);
		}

		string[] arguments = [first];

		if (second != null)
		{
			arguments = [first, second];
		}

		CommandLineInstance parsed = new(commands, arguments);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.ErrorMessage, Is.Null);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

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
	/// Verifies a command's own option takes precedence over help detection.
	/// </summary>
	/// <param name="shortName">The option's short name.</param>
	/// <param name="longName">The option's long name.</param>
	/// <param name="argument">The argument naming the option.</param>
	[TestCase("h", "host", "-h")]
	[TestCase("H", "host", "-H")]
	[TestCase("?", "query", "-?")]
	[TestCase("x", "help", "--help")]
	public void ConstructorParsesCommandsOwnHelpOption(
		string shortName, string longName, string argument)
	{
		CommandOption option = new(shortName, longName, true);
		Command connect = new("connect", [option], 0, "Connect to a host");
		string[] arguments = ["connect", argument, "db1"];

		CommandLineInstance parsed = new([connect], arguments);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("connect"));

		CommandOption parsedOption =
			parsed.Command.GetOption(shortName, longName);
		Assert.That(parsedOption.Parameter, Is.EqualTo("db1"));
	}

	/// <summary>
	/// Verifies validators run when a help flag is the command's own option.
	/// </summary>
	[Test]
	public void ConstructorRunsValidatorForCommandsOwnHelpOption()
	{
		CommandOption host = new("h", "host", true);
		Command connect = new("connect", [host], 0, "Connect to a host");
		connect.Validator = _ => "Rejected.";

		CommandLineInstance parsed =
			new([connect], ["connect", "-h", "db1"]);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo("Rejected."));
	}

	/// <summary>
	/// Verifies a help flag the command does not own still requests help.
	/// </summary>
	/// <param name="argument">The help flag.</param>
	[TestCase("--help")]
	[TestCase("-?")]
	[TestCase("-H")]
	public void ConstructorExposesHelpForFlagBesideOwnOption(string argument)
	{
		CommandOption host = new("h", "host", true);
		Command connect = new("connect", [host], 0, "Connect to a host");
		string[] arguments = ["connect", "-h", "db1", argument];

		CommandLineInstance parsed = new([connect], arguments);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

	/// <summary>
	/// Verifies another command's option does not change help detection.
	/// </summary>
	[Test]
	public void ConstructorIgnoresHelpOptionOfOtherCommand()
	{
		CommandOption host = new("h", "host", true);
		Command connect = new("connect", [host], 0, "Connect to a host");
		Command export = new("export");

		CommandLineInstance parsed =
			new([connect, export], ["export", "-h"]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

	/// <summary>
	/// Verifies a help flag before any command still requests help.
	/// </summary>
	[Test]
	public void ConstructorExposesHelpForFlagBeforeCommand()
	{
		CommandOption host = new("h", "host", true);
		Command connect = new("connect", [host], 0, "Connect to a host");

		CommandLineInstance parsed = new([connect], ["-h", "connect"]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

	/// <summary>
	/// Verifies help detection does not run inference to find an owner.
	/// </summary>
	/// <remarks>
	/// Help requests bypass the application's callback, so an inferred
	/// command's own help option is not considered.
	/// </remarks>
	[Test]
	public void ConstructorExposesHelpWithoutInferringOwner()
	{
		CommandOption host = new("h", "host", true);
		Command connect = new("connect", [host], 0, "Connect to a host");
		int inferenceCalls = 0;

		// Count calls so the test can detect inference during help.
		InferCommand infer = (_, _) =>
		{
			inferenceCalls++;
			return connect;
		};
		string[] arguments = ["source.pst", "-h", "db1"];

		CommandLineInstance parsed = new([connect], arguments, infer);

		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
		Assert.That(inferenceCalls, Is.Zero);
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
