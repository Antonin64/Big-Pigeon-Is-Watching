# Validation v0.8 — Technologies et comportements

- Campagne complète de 20 jours et trois dénouements : 1 009 vérifications réussies en troisième personne et 1 009 en première personne.
- Technologies : 39 vérifications réussies. Déblocages progressifs, priorités distinctes du risque, présence physique, budget de matériaux, travail collectif, plans et secteur corrects, effets des trois installations, entraide et réparations, coûts et sauvegarde des recherches, absence de récolte bancaire artificielle, pauses et réinitialisation.
- Scènes comiques adaptées au paramètre Combat : 27 vérifications réussies.
- Ville, achats, équipements automatiques et anciennes coopérations : 63 vérifications réussies.
- Interface : 867 écrans et 41 075 contrôles mesurés, aucun problème détecté. Trois langues, 20 journées, états verrouillés/débloqués des talents, huit technologies, plans et chantiers, cinq agents.
- Inspection visuelle dans Unity : cartes technologiques au jour 10, attribution d'une cantine au chantier 4, déplacement réel du bâtisseur jusqu'au chantier, progression mesurée à 59%, affichage du budget et du plan engagé, curseurs Construction/Combat et Entraide encore verrouillée jusqu'au jour 12.
- Console Unity : aucune erreur lors du contrôle final.

Rapports : TechnologyValidation-v0.8.md, BehaviorValidation-v0.8-0.md, BehaviorValidation-v0.8-1.md, ComicValidation-v0.8.md, InterfaceLayout-v0.8.md et CityValidation-v0.6.md.

Les essais utilisent les clés BigPigeon.EditorTests.*. La sauvegarde et les options réelles ne sont pas remplacées. Les anciens fichiers restent lisibles. Les anciennes équipes d'explorateurs doivent utiliser le nouveau profil Combattant pour attaquer.

Les installations et matériaux de terrain durent une journée. Les recherches et bâtiments de la ville sont permanents. Les recherches payantes restent facultatives. L'équilibrage de difficulté pourra être affiné après des parties humaines.

Aucun binaire Windows exporté.

Contrôle final : la sauvegarde actuelle et la sauvegarde antérieure sont structurellement identiques après lecture avec le nouveau modèle (aucune différence dans la progression, les ressources ou les paramètres des pigeons). Le JSON actuel contient les nouveaux champs de talents initialisés à zéro. Les options sont inchangées. Menu principal actif, mode de validation désactivé.
