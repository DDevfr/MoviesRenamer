#!/bin/bash
# Publie MoviesRenamer.Avalonia en exe Windows autonome (self-contained, single-file), cross-compilé depuis Linux.
# Produit publish/MoviesRenamer-<version>-win-x64.zip et son empreinte .sha256, prêts à joindre à une Release.
# Aucune installation requise sur la machine cible : le runtime .NET et les DLL natives de MediaInfo
# (runtimes/win-x64 du paquet MediaInfo.Core.Native) sont embarqués dans l'exe.
# Voir README.fr.md > "Publier une version autonome (Windows / Linux)" (README.md > "Publishing a standalone build (Windows / Linux)")

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"

RID="win-x64"
OUTPUT_DIR="publish/$RID"
VERSION="$(sed -n 's:.*<AssemblyVersion>\(.*\)</AssemblyVersion>.*:\1:p' Directory.Build.props)"
ARCHIVE="publish/MoviesRenamer-$VERSION-$RID.zip"

echo "=== Tests ==="
dotnet test MoviesRenamer.Tests

echo ""
echo "=== Publish MoviesRenamer.Avalonia $VERSION ($RID, self-contained) ==="
rm -rf "$OUTPUT_DIR"
dotnet publish MoviesRenamer.Avalonia/MoviesRenamer.Avalonia.csproj \
  -c Release -r "$RID" --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishReadyToRun=true \
  -p:DebugType=None \
  -o "$OUTPUT_DIR"

# Modèle de configuration (clés vides) : graine du fichier utilisateur au premier lancement
cp MoviesRenamer.Avalonia/AppSettings.json "$OUTPUT_DIR/"

echo ""
echo "=== Archive ==="
rm -f "$ARCHIVE" "$ARCHIVE.sha256"
zip -j "$ARCHIVE" "$OUTPUT_DIR/MoviesRenamer.Avalonia.exe" "$OUTPUT_DIR/AppSettings.json"
(cd publish && sha256sum "$(basename "$ARCHIVE")" > "$(basename "$ARCHIVE").sha256")

echo ""
echo "=== Terminé ==="
ls -lh "$ARCHIVE" "$ARCHIVE.sha256"
