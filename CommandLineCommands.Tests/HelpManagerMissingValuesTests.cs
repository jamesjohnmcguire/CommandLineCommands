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
/// Verifies help output for definitions with missing values.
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
