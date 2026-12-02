# Correctif des bâtisseurs

## Reproduction

Avec un seul pigeon en profil Bâtisseur au jour 4, l'ancien choix automatique terminait trois perchoirs en moins d'une minute et dépensait les douze matériaux. Le champ de chantier restait à zéro : la cible était constamment choisie selon la proximité. Les transformations des modèles restaient dans le monde et n'étaient pas attachées au pigeon. Les anciens marqueurs d'emplacements vides comportaient en outre de petits poteaux pouvant ressembler à des perchoirs.

## Correction

- Le choix automatique est verrouillé sur un chantier dès le début du déplacement.
- Un chantier terminé conserve son affectation ; le bâtisseur attend un ordre explicite au lieu d'enchaîner les emplacements.
- Le bouton de chantier proche affecte réellement un nouveau chantier et active le profil Bâtisseur.
- Le panneau indique le chantier affecté et la fin du travail.
- Les emplacements vides sont des contours plats peints au sol, sans structure verticale.
- Les modèles de perchoir restent rattachés à un emplacement fixe dans le monde.

## Vérifications

Le test BuilderRegression vérifie 19 contraintes : aucune construction initiale, verrouillage du trajet, un seul coût, absence de deuxième ou troisième construction automatique, positions mondiales et limites des maillages inchangées pendant le déplacement du pigeon, changement de caméra, aperçu d'équipement, seconde commande volontaire, pause et préservation de la sauvegarde réelle.

Les 39 tests de technologies et la campagne complète de 30 jours passent. L'interface des chantiers est aussi contrôlée dans les trois langues. Les essais utilisent les clés BigPigeon.EditorTests.* et aucun binaire Windows n'est exporté.

Résultats finaux : 19 tests ciblés, 39 tests de technologies, campagne de 30 jours (1128 vérifications), 75 écrans / 3957 contrôles dans trois langues, zéro problème de mise en page. Aperçu réel : un seul perchoir construit, huit matériaux restants, statut Chantier terminé.
