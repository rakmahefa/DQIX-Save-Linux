# Dragon Quest IX Save Editor — Linux & Navigateur

[![CI](https://github.com/rakmahefa/DQIX-Save-Linux/actions/workflows/linux-build.yml/badge.svg)](https://github.com/rakmahefa/DQIX-Save-Linux/actions/workflows/linux-build.yml)

Éditeur de sauvegardes de **Dragon Quest IX: Sentinel of the Starry Skies** (DS),
porté en application Linux native et en application Web (WebAssembly), sans Wine
ni binaire Windows.

Le portage part de l'éditeur Windows DQ9_Cheat 0.7 (code décompilé conservé dans
`DQ9_Cheat/`), isole le moteur métier dans une bibliothèque portable
(`src/DQ9.Core`) et reconstruit l'interface avec [Avalonia UI](https://avaloniaui.net/)
sur .NET 10. Le format binaire, les offsets, l'encodage et les CRC sont
strictement préservés — vérifiés par 108 tests de non-régression
(`tests/DQ9.Core.Tests`).

> ⚠️ **Sauvegardes** : l'éditeur réécrit le fichier en place. Faites toujours une
> copie de votre `.sav` avant de l'éditer.

## Sommaire

- [Essayer](#essayer)
- [Fonctionnalités](#fonctionnalités)
- [Installation Linux](#installation-linux)
- [Utilisation](#utilisation)
- [Performance](#performance)
- [Compiler depuis les sources](#compiler-depuis-les-sources)
- [Architecture](#architecture)
- [Intégration continue](#intégration-continue)
- [Documentation](#documentation)
- [Crédits et origine du code](#crédits-et-origine-du-code)

## Essayer

### Dans le navigateur (rien à installer)

L'application tourne intégralement dans le navigateur grâce à la cible
`browser-wasm` :

**https://rakmahefa.github.io/DQIX-Save-Linux/**

Ouvrez votre `.sav`, éditez, puis téléchargez le fichier modifié — rien n'est
envoyé sur un serveur, tout reste local.

### Builds CI

Chaque push sur `main` produit des artefacts téléchargeables depuis
[l'onglet Actions](https://github.com/rakmahefa/DQIX-Save-Linux/actions) :

| Artefact | Contenu | Job |
|---|---|---|
| `DQ9.Avalonia-linux-x64` | `DQ9.Avalonia-linux-x64.tar.gz` (+ `.sha256`) | `linux` |
| `dq9-save-editor-linux-packages` | paquet `.deb` + `.AppImage` (+ `SHA256SUMS`) | `linux-packages` |
| `DQ9.Avalonia-win-x64` / `DQ9.Avalonia-win-arm64` | build Windows du client Avalonia | `windows-avalonia` |
| `DQ9.Avalonia-browser-wasm` | bundle WebAssembly autonome | `browser` |
| `DQ9_Cheat-win-x64` | client WinForms historique (cross-build) | `windows` |

## Fonctionnalités

- **Édition complète du bloc de sauvegarde** sur 12 onglets, en parité avec
  l'éditeur Windows d'origine : General (argent, banque, mini-médailles, temps de
  jeu, lieu de sauvegarde, profil, gestes), Characters (13 personnages :
  identité, métier, PV/PM, niveaux et expérience des 13 vocations, équipement,
  apparence, spécialités), Items (10 magasins + trousses d'outils), Quests,
  Titles (titre d'or), Monsters (collection), Flags (alchimie), Collections,
  Rikka's Inn (auberge), Wi-Fi DQVC, Treasure maps (cartes au trésor) et Map
  search (recherche de grottes par graine).
- **Deux blocs de sauvegarde** : édition du bloc principal et du bloc
  intermission (invités / DQVC), avec copie du bloc 1 vers le bloc 2.
- **Annuler / rétablir** (Ctrl+Z / Ctrl+Y) : chaque modification passe par la
  couche `DataValue` du moteur, qui enregistre les entrées d'annulation.
- **Validation à la saisie** : un champ numérique invalide est signalé (bordure
  rouge + barre d'état) au lieu d'être ignoré silencieusement.
- **Sélecteurs recherchables** pour les objets et les titres (regex insensible
  à la casse, comme le client Windows).
- **Recherche de grottes** : filtrage de toutes les graines × rangs (393 216
  combinaisons) par nom, boss, niveau, rang de monstres, étages ou coffres ;
  génération du cache en tâche de fond avec progression et annulation.
- **CRC recalcules à l'enregistrement** : un fichier aux CRC corrompus se
  charge quand même, et l'enregistrement répare les champs.
- **Écriture fidèle** : ouvrir puis enregistrer sans modification est
  identique octet par octet (en-tête de tête et pied de fichier préservés).

## Installation Linux

Le binaire `linux-x64` est dépendant du framework : il nécessite le
**runtime .NET 10** (`dotnet-runtime-10.0`) et un serveur d'affichage
**X11 / XWayland** (activé par défaut sur GNOME et KDE).

### Archive tar.gz

```bash
tar -xzf DQ9.Avalonia-linux-x64.tar.gz -C dq9-editor
./dq9-editor/DQ9.Avalonia
```

### Paquet Debian

```bash
sudo apt install ./dq9-save-editor_0.7.0+_amd64.deb
dq9-save-editor
```

### AppImage

```bash
chmod +x dq9-save-editor-*-x86_64.AppImage
./dq9-save-editor-*-x86_64.AppImage
```

## Utilisation

1. `Fichier ▸ Ouvrir…` (Ctrl+O) et sélectionnez votre `.sav` (64 KiB,
   signature `"DRAGON QUEST IX"`) — sauvegarde DeSmuME/melonDS, sauvegarde
   de carte flash ou dump d'une sauvegarde console.
2. Les onglets d'édition se débloquent ; les modifications vivent en mémoire.
   `Fichier ▸ Enregistrer` (Ctrl+S) écrit le fichier (CRC recalculés).
3. `Édition ▸ Annuler / Rétablir` pour revenir en arrière ;
   `Édition ▸ Copier le bloc 1 vers le bloc 2` pour dupliquer le bloc
   principal dans le bloc intermission.
4. Onglet *Map search* : cliquez sur *Generate cache* la première fois. Le
   cache `MapSearch.dat` (~4,7 Mo) est stocké dans
   `~/.cache/dq9-save-editor/` (ou `$XDG_CACHE_HOME`) et réutilisé ensuite.

Variables d'environnement utiles :

| Variable | Effet |
|---|---|
| `DQ9_DEBUG=1` | Journalise les diagnostics Avalonia sur le terminal |
| `DQ9_SMOKE=headless` | Exécution automatisée ouvrir → éditer → enregistrer (sans affichage) |
| `DQ9_SMOKE_UI=1` | Affiche la fenêtre 3 s puis quitte (test sous Xvfb) |
| `DQ9_SMOKE_SHOTS=dir` | Captures PNG de chaque onglet et des sélecteurs |

Si la fenêtre ne s'ouvre pas depuis un terminal, l'application imprime la cause
sur `stderr` (rappel : le rendu passe par X11/XWayland, vérifiez `DISPLAY`).

## Performance

État actuel, mesuré (voir [CHANGELOG](CHANGELOG.md) — *Non publié* pour le
détail de l'investigation) :

- **Bureau Linux natif** : réactif ; changement d'onglet ≈ 100 ms, ouverture
  des grandes listes déroulantes (1 179 objets) ≈ 60 ms.
- **Navigateur (WASM)** : tout est amplifié 10 à 50× ; les changements
  d'onglet et les menus déroulants peuvent prendre 1 à 2 s selon la machine,
  et le premier chargement reste coûteux (téléchargement + démarrage du
  runtime .NET).

Causes identifiées et correctifs planifiés : ComboBox non virtualisées,
ré-materialisation complète de chaque écran à chaque changement d'onglet,
reconstruction complète de la liste du sélecteur à chaque frappe, allocation
de 393 216 objets au premier rafraîchissement. Le plan détaillé et les
chiffres figurent dans le [CHANGELOG](CHANGELOG.md).

## Compiler depuis les sources

Prérequis : [.NET SDK 10.0.1xx](https://dotnet.microsoft.com/download/dotnet/10.0)
(le [`global.json`](global.json) épingle la bande 10.0.x) ; pour la cible
navigateur, la charge de travail `wasm-tools`
(`dotnet workload install wasm-tools`).

```bash
# moteur portable + tests (108 tests)
dotnet test tests/DQ9.Core.Tests/DQ9.Core.Tests.csproj -c Release

# client Linux natif (ELF x64)
dotnet publish src/DQ9.Avalonia/DQ9.Avalonia.csproj -c Release -r linux-x64

# client navigateur (WebAssembly)
dotnet publish src/DQ9.Avalonia.Browser/DQ9.Avalonia.Browser.csproj -c Release

# client Windows historique (WinForms, cross-build depuis Linux)
dotnet publish DQCheat.Patched.0.7.csproj -c Release -r win-x64 -p:EnableWindowsTargeting=true
```

Packaging Debian/AppImage : `./pack/linux/build-deb.sh` et
`./pack/linux/build-appimage.sh` (utilisés tels quels par la CI).

## Architecture

```
src/DQ9.Core            Moteur métier portable (format, DataValue, undo/redo,
                        données de jeu, recherche de grottes) — zéro dépendance UI
src/DQ9.Avalonia        Application de bureau Avalonia (MVVM : Views/ViewModels),
                        cible linux-x64 / win-x64 / win-arm64
src/DQ9.Avalonia.Browser  Tête WebAssembly (WebAssembly + JS interop pour l'ouverture
                        et le téléchargement des fichiers)
DQ9_Cheat               Client Windows Forms d'origine (DQCheat 0.7 décompilé),
                        conservé pour référence et cross-build
tests/DQ9.Core.Tests    108 tests xUnit : encodage, format, édition, validation,
                        parité des écrans, recherche de cartes
docs/                   Notes de portage, format du fichier, parité des écrans,
                        rapport de validation
pack/linux              Scripts de packaging .deb / .AppImage
```

Le projet suit le cahier des charges [`spec.md`](spec.md) (phases P0 à P7
implémentées).

## Intégration continue

Le workflow [`linux-build.yml`](.github/workflows/linux-build.yml) exécute
cinq jobs à chaque push sur `main` :

1. **windows** — cross-build du client WinForms historique (win-x64) ;
2. **windows-avalonia** — client Avalonia pour Windows (win-x64, win-arm64)
   + tests Core ;
3. **linux** — tests Core, publication d'un binaire **ELF x64** (vérifié par
   `file` + `readelf`), smoke tests headless et sous Xvfb, archive `tar.gz` ;
4. **linux-packages** — paquets `.deb` et `.AppImage` + smoke test de
   l'AppImage (`--appimage-extract-and-run`) ;
5. **browser** — publication `browser-wasm` (workload `wasm-tools`), bundle
   autonome et **déploiement GitHub Pages**.

## Documentation

- [`spec.md`](spec.md) — cahier des charges du portage Linux
- [`docs/save-format.md`](docs/save-format.md) — format du fichier de
  sauvegarde (offsets, CRC, garanties d'aller-retour)
- [`docs/linux-port-notes.md`](docs/linux-port-notes.md) — notes de portage
  (décisions, différences avec le client Windows)
- [`docs/screen-parity.md`](docs/screen-parity.md) — parité écran par écran
  avec l'éditeur d'origine
- [`docs/validation-report.md`](docs/validation-report.md) — rapport de
  validation croisée

## Crédits et origine du code

- Le moteur métier et les données de jeu proviennent de l'éditeur Windows
  **DQ9_Cheat 0.7** (binaire `DQCheat.Patched.0.7.exe`, code décompilé,
  conservé dans `DQ9_Cheat/` pour référence). Ce dépôt n'est pas affilié à
  l'auteur d'origine.
- Interface reconstruite avec [Avalonia UI](https://avaloniaui.net/) 12,
  runtime [.NET 10](https://dotnet.microsoft.com/).
- *Dragon Quest IX: Sentinel of the Starry Skies* est une marque de
  Square Enix. Ce projet d'outillage communautaire n'est pas affilié à
  Square Enix.
