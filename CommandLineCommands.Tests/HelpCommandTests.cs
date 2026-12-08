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
