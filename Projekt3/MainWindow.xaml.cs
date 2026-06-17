using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions; // NEU: um Auflösungen wie -4096x2731 aus Dateinamen zu entfernen
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives; // NEU: RangeBase.ValueProperty (Fortschrittsbalken-Animation)
using System.Windows.Media;
using System.Windows.Media.Animation;     // NEU: Animationen (DoubleAnimation, ColorAnimation, ...)
using System.Windows.Media.Imaging;

// HINWEIS: Der Namespace MUSS "_2026._05._20_Projekt_" heißen,
// weil MainWindow.xaml mit x:Class="_2026._05._20_Projekt_.MainWindow"
// genau diesen Namen verlangt. Deshalb bleibt er unverändert.
namespace _2026._05._20_Projekt_
{
    public partial class MainWindow : Window
    {
        // ---------- Pfade (zeigen auf Projekt3 = eigenständig) ----------
        private static readonly string FlagBaseFolder = @"C:\Users\danie\OneDrive\Área de Trabalho\Projekt2\Projekt3\Flag";
        private static readonly string EarthFolder = @"C:\Users\danie\OneDrive\Área de Trabalho\Projekt2\Projekt3\Erde";
        private static readonly string ScoreFolder = @"C:\Users\danie\OneDrive\Área de Trabalho\Projekt2\Projekt3\Score";

        // ---------- Spielzustand ----------
        private readonly Random rng = new();
        private readonly List<Flag> allFlags = new(); // Flaggen des aktuellen Modus (Ordner)
        private List<Flag> round = new();             // Flaggen der aktuellen Runde
        private int index;                            // welche Frage gerade dran ist
        private int score;                            // Punkte in dieser Runde
        private string mode = "MainMenu";             // aktueller Modus (für die Highscore-Datei)
        private bool playing;                         // false = Menü, true = Spiel läuft

        public MainWindow()
        {
            InitializeComponent();

            foreach (Button b in OptionPanel.Children.OfType<Button>())
                b.Click += Option_Click;

            MainMenuButton.Click += (s, e) => ShowMenu();

            ShowMenu();
        }

        // ---------- Modus-Einstellungen ----------
        // Welcher Modus spielt aus welchem Ordner.
        private static string FolderForMode(string modeKey)
        {
            if (modeKey == "10FlagsEasy") return Path.Combine(FlagBaseFolder, "10_Flags_Easy");
            if (modeKey == "10FlagsEurope") return Path.Combine(FlagBaseFolder, "10_Flags_Europe");
            if (modeKey == "PracticeAll") return Path.Combine(FlagBaseFolder, "All_Flags"); // NEU: alle Flaggen
            if (modeKey == "Random10") return Path.Combine(FlagBaseFolder, "All_Flags");    // NEU: alle Flaggen
            return ""; // unbekannter Modus
        }

        // NEU: wie viele Fragen pro Modus.
        private static int QuestionsForMode(string modeKey)
        {
            if (modeKey == "PracticeAll") return 20; // mehr Fragen
            return 10;
        }

        // Macht aus dem Modus-Schlüssel einen lesbaren Namen mit Leerzeichen.
        private static string DisplayModeName(string modeKey)
        {
            if (modeKey == "10FlagsEasy") return "Easy Mode";
            if (modeKey == "10FlagsEurope") return "Europe Mode";
            if (modeKey == "PracticeAll") return "All Flags Mode";
            if (modeKey == "Random10") return "10 Flags Random Mode";
            return modeKey;
        }

        // ---------- Flaggen laden ----------
        private void LoadFlags(string folder)
        {
            allFlags.Clear();
            if (!Directory.Exists(folder)) return;

            foreach (string file in Directory.GetFiles(folder, "*.png"))
            {
                string name = Path.GetFileNameWithoutExtension(file); // Flag_of_United_Kingdom_Flat_Round_Corner
                name = name.Replace("Flag_of_", "").Replace("_Flat_Round_Corner", "");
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

            // NEU: Fortschrittsbalken zurücksetzen (laufende Animation stoppen)
            RoundProgress.BeginAnimation(RangeBase.ValueProperty, null);
            RoundProgress.Value = 0;

            BuildScoreboard();

            ShowEarthImage();
            AnimateFlagIn(); // NEU

            string[] labels = { "10 Flags — Easy", "10 Flags — Europe", "Practice — All", "Random 10" };
            string[] keys = { "10FlagsEasy", "10FlagsEurope", "PracticeAll", "Random10" };

            var buttons = OptionPanel.Children.OfType<Button>().ToList();
            for (int i = 0; i < buttons.Count; i++)
                SetButton(buttons[i], labels[i], keys[i]);

            MainMenuButton.Visibility = Visibility.Collapsed;
            AnimateOptionsIn(); // NEU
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
            LoadFlags(FolderForMode(modeKey));

            if (allFlags.Count == 0)
            {
                MessageBox.Show("Dieser Modus ist noch nicht eingerichtet.", "Hinweis");
                return;
            }

            // GEÄNDERT: Anzahl der Fragen je nach Modus.
            round = allFlags.OrderBy(_ => rng.Next()).Take(QuestionsForMode(modeKey)).ToList();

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
            AnimateFlagIn(); // NEU: Flagge zoomt/blendet rein

            ModeText.Text = "Mode: " + DisplayModeName(mode);
            ScoreText.Text = "Score: " + score;
            ProgressText.Text = $"Progress: {index + 1} / {round.Count}";
            AnimateProgress(index + 1, round.Count); // NEU

            // Antworten = das richtige Land + 3 zufällige falsche, danach mischen.
            List<string> answers = allFlags
                .Where(f => f.Country != current.Country)
                .OrderBy(_ => rng.Next())
                .Take(3)
                .Select(f => f.Country)
                .ToList();

            answers.Add(current.Country);
            answers = answers.OrderBy(_ => rng.Next()).ToList();

            var buttons = OptionPanel.Children.OfType<Button>().ToList();
            for (int i = 0; i < buttons.Count; i++)
            {
                if (i < answers.Count)
                    SetButton(buttons[i], answers[i], answers[i]); // im Spiel steht im Tag der Ländername
                else
                    buttons[i].Visibility = Visibility.Collapsed;
            }

            AnimateOptionsIn(); // NEU: Antworten blenden rein
        }

        // Einen der vier Buttons als normalen, weißen, klickbaren Button setzen.
        private static void SetButton(Button b, string content, string tag)
        {
            b.Content = content;
            b.Tag = tag;
            b.Visibility = Visibility.Visible;
            b.IsEnabled = true;
            b.Background = new SolidColorBrush(Colors.White); // NEU: eigene Brush, damit die Farbe animiert werden kann
            b.Foreground = Brushes.Black;
            b.RenderTransform = Transform.Identity;            // NEU: alte Pop/Shake-Animation zurücksetzen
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

            // Buttons einfärben (sanfter Farbübergang) und sperren.
            foreach (Button b in OptionPanel.Children.OfType<Button>())
            {
                if ((string)b.Tag == correct)
                    AnimateColor(b, Color.FromRgb(0x86, 0xEF, 0xAC)); // richtige Antwort = grün
                else if (b == clicked)
                    AnimateColor(b, Color.FromRgb(0xFC, 0xA5, 0xA5)); // falsch geklickt = rot

                b.IsEnabled = false;
            }

            // NEU: kleine Belohnungs-/Fehler-Animation
            if (right) { Pop(clicked); Pop(ScoreText); }
            else Shake(clicked);

            ScoreText.Text = "Score: " + score;

            // kurz die Farbe zeigen, dann automatisch zur nächsten Flagge.
            await Task.Delay(900);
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

            ModeText.Text = $"Mode: {DisplayModeName(mode)} (Finished)";
            ProgressText.Text = $"Progress: {round.Count} / {round.Count}";
            BuildScoreboard();

            MainMenuButton.Visibility = Visibility.Visible;

            MessageBox.Show($"Runde fertig! Punkte: {score} / {round.Count}", "Fertig");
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

        // ========== NEU: Animationen ==========

        // Flagge sanft einblenden + leicht hineinzoomen (mit kleinem Überschwingen).
        private void AnimateFlagIn()
        {
            FlagImage.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(350)));

            if (FlagImage.RenderTransform is ScaleTransform st)
            {
                var zoom = new DoubleAnimation(0.9, 1, TimeSpan.FromMilliseconds(400))
                {
                    EasingFunction = new BackEase { Amplitude = 0.4, EasingMode = EasingMode.EaseOut }
                };
                st.BeginAnimation(ScaleTransform.ScaleXProperty, zoom);
                st.BeginAnimation(ScaleTransform.ScaleYProperty, zoom);
            }
        }

        // Die Antwort-Buttons gemeinsam kurz einblenden.
        private void AnimateOptionsIn()
        {
            OptionPanel.BeginAnimation(UIElement.OpacityProperty,
                new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(300)));
        }

        // Fortschrittsbalken weich auf den neuen Wert bewegen.
        private void AnimateProgress(int value, int max)
        {
            RoundProgress.Maximum = max;
            RoundProgress.BeginAnimation(RangeBase.ValueProperty,
                new DoubleAnimation(value, TimeSpan.FromMilliseconds(350)) { EasingFunction = new CubicEase() });
        }

        // Hintergrundfarbe eines Buttons sanft umfärben (grün/rot).
        private static void AnimateColor(Button b, Color to)
        {
            if (b.Background is SolidColorBrush brush && !brush.IsFrozen)
                brush.BeginAnimation(SolidColorBrush.ColorProperty,
                    new ColorAnimation(to, TimeSpan.FromMilliseconds(250)));
            else
                b.Background = new SolidColorBrush(to);
        }

        // Kurzer "Pop" (vergrößern und zurück) – für richtige Antwort & Score.
        private static void Pop(FrameworkElement el)
        {
            el.RenderTransformOrigin = new Point(0.5, 0.5);
            var st = new ScaleTransform(1, 1);
            el.RenderTransform = st;

            var pop = new DoubleAnimationUsingKeyFrames();
            pop.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            pop.KeyFrames.Add(new EasingDoubleKeyFrame(1.18, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(130))));
            pop.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(280)))
            {
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut }
            });

            st.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, pop.Clone());
        }

        // Kurzes "Wackeln" nach links/rechts – für falsche Antwort.
        private static void Shake(FrameworkElement el)
        {
            var tt = new TranslateTransform();
            el.RenderTransform = tt;

            var shake = new DoubleAnimationUsingKeyFrames();
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(0))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(-10, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(60))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(10, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(-7, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(180))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(7, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(240))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(300))));

            tt.BeginAnimation(TranslateTransform.XProperty, shake);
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
