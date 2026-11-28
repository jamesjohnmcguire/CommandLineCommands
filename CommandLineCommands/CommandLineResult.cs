/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandLineResult.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

#nullable enable

namespace DigitalZenWorks.CommandLine.Commands;

/// <summary>
/// Represents the outcome of one command-line invocation.
/// </summary>
internal sealed class CommandLineResult
{
	private CommandLineResult(
		Command? command, bool isValid, string? errorMessage)
	{
		Command = command;
		IsValid = isValid;
		ErrorMessage = errorMessage;
	}

	/// <summary>
	/// Gets the command, which may be partially parsed if parsing failed.
	/// </summary>
	/// <value>The command, or null if no command was selected.</value>
	internal Command? Command { get; }

	/// <summary>
	/// Gets the diagnostic, if available.
	/// </summary>
	/// <value>The diagnostic message, or null if there is none.</value>
	internal string? ErrorMessage { get; }

	/// <summary>
	/// Gets a value indicating whether the invocation succeeded.
	/// </summary>
	/// <value>True if the invocation succeeded, otherwise false.</value>
	internal bool IsValid { get; }

	/// <summary>
	/// Creates a failed invocation result.
	/// </summary>
	/// <param name="command">The command selected before the failure.</param>
	/// <param name="errorMessage">The diagnostic, if available.</param>
	/// <returns>The failed invocation result.</returns>
	internal static CommandLineResult Failure(
		Command? command, string? errorMessage)
	{
		return new CommandLineResult(command, false, errorMessage);
	}

	/// <summary>
	/// Creates a successful invocation result.
	/// </summary>
	/// <param name="command">The parsed command.</param>
	/// <returns>The successful invocation result.</returns>
	internal static CommandLineResult Success(Command command)
	{
		return new CommandLineResult(command, true, null);
	}
}
