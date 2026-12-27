# Thermo PC

Thermo est un petit panneau Windows qui affiche les températures et l’utilisation du processeur, de la carte graphique et des disques compatibles. Il reste au premier plan et peut être placé sur un écran secondaire.

## Installation

Thermo fonctionne sous Windows 10 ou 11 en 64 bits et nécessite .NET Framework 4.7.2 ou une version ultérieure.

1. Sur cette page GitHub, clique sur **Code**, puis **Download ZIP**.
2. Décompresse l’archive dans le dossier de ton choix.
3. Ouvre le dossier extrait et lance **Thermo.exe**. Conserve les fichiers DLL dans le même dossier que l’exécutable.
4. Si certaines mesures sont absentes, ferme Thermo, puis fais un clic droit sur **Thermo.exe** et choisis **Exécuter en tant qu’administrateur**.

L’exécutable est non signé. Windows SmartScreen peut afficher un avertissement lors du lancement.

## Utilisation

- Déplace le panneau en maintenant le bouton gauche de la souris. Au premier lancement, il apparaît en haut à droite du premier écran secondaire disponible.
- Le bouton **•••** ouvre le menu pour choisir un écran, afficher ou masquer les disques et consulter le diagnostic CPU. Le bouton **×** ferme Thermo.
- Les courbes montrent l’utilisation sur les 60 dernières secondes, avec une actualisation toutes les deux secondes. Un tiret indique une valeur indisponible.
- La couleur de chaque température évolue du bleu au rouge selon des repères indicatifs propres au type de composant. Survole une température pour afficher son échelle.
- La position est enregistrée à la fermeture dans `%LOCALAPPDATA%\Thermo-position.txt`.

## Température CPU indisponible

Ouvre **••• → Diagnostic CPU** pour voir les sondes détectées et l’état des droits administrateur. Certains processeurs, notamment AMD Ryzen, nécessitent le pilote [PawnIO](https://pawnio.eu/). Si besoin, installe sa version standard signée, puis relance Thermo en administrateur. La disponibilité des mesures dépend du matériel et de ses pilotes.

## Lancement à l’ouverture de session

Pour lancer Thermo automatiquement avec les droits nécessaires aux capteurs :

1. Ouvre le **Planificateur de tâches** de Windows et sélectionne **Créer une tâche**.
2. Dans **Général**, sélectionne **Exécuter uniquement si l’utilisateur est connecté** et coche **Exécuter avec les autorisations maximales**.
3. Dans **Déclencheurs**, ajoute un déclencheur **À l’ouverture de session** pour ton compte.
4. Dans **Actions**, ajoute **Démarrer un programme** et sélectionne le chemin complet vers **Thermo.exe**.
5. Enregistre la tâche et teste-la avec **Exécuter** après avoir fermé Thermo.

## Code et dépendances

Le code source se trouve dans `Thermo.cs`. Les mesures proviennent de [Libre Hardware Monitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor/tree/v0.9.6), version 0.9.6. Sa licence MPL 2.0 est incluse dans `LICENSE.txt`.
