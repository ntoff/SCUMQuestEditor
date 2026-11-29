using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Text.RegularExpressions;
using SCUMQuestEditor.Models;

namespace SCUMQuestEditor
{
    public partial class EditMapLocationsDialog : Window
    {
        public ObservableCollection<MapLocation> MapLocations { get; set; } = new ObservableCollection<MapLocation>();

        private bool _hasUnappliedChanges = false;

        public EditMapLocationsDialog(List<MapLocation> initialLocations)
        {
            InitializeComponent();

            foreach (var loc in initialLocations)
            {
                MapLocations.Add(new MapLocation
                {
                    Location = new MapLocationEntry
                    {
                        X = loc.Location.X,
                        Y = loc.Location.Y,
                        Z = loc.Location.Z
                    },
                    SizeFactor = loc.SizeFactor
                });
            }

            LocationList.ItemsSource = MapLocations;

            // Set defaults
            TxtX.Text = "0.0000";
            TxtY.Text = "0.0000";
            TxtZ.Text = "0.0000";
            TxtSizeFactor.Text = "1.00";

            // Wire up PreviewTextInput for float validation
            TxtX.PreviewTextInput += FloatPreviewTextInput;
            TxtY.PreviewTextInput += FloatPreviewTextInput;
            TxtZ.PreviewTextInput += FloatPreviewTextInput;
            TxtSizeFactor.PreviewTextInput += FloatPreviewTextInput;

            // Also handle paste operations
            DataObject.AddPastingHandler(TxtX, FloatPasting);
            DataObject.AddPastingHandler(TxtY, FloatPasting);
            DataObject.AddPastingHandler(TxtZ, FloatPasting);
            DataObject.AddPastingHandler(TxtSizeFactor, FloatPasting);

            // Wire up double-click to edit
            LocationList.MouseDoubleClick += LocationList_MouseDoubleClick;
        }

        private static readonly Regex s_floatRegex = new(@"^\d*\.?\d*$", RegexOptions.Compiled);

        private void FloatPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            // Allow backspace, delete, tab, etc. (empty text means control key)
            if (string.IsNullOrEmpty(e.Text)) return;

            // Validate the typed character against float pattern
            e.Handled = !s_floatRegex.IsMatch(e.Text);
        }

        private void FloatPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));
                e.Handled = !s_floatRegex.IsMatch(text);
            }
            else
            {
                e.Handled = true;
            }
        }


        private void BtnParse_Click(object sender, RoutedEventArgs e)
        {
            string input = TxtLocationString.Text;

            Regex regex = new Regex(@"\{X\s*=\s*(-?\d+(?:\.\d+)?)\s+Y\s*=\s*(-?\d+(?:\.\d+)?)\s+Z\s*=\s*(-?\d+(?:\.\d+)?)");

            Match match = regex.Match(input);

            if (match.Success)
            {
                // Using InvariantCulture ensures consistent decimal parsing regardless of system locale
                double x = double.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                double y = double.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                double z = double.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture);

                TxtX.Text = x.ToString("F4");
                TxtY.Text = y.ToString("F4");
                TxtZ.Text = z.ToString("F4");
                TxtSizeFactor.Text = "1.00";
            }
            else
            {
                MessageBox.Show(
                    "Could not parse location string.\n" +
                    "Accepted formats:\n" +
                    "{X=... Y=... Z=...}\n" +
                    "{X=... Y=... Z=...|P=... R=...}",
                    "Parse Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearInputFields()
        {
            TxtX.Text = "0.0000";
            TxtY.Text = "0.0000";
            TxtZ.Text = "0.0000";
            TxtSizeFactor.Text = "1.00";
            TxtLocationString.Clear();
        }

        private void BtnAddUpdate_Click(object sender, RoutedEventArgs e)
        {
            if (double.TryParse(TxtX.Text, out double x) &&
                double.TryParse(TxtY.Text, out double y) &&
                double.TryParse(TxtZ.Text, out double z) &&
                double.TryParse(TxtSizeFactor.Text, out double sizeFactor))
            {
                var newLocation = new MapLocation
                {
                    Location = new MapLocationEntry { X = x, Y = y, Z = z },
                    SizeFactor = sizeFactor
                };

                MapLocations.Add(newLocation);

                LocationList.ItemsSource = null;
                LocationList.ItemsSource = MapLocations;

                // Clear inputs to show values have been applied
                ClearInputFields();
            }
            else
            {
                MessageBox.Show("Please enter valid coordinates and size factor.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnEditSelected_Click(object sender, RoutedEventArgs e)
        {
            if (LocationList.SelectedItem is MapLocation selectedLoc)
            {
                TxtX.Text = selectedLoc.Location.X.ToString("F4");
                TxtY.Text = selectedLoc.Location.Y.ToString("F4");
                TxtZ.Text = selectedLoc.Location.Z.ToString("F4");
                TxtSizeFactor.Text = selectedLoc.SizeFactor.ToString("F2");

                TxtLocationString.Text = $"{{X={selectedLoc.Location.X} Y={selectedLoc.Location.Y} Z={selectedLoc.Location.Z}}}";

                _hasUnappliedChanges = true;
                StkApplyEdit.Visibility = Visibility.Visible;
            }
            else
            {
                MessageBox.Show("Please select a location to edit.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnRemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            if (LocationList.SelectedItem is MapLocation selectedLoc)
            {
                MapLocations.Remove(selectedLoc);
                LocationList.ItemsSource = null;
                LocationList.ItemsSource = MapLocations;
            }
            else
            {
                MessageBox.Show("Please select a location to remove.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (_hasUnappliedChanges)
            {
                var result = MessageBox.Show(
                    "You have unapplied settings. Do you really want to go back?",
                    "Unapplied Changes",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            DialogResult = true;
            Close();
        }

        private void BtnCancelEdit_Click(object sender, RoutedEventArgs e)
        {
            ClearInputFields();
            _hasUnappliedChanges = false;
            StkApplyEdit.Visibility = Visibility.Collapsed;
        }

        private void BtnApplyEdit_Click(object sender, RoutedEventArgs e)
        {
            if (LocationList.SelectedItem is MapLocation selectedLoc)
            {
                if (double.TryParse(TxtX.Text, out double x) &&
                    double.TryParse(TxtY.Text, out double y) &&
                    double.TryParse(TxtZ.Text, out double z) &&
                    double.TryParse(TxtSizeFactor.Text, out double sizeFactor))
                {
                    selectedLoc.Location.X = x;
                    selectedLoc.Location.Y = y;
                    selectedLoc.Location.Z = z;
                    selectedLoc.SizeFactor = sizeFactor;

                    // Refresh the DataGrid to show updated values
                    LocationList.ItemsSource = null;
                    LocationList.ItemsSource = MapLocations;

                    ClearInputFields();
                    _hasUnappliedChanges = false;
                    StkApplyEdit.Visibility = Visibility.Collapsed;
                }
                else
                {
                    MessageBox.Show("Please enter valid coordinates and size factor.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show("Please select a location to update.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void BtnMap_Click(object sender, RoutedEventArgs e)
        {
            var mapDialog = new MapViewDialog((x, y, z) =>
            {
                TxtX.Text = x.ToString("F3");
                TxtY.Text = y.ToString("F3");
                TxtZ.Text = z.ToString("F3");
            }, MapLocations.ToList());
            mapDialog.Owner = this;
            mapDialog.ShowDialog();
        }

        private void LocationList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            BtnEditSelected_Click(sender, e);
        }
    }
}
