#!/bin/bash
# Reads C# code from a DLL (see ilread.cs.txt). Needs dotnet-sdk-8.0 and nothing else.
D=$(cd "$(dirname "$0")" && pwd); B=/tmp/ilread; mkdir -p $B
if [ ! -f $B/ilread.dll ]; then
  REF=$(ls -d /usr/lib/dotnet/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0); CSC=$(find /usr/lib/dotnet/sdk -name csc.dll | head -1)
  cp "$D/ilread.cs.txt" $B/ilread.cs; dotnet $CSC -nologo -nowarn:8632 -out:$B/ilread.dll $(for f in $REF/*.dll; do echo -r:$f; done) $B/ilread.cs || exit 1
  echo '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' > $B/ilread.runtimeconfig.json
fi
dotnet $B/ilread.dll "$@"
