/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandLineInstance.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

[assembly: System.CLSCompliant(true)]

namespace DigitalZenWorks.CommandLine.Commands;

using System.Collections.Generic;

/// <summary>
/// Infers a command when the first argument has no registered command name.
/// </summary>
/// <param name="argument">The first argument, which remains part of the
/// input to the inferred command.</param>
/// <param name="commands">The list of allowed commands.</param>
/// <returns>The inferred command, if any.</returns>
/// <remarks>
/// Returning a registered definition, or a command whose name is not
/// registered, leaves that object unchanged, as parsing uses a copy. Returning
/// a new command with a registered name makes it the active command, and adds
/// the parsed options and parameters to it. Return a new instance for each
/// parse in that case, as a reused instance accumulates values.
/// </remarks>
public delegate Command InferCommand(string argument, IList<Command> commands);

/// <summary>
/// Represents a set of command line arguments.
/// </summary>
/// <remarks>
/// Parsing and validation run in the constructor, so the result is available
/// as soon as the instance exists. Set command definitions and their validators
/// before creating it. An exception thrown by an inference or validation
/// callback propagates from the constructor.
/// </remarks>
public class CommandLineInstance
{
	private CommandsSet commands;
	private InferCommand inferCommand;
	private CommandLineResult processingResult;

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

#nullable enable annotations
	/// <summary>
	/// Initializes a new instance of the
	/// <see cref="CommandLineInstance"/> class with a validator.
	/// </summary>
	/// <param name="commandsList">The registered command definitions.</param>
	/// <param name="arguments">The command-line arguments.</param>
	/// <param name="inferCommand">An optional command inference callback.
	/// </param>
	/// <param name="validator">An optional callback that runs after built-in
	/// and per-command validation succeed. Help bypasses this callback.</param>
	public CommandLineInstance(
		IList<Command> commandsList,
		string[] arguments,
		InferCommand? inferCommand,
		CommandValidator? validator)
		: this(
			new CommandsSet(commandsList), arguments, inferCommand, validator)
	{
	}

	/// <summary>
	/// Initializes a new instance of the
	/// <see cref="CommandLineInstance"/> class with a validator.
	/// </summary>
	/// <param name="commands">The set of valid commands.</param>
	/// <param name="arguments">The command-line arguments.</param>
	/// <param name="inferCommand">An optional command inference callback.</param>
	/// <param name="validator">An optional callback that runs after built-in
	/// and per-command validation succeed. Help bypasses this callback.</param>
	public CommandLineInstance(
		CommandsSet commands,
		string[] arguments,
		InferCommand? inferCommand,
		CommandValidator? validator)
	{
		this.inferCommand = inferCommand;

		Initialize(commands, arguments, validator);
	}
#nullable restore annotations

	/// <summary>
	/// Gets the active command.
	/// </summary>
	/// <value>The active command.</value>
	public Command Command
	{
		get { return processingResult.Command; }
	}

	/// <summary>
	/// Gets the error message, if any.
	/// </summary>
	/// <value>The error message, if any.</value>
	public string ErrorMessage
	{
		get { return processingResult.ErrorMessage; }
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
	/// Gets or sets a value indicating whether help is written to the log.
	/// </summary>
	/// <value>True to write help to the log, otherwise false.</value>
	/// <remarks>
	/// This is the setting of the instance's <see cref="CommandsSet"/>, so
	/// it also applies to other instances sharing that set.
	/// </remarks>
	public bool UseLog
	{
		get { return commands.UseLog; }
		set { commands.UseLog = value; }
	}

	/// <summary>
	/// Gets a value indicating whether a value indicating whether the
	/// arguments are valid or not.
	/// </summary>
	/// <value>A value indicating whether the arguments are valid
	/// or not.</value>
	public bool ValidArguments
	{
		get { return processingResult.IsValid; }
	}

	/// <summary>
	/// Show help message.
	/// </summary>
	/// <param name="title">An optional title to display.</param>
	public void ShowHelp(string title = null)
	{
		commands.ShowHelp(title);
	}

	private void Initialize(
		CommandsSet commands,
		string[] arguments,
		CommandValidator validator = null)
	{
		this.commands = commands ?? new CommandsSet();

		processingResult = CommandLineProcessor.Process(
			this.commands, arguments, inferCommand, validator);
	}
}
