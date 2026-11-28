/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandLineArgumentsTests.cs"
// company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System.Collections.Generic;
using NUnit.Framework;

/// <summary>
/// Verifies inference through the obsolete command-line API.
/// </summary>
internal sealed class CommandLineArgumentsTests
{
	/// <summary>
	/// Verifies both legacy constructors forward the first token to inference.
	/// </summary>
	/// <param name="useCommandsSet">Whether to pass a command set.</param>
	/// <remarks>
	/// The first token differs from the registered command name, so parsing
	/// can succeed only when construction invokes the inference callback.
	/// </remarks>
	[TestCase(false)]
	[TestCase(true)]
	public void ConstructorsUseInferenceCallback(bool useCommandsSet)
	{
		Command import = new("import", [], 1, "Import a file");
		IList<Command> commands = [import];
		string[] arguments = ["sample.eml", "output"];

		string receivedArgument = null;
		InferCommand infer = (argument, _) =>
		{
			receivedArgument = argument;
			return import;
		};

#pragma warning disable CS0618 // Exercise the supported legacy API.
		CommandLineArguments parsed;

		if (useCommandsSet == true)
		{
			CommandsSet commandSet = new(commands);
			parsed = new CommandLineArguments(commandSet, arguments, infer);
		}
		else
		{
			parsed = new CommandLineArguments(commands, arguments, infer);
		}
#pragma warning restore CS0618

		Assert.That(receivedArgument, Is.EqualTo("sample.eml"));
		Assert.That(parsed.ValidArguments, Is.True, parsed.ErrorMessage);
		Assert.That(parsed.Command.Name, Is.EqualTo("import"));
		Assert.That(parsed.Command.Parameters, Does.Contain("output"));
	}
}
