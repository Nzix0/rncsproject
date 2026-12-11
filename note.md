# GUIDE DE REPRISE — RNCS PROJECT

> À lire en premier par toute personne ou tout modèle qui reprend le développement. Le journal historique plus bas conserve les étapes anciennes ; certaines notes du tout début indiquent que le dossier était vide, mais elles sont dépassées par l’état actuel décrit ici.

> Mise à jour du 6 décembre 2026 : lire `NOTES.md` pour le dernier état de l’application et le journal détaillé de l’étape 1. Cette fiche conserve les explications des technologies utilisées et l’historique précédent.

## 1. But et dossier à utiliser
- Application Windows native destinée aux joueurs PC ; premier module : créer, organiser et afficher un crosshair à l’écran.
- Dossier de travail à utiliser exclusivement : `C:\Users\cozex\Desktop\RncsProject`.
- Une autre copie ouverte dans Visual Studio existe à `C:\Users\cozex\source\repos\rncsproject\rncsproject`. Ce n’est pas le dossier de travail de cette mission : ne pas y déplacer les changements par erreur.
- Avant toute modification : lire cette fiche, le bas du journal pour connaître les derniers changements, examiner le code actuel, puis suivre le prompt utilisateur le plus récent. Si une consigne manque réellement ou demande un choix de produit, poser une question ; sinon continuer avec un choix technique raisonnable et le noter.

## 2. Langages, technologies et outils réellement employés
- **C#** pour la logique de l’application et les modèles de données.
- **.NET 10 pour Windows**, cible `net10.0-windows`. Le SDK installé sur ce poste est .NET SDK 11.0.100 ; il sait compiler la cible .NET 10 grâce aux composants de ciblage présents. Ne pas changer la cible simplement parce que la version du SDK est plus récente.
- **WPF (Windows Presentation Foundation)** pour l’application de bureau : fenêtre, contrôles, dessin et rendu. Les fichiers **XAML** décrivent l’interface et ses styles ; leurs fichiers `.xaml.cs` hébergent seulement le code-behind nécessaire aux vues.
- **MVVM léger fait dans le projet**, sans bibliothèque MVVM externe : les vues XAML se lient aux modèles de vue, `ViewModelBase` publie les changements (`INotifyPropertyChanged`) et `RelayCommand` relie boutons/commandes à la logique.
- **WPF `DrawingContext` / `FrameworkElement`** pour dessiner le viseur ; le même `CrosshairRenderer` sert à l’aperçu dans l’application et à la fenêtre overlay.
- **API Windows Win32 via P/Invoke** (`user32.dll`) pour enregistrer le raccourci global, énumérer les écrans et rendre l’overlay transparent aux clics. Ces appels dépendent de Windows et doivent être testés sur Windows réel.
- **`System.Text.Json`** (fourni par .NET) pour enregistrer, importer et exporter les profils JSON. Les configurations locales sont dans `%AppData%\RncsProject\Crosshairs`.
- **Ressources locales WPF** : thème dans `Resources\Styles\Theme.xaml`, logo PNG/ICO dans `Resources\Images`. Le manifeste `app.manifest` active la sensibilisation DPI par écran.
- **Compilation et publication** avec `dotnet build` et `dotnet publish` depuis PowerShell. Visual Studio peut servir à ouvrir le projet et déboguer, mais le dossier de travail ci-dessus doit rester celui qui est ouvert/modifié.
- Aucun paquet NuGet tiers n’est déclaré dans le `.csproj` actuel. Ne pas ajouter de dépendance sans raison fonctionnelle ; expliquer tout nouveau paquet dans cette note.

## 3. Organisation actuelle du code
- `RncsProject.csproj` : application WPF `WinExe`, version 0.1.0, cible .NET 10 Windows, manifeste et ressources logo.
- `App.xaml` : thème global et association des types de modèles de vue aux vues WPF via `DataTemplate`.
- `MainWindow.xaml` / `.xaml.cs` : fenêtre principale, chrome et cycle de vie de l’application.
- `ViewModels\MainViewModel.cs` : navigation, page courante, menu Crosshairs et partage des instances éditeur/bibliothèque.
- `ViewModels\ViewModelBase.cs` et `RelayCommand.cs` : socle MVVM maison. `Views\` contient accueil, barre latérale/haute, outils, paramètres, à propos et vues principales.
- `Resources\Styles\Theme.xaml` : couleurs et styles communs ; commencer ici pour un changement visuel global plutôt que copier des styles partout.
- `Modules\Crosshairs\Models\CrosshairConfiguration.cs` : format/version des données du viseur et validation.
- `Modules\Crosshairs\Rendering\CrosshairRenderer.cs` + `Controls\CrosshairPreviewControl.cs` : moteur de rendu WPF partagé entre l’aperçu et l’overlay.
- `Modules\Crosshairs\ViewModels\` : logique de l’éditeur, filtres et commandes de bibliothèque.
- `Modules\Crosshairs\Views\` : XAML de l’éditeur et de la bibliothèque.
- `Modules\Crosshairs\Services\CrosshairStorageService.cs` : lecture/écriture JSON, import/export et suppression. `CrosshairPresetService.cs` : préréglages intégrés. `CrosshairHotkeyService.cs` : raccourci Win32. `CrosshairMonitorService.cs` : écrans Windows.
- `Modules\Crosshairs\Overlay\` : fenêtre WPF transparente, au premier plan, conçue pour laisser passer les clics.
- `note.md` : journal vivant et instructions de reprise. Mettre à jour à chaque changement significatif : fichiers/fonctions changés, raison, commande et résultat des vérifications, limites et prochaine étape. Ne jamais noter un test comme fait s’il ne l’a pas été.

## 4. Méthode de travail pour poursuivre correctement
1. Confirmer le chemin du projet et regarder les fichiers réellement présents ; ne jamais déduire l’état depuis une ancienne note seule.
2. Lire le dernier prompt complet et respecter l’ordre/priorités qu’il donne. Conserver le style actuel noir/bleu cyan sauf instruction contraire.
3. Garder la logique métier dans les modèles de vue/services, la mise en page dans XAML et le dessin commun du viseur dans le renderer partagé. Éviter les gros blocs code-behind et les duplications.
4. Après une modification C# ou XAML, compiler. Si l’utilisateur demande explicitement des essais, faire aussi les essais réalistes qui sont disponibles ; distinguer compilation, lancement, inspection visuelle et fonctions réellement actionnées.
5. Pour vérifier visuellement une fenêtre, utiliser le contrôle Windows avec une observation fraîche avant chaque action. Si l’utilisateur interrompt le contrôle physique, cesser les appels d’interface et le noter ; ne pas prétendre avoir vérifié visuellement.
6. Vérifier particulièrement les effets de bord Windows : raccourci déjà pris, clic traversant, fermeture propre de l’overlay, moniteur sélectionné, DPI et restauration après redémarrage. Ces points ne sont pas prouvés par une compilation seule.
7. Après chaque étape, compléter le journal en bas de ce fichier et corriger toute ancienne « prochaine étape » devenue obsolète. La section d’état actuelle au bas prévaut sur les entrées historiques.

## 5. Commandes utilisées sur ce poste
Depuis PowerShell, dans `C:\Users\cozex\Desktop\RncsProject` :

```powershell
$env:DOTNET_CLI_HOME = (Join-Path (Get-Location) '.dotnet-cli')
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
dotnet build .\RncsProject.csproj -c Debug --no-restore -o .\bin\DebugCheck
dotnet publish .\RncsProject.csproj -c Release -r win-x64 --self-contained true --no-restore -o .\publish\win-x64
```

- `--no-restore` fonctionne ici car les assets du projet ont déjà été restaurés. Si le build dit que les assets manquent, lancer une restauration normale seulement si NuGet est accessible, puis relancer build/publish ; ne pas supprimer `obj` par réflexe.
- La sortie publiée est un dossier contenant `RncsProject.exe` **et** les bibliothèques nécessaires ; il faut distribuer le dossier complet, pas copier l’EXE seul. « Autonome » signifie que le runtime .NET est inclus ; cela ne signifie pas que WPF est condensé dans un seul fichier.
- Le dernier build Debug connu est `bin\ModuleBuild8` : succès, 0 avertissement, 0 erreur. La dernière publication autonome connue est `publish\win-x64` : commande publish réussie et EXE présent. La vérification visuelle et fonctionnelle de cette version publiée n’est pas achevée.

## 6. État de reprise immédiat
- Déjà en place : interface d’accueil et navigation, thème, éditeur Crosshairs, bibliothèque avec dix préréglages, aperçu, réglages de couleur et géométrie, stockage JSON, favoris, import/export, sélection d’écran, raccourci global configurable et overlay Windows.
- Dernières corrections : catégorie « Personnalisés » à l’enregistrement ; mise à jour visuelle de la liste seulement après réussite de l’écriture ; élimination des doublons de préréglages enregistrés ; les boutons « Aperçu » et « Utiliser » ouvrent l’éditeur sur le viseur concerné ; statut overlay actualisé avec le moniteur/raccourci choisi ; position recalculée à chaque réaffichage.
- À valider encore : apparence du nouveau style ComboBox, sauvegarde puis rechargement, palette/filtres/favoris dans l’interface, activation et masquage overlay, raccourci global disponible, clic traversant, comportement du moniteur sélectionné. Les essais de second écran et DPI mixte requièrent un tel écran.
- Une session précédente d’automatisation de l’interface a été interrompue par Escape. Reprendre le contrôle visuel seulement dans une session où il n’est pas arrêté par l’utilisateur.

---

# Journal des changements RNCS

## Audit visuel du nouveau prompt — 6 décembre 2026
- Audit exécuté avant toute modification du code : lancement de `bin\ModuleBuild8\RncsProject.exe`, consultation des pages Accueil, Personnaliser, Bibliothèque, Outils, Paramètres et À propos.
- Tailles de fenêtre effectivement observées : 1920×1080 (maximisée), 1600×900, 1366×768 et 1280×720. À 1280×720, l’accueil, À propos et Paramètres gardent leur contenu visible ; les textes de cartes de l’accueil passent proprement sur plusieurs lignes. Les grands panneaux de l’éditeur sont dans des zones défilantes.
- Essais réels : navigation latérale, ouverture/fermeture du menu Crosshairs, Notifications, agrandir/restaurer, Réduire puis réactivation, changement HEX vers RGB et retour, changement du slider Taille et synchronisation du champ numérique, activation/désactivation overlay, raccourci global F6 pour masquer/réafficher.
- Limite de l’essai minimisé : la fenêtre principale a été réduite, puis restaurée. L’outil de capture cible la fenêtre choisie et ne permet pas de confirmer l’état de l’overlay sur le bureau pendant qu’elle est réduite. Le clic traversant et l’affichage dans un jeu n’ont pas été vérifiés.
- Défauts visuels observés avant correction : ComboBox écran affichant le `MonitorInfo` brut au lieu d’un nom lisible ; boutons favoris blancs et symbole toujours vide dans les cartes ; le bouton « Aperçu » fait la même navigation que « Utiliser » ; écart entre les libellés de statut À propos/Accueil et le module désormais présent ; curseurs/scrollbars gardent des éléments WPF blancs par défaut ; notification à vérifier selon le bord d’ancrage.
- Aucune source n’a été modifiée pendant l’audit. Les résultats ci-dessus servent de base aux corrections qui suivent.

## État actuel — 6 décembre 2026
- Le cahier des charges reçu demande une application Windows native en C# avec WPF et .NET 10, thème sombre noir avec accents bleu clair.
- Le dossier `RncsProject` est actuellement vide : aucun fichier de solution (`.sln`), projet (`.csproj`) ou source n'a été trouvé.
- Je n'ai donc encore modifié ni créé de code applicatif et je ne peux pas confirmer que le projet WPF existe ou qu'il cible .NET 10.
- La demande indique de travailler dans Visual Studio, mais Visual Studio n'a pas encore été relié à cette conversation.

## Décisions à obtenir avant la première interface
1. Quel est le rôle de l'application et quelles sont les 3 à 5 fonctions les plus importantes ?
2. Le projet WPF existe-t-il déjà dans Visual Studio dans un autre dossier ? Si oui, ouvrir ou relier ce dossier/projet à cette conversation, ou indiquer son chemin.
3. Si aucun projet n'existe, confirmer que je peux créer le projet WPF directement dans `RncsProject`.

## Prochaine étape
Après ces réponses, examiner les fichiers du vrai projet, vérifier sa cible .NET et son état, puis proposer une première structure et une interface d'accueil sans inventer de fonctions métier. Mettre à jour cette note après chaque changement important avec ce qui a été fait, ce qui reste à faire et les vérifications effectuées.

## Vérification de Visual Studio
- Visual Studio est bien ouvert sur une solution appelée `RncsProject` et l'éditeur contient `MainWindow.xaml`.
- Le chemin visible dans Visual Studio est `C:\Users\cozex\source\repos\rncsproject\rncsproject\RncsProject.csproj`, différent du dossier de travail demandé `C:\Users\cozex\Desktop\RncsProject`.
- Pour éviter de modifier le mauvais emplacement, le code ne sera pas touché tant que le bon projet n'est pas ouvert dans le dossier demandé ou que l'emplacement voulu n'est pas confirmé.

## Nouveau cahier des charges reçu
- Objectif confirmé : plateforme Windows native pour joueurs PC, avec Crosshairs comme premier module ; le moteur complet des viseurs reste pour une prochaine mission.
- Fonctions demandées pour cette base : accueil, navigation latérale, pages Crosshairs (personnalisation et prédéfinis), Outils, Paramètres et À propos, ainsi qu'un aperçu et des informations système réelles.
- Le logo officiel `RncsLogo.png` est présent dans le dossier de travail. Format PNG lisible, dimensions 320 × 309 px. Une copie est intégrée aux ressources WPF ; une icône ICO multi-tailles a été générée depuis le logo.

## Projet et environnement vérifiés
- Le projet Visual Studio déjà ouvert est `C:\Users\cozex\source\repos\rncsproject\rncsproject\RncsProject.csproj`, WPF / `net10.0-windows`, fenêtre encore vide.
- Pour respecter le dossier demandé, une base WPF indépendante a été créée dans `C:\Users\cozex\Desktop\RncsProject` à côté du logo ; le projet d'une autre copie n'a pas été modifié.
- Le poste possède les runtimes et packs de référence .NET 10.0.15 et .NET 11.0.0, mais seul le SDK 11.0.100 est installé.

## Travail réalisé
- Création d'un projet WPF ciblant `net10.0-windows`.
- Mise en place d'une fenêtre sombre noir / bleu clair, barre de titre personnalisée, barre latérale et navigation MVVM de base.
- Ajout des pages Accueil, Crosshairs, Outils, Paramètres et À propos. Les pages qui n'ont pas encore de moteur indiquent clairement qu'elles sont en préparation.
- Ajout du statut de l'application (version, Windows, architecture) et du message « aucun viseur enregistré » plutôt que de présenter un état actif fictif.
- Intégration du logo en ressource WPF et configuration de l'icône d'application.

## Vérification
- `dotnet build RncsProject.csproj -c Debug --ignore-failed-sources -p:NuGetAudit=false` : réussi, 0 avertissement, 0 erreur.
- La première compilation a échoué car l'accès à NuGet était bloqué et l'identifiant win-x64 entraînait une restauration de packages. Le build normal fonctionne après retrait de l'identifiant de runtime du projet.
- À faire : lancer l'application et vérifier son rendu ; publier l'EXE Release autonome win-x64 en fichier unique. La publication autonome peut nécessiter le pack de runtime win-x64 depuis NuGet si celui-ci n'est pas déjà installé.

## Nouveau prompt de reproduction de l’interface — 6 décembre 2026
- Palette de référence : fond `#050A10`, panneaux `#080F18`, cartes `#0D1928`, éléments `#142438`, bordures `#1E3B55`, accent cyan `#00BFFF` et bleu `#168BFF`.
- La capture de référence est `C:\Users\cozex\Desktop\RncsUi.webp` ; la capture de comparaison de l’application est `C:\Users\cozex\Desktop\Image2.webp`. Dimensions de référence : 1648 × 928.
- L’autre copie ouverte dans Visual Studio reste distincte ; continuer uniquement dans ce dossier `Desktop\RncsProject`.

## Interface mise à jour depuis la capture — 6 décembre 2026
- Capture de référence fournie par l’utilisateur : `C:\Users\cozex\Desktop\RncsUi.webp`.
- Accueil réorganisé selon cette capture : barre supérieure et navigation latérale réutilisables, bannière d’accueil avec scène gaming dessinée en WPF, quatre cartes d’accès rapide, statut système et grand aperçu de viseur présenté comme démonstration inactive.
- Le statut système inclut la version Windows, l’architecture, la version de .NET et la version de RNCS. Les fonctions qui ne sont pas encore codées restent signalées comme en préparation.
- Le lancement a révélé une liaison WPF qui tentait d’écrire dans la propriété en lecture seule `AppVersion` du modèle de vue. La liaison de la barre latérale est maintenant explicitement en lecture seule (`Mode=OneWay`).
- Une gestion des erreurs au démarrage écrit les détails dans `startup-error.log` et affiche une boîte de dialogue si la fenêtre ne peut pas s’ouvrir.
- Vérification après correction : `dotnet build RncsProject.csproj -c Debug --no-restore` réussit avec 0 avertissement et 0 erreur. Le processus démarre avec une fenêtre intitulée `RncsProject` et aucun journal d’erreur n’est créé.
- Vérification visuelle automatisée non terminée : l’outil de contrôle de fenêtre de cette session n’a pas reconnu la fenêtre RNCS, même si Windows signale son processus et son handle. La navigation et le rendu pixel à pixel restent donc à vérifier en ouvrant l’application sur le poste.
- Prochaine étape : ouvrir `bin\Debug\net10.0-windows\RncsProject.exe`, vérifier la mise en page et les boutons de navigation, puis ajuster les dimensions si nécessaire. Ensuite, republier la version Release autonome après validation visuelle.

## Correction visuelle majeure — comparaison Image2 / RncsUi — 6 décembre 2026
- Écarts observés dans `Image2.webp` : la carte de marque de la barre latérale s’étirait dans tout l’espace restant, l’écran d’accueil utilisait une pile verticale avec défilement et les panneaux inférieurs étaient coupés ; la scène de la bannière ressemblait à un décor abstrait.
- Barre latérale corrigée avec `DockPanel.LastChildFill=False` et carte de marque fixe de 78 px, ancrée en bas. La zone de navigation conserve ses commandes et son état MVVM.
- Accueil refait en grille WPF à trois rangées proportionnelles : bannière, accès rapide, puis deux panneaux inférieurs. La page n’a plus de `ScrollViewer` vertical ; les cartes d’accès rapide gardent quatre colonnes égales, leurs commandes et leurs états de survol.
- Fenêtre de départ réglée sur les dimensions de référence (1648 × 928), avec une largeur et une hauteur minimales compatibles avec la disposition. L’écran de l’ordinateur mesure 1920 × 1080 ; la taille de référence tient donc sur le poste.
- Bannière rééquilibrée : viseur vectoriel à gauche, textes et bouton indépendants au centre, fortifications et chemin en perspective dessinés avec des formes WPF à droite, éclairages cyan et bordure arrondie. Le décor géométrique abstrait a été remplacé. Le logo officiel `RncsLogo.png` reste utilisé dans l’application.
- Les panneaux de statut et d’aperçu restent à l’écran en bas. L’état indique que la fenêtre est démarrée et que le moteur Crosshair est encore en préparation ; le viseur d’aperçu reste clairement marqué inactif.
- Vérification technique après les changements : `dotnet build RncsProject.csproj -c Debug --no-restore` réussit avec 0 avertissement et 0 erreur. L’EXE a été relancé ; Windows indique la fenêtre `RncsProject` et aucun `startup-error.log` n’a été créé.
- Limite de vérification : l’arbre d’accessibilité de la fenêtre a confirmé les quatre cartes et les informations Windows / architecture / .NET / RNCS. La capture visuelle demandée du résultat après correction reste à faire : l’outil de capture a détecté une interaction utilisateur et a présenté la fenêtre ChatGPT au lieu de l’image RNCS. Ne pas considérer la comparaison graphique finale comme terminée sans cette capture.
- Prochaine étape : afficher l’application relancée, capturer son rendu à 1648 × 928, vérifier l’absence de contenu coupé et comparer à `RncsUi.webp`. Puis ajuster les espacements restants si besoin. La publication Release autonome reste à refaire après cette validation visuelle.

## Nouvelle mission : audit UI puis module Crosshairs — 6 décembre 2026
- Nouveau cahier des charges lu en entier. Priorité obligatoire : auditer et corriger l’interface et ses boutons avant de commencer l’éditeur Crosshairs. Ensuite, le prompt demande un éditeur, un aperçu partagé, le stockage JSON, une bibliothèque de préréglages avec favoris, import/export, un overlay Windows transparent et traversable par la souris, un raccourci global F6 configurable, le choix du moniteur, ainsi que des essais réels et une publication Release autonome.
- Le prompt remplace la palette précédente : fond `#080B10`, surface `#0D121A`, cartes `#111925`, bordures `#1E2B3A`, accent `#38BDF8`, accent secondaire `#60CFFF`, texte `#F1F5F9`, texte secondaire `#94A3B8`, succès `#00D68F` et erreur `#FF5364`.
- Début de l’audit des sources : les commandes de la barre supérieure (notifications, paramètres, réduire, agrandir/restaurer, fermer), de la barre latérale, du bandeau et des cartes d’accueil sont reliées à une action ou une commande MVVM. Les pages Outils, Paramètres et À propos ne contiennent encore aucun bouton interactif ; elles sont des pages d’information. La page Crosshairs est encore un écran provisoire.
- Correction d’audit commencée : couleurs du thème ajustées à la nouvelle palette ; contrôles de la barre de titre alignés sur des tailles communes avec une fermeture rouge au survol ; contrôles de navigation définis avec une hauteur minimale uniforme et des noms accessibles pour les commandes de fenêtre.
- Aucun travail de développement du module n’a encore commencé : il reste à compiler et tester les corrections d’audit à plusieurs tailles avant de passer à l’éditeur, conformément à l’ordre obligatoire du prompt.
- Tests UI multi-résolutions et inspection visuelle des zones cliquables restent à faire après compilation : 1920 × 1080, 1600 × 900, 1366 × 768 et 1280 × 720, avec vérification DPI. Ne cocher aucun test non réalisé.

## Audit UI terminé — 6 décembre 2026
- Corrections effectuées avant le module : harmonisation de la palette demandée ; taille cohérente des boutons de barre de titre et de navigation ; icônes de barre de titre rendues cliquables malgré `WindowChrome` ; zone de marque de la barre latérale fixée en bas ; accueil refait en grille adaptative ; aperçu Crosshairs provisoire recentré ; sélection des deux sous-pages Crosshairs rendue visible ; libellé Windows simplifié ; liaison version À propos passée en lecture seule.
- Ajout des arrondis d’agencement WPF et d’un manifeste DPI `PerMonitorV2`.
- Contrôles de navigation réellement actionnés : Accueil, Personnaliser, Prédéfinis, Outils, Paramètres, À propos ; bannière d’accueil, cartes d’accès rapide, notifications et raccourci Paramètres de la barre supérieure. Fenêtre minimisée, restaurée, agrandie, redimensionnée et fermée pendant les essais précédents.
- Dimensions vérifiées visuellement dans la version Audit4 : 1920×1080, 1600×900, 1366×768 et 1280×720. À ces tailles, la page d’accueil reste lisible et ses panneaux inférieurs visibles ; à 1280×720 certains titres de cartes passent sur deux lignes sans débordement. Redimensionnement manuel vérifié.
- Compilation de la source actuelle vers `bin\Audit5` : réussie, 0 avertissement, 0 erreur. Version Audit5 lancée ; fenêtre `RncsProject` observée sans erreur de démarrage.
- Limite DPI : la configuration PerMonitorV2 est présente, mais le déplacement entre écrans à facteurs DPI différents n’a pas été exercé. L’écran secondaire n’est pas disponible dans les essais actuels.
- Audit terminé ; le développement du module Crosshairs peut commencer.

## Module Crosshairs — progression du 6 décembre 2026
- Création de l’éditeur, de l’aperçu WPF partagé, des préréglages, de la bibliothèque, du stockage JSON local, des fonctions d’import/export, du raccourci global configurable et de l’overlay transparent avec choix du moniteur.
- Corrections de cette étape : sauvegarder la configuration avant de mettre à jour la liste visible (évite d’afficher un élément non enregistré si le disque échoue) ; classer les configurations enregistrées comme « Personnalisés » ; éviter les doublons de préréglages favoris dans la bibliothèque ; faire ouvrir l’éditeur depuis les boutons « Utiliser » et « Aperçu » ; afficher le moniteur et le raccourci réellement sélectionnés dans le statut de l’overlay.
- Compilation Debug après corrections (`bin\ModuleBuild8`) : réussie, 0 avertissement et 0 erreur.
- Publication Release autonome x64 réalisée dans `publish\win-x64` ; l’EXE est présent. La publication a réussi avec les dépendances .NET incluses.
- Le repositionnement de l’overlay est recalculé à chaque affichage pour prendre en compte le moniteur sélectionné après masquage.
- La vérification visuelle de `ModuleBuild6` a été interrompue par une action physique Escape pendant l’utilisation de l’ordinateur. Aucune autre commande de contrôle de l’interface ne sera lancée dans cette session. Le thème sombre des listes et champs est compilé ; le nouveau style des listes déroulantes reste à confirmer visuellement.
- À faire avant de déclarer le module terminé : vérifier visuellement les écrans Bibliothèque, Éditeur et Paramètres ; essayer une sauvegarde et un rechargement ; contrôler l’overlay et un raccourci global disponible. Le test d’un second écran et du DPI mixte reste dépendant de la disponibilité de ce matériel.

## Finalisation RNCS Project — progression du 6 décembre 2026

### Modifications de cette étape
- Avant les changements, l’interface a été inspectée dans l’application sur Accueil, Personnaliser, Bibliothèque, Outils, Paramètres et À propos, ainsi qu’aux dimensions de fenêtre 1920×1080, 1600×900, 1366×768 et 1280×720. Les contrôles de navigation, la prévisualisation éditeur, les couleurs HEX/RGB, les sliders, les favoris, le raccourci F6 et l’activation/désactivation de l’overlay ont été parcourus. Le test ne prouve pas l’affichage dans un jeu en plein écran exclusif, le passage de clics dans un jeu, un second écran ou un environnement à DPI mixte.
- Le moteur `CrosshairRenderer` reste le rendu partagé entre éditeur, bibliothèque et overlay. Il dessine les dix styles du modèle, l’orientation, les branches, le point, le contour, le cercle et prévoit un point de secours quand les options masqueraient toute la géométrie.
- Ajout de `Modules\Crosshairs\Services\RncsSettingsService.cs` : préférences JSON sous `%AppData%\RncsProject\settings.json`, écriture temporaire puis remplacement, limites de taille et validation des options. L’éditeur restaure le raccourci F6–F12 et le moniteur enregistré ; un changement d’écran Windows actualise la liste et replace l’overlay. Une préférence permet de démarrer l’overlay avec l’application. Les erreurs d’enregistrement du raccourci conservent le raccourci déjà actif et donnent un message cohérent.
- La page Paramètres expose maintenant le raccourci, l’activation de l’overlay au démarrage, le lancement avec Windows (clé Run utilisateur) et les messages internes. Elle signale explicitement que thème clair, animations, intensité lumineuse et choix de dossier de profils ne sont pas encore implémentés. Ne pas présenter ces points comme terminés.
- La page Outils affiche les moniteurs détectés, les informations Windows/.NET/architecture, le raccourci actuel et un aperçu du crosshair courant. L’accueil indique désormais que l’aperçu est un rendu dynamique au lieu de le qualifier de purement visuel.
- `CrosshairStorageService` récupère maintenant les erreurs d’énumération du dossier et exporte aussi via un fichier temporaire avant remplacement. Les opérations existantes de validation, import, export, duplication, suppression et favoris sont conservées.
- Projet de vérifications sans dépendance NuGet ajouté dans `tests\RegressionTests`. C’est un exécutable de vérification, pas un adaptateur `dotnet test` de MSTest/xUnit : aucun SDK de test tiers n’est présent dans le cache NuGet et l’accès réseau n’est pas requis. Commande : `dotnet run --project tests\RegressionTests\RncsProject.RegressionTests.csproj -c Release`.

### Vérifications réellement effectuées
- Vérifications automatisées : **17 réussies** — validité des données, rejet de taille/couleur invalides, géométrie non vide pour chacun des dix styles, stockage et rechargement du favori, export/import avec nouvel ID, suppression et rejet d’un import supérieur à 256 Ko.
- Build Debug de la source vers `bin\VerifyDebug` : réussite, 0 avertissement, 0 erreur.
- Build Release de la source vers `bin\VerifyRelease` : réussite, 0 avertissement, 0 erreur.
- Publication autonome x64 en fichier unique : `publish\RncsProject-win-x64-release\RncsProject.exe`. L’EXE fait environ 140 Mo et inclut le runtime .NET ; démarrage de cette publication vérifié, fenêtre `RncsProject` répondante, fermeture normale vérifiée.
- Le premier build Debug vers son ancien dossier a échoué parce que l’exécutable de cette sortie était déjà ouvert. Les builds suivants ont utilisé des dossiers de sortie distincts et ont réussi.
- La fenêtre native de la version publiée est bien apparue dans l’arbre d’accessibilité, mais l’outil de capture de cette session ne pouvait pas capturer sa fenêtre et ne pouvait pas lui envoyer de clics à cause d’une géométrie non disponible. La nouvelle page Paramètres et la page Outils n’ont donc pas été vérifiées visuellement dans la version finale après leurs dernières modifications.

### À reprendre
- Terminer le fonctionnement effectif des préférences annoncées comme en préparation : choix de thème clair, animations et intensité, dossier de profils avec migration des données, notifications désactivables partout, réduction réelle dans la zone de notification.
- Ajouter une gestion fiable du moniteur/DPI basée sur coordonnées physiques pour l’overlay. Tester l’overlay après minimisation, les clics traversants, le changement de résolution et de moniteur quand l’interface de contrôle le permet. La configuration PerMonitorV2 n’est pas à elle seule une preuve de compatibilité DPI.
- Ajouter des essais d’intégration de navigation et d’enregistrement/désenregistrement de raccourcis. Les 17 contrôles du banc actuel ne remplacent pas un test complet de l’overlay.
- Reprendre l’audit des boutons dans la version finale après chaque changement d’interface ; vérifier les dimensions demandées et l’absence de découpe sur les pages longues, notamment Bibliothèque, Personnaliser, Paramètres et Outils.
- Une superposition logicielle ne peut pas garantir l’affichage dans tous les jeux en plein écran exclusif. Aucun contournement d’anti-cheat n’est prévu.
