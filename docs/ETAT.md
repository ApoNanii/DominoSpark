# État du projet — Domino Spark

## Fait
- **Phase 0–2 (Préflight, MVP v1 & Refonte v2)** : Pipeline Unity `6000.7.1f1` URP 2D + Bloom HDR, PWA WebGL `Build v1`, APK `build-v1` et `build-v2`.
- **Phase 3 — Refonte Totale v3.0 (*Block Blast × Domino Spark*, inspirée des hits #1 App Store / Google Play 2025–2026)** :
  1. **Nouvelle boucle ultra-addictive (1 doigt, Drag & Drop)** (`BlockBlastController.cs`, `BlockShapes.cs`) :
     - Grille **8×8** avec 3 pièces polyominos brillantes (20 formes équilibrées + spawner intelligent qui garantit des placements jouables).
     - **Drag & Drop fluide avec décalage pouce (`+1,35 u`)** pour ne jamais cacher la pièce, **aperçu fantôme aimanté** et **pré-illumination dorée** des lignes/colonnes prêtes à exploser avant même de relâcher.
     - **Explosions en cascade domino** (bloc par bloc avec éclats colorés, micro-shake et carillons pentatoniques montants).
     - **Blocs Spark Éclairs Dorés (`gem_spark`)** : détruits dans une ligne, ils déclenchent une **réaction en chaîne en croix (`+`)** traversant tout le plateau avec arcs électriques HDR !
     - **Combos (`×2`, `×3`, `×5`…), Mode Fever, Record (`BestScore`) et Niveaux en flux continu** sans couper le rythme.
  2. **Nouvelle Direction Artistique Glossy 3D (Budget 0 €, Nano Banana)** :
     - 6 nouveaux sprites de blocs gemmes 3D biseautés générés via Nano Banana et détourés (`gem_ruby`, `gem_amber`, `gem_emerald`, `gem_sapphire`, `gem_amethyst`, `gem_spark`) liés dans `DominoVisualTheme.asset`.
     - Fond Bleu Saphir Royal lumineux + cadre doré chanfreiné + UI épurée avec **boutons 3D glossy** (`BlockBlastHudController.cs`).
  3. **4 Hooks Monétisation préservés désactivés** (`MonetizationHooks.cs`, `monetizationEnabled = false`) : `OnHintRequested` (aperçu du meilleur coup IA), `OnOrganizeAllRequested` (`BOMBE 3×3`), `OnOutOfMoves` (`CONTINUER / REVIVE 4×4`), `OnLevelComplete` (passage de niveau).
  4. **Qualité & Releases `build-v3` / `build-v4`** : `0` erreur, `0` warning Unity `6000.7`, Play Mode live vérifié (`Time.frameCount`), captures 9:16 inspectées, nouvelle icône d'application custom 3D glossy (`app_icon.png` en Default + Android Adaptive 3 couches), Unity laissé hors Play Mode, APK `Builds/Android/DominoSpark-v4.apk` compilé et publié sur GitHub Releases (`ApoNanii/DominoSpark`, tag `build-v4`).

## En cours
- **Phase 3** : v3.0 + icône app custom publiée en APK (`build-v4`) — prête pour installation et retours.

## Bugs connus
- Aucun (`0` erreur console, `0` warning).
