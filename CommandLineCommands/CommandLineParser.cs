/////////////////////////////////////////////////////////////////////////////
// <copyright file="CommandLineParser.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// <summary>
/// Parses one invocation against a set of command definitions.
/// </summary>
internal sealed class CommandLineParser
{
	private readonly string[] arguments;
	private readonly CommandsSet commands;
	private readonly InferCommand inferCommand;

	private CommandLineParser(
		CommandsSet commands, string[] arguments, InferCommand inferCommand)
	{
		this.commands = commands;
		this.arguments = arguments;
		this.inferCommand = inferCommand;
	}

	/// <summary>
	/// Parses arguments and returns the selected command and its status.
	/// </summary>
	/// <param name="commands">The registered command definitions.</param>
	/// <param name="arguments">The command-line arguments.</param>
	/// <param name="inferCommand">The optional command inference callback.</param>
	/// <returns>The outcome of parsing the invocation.</returns>
	internal static CommandParseResult Parse(
		CommandsSet commands, string[] arguments, InferCommand inferCommand)
	{
		CommandLineParser parser = new(commands, arguments, inferCommand);
		return parser.ProcessArguments();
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

	private static string GetOptionName(string argument, bool isLongFormOption)
	{
		string optionName;

		if (isLongFormOption == true)
		{
#if NETCOREAPP2_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
			optionName = argument[2..];
#else
			optionName = argument.Substring(2);
#endif

		}
		else
		{
#if NETCOREAPP2_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
			optionName = argument[1..];
#else
			optionName = argument.Substring(1);
#endif
		}

		return optionName;
	}

	private static bool IsHelpCommand(string[] arguments)
	{
		bool isHelp = false;

		if (arguments != null && arguments.Length > 0)
		{
			string command = arguments[0];

			if (command.Equals("help", StringComparison.OrdinalIgnoreCase))
			{
				isHelp = true;
			}
			else
			{
				string[] helpCommands = ["-?", "-h", "--help"];

				isHelp = arguments.Any(argument => helpCommands.Contains(
					argument, StringComparer.OrdinalIgnoreCase));
			}
		}

		return isHelp;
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

#if NETCOREAPP2_0_OR_GREATER || NETSTANDARD2_1_OR_GREATER
		if (argument.StartsWith('-'))
#else
		if (argument.StartsWith("-"))
#endif
		{
			isOption = true;
		}

		return isOption;
	}

	private static bool IsValidOption(
		IList<CommandOption> options, string[] arguments, int index)
	{
		bool isValidOption = false;

		if (arguments.Length > index)
		{
			string argument = arguments[index];

			bool isOption = IsOption(argument);

			if (isOption == true)
			{
				bool isLongFormOption = IsLongFormOption(argument);

				string optionName = GetOptionName(argument, isLongFormOption);

				CommandOption option = GetCommandOption(
					options,
					optionName,
					isLongFormOption);

				if (option != null)
				{
					isValidOption =
						IsValidRequiredParameter(option, arguments, index);
				}
			}
		}

		return isValidOption;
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

	private Command GetCommand(string commandName)
	{
		Command command = null;
		Command commandTemplate = GetCommandTemplate(commandName);

		if (commandTemplate != null)
		{
			IList<CommandOption> options = [];

			command = new Command(
				commandName,
				options,
				commandTemplate.ParameterCount,
				commandTemplate.Description);
		}

		return command;
	}

	private Command GetCommand(string[] arguments)
	{
		Command command;
		string commandArgument = arguments[0];
		bool isHelpCommand = IsHelpCommand(arguments);

		if (isHelpCommand == true)
		{
			command = new("help");
		}
		else
		{
			command = GetInferCommand(commandArgument);

			command ??= GetCommand(commandArgument);
		}

		return command;
	}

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

	private Command GetInferCommand(string argument)
	{
		Command inferredCommand = null;

		if (inferCommand != null)
		{
			inferredCommand =
				inferCommand(argument, commands.Commands);

			if (inferredCommand != null)
			{
				Command definition = GetCommandTemplate(inferredCommand.Name);
				bool usesDefinition =
					ReferenceEquals(inferredCommand, definition);

				if (usesDefinition == true)
				{
					inferredCommand = GetCommand(inferredCommand.Name);
				}
			}
		}

		return inferredCommand;
	}

	private bool ProcessArgument(
		string argument,
		Command command,
		Command commandTemplate,
		ref int index,
		ref int parameterCount,
		out string errorMessage)
	{
		bool validArgument = false;
		errorMessage = null;

		bool isOption = IsOption(argument);

		if (isOption == true)
		{
			bool isValidOption = IsValidOption(
				commandTemplate.Options, arguments, index);

			if (isValidOption == false)
			{
				errorMessage = string.Format(
					CultureInfo.InvariantCulture,
					"Unknown option:{0}.",
					argument);
			}
			else
			{
				bool isLongFormOption = IsLongFormOption(argument);

				CommandOption option = GetCommandOption(
					commandTemplate.Options,
					argument,
					isLongFormOption);

				if (option != null)
				{
					CommandOption parsedOption = new(
						option.ShortName,
						option.LongName,
						option.RequiresParameter);

					parsedOption.ArgumentIndex = option.ArgumentIndex;
					parsedOption.Parameter = option.Parameter;

					if (parsedOption.RequiresParameter == true)
					{
						// The next argument is taken.
						index++;
						parsedOption.Parameter = arguments[index];
					}

					command.Options.Add(parsedOption);
					validArgument = true;
				}
			}
		}
		else
		{
			// Assuming remaining arguments as parameters.
			command.Parameters.Add(argument);
			parameterCount++;
			validArgument = true;
		}

		return validArgument;
	}

	private CommandParseResult ProcessArguments()
	{
		CommandParseResult result;

		if (arguments == null || arguments.Length < 1)
		{
			result = CommandParseResult.Failure(
				null, "There are no arguments given.");
		}
		else
		{
			Command command = GetCommand(arguments);
			if (command == null)
			{
				result = CommandParseResult.Failure(null, "Unknown command.");
			}
			else
			{
				result = ProcessCommandArguments(command);
			}
		}

		return result;
	}

	private CommandParseResult ProcessCommandArguments(Command command)
	{
		CommandParseResult result = null;
		int parameterCount = 0;
		Command commandTemplate = GetCommandTemplate(command.Name);

		// The first token has already been used for command selection.
		for (int index = 1; index < arguments.Length; index++)
		{
			string argument = arguments[index];
			bool validArgument = ProcessArgument(
				argument,
				command,
				commandTemplate,
				ref index,
				ref parameterCount,
				out string errorMessage);

			if (validArgument == false)
			{
				result = CommandParseResult.Failure(command, errorMessage);
				break;
			}
		}

		if (result == null)
		{
			if (parameterCount < command.ParameterCount)
			{
				result = CommandParseResult.Failure(
					command, "Incorrect amount of parameters.");
			}
			else
			{
				result = CommandParseResult.Success(command);
			}
		}

		return result;
	}
}
