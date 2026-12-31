# Le compte est bon (.NET 9)

Voici un exemple :

![Capture d'écran](https://raw.githubusercontent.com/fredatgithub/LeCompteEstBonNet90/master/Screenshot-sample_%202026-12-31_01h49m59s.png)

## Français

Jeu WPF inspiré du jeu TV « Des chiffres et des lettres - Le compte est bon ». Trouvez une combinaison
arithmétique pour atteindre la cible avant l’ordinateur.

### Jouer

- Ouvrez `LeCompteEstBonNet90.sln` dans Visual Studio, ou lancez
  `dotnet run --project LeCompteEstBonNet90/LeCompteEstBonNet90.csproj` sous Windows.
- Saisissez un prénom et cliquez sur **Lancer une manche**.
- Sélectionnez deux nombres puis choisissez +, −, × ou ÷. Chaque nombre ne peut
  être utilisé qu’une fois ; les soustractions doivent rester positives et les
  divisions tomber juste.
- Le chronomètre de 60 secondes est facultatif. Décochez **Activer le chrono**
  pour vous entraîner sans limite de temps. **Annuler** restaure la dernière
  opération ; **Valider ma solution** termine la manche et révèle la solution de
  l’ordinateur.

Battre l’ordinateur rapporte 10 points, une égalité 5 points et une défaite aucun
point. Le classement cumule les points par prénom et est enregistré dans
`highscores.json`, dans le dossier de l’application. La taille et la position de
la fenêtre, le prénom, le chronomètre, le thème et la langue sont mémorisés dans
`window-settings.json`, au même endroit.

## English

A WPF game inspired by the French TV game “Des chiffres et des lettres - Le compte est bon”. Find an arithmetic
expression that reaches the target before the computer does.

### How to play

- Open `LeCompteEstBonNet90.sln` in Visual Studio, or run
  `dotnet run --project LeCompteEstBonNet90/LeCompteEstBonNet90.csproj` on Windows.
- Enter your name and select **Start round**.
- Select two numbers and choose +, −, ×, or ÷. Each number can be used only once;
  subtraction must stay positive and division must be exact.
- The 60-second timer is optional. Clear **Enable timer** to practise without a
  time limit. **Undo** restores the last operation; **Submit my solution** ends
  the round and reveals the computer’s solution.

Beating the computer earns 10 points, a tie earns 5, and a loss earns none. The
leaderboard accumulates points by player name and is saved as `highscores.json`
in the application folder. Window size and position, player name, timer, theme,
and language preferences are saved in `window-settings.json` in the same folder.

## Español

Juego WPF inspirado en el concurso francés «Des chiffres et des lettres - Le compte est bon». Encuentra una
operación aritmética que alcance el objetivo antes que el ordenador.

### Cómo jugar

- Abre `LeCompteEstBonNet90.sln` en Visual Studio o ejecuta
  `dotnet run --project LeCompteEstBonNet90/LeCompteEstBonNet90.csproj` en Windows.
- Escribe tu nombre y pulsa **Iniciar ronda**.
- Selecciona dos números y elige +, −, × o ÷. Cada número solo se puede usar una
  vez; las restas deben ser positivas y las divisiones, exactas.
- El cronómetro de 60 segundos es opcional. Desmarca **Activar cronómetro** para
  practicar sin límite de tiempo. **Deshacer** restaura la última operación;
  **Validar mi solución** termina la ronda y muestra la solución del ordenador.

Vencer al ordenador suma 10 puntos, empatar suma 5 y perder no suma puntos. La
clasificación acumula puntos por nombre y se guarda en `highscores.json`, en la
carpeta de la aplicación. El tamaño y la posición de la ventana, el nombre, el
cronómetro, el tema y el idioma se guardan en `window-settings.json`, en la misma
carpeta.

## Deutsch

Ein WPF-Spiel, inspiriert vom französischen TV-Spiel „Des chiffres et des lettres - Le compte est bon“. Finde
einen Rechenausdruck, der die Zielzahl vor dem Computer erreicht.

### Spielanleitung

- Öffne `LeCompteEstBonNet90.sln` in Visual Studio oder starte
  `dotnet run --project LeCompteEstBonNet90/LeCompteEstBonNet90.csproj` unter Windows.
- Gib deinen Namen ein und wähle **Runde starten**.
- Wähle zwei Zahlen und dann +, −, × oder ÷. Jede Zahl darf nur einmal verwendet
  werden; Subtraktionen müssen positiv sein und Divisionen ohne Rest aufgehen.
- Die Stoppuhr mit 60 Sekunden ist optional. Deaktiviere **Stoppuhr aktivieren**,
  um ohne Zeitlimit zu üben. **Rückgängig** stellt den letzten Rechenschritt
  wieder her; **Meine Lösung abgeben** beendet die Runde und zeigt die Lösung des
  Computers.

Ein Sieg gegen den Computer bringt 10 Punkte, ein Gleichstand 5 Punkte und eine
Niederlage keine Punkte. Die Rangliste summiert Punkte pro Spielername und wird
als `highscores.json` im Anwendungsordner gespeichert. Fenstergröße und
Position, Spielername, Stoppuhr, Design und Sprache werden in
`window-settings.json` im selben Ordner gespeichert.
