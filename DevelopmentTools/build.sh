#!/usr/bin/env bash
set -euo pipefail

commandsBuildExitCode=0

end()
{
	popd > /dev/null
	exit "$commandsBuildExitCode"
}

error()
{
	echo "$message"
	commandsBuildExitCode=1
	end
}

publish()
{
	command -v gh > /dev/null 2>&1 || commandsBuildExitCode=$?
	if [ "$commandsBuildExitCode" -ne 0 ]; then
		message="GitHub CLI is required. Install gh and run gh auth login."
		error
	fi

	# Windows ends the output with CRLF, which must not reach the version.
	commandsProjectVersion=$(dotnet msbuild -nologo -getProperty:Version | tr -d '\r' | awk 'NF { line = $0 } END { print line }') || commandsProjectVersion=""

	if [ -z "$commandsProjectVersion" ]; then
		message="Unable to read the project version."
		error
	fi

	echo "Requesting publication of version $commandsProjectVersion from main."
	gh workflow run dotnet.yml --ref main -F publish=true -f version="$commandsProjectVersion" --repo jamesjohnmcguire/CommandLineCommands || commandsBuildExitCode=$?
	if [ "$commandsBuildExitCode" -ne 0 ]; then
		message="Problem Running: gh workflow run dotnet.yml"
		error
	fi

	echo "Workflow requested. GitHub will build, test, and publish the package."
	echo "Use gh run watch from the CommandLineCommands repository to follow its progress."
	end
}

# publish dispatches trusted publishing from committed main.
pushd "$(dirname "${BASH_SOURCE[0]}")/../CommandLineCommands" > /dev/null || exit 1

shopt -s nocasematch
if [[ "${1:-}" == "publish" ]]; then
	publish
fi
shopt -u nocasematch

dotnet build -p:Platform="Any CPU";Prefer32Bit=false -restore -target:Rebuild CommandLineCommands.slnx || commandsBuildExitCode=$?
end
