using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace SCUMQuestEditor
{
    /// <summary>
    /// Generic free-form string list editor. Used for CatchFish lists (fish classes,
    /// rods, baits, circular area names) where no fixed data file exists.
    /// </summary>
    public partial class EditStringListDialog : Window
    {
        private readonly List<string> _items;

        public List<string> SelectedItems { get; private set; } = new List<string>();

        public EditStringListDialog(string title, List<string>? initialItems, List<string>? suggestions = null)
        {
            InitializeComponent();
            Title = title;
            _items = initialItems != null ? new List<string>(initialItems) : new List<string>();

            if (suggestions != null && suggestions.Count > 0)
            {
                LstSuggestions.ItemsSource = suggestions;
                SuggestionsCard.Visibility = Visibility.Visible;
            }

            RefreshList();
        }

        private void BtnAddChecked_Click(object sender, RoutedEventArgs e)
        {
            var checkedItems = LstSuggestions.SelectedItems.Cast<string>().ToList();
            if (checkedItems.Count == 0) return;

            foreach (var item in checkedItems)
            {
                if (!_items.Contains(item))
                {
                    _items.Add(item);
                }
            }
            RefreshList();
        }

        private void RefreshList()
        {
            LstItems.ItemsSource = null;
            LstItems.ItemsSource = _items.ToList();
        }

        private void BtnRemoveSelected_Click(object sender, RoutedEventArgs e)
        {
            var toRemove = LstItems.SelectedItems.Cast<string>().ToList();
            if (toRemove.Count == 0) return;

            foreach (var item in toRemove)
            {
                _items.Remove(item);
            }
            RefreshList();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            _items.Clear();
            RefreshList();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            SelectedItems = _items.ToList();
            DialogResult = true;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
