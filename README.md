# Le compte est bon (.NET 9)

Petit jeu WPF inspiré de l’épreuve « Le compte est bon » : trouvez une combinaison
arithmétique pour atteindre la cible avant la fin du chronomètre, puis comparez
votre résultat avec celui de l’ordinateur. L’interface est disponible en français,
anglais, espagnol et allemand.

## Jouer

- Lancez `LeCompteEstBonNet90.sln` avec Visual Studio, ou exécutez
  `dotnet run --project LeCompteEstBonNet90/LeCompteEstBonNet90.csproj` sous Windows.
- Saisissez un prénom et cliquez sur **Lancer une manche**.
- Sélectionnez deux nombres, puis choisissez une opération. Chaque nombre ne peut
  être utilisé qu’une fois ; une division doit tomber juste et une soustraction
  doit donner un résultat positif.
- Le chronomètre de 60 secondes est facultatif : décochez **Activer le chrono**
  pour vous entraîner sans limite de temps. **Annuler** restaure la dernière
  opération ; **Valider ma solution** termine la manche et révèle celle de
  l’ordinateur.

Battre l’ordinateur rapporte 10 points, une égalité 5 points et une défaite aucun
point. Le classement cumule les points par prénom et conserve les résultats dans
`highscores.json`, dans le dossier de l’application. La taille,
la position, l’état maximisé de la fenêtre, le prénom, le choix du chronomètre et
les choix de langue et de thème clair ou sombre sont mémorisés dans
`window-settings.json`, dans le dossier de l’application.
