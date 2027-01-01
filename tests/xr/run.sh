# the game with the stand-in headset: bash tests/xr/run.sh <folder> <arguments of Godot or the game…>    EXE=<program> tests the finished game; FAKEXR_HZ, FAKEXR_MODE see Runtime.cs
cd "$(dirname "${BASH_SOURCE[0]}")/../.."; source tools/env.sh; B=work/xr; mkdir -p $B "$1"; N=/c/Windows/Microsoft.NET/Framework64/v4.0.30319
if [ ! -f $B/fakexr.dll ] || [ tests/xr/Runtime.cs -nt $B/fakexr.dll ]; then $N/csc.exe -nologo -unsafe -optimize -platform:x64 -target:library -r:System.Drawing.dll -out:$B/fakexr.dll "tests\\xr\\Runtime.cs" || exit 1; fi
if [ ! -f $B/door.dll ] || [ tests/xr/door.il -nt $B/door.dll ]; then $N/ilasm.exe -nologo -quiet -dll -pe64 -x64 -output=$B/door.dll "tests\\xr\\door.il" || exit 1; fi
rm -f "$1/cmd" "$1"/*.done; printf '{ "file_format_version": "1.0.0", "runtime": { "name": "Stand-in headset", "library_path": "./door.dll" } }' > $B/runtime.json
export FAKEXR_OUT="$(cd "$1" && pwd -W)" FAKEXR_DLL="$(pwd -W)/$B/fakexr.dll" XR_RUNTIME_JSON="$(pwd -W)/$B/runtime.json"; shift; if [ -n "$EXE" ]; then "$EXE" --xr-mode on "$@"; else "$GODOT" --path . --xr-mode on "$@"; fi
