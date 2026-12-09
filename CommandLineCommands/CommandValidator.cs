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
public delegate string? CommandValidator(Command command);
