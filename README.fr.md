<p align="center"><a href="./README.md">简体中文</a> · <a href="./README.en.md">English</a> · <a href="./README.ja.md">日本語</a> · <a href="./README.fr.md">Français</a></p>

<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="./assets/logo/wordmark-dark.svg">
    <img src="./assets/logo/wordmark-light.svg" alt="DeskNest" width="320">
  </picture>
  <br>
  Vos icônes de bureau sous Windows
</h1>

<p align="center"><strong>Votre bureau, vos habitudes.</strong></p>

<p align="center">
  <a href="#start"><img src="./assets/logo/platform.svg" alt="Platform · Windows x64"></a>
  <a href="#start"><img src="./assets/logo/ui.svg" alt="UI · 4 languages"></a>
  <a href="./LICENSE"><img src="./assets/logo/license.svg" alt="License · Apache 2.0"></a>
  <a href="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml"><img src="https://github.com/DENGYaqi/DeskNest/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows CI"></a>
  <a href="./CHANGELOG.md"><img src="./assets/logo/version.svg" alt="Version · v1.0.0"></a>
</p>

<p align="center">
  <strong><a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi">Installer le MSI ↗</a></strong>
  &nbsp; · &nbsp; <a href="https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe">EXE portable</a>
  &nbsp; · &nbsp; <a href="#start">Prise en main</a>
</p>

<p align="center">
  <img src="./assets/demo/layout.gif" width="920" alt="Démonstration sur un bureau simulé. Deux icônes changent de place, les dix autres restent en place. Vous pouvez ensuite rétablir la disposition.">
  <br><sub>Démonstration sur un bureau simulé. Deux icônes changent de place, les dix autres restent en place. Vous pouvez ensuite rétablir la disposition.</sub>
</p>

Vos projets sont à gauche, vos tableaux à droite. Un PDF fraîchement téléchargé apparaît au beau milieu du bureau. **DeskNest** cherche une place libre dans vos groupes existants.

Cette application Windows mémorise la disposition des icônes depuis la zone de notification. Vous pouvez examiner les propositions, les appliquer et retrouver la disposition précédente.

## De l’enregistrement à la restauration

1. **Ouvrez l’application.** Elle enregistre la disposition et se place au-dessus de la barre des tâches. Le bouton moins masque le panneau. Cliquez sur l’icône de notification pour le retrouver.
2. **Analyser.** À la fin de la progression, ouvrez **Détails** pour comparer les positions. Cliquez sur **Aperçu**, affichez le bureau puis appuyez sur Échap pour fermer les repères.
3. **Organiser.** Ce clic applique toutes les propositions après vérification et sauvegarde. Consultez les détails au préalable en cas de doute.
4. **Restaurer.** Retrouvez la dernière disposition utilisable. Répétez pour remonter dans l’historique. Deux dispositions consécutives identiques ne comptent qu’une fois.

<p align="center">
  <img src="./assets/screenshots/fr-ready.png" width="315" alt="De l’enregistrement à la restauration">
  &nbsp; <img src="./assets/screenshots/fr-restore.png" width="315" alt="Vérifiez les destinations, organisez vos icônes et retrouvez votre bureau en un clic.">
</p>

<a id="start"></a>

## Prise en main

Windows x64 et .NET Framework 4.8 sont requis. La langue suit celle du système. Faites un clic droit sur l’icône de notification et choisissez **Language · 语言** pour passer du chinois à l’anglais, au japonais ou au français. Le changement vous ramène à l’accueil.

- **Installation** · Lancez [DeskNest-Setup.msi](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest-Setup.msi), puis ouvrez DeskNest depuis le menu Démarrer. L’installation concerne le seul utilisateur courant et ne crée aucun raccourci sur le bureau.
- **Version portable** · Exécutez directement [DeskNest.exe](https://github.com/DENGYaqi/DeskNest/releases/latest/download/DeskNest.exe). Les deux versions partagent le même historique local.
- Vérifiez la provenance et le fichier `SHA256SUMS.txt` dans [Releases](https://github.com/DENGYaqi/DeskNest/releases). Les fichiers ne sont pas signés. Vérifiez leur empreinte SHA-256 avant de les installer ou de les exécuter.

## Pourquoi ces deux cases ?

| Fichier | Avant | Proposition | Motif |
|---|:---:|:---:|---|
| Atlas July.pdf | R05C06 | R02C12 | Deux PDF Atlas occupent la même zone avec une seule place compatible. |
| Budget v2.xlsx | R05C08 | R02C10 | Une case est libre entre v1 et v3 dans la même colonne. |

La numérotation des lignes (R) et des colonnes (C) commence à 1 en haut à gauche. DeskNest repère les cases occupées, puis compte les types et les mots des noms dans les zones contiguës. Les destinations restent sur le même écran. En cas d’égalité ou de conflit, les icônes restent en place.

Le **mode prudent**, activé par défaut, examine les fichiers isolés et ceux qui complètent une série de trois. Le **mode complet** inclut aussi les dossiers, les raccourcis et les autres fichiers. Il compte les fichiers visibles par type au premier niveau de chaque dossier. Les icônes système restent verrouillées.

| [![Avant](./assets/screenshots/before.png)](./assets/screenshots/before.png) | [![Proposition](./assets/screenshots/after.png)](./assets/screenshots/after.png) |
|:---:|:---:|
| Avant | Proposition |

## Données et limites

L’historique conserve jusqu’à 50 dispositions dans `%LOCALAPPDATA%\DeskNest\History`, avec chemins, coordonnées, dates de création et configuration des écrans. Aucune analyse en ligne ni télémétrie. Les noms et emplacements des fichiers, la couleur des icônes, le fond d’écran et les paramètres de tri automatique restent intacts. Restaurer une disposition ne récupère pas les fichiers supprimés.

Un bouton grisé peut indiquer une absence de proposition ou d’historique, une grille décalée ou un tri automatique actif. Si le bureau change, faites un clic droit sur l’icône et choisissez **Relancer l’analyse**. Les écrans à échelles différentes restent à tester sur du matériel réel.

## Compiler le projet

Ouvrez Windows PowerShell à la racine du dépôt. La première commande compile le programme et lance les tests simulés. La seconde télécharge WiX, vérifie son empreinte et crée le MSI. Résultats dans `out`.

```powershell
.\scripts\build.ps1 -Test
.\scripts\package.ps1
```

[Architecture et confidentialité](docs/architecture.md) · [Feuille de route](CHANGELOG.md) · [Contribuer](CONTRIBUTING.md) · [Sécurité](SECURITY.md)

## À propos de l’auteur

<a href="https://github.com/DENGYaqi"><img align="right" src="https://avatars.githubusercontent.com/u/24281553?s=200" alt="Avatar GitHub" width="100" height="100"></a>

**[@DENGYaqi](https://github.com/DENGYaqi)** · Je dirige la R&D en IA et je développe aussi mes propres logiciels.

J’ai obtenu mon master à Sorbonne Université, avec une spécialisation en traitement automatique des langues. Je travaille sur les agents IA et leurs environnements d’exécution (Agent Harness), les graphes de connaissances et l’architecture des systèmes backend.

**Tout a commencé par un PDF au milieu de mon bureau.**

Je garde mes projets à gauche, mes feuilles de calcul et mes documents de référence à droite. Un jour, j’ai voulu ranger ce PDF et une feuille de calcul. Même mes dossiers habituels ont changé de place. J’ai donc créé DeskNest pour mémoriser la disposition de vos icônes. Vous pouvez prévisualiser les déplacements et retrouver la disposition initiale en un clic.

**Avec l’IA, rendons le quotidien plus amusant.**

| Plateforme | Lien ou identifiant |
|---|---|
| Site personnel | [dengyaqi.github.io](https://dengyaqi.github.io/fr/) |
| Blog technique | [Lire mes articles](https://dengyaqi.github.io/fr/blog/) |
| GitHub | [Dépôts publics](https://github.com/DENGYaqi?tab=repositories) |
| E-mail | [yaqidengtravail@gmail.com](mailto:yaqidengtravail@gmail.com) |
| WeChat | `bah_oui_cest_moi` |

Vous souhaitez échanger sur la technique, l’open source ou une collaboration professionnelle ? Écrivez-moi.

---

L’utilisation commerciale, la modification et la redistribution sont autorisées selon Apache-2.0. Lors de la redistribution, respectez les conditions de licence, d’attribution et de signalement des modifications.

<p align="center"><strong>Vérifiez les destinations, organisez vos icônes et retrouvez votre bureau en un clic.</strong></p>
<p align="center"><a href="./AUTHORS.md">Crédits</a> · <a href="./LICENSE">Apache-2.0</a> · <a href="./NOTICE">NOTICE</a> · <a href="./TRADEMARK.md">Brand</a></p>
