# État du projet — Domino Spark

## Fait
- **Phase 0 (Préflight)** : Unity `6000.7.1f1` URP 2D + Unity CLI `1.4.0` + `com.unity.pipeline` `1.2.0`, build préflight `Builds/Build v0`, serveur LAN `npm.cmd run dev`, template PWA Portrait 9:16 avec safe areas iPhone, Git initialisé.
- **Phase 1 (Concept & Bible de DA)** : Concept **Domino Spark** validé ; game design complet, palette `DominoPalette`, prompts Nano Banana et architecture des niveaux documentés dans `docs/JEU.md`.
- **Phase 2 (MVP v1 & Release `build-v1`)** :
  - MVP complet vérifié en Play Mode + WebGL `Builds/Build v1/` + APK ARM64 `Builds/Android/DominoSpark-v1.apk` publiés sur GitHub Releases (`build-v1`).
- **Phase 3 — Refonte Studio v2.0 (Carte Blanche, vérifiée en Play Mode live)** :
  1. **Flux d'énergie en temps réel & Ressenti tactile** :
     - Évaluation du circuit en continu à chaque tap (`TileView.SetLiveCircuitState`), pistes lumineuses progressives, halos radiaux sous les tuiles actives, billes de plasma voyageant en continu le long du circuit actif (`SpawnLivePulseBead`), enfoncement tactile au toucher + reflet spéculaire + ondes de tap (`SpawnTouchRipple`), et entrée en vague domino des tuiles à chaque début de niveau.
     - Fond d'horlogerie vivant (`DominoBackdropController`) : nébuleuse radiale réactive au chapitre et au taux de charge du circuit, anneaux d'horlogerie rotatifs, grille PCB en parallaxe douce et poussières lumineuses ambiantes.
  2. **2 Nouvelles Mécaniques & 20 Niveaux conçus à la main (4 Chapitres) + Mode Infini (Niv. 21+)** :
     - **Pont Croisé Isolé (`TileKind.Bridge`, Chapitre III Niv. 11–15)** : deux voies perpendiculaires (`N↔S` surélevée / `E↔W` souterraine) totalement isolées dans le solveur BFS multi-voies, permettant à un faisceau Surcharge Magenta de croiser un faisceau Cyan sans mélange.
     - **Portail Quantique (`TileKind.Portal`, Chapitre IV Niv. 16–20)** : paires de portails liés (Violet canal 1 / Émeraude canal 2) téléportant l'onde électrique à travers le plateau avec arc courbe lumineux Bézier (`SpawnPortalWarpArc`).
     - **30/30 niveaux vérifiés mathématiquement** (1 à 20 faits main + 21 à 30 procéduraux) : 0 niveau trivial, 100 % solvables dans la limite de coups.
  3. **3 Nouveaux Sprites Nano Banana détourés & intégrés** (`Assets/Sprites/Raw/` -> `SpriteImportPipeline` -> `DominoVisualTheme.asset`) : `node_bridge.png`, `node_portal.png`, `tile_crystal_socket.png`.
  4. **VFX Poolés & Supernova (`SparkFxManager.cs`)** : `UnityEngine.Pool.ObjectPool<T>` pour anneaux d'onde, billes de plasma, `ParticleSystem` d'éclats et popups TMP ; arcs électriques brisés multi-segments, flash plein écran, micro hit-stop (`45 ms`) sur le cristal final, zoom caméra dynamique et confettis de victoire.
  5. **Audio Studio enrichi (`AudioManager.cs` + 10 nouveaux/refondus `.wav`)** : clic céramique de précision, carillon progressif de connexion live (`sfx_connect`), passage de pont (`sfx_bridge`), saut de portail (`sfx_portal`), surge Overdrive (`sfx_overdrive`), annulation (`sfx_undo`), carillons d'étoiles (`sfx_star_1..3`), nappe ambiante 12 s sans couture, ducking `-6 dB` en pause, réglages volumes/vibrations/secousses persistés.
  6. **Shell Complet & Rétention (`DominoHudController.cs` + `TutorialHandView.cs`)** :
     - **Écran Titre** sur plateau vivant animé (`RunState.Title`) avec compteur d'étoiles et série max.
     - **Écran Sélection de Niveaux** (grille 4×5 des 20 niveaux codés par couleur de chapitre avec étoiles gagnées + accès **Mode Infini**).
     - **Tutoriel doigt/curseur animé sans texte** au Niveau 1 + bannières toast non bloquantes à l'introduction des nouvelles mécaniques (Niv. 5, 6, 11, 16, 20).
     - **Bouton Annuler (`ANNULER`)** avec pile d'historique, **Série de victoires (`SÉRIE ×1.25 / ×1.5 / ×2`)**, barre de progression de cristaux animée (`Image.Type.Filled`), **Modale Pause & Réglages** (sliders Musique/SFX, toggles Vibrations & Secousses), transitions fondues `0.25 s`, et **4 hooks `MonetizationHooks.cs` préservés désactivés (`monetizationEnabled = false`)**.
  7. **Qualité & Console** : `0` erreur de compilation, `0` warning Unity `6000.7` (y compris correction `WebBuildTool.cs` `AndroidApiLevel26`), Play Mode live vérifié (`Time.frameCount`), captures 9:16 HDR scorées + passe de polish exécutée, éditeur laissé **hors Play Mode**.
- **Build Android APK v2 & Release GitHub (`build-v2`)** :
  - `Builds/Android/DominoSpark-v2.apk` (Android IL2CPP ARM64 Portrait) compilé, listé dans `Builds/index.html`, et publié sur GitHub Releases (`ApoNanii/DominoSpark`, tag `build-v2`), avec `Builds/` maintenu hors de Git.

## En cours
- **Phase 3 (Itération)** : Refonte Studio v2.0 livrée en APK `build-v2` — prête pour de nouvelles itérations ou un build WebGL `v2` sur demande.

## À faire
- Build WebGL `Builds/Build v2/` sur demande explicite.

## Bugs connus
- Aucun (`0` erreur console, `0` warning).
