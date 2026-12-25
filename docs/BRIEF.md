# Mission

Tu vas créer, en autonomie, un jeu mobile sur Unity : viral, addictif, dans l'esprit des jeux casual / hybrid-casual. Traite-le comme le vrai jeu d'un studio, pas comme une démo. J'en documente la création.

Je veux intervenir le moins possible. Tu peux me solliciter à deux moments : le préflight (connexions et validations) et la validation du concept/design. En dehors de ça, ne me pose pas de question : tranche, note ta décision dans tes docs et avance.

Commence par enregistrer ce brief tel quel dans `docs/BRIEF.md`.

# Déroulé

0. Préflight. Vérifie chaque chaîne de bout en bout avec un test minimal :
   - **Unity** (compiler, Play mode, capture d'écran).
   - **Build Web / Preview** d'une scène vide servi par `npm run dev` et ouvert dans le navigateur.
   - **Génération visuelle** (workflow prêt pour importer mes sprites générés avec **Nano Banana**).
   - **Blender local** (vérifier qu'il est accessible uniquement si le jeu a besoin de 3D ; sinon rester en 2D pure pour économiser du temps et des coûts).
   - **Git** (initialisé avec un `.gitignore` propre pour Unity).
   Si quelque chose exige une action de ma part, regroupe toutes tes demandes en un seul message.

1. Étude rapide & Direction artistique (ou validation de mon image de référence `jeu.webp`).
   - Si j'ai fourni une image de référence, pars directement de celle-ci pour rédiger la **bible de DA** et valider que le jeu reste : compris en 3 secondes, jouable à un doigt, satisfaisant à regarder, avec peu d'assets à produire.
   - Si aucune image n'est fournie, propose 3 concepts originaux (sans cloner une tendance saturée) dans un document clair (`docs/CONCEPTS.md`) ou un fichier `.pptx` générable localement, puis arrête-toi et attends mon choix.

2. Base jouable (MVP). Une fois le concept validé, avance de bout en bout jusqu'à une base jouable testée en Play mode :
   - Ordre : **boucle de jeu jouable en formes primitives d'abord**, puis intégration des sprites **Nano Banana**, puis **« juice »** (feedbacks, animations, particules, sons libres de droits/CC0).
   - Prévois des hooks C# propres et désactivés pour la future monétisation (`OnHintRequested()`, `OnOrganizeAllRequested()`, `OnOutOfMoves()`, `OnLevelComplete()`).
   - Préviens-moi quand le MVP est prêt.

3. Itération. Je t'envoie des demandes une par une. À chacune : tu implémentes, tu testes, tu mets à jour tes docs.

# Outils & Contraintes (Budget minimal : 0 € supplémentaire)

- **IDE & Agent** : **Google Antigravity** (pas de plugin Claude). Utilise le terminal et l'édition directe des fichiers du projet Unity.
- **Moteur** : **Unity 6** (2D ou 3D selon le jeu), URP léger, textures compressées, pas de VFX Graph ni de compute shaders.
  - Plateforme cible : **Portrait (9:16)**, contrôles tactiles à un doigt (la souris remplace le doigt dans l'éditeur).
  - Compatible **Web (Safari iPhone)** et export mobile Android/iOS plus tard.
  - Rien n'est terminé tant que tu n'as pas vérifié : compilation sans erreur (attention au *Safe Mode* qui coupe la connexion si une erreur traîne), logs console propres, test en Play mode.
  - Quand tu as fini une tâche, dis-le clairement et laisse l'éditeur hors Play mode.
- **Assets 2D** : **Nano Banana** (coût 0 €). Quand tu as besoin d'un visuel, donne-moi une **liste précise de prompts** (fond blanc uni, sans ombre portée, style cohérent basé sur mon image de référence) afin que je les génère et les dépose dans `Assets/Sprites/`. Ne lance pas de générations API payantes sans mon accord.
- **3D (optionnel / local uniquement)** : **Blender** installé sur mon PC (pas de location GPU cloud). Utilise-le uniquement si le projet nécessite de la vraie 3D : modélisation/scripts Python, export FBX propre vers Unity, contrôle sous plusieurs angles.
- **Audio** : Prépare l'intégration audio (`AudioManager`) compatible avec des sons gratuits CC0 (Kenney.nl, Freesound, Pixabay) à déposer dans `Assets/Audio/`.

# Builds

Je réserve les builds aux étapes clés : n'en génère un que quand je le demande.

Quand je dis « génère un build » :
1. Build Web complet dans `Builds/Build vN/`. `N` s'incrémente et on n'écrase jamais un build.
2. Mise à jour de `Builds/index.html`, une page d'accueil qui liste tous les builds.
3. Vérification du build dans le navigateur local au format téléphone (portrait).
4. Commit git du projet et tag `build-vN`. Le dossier `Builds/` reste hors de git.
5. Tu me dis ce qui a changé en trois lignes.

Mets en place un `npm run dev` à la racine : il sert `Builds/` sur le réseau local (pas seulement sur localhost) et affiche l'adresse IP à ouvrir depuis mon téléphone. Les builds Web doivent fonctionner en HTTP simple (compression Gzip et *Decompression Fallback* activés), template PWA et zones sûres (*safe areas*) de l'iPhone respectées.

# Mémoire entre sessions

Chaque session repart de zéro : c'est à toi d'écrire ce dont tu auras besoin pour qu'une nouvelle session reprenne le travail en deux minutes de lecture.

Structure à maintenir :
- `AGENTS.md` (ou `ANTIGRAVITY.md`) à la racine, court : le projet en quelques lignes, les commandes utiles, où trouver le reste (dont `docs/BRIEF.md`).
- `docs/JEU.md` : concept, boucle de jeu, bible de DA, architecture des niveaux.
- `docs/ETAT.md` : fait, en cours, à faire, bugs connus. Réécris-le proprement au lieu d'empiler.
- `docs/PIPELINE.md` : recettes qui marchent (Unity, Nano Banana, Blender si utilisé), pièges rencontrés et raison des choix techniques.

Mets-les à jour aux jalons (fin de phase, build, avant de t'arrêter), pas à chaque action.
