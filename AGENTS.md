# Domino Spark — Mémoire rapide (ANTIGRAVITY / AGENTS)

Jeu mobile puzzle hybride-casual **Domino Spark** développé sous **Unity 6 (`6000.7.1f1`)**, URP 2D + Bloom HDR léger, format **Portrait (9:16)**, jouable à **un doigt**, compatible **Web (Safari iPhone)** et mobile Android/iOS.

## Documentation du projet
- `docs/BRIEF.md` : brief intégral de mission et contraintes.
- `docs/JEU.md` : game design complet de **Domino Spark**, boucle de jeu, bible de DA (`DominoPalette`), prompts Nano Banana, design sonore pentatonique, architecture des niveaux.
- `docs/ETAT.md` : état courant (fait, en cours, à faire, bugs connus).
- `docs/PIPELINE.md` : recettes vérifiées (Unity CLI, Pipeline, WebGL, détourage auto Nano Banana, génération WAV Node.js, pièges résolus).
- `docs/CONCEPTS.md` : historique des 3 concepts proposés en Phase 1.

## Architecture C# (`Assets/Scripts/`)
Un seul `MonoBehaviour` par fichier `.cs` (requis pour la fiabilité des builds WebGL/Mobile) :
- `DominoPalette.cs` : tokens couleurs fixes + `ProceduralSprites` (formes primitives anti-aliasées).
- `Ease.cs` : courbes `OutCubic`, `OutBack`, `InOutQuad`, `OutElastic` + `Tween` coroutine.
- `CircuitTypes.cs` : types de tuiles, masques directionnels `DirMask`, solveur BFS `CircuitRules.Evaluate()`.
- `LevelDatabase.cs` : 15 niveaux construits sur arbres couvrants + générateur procédural infini (Niveau 16+), 100 % garantis solvables.
- `DominoVisualTheme.cs` : `ScriptableObject` reliant les sprites Nano Banana (`Assets/Settings/DominoVisualTheme.asset`).
- `TileView.cs` : rendu 2D d'une tuile (sprites Nano Banana + pistes usinées + rotation `90° OutBack` + ignition HDR).
- `SparkFxManager.cs` : faisceaux laser HDR, anneaux d'onde de choc, particules étoilées, textes flottants TMP, micro-shake caméra.
- `AudioManager.cs` : banque `.wav` (`Assets/Resources/Audio/`) + synthèse pentatonique de secours (`C5..C6`).
- `MonetizationHooks.cs` : façade propre désactivée (`monetizationEnabled = false`) exposant `OnHintRequested()`, `OnOrganizeAllRequested()`, `OnOutOfMoves()`, `OnLevelComplete()`.
- `DominoBoardController.cs` : propriétaire unique de l'état de partie (`RunState`), input tactile/souris 1 doigt (`Pointer.current`), Auto-Spark & Test-Spark, étoiles, sauvegarde `PlayerPrefs`.
- `DominoHudController.cs` : HUD uGUI `ScreenSpaceCamera` avec `Screen.safeArea` + modales Victoire / Court-Circuit.

## Commandes utiles (Windows PowerShell)
- Serveur de preview LAN (`Builds/`) : `npm.cmd run dev` (`http://localhost:8080/` et IP LAN).
- Reconstruire la scène depuis l'éditeur : menu `Tools > Studio > Build Domino Spark Scene`.
- Retraiter des sprites Nano Banana bruts (`Assets/Sprites/Raw/`) : menu `Tools > Studio > Process Nano Banana Sprites`.
- Générer un build WebGL `Builds/Build vN/` : **uniquement sur demande explicite** (« génère un build ») via `Studio.Editor.WebBuildTool.BuildWebGLVersion(N)`.
