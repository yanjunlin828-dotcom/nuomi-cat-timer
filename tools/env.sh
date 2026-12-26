# Source from the Nuomi project root.
if [ -x .dotnet/dotnet ]; then
    export DOTNET_ROOT="$PWD/.dotnet" PATH="$PWD/.dotnet:$PATH"
    export DOTNET_CLI_HOME="$PWD/.cache" NUGET_PACKAGES="$PWD/.nuget"
fi
mkdir -p .cache
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false
feed=()
if [ -d .work/feed ]; then feed=(-s "$PWD/.work/feed"); fi
