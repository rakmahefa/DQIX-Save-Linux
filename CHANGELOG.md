# Changelog

Les changements notables de ce projet sont documentés dans ce fichier.

Le format s'inspire de [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/) ;
la version suit celle du client d'origine (0.7.0, suffixée du numéro de run CI
pour les paquets Debian/AppImage).

## [Non publié]

### Ajouté

- `README.md` — documentation complète du projet (essai en ligne, installation
  Linux, utilisation, compilation, architecture, CI).
- `CHANGELOG.md` — ce fichier.

### Réparé — entrées souris/clavier au démarrage (2026-12-07)

Signalement utilisateur sur la version Linux x64 : la fenêtre apparaît,
mais le bouton « Open a save file… » du premier écran n'est pas cliquable et
le raccourci Ctrl+O ne fait rien. Reproduit sur banc X11 réel (Xvfb) : **toutes
les liaisons de l'interface restaient mortes au démarrage** — le bouton
s'affichait avec le pseudo-état `:disabled` (texte grisé, clic sans effet),
les commandes du menu File étaient grisées, la radio Block 1 décochée et un
« ● Unsaved changes » fantôme s'affichait en barre d'état. Cause racine (3
correctifs, un commit chacun) :

1. **Liaisons mortes** : `MainWindow` posait le modèle de vue uniquement sur
   la fenêtre ; la valeur était héritée silencieusement par la vue hébergée
   (`MainView`) sans jamais lever `DataContextChanged` sur elle, donc les
   liaisons compilées (portée `x:DataType` de `MainView.axaml`), évaluées une
   seule fois au chargement XAML contre un contexte nul, restaient à leur
   valeur par défaut. La tête navigateur, qui pose le contexte directement sur
   `MainView`, était épargnée. Correctif : `Root.DataContext` est posé dans le
   constructeur comme le fait la tête navigateur (5122c2d).
2. **Raccourcis non enregistrés** : `MenuItem.InputGesture` n'affiche que le
   libellé du raccourci ; aucun `KeyBinding` n'existait. Avalonia ne parcourt
   les `KeyBinding` que de l'élément focalisé — ou du `TopLevel` quand rien
   n'a le focus, l'état au démarrage. Les gestes Ctrl+O / Ctrl+S /
   Ctrl+Shift+S / Ctrl+Z / Ctrl+Y (parité avec le client WinForms d'origine,
   `MainWindow_KeyDown`) sont donc enregistrés sur la fenêtre *et* sur la vue
   hébergée ; le premier match marque l'événement traité, aucun double
   déclenchement (3ca2044).
3. **Sélecteur de fichiers introuvable** : sur des sessions minimales (ni
   portail xdg-desktop-portal, ni repli GTK), `StorageProvider` lève une
   exception dans la commande asynchrone. Un dialogue de saisie manuelle du
   chemin (« Enter a file path… ») prend le relais pour ouvrir/enregistrer,
   et `OpenAsync`/`SaveAsAsync` signalent l'échec en barre d'état au lieu de
   mourir silencieusement — la tête navigateur (interpréteur JS) est couverte
   aussi (f655873).

Vérification : suite de tests 136/136, harnais `DQ9_SMOKE` (moteur), `DQ9_SMOKE_UI`
et `DQ9_SMOKE_SHOTS` verts ; sur banc X11 réel, clic du bouton et Ctrl+O
ouvrent tous deux le sélecteur de fichiers.

### Étudié — performance de la navigation (2026-12-07)

L'application est perçue comme lente (~2 s) à chaque clic, menu et changement
de paramètre, surtout dans la version navigateur. Investigation menée sur un
banc headless (Skia réel, build Release) avec une sauvegarde utilisateur
réelle ; chiffres natifs, à multiplier par 10 à 50 pour WebAssembly :

| Mesure | Natif | Estimation WASM |
|---|---|---|
| Ouvrir le fichier (moteur) | 0,2 ms | négligeable |
| `Screens.RefreshAll()` après ouverture (1er appel) | 112 ms | 1–3 s |
| `Screens.RefreshAll()` suivants (annuler / bloc) | 16 ms | 0,3–0,8 s |
| `window.Show()` + premier layout | 789 ms | plusieurs secondes |
| Changement d'onglet (moyenne, 12 onglets) | 99 ms | 1–2 s |
| Changement d'onglet *Characters* (1 891 visuels) | 147 ms | 2–3 s |
| Changement d'onglet *General* (le plus léger étant *Monsters*) | 101 / 29 ms | 0,3–2 s |
| Ouverture liste déroulante *Items* (1 179 éléments) | 60–120 ms | 0,6–6 s |
| Frappe dans le sélecteur modal (1 180 lignes) | 44 ms puis ~7 ms | 0,5–2 s |

Causes racines identifiées (classées par impact) :

1. **ComboBox non virtualisées.** Le panneau d'éléments par défaut d'Avalonia
   est un `StackPanel` : l'ouverture d'une liste déroulante matérialise *tous*
   les conteneurs. Le sélecteur d'objets de l'onglet Items expose 1 179
   éléments ; l'onglet Characters en ajoute 8 de 40 à ~280 (équipement).
2. **Ré-materialisation des onglets.** Le `TabControl` détruit la vue de
   l'onglet quitté et reconstruit intégralement celui affiché (XAML +
   liaisons + layout) — 99 ms en natif, identique à chaque revisite.
3. **Sélecteur modal non incrémental.** `SearchPickerViewModel.Rebuild()`
   vide puis réajoute ~1 180 lignes à chaque frappe dans le champ de
   recherche.
4. **Service de recherche alloué trop tôt.** Le premier `RefreshAll()` (donc
   la première ouverture de fichier) construit `SearchDataFileService` :
   393 216 objets `SearchDungeonData` + un tampon de 4,7 Mo, même si
   l'utilisateur n'utilise jamais la recherche de grottes.
5. **`RefreshAll()` global.** Chaque annuler/rétablir/changement de bloc
   rafraîchit les 12 écrans, visibles ou non.
6. **Moteur (mineur en natif, sensible en WASM)** :
   `ItemDataList.GetItem` parcourt linéairement la liste (~300 éléments par
   appel) ; chaque lecture `DataValue` passe par
   `Marshal.PtrToStructure` (réflexion) ; `RefreshAll` d'Items relit les
   1 254 emplacements des 10 magasins.

Le moteur métier lui-même est rapide : ouverture 0,2 ms, 10 000 lectures
3,3 ms, 10 000 écritures avec annulation 6 ms, 100 éditions « argent » 0,5 ms.

### Optimisé — correctifs de performance de la navigation

Les six correctifs du plan d'optimisation ont été implémentés, chacun dans un
commit dédié (vérification : suite de tests portée à 136 tests, harnais
headless de captures et smoke pipeline verts) :

- **Sélecteurs virtualisés** : les grandes `ComboBox` sont remplacées par des
  `AutoCompleteBox` filtrantes (sélecteur d'objets de l'onglet Items et les
  huit sélecteurs d'équipement de Characters), et l'onglet Items n'expose
  plus que la liste du magasin courant au lieu des 1 179 objets fusionnés
  (f872e3b).
- **Vues d'onglets conservées** : cache de pages paresseux — chaque écran
  est matérialisé une seule fois, à sa première visite, puis gardé en vie
  (`TabItem` explicites + `LazyView`) ; la revisite d'un onglet ne coûte plus
  qu'une passe de layout (153ed70).
- **Sélecteur incrémental** : le sélecteur modal filtre les lignes déjà mises
  en cache (ajouts/retraits minimaux) au lieu de vider et réajouter ~1 180
  lignes à chaque frappe, avec un délai anti-rebond de 200 ms côté fenêtre
  (3367ecc).
- **Service de recherche paresseux** : la base `SearchDataFileService`
  (393 216 entrées + 4,7 Mo) est construite une seule fois, en tâche de fond,
  à la première visite de l'onglet *Map search* (ou à la génération du cache) ;
  plus aucune construction sur le fil UI (71e80cc).
- **`RefreshAll()` ciblé** : annuler/rétablir/changement de bloc/copie de bloc
  ne rafraîchit que l'écran actif ; les écrans masqués, marqués périmés, se
  rafraîchissent à leur activation (80e5ae8).
- **Moteur** : index par dictionnaire pour `ItemDataList.GetItem` (recherche
  O(1) par valeur et par type au lieu d'un parcours linéaire de ~300 entrées)
  et lectures/écritures directes (`Unsafe.Read`/`Unsafe.Write`) à la place du
  marshalling par réflexion `Marshal.PtrToStructure`/`StructureToPtr` — gains
  importants sur WebAssembly (7b7fdf0).

## [0.7.0] - 2026-12-06

Version initiale : portage Linux natif et navigateur de l'éditeur DQ9_Cheat 0.7.

### Ajouté

- **`src/DQ9.Core`** — moteur métier portable extrait du client Windows :
  format de sauvegarde (signature, CRC32 doubles, blocs 1/2 intermission),
  couche `DataValue` avec annuler/rétablir, données de jeu (objets, métiers,
  quêtes, monstres, titres, cartes au trésor), encodage DQ9, recherche de
  grottes multi-cœurs avec cache disque atomique (`~/.cache/dq9-save-editor/`).
- **`src/DQ9.Avalonia`** — application de bureau Avalonia 12 (MVVM sans
  toolkit externe) : 12 onglets d'édition en parité avec le client d'origine,
  validation à la saisie (`INotifyDataErrorInfo`), sélecteurs recherchables,
  barre d'état avec gravité, annuler/rétablir, copie de bloc, harness
  headless (`DQ9_SMOKE`, `DQ9_SMOKE_UI`, `DQ9_SMOKE_SHOTS`).
- **`src/DQ9.Avalonia.Browser`** — tête WebAssembly : ouverture du fichier
  via sélecteur du navigateur, enregistrement par téléchargement, tout
  fonctionne côté client.
- **`tests/DQ9.Core.Tests`** — 108 tests xUnit : encodage, format
  (aller-retour octet par octet), édition, validation, parité des écrans,
  recherche de cartes, chemins XDG.
- **CI `.github/workflows/linux-build.yml`** — cinq jobs : cross-build du
  client WinForms historique, client Avalonia Windows (x64/ARM64), Linux
  natif (tests + binaire ELF vérifié + smoke tests + tar.gz), paquets
  Debian/AppImage (avec smoke test AppImage), navigateur (bundle WASM +
  déploiement GitHub Pages).
- **Packaging** — scripts `pack/linux/build-deb.sh` et
  `pack/linux/build-appimage.sh`.
- **Documentation** — `spec.md` (cahier des charges P0–P7),
  `docs/save-format.md`, `docs/linux-port-notes.md`,
  `docs/screen-parity.md`, `docs/validation-report.md`.

### Réparé

- **Démarrage sans fenêtre sur Linux x64** : `App.axaml.cs` ne créait jamais
  de `MainWindow` ; le processus démarrait sans fenêtre et restait zombie.
  La fenêtre est désormais affichée sur le desktop lifetime classique
  (96a59a4).
- **Diagnostics de démarrage** : les erreurs fatales sont journalisées sur
  `stderr` (avec indication X11/XWayland) et `DQ9_DEBUG=1` renvoie les
  journaux Avalonia vers le terminal (96a59a4).
- **CI navigateur — `NETSDK1147` (workload `wasm-tools-net10`)** : les
  runners préinstallent le SDK .NET 11, qui écrasait silencieusement l'épingle
  10.0.100 ; ajout d'un `global.json` à la racine (bande 10.0.x), épinglage
  de chaque job, installation du workload `wasm-tools` avant la publication,
  `pipefail` sur l'étape de publication (le pipeline `| tee` avalait le code
  de sortie) et contrôles fatals du bundle et du site Pages au lieu de
  déployer un site vide (96a59a4 et commits précédents cf6b6ca, 52bd187,
  d13ffce, 7831853).
