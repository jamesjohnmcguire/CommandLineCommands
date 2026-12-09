/////////////////////////////////////////////////////////////////////////////
// <copyright file="TimeoutValidationTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System.Globalization;
using NUnit.Framework;

/// <summary>
/// Verifies a real validator, modelled on the Email.ToolKit timeout option.
/// </summary>
/// <remarks>
/// That application adds an optional timeout to every command except help, so
/// the rule belongs in the validator supplied to the instance.
/// </remarks>
internal sealed class TimeoutValidationTests
{
	private const string TimeoutError =
		"The --timeout (-t) value must be an integer between 0 and 2147483 " +
		"seconds.";

	/// <summary>
	/// Verifies values within the range are accepted.
	/// </summary>
	/// <param name="value">The timeout value.</param>
	[TestCase("0")]
	[TestCase("30")]
	[TestCase("2147483")]
	public void ConstructorAcceptsTimeout(string value)
	{
		CommandLineInstance parsed = Parse("export", "--timeout", value);

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);

		CommandOption option = parsed.Command.GetOption("t", "timeout");
		Assert.That(option.Parameter, Is.EqualTo(value));
	}

	/// <summary>
	/// Verifies the timeout is optional.
	/// </summary>
	[Test]
	public void ConstructorAcceptsCommandWithoutTimeout()
	{
		CommandLineInstance parsed = Parse("export");

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
	}

	/// <summary>
	/// Verifies values the rule does not allow are rejected with its message.
	/// </summary>
	/// <param name="value">The timeout value.</param>
	[TestCase("abc")]
	[TestCase("1.5")]
	[TestCase("2147484")]
	[TestCase("99999999999")]
	public void ConstructorRejectsTimeout(string value)
	{
		CommandLineInstance parsed = Parse("export", "-t", value);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo(TimeoutError));
		Assert.That(parsed.Command.Name, Is.EqualTo("export"));
	}

	/// <summary>
	/// Verifies a negative value never reaches the validator.
	/// </summary>
	/// <remarks>
	/// The parser treats any value starting with a dash as an option, so it
	/// reports the failure first. This records current behavior, and the
	/// validator's own check for negative values cannot be reached.
	/// </remarks>
	[Test]
	public void ConstructorReportsNegativeTimeoutBeforeValidator()
	{
		CommandLineInstance parsed = Parse("export", "--timeout", "-1");

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(
			parsed.ErrorMessage,
			Is.EqualTo("Option --timeout requires a value."));
	}

	/// <summary>
	/// Verifies the last occurrence of a repeated timeout is the one checked.
	/// </summary>
	[Test]
	public void ConstructorChecksLastTimeout()
	{
		CommandLineInstance parsed = Parse("export", "-t", "abc", "-t", "30");

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
	}

	/// <summary>
	/// Verifies a request for help is not rejected over an invalid timeout.
	/// </summary>
	[Test]
	public void ConstructorSkipsTimeoutForHelp()
	{
		CommandLineInstance parsed = Parse("export", "-t", "abc", "--help");

		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("help"));
	}

	/// <summary>
	/// Verifies the rule also applies to an inferred command.
	/// </summary>
	[Test]
	public void ConstructorChecksTimeoutOnInferredCommand()
	{
		CommandOption timeout = new("t", "timeout", true);
		Command export = new("export", [timeout], 1, "Export a file");
		string[] arguments = ["source.pst", "-t", "abc"];

		CommandLineInstance parsed = new(
			[export], arguments, (_, commands) => commands[0], ValidateTimeout);

		Assert.That(parsed.ValidArguments, Is.False);
		Assert.That(parsed.ErrorMessage, Is.EqualTo(TimeoutError));
	}

	private static CommandLineInstance Parse(params string[] arguments)
	{
		CommandOption timeout = new("t", "timeout", true);
		Command export = new("export", [timeout], 0, "Export a file");

		CommandLineInstance parsed =
			new([export], arguments, null, ValidateTimeout);

		return parsed;
	}

	private static string ValidateTimeout(Command command)
	{
		string error = null;
		CommandOption option = command.GetOption("t", "timeout");

		if (option != null)
		{
			int maximumSeconds = int.MaxValue / 1000;

			bool valid = int.TryParse(
				option.Parameter,
				NumberStyles.Integer,
				CultureInfo.InvariantCulture,
				out int seconds);

			if (valid == false || seconds < 0 || seconds > maximumSeconds)
			{
				error = TimeoutError;
			}
		}

		return error;
	}
}
