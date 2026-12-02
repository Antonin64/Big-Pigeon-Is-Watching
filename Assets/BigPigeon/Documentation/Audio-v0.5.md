# Médias audio fournis — v0.5

Les sources de l'utilisateur sont conservées. Les bruitages sont copiés en PCM mono 44,1 kHz, avec découpe des silences périphériques des enregistrements, ajustement des niveaux et petits fondus évitant les clics. Les queues de réverbération des effets MP3 sont conservées. Les six musiques restent en MP3 dans les sources du projet et sont importées en streaming Vorbis.

| Source | Copie Unity | Utilisation |
| --- | --- | --- |
| Eating1.m4a à Eating4.m4a | Eating/Eating1.wav à Eating4.wav | Récoltes et repas |
| Roucoule.m4a et Roucoule1.m4a à Roucoule3.m4a | Coo/Roucoule.wav à Roucoule3.wav | Vie des pigeons et découvertes |
| OUINOUINOUIN.m4a | OUINOUINOUIN.wav | Capture |
| playzz-fah-491090.mp3 | SFX/Fah.wav | Variante de capture |
| playzz-thud-491559.mp3 | SFX/Thud.wav | Impact et erreur de ciblage |
| mrstokes302-goofy-laugh-sfx-verb-mrstokes302-525043.mp3 | SFX/Laugh.wav | Réussite de mission |
| universfield-funny-male-scream-122084.mp3 | SFX/Scream.wav | Variante de capture |
| u_5o6c0czuyz-goofy-high-pitched-screaming-quotno-wayquot-150752.mp3 | SFX/NoWay.wav | Variante de capture |
| marlowemusic-ambient-music-587564.mp3 | Music/Ambient.mp3 | Menu |
| alex-morgan-waiting-room-calm-hold-loop-575878.mp3 | Music/WaitingRoom.mp3 | Briefing |
| aurec-cafe-music-604790.mp3 | Music/Cafe.mp3 | Opérations |
| velariomusic-lounge-music-602636.mp3 | Music/Lounge.mp3 | Opérations |
| zephiramusic-lofi-loop-589689.mp3 | Music/Lofi.mp3 | Opérations |
| marlowemusic-evening-music-606304.mp3 | Music/Evening.mp3 | Opérations et bilan |

Racine des copies : Assets/BigPigeon/Resources/PigeonAudio.
Les musiques passent de l'une à l'autre avec un fondu de 1,8 s. Le bouton Morceau suivant parcourt les six titres ; un changement de contexte reprend la programmation automatique.
Les sons de pigeons partagent deux voix ; les alertes ont une voix dédiée et une temporisation. Les sons suspendus ne sont pas conservés d'une partie à l'autre.
