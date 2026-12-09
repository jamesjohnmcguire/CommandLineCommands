/////////////////////////////////////////////////////////////////////////////
// <copyright file="HelpManagerMissingValuesTests.cs"
// company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System;
using NUnit.Framework;

/// <summary>
/// Verifies help output for definitions with missing or unusual values.
/// </summary>
internal sealed class HelpManagerMissingValuesTests
{
	/// <summary>
	/// Verifies a missing description keeps the option column aligned.
	/// </summary>
	[Test]
	public void HelpTextAlignsOptionWithoutDescription()
	{
		Command described = new("first", [], 0, "A described command");
		CommandOption alpha = new("a", "alpha");
		Command undescribed = new("second", [alpha], 0, null);
		HelpManager help = new("Title", [described, undescribed]);

		string helpText = help.HelpText;

		string header = GetLine(helpText, "Command");
		string line = GetLine(helpText, "second");
		Assert.That(
			line.IndexOf("-a, --alpha", StringComparison.Ordinal),
			Is.EqualTo(header.IndexOf("Options", StringComparison.Ordinal)));
	}

	/// <summary>
	/// Verifies a command from the constructor without a description.
	/// </summary>
	[Test]
	public void HelpTextDescribesCommandFromListsConstructor()
	{
		Command described = new("first", [], 0, "A described command");
		CommandOption alpha = new("a", "alpha");
		Command undescribed = new("second", [alpha], ["source"]);
		HelpManager help = new("Title", [described, undescribed]);

		string helpText = help.HelpText;

		string header = GetLine(helpText, "Command");
		string line = GetLine(helpText, "second");
		Assert.That(
			line.IndexOf("<source>", StringComparison.Ordinal),
			Is.EqualTo(header.IndexOf("Parameters", StringComparison.Ordinal)));
	}

	/// <summary>
	/// Verifies JSON definitions may omit a description.
	/// </summary>
	[Test]
	public void GetHelpSucceedsForJsonWithoutDescription()
	{
		const string json =
			"[{\"command\":\"first\",\"description\":\"Described\"}," +
			"{\"command\":\"second\",\"options\":[{\"shortName\":\"a\"," +
			"\"longName\":\"alpha\"}]}]";
		CommandsSet commands = new(json);

		string helpText = commands.GetHelp("Title");

		Assert.That(helpText, Does.Contain("--alpha"));
	}

	/// <summary>
	/// Verifies a command with no description, options or parameters.
	/// </summary>
	[Test]
	public void HelpTextListsCommandWithOnlyName()
	{
		Command described = new("first", [], 0, "A described command");
		Command bare = new("second");
		HelpManager help = new("Title", [described, bare]);

		string helpText = help.HelpText;

		Assert.That(GetLine(helpText, "second"), Is.Not.Null);
	}

	/// <summary>
	/// Verifies an option with only a short name shows only that name.
	/// </summary>
	/// <param name="longName">The missing long name.</param>
	[TestCase((string)null)]
	[TestCase("")]
	public void HelpTextShowsOptionWithOnlyShortName(string longName)
	{
		CommandOption option = new("v", longName);
		Command command = new("first", [option], 0, "A command");
		HelpManager help = new("Title", [command]);

		string line = GetLine(help.HelpText, "first");

		Assert.That(line, Does.EndWith(" -v"));
	}

	/// <summary>
	/// Verifies an option with only a long name shows only that name.
	/// </summary>
	/// <param name="shortName">The missing short name.</param>
	[TestCase((string)null)]
	[TestCase("")]
	public void HelpTextShowsOptionWithOnlyLongName(string shortName)
	{
		CommandOption option = new(shortName, "alpha");
		Command command = new("first", [option], 0, "A command");
		HelpManager help = new("Title", [command]);

		string line = GetLine(help.HelpText, "first");

		Assert.That(line, Does.EndWith(" --alpha"));
		Assert.That(line, Does.Not.Contain("-,"));
	}

	/// <summary>
	/// Verifies a value placeholder follows an option with only a short name.
	/// </summary>
	[Test]
	public void HelpTextShowsValueForOptionWithOnlyShortName()
	{
		CommandOption option = new("e", null, true);
		Command command = new("first", [option], 0, "A command");
		HelpManager help = new("Title", [command]);

		string line = GetLine(help.HelpText, "first");

		Assert.That(line, Does.EndWith(" -e <option>"));
	}

	/// <summary>
	/// Verifies an option with no names does not stop help being produced.
	/// </summary>
	[Test]
	public void HelpTextSucceedsForOptionWithNoNames()
	{
		CommandOption option = new(null, null);
		Command command = new("first", [option], 0, "A command");
		HelpManager help = new("Title", [command]);

		Assert.That(GetLine(help.HelpText, "first"), Is.Not.Null);
	}

	/// <summary>
	/// Verifies options keep parameters aligned, whatever their width.
	/// </summary>
	/// <remarks>
	/// The short option is narrower than the column's header, and the long
	/// short name is wider than the usual single character.
	/// </remarks>
	/// <param name="shortName">The option's short name.</param>
	/// <param name="longName">The option's long name.</param>
	[TestCase("v", null)]
	[TestCase(null, "x")]
	[TestCase("abcdef", "x")]
	public void HelpTextAlignsParameterAfterOption(
		string shortName, string longName)
	{
		CommandOption option = new(shortName, longName);
		Command command = new("first", [option], ["source"]);
		HelpManager help = new("Title", [command]);

		string helpText = help.HelpText;

		string header = GetLine(helpText, "Command");
		string line = GetLine(helpText, "first");
		Assert.That(
			line.IndexOf("<source>", StringComparison.Ordinal),
			Is.EqualTo(header.IndexOf("Parameters", StringComparison.Ordinal)));
	}

	/// <summary>
	/// Verifies an option with only a short name can also be parsed.
	/// </summary>
	[Test]
	public void ConstructorParsesOptionWithOnlyShortName()
	{
		CommandOption option = new("v", null);
		Command definition = new("first", [option], 0, "A command");

		CommandLineInstance parsed = new([definition], ["first", "-v"]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.DoesOptionExist("v", null), Is.True);
	}

	/// <summary>
	/// Verifies a definition without a name is shown with a blank name.
	/// </summary>
	/// <remarks>
	/// Showing the entry, rather than skipping it, keeps a broken definition
	/// visible to whoever is reading the help.
	/// </remarks>
	[Test]
	public void GetHelpShowsBlankNameForJsonWithoutCommand()
	{
		const string json =
			"[{\"description\":\"Nameless\",\"options\":[{\"shortName\":\"a\"," +
			"\"longName\":\"alpha\"}]}," +
			"{\"command\":\"first\",\"description\":\"Named command\"}]";
		CommandsSet commands = new(json);

		string helpText = commands.GetHelp("Title");

		string header = GetLine(helpText, "Command");
		string line = GetLineContaining(helpText, "Nameless");
		Assert.That(line, Does.StartWith(" "));
		Assert.That(
			line.IndexOf("Nameless", StringComparison.Ordinal),
			Is.EqualTo(header.IndexOf("Description", StringComparison.Ordinal)));
		Assert.That(
			line.IndexOf("-a, --alpha", StringComparison.Ordinal),
			Is.EqualTo(header.IndexOf("Options", StringComparison.Ordinal)));
		Assert.That(GetLine(helpText, "first"), Is.Not.Null);
	}

	/// <summary>
	/// Verifies help is produced when the only definition has no name.
	/// </summary>
	[Test]
	public void HelpTextSucceedsForOnlyDefinitionWithoutName()
	{
		Command command = new("first");
		command.Name = null;
		HelpManager help = new("Title", [command]);

		Assert.That(help.HelpText, Does.Contain("Command"));
	}

	/// <summary>
	/// Verifies a definition without a name does not affect parsing others.
	/// </summary>
	/// <param name="argument">The command name.</param>
	/// <param name="expected">Whether the command is found.</param>
	[TestCase("first", true)]
	[TestCase("missing", false)]
	public void ConstructorIgnoresDefinitionWithoutName(
		string argument, bool expected)
	{
		const string json =
			"[{\"description\":\"Nameless\"},{\"command\":\"first\"}]";
		CommandsSet commands = new(json);

		CommandLineInstance parsed = new(commands, [argument]);

		Assert.That(parsed.ValidArguments, Is.EqualTo(expected));
	}

	private static string GetLineContaining(string text, string value)
	{
		string[] lines = text.Split(
			[Environment.NewLine], StringSplitOptions.None);
		string found = null;

		foreach (string line in lines)
		{
			if (line.Contains(value, StringComparison.Ordinal))
			{
				found = line;
				break;
			}
		}

		return found;
	}

	private static string GetLine(string text, string start)
	{
		string[] lines = text.Split(
			[Environment.NewLine], StringSplitOptions.None);
		string found = null;

		foreach (string line in lines)
		{
			if (line.StartsWith(start, StringComparison.Ordinal))
			{
				found = line;
				break;
			}
		}

		return found;
	}
}
