# Pipeline technique & Décisions

## Environnement vérifié
- **Projet** : `C:\Users\Metin\.gemini\antigravity\scratch\CasualStudioGame`
- **Unity** : `6000.7.1f1` (x86_64) — modules `WebGLSupport`, `AndroidPlayer`, `windowsstandalonesupport`.
- **Unity CLI** : `1.4.0` + package `com.unity.pipeline` `1.2.0` (licence Unity Personal active, conditions acceptées).
- **Node.js / npm** : Node `v26.15.1`, npm `11.21.3`.
- **Git** : `2.56.1.windows.2`.
- **Blender local** : `5.3.1` (`C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`) — **non utilisé** sauf besoin réel de 3D (2D pure privilégiée).

## Recettes qui marchent
### 1. Garder Unity Editor ouvert sous Windows avec Antigravity
Sur Windows, un processus fils lancé par `unity open` dans un shell ponctuel est terminé à la fin de la tâche. Solution validée :
- Lancer `unity open "<project>" --until-ready --format json` suivi de `Wait-Process -Id $res.data.launchedPid` dans une tâche daemon (`IsDaemon: true`).
- Ensuite, toutes les commandes `unity command ... --project-path "<project>"` se connectent instantanément sur le port `7800`.

### 2. Vérification Play Mode (zéro faux positif)
1. `unity command console status` (`consoleErrors: 0`, `compilationFailed: false`).
2. `unity command editor set_auto_tick` + `unity command editor.playmode set_run_in_background`.
3. `unity command editor.playmode start` + `unity status --until-ready`.
4. `unity command job wait -- --condition '{\"member\":\"UnityEngine.Time.frameCount\",\"op\":\"changed\"}' --timeout 10` (prouve que les frames avancent).
5. `unity command capture game_view -- --source camera --output-path Screenshots/<nom>.png`.
6. `unity command editor.playmode stop` (toujours laisser hors Play Mode en fin de tâche).

### 3. Build WebGL Portrait PWA + Preview LAN
- Réglages appliqués par `Assets/Editor/WebBuildTool.cs` (avec `AssetDatabase.SaveAssets()`) :
  - `Portrait`, `540x960`, template `PROJECT:MobilePortraitPWA` (`viewport-fit=cover`, `env(safe-area-inset-*)`, `touch-action: none`).
  - Compression `Gzip` + `decompressionFallback = true` (fonctionne en HTTP simple sur Safari iPhone).
  - `stripEngineCode = true`, `ManagedStrippingLevel.Medium`.
- Serveur LAN : `npm.cmd run dev` (ou `node scripts/dev-server.mjs`) sert `Builds/` sur `0.0.0.0:8080` et affiche l'IP locale (`http://192.168.1.20:8080/`).
- Note : en PowerShell 5.1, utiliser `npm.cmd run dev` (l'ExecutionPolicy bloque `npm.ps1`).
- Note WebGL `.unityweb` : avec `Decompression Fallback`, `loader.js` tente d'abord un chargement direct avant de basculer proprement sur la décompression Gzip JS (ce qui peut apparaître comme une requête annulée dans le moniteur réseau tout en chargeant la scène sans aucune erreur console).

### 4. Workflow Nano Banana (2D)
1. Prompts fournis à l'utilisateur : fond blanc uni (`#FFFFFF`), sans ombre portée, style cohérent.
2. Dépôt des images brutes dans `Assets/Sprites/Raw/` (ou PNG transparents directement dans `Assets/Sprites/`).
3. Menu Unity `Tools > Studio > Process Nano Banana Sprites` (flood-fill bordure sur le blanc + contour doux) → exporte des PNG transparents dans `Assets/Sprites/`.
4. `SpriteImportPipeline` (`AssetPostprocessor`) configure automatiquement chaque sprite : `Sprite (2D and UI)`, `Single`, sans mipmaps, compression `DXT5Crunched` (WebGL) / `ASTC_6x6` (Android/iOS).

### 5. Workflow Audio (CC0)
- Dépôt des fichiers audio gratuits CC0 (Kenney.nl, Freesound, Pixabay) dans `Assets/Audio/`.
- Lecture via un `AudioManager` dédié (sons courts en Mono compressé pour WebGL, sans AudioEffects lourds).
