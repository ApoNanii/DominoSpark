# CasualStudioGame — Mémoire rapide (ANTIGRAVITY / AGENTS)

Projet de jeu mobile casual / hybrid-casual développé en autonomie sous **Unity 6 (`6000.7.1f1`)**, URP 2D léger, format **Portrait (9:16)**, contrôles tactiles à un doigt, cible **Web (Safari iPhone)** et mobile Android/iOS.

## Documentation du projet
- `docs/BRIEF.md` : brief intégral de mission et contraintes.
- `docs/JEU.md` : concept, boucle de jeu, bible de direction artistique, architecture des niveaux.
- `docs/ETAT.md` : état courant (fait, en cours, à faire, bugs connus).
- `docs/PIPELINE.md` : recettes vérifiées (Unity CLI, Pipeline, WebGL, Nano Banana, Blender, pièges).
- `docs/CONCEPTS.md` : propositions de concepts (Phase 1 si aucune image `jeu.webp` n'est fournie).

## Commandes utiles (Windows PowerShell)
- Serveur de preview LAN (`Builds/`) : `npm.cmd run dev` (ou `node scripts/dev-server.mjs`) — sert `Builds/` sur `http://<IP-LAN>:8080/`.
- Statut de l'éditeur Unity : `unity status --project-path "C:\Users\Metin\.gemini\antigravity\scratch\CasualStudioGame" --format json`
- Console Unity : `unity command console status --project-path "C:\Users\Metin\.gemini\antigravity\scratch\CasualStudioGame"`
- Play Mode : `unity command editor.playmode start` / `stop` (toujours laisser hors Play Mode en fin de tâche).
- Build WebGL : uniquement sur demande explicite (« génère un build ») via `Studio.Editor.WebBuildTool.BuildWebGLVersion(N)`.

## Règles clés
- Ne jamais générer un build Web (`Builds/Build vN/`) sans demande explicite (hors v0 préflight).
- Ne jamais écraser un build existant ; `Builds/` reste hors Git ; chaque build est commité + taggé `build-vN`.
- Assets 2D : prompts Nano Banana à fournir à l'utilisateur (fond blanc uni, sans ombre portée) → dépôt dans `Assets/Sprites/Raw/` ou `Assets/Sprites/`.
- Audio : sons CC0 dans `Assets/Audio/` via `AudioManager`.
