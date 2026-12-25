# Domino Spark — Mémoire rapide (ANTIGRAVITY / AGENTS)

Jeu mobile puzzle hybride-casual **Domino Spark (v2.0 Studio)** développé sous **Unity 6 (`6000.7.1f1`)**, URP 2D + Bloom HDR léger, format **Portrait (9:16)**, jouable à **un doigt**, compatible **Web (Safari iPhone)** et mobile Android/iOS.

## Documentation du projet
- `docs/BRIEF.md` : brief intégral de mission et contraintes.
- `docs/JEU.md` : game design complet de **Domino Spark**, boucle de jeu, bible de DA (`DominoPalette`), prompts Nano Banana, design sonore pentatonique, architecture des 20 niveaux (4 chapitres + Mode Infini).
- `docs/ETAT.md` : état courant (fait, en cours, à faire, bugs connus).
- `docs/PIPELINE.md` : recettes vérifiées (Unity CLI, Pipeline, WebGL, détourage auto Nano Banana, génération WAV Node.js, pièges résolus).
- `docs/CONCEPTS.md` : historique des 3 concepts proposés en Phase 1.

## Architecture C# (`Assets/Scripts/`)
Un seul `MonoBehaviour` par fichier `.cs` (requis pour la fiabilité des builds WebGL/Mobile) :
- `DominoPalette.cs` : tokens couleurs fixes (y compris accents par chapitre, portails Violet/Émeraude) + `ProceduralSprites` (formes primitives, `SoftGlow`, `RoundedOutline`, `PointerCursor`).
- `Ease.cs` : courbes `OutCubic`, `OutBack`, `InOutQuad`, `OutElastic` + `Tween` coroutine (temps non scalé par défaut).
- `CircuitTypes.cs` : 8 types de tuiles (dont `Bridge` isolé N-S/E-W et `Portal` quantique par canal), masques directionnels `DirMask`, solveur BFS multi-voies `CircuitRules.Evaluate()`.
- `LevelDatabase.cs` : **20 niveaux faits main** (4 chapitres : Horlogerie, Surcharge, Viaducs, Singularité) + générateur procédural infini (Niveau 21+), 100 % garantis solvables.
- `DominoVisualTheme.cs` : `ScriptableObject` reliant les 11 sprites Nano Banana (`Assets/Settings/DominoVisualTheme.asset`).
- `DominoBackdropController.cs` : fond 2D d'horlogerie vivant (nébuleuse réactive au taux de charge, anneaux rotatifs, grille PCB parallaxe, poussières lumineuses).
- `TutorialHandView.cs` : guide tactile animé sans texte au Niveau 1 (disparaît dès le premier tap).
- `TileView.cs` : rendu 2D d'une tuile (sprites Nano Banana + pistes usinées + flux d'énergie live + voies de pont indépendantes + vortex de portail + socle cristal + squash tactile + reflet spéculaire + entrée domino).
- `SparkFxManager.cs` : VFX poolés (`UnityEngine.Pool.ObjectPool`) — arcs électriques multi-segments, arcs courbes Bézier de portails, billes de plasma live, anneaux d'onde, confettis, popups TMP, flash écran, micro hit-stop, zoom & shake caméra.
- `AudioManager.cs` : banque `.wav` (`Assets/Resources/Audio/`) + synthèse pentatonique de secours (`C5..C6`), ducking `-6 dB` en pause, réglages volumes/vibrations/secousses persistés.
- `MonetizationHooks.cs` : façade propre désactivée (`monetizationEnabled = false`) exposant `OnHintRequested()`, `OnOrganizeAllRequested()`, `OnOutOfMoves()`, `OnLevelComplete()`.
- `DominoBoardController.cs` : propriétaire unique de l'état de partie (`RunState`: Title/Ready/Playing/Paused/Sparking/Won/OutOfMoves), input 1 doigt (`Pointer.current`), flux live continu, Undo, Win Streak, sauvegarde `PlayerPrefs`.
- `DominoHudController.cs` : shell complet uGUI `ScreenSpaceCamera` + `Screen.safeArea` (Écran Titre, Sélection 20 niveaux + Infini, HUD avec barre cristaux animée, Toast mécanique, Pause/Réglages, Victoire Star-Stamp, Court-Circuit, transitions fondues).

## Commandes utiles (Windows PowerShell)
- Serveur de preview LAN (`Builds/`) : `npm.cmd run dev` (`http://localhost:8080/` et IP LAN).
- Reconstruire la scène depuis l'éditeur : menu `Tools > Studio > Build Domino Spark Scene`.
- Retraiter des sprites Nano Banana bruts (`Assets/Sprites/Raw/`) : menu `Tools > Studio > Process Nano Banana Sprites`.
- Générer un build WebGL `Builds/Build vN/` ou APK : **uniquement sur demande explicite** via `Studio.Editor.WebBuildTool`.
