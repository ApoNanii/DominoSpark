# État du projet

## Fait
- **Phase 0 (Préflight) validée à 100 %** :
  - Projet Unity 6 (`6000.7.1f1`, URP 2D `com.unity.template.universal-2d`) + `com.unity.pipeline` (`1.2.0`) créé et compilé sans erreur (`0` erreur, `0` warning).
  - Play mode vérifié en direct (`Time.frameCount` avance, capture d'écran `Screenshots/preflight_playmode.png` validée, éditeur laissé hors Play mode).
  - Build WebGL minimal (`Builds/Build v0`) généré avec compression **Gzip**, **Decompression Fallback** et template **PWA Portrait 9:16** (`MobilePortraitPWA`, safe areas iPhone).
  - Serveur local LAN `npm.cmd run dev` (`scripts/dev-server.mjs`) vérifié : `Builds/index.html` et `Build v0` chargent et rendent la scène Unity 2D dans le navigateur au format portrait (`0` erreur console).
  - Workflow Nano Banana prêt (`Assets/Sprites/Raw/` → `Tools/Studio/Process Nano Banana Sprites` → `Assets/Sprites/` avec `SpriteImportPipeline`).
  - Blender `5.3.1` détecté localement (conservé en réserve : 2D pure privilégiée).
  - Git initialisé avec `.gitignore` propre (excluant `Library/`, `Builds/`, `Temp/`, `Screenshots/`, `*.slnx`, `.vsconfig`) et commit initial effectué.
- **Phase 1 (Concepts)** :
  - Brief enregistré tel quel dans `docs/BRIEF.md`.
  - 3 concepts originaux rédigés dans `docs/CONCEPTS.md` (en attente du choix utilisateur ou d'une image de référence `jeu.webp`).

## En cours
- **Attente de validation utilisateur (Phase 1)** : choix d'un concept dans `docs/CONCEPTS.md` ou fourniture de `jeu.webp`.

## À faire
- Rédiger la bible de DA complète et l'architecture des niveaux dans `docs/JEU.md`.
- Phase 2 (MVP) : boucle de jeu jouable en formes primitives → liste de prompts Nano Banana → intégration sprites → juice + `AudioManager` CC0 + hooks monétisation désactivés.

## Bugs connus
- Aucun.
