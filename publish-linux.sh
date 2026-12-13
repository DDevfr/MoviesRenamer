#!/bin/bash
# Publie MoviesRenamer.Avalonia en exécutable Linux autonome (self-contained, single-file).
# Produit publish/MoviesRenamer-<version>-linux-x64.tar.gz et son empreinte .sha256, prêts à joindre à une Release.
# Cible : Ubuntu 24.04 / Zorin OS 18 et dérivées. Aucune installation requise sur la machine cible :
# le runtime .NET est embarqué dans l'exécutable et libmediainfo est livrée à côté de lui.
# Prérequis sur la machine de build : patchelf et libmms0 (sudo apt install patchelf libmms0).
# Voir README.fr.md > "Publier une version autonome (Windows / Linux)" (README.md > "Publishing a standalone build (Windows / Linux)")

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
cd "$SCRIPT_DIR"

if ! command -v patchelf > /dev/null; then
  echo "patchelf est requis : sudo apt install patchelf" >&2
  exit 1
fi

# libmms.so.0 (dépendance de libmediainfo, absente de MediaInfo.Core.Native) est reprise du système de build
LIBMMS="/usr/lib/x86_64-linux-gnu/libmms.so.0"
if [ ! -e "$LIBMMS" ]; then
  echo "libmms0 est requis : sudo apt install libmms0" >&2
  exit 1
fi

RID="linux-x64"
OUTPUT_DIR="publish/$RID"
VERSION="$(sed -n 's:.*<AssemblyVersion>\(.*\)</AssemblyVersion>.*:\1:p' Directory.Build.props)"
ARCHIVE="publish/MoviesRenamer-$VERSION-$RID.tar.gz"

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

# libmediainfo.so et libzen.so.0 (dossier runtimes/linux-x64 de MediaInfo.Core.Native) sont posées à côté
# de l'exécutable par dotnet publish, hors du bundle (cible KeepMediaInfoOutsideSingleFileBundle du csproj).
# libmediainfo.so n'a pas de RUNPATH : sans $ORIGIN, elle chercherait libzen.so.0 et libmms.so.0 dans le système
cp -L "$LIBMMS" "$OUTPUT_DIR/"
chmod u+w "$OUTPUT_DIR"/{libmediainfo.so,libzen.so.0,libmms.so.0}
patchelf --set-rpath '$ORIGIN' "$OUTPUT_DIR/libmediainfo.so"

# Modèle de configuration (clés vides) : graine du fichier utilisateur au premier lancement
cp MoviesRenamer.Avalonia/AppSettings.json "$OUTPUT_DIR/"
# Icône pour le raccourci .desktop
cp MoviesRenamer.Avalonia/Assets/MoviesRenamer.png "$OUTPUT_DIR/moviesrenamer.png"

echo ""
echo "=== Archive ==="
rm -f "$ARCHIVE" "$ARCHIVE.sha256"
# Droits normalisés dans un dossier temporaire (le dossier de publication peut être sur un disque
# NTFS où tout est en 777) : seuls l'exécutable et les .so restent exécutables
STAGE_DIR="$(mktemp -d)"
trap 'rm -rf "$STAGE_DIR"' EXIT
cp "$OUTPUT_DIR"/{MoviesRenamer.Avalonia,libmediainfo.so,libzen.so.0,libmms.so.0,AppSettings.json,moviesrenamer.png} "$STAGE_DIR/"
chmod 755 "$STAGE_DIR"/{MoviesRenamer.Avalonia,libmediainfo.so,libzen.so.0,libmms.so.0}
chmod 644 "$STAGE_DIR"/{AppSettings.json,moviesrenamer.png}
tar -czf "$ARCHIVE" --owner=0 --group=0 -C "$STAGE_DIR" \
  MoviesRenamer.Avalonia libmediainfo.so libzen.so.0 libmms.so.0 AppSettings.json moviesrenamer.png
(cd publish && sha256sum "$(basename "$ARCHIVE")" > "$(basename "$ARCHIVE").sha256")

echo ""
echo "=== Terminé ==="
ls -lh "$ARCHIVE" "$ARCHIVE.sha256"
