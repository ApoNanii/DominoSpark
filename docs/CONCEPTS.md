# Propositions de concepts — Phase 1

Trois concepts **originaux**, conçus pour le format mobile **Portrait (9:16)**, **2D pure** (budget 0 €, 8 à 12 sprites Nano Banana max), compris en **3 secondes**, jouables **à un doigt**, et compatibles nativement avec les 4 hooks de monétisation (`OnHintRequested`, `OnOrganizeAllRequested`, `OnOutOfMoves`, `OnLevelComplete`).

> Si tu préfères partir directement de ton image de référence `jeu.webp`, dépose-la simplement dans le projet (ou envoie-la ici) et je bascule directement sur la bible de DA correspondante.

---

## Concept 1 — **BENTO SNAP** *(Recommandé)*
**Genre** : Puzzle d'emboîtement & synergies culinaires (*Cozy Pop Tactical*)

### Boucle de jeu (comprise en 3 secondes)
1. En bas de l'écran, un tapis roulant propose **3 pièces culinaires** (onigiri 1x1, crevette tempura 1x2, tamago 1x1, saumon 2x1, avocat en L…).
2. À un doigt, tu **glisses-déposes** une pièce dans une boîte Bento quadrillée (5x5 puis 6x6).
3. **Le twist original (synergies vivantes)** : chaque ingrédient réagit avec ses voisins dès qu'il est posé :
   - **Citron** placé contre du poisson → double sa valeur avec éclaboussure dorée.
   - **Wasabi** → déclenche un saut *pop* sur les 4 voisins (+bonus combo).
   - **3 pièces identiques connectées** → fusionnent en un plat **Omakase Doré** qui libère 2 cases et remplit la jauge d'étoiles !
4. **Objectif & pression** : remplir la commande du client (ex. 3 étoiles ou 2 plats Omakase) avant d'atteindre `0` coup restant.

### Pourquoi ça peut percer (potentiel viral)
- **Zéro clone saturé** : combine la simplicité tactile d'un *Block Blast* avec le plaisir tactique et sensoriel d'un *Sushi / Bento cozy* où les pièces sont vivantes.
- **Très satisfaisant en vidéo courte** : réactions en chaîne visibles (vapeur, *squash & stretch*, pop musical ascendant) + effet *"j'aurais mis le citron ici !"*.
- **Ultra économique en production** : ~10–12 sprites Nano Banana suffisent pour 50+ niveaux variés (formes de boîtes Bento différentes, commandes variées, cases verrouillées/glaçons).

### Direction artistique (Aperçu)
- **Ambiance** : Bento japonais chaleureux & pop pastel, bois clair laqué, ombres douces en 2D, contours propres et lisibles en petit écran.
- **Palette** : Crème chaud (`#FFF7EA`), bois miel (`#D89C60`), saumon corail (`#FF785A`), matcha frais (`#7BC96F`), or Omakase (`#FFC947`).

### Hooks monétisation natifs
- `OnHintRequested()` : fantôme animé montrant le placement qui déclenche la meilleure synergie.
- `OnOrganizeAllRequested()` : « Ranger la boîte » — compacte automatiquement les pièces existantes pour dégager de l'espace propre.
- `OnOutOfMoves()` : +3 coups / nouvelle tournée de pièces.
- `OnLevelComplete()` : fermeture du couvercle Bento + pluie d'étoiles + bonus.

---

## Concept 2 — **DOMINO SPARK**
**Genre** : Puzzle de réactions en chaîne électro-mécaniques (*Minimalist Juice*)

### Boucle de jeu (comprise en 3 secondes)
1. Un plateau 2D géométrique affiche une **Source**, des **Cristaux cibles** et des tuiles mobiles/rotatives (miroirs, répartiteurs, condensateurs).
2. À un doigt, tu **tapes pour pivoter** ou **glisses pour échanger** les tuiles en un nombre limité de coups.
3. Quand tu appuies sur **SPARK** (ou dès qu'un chemin se ferme), une onde lumineuse traverse tout le plateau en cascade, allume chaque cristal en rythme musical (gamme pentatonique montante) et déclenche une surcharge finale.

### Pourquoi ça peut percer (potentiel viral)
- **Tension puis libération** : le moment où l'impulsion parcourt tout le circuit avec micro-shake + sons cristallins est hypnotique en vidéo courte.
- **Lisibilité instantanée** : aucune règle textuelle, les flèches et faisceaux parlent d'eux-mêmes.
- **Ultra économique** : 8 à 10 sprites géométriques + effets lumineux URP 2D (Bloom léger / traits procéduraux).

### Direction artistique (Aperçu)
- **Ambiance** : Horlogerie lumineuse moderne, fond ardoise profond, pièces en céramique mate et énergie cyan/ambre.
- **Palette** : Ardoise nuit (`#141A2E`), céramique claire (`#EEF2FA`), cyan électrique (`#3BE8FF`), ambre chaud (`#FFB347`), magenta surcharge (`#FF4D8D`).

### Hooks monétisation natifs
- `OnHintRequested()` : verrouille et oriente automatiquement 1 tuile clé.
- `OnOrganizeAllRequested()` : réaligne tout un sous-circuit vers la solution.
- `OnOutOfMoves()` : +3 coups de rotation/échange.
- `OnLevelComplete()` : décharge finale + compteur de perfection.

---

## Concept 3 — **BLOOM JAR**
**Genre** : Puzzle physique d'éclosion & de tri botanique en bocal (*Cozy Physics Merge*)

### Boucle de jeu (comprise en 3 secondes)
1. Un bocal en verre occupe l'écran (9:16) avec des galets, graines colorées et bourgeons soumis à une physique 2D douce.
2. À un doigt, tu **vises et lâches** l'élément suivant (graine, goutte d'eau, engrais solaire) avant la fin de tes coups.
3. **Le twist original (éclosion physique)** : quand une **goutte d'eau** touche une graine, celle-ci **éclôt instantanément** en fleur et repousse physiquement les éléments voisins ; **3 fleurs identiques** qui se touchent fusionnent en **Fleur Royale**, aspirant les pétales autour et faisant descendre le niveau du bocal !

### Pourquoi ça peut percer (potentiel viral)
- **Effet domino physique imprévisible** : l'éclosion qui soulève le bocal crée des combos en chaîne très visuels et rejouables.
- **Esthétique rare sur mobile** : univers terrarium botanique lumineux, apaisant et très "Instagrammable".
- **Peu d'assets** : ~10 sprites Nano Banana (bocal, 4 graines, 4 fleurs, goutte d'eau, soleil, galet).

### Direction artistique (Aperçu)
- **Ambiance** : Illustration botanique fraîche, verre translucide, couleurs printanières douces et nettes.
- **Palette** : Lin clair (`#F7F3E8`), vert sauge (`#7FB685`), corail pivoine (`#F26B7A`), bouton d'or (`#FFD166`), eau limpide (`#5EC8E5`).

### Hooks monétisation natifs
- `OnHintRequested()` : ligne de visée parfaite + halo sur la graine cible.
- `OnOrganizeAllRequested()` : « Secouer & trier le bocal » — regroupe les éléments similaires par couches propres au fond du bocal.
- `OnOutOfMoves()` : +5 lâchers supplémentaires.
- `OnLevelComplete()` : floraison complète du terrarium + confettis de pétales.

---

## Comparatif rapide

| Critère | 1. Bento Snap ⭐ | 2. Domino Spark | 3. Bloom Jar |
| :--- | :---: | :---: | :---: |
| Compris en 3 sec | ★★★★★ | ★★★★★ | ★★★★★ |
| Potentiel viral vidéo | ★★★★★ | ★★★★☆ | ★★★★★ |
| Originalité (hors clones saturés) | ★★★★★ | ★★★★☆ | ★★★★★ |
| Simplicité d'équilibrage niveaux | ★★★★★ | ★★★★★ | ★★★☆☆ (physique) |
| Nombre de sprites Nano Banana | ~10–12 | ~8–10 | ~10 |
| Adéquation aux 4 hooks | ★★★★★ | ★★★★☆ | ★★★★★ |

**Ma recommandation studio** : **Concept 1 — *Bento Snap*** (meilleur ratio originalité / satisfaction tactile / contrôle déterministe des niveaux / potentiel viral / rapidité d'itération en 2D pure).
