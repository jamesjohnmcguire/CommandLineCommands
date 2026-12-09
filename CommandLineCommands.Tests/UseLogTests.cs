/////////////////////////////////////////////////////////////////////////////
// <copyright file="UseLogTests.cs" company="James John McGuire">
// Copyright © 2022 - 2026 James John McGuire. All Rights Reserved.
// </copyright>
/////////////////////////////////////////////////////////////////////////////

namespace DigitalZenWorks.CommandLine.Commands.Tests;

using System;
using System.IO;
using global::Common.Logging;
using global::Common.Logging.Simple;
using NUnit.Framework;

/// <summary>
/// Verifies where help is written.
/// </summary>
/// <remarks>
/// The logging adapter and console are process-wide, so these tests replace
/// and restore them, and must not run in parallel with other tests.
/// </remarks>
[NonParallelizable]
internal sealed class UseLogTests
{
	private ILoggerFactoryAdapter originalAdapter;
	private TextWriter originalOutput;
	private StringWriter consoleOutput;
	private CapturingLoggerFactoryAdapter capturingAdapter;

	/// <summary>
	/// Replaces the logging adapter and console for one test.
	/// </summary>
	[SetUp]
	public void SetUp()
	{
		originalAdapter = LogManager.Adapter;
		originalOutput = Console.Out;

		capturingAdapter = new CapturingLoggerFactoryAdapter();
		LogManager.Adapter = capturingAdapter;

		consoleOutput = new StringWriter();
		Console.SetOut(consoleOutput);
	}

	/// <summary>
	/// Restores the logging adapter and console.
	/// </summary>
	[TearDown]
	public void TearDown()
	{
		Console.SetOut(originalOutput);
		LogManager.Adapter = originalAdapter;
		consoleOutput.Dispose();
	}

	/// <summary>
	/// Verifies help goes to the console by default.
	/// </summary>
	[Test]
	public void ShowHelpWritesToConsoleByDefault()
	{
		CommandLineInstance commandLine = CreateInstance();

		commandLine.ShowHelp("Title");

		AssertWrittenToConsole();
	}

	/// <summary>
	/// Verifies setting the option on the instance sends help to the log.
	/// </summary>
	[Test]
	public void ShowHelpWritesToLogWhenSetOnInstance()
	{
		CommandLineInstance commandLine = CreateInstance();
		commandLine.UseLog = true;

		commandLine.ShowHelp("Title");

		AssertWrittenToLog();
	}

	/// <summary>
	/// Verifies setting the option on the command set still applies.
	/// </summary>
	[Test]
	public void ShowHelpWritesToLogWhenSetOnCommandsSet()
	{
		CommandsSet commands = new([new Command("export")]);
		commands.UseLog = true;
		CommandLineInstance commandLine = new(commands, ["export"]);

		commandLine.ShowHelp("Title");

		Assert.That(commandLine.UseLog, Is.True);
		AssertWrittenToLog();
	}

	/// <summary>
	/// Verifies an application can log some help and display other help.
	/// </summary>
	/// <remarks>
	/// Email.ToolKit does this: errors go to the log with their help, while a
	/// request for help is displayed.
	/// </remarks>
	[Test]
	public void ShowHelpWritesToConsoleAfterClearingOnInstance()
	{
		CommandLineInstance commandLine = CreateInstance();
		commandLine.UseLog = true;
		commandLine.UseLog = false;

		commandLine.ShowHelp("Title");

		Assert.That(commandLine.UseLog, Is.False);
		AssertWrittenToConsole();
	}

	/// <summary>
	/// Verifies the deprecated class also honors the option.
	/// </summary>
	[Test]
	public void ShowHelpWritesToLogWhenSetOnArguments()
	{
#pragma warning disable CS0618
		CommandLineArguments arguments =
			new([new Command("export")], ["export"]);
#pragma warning restore CS0618
		arguments.UseLog = true;

		arguments.ShowHelp("Title");

		Assert.That(arguments.UseLog, Is.True);
		AssertWrittenToLog();
	}

	/// <summary>
	/// Verifies help is never lost when logging is not configured.
	/// </summary>
	/// <remarks>
	/// An application asking for help expects to see it, so help falls back
	/// to the console if the log would discard it.
	/// </remarks>
	[Test]
	public void ShowHelpWritesToConsoleWithoutLogging()
	{
		LogManager.Adapter = new NoOpLoggerFactoryAdapter();
		CommandLineInstance commandLine = CreateInstance();
		commandLine.UseLog = true;

		commandLine.ShowHelp("Title");

		Assert.That(consoleOutput.ToString(), Does.Contain("Title"));
	}

	/// <summary>
	/// Verifies logging configured after first use is still honored.
	/// </summary>
	[Test]
	public void ShowHelpUsesAdapterConfiguredAfterFirstUse()
	{
		LogManager.Adapter = new NoOpLoggerFactoryAdapter();
		CommandLineInstance commandLine = CreateInstance();
		commandLine.ShowHelp("Earlier");
		consoleOutput.GetStringBuilder().Clear();

		LogManager.Adapter = capturingAdapter;
		commandLine.UseLog = true;
		commandLine.ShowHelp("Title");

		AssertWrittenToLog();
	}

	private static CommandLineInstance CreateInstance()
	{
		Command export = new("export");
		CommandLineInstance commandLine = new([export], ["export"]);

		return commandLine;
	}

	private void AssertWrittenToConsole()
	{
		Assert.That(consoleOutput.ToString(), Does.Contain("Title"));
		Assert.That(capturingAdapter.LoggerEvents, Is.Empty);
	}

	private void AssertWrittenToLog()
	{
		Assert.That(consoleOutput.ToString(), Is.Empty);
		Assert.That(capturingAdapter.LoggerEvents, Has.Count.EqualTo(1));
		Assert.That(
			capturingAdapter.LastEvent.RenderedMessage,
			Does.Contain("Title"));
	}
}
