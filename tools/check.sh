#!/bin/bash
set -eo pipefail
cd "$(dirname "$0")/.."
source tools/env.sh
dotnet restore tests/Nuomi.ClockChecks "${feed[@]}"
dotnet restore tests/Nuomi.Checks "${feed[@]}" --locked-mode
dotnet run -p:UseSharedCompilation=false --no-restore --project tests/Nuomi.ClockChecks -- "${1:-quick}"
dotnet run -p:UseSharedCompilation=false --no-restore --project tests/Nuomi.Checks
