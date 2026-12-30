#!/bin/bash
# Runs the mod's own descent generator outside the game (needs dotnet-sdk-8.0; no game files).
#   bash tools/sim/run.sh [runs] [deity] [out.tsv] [seed]     deity: Blade Sage Shell Brood Excess Alone
# It builds in a folder of its own (SIM_WORK, /tmp/borrowed-light-sim unless set), never in the source. The .cs.txt
# files are C#: named so that they don't compile into the mod. The Randomizer's logic is fetched from GitHub once.
set -e
HERE=$(cd "$(dirname "$0")" && pwd); SRC=$(cd "$HERE/../.." && pwd); W=${SIM_WORK:-/tmp/borrowed-light-sim}; OUT=$(realpath -m "${3:-$W/out.tsv}")
mkdir -p "$W"; cd "$W"; rm -f *.cs
cp "$HERE"/{an.py,an4.py,lean.py,sync.py,foes.txt,areas.tsv,sim.runtimeconfig.json} .
for f in Main Stub; do cp "$HERE/$f.cs.txt" $f.cs; done
[ -d RandomizerMod ] || git clone -q --depth 1 https://github.com/homothetyhk/RandomizerMod.git
python3 -I sync.py "$SRC"
REF=$(ls -d /usr/lib/dotnet/packs/Microsoft.NETCore.App.Ref/*/ref/net8.0 | tail -1); CSC=$(find /usr/lib/dotnet/sdk -name csc.dll | head -1)
cp "$(find /usr/lib/dotnet/sdk -maxdepth 2 -name Newtonsoft.Json.dll | head -1)" .
dotnet $CSC -nologo -optimize -langversion:latest -nowarn:0649,0169,0414 -out:sim.dll $(for f in $REF/*.dll; do echo -r:$f; done) -r:Newtonsoft.Json.dll *.cs | grep error && exit 1
BW=${BW:-8} dotnet sim.dll ${1:-150} ${2:-Brood} "$OUT" ${4:-1}
python3 -I an4.py "$OUT"; python3 -I lean.py "$OUT"
