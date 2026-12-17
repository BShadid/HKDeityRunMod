#!/bin/bash
# Compiles the mod outside Windows, to catch build errors (0.9.223). Needs dotnet-sdk-8.0.
#   tools/compile_check.sh <source dir> <output dll> [Managed folder]
# The Managed folder holds the DLLs BorrowedLight.csproj names, with Mods/ItemChanger, MenuChanger and SFCore,
# and the game's own mscorlib, System, System.Core, System.Xml, netstandard and Mono/MonoMod ones.
set -e
M=${3:-/mnt/user-data/uploads/Managed}
VER=$(mktemp --suffix=.cs)
CSC=$(ls -d /usr/lib/dotnet/sdk/*/Roslyn/bincore/csc.dll | head -1)
SRC=$(realpath "$1"); V=$(grep -oP '(?<=<Version>)[^<]+' $SRC/*.csproj); N=$(grep -oP '(?<=<RootNamespace>)[^<]+' $SRC/*.csproj)
echo "[assembly: System.Reflection.AssemblyVersion(\"$V.0\")] [assembly: System.Reflection.AssemblyFileVersion(\"$V.0\")]" > $VER
R=(); for d in $M/*.dll $M/Mods/{ItemChanger,MenuChanger,SFCore}/*.dll; do R+=("-r:$d"); done
S=(); while IFS= read -r f; do S+=("$f"); done < <(find $SRC -name "*.cs" -not -path "*/obj/*" -not -path "*/bin/*")
E=(); while IFS= read -r f; do n=${f#$SRC/}; E+=("-resource:$f,$N.${n//\//.}"); done < <(find $SRC/Resources -name "*.png")
dotnet $CSC -nologo -noconfig -nostdlib+ -target:library -langversion:latest -nullable:disable -nowarn:1701,1702 -out:$2 "${R[@]}" "${E[@]}" $VER "${S[@]}"
