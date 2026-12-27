#!/bin/sh
# Builds QuarterMileLadder-Setup.exe with Mono and MinGW's windres. TEST=1 builds the one the tests use.
set -e
cd "$(dirname "$0")"
out=${1:-QuarterMileLadder-Setup.exe}
x86_64-w64-mingw32-windres -O res -i Setup.rc -o Setup.res
mcs -nologo -langversion:5 -target:$([ -n "$TEST" ] && echo exe || echo winexe) ${TEST:+-define:TEST} -platform:x64 -optimize+ -win32res:Setup.res -out:"$out" \
  -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.IO.Compression.dll Setup.cs
rm -f Setup.res
