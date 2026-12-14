# Big Pigeon Is Watching — Campagne de 30 jours, v0.9

## Interface « guerre froide »

Le menu principal est un bureau 3D filmé par sa propre caméra (`SpyDesk.cs`, décor dans `SpyDeskSet.cs`, entrées dans `DeskMenu.cs`) : dossier = nouvelle partie, moniteur = sauvegarde, manuel = aide, magnétophone = options, porte = quitter. Le téléphone et la lampe sont décoratifs. Souris ou flèches + Entrée.

En jeu, `SpyKit.cs` fournit deux finitions, `Steel` (console) et `Sheet` (papier). `Use(...)` change la signification des couleurs `ink`, `panel`, `mint`, etc. : un nouvel écran appelle `Cabinet` pour un document ou `Rack` pour une machine.

Polices (SIL OFL) : Saira Stencil One, Courier Prime, Barlow Semi Condensed ; AgencyHangul pour le coréen.

La campagne continue après la première victoire du jour 20. Les jours 21–30 ajoutent dix opérations inédites, chacune avec ses propres objets et règles en trois étapes : clinique des siestes, broyeur à formulaires, frigo en panique, châteaux à défendre, concert, catch, blanchisserie balistique, pompiers, banque de miettes et fête d’autonomie.

Voir [les missions et leurs règles](Expansion-v0.9.md). Le panneau de mission affiche l’étape courante, les profils utiles, la progression du travail et les trois objectifs. La carte et « Voir la scène » suivent le point utile. Les anciennes sauvegardes sont compatibles et leurs choix de campagne sont conservés. Le jour 30 est désormais la dernière opération.


Les nouveaux comportements sont débloqués progressivement pendant la campagne. Les anciens réglages restent dans **Habitudes** ; les nouveaux apparaissent dans **Talents**, avec des profils prêts à utiliser. Une priorité dominante définit le comportement ; le risque règle la manière de l’exécuter.

| Jour | Technologie reçue | Nouveau choix |
| --- | --- | --- |
| 4 | Brico-bec | Paramètre Construction et profil Bâtisseur. La mission demande de construire un premier perchoir. |
| 7 | Bec de combat | Paramètre Combat et profil Combattant, utilisés dans l’escorte de la baguette. |
| 10 | Recyclage urbain | Chaque récolte apporte un matériau. Plans Cantine et Vigie. La mission demande une cantine aux Terrasses. |
| 12 | Secourisme aviaire | Paramètre Entraide et profil Soutien. Chaque branche de la mission demande une intervention auprès d’un partenaire fatigué. |
| 15 | Chantier collectif | Un soutien proche accélère de 40% le travail du bâtisseur. |

Les trois autres technologies sont des recherches facultatives, disponibles dans **Ville > Technologies** : Préfabrication (jour 8, 100 cr), Soins avancés (jour 14, 130 cr), Bec renforcé (jour 16, 160 cr). Elles sont permanentes et sauvegardées. Aucun achat n’est obligatoire pour terminer la campagne.

## Ville 3D

La ville est générée par le code au chargement de la scène (`CitySet.cs` : parc et rues ; `CityStreets.cs` : Mur, immeubles, horizon, circulation). La scène ne contient que le composant `CitySet`. `Mason.cs` assemble les formes en un seul maillage par quartier. Les bâtiments du joueur sont dans `AgencyBuildings.cs`, les personnages et oiseaux dans `PigeonWorld.cs`.

- Textures et ciel : `Art/City`. Matériaux : `Resources/City`, écrits par `Editor/CityMaterials.cs` (menu « Big Pigeon/Rebuild city materials »).
- « Big Pigeon/Rebuild city in scene » remplace la ville, la lumière et le modèle de pigeon sans toucher aux réglages du directeur.
- Le parc va de x -19 à 21 et de z -14 à 17. Rien de solide ne doit être ajouté sur les trajets. Le côté sud reste bas, car les caméras y volent à 8 m de haut.
- L'anneau « Horizon » ferme la vue à 116 m. Les caméras des pigeons voient à 150 m : ne pas réduire cette distance.

## Construction

Un ordre de bâtisseur correspond à **un seul chantier fixe**. Le choix est verrouillé pendant le trajet, puis le pigeon attend une nouvelle consigne une fois le travail terminé. Il ne construit pas automatiquement les deux autres perchoirs du secteur. Choisissez un autre emplacement, utilisez **Choisir un chantier proche**, ou sélectionnez de nouveau le profil **Bâtisseur** pour lancer la construction suivante. Les contours peints au sol sont des emplacements vides ; les échafaudages apparaissent seulement quand un chantier commence réellement.


Dans **Ville > Chantiers**, sélectionnez un pigeon, un plan et un des neuf emplacements de la carte, puis choisissez **Affecter ce bâtisseur**. Le bon secteur et le profil sont appliqués. Le bouton **Choisir un chantier proche** laisse le pigeon choisir un emplacement de son secteur. Changer de secteur abandonne l’affectation à un chantier d’un autre secteur.

Le premier bâtisseur qui commence fixe le plan du chantier et en paie le coût en matériaux. Les contributeurs doivent réellement rejoindre le chantier. Plusieurs bâtisseurs additionnent leur travail sans payer plusieurs fois. Un éclaireur proche accélère déjà le travail de 30% ; le bonus du soutien arrive au jour 15.

- **Perchoir, 4 matériaux** : à moins de 7 m, réduit l’exposition et restaure lentement l’énergie.
- **Cantine, 5 matériaux** : utilise une frite réelle du stock pour rendre 12 points d’énergie, au maximum toutes les dix secondes.
- **Vigie, 6 matériaux** : à moins de 7 m, ajoute un renseignement par analyse et réduit les délais d’attaque de 20%.

Douze matériaux sont fournis par journée, plus deux par niveau d’atelier. Dès le jour 10, chaque récolte peut fournir un matériau supplémentaire, avec une réserve maximale de trente. Les matériaux et installations de terrain durent jusqu’à la fin de la journée ; les bâtiments de ville et recherches restent permanents. Les mouettes proches peuvent abîmer les installations lorsque la menace est forte. Un soutien peut les réparer avec un matériau.

## Combat

Choisissez **Talents > Combattant**, ou montez le paramètre Combat au-dessus des autres priorités. Le pigeon poursuit et frappe automatiquement les canards hostiles révélés, les rivaux et les mouettes proches. Le risque ne choisit plus ce comportement : même un combattant prudent peut se défendre, tandis qu’un explorateur reste chargé de l’exploration. Les humains, les pigeons alliés et les infiltrés encore déguisés ne sont pas des cibles de mêlée.

Le combat consomme de l’énergie et ajoute de l’exposition. Les attaques ont un délai, produisent des impacts et des étoiles comiques. Les équipements automatiques de la ville gardent leurs conditions propres.

Les missions comiques restent présentes : baguette escortée (7), canard déguisé (9), mallette volée (11), roi de la frite (13), gâteau de mariage (18). Elles utilisent maintenant le profil Combattant. Les premiers six jours enseignent toujours l’observation, la récolte, les associations de comportements et les réserves.

## Entraide

Le soutien rejoint un partenaire fatigué ou exposé du même secteur. Avec une frite disponible, il consomme cette frite pour améliorer le soin. Sans nourriture, il dépense davantage de sa propre énergie. Une intervention ne peut se répéter qu’après dix secondes et nécessite un partenaire proche. Sans partenaire à aider, il peut réparer une installation endommagée. Un rappel, une capture ou une énergie insuffisante empêche les interventions.

Les sauvegardes existantes restent lisibles et donnent accès aux technologies correspondant au jour atteint. Pour les anciennes équipes d’explorateurs audacieux, sélectionnez désormais le profil Combattant lorsqu’une attaque est souhaitée.

Les menus, explications et technologies sont disponibles en français, anglais et coréen. Les essais de l’éditeur utilisent des sauvegardes séparées de celles du joueur. Aucun binaire Windows n’est exporté.
