# DOMINO SPARK — Game Design & Bible de Direction Artistique

## 1. Vision & Promesse Studio
- **Titre** : **Domino Spark**
- **Genre** : Puzzle hybride-casual de réactions en chaîne électro-mécaniques (Portrait 9:16, 2D pure + Bloom URP).
- **Règle des 3 secondes** : Une **Source Ambre** en bas/bord, des **Cristaux éteints** sur le plateau, des **Tuiles en céramique** entre les deux. Tape une tuile pour la pivoter de `90°`, ferme le circuit et regarde l'onde électrique illuminer tous les cristaux en cascade musicale.
- **Contrôle unique (1 doigt)** :
  - **Tap sur une tuile rotative** : rotation instantanée de `+90°` horaire (`-1 coup`) avec rebond *squash & stretch* (`OutBack`) et clic mécanique.
  - **Auto-Spark** : dès que la dernière rotation relie la Source à **tous** les Cristaux du niveau, la Source se charge (`180 ms`) puis déclenche automatiquement la vague **Domino Spark**.
  - **Tap sur le bouton `⚡ SPARK` (ou sur la Source)** : lance à tout moment une impulsion de test gratuite (ne consomme aucun coup) qui parcourt le circuit actuel et grésille aux impasses pour aider visuellement le joueur.

---

## 2. Boucle de jeu & Briques de Gameplay

### Les 8 types de tuiles
| Tuile | Rôle gameplay | Ports actifs (orientation `0°`) | Rotative |
| :--- | :--- | :--- | :---: |
| **1. Source (`Source`)** | Émetteur principal d'énergie ambre/cyan | Nord (`N`) *(orientable par niveau)* | Non (ancre fixe) |
| **2. Conduit Droit (`Straight`)** | Canal rectiligne traversant | Nord + Sud (`N, S`) | Oui *(ou Verrouillé)* |
| **3. Miroir Coude (`Corner`)** | Prisme coudé à `90°` | Nord + Est (`N, E`) | Oui *(ou Verrouillé)* |
| **4. Répartiteur (`Splitter`)** | Divise l'onde en **2 branches simultanées** | Ouest + Nord + Est (`W, N, E`) | Oui *(ou Verrouillé)* |
| **5. Amplificateur (`Overdrive`)** | Carrefour 4 voies qui passe le faisceau en **Surcharge Magenta (`×2`)** | Nord + Est + Sud + Ouest (`N, E, S, W`) | Non (symétrique) |
| **6. Cristal Cible (`Crystal`)** | Objectif à illuminer sur socle octogonal ; capte toute onde pointant vers lui | Omni-récepteur | Non |
| **7. Pont Croisé (`Bridge`)** | Viaduc isolé : `N↔S` surélevé ne touche jamais `E↔W` souterrain (Cyan & Magenta peuvent se croiser !) | 2 voies isolées (`N↔S` et `E↔W`) | Non |
| **8. Portail Quantique (`Portal`)** | Paires liées par canal (Violet `#A970FF` / Émeraude `#36F0B6`) téléportant l'étincelle à distance par arc Bézier | Omni-récepteur & émetteur couplé | Non |

### Modificateur de tuile
- **Tuile Verrouillée (`Locked`)** : entourée d'un cadre rivet bronze/ardoise ; ne tourne pas au tap (petit *shake* + son sourd sans coûter de coup). Sert d'indice structurel dans la déduction du niveau.

### Pression, Victoire, Étoiles & Défaite
- **Objectif visible dès la frame 1** : compteur `Cristaux : 0 / N` + jauge d'étoiles (`★★★`).
- **Pression** : compteur de **Coups restants** calibré à partir de la distance minimale exacte `parMoves` du niveau :
  - `★★★` : terminé avec `>= 3` coups restants (ou `<= parMoves + 2`).
  - `★★☆` : terminé avec `1–2` coups restants.
  - `★☆☆` : terminé sur le dernier coup (`0` coup restant au moment de l'Auto-Spark).
- **Défaite (`Out of Moves`)** : si `movesLeft == 0` et que tous les cristaux ne sont pas reliés → appel de `MonetizationHooks.OnOutOfMoves()` puis affichage de l'écran *Court-Circuit* (bouton **Recommencer** immédiat + bouton hook **+3 Coups**).

---

## 3. Bible de Direction Artistique (2D Horlogerie Lumineuse)

### Intention visuelle
Un objet de design industriel précieux entre *Monument Valley*, * Braun / Teenage Engineering* et l'horlogerie lumineuse : fond ardoise nuit profond qui fait ressortir des tuiles en céramique claire mate aux bords chanfreinés, traversées par des faisceaux néon cyan et magenta sublimés par un **Bloom URP** doux.

### Palette fixe (`DominoPalette`)
| Rôle | Nom | Hex | Usage |
| :--- | :--- | :--- | :--- |
| Fond principal | **Slate Night** | `#0F1526` | Arrière-plan caméra & vignette douce |
| Plateau / Châssis | **Deep Chassis** | `#1A233D` | Cadre encastré du plateau & slots vides (`#151D33`) |
| Céramique Tuile | **Matte Ceramic** | `#EDF2FA` | Corps des tuiles rotatives (`#D5DFEE` ombre chanfrein) |
| Tuile Verrouillée | **Locked Slate** | `#2B3654` | Tuiles fixes rivetées (accents bronze `#C9935B`) |
| Source Énergie | **Spark Amber** | `#FFB347` | Cœur de la Source & bouton `⚡ SPARK` |
| Faisceau Standard | **Electric Cyan** | `#3BE8FF` | Canaux alimentés, faisceau principal, halo indice |
| Surcharge / Cristal | **Overdrive Magenta** | `#FF4D8D` | Cristaux illuminés, faisceau amplifié `×2`, surcharge finale |
| Cristal Éteint | **Dormant Quartz** | `#465378` | Cristal en attente d'énergie |
| Texte & UI | **Crisp Frost** | `#F4F7FF` | Typographie HUD (`#8E9CC0` secondaire) |

### Discipline 2D & Lisibilité
- **Résolution uniforme** : tous les sprites Nano Banana générés en carré haute définition, détourés proprement et importés à `100 PPU` (max `1024px`, compressés).
- **Silhouettes immédiates** : les pistes internes des tuiles sont larges (24 % de la largeur de tuile), sombres au repos (`#283350`) et s'embrasent en Cyan HDR / Magenta HDR lors de l'onde Domino Spark.
- **Post-Processing URP léger (compatible Web/Mobile)** :
  - HDR activé sur `UniversalRP.asset`.
  - `Bloom` global : `threshold = 0.85`, `intensity = 1.1`, `scatter = 0.65` (aucun MotionBlur, FilmGrain ou DepthOfField).
  - `Vignette` subtile : `intensity = 0.20`, `smoothness = 0.45`.

---

## 4. Liste des Prompts Nano Banana (`Assets/Sprites/`)

Style commun injecté sur chaque prompt :
> *2D mobile game icon sprite, top-down orthographic view, clean geometric vector illustration, matte ceramic and glowing neon glass aesthetic, crisp edges, centered, isolated on pure solid white background `#FFFFFF`, no drop shadow, no text, no watermark.*

1. `tile_base.png` — Rounded square matte off-white ceramic tile base with subtle inner bevel, sleek minimalist industrial design (`#EDF2FA`), pure solid white background `#FFFFFF`, no outer drop shadow.
2. `tile_locked.png` — Rounded square dark metallic slate tile frame (`#2B3654`) with four small warm bronze corner rivets (`#C9935B`), top-down 2D game sprite, pure solid white background `#FFFFFF`, no drop shadow.
3. `node_source.png` — Glowing amber-gold hexagonal energy core (`#FFB347`) set in a dark metallic ring with a bright directional emitter nozzle pointing up, top-down 2D game sprite, pure solid white background `#FFFFFF`, no drop shadow.
4. `node_crystal_off.png` — Dormant faceted geometric quartz crystal gem in cool muted indigo-slate (`#465378`) with subtle internal facets, top-down 2D game sprite, pure solid white background `#FFFFFF`, no drop shadow.
5. `node_crystal_on.png` — Radiant faceted magenta-pink energy crystal gem (`#FF4D8D`) with bright glowing white-pink core facets, top-down 2D game sprite, pure solid white background `#FFFFFF`, no drop shadow.
6. `node_overdrive.png` — Sleek circular neon magenta-cyan energy amplifier core (`#FF4D8D` and `#3BE8FF`) with four cardinal metallic prongs, top-down 2D game sprite, pure solid white background `#FFFFFF`, no drop shadow.
7. `fx_spark_star.png` — Clean 4-point diamond star flare particle in pure white (`#FFFFFF`) on solid black or alpha-ready crisp shape (généré en PNG transparent pour particules/halos).
8. `icon_star.png` — Crisp geometric rounded 5-point golden star badge (`#FFC947`) with subtle highlight facet, 2D UI icon, pure solid white background `#FFFFFF`, no drop shadow.

---

## 5. Architecture des Niveaux & Progression (v2.0)

1. **20 niveaux conçus à la main & vérifiés algorithmiquement** (`LevelDatabase.cs`) répartis en **4 Chapitres** :
   - **Chapitre I — Horlogerie Cyan (Niv. 1–5)** : Apprentissage fluide avec curseur tactile animé au Niveau 1, introduction des Miroirs, Splitters et Tuiles Rivetées (Niv. 5).
   - **Chapitre II — Surcharge Magenta (Niv. 6–10)** : Introduction de l'Amplificateur Overdrive `×2` (Niv. 6), cascades multi-branches jusqu'à 5 cristaux (Niv. 10).
   - **Chapitre III — Viaducs Isolés (Niv. 11–15)** : Introduction du **Pont Croisé (`Bridge`)** permettant à des branches Cyan et Magenta de se croiser sans contact.
   - **Chapitre IV — Singularité Quantique (Niv. 16–20)** : Introduction des **Portails Quantiques (`Portal`)** simples et doubles (Violet + Émeraude), culminant sur la finale 6 cristaux *Symphonie Nova* (Niv. 20).
2. **Mode Infini dès le Niveau 21 (`ProceduralLevelGenerator`)** :
   - Génère un arbre couvrant aléatoire déterministe (seedé par numéro de niveau) depuis la Source vers `4–6` Cristaux sur une grille `5×6`, 100 % garanti solvable.
3. **Progression, Écran Titre, Sélection & Série (`PlayerPrefs`)** :
   - Écran Titre sur plateau vivant, Sélection des 20 niveaux + Mode Infini avec étoiles gagnées, bouton `ANNULER` (Undo), et multiplicateur de **Série de victoires** (`×1.25`, `×1.5`, `×2.0`).

---

## 6. Design Sonore (Gamme Pentatonique & Électro-Mécanique)
Tous les clips `.wav` dans `Assets/Audio/` sont en Mono 44.1 kHz avec enveloppe anti-clic (`5 ms`), compatibles WebGL Safari iPhone et remplaçables à chaud par n'importe quel fichier CC0 :
- `sfx_rotate.wav` : clic mécanique céramique court + résonance douce (`±6 %` pitch aléatoire).
- `sfx_locked.wav` : toc métallique mat sourd quand on tape une tuile verrouillée.
- `sfx_spark_launch.wav` : impulsion électrique montante au départ de la Source.
- `sfx_crystal_1.wav` à `sfx_crystal_6.wav` : carillons cristallins accordés sur la **gamme pentatonique majeure de Do** (`C5, D5, E5, G5, A5, C6`) — chaque cristal touché dans la vague joue la note suivante de la gamme !
- `sfx_fizzle.wav` : petit grésillement doux si un test `⚡ SPARK` s'arrête dans une impasse.
- `sfx_win_chord.wav` : arpège majeur lumineux de victoire + résonance harmonique.
- `sfx_out_of_moves.wav` : descente douce à deux notes (court-circuit sans agressivité).
- `sfx_ui_tap.wav` : micro-clic tactile d'interface.

---

## 7. Hooks Monétisation (`MonetizationHooks.cs`)
Composant propre avec `monetizationEnabled = false` par défaut (aucun SDK publicitaire actif, 0 blocage) exposant :
- `OnHintRequested()` : oriente automatiquement une tuile mal alignée vers son angle solution et la verrouille avec un halo cyan.
- `OnOrganizeAllRequested()` : aligne automatiquement jusqu'à 3 tuiles clés du circuit avec animation en cascade.
- `OnOutOfMoves()` : appelé quand `movesLeft == 0` hors victoire ; permet d'accorder `+3 coups` (mode test gratuit tant que `monetizationEnabled == false`).
- `OnLevelComplete()` : appelé à la fin de la cascade victorieuse avec le numéro de niveau, le score et les étoiles gagnées.
