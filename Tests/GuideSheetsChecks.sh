#!/bin/bash
# Simulate the WeChat loader after export. Use the packed PNG sizes, not the originals.
set -eu
cd "$(dirname "$0")/.."
version=$(awk '/^m_EditorVersion:/ {print $2}' ProjectSettings/ProjectVersion.txt)
mono="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/Resources/Scripting/MonoBleedingEdge/bin"
work=$(mktemp -d "${TMPDIR:-/tmp}/guide-sheets.XXXXXX")
# Replace only the native calls. Keep the actual scheduler, stage decisions and battle rules.
sed '/DllImport/d;1i\
using static Bridge;
' Assets/Scripts/PixelSheets.cs > "$work/PixelSheets.cs"
{
    echo 'namespace Shachang { partial class Jieting {'
    sed -n '/static readonly string\[\] cavalryCards=/p' Assets/Scripts/Jieting.cs
    sed -n '/^#if SHACHANG_WECHAT/,/^#endif/p' Assets/Scripts/JietingGuide.cs
    echo '} }'
} > "$work/Guide.cs"
"$mono/mono" "$mono/../lib/mono/4.5/csc.exe" -nologo -langversion:latest -define:SHACHANG_WECHAT \
    -out:"$work/Check.exe" "$work/PixelSheets.cs" "$work/Guide.cs" Tests/GuideSheetsChecks.cs \
    Assets/Scripts/Battle.cs Assets/Scripts/Campaign.cs
"$mono/mono" "$work/Check.exe"
