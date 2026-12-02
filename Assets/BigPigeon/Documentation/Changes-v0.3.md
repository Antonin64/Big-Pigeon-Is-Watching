# Version 0.3 — Projet Marée

La campagne forme désormais une enquête suivie sur l'amirale Écume et son réseau de mouettes, racontée par La Huppe. Vingt journées proposent 65 étapes, réparties en quatre actes : découverte des indices, identification du Projet Marée, alliances, contre-offensive.

## Missions et actions du joueur

Les opérations combinent identification de personnes, surveillance par secteur, photos d'objets, filatures avec deux photos espacées de huit secondes, recoupement de deux caméras, décryptage, décisions d'alliance, installation de relais, couverture simultanée, sabotage, défense radio, extraction et exploration.

Le dossier [O] présente la liste des étapes, leurs conditions, l'inventaire commun et les commandes tactiques. La simulation continue pendant sa consultation ; Espace la suspend. Les briefings et bilans gardent la progression narrative. Les décisions modifient le soutien des habitants, la confiance des canards et la pression des mouettes. La finale dispose de quatre conclusions.

Une nouvelle campagne permet de découvrir l'enquête depuis le début. Les sauvegardes antérieures peuvent toujours charger leur journée ; les nouvelles ressources y reçoivent leurs valeurs initiales.

## Gestion

Stock initial : 2 kits relais, 3 charges radio, 2 batteries, 12 provisions.
Les fournitures et les relais inutilisés sont conservés entre les journées.

- Kit relais : 20 crédits ; un relais donne accès aux transmissions.
- Charge radio : 12 crédits ; une impulsion exige en plus 5 crédits et 25 % de menace.
- Batterie : 15 crédits ; rend 45 % d'énergie et réduit l'exposition de l'agent sélectionné.
- Lot de 6 provisions : 18 crédits ; ne compte pas comme un vol de mission.
- Leurre : 6 provisions ; ouvre une fenêtre sûre de 16 secondes.
- Les analyses des éclaireurs produisent les renseignements à transmettre.
- Les provisions consommées en opération ne sont pas revendues une seconde fois au bilan.
- Les journées disposent de 240, 300 ou 420 secondes selon l'option choisie.

## Risque : correction de fond

Surveillance, vol et curiosité déterminent l'objectif. Le curseur Risque règle l'exécution :
- vitesse de déplacement ;
- durée d'analyse et de collecte ;
- distance d'observation des humains ;
- portée des excursions ;
- itinéraire prudent et seuil de repli ;
- accumulation d'exposition, pour toutes les activités.

À 100 % d'exposition, l'agent est capturé temporairement. Le rappel, les batteries et les leurres réduisent cette exposition. Un autre éclaireur prudent au même secteur fournit une couverture qui la réduit également.

Le sabotage illustre la complémentarité : un éclaireur avec risque >= 70 % s'approche de l'antenne ; un autre, avec risque <= 30 %, couvre le même secteur. L'opération consomme une charge et augmente l'exposition du saboteur.

La politique neuronale partagée reste utilisée pour choisir entre observation, nourriture et exploration. L'entrée de risque est neutralisée pour cette sélection ; les règles de PigeonRisk gèrent ensuite la tactique et la sécurité. Cette séparation garantit qu'un changement de risque seul ne transforme pas un objectif de surveillance en objectif de vol. Il ne s'agit pas d'un nouveau modèle PPO entraîné de bout en bout.

## Langues et caméras

Le récit et les nouveaux outils sont disponibles en français, anglais et coréen. La première et la troisième personne restent accessibles avec V ou les options. Cadrer l'indice aide à examiner un objet sans déplacer directement l'agent.

## Vérification

PigeonCampaignValidation.Run(0) et Run(1) vérifient les vingt journées avec un joueur simulé qui affecte les agents, utilise les ressources et déclenche les actions publiques.
93 contrôles passent dans chaque perspective : invariance de l'objectif au risque, exposition et capture en surveillance, sabotage couvert, preuves de deux caméras, coûts, absence de double vente, sauvegarde des alliances et fins.
Les choix alternatifs sont vérifiés par des scénarios unitaires séparés. Les anciens points d'entrée PigeonValidation.Run et PigeonClarityValidation.Run redirigent vers cette validation.

Les contrôles automatisés ne remplacent pas l'équilibrage avec des joueurs. Aucun nouvel export Windows n'a été effectué ; les anciens exécutables ne reflètent pas ces modifications.
