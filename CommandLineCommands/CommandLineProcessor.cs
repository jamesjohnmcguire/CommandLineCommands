/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandLineProcessor.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// <summary>
/// Processes one invocation against a set of command definitions.
/// </summary>
internal sealed class CommandLineProcessor
{
	private readonly string[] arguments;
	private readonly CommandsSet commands;
	private readonly InferCommand inferCommand;

	private CommandLineProcessor(
		CommandsSet commands, string[] arguments, InferCommand inferCommand)
	{
		this.commands = commands;
		this.arguments = arguments;
		this.inferCommand = inferCommand;
	}

	/// <summary>
	/// Processes arguments and returns the selected command and its status.
	/// </summary>
	/// <param name="commands">The registered command definitions.</param>
	/// <param name="arguments">The command-line arguments.</param>
	/// <param name="inferCommand">The optional command inference callback.</param>
	/// <param name="validator">The optional instance-wide validator.</param>
	/// <returns>The outcome of the invocation.</returns>
	internal static CommandLineResult Process(
		CommandsSet commands,
		string[] arguments,
		InferCommand inferCommand,
		CommandValidator validator)
	{
		CommandLineProcessor processor = new(commands, arguments, inferCommand);
		return processor.ProcessInvocation(validator);
	}

	private static Command CreateParsedCommand(
		string commandName, Command definition)
	{
		IList<CommandOption> options = [];
		return new Command(
			commandName, options, definition.ParameterCount, definition.Description);
	}

	private static Command CreateParsedUnregisteredCommand(Command supplied)
	{
		Command command = CreateParsedCommand(supplied.Name, supplied);

		// Without a definition holding labels, these are prefilled values.
		foreach (string parameter in supplied.Parameters)
		{
			command.Parameters.Add(parameter);
		}

		return command;
	}

	private static void EnsureWritableLists(Command command)
	{
		if (command.Options.IsReadOnly == true)
		{
			command.Options = [.. command.Options];
		}

		if (command.Parameters.IsReadOnly == true)
		{
			command.Parameters = [.. command.Parameters];
		}
	}

	private static CommandOption GetCommandOption(
		IList<CommandOption> options,
		string optionName,
		bool isLongFormOption)
	{
		CommandOption option = null;

		optionName = optionName.TrimStart('-');

		foreach (CommandOption commandOption in options)
		{
			if (isLongFormOption == true &&
				commandOption.LongName == optionName)
			{
				option = commandOption;
				break;
			}
			else if (commandOption.ShortName == optionName)
			{
				option = commandOption;
				break;
			}
		}

		return option;
	}

	private static string GetOptionErrorMessage(
		string argument, IList<CommandOption> options)
	{
		bool isLongFormOption = IsLongFormOption(argument);
		CommandOption option =
			GetCommandOption(options, argument, isLongFormOption);
		string format = "Unknown option:{0}.";

		if (option != null)
		{
			// A known option only fails to parse when its value is missing.
			format = "Option {0} requires a value.";
		}

		string errorMessage = string.Format(
			CultureInfo.InvariantCulture, format, argument);

		return errorMessage;
	}

	private static bool IsHelpFlag(
		string argument, IList<CommandOption> commandOptions)
	{
		string[] helpFlags = ["-?", "-h", "--help"];
		bool isHelpFlag =
			helpFlags.Contains(argument, StringComparer.OrdinalIgnoreCase);

		if (isHelpFlag == true)
		{
			// A command's own option takes precedence over requesting help.
			bool isLongFormOption = IsLongFormOption(argument);
			CommandOption option = GetCommandOption(
				commandOptions, argument, isLongFormOption);

			isHelpFlag = option == null;
		}

		return isHelpFlag;
	}

	private static bool IsLongFormOption(string argument)
	{
		bool isLongFormOption = false;

		if (argument.StartsWith("--", StringComparison.Ordinal))
		{
			isLongFormOption = true;
		}

		return isLongFormOption;
	}

	private static bool IsOption(string argument)
	{
		bool isOption = false;

		// Comparing the character is ordinal, and works on every target.
		if (argument.Length > 0 && argument[0] == '-')
		{
			isOption = true;
		}

		return isOption;
	}

	private static bool IsValidRequiredParameter(
		CommandOption option, string[] arguments, int index)
	{
		bool isValidRequiredParameter = false;

		if (option.RequiresParameter == true)
		{
			// Ensure there's a next argument and it's
			// not another option
			int nextIndex = index + 1;

			if (arguments.Length > nextIndex)
			{
				bool isOption = IsOption(arguments[nextIndex]);

				if (isOption == false)
				{
					isValidRequiredParameter = true;
				}
			}
		}
		else
		{
			isValidRequiredParameter = true;
		}

		return isValidRequiredParameter;
	}

#nullable enable annotations
	private static string? ValidateCommand(
		Command command,
		CommandValidator? commandValidator,
		CommandValidator? instanceValidator)
	{
		string? errorMessage = commandValidator?.Invoke(command);
		if (errorMessage == null && instanceValidator != null)
		{
			errorMessage = instanceValidator(command);
		}

		// Only null accepts, so a blank result still rejects with a message.
		if (errorMessage != null && string.IsNullOrWhiteSpace(errorMessage))
		{
			errorMessage = "Command validation failed.";
		}

		return errorMessage;
	}
#nullable restore annotations

	private Command GetCommandTemplate(string commandName)
	{
		Command command = null;

		foreach (Command commandTemplate in commands.Commands)
		{
			if (commandName.Equals(
				commandTemplate.Name, StringComparison.Ordinal))
			{
				command = commandTemplate;
				break;
			}
		}

		return command;
	}

	private bool IsHelpCommand()
	{
		bool isHelp = false;
		string commandName = arguments[0];

		if (commandName.Equals("help", StringComparison.OrdinalIgnoreCase))
		{
			isHelp = true;
		}
		else
		{
			// Help bypasses inference, so only registered commands own flags.
			Command definition = GetCommandTemplate(commandName);
			IList<CommandOption> commandOptions = definition?.Options ?? [];

			isHelp = arguments.Any(
				argument => IsHelpFlag(argument, commandOptions));
		}

		return isHelp;
	}

	private CommandLineResult ProcessInvocation(
		CommandValidator validator)
	{
		CommandLineResult result;

		if (arguments == null || arguments.Length < 1)
		{
			result = CommandLineResult.Failure(
				null, "There are no arguments given.");
		}
		else
		{
			string commandName = arguments[0];
			Command command;
			Command definition;
			bool isHelp = IsHelpCommand();
			int firstArgumentIndex = 1;

			if (isHelp == true)
			{
				command = new("help");

				// Help is available without being registered, with no options.
				definition = GetCommandTemplate(command.Name) ?? command;
			}
			else
			{
				definition = GetCommandTemplate(commandName);
				command = definition;
				if (definition == null && inferCommand != null)
				{
					command = inferCommand(commandName, commands.Commands);
					if (command != null)
					{
						definition = GetCommandTemplate(command.Name);
						firstArgumentIndex = 0;

						// An unregistered command is its own definition.
						if (definition == null)
						{
							definition = command;
							command = CreateParsedUnregisteredCommand(command);
						}
						else if (ReferenceEquals(command, definition) == false)
						{
							// Parsed values are added to this supplied command.
							EnsureWritableLists(command);
						}
					}
				}

				if (definition != null && ReferenceEquals(command, definition))
				{
					command = CreateParsedCommand(definition.Name, definition);
				}
			}

			if (command == null)
			{
				result = CommandLineResult.Failure(null, "Unknown command.");
			}
			else
			{
				result = ProcessCommandArguments(
					command, definition, firstArgumentIndex, isHelp);

				if (result.IsValid == true && command.Name != "help")
				{
					CommandValidator commandValidator =
						definition.Validator ?? command.Validator;
					string errorMessage = ValidateCommand(
						command, commandValidator, validator);

					if (errorMessage != null)
					{
						result = CommandLineResult.Failure(
							command, errorMessage);
					}
				}
			}
		}

		return result;
	}

	private CommandLineResult ProcessCommandArguments(
		Command command,
		Command definition,
		int firstArgumentIndex,
		bool isHelp)
	{
		CommandLineResult result = null;

		for (int index = firstArgumentIndex; index < arguments.Length; index++)
		{
			string argument = arguments[index];
			bool isOption = IsOption(argument);
			if (isOption == true)
			{
				bool optionAdded = TryAddOption(
					argument, command, definition, ref index);

				// A request for help is answered, whatever else it includes.
				if (optionAdded == false && isHelp == false)
				{
					string errorMessage =
						GetOptionErrorMessage(argument, definition.Options);
					result = CommandLineResult.Failure(command, errorMessage);
					break;
				}
			}
			else
			{
				command.Parameters.Add(argument);
			}
		}

		if (result == null)
		{
			int requiredCount = command.ParameterCount;

			// Help is answered, however the help command is defined.
			if (isHelp == false)
			{
				requiredCount =
					Math.Max(requiredCount, definition.ParameterCount);
			}

			if (command.Parameters.Count < requiredCount)
			{
				result = CommandLineResult.Failure(
					command, "Incorrect amount of parameters.");
			}
			else
			{
				result = CommandLineResult.Success(command);
			}
		}

		return result;
	}

	private bool TryAddOption(
		string argument, Command command, Command definition, ref int index)
	{
		bool optionAdded = false;
		bool isLongFormOption = IsLongFormOption(argument);
		CommandOption option = GetCommandOption(
			definition.Options, argument, isLongFormOption);

		if (option != null &&
			IsValidRequiredParameter(option, arguments, index))
		{
			CommandOption parsedOption = new(
				option.ShortName,
				option.LongName,
				option.RequiresParameter);
			parsedOption.ArgumentIndex = option.ArgumentIndex;
			parsedOption.Parameter = option.Parameter;

			if (parsedOption.RequiresParameter == true)
			{
				index++;
				parsedOption.Parameter = arguments[index];
			}

			command.Options.Add(parsedOption);
			optionAdded = true;
		}

		return optionAdded;
	}
}
