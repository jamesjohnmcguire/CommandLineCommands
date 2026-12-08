/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandListsTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// Verifies a command's option and parameter lists are never null.
/// </summary>
internal sealed class CommandListsTests
{
	/// <summary>
	/// Verifies constructors replace null lists with empty ones.
	/// </summary>
	[Test]
	public void ConstructorsReplaceNullLists()
	{
		Command withLists = new("first", null, null);
		Command withCount = new("second", null, 1, "Second command");

		using (Assert.EnterMultipleScope())
		{
			Assert.That(withLists.Options, Is.Empty);
			Assert.That(withLists.Parameters, Is.Empty);
			Assert.That(withCount.Options, Is.Empty);
		}
	}

	/// <summary>
	/// Verifies constructors keep the lists supplied by the caller.
	/// </summary>
	[Test]
	public void ConstructorsKeepSuppliedLists()
	{
		List<CommandOption> options = [];
		List<string> parameters = [];

		Command command = new("first", options, parameters);

		using (Assert.EnterMultipleScope())
		{
			Assert.That(command.Options, Is.SameAs(options));
			Assert.That(command.Parameters, Is.SameAs(parameters));
		}
	}

	/// <summary>
	/// Verifies property setters replace null lists with empty ones.
	/// </summary>
	[Test]
	public void PropertiesReplaceNullLists()
	{
		Command command = new("first");

		command.Options = null;
		command.Parameters = null;

		using (Assert.EnterMultipleScope())
		{
			Assert.That(command.Options, Is.Empty);
			Assert.That(command.Parameters, Is.Empty);
		}
	}

	/// <summary>
	/// Verifies lookups on a command created without options find nothing.
	/// </summary>
	[Test]
	public void LookupsFindNothingWithoutOptions()
	{
		Command command = new("first", null, 0, "First command");

		CommandOption option = command.GetOption("a", "alpha");
		bool exists = command.DoesOptionExist("a", "alpha");

		using (Assert.EnterMultipleScope())
		{
			Assert.That(option, Is.Null);
			Assert.That(exists, Is.False);
		}
	}

	/// <summary>
	/// Verifies a mistyped option is reported on a command without options.
	/// </summary>
	[Test]
	public void ConstructorReportsOptionForCommandWithoutOptions()
	{
		Command definition = new("add", null, 1, "Add a file");
		string[] arguments = ["add", "--unknown", "file.pst"];

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Unknown option:--unknown."));
	}

	/// <summary>
	/// Verifies null lists in JSON definitions behave as empty lists.
	/// </summary>
	[Test]
	public void ConstructorReportsOptionForNullJsonLists()
	{
		const string json =
			"[{\"command\":\"add\",\"options\":null,\"parameters\":null}]";
		CommandsSet commands = new(json);

		CommandLineInstance parsed = new(commands, ["add", "--unknown"]);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Unknown option:--unknown."));
	}

	/// <summary>
	/// Verifies help can describe a command created with null parameters.
	/// </summary>
	[Test]
	public void HelpDescribesCommandWithNullParameters()
	{
		CommandOption alpha = new("a", "alpha");
		Command command = new("first", [alpha], null);
		HelpManager help = new("Title", [command]);

		string helpText = help.HelpText;

		Assert.That(helpText, Does.Contain("--alpha"));
	}
}
