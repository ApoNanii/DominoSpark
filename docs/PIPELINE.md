# Pipeline technique & Décisions — Domino Spark

## Environnement vérifié
- **Projet** : `C:\Users\Metin\.gemini\antigravity\scratch\CasualStudioGame`
- **Unity** : `6000.7.1f1` (x86_64) — modules `WebGLSupport`, `AndroidPlayer`, `windowsstandalonesupport`.
- **Unity CLI** : `1.4.0` + package `com.unity.pipeline` `1.2.0`.
- **Node.js / npm** : Node `v26.15.1`, npm `11.21.3`.
- **Git** : `2.56.1.windows.2`.
- **Blender local** : `5.3.1` disponible mais non requis (**Domino Spark** est en **2D pure + Bloom URP** pour un rendu ultra net et un budget nul).

## Recettes qui marchent & Pièges résolus

### 1. Garder Unity Editor ouvert sous Windows
Lancer `unity open "<project>" --until-ready --format json` suivi de `Wait-Process -Id $res.data.launchedPid` dans une tâche daemon (`IsDaemon: true`).

### 2. Recompilation & Refresh de nouveaux scripts C#
Quand des fichiers `.cs` ou des assets sont créés sur disque hors de Unity :
1. Exécuter `unity command asset refresh --project-path "<project>"` (déclenche `AssetDatabase.Refresh()` et la compilation).
2. Attendre `unity status --until-ready` puis vérifier `unity command console status` (`consoleErrors: 0`, `compilationFailed: false`).

### 3. Spécificités Unity 6000.7 (0 Warning)
- Utiliser `Object.FindAnyObjectByType<T>()` au lieu de `FindFirstObjectByType<T>()` (déprécié `CS0618` en 6000.7).
- Décorer toute classe ayant des champs/propriétés statiques mutables (`Instance`, `Cache`) avec `[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]` et `partial` pour satisfaire l'analyseur `UAL0010`/`UAL0013`.
- Ne pas mettre `[Serializable]` sur une classe contenant un tableau 2D `T[,]` (`UAC1009`).
- **Un seul `MonoBehaviour` par fichier `.cs`**, portant exactement le nom du fichier (évite les corruptions de scènes en build WebGL/Mobile).

### 4. Destruction de plateau & Coroutines lors d'un changement de niveau
- `Object.Destroy(boardRoot.gameObject)` ne détruit l'objet qu'en fin de frame : toujours appeler `boardRoot.gameObject.SetActive(false)` immédiatement avant `Destroy(...)` pour éviter toute superposition visuelle sur la frame courante.
- Appeler `StopAllCoroutines()` en tête de `LoadLevel()` pour annuler proprement toute animation ou alignement (`OrganizeSubCircuitRoutine`) en cours sur la grille précédente.

### 5. Détourage automatique Nano Banana (`Assets/Editor/SpriteImportPipeline.cs`)
- Les images Nano Banana sur fond `#FFFFFF` déposées dans `Assets/Sprites/Raw/` sont traitées par `Tools > Studio > Process Nano Banana Sprites` :
  1. Flood-fill depuis les 4 bords limité aux pixels à forte luminance **et** faible saturation (`maxCh - minCh < 0.14`) pour ne jamais mordre sur les reflets colorés internes.
  2. De-spill des pixels de bord semi-transparents (supprime tout halo blanc sur le fond sombre `#0F1526`).
  3. **Auto-trim carré centré (`512×512`)** sur la boîte englobante opaque afin que chaque tuile remplisse exactement sa cellule `1×1` sans marge morte.

### 6. Génération Audio WAV & Outils Scripts sous Windows
- Sur ce poste Windows, `python` pointe vers l'alias Microsoft Store inactif → utiliser **Node.js (`node`)** pour tout script local de génération binaire (`WAV` PCM 16-bit 44.1 kHz, `PNG` alpha, outils build).
- En PowerShell 5.1, utiliser `npm.cmd run dev` (l'ExecutionPolicy bloque `npm.ps1`).
- `Assets/Editor/AudioImportPipeline.cs` force automatiquement le Mono + ADPCM (SFX courts `DecompressOnLoad`) / Vorbis (boucle ambiante `CompressedInMemory`) pour la compatibilité WebGL Safari iPhone.

### 7. Captures 9:16 fidèles (Monde 2D + Bloom URP + HUD uGUI)
Le `Canvas` principal utilise `RenderMode.ScreenSpaceCamera` sur `Main Camera` (`planeDistance = 5`). Un rendu caméra dans une `RenderTexture(720, 1280, DefaultHDR)` capture en une seule passe le plateau 2D, le Bloom HDR URP et l'intégralité du HUD uGUI au vrai ratio téléphone `9:16`.

### 8. Build Android APK (Tablette / Mobile ARM64) & GitHub Releases
- `Studio.Editor.WebBuildTool.BuildAndroidApkVersion(N)` configure `com.aponanii.dominospark`, Portrait verrouillé, `IL2CPP`, `ARM64`, `minSdkVersion = 24`, `buildAppBundle = false`, et génère `Builds/Android/DominoSpark-vN.apk` sans jamais écraser une version existante.
- Le dossier `Builds/` reste intégralement exclu de Git (`.gitignore`), tandis que l'APK est attaché proprement au tag `build-vN` via `gh release create build-vN "Builds/Android/DominoSpark-vN.apk"` sur `https://github.com/ApoNanii/DominoSpark`.
