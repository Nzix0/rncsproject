# Consignes permanentes — RncsProject

Ce fichier est la référence de développement pour RncsProject. Le fichier racine `AGENTS.md` demande de le lire au début des sessions. Il complète les demandes de l’utilisateur : suivre la demande la plus récente, respecter les exigences de cette fiche et noter les décisions et résultats dans `NOTES.md`.

## 1. Avant chaque travail

1. Lire intégralement `AGENT_INSTRUCTIONS.md`.
2. Lire `NOTES.md`, en particulier la dernière entrée, pour connaître l’état réel, les décisions et les tâches ouvertes.
3. Lire le prompt utilisateur complet et identifier ses priorités, ses limites et le résultat attendu.
4. Examiner les fichiers qui seront concernés et leurs dépendances ; vérifier le code présent au lieu de prendre les notes anciennes pour preuve.
5. Comprendre l’architecture et les fonctions existantes avant de modifier quoi que ce soit.
6. Si la demande contredit une décision persistante ou nécessite un choix fonctionnel important, expliquer le conflit et demander une clarification avant la modification concernée. Pour un choix technique courant, choisir une solution cohérente et consigner ce choix.

Ne jamais commencer une modification sans cette analyse. Une note historique peut être dépassée ; le code actuel et les dernières entrées de `NOTES.md` permettent de trancher.

## 2. Dossier et fichiers du projet

- Travailler directement dans le projet existant : `C:\Users\cozex\Desktop\RncsProject`.
- Modifier les vrais fichiers du projet. Ne pas créer de projet parallèle ou livrer seulement des exemples.
- Ne pas déplacer les changements dans une autre copie du projet ouverte dans Visual Studio.
- Ne pas supprimer, écraser ou réécrire une fonctionnalité utile sans nécessité expliquée et notée.
- Conserver les fichiers d’historique et ajouter les nouveaux comptes rendus à la suite dans `NOTES.md`.
- Garder `note.md` comme référence historique/technologique. Le journal d’avancement courant est `NOTES.md`.

## 3. Architecture et technologies à respecter

- Application Windows native en C# avec WPF, XAML et cible `net10.0-windows` ; le projet est un `WinExe` et utilise le manifeste `app.manifest`.
- MVVM léger interne : `ViewModelBase` implémente la notification des changements, `RelayCommand` relie les commandes ; il n’y a actuellement aucune bibliothèque MVVM externe déclarée.
- `App.xaml` contient les ressources globales et les DataTemplates de navigation. `MainWindow.xaml` et son code-behind gèrent la fenêtre principale et son cycle de vie. Les pages sont généralement des `UserControl` dans `Views\`.
- `ViewModels\MainViewModel.cs` porte l’état et la navigation. Les modèles de vue et services gèrent la logique ; garder le code-behind des vues limité aux besoins WPF de présentation et de cycle de vie.
- `Resources\Styles\Theme.xaml` est la source des styles et couleurs partagés. Réutiliser les ressources au lieu de dupliquer les styles dans chaque page.
- Le module Crosshair est sous `Modules\Crosshairs\` : modèles validés, renderer partagé pour aperçu et overlay, vues, modèles de vue, stockage/préréglages/préférences, détection écran et raccourci global, fenêtre overlay.
- L’overlay et certaines fonctions matérielles s’appuient sur les API Windows/Win32 via P/Invoke ; leur compilation seule ne prouve pas leur fonctionnement. Vérifier les effets secondaires et les limites Windows réelles.
- Les profils et réglages persistants utilisent `System.Text.Json` et les emplacements locaux indiqués dans `NOTES.md`/les services actuels. Ne pas déplacer ou migrer ces données sans plan explicite et vérifié.
- La direction visuelle actuelle est celle de `C:\Users\cozex\Desktop\RncsUi.webp` : fond bleu nuit/noir, surfaces bleu profond et accents cyan/bleu clair. Une instruction utilisateur plus récente peut la remplacer ; les consignes historiques noir/gris/blanc ne priment plus sur cette référence.
- Vérifier le `.csproj` avant d’ajouter une dépendance ; ne pas ajouter de paquet NuGet sans raison fonctionnelle, et le documenter.

## 4. Travail dans Visual Studio et validation visuelle

Lorsque Visual Studio est disponible, ouvrir et utiliser le projet existant dans le bon dossier. Compiler, lancer réellement l’application et examiner les pages touchées. Contrôler les textes, boutons, icônes, marges, alignements, navigation, états désactivés et contenus longs.

Ne jamais considérer une interface terminée parce que le XAML compile. Une compilation, un lancement, une capture visuelle et un test fonctionnel sont des vérifications différentes : décrire précisément celles qui ont réellement été faites.

Vérifier l’adaptation aux résolutions pertinentes (notamment 1920×1080, 1600×900, 1366×768 et 1280×720 quand le contexte le permet), la mise à l’échelle DPI, l’absence de chevauchement, de texte tronqué et d’éléments hors écran. Vérifier une animation seulement si elle existe réellement et reste discrète.

Si Visual Studio, le lancement ou l’observation visuelle ne sont pas possibles, le signaler clairement. Si l’utilisateur reprend la souris ou arrête le contrôle, cesser les appels d’interface ; ne pas forcer le contrôle et ne pas prétendre avoir fini l’inspection.

## 5. Qualité de l’interface et du code

- Garder des alignements et espacements cohérents, des contrôles dimensionnés correctement, des icônes centrées et des textes lisibles.
- Préserver une navigation compréhensible et le comportement de la fenêtre principale ; les nouvelles pages sont normalement des vues intégrées, pas de nouvelles fenêtres principales.
- Respecter la séparation XAML / modèles de vue / services et le renderer partagé du Crosshair. Éviter duplications, logique métier dans le code-behind et nouvelles dépendances injustifiées.
- Employer des noms explicites, traiter les erreurs attendues avec un message utile, et préserver les données de l’utilisateur.
- Chaque bouton visible doit avoir une action réelle cohérente ou être clairement désactivé avec une explication. Ne pas présenter une maquette, une simulation, un choix local ou une estimation comme une fonction système réelle.
- Ne jamais inventer des mesures, gains, périphériques détectés ou fonctions. Distinguer « prêt », « visuel », « partiel » et « opérationnel ».
- Ne pas retirer de code utile sans justification consignée.

## 6. Compilation, tests et publication

Après une modification importante :

1. Compiler le projet ; corriger les erreurs et examiner tous les avertissements.
2. Exécuter les vérifications adaptées à la zone modifiée, si elles existent et si la demande autorise les tests.
3. Lancer l’application si possible et exercer les fonctions modifiées.
4. Vérifier les fonctions historiques affectées par le changement.
5. Distinguer dans le rapport les commandes réellement exécutées et leurs résultats. Ne jamais annoncer « testé » sur la base de la seule compilation.

Le projet de vérifications actuel est `tests\RegressionTests\RncsProject.RegressionTests.csproj` ; consulter son contenu avant de dire qu’il est un projet MSTest/xUnit ou de lancer une commande. Les sources de tests sont exclues de la compilation de l’application par le `.csproj`.

Commandes courantes depuis PowerShell, à adapter aux sorties non verrouillées :

```powershell
$env:DOTNET_CLI_HOME = (Join-Path (Get-Location) '.dotnet-cli')
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
dotnet build .\RncsProject.csproj -c Debug --no-restore -p:UseAppHost=false -o .\bin\DebugCheck
dotnet build .\RncsProject.csproj -c Release --no-restore -p:UseAppHost=false -o .\bin\ReleaseCheck
dotnet run --project .\tests\RegressionTests\RncsProject.RegressionTests.csproj -c Release
```

Fermer proprement l’application de test avant d’écraser sa sortie ; si un EXE est verrouillé, utiliser une autre sortie ou arrêter uniquement le processus de test concerné. Ne jamais supprimer `bin`, `obj`, données de profils ou autres fichiers par réflexe.

## 7. Compte rendu de fin de travail

À chaque fin de tâche, ajouter une entrée à la suite de `NOTES.md` sans effacer les précédentes. Inclure :

- date et objectif ;
- fichiers créés et fichiers modifiés ;
- comportement réellement opérationnel et éléments visuels/préparatoires ;
- problèmes rencontrés et points non terminés ;
- commandes de compilation, publication et vérification réellement exécutées, avec résultats et avertissements ;
- inspection visuelle réellement faite et ses limites ;
- prochaine étape recommandée.

Répondre également dans la conversation avec un résumé autonome, les vérifications et limites principales et les chemins des fichiers importants.

## 8. Priorité et maintien de cette référence

- Les demandes explicites de l’utilisateur les plus récentes priment les décisions antérieures, sauf si elles sont contradictoires ou ambiguës sur un point important ; dans ce cas, demander avant de modifier l’architecture ou les données.
- Si une règle permanente nouvelle est décidée, l’ajouter ici sans remplacer cette fiche par un résumé incomplet et noter son contexte dans `NOTES.md`.
- Ne pas supprimer, ignorer ou remplacer ce fichier lors des tâches ordinaires. Toute modification de ces règles doit garder les sections utiles ci-dessus.

## 9. Règles supplémentaires permanentes

### Protection du projet

- Avant toute modification importante, vérifier l’état actuel du projet, les changements déjà présents, les fichiers concernés et les données qui peuvent être touchées.
- Ne jamais écraser ou supprimer une fonctionnalité sans justification précise. Préserver les fichiers, profils et préférences existants.
- Avant un changement risqué, prévoir et vérifier une possibilité de retour en arrière adaptée : sauvegarde ciblée, copie de fichier ou autre méthode sûre. Éviter les sauvegardes inutiles de données sensibles ou volumineuses ; consigner le choix dans `NOTES.md`.

### Développement complet et honnête

- Ne pas abandonner une fonctionnalité à moitié développée. Définir les étapes nécessaires, les terminer et les vérifier avant de la déclarer terminée.
- Ne pas créer de bouton purement décoratif. Chaque bouton doit déclencher une action réelle cohérente, ou être clairement désactivé avec une explication compréhensible.
- Chaque réglage doit agir réellement sur le système concerné. S’il est seulement visuel, local, simulé ou encore en préparation, l’indiquer explicitement et ne pas le présenter comme opérationnel.
- Ne pas déclarer une fonction terminée sans preuve proportionnée : tests fonctionnels pertinents et vérification de l’interface quand elle est visible.

### Décisions de projet et approbation

- Ne pas modifier seul l’architecture générale ni supprimer un module existant.
- Ne pas changer l’identité visuelle établie sans raison liée à la demande ou à un défaut constaté.
- Avant une modification majeure ou destructive, présenter clairement son périmètre, ses conséquences possibles et la solution proposée, puis demander l’accord de l’utilisateur. Ne pas commencer les changements dépendants de cet accord avant de l’avoir reçu.
- Les corrections locales réversibles nécessaires à la demande en cours ne sont pas automatiquement des changements d’architecture ; les consigner et les vérifier comme prévu dans cette fiche.

### Vérifications pendant le développement

- Compiler régulièrement après les changements qui touchent au code, au XAML ou aux ressources de compilation ; examiner les avertissements et corriger les défauts constatés.
- Tester les fonctionnalités modifiées et les fonctions existantes susceptibles d’être affectées.
- Lancer l’application lorsque cela est possible et examiner visuellement les interfaces concernées. Corriger les bugs constatés avant de poursuivre vers l’étape dépendante.
- Si un test ou une vérification ne peut pas être fait, nommer précisément le blocage et ne pas présenter le point comme validé.

### Suivi obligatoire

- Ajouter une entrée à `NOTES.md` à la fin de chaque tâche, en conservant toutes les entrées précédentes.
- Indiquer exactement les changements, les vérifications réellement exécutées, leurs résultats et les points encore ouverts.
- Garder une liste précise des tâches restantes et ne jamais déclarer une fonctionnalité terminée sans preuve de vérification.

## 10. Reprise, référence visuelle et qualité d’interface

- Lorsqu’une nouvelle étape demande de reprendre le projet, relire la demande entière, les anciennes consignes et les comptes rendus avant de modifier les sources. Contrôler le projet réellement présent plutôt que de présumer que le travail précédent est juste.
- Pour la refonte demandée le 6 décembre 2026, `C:\Users\cozex\Desktop\RncsUi.webp` est la référence graphique principale. L’ouvrir avant de concevoir l’interface ; si le fichier est absent, l’indiquer avant la refonte.
- Rester sur C#, .NET 10, WPF/XAML et MVVM léger. Conserver le nom, le logo, les données, les fonctions et la navigation intégrée à la fenêtre principale. Construire l’interface avec des contrôles WPF réellement interactifs ; ne pas utiliser la capture de référence en fond d’écran ni remplacer WPF par une interface Web.
- Reprendre sur toutes les pages la palette bleu nuit, noir, bleu clair et cyan de la capture. Chercher une navigation directe, des composants cohérents, des textes lisibles, des alignements réguliers et une mise en page qui s’adapte à la taille de fenêtre et au DPI. Centraliser les styles communs dans `Resources\Styles\Theme.xaml`.
- Garder les fonctions non intégrées honnêtement signalées, avec les commandes correspondantes désactivées et expliquées. Ne pas laisser de boutons décoratifs ni prétendre qu’un curseur de démonstration modifie Windows.
- Vérifier la build, les tests existants, les actions principales et les pages visuellement ; examiner la référence et noter dans `NOTES.md` les différences qui subsistent ainsi que toute vérification impossible.


## 11. Reprise obligatoire à chaque session et après un changement de modèle

Dès le début de chaque session et dès qu’un autre modèle reprend le travail, appliquer spontanément les étapes suivantes avant toute modification.

1. Lire intégralement, dans cet ordre, AGENT_INSTRUCTIONS.md puis NOTES.md depuis le dossier du projet. Consulter tous les fichiers qu’ils référencent. Vérifier les décisions et les tâches ouvertes dans les sources actuelles pour éviter de refaire un travail déjà réalisé.
2. Ouvrir RncsUi.webp sur le Bureau Windows et en examiner la composition. Avant toute refonte graphique, utiliser cette image comme référence principale. Signaler son absence avant de commencer la refonte.
3. En fin de travail, ajouter au journal NOTES.md les réalisations, fichiers touchés, corrections, vérifications et résultats, limites et tâches restantes. Préserver son historique. Reporter toute nouvelle règle permanente dans AGENT_INSTRUCTIONS.md et justifier explicitement toute suppression de consigne.

## Vérification graphique et conservation des publications

Lire aussi AGENTS.md et le journal historique note.md à chaque reprise. Pour une refonte, comparer une capture de l’application lancée à RncsUi.webp, corriger les écarts observés, relancer et contrôler chaque module. Documenter les tailles testées, les différences restantes et les limites des vérifications. Séparer le décor des contrôles WPF interactifs.

Lors du nettoyage des livraisons, valider d’abord la nouvelle version. Conserver les trois générations exécutables distinctes les plus récentes avec leurs dépendances. Comparer les DLL lorsque le numéro de version est partagé. Consigner dans NOTES.md les chemins et dates des lanceurs conservés et retirés. Préserver les sources, données utilisateur, outils et archives.

À chaque livraison, publier dans un dossier distinct sous publish pour une nouvelle génération ; réutiliser le dossier seulement pour republier la même génération. Le projet lance automatiquement scripts/Keep-RecentLaunchers.ps1 après Publish. Vérifier en fin de session que les sorties de compilation ou de test ultérieures n’ont pas réintroduit de copie et exécuter au besoin le même script avec -PublishedExe pointant vers la dernière livraison.

La rétention supprime aussi les dossiers de sortie obsolètes et leurs fichiers générés identifiés après retrait du lanceur. Garder les trois livraisons complètes, les archives, les preuves visuelles et les outils de test.

### Utilisation de Visual Studio et contrôle final des trois exécutables
Chaque nouveau modèle ouvre RncsProject.csproj depuis le dossier du Bureau dans Visual Studio et utilise Visual Studio pour compiler, lancer et déboguer les changements applicatifs. Vérifier le chemin du projet ouvert. Les commandes de test et de publication peuvent compléter ce travail. Indiquer les vérifications réellement effectuées.

Après la dernière compilation, les tests et la publication, exécuter au besoin scripts/Keep-RecentLaunchers.ps1 avec -PublishedExe désignant la dernière livraison validée. Compter récursivement les fichiers RncsProject.exe dans le projet et vérifier les chemins des trois dernières générations distinctes avec leurs dépendances. Si une ancienne instance de test verrouille un lanceur à retirer, identifier son chemin exact, la fermer proprement et relancer le nettoyage. Protéger toute session utilisateur contenant des modifications en cours. Consigner le résultat réel dans NOTES.md.

### Changement du mode d’affichage Windows

Le 8 décembre 2026, l’utilisateur a demandé de rétablir l’application réelle des modes d’écran Windows, ce qui remplace la décision de limiter Résolution au rendu interne. Appliquer et Réinitialiser doivent passer par le contrôle du pilote et un essai temporaire explicite avec confirmation et retour automatique au mode précédent. La navigation et l’énumération des modes restent en lecture seule.
