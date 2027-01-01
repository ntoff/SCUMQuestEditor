using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using MaterialDesignColors;

namespace SCUMQuestEditor
{
    public partial class ColorSettingsDialog : Window
    {
        private string _selectedPrimaryColor;
        private string _selectedSecondaryColor;
        private string _selectedErrorColor;
        private bool _darkMode;
        private bool _checkForUpdatesOnStartup;
        private MainWindow? _mainWindow;

        public string PrimaryColor => _selectedPrimaryColor;
        public string SecondaryColor => _selectedSecondaryColor;
        public string ErrorColor => _selectedErrorColor;
        public bool DarkMode => _darkMode;
        public bool CheckForUpdatesOnStartup => _checkForUpdatesOnStartup;

        private static readonly Dictionary<string, Dictionary<int, Color>> s_colorMap = new()
        {
            ["Red"] = new() { [500] = MakeColor(0xEF, 0x53, 0x50) },
            ["Pink"] = new() { [500] = MakeColor(0xEC, 0x40, 0x74) },
            ["Purple"] = new() { [500] = MakeColor(0xAB, 0x47, 0xB7) },
            ["DeepPurple"] = new() { [500] = MakeColor(0x7E, 0x57, 0xC6) },
            ["Indigo"] = new() { [500] = MakeColor(0x3F, 0x51, 0xB5) },
            ["Blue"] = new() { [500] = MakeColor(0x21, 0x96, 0xF3) },
            ["LightBlue"] = new() { [500] = MakeColor(0x03, 0xA9, 0xF4) },
            ["Cyan"] = new() { [500] = MakeColor(0x00, 0xBC, 0xD4) },
            ["Teal"] = new() { [500] = MakeColor(0x00, 0x96, 0x88) },
            ["Green"] = new() { [500] = MakeColor(0x4C, 0xAF, 0x50) },
            ["LightGreen"] = new() { [500] = MakeColor(0x8D, 0xB7, 0x56) },
            ["Lime"] = new() { [500] = MakeColor(0xC0, 0xCA, 0x11) },
            ["Amber"] = new() { [500] = MakeColor(0xFF, 0xBC, 0x4D) },
            ["Orange"] = new() { [500] = MakeColor(0xFF, 0x98, 0x00) },
            ["DeepOrange"] = new() { [500] = MakeColor(0xFB, 0x8C, 0x00) },
            ["Brown"] = new() { [500] = MakeColor(0x79, 0x55, 0x48) },
            ["Grey"] = new() { [500] = MakeColor(0x9E, 0x9E, 0x9E) },
            ["BlueGrey"] = new() { [500] = MakeColor(0x60, 0x7D, 0x8B) },
        };

        private static Color MakeColor(byte r, byte g, byte b) => Color.FromArgb(255, r, g, b);

        public ColorSettingsDialog(MainWindow mainWindow, string primaryColor, string secondaryColor, string errorColor, bool darkMode = true, bool checkForUpdatesOnStartup = false)
        {
            _mainWindow = mainWindow;
            InitializeComponent();
            _selectedPrimaryColor = primaryColor;
            _selectedSecondaryColor = secondaryColor;
            _selectedErrorColor = errorColor;
            _darkMode = darkMode;
            _checkForUpdatesOnStartup = checkForUpdatesOnStartup;
            TglDarkMode.IsChecked = darkMode;
            TglAutoUpdate.IsChecked = checkForUpdatesOnStartup;

            LoadSwatches();
            
            this.Loaded += (s, e) => 
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    UpdateAllBorders();
                    ApplyTrackColors();
                }), System.Windows.Threading.DispatcherPriority.Background);
            };
        }

        private void LoadSwatches()
        {
            var swatchInfos = new List<SwatchInfo>();
            foreach (var swatch in SwatchHelper.Swatches)
            {
                var color = GetSwatchColor(swatch.Name, "500");
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                swatchInfos.Add(new SwatchInfo(swatch.Name, brush));
            }

            PrimarySwatches.ItemsSource = swatchInfos;
            SecondarySwatches.ItemsSource = swatchInfos;
            ErrorSwatches.ItemsSource = swatchInfos;

            var primarySwatch = swatchInfos.FirstOrDefault(s => s.Name == _selectedPrimaryColor);
            var secondarySwatch = swatchInfos.FirstOrDefault(s => s.Name == _selectedSecondaryColor);
            var errorSwatch = swatchInfos.FirstOrDefault(s => s.Name == _selectedErrorColor);

            if (primarySwatch != null) PrimarySwatches.SelectedItem = primarySwatch;
            else if (swatchInfos.Count > 0) PrimarySwatches.SelectedItem = swatchInfos[0];

            if (secondarySwatch != null) SecondarySwatches.SelectedItem = secondarySwatch;
            else if (swatchInfos.Count > 0) SecondarySwatches.SelectedItem = swatchInfos[0];

            if (errorSwatch != null) ErrorSwatches.SelectedItem = errorSwatch;
            else if (swatchInfos.Count > 0) ErrorSwatches.SelectedItem = swatchInfos[0];
        }

        private void OnSwatchSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender == PrimarySwatches && PrimarySwatches.SelectedItem is SwatchInfo s1)
            {
                _selectedPrimaryColor = s1.Name;
                UpdateSwatchBorder(PrimarySwatches, s1.Name);
                ApplyTrackColors();
            }
            else if (sender == SecondarySwatches && SecondarySwatches.SelectedItem is SwatchInfo s2)
            {
                _selectedSecondaryColor = s2.Name;
                UpdateSwatchBorder(SecondarySwatches, s2.Name);
            }
            else if (sender == ErrorSwatches && ErrorSwatches.SelectedItem is SwatchInfo s3)
            {
                _selectedErrorColor = s3.Name;
                UpdateSwatchBorder(ErrorSwatches, s3.Name);
            }
        }

        private void UpdateSwatchBorder(ItemsControl itemsControl, string selectedName)
        {
            foreach (var item in itemsControl.Items)
            {
                if (item is SwatchInfo si)
                {
                    var container = itemsControl.ItemContainerGenerator.ContainerFromItem(si) as Border;
                    if (container != null)
                    {
                        if (si.Name == selectedName)
                        {
                            // Use the selected primary color directly; a resource
                            // lookup here silently failed and fell back to white.
                            container.BorderBrush = new SolidColorBrush(GetColorFromName(_selectedPrimaryColor, "500"));
                        }
                        else
                        {
                            container.BorderBrush = Brushes.Transparent;
                        }
                    }
                }
            }
        }

        private void UpdateAllBorders()
        {
            var primary = PrimarySwatches.SelectedItem as SwatchInfo;
            if (primary != null) UpdateSwatchBorder(PrimarySwatches, primary.Name);
            
            var secondary = SecondarySwatches.SelectedItem as SwatchInfo;
            if (secondary != null) UpdateSwatchBorder(SecondarySwatches, secondary.Name);
            
            var error = ErrorSwatches.SelectedItem as SwatchInfo;
            if (error != null) UpdateSwatchBorder(ErrorSwatches, error.Name);
        }

        private void TglDarkMode_Checked(object sender, RoutedEventArgs e)
        {
            _darkMode = true;
            UpdateTrack(TglDarkMode);
        }

        private void TglDarkMode_Unchecked(object sender, RoutedEventArgs e)
        {
            _darkMode = false;
            UpdateTrack(TglDarkMode);
        }

        private void TglAutoUpdate_Checked(object sender, RoutedEventArgs e)
        {
            _checkForUpdatesOnStartup = true;
            UpdateTrack(TglAutoUpdate);
        }

        private void TglAutoUpdate_Unchecked(object sender, RoutedEventArgs e)
        {
            _checkForUpdatesOnStartup = false;
            UpdateTrack(TglAutoUpdate);
        }

        /// <summary>
        /// Paints both toggle tracks: the active state uses the currently
        /// selected primary color (the same color as the main buttons), the
        /// inactive state a neutral gray. Re-run whenever the primary color
        /// changes so the toggles stay in sync with the theme.
        /// </summary>
        private void ApplyTrackColors()
        {
            var onBrush = new SolidColorBrush(GetColorFromName(_selectedPrimaryColor, "500"));
            UpdateTrack(TglDarkMode, onBrush);
            UpdateTrack(TglAutoUpdate, onBrush);
        }

        private void UpdateTrack(ToggleButton toggle, Brush? onBrush = null)
        {
            if (toggle.Template?.FindName("PART_Background", toggle) is Border track)
            {
                track.Background = toggle.IsChecked == true
                    ? onBrush ?? new SolidColorBrush(GetColorFromName(_selectedPrimaryColor, "500"))
                    : new SolidColorBrush(Color.FromRgb(0x75, 0x75, 0x75));
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            CommitChanges();
            DialogResult = true;
            Close();
        }

        private void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            CommitChanges();
        }

        private void CommitChanges()
        {
            if (_mainWindow != null)
            {
                _mainWindow.Settings.DarkMode = _darkMode;
                _mainWindow.Settings.PrimaryColor = _selectedPrimaryColor;
                _mainWindow.Settings.SecondaryColor = _selectedSecondaryColor;
                _mainWindow.Settings.ErrorHighlightColor = _selectedErrorColor;
                _mainWindow.Settings.CheckForUpdatesOnStartup = _checkForUpdatesOnStartup;
                
                _mainWindow.ApplyDarkMode(_darkMode);
                _mainWindow.ApplyTheme(_selectedPrimaryColor, _selectedSecondaryColor);
                _mainWindow.ApplyErrorColor(_selectedErrorColor);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void ResetPrimaryToDefault(object sender, RoutedEventArgs e)
        {
            var swatch = PrimarySwatches.Items.Cast<SwatchInfo>().FirstOrDefault(s => s.Name == "BlueGrey");
            if (swatch != null)
            {
                PrimarySwatches.SelectedItem = swatch;
                _selectedPrimaryColor = "BlueGrey";
            }
        }

        private void ResetSecondaryToDefault(object sender, RoutedEventArgs e)
        {
            var swatch = SecondarySwatches.Items.Cast<SwatchInfo>().FirstOrDefault(s => s.Name == "Red");
            if (swatch != null)
            {
                SecondarySwatches.SelectedItem = swatch;
                _selectedSecondaryColor = "Red";
            }
        }

        private void ResetErrorToDefault(object sender, RoutedEventArgs e)
        {
            var swatch = ErrorSwatches.Items.Cast<SwatchInfo>().FirstOrDefault(s => s.Name == "Red");
            if (swatch != null)
            {
                ErrorSwatches.SelectedItem = swatch;
                _selectedErrorColor = "Red";
            }
        }

        public class SwatchInfo
        {
            public string Name { get; }
            public SolidColorBrush Brush { get; }

            public SwatchInfo(string name, SolidColorBrush brush)
            {
                Name = name;
                Brush = brush;
            }
        }

        public static Color GetColorFromName(string swatchName, string chromaticity) => GetSwatchColor(swatchName, chromaticity);

        public static Color LightenColor(Color color, double lightnessDelta = 0.25)
        {
            var hsl = ToHsl(color);
            hsl[2] = Math.Min(1.0, hsl[2] + lightnessDelta);
            return FromHsl(hsl[0], hsl[1], hsl[2], color.A);
        }

        public static Color DarkenColor(Color color, double lightnessDelta = 0.15)
        {
            var hsl = ToHsl(color);
            hsl[2] = Math.Max(0.0, hsl[2] - lightnessDelta);
            return FromHsl(hsl[0], hsl[1], hsl[2], color.A);
        }

        private static double[] ToHsl(Color color)
        {
            double r = color.R / 255.0;
            double g = color.G / 255.0;
            double b = color.B / 255.0;

            double max = Math.Max(r, Math.Max(g, b));
            double min = Math.Min(r, Math.Min(g, b));
            double l = (max + min) / 2.0;

            if (max == min)
            {
                return new double[] { 0, 0, l };
            }

            double d = max - min;
            double s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

            double h;
            if (max == r)
            {
                h = ((g - b) / d + (g < b ? 6.0 : 0.0)) / 6.0;
            }
            else if (max == g)
            {
                h = ((b - r) / d + 2.0) / 6.0;
            }
            else
            {
                h = ((r - g) / d + 4.0) / 6.0;
            }

            return new double[] { h, s, l };
        }

        private static Color FromHsl(double h, double s, double l, byte a)
        {
            double r, g, b;

            if (s == 0)
            {
                double v = (byte)(l * 255);
                r = g = b = v;
            }
            else
            {
                double v1 = l < 0.5 ? l * (1.0 + s) : l + s - l * s;
                double v2 = 2.0 * l - v1;

                r = 255 * MidValue(v1, v2, h + 1.0 / 3.0);
                g = 255 * MidValue(v1, v2, h);
                b = 255 * MidValue(v1, v2, h - 1.0 / 3.0);
            }

            return Color.FromArgb(a, (byte)Math.Round(r), (byte)Math.Round(g), (byte)Math.Round(b));
        }

        private static double MidValue(double v1, double v2, double vh)
        {
            if (vh < 0) vh += 1.0;
            if (vh > 1) vh -= 1.0;

            return vh < 1.0 / 6.0 ? v1 + (v2 - v1) * 6.0 * vh
                 : vh < 0.5 ? v2
                 : vh < 2.0 / 3.0 ? v1 + (v2 - v1) * (2.0 / 3.0 - vh) * 6.0
                 : v1;
        }

        private static Color GetSwatchColor(string swatchName, string chromaticity)
        {
            if (s_colorMap.TryGetValue(swatchName, out var colors))
            {
                if (colors.TryGetValue(int.Parse(chromaticity), out var color))
                    return color;
            }
            return Colors.Gray;
        }
    }
}
