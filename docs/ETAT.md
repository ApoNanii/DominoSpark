# État du projet — Domino Spark

## Fait
- **Phase 0 (Préflight)** : Unity `6000.7.1f1` URP 2D + Unity CLI `1.4.0` + `com.unity.pipeline` `1.2.0`, build préflight `Builds/Build v0`, serveur LAN `npm.cmd run dev`, template PWA Portrait 9:16 avec safe areas iPhone, Git initialisé.
- **Phase 1 (Concept & Bible de DA)** : Concept **Domino Spark** validé ; game design complet, palette `DominoPalette`, prompts Nano Banana et architecture des niveaux documentés dans `docs/JEU.md`.
- **Phase 2 (Base jouable — MVP complet et vérifié en Play Mode)** :
  1. **Boucle jouable en primitives** : grille responsive 9:16, rotation `90°` à un doigt (`Pointer.current`), solveur BFS par vagues (`CircuitRules`), Auto-Spark à la fermeture du circuit + bouton `SPARK !` de test libre, 15 niveaux calibrés + générateur procédural infini (niveaux 1 à 25 testés mathématiquement solvables et non triviaux).
  2. **Sprites Nano Banana générés, détourés et intégrés** (`Assets/Sprites/`) : `tile_base`, `tile_locked`, `node_source`, `node_crystal_off`, `node_crystal_on`, `node_overdrive`, `icon_star` + `fx_spark_star`, reliés via `Assets/Settings/DominoVisualTheme.asset`.
  3. **Juice, Post-Processing URP & Audio** : URP HDR + Global Volume (`Bloom` + `Vignette`), faisceaux laser Cyan/Magenta HDR par saut, anneaux d'onde de choc, particules, popups de score flottants (`+120 ♪`, `SURCHARGE ×2`), micro-shake caméra, et 14 fichiers `.wav` Mono 44.1 kHz (gamme pentatonique majeure `C5..C6`, clics céramique, accord de victoire, nappe ambiante) dans `Assets/Audio/` et `Assets/Resources/Audio/`.
  4. **Hooks C# de monétisation propres et désactivés** (`MonetizationHooks.cs`, `monetizationEnabled = false`) : `OnHintRequested()`, `OnOrganizeAllRequested()`, `OnOutOfMoves()`, `OnLevelComplete()` câblés et vérifiés en Play Mode.
  5. **Qualité & Console** : `0` erreur de compilation, `0` warning, `0` erreur runtime en Play Mode, éditeur laissé **hors Play Mode**.
- **Build v1 & Release GitHub APK (`build-v1`)** :
  - `Builds/Build v1/` (WebGL Portrait PWA + Gzip + Decompression Fallback) compilé et vérifié dans le navigateur local (`0` erreur console).
  - `Builds/Android/DominoSpark-v1.apk` (~31,6 Mo, Android IL2CPP ARM64 Portrait) compilé et publié sur GitHub Releases (`ApoNanii/DominoSpark`, tag `build-v1`), avec `Builds/` maintenu hors de Git.
  - `Builds/index.html` mis à jour avec accès direct au Build Web v1 et téléchargement direct de l'APK sur le réseau local.

## En cours
- **Phase 3 (Itération)** : MVP prêt — en attente des retours/demandes d'itération ou d'une demande explicite « génère un build » pour produire `Builds/Build v1/`.

## À faire (idées d'itérations futures selon demandes)
- Génération de `Builds/Build v1/` sur demande explicite de l'utilisateur.
- Nouvelles mécaniques optionnelles sur demande (tuiles ponts croisés sans contact, cristaux chromatiques filtrés, écran de sélection de niveaux, tutoriel doigt animé au Niveau 1).

## Bugs connus
- Aucun (`0` erreur console, `0` warning).
