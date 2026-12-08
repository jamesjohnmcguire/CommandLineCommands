/////////////////////////////////////////////////////////////////////////////
// <copyright file="EmptyCommandSetTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

/// <summary>
/// Verifies behavior when no command definitions are available.
/// </summary>
internal sealed class EmptyCommandSetTests
{
	/// <summary>
	/// Verifies a command set created without definitions has an empty list.
	/// </summary>
	[Test]
	public void ConstructorsProvideEmptyList()
	{
		IList<Command> noCommands = null;

		CommandsSet withoutArguments = new();
		CommandsSet withNullList = new(noCommands);
		CommandsSet withNullJson = new("null");

		using (Assert.EnterMultipleScope())
		{
			Assert.That(withoutArguments.Commands, Is.Empty);
			Assert.That(withNullList.Commands, Is.Empty);
			Assert.That(withNullJson.Commands, Is.Empty);
		}
	}

	/// <summary>
	/// Verifies a command set keeps the list supplied by the caller.
	/// </summary>
	[Test]
	public void ConstructorKeepsSuppliedList()
	{
		List<Command> commands = [];

		CommandsSet commandsSet = new(commands);

		Assert.That(commandsSet.Commands, Is.SameAs(commands));
	}

	/// <summary>
	/// Verifies definitions can be added to an initially empty command set.
	/// </summary>
	[Test]
	public void ConstructorFindsCommandAddedToEmptySet()
	{
		CommandsSet commands = new();
		Command definition = new("export");
		commands.Commands.Add(definition);

		CommandLineInstance parsed = new(commands, ["export"]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("export"));
	}

	/// <summary>
	/// Verifies loading a JSON null value provides an empty list.
	/// </summary>
	[Test]
	public void JsonFromFileProvidesEmptyListForNull()
	{
		string filePath = Path.GetTempFileName();

		try
		{
			File.WriteAllText(filePath, "null");
			CommandsSet commands = new();

			IList<Command> loaded = commands.JsonFromFile(filePath);

			Assert.That(loaded, Is.Empty);
			Assert.That(commands.Commands, Is.Empty);
		}
		finally
		{
			File.Delete(filePath);
		}
	}

	/// <summary>
	/// Verifies a command set without definitions reports an unknown command.
	/// </summary>
	[Test]
	public void ConstructorReportsUnknownCommandForEmptySet()
	{
		CommandsSet commands = new();

		CommandLineInstance parsed = new(commands, ["export"]);

		AssertUnknownCommand(parsed);
	}

	/// <summary>
	/// Verifies a null command list reports an unknown command.
	/// </summary>
	[Test]
	public void ConstructorReportsUnknownCommandForNullList()
	{
		IList<Command> commands = null;

		CommandLineInstance parsed = new(commands, ["export"]);

		AssertUnknownCommand(parsed);
	}

	/// <summary>
	/// Verifies a null command set reports an unknown command.
	/// </summary>
	[Test]
	public void ConstructorReportsUnknownCommandForNullSet()
	{
		CommandsSet commands = null;

		CommandLineInstance parsed = new(commands, ["export"]);

		AssertUnknownCommand(parsed);
	}

	/// <summary>
	/// Verifies help is still available without definitions.
	/// </summary>
	/// <param name="argument">The help command or switch.</param>
	[TestCase("help")]
	[TestCase("--help")]
	public void ConstructorExposesHelpForEmptySet(string argument)
	{
		CommandsSet commands = new();

		CommandLineInstance parsed = new(commands, [argument]);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

	/// <summary>
	/// Verifies help can be shown after parsing with a null command set.
	/// </summary>
	[Test]
	public void ShowHelpSucceedsForNullSet()
	{
		CommandsSet commands = null;
		CommandLineInstance parsed = new(commands, ["export"]);

		Assert.That(() => parsed.ShowHelp("Title"), Throws.Nothing);
	}

	/// <summary>
	/// Verifies an inference callback receives an empty list, instead of null.
	/// </summary>
	[Test]
	public void InferenceReceivesEmptyList()
	{
		IList<Command> received = null;
		CommandsSet commands = new();

		// Capture the list so the test can inspect what the callback receives.
		InferCommand infer = (_, definitions) =>
		{
			received = definitions;
			return null;
		};

		CommandLineInstance parsed = new(commands, ["export"], infer);

		Assert.That(received, Is.Empty);
		AssertUnknownCommand(parsed);
	}

	private static void AssertUnknownCommand(CommandLineInstance parsed)
	{
		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo("Unknown command."));
		Assert.That(parsed.Command, Is.Null);
	}
}
