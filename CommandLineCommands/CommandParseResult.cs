/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandParseResult.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

#nullable enable

namespace DigitalZenWorks.CommandLine.Commands;

/// <summary>
/// Represents the outcome of parsing one command-line invocation.
/// </summary>
internal sealed class CommandParseResult
{
	private CommandParseResult(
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
	/// Gets the parser diagnostic, if available.
	/// </summary>
	/// <value>The diagnostic message, or null if there is none.</value>
	internal string? ErrorMessage { get; }

	/// <summary>
	/// Gets a value indicating whether parsing succeeded.
	/// </summary>
	/// <value>True if parsing succeeded, otherwise false.</value>
	internal bool IsValid { get; }

	/// <summary>
	/// Creates a failed parse result.
	/// </summary>
	/// <param name="command">The command selected before the failure.</param>
	/// <param name="errorMessage">The parser diagnostic, if available.</param>
	/// <returns>The failed parse result.</returns>
	internal static CommandParseResult Failure(
		Command? command, string? errorMessage)
	{
		return new CommandParseResult(command, false, errorMessage);
	}

	/// <summary>
	/// Creates a successful parse result.
	/// </summary>
	/// <param name="command">The parsed command.</param>
	/// <returns>The successful parse result.</returns>
	internal static CommandParseResult Success(Command command)
	{
		return new CommandParseResult(command, true, null);
	}
}
