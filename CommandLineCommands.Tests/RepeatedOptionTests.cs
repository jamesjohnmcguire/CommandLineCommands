/////////////////////////////////////////////////////////////////////////////
// <copyright file="RepeatedOptionTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using NUnit.Framework;

/// <summary>
/// Verifies how an option given more than once is resolved.
/// </summary>
internal sealed class RepeatedOptionTests
{
	/// <summary>
	/// Verifies the last value wins, whichever form of the name is used.
	/// </summary>
	/// <param name="first">The first form of the option.</param>
	/// <param name="second">The second form of the option.</param>
	[TestCase("-t", "-t")]
	[TestCase("--timeout", "--timeout")]
	[TestCase("-t", "--timeout")]
	[TestCase("--timeout", "-t")]
	public void GetOptionReturnsLastValue(string first, string second)
	{
		Command definition = CreateExport();
		string[] arguments = ["export", first, "10", second, "20"];

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);

		CommandOption option = parsed.Command.GetOption("t", "timeout");
		Assert.That(option.Parameter, Is.EqualTo("20"));
	}

	/// <summary>
	/// Verifies each occurrence remains available with its own value.
	/// </summary>
	[Test]
	public void OptionsKeepEveryOccurrence()
	{
		Command definition = CreateExport();
		string[] arguments = ["export", "-t", "10", "-t", "20"];

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.Command.Options, Has.Count.EqualTo(2));
		Assert.That(parsed.Command.Options[0].Parameter, Is.EqualTo("10"));
		Assert.That(parsed.Command.Options[1].Parameter, Is.EqualTo("20"));
	}

	/// <summary>
	/// Verifies a validator resolves a repeated option to its last value.
	/// </summary>
	/// <param name="first">The first value.</param>
	/// <param name="second">The second value.</param>
	/// <param name="expected">Whether the command is accepted.</param>
	[TestCase("abc", "20", true)]
	[TestCase("20", "abc", false)]
	public void ValidatorSeesLastValue(
		string first, string second, bool expected)
	{
		Command definition = CreateExport();
		definition.Validator = command =>
		{
			string value = command.GetOption("t", "timeout").Parameter;
			string error = null;

			if (int.TryParse(value, out _) == false)
			{
				error = "The timeout must be an integer.";
			}

			return error;
		};
		string[] arguments = ["export", "-t", first, "-t", second];

		CommandLineInstance parsed = new([definition], arguments);

		Assert.That(parsed.ValidArguments, Is.EqualTo(expected));
	}

	/// <summary>
	/// Verifies other options do not affect which occurrence is found.
	/// </summary>
	[Test]
	public void GetOptionIgnoresOtherOptions()
	{
		Command definition = CreateExport();
		string[] arguments = ["export", "-t", "10", "-v", "-t", "20", "-v"];

		CommandLineInstance parsed = new([definition], arguments);

		CommandOption timeout = parsed.Command.GetOption("t", "timeout");
		CommandOption verbose = parsed.Command.GetOption("v", "verbose");

		Assert.That(timeout.Parameter, Is.EqualTo("20"));
		Assert.That(verbose.LongName, Is.EqualTo("verbose"));
		Assert.That(parsed.Command.DoesOptionExist("v", "verbose"), Is.True);
	}

	private static Command CreateExport()
	{
		CommandOption timeout = new("t", "timeout", true);
		CommandOption verbose = new("v", "verbose");
		Command definition = new(
			"export", [timeout, verbose], 0, "Export a file");

		return definition;
	}
}
