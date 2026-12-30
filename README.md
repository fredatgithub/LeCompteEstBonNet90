# Le compte est bon (.NET 9)

Petit jeu WPF inspiré de l’épreuve « Le compte est bon » : trouvez une combinaison
arithmétique pour atteindre la cible avant la fin du chronomètre, puis comparez
votre résultat avec celui de l’ordinateur.

## Jouer

- Lancez `LeCompteEstBonNet90.sln` avec Visual Studio, ou exécutez
  `dotnet run --project LeCompteEstBonNet90/LeCompteEstBonNet90.csproj` sous Windows.
- Saisissez un prénom et cliquez sur **Lancer une manche**.
- Sélectionnez deux nombres, puis choisissez une opération. Chaque nombre ne peut
  être utilisé qu’une fois ; une division doit tomber juste et une soustraction
  doit donner un résultat positif.
- Vous avez 60 secondes. **Annuler** restaure la dernière opération ; **Valider ma
  réponse** termine la manche plus tôt.

Battre l’ordinateur rapporte 10 points, une égalité 5 points et une défaite aucun
point. Le classement cumule les points par prénom et conserve les résultats sur
la machine dans `%LOCALAPPDATA%\LeCompteEstBonNet90\highscores.json`. La taille,
la position, l’état maximisé de la fenêtre et le prénom du joueur sont mémorisés
dans `window-settings.json`, dans le dossier de l’application.
