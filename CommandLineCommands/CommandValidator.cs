/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandValidator.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

#nullable enable

namespace DigitalZenWorks.CommandLine.Commands;

/// <summary>
/// Validates the parsed arguments for a command.
/// </summary>
/// <param name="command">The command with its parsed options and values.</param>
/// <returns>Null to accept the command, or an error message to reject it. A
/// blank message also rejects it, and is reported as a generic message.</returns>
/// <remarks>
/// <para>
/// Checks run in this order, and the first failure ends the process:
/// </para>
/// <list type="number">
/// <item><description>The built-in parsing checks: that there are arguments,
/// that the command is known, and that each option is known and has any
/// value it requires.</description></item>
/// <item><description>The required parameter count.</description></item>
/// <item><description>The command's validator: that of the registered
/// definition or, if it has none, that of the command supplied by an
/// inference callback.</description></item>
/// <item><description>The validator supplied to
/// <see cref="CommandLineInstance"/>.</description></item>
/// </list>
/// <para>
/// A validator only needs to check what the built-in checks do not. To replace
/// the required parameter count check, set
/// <see cref="Command.ParameterCount"/> to zero and check the parameters in the
/// validator. Validators do not run for help requests.
/// </para>
/// </remarks>
public delegate string? CommandValidator(Command command);
