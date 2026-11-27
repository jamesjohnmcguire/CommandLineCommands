/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandLineInstance.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

[assembly: System.CLSCompliant(true)]

namespace DigitalZenWorks.CommandLine.Commands;

using System.Collections.Generic;

/// <summary>
/// Delegate to infer a command.
/// </summary>
/// <param name="argument">The first argument to check upon.</param>
/// <param name="commands">The list of allowed commands.</param>
/// <returns>The inferred command, if any.</returns>
public delegate Command InferCommand(string argument, IList<Command> commands);

/// <summary>
/// Represents a set of command line arguments.
/// </summary>
public class CommandLineInstance
{
	private Command command;
	private CommandsSet commands;
	private string errorMessage;
	private InferCommand inferCommand;
	private bool useLog;
	private bool validArguments;

	/// <summary>
	/// Initializes a new instance of the
	/// <see cref="CommandLineInstance"/> class.
	/// </summary>
	/// <param name="commandsList">A list of valid commands.</param>
	/// <param name="arguments">The array of command line
	/// arguments.</param>
	public CommandLineInstance(IList<Command> commandsList, string[] arguments)
	{
		CommandsSet commands = new(commandsList);
		Initialize(commands, arguments);
	}

	/// <summary>
	/// Initializes a new instance of the
	/// <see cref="CommandLineInstance"/> class.
	/// </summary>
	/// <param name="commands">The set of valid commands.</param>
	/// <param name="arguments">The array of command line
	/// arguments.</param>
	public CommandLineInstance(CommandsSet commands, string[] arguments)
	{
		Initialize(commands, arguments);
	}

	/// <summary>
	/// Initializes a new instance of the
	/// <see cref="CommandLineInstance"/> class.
	/// </summary>
	/// <param name="commandsList">A list of valid commands.</param>
	/// <param name="arguments">The array of command line
	/// arguments.</param>
	/// <param name="inferCommand">The infer command delegate.</param>
	public CommandLineInstance(
		IList<Command> commandsList,
		string[] arguments,
		InferCommand inferCommand)
	{
		CommandsSet commands = new(commandsList);
		this.inferCommand = inferCommand;

		Initialize(commands, arguments);
	}

	/// <summary>
	/// Initializes a new instance of the
	/// <see cref="CommandLineInstance"/> class.
	/// </summary>
	/// <param name="commands">The set of valid commands.</param>
	/// <param name="arguments">The array of command line
	/// arguments.</param>
	/// <param name="inferCommand">The infer command delegate.</param>
	public CommandLineInstance(
		CommandsSet commands,
		string[] arguments,
		InferCommand inferCommand)
	{
		this.inferCommand = inferCommand;

		Initialize(commands, arguments);
	}

	/// <summary>
	/// Gets the active command.
	/// </summary>
	/// <value>The active command.</value>
	public Command Command
	{
		get { return command; }
	}

	/// <summary>
	/// Gets the error message, if any.
	/// </summary>
	/// <value>The error message, if any.</value>
	public string ErrorMessage
	{
		get { return errorMessage; }
	}

	/// <summary>
	/// Gets or sets the inferred command delegate.
	/// </summary>
	/// <value>The inferred command delegate.</value>
	public InferCommand InferCommand
	{
		get { return inferCommand; }
		set { inferCommand = value; }
	}

	/// <summary>
	/// Gets or sets the usage statement.
	/// </summary>
	/// <value>The usage statement.</value>
	public string UsageStatement { get; set; }

	/// <summary>
	/// Gets or sets a value indicating whether indicates whether to use
	/// logging functionality.
	/// </summary>
	/// <value>A value indicating whether to use logging functionality.
	/// </value>
	public bool UseLog
	{
		get { return useLog; }
		set { useLog = value; }
	}

	/// <summary>
	/// Gets a value indicating whether a value indicating whether the
	/// arguments are valid or not.
	/// </summary>
	/// <value>A value indicating whether the arguments are valid
	/// or not.</value>
	public bool ValidArguments
	{
		get { return validArguments; }
	}

	/// <summary>
	/// Show help message.
	/// </summary>
	/// <param name="title">An optional title to display.</param>
	public void ShowHelp(string title = null)
	{
		commands.ShowHelp(title);
	}

	private void Initialize(CommandsSet commands, string[] arguments)
	{
		this.commands = commands;

		(command, validArguments, errorMessage) =
			CommandLineParser.Parse(commands, arguments, inferCommand);
	}
}
