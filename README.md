# KB510 RGB

Une app Windows pour régler l'éclairage RGB du clavier **Tecurs KB510** : effets animés, dégradés, couleurs touche par touche et petits jeux sur les touches.

*[English below](#english)*

![L'onglet Effets](images/effets.png)

> Projet de passionné, sans lien avec Tecurs.

## Ce qu'elle fait

- **77 effets**, avec un aperçu sur un clavier 3D avant de les choisir :
  - **Animés** : Plasma, Feu, Aurore, Tunnel, Jeu de la vie…
  - **PC** : égaliseur, ambiance écran, couleurs de la pochette du morceau en cours, processeur…
  - **Clavier** : gardés dans la mémoire du clavier, ils marchent même sans l'app.
  - **Frappe** : ondes, étincelles, traînée, carte de chaleur…
  - **Jeux** : Snake, Réflexes, Mémoire et Duel, directement sur les touches.
- **Dégradés** de 1 à 8 couleurs.
- **Touche par touche** : peins chaque touche sur le clavier 3D.
- **Jauge de volume** sur les touches 1 à 0, avec les couleurs de ton choix.
- **Lancement avec Windows**, sans ouvrir la fenêtre (à activer dans Préférences).

![Peindre touche par touche](images/touches.png)

## Ce qu'il te faut

- **Windows 11** (64 bits). Windows 10 n'a pas été essayé.
- Un **Tecurs KB510** branché **en câble USB**. En 2.4G ou en Bluetooth, le clavier ne reçoit pas les commandes.
- La version **française (AZERTY ISO, 69 touches)** : c'est la seule qui a été essayée. Sur une autre disposition, certaines touches peuvent être décalées.

L'app vérifie que le clavier s'annonce bien comme `KB510-Keyboard` avant de lui envoyer quoi que ce soit. Un autre modèle est ignoré.

## Installer

1. Télécharge `KB510 RGB.exe` dans les **Releases** de cette page.
2. Lance-le. Windows peut afficher un avertissement, car l'app n'est pas signée. Si tu préfères, fabrique-la toi-même (juste en dessous).
3. Dans **Préférences**, clique sur **Installer sur ce PC** pour avoir les raccourcis.

Certains effets sont animés par l'app : elle doit rester ouverte, au moins à côté de l'horloge.

## La fabriquer soi-même

Rien à installer, le compilateur est déjà dans Windows. Dans le dossier du projet :

```powershell
powershell -ExecutionPolicy Bypass -File .\construire.ps1
```

## Vie privée

- L'app n'envoie rien sur Internet.
- Les effets de frappe ont besoin de savoir quelles touches sont pressées. **Ce que tu écris n'est jamais enregistré** : la carte de chaleur garde seulement un compteur par touche, sur ton PC, remis à zéro chaque jour.
- Cette détection se coupe dans **Préférences**, par exemple si l'anti-triche d'un jeu s'en plaint.

## Un problème ?

Ouvre une *issue* avec ta version de Windows, la disposition de ton clavier et ce que tu vois. Utilise l'app à tes risques : elle n'est pas officielle.

## Merci à

Le KB510 parle presque la même langue que l'Ajazz AK820 Pro. Ces projets ont aidé à la comprendre :

- [ak820-center](https://github.com/Twyx22/ak820-center) de Twyx22
- [La spécification du protocole](https://gist.github.com/TheJenos/9d5116a1dd6896388b4fb6f5fbf66ce7) de TheJenos
- [ajazzctl](https://github.com/SpawW/ajazzctl) de SpawW

L'app a été écrite avec l'aide de Claude (Anthropic).

---

## English

An unofficial Windows app to control the RGB lighting of the **Tecurs KB510** keyboard: 77 effects with a live 3D preview, custom gradients, per-key colours, a volume gauge and small games on the keys. The interface is in French.

- **Needs** Windows 11 (64-bit) and the keyboard connected **by USB cable** (not 2.4G or Bluetooth).
- **Tested only on the French ISO layout** (69 keys). On other layouts, some keys may be shifted.
- **Install:** download `KB510 RGB.exe` from **Releases**, or build it with `construire.ps1` using the compiler that ships with Windows. The app is not signed, so Windows may show a warning.
- **Privacy:** nothing is sent online. What you type is never recorded; the heat map only keeps a daily counter per key, on your PC.

The app only talks to a keyboard that identifies itself as `KB510-Keyboard`. Use it at your own risk.

## Licence

[MIT](LICENSE)
