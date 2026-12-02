# Mise à jour 0.2 — clarté et options

Cette mise à jour modifie le projet Unity. Aucun nouvel export Windows n'a été lancé.

## Au démarrage
Le jeu affiche maintenant un accueil avec Nouvelle partie, Continuer, Comment jouer, Options et Quitter. Une confirmation protège la sauvegarde lorsqu'on choisit une nouvelle campagne. Continuer recharge le début de la journée sauvegardée ; les opérations en cours ne sont pas enregistrées.

## Accompagnement
Un guide en quatre étapes explique les priorités, la lecture des actions, la confirmation des preuves et l'économie. Il est proposé au démarrage d'une nouvelle campagne et reste accessible pendant la partie. Les briefings donnent l'objectif, les actions conseillées et les conditions de défaite. Le terminal affiche une consigne contextuelle qui nomme le bon secteur et le sujet à identifier.

## Résultats et défaite
- Un contrat manqué constitue un échec de journée, pas automatiquement une défaite de campagne.
- Le bilan précise si le contrat a été clôturé trop tôt ou si le délai de 17:00 a expiré, avec le nombre d'objectifs réalisés.
- La campagne est perdue si le solde après règlement descend sous −100 crédits, ou si le contrat final du jour 20 n'est pas rempli.
- Le jour 20 réussi avec un bunker financé affiche une victoire.
- Le bilan détaille la prime, la vente des frites, l'électricité, l'entretien des agents, les pénalités déjà prélevées et le solde final.
- Terminer une journée dont l'objectif est incomplet nécessite une confirmation dans le jeu.

## Options persistantes
Les préférences sont séparées de la sauvegarde de campagne :
- Français, anglais et coréen, appliqués immédiatement aux menus, missions, journaux, actions et enseigne du kiosque.
- Première ou troisième personne pour les flux ; touche V pour basculer en jeu.
- Volume général, bruitages et ambiance séparés.
- Champ de vision, recul de la caméra en troisième personne et résolution des flux.
- Affichage des repères, des explications détaillées et des lignes de balayage.
- Réduction des mouvements de caméra et guide au lancement.
- Journées de 150, 240 ou 300 secondes ; vitesse par défaut ×1, ×2 ou ×4, appliquées au prochain briefing.

## Lecture des caméras
Chaque agent expose son activité réelle : déplacement vers une observation, analyse des passants, déplacement vers la nourriture, collecte, exploration, retour, récupération, capture ou défection. Les flux affichent l'action, une destination et sa distance, une progression pendant l'analyse ou la collecte et les événements réels « +FRITES », « INDICE » ou « PREUVE CONFIRMÉE ». Les miniatures montrent aussi l'activité de chaque pigeon.

Les agents baissent la tête pendant une collecte et regardent autour d'eux pendant une analyse. La première personne est à hauteur de tête ; le modèle du pigeon est masqué uniquement pour sa propre caméra. Les zones de confirmation des personnes couvrent leur silhouette et leur chapeau dans les deux vues.

Le compteur du haut montre désormais les frites collectées pendant la journée, au lieu de mélanger ce nombre avec les réserves du bunker.

## Contrôles
1–5 : sélectionner un agent. Espace : pause. R : rappel. V : perspective. Échap : pause ou fermeture du panneau ouvert.
Les menus suspendent la simulation ; fermer les options en cours d'opération revient à la pause.

## Vérifications
- ClarityValidation.md : menus, sauvegarde, 252 entrées de traduction, préférences, typographie coréenne, caméras, activités, causes d'échec et de défaite.
- Validation.md : campagne de vingt jours.
- ValidationFirstPerson.md : campagne de vingt jours en première personne.
- Contrôles visuels des menus, options coréennes, terminal dans les deux perspectives et bilans.
