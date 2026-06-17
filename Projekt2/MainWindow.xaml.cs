using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions; // NEU: um Auflösungen wie -4096x2731 aus Dateinamen zu entfernen
using System.Threading.Tasks; // für die kurze Pause (Task.Delay) vor dem automatischen Weiterspringen
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// HINWEIS: Der Namespace MUSS "_2026._05._20_Projekt_" heißen,
// weil MainWindow.xaml mit x:Class="_2026._05._20_Projekt_.MainWindow"
// genau diesen Namen verlangt. Deshalb bleibt er unverändert.
namespace _2026._05._20_Projekt_
{
    public partial class MainWindow : Window
    {
        // ---------- Einstellungen / Pfade ----------
        private const int FlagsPerRound = 10;

        // Basis-Ordner; jeder Modus hat darunter einen eigenen Unterordner (siehe FolderForMode).
        private static readonly string FlagBaseFolder = @"C:\Users\danie\OneDrive\Área de Trabalho\Projekt2\Projekt2\Flag";
        private static readonly string EarthFolder = @"C:\Users\danie\OneDrive\Área de Trabalho\Projekt2\Projekt2\Erde";
        private static readonly string ScoreFolder = @"C:\Users\danie\OneDrive\Área de Trabalho\Projekt2\Projekt2\Score";

        // ---------- Spielzustand ----------
        private readonly Random rng = new();
        private readonly List<Flag> allFlags = new(); // Flaggen des aktuellen Modus (Ordner)
        private List<Flag> round = new();             // Flaggen der aktuellen Runde
        private int index;                            // welche Frage gerade dran ist
        private int score;                            // Punkte in dieser Runde
        private string mode = "MainMenu";             // aktueller Modus (für die Highscore-Datei)
        private bool playing;                         // false = Menü, true = Spiel läuft

        // NEU: Kürzel für "die vier Buttons im OptionPanel" – spart das wiederholte OfType<Button>().
        private List<Button> Buttons => OptionPanel.Children.OfType<Button>().ToList();

        public MainWindow()
        {
            InitializeComponent();

            foreach (Button b in Buttons)         // GEÄNDERT: nutzt das neue Kürzel
                b.Click += Option_Click;

            MainMenuButton.Click += (s, e) => ShowMenu();

            ShowMenu();    // Startbildschirm anzeigen (Flaggen werden erst beim Start einer Runde geladen)
        }

        // ---------- Ordner pro Modus ----------
        // Hier legst du fest, welcher Modus aus welchem Ordner spielt.
        // GEÄNDERT: aus den vier if-Zeilen eine kompakte switch-Zuordnung gemacht.
        private static string FolderForMode(string modeKey) => modeKey switch
        {
            "10FlagsEasy"   => Path.Combine(FlagBaseFolder, "10_Flags_Easy"),
            "10FlagsEurope" => Path.Combine(FlagBaseFolder, "10_Flags_Europe"),
            "PracticeAll"   => Path.Combine(FlagBaseFolder, "All_Flags"), // alle Flaggen
            "Random10"      => Path.Combine(FlagBaseFolder, "All_Flags"), // ganze Welt, gleicher Ordner wie Practice All
            _               => ""                                         // unbekannter Modus
        };

        // ---------- Flaggen laden ----------
        // Lädt aus dem übergebenen Ordner und macht aus dem Dateinamen einen Ländernamen.
        private void LoadFlags(string folder)
        {
            allFlags.Clear();
            if (!Directory.Exists(folder)) return;

            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file); // Flag_of_United_Kingdom_Flat_Round_Corner
                name = name.Replace("Flag_of_", "");                  // United_Kingdom_Flat_Round_Corner
                name = name.Replace("_Flat_Round_Corner", "");        // United_Kingdom
                name = Regex.Replace(name, @"-\d+x\d+", "");          // NEU: Auflösung wie -4096x2731 entfernen (Guinea-Bissau bleibt heil)
                name = name.Replace("_", " ").Trim();                 // United Kingdom

                allFlags.Add(new Flag(name, file));
            }
        }

        // ---------- Startbildschirm (Menü) ----------
        private void ShowMenu()
        {
            playing = false;
            mode = "MainMenu";

            ModeText.Text = "Mode: Main Menu";
            ScoreText.Text = "Score: 0";
            ProgressText.Text = "Progress: 0 / 0";
            BuildScoreboard();

            ShowEarthImage();

            // Die vier Buttons wieder als Menü-Buttons beschriften.
            string[] labels = { "10 Flags — Easy", "10 Flags — Europe", "Practice — All", "Random 10" };
            string[] keys = { "10FlagsEasy", "10FlagsEurope", "PracticeAll", "Random10" };

            var buttons = Buttons;                 // GEÄNDERT: nutzt das neue Kürzel
            for (int i = 0; i < buttons.Count; i++)
                SetButton(buttons[i], labels[i], keys[i]); // im Menü steht im Tag der Modus-Name

            MainMenuButton.Visibility = Visibility.Collapsed;
        }

        // Zeigt das Erde-Bild aus dem Erde-Ordner.
        private void ShowEarthImage()
        {
            string? earth = Directory.Exists(EarthFolder)
                ? Directory.GetFiles(EarthFolder, "*.png").FirstOrDefault()
                : null;

            FlagImage.Source = earth != null ? LoadImage(earth) : null;
        }

        // ---------- Eine Runde starten ----------
        private void StartRound(string modeKey)
        {
            // zuerst die Flaggen aus dem Ordner dieses Modus laden.
            LoadFlags(FolderForMode(modeKey));

            if (allFlags.Count == 0)
            {
                MessageBox.Show("Dieser Modus ist noch nicht eingerichtet.", "Hinweis");
                return;
            }

            // NEU: Practice All nimmt ALLE Flaggen, alle anderen Modi 10 zufällige.
            int count = (modeKey == "PracticeAll") ? allFlags.Count : FlagsPerRound;
            round = allFlags.OrderBy(_ => rng.Next()).Take(count).ToList();

            mode = modeKey;
            score = 0;
            index = 0;
            playing = true;

            MainMenuButton.Visibility = Visibility.Visible;
            ShowQuestion();
        }

        // ---------- Eine Frage anzeigen ----------
        private void ShowQuestion()
        {
            Flag current = round[index];

            FlagImage.Source = LoadImage(current.Path);
            ModeText.Text = "Mode: " + DisplayModeName(mode);
            ScoreText.Text = "Score: " + score;
            ProgressText.Text = $"Progress: {index + 1} / {round.Count}";

            // Antworten = das richtige Land + 3 zufällige falsche, danach mischen.
            List<string> answers = allFlags
                .Where(f => f.Country != current.Country)
                .OrderBy(_ => rng.Next())
                .Take(3)
                .Select(f => f.Country)
                .ToList();

            answers.Add(current.Country);
            answers = answers.OrderBy(_ => rng.Next()).ToList();

            var buttons = Buttons;                 // GEÄNDERT: nutzt das neue Kürzel
            for (int i = 0; i < buttons.Count; i++)
            {
                if (i < answers.Count)
                    SetButton(buttons[i], answers[i], answers[i]); // im Spiel steht im Tag der Ländername
                else
                    buttons[i].Visibility = Visibility.Collapsed;
            }
        }

        // Einen der vier Buttons als normalen, weißen, klickbaren Button setzen.
        private static void SetButton(Button b, string content, string tag)
        {
            b.Content = content;
            b.Tag = tag;
            b.Visibility = Visibility.Visible;
            b.IsEnabled = true;
            b.Background = Brushes.White;
            b.Foreground = Brushes.Black;
        }

        // ---------- Klick auf einen der vier Buttons ----------
        private async void Option_Click(object sender, RoutedEventArgs e)
        {
            Button clicked = (Button)sender;

            // Im Menü: den gewählten Modus starten.
            if (!playing)
            {
                StartRound((string)clicked.Tag);
                return;
            }

            // Im Spiel: Antwort prüfen.
            string correct = round[index].Country;
            bool right = (string)clicked.Tag == correct;

            if (right) score++;

            // Alle Buttons einfärben und sperren.
            foreach (Button b in Buttons)          // GEÄNDERT: nutzt das neue Kürzel
            {
                if ((string)b.Tag == correct)
                    b.Background = Brushes.LightGreen;  // richtige Antwort = grün
                else if (b == clicked)
                    b.Background = Brushes.LightCoral;  // falsch geklickt = rot

                b.IsEnabled = false;
            }

            ScoreText.Text = "Score: " + score;

            // kurz die Farbe zeigen (0,8 Sek.) und dann automatisch zur nächsten Flagge.
            await Task.Delay(800);
            NextQuestion();
        }

        // ---------- Nächste Frage / Runde beenden ----------
        private void NextQuestion()
        {
            if (!playing) return; // Schutz: falls währenddessen "Main Menu" gedrückt wurde

            index++;
            if (index < round.Count)
                ShowQuestion();
            else
                FinishRound();
        }

        private void FinishRound()
        {
            playing = false;
            SaveScore(mode, score);

            // GEÄNDERT: Pop-up zeigen; nach dem Schließen geht es direkt zurück ins Hauptmenü.
            MessageBox.Show($"Runde fertig! Punkte: {score} / {round.Count}", "Fertig");
            ShowMenu();
        }

        // ---------- Highscore speichern (einfache Textdatei) ----------
        // Format pro Modus-Datei: "letzte beste runden"  z.B. "7 9 5"
        private void SaveScore(string modeKey, int newScore)
        {
            Directory.CreateDirectory(ScoreFolder);
            string file = Path.Combine(ScoreFolder, modeKey + ".txt");

            int best = newScore;
            int rounds = 1;

            if (File.Exists(file))
            {
                string[] parts = File.ReadAllText(file).Split(' ');
                if (parts.Length == 3)
                {
                    best = Math.Max(int.Parse(parts[1]), newScore);
                    rounds = int.Parse(parts[2]) + 1;
                }
            }

            File.WriteAllText(file, $"{newScore} {best} {rounds}");
        }

        // Macht aus dem Modus-Schlüssel einen lesbaren Namen mit Leerzeichen.
        // GEÄNDERT: aus den vier if-Zeilen eine kompakte switch-Zuordnung gemacht.
        private static string DisplayModeName(string modeKey) => modeKey switch
        {
            "10FlagsEasy"   => "Easy Mode",
            "10FlagsEurope" => "Europe Mode",
            "PracticeAll"   => "All Flags Mode",
            "Random10"      => "10 Flags Random Mode",
            _               => modeKey
        };

        // ---------- Scoreboard (vertikale Tabelle) ----------
        private void BuildScoreboard()
        {
            ScoresPanel.Children.Clear();

            string[] files = Directory.Exists(ScoreFolder)
                ? Directory.GetFiles(ScoreFolder, "*.txt")
                : Array.Empty<string>();

            if (files.Length == 0)
            {
                AddRow("No scores yet.", false);
                return;
            }

            foreach (string file in files)
            {
                string modeKey = Path.GetFileNameWithoutExtension(file);
                string[] parts = File.ReadAllText(file).Split(' ');
                if (parts.Length != 3) continue;

                AddRow(DisplayModeName(modeKey), true); // Modus-Überschrift
                AddDivider();
                AddRow("Rounds: " + parts[2], false);
                AddDivider();
                AddRow("Last Score: " + parts[0], false);
                AddDivider();
                AddRow("Best Score: " + parts[1], false);
                AddDivider();

                ScoresPanel.Children.Add(new TextBlock { Height = 10 }); // Abstand zum nächsten Modus
            }
        }

        // Textzeile direkt in die Tabelle einfügen (bold = Überschrift).
        private void AddRow(string text, bool bold)
        {
            ScoresPanel.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = bold ? 13 : 12,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
                Foreground = bold ? Brushes.Black : new SolidColorBrush(Color.FromRgb(0x47, 0x55, 0x69)),
                Margin = new Thickness(0, 3, 0, 3)
            });
        }

        // Eine dünne Trennlinie zwischen den Zeilen.
        private void AddDivider()
        {
            ScoresPanel.Children.Add(new Border
            {
                Height = 1,
                Background = new SolidColorBrush(Color.FromRgb(0xE5, 0xE7, 0xEB))
            });
        }

        // ---------- kleiner Helfer: Bild laden ----------
        private static BitmapImage LoadImage(string path)
        {
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.UriSource = new Uri(path);
            img.EndInit();
            return img;
        }

        // Eine Flagge = Ländername + Pfad zum Bild.
        private record Flag(string Country, string Path);
    }
}
