#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SCUMQuestEditor.Models;
using ModelsCondition = SCUMQuestEditor.Models.Condition;

namespace SCUMQuestEditor
{
    public partial class QuestWizardDialog : Window
    {
        private readonly MainWindow _owner;
        private int _currentPage;

        private readonly ObservableCollection<ModelsCondition> _conditions = new();
        private readonly ObservableCollection<SkillReward> _skills = new();
        private readonly ObservableCollection<TradeDealReward> _tradeDeals = new();
        private readonly ObservableCollection<string> _rewardItems = new();

        private ModelsCondition? _selectedCondition;

        private readonly Regex s_digitsRegex = new(@"^\d*$", RegexOptions.Compiled);
        private readonly Regex s_floatRegex = new(@"^\d*\.?\d*$", RegexOptions.Compiled);

        /// <summary>The quest built by the wizard. Only set when the wizard completed successfully.</summary>
        public TradeDeal? ResultQuest { get; private set; }

        public QuestWizardDialog(MainWindow owner)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            InitializeComponent();

            LvWizConditions.ItemsSource = _conditions;
            LvWizSkills.ItemsSource = _skills;
            LvWizTradeDeals.ItemsSource = _tradeDeals;
            _tradeDeals.CollectionChanged += (_, _) => GridViewColumnAutoFit.AutoFit(LvWizTradeDeals);
            LvWizRewardItems.ItemsSource = _rewardItems;

            WizCbNpc.SelectedIndex = 0;
            WizCbTier.SelectedIndex = 0;

            UpdatePage();
            UpdateTotalRewards();
        }

        // ------------------------------------------------------------------
        // Navigation
        // ------------------------------------------------------------------

        private void UpdatePage()
        {
            PnlBasicInfo.Visibility = _currentPage == 0 ? Visibility.Visible : Visibility.Collapsed;
            PnlConditions.Visibility = _currentPage == 1 ? Visibility.Visible : Visibility.Collapsed;
            PnlRewards.Visibility = _currentPage == 2 ? Visibility.Visible : Visibility.Collapsed;

            WizBtnBack.IsEnabled = _currentPage > 0;
            WizBtnNext.Visibility = _currentPage < 2 ? Visibility.Visible : Visibility.Collapsed;
            WizBtnFinish.Visibility = _currentPage == 2 ? Visibility.Visible : Visibility.Collapsed;

            UpdateStepIndicator();
            UpdateNextButtonState();
            UpdateFinishButtonState();
        }

        private void UpdateStepIndicator()
        {
            SetStep(StepCircle1, StepNum1, StepLabel1, _currentPage == 0);
            SetStep(StepCircle2, StepNum2, StepLabel2, _currentPage == 1);
            SetStep(StepCircle3, StepNum3, StepLabel3, _currentPage == 2);
        }

        private void SetStep(Border circle, TextBlock number, TextBlock label, bool active)
        {
            var bodyBrush = TryFindResource("MaterialDesignBody") as Brush;

            if (active)
            {
                circle.Background = TryFindResource("PrimaryHueMidBrush") as Brush ?? Brushes.Transparent;
                circle.BorderThickness = new Thickness(0);
                number.Foreground = Brushes.White;
                number.Opacity = 1.0;
                label.FontWeight = FontWeights.SemiBold;
                label.Opacity = 1.0;
            }
            else
            {
                circle.Background = Brushes.Transparent;
                circle.BorderBrush = TryFindResource("MaterialDesignDivider") as Brush;
                circle.BorderThickness = new Thickness(1.5);
                number.Foreground = bodyBrush ?? Brushes.Gray;
                number.Opacity = 0.6;
                label.FontWeight = FontWeights.Normal;
                label.Opacity = 0.6;
            }
        }

        private void WizBtnNext_Click(object sender, RoutedEventArgs e)
        {
            // Defensive guard: never leave the conditions page while conditions are empty or invalid.
            if (_currentPage == 1 && GetConditionsValidationMessage() != null)
                return;

            if (_currentPage < 2)
            {
                _currentPage++;
                UpdatePage();
            }
        }

        private void WizBtnBack_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPage > 0)
            {
                _currentPage--;
                UpdatePage();
            }
        }

        private void WizBtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // ------------------------------------------------------------------
        // Page 1: Basic Info
        // ------------------------------------------------------------------

        private string GetSelectedNpcTag()
        {
            return (WizCbNpc.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Armorer";
        }

        // ------------------------------------------------------------------
        // Page 2: Conditions
        // ------------------------------------------------------------------

        /// <summary>
        /// Returns null when the conditions are valid (at least one condition exists and every
        /// condition has its required data), otherwise a message describing the first problem.
        /// </summary>
        private string? GetConditionsValidationMessage()
        {
            if (_conditions.Count == 0)
                return "Add at least one condition to continue.";

            for (int i = 0; i < _conditions.Count; i++)
            {
                var condition = _conditions[i];
                string caption = string.IsNullOrEmpty(condition.TrackingCaption)
                    ? $"Condition {i + 1}"
                    : condition.TrackingCaption;

                if (condition is EliminationCondition elimination)
                {
                    if (elimination.TargetCharacters == null || elimination.TargetCharacters.Count == 0)
                        return $"'{caption}' (Elimination) needs at least one target character.";
                }
                else if (condition is FetchCondition fetch)
                {
                    if (fetch.RequiredItems == null || fetch.RequiredItems.Count == 0)
                        return $"'{caption}' (Fetch) needs at least one required item.";
                }
                else if (condition is InteractionCondition interaction)
                {
                    if (interaction.Locations == null || interaction.Locations.Count == 0)
                        return $"'{caption}' (Interaction) needs at least one interaction location.";
                }
            }

            return null;
        }

        /// <summary>
        /// Enables the Next button only when the conditions page is not active or the conditions
        /// are valid and non-empty. Shows an inline hint explaining why Next is disabled.
        /// </summary>
        private void UpdateNextButtonState()
        {
            if (_currentPage != 1)
            {
                WizBtnNext.IsEnabled = true;
                WizTxtConditionsHint.Visibility = Visibility.Collapsed;
                return;
            }

            string? message = GetConditionsValidationMessage();
            WizBtnNext.IsEnabled = message == null;

            if (message != null)
            {
                WizTxtConditionsHint.Text = message;
                WizTxtConditionsHint.Visibility = Visibility.Visible;
            }
            else
            {
                WizTxtConditionsHint.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnWizAddCatchFish_Click(object sender, RoutedEventArgs e)
        {
            var condition = new CatchFishCondition
            {
                TrackingCaption = "Catch Fish",
                SequenceIndex = 0,
                CanBeAutoCompleted = true,
                FishClass = new List<string>(),
                FishingRod = new List<string>(),
                FishingBait = new List<string>(),
                CircularAreaName = new List<string>(),
                LocationsShownOnMap = new List<MapLocation>()
            };
            _conditions.Add(condition);
            LvWizConditions.SelectedItem = condition;
            UpdateNextButtonState();
        }

        private void UpdateCatchFishCounts()
        {
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            WizLblFishClassCount.Text = $"{catchFish.FishClass?.Count ?? 0} selected";
            WizLblFishRodCount.Text = $"{catchFish.FishingRod?.Count ?? 0} selected";
            WizLblFishBaitCount.Text = $"{catchFish.FishingBait?.Count ?? 0} selected";
        }

        private bool _suppressFishTypeSelection;

        /// <summary>
        /// Selects the combo item whose Tag matches the given FishType value. Unknown values
        /// (hand-written quest files) get a temporary item so they survive round-trips.
        /// </summary>
        private void SetWizFishType(string value)
        {
            _suppressFishTypeSelection = true;
            foreach (ComboBoxItem item in WizEdFishType.Items)
            {
                if (string.Equals(item.Tag?.ToString() ?? "", value, StringComparison.Ordinal))
                {
                    WizEdFishType.SelectedItem = item;
                    _suppressFishTypeSelection = false;
                    return;
                }
            }

            var extra = new ComboBoxItem { Content = string.IsNullOrEmpty(value) ? "Any" : value, Tag = value };
            WizEdFishType.Items.Add(extra);
            WizEdFishType.SelectedItem = extra;
            _suppressFishTypeSelection = false;
        }

        private void WizEdFishType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressFishTypeSelection) return;
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            catchFish.FishType = WizEdFishType.SelectedItem is ComboBoxItem item ? item.Tag?.ToString() ?? "" : "";
            UpdateNextButtonState();
        }

        private void WizEdFishHourStart_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            if (int.TryParse(WizEdFishHourStart.Text, out int value))
            {
                if (value < 0) value = 0;
                else if (value > 24) value = 24;
                catchFish.HourOfTheDayStart = value;
            }
            else
            {
                catchFish.HourOfTheDayStart = null;
            }
        }

        private void WizEdFishHourEnd_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            if (int.TryParse(WizEdFishHourEnd.Text, out int value))
            {
                if (value < 0) value = 0;
                else if (value > 24) value = 24;
                catchFish.HourOfTheDayEnd = value;
            }
            else
            {
                catchFish.HourOfTheDayEnd = null;
            }
        }

        private void WizEdFishMinWeight_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            if (double.TryParse(WizEdFishMinWeight.Text, out double value) && value >= 0)
                catchFish.MinWeight = value;
            else
                catchFish.MinWeight = null;
        }

        private void BtnWizEditCatchFishClass_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            var dialog = new EditStringListDialog("Edit Fish Classes", catchFish.FishClass, CatchFishSuggestions.Fish) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                catchFish.FishClass = dialog.SelectedItems;
                WizLstFishClass.ItemsSource = null;
                WizLstFishClass.ItemsSource = catchFish.FishClass;
                UpdateCatchFishCounts();
                UpdateNextButtonState();
            }
        }

        private void BtnWizEditCatchFishRod_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            var dialog = new EditStringListDialog("Edit Fishing Rods", catchFish.FishingRod, CatchFishSuggestions.Rods) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                catchFish.FishingRod = dialog.SelectedItems;
                WizLstFishRods.ItemsSource = null;
                WizLstFishRods.ItemsSource = catchFish.FishingRod;
                UpdateCatchFishCounts();
                UpdateNextButtonState();
            }
        }

        private void BtnWizEditCatchFishBait_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not CatchFishCondition catchFish) return;

            var dialog = new EditStringListDialog("Edit Fishing Baits", catchFish.FishingBait, CatchFishSuggestions.Bait) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                catchFish.FishingBait = dialog.SelectedItems;
                WizLstFishBaits.ItemsSource = null;
                WizLstFishBaits.ItemsSource = catchFish.FishingBait;
                UpdateCatchFishCounts();
                UpdateNextButtonState();
            }
        }

        private void BtnWizAddElimination_Click(object sender, RoutedEventArgs e)
        {
            var condition = new EliminationCondition
            {
                TrackingCaption = "Eliminate Target",
                SequenceIndex = 0,
                CanBeAutoCompleted = true,
                Amount = 1,
                TargetCharacters = new List<string>(),
                AllowedWeapons = new List<string>(),
                LocationsShownOnMap = new List<MapLocation>()
            };
            _conditions.Add(condition);
            LvWizConditions.SelectedItem = condition;
            UpdateNextButtonState();
        }

        private void BtnWizAddFetch_Click(object sender, RoutedEventArgs e)
        {
            var condition = new FetchCondition
            {
                TrackingCaption = "Fetch Item",
                SequenceIndex = 0,
                CanBeAutoCompleted = true,
                DisablePurchaseOfRequiredItems = true,
                PlayerKeepsItems = false,
                RequiredItems = new List<RequiredItem>(),
                LocationsShownOnMap = new List<MapLocation>()
            };
            _conditions.Add(condition);
            LvWizConditions.SelectedItem = condition;
            UpdateNextButtonState();
        }

        private void BtnWizAddInteraction_Click(object sender, RoutedEventArgs e)
        {
            var condition = new InteractionCondition
            {
                TrackingCaption = "Interact",
                SequenceIndex = 0,
                CanBeAutoCompleted = true,
                SpawnOnlyNeeded = true,
                MinNeeded = 1,
                MaxNeeded = 1,
                WorldMarkerShowDistance = 5,
                Locations = new List<InteractionLocation>(),
                LocationsShownOnMap = new List<MapLocation>()
            };
            _conditions.Add(condition);
            LvWizConditions.SelectedItem = condition;
            UpdateNextButtonState();
        }

        private void BtnWizRemoveCondition_Click(object sender, RoutedEventArgs e)
        {
            if (LvWizConditions.SelectedItem is ModelsCondition selectedCondition)
            {
                _conditions.Remove(selectedCondition);
            }
            else
            {
                MessageBox.Show("Please select a condition to remove.");
            }

            UpdateNextButtonState();
        }

        private void BtnWizMoveConditionUp_Click(object sender, RoutedEventArgs e)
        {
            if (LvWizConditions.SelectedItem is not ModelsCondition selectedCondition) return;

            int index = _conditions.IndexOf(selectedCondition);
            if (index > 0)
            {
                _conditions.RemoveAt(index);
                _conditions.Insert(index - 1, selectedCondition);
                LvWizConditions.SelectedItem = selectedCondition;
            }
        }

        private void BtnWizMoveConditionDown_Click(object sender, RoutedEventArgs e)
        {
            if (LvWizConditions.SelectedItem is not ModelsCondition selectedCondition) return;

            int index = _conditions.IndexOf(selectedCondition);
            if (index >= 0 && index < _conditions.Count - 1)
            {
                _conditions.RemoveAt(index);
                _conditions.Insert(index + 1, selectedCondition);
                LvWizConditions.SelectedItem = selectedCondition;
            }
        }

        private void LvWizConditions_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedCondition = LvWizConditions.SelectedItem as ModelsCondition;

            if (_selectedCondition == null)
            {
                WizNoConditionSelected.Visibility = Visibility.Visible;
                WizConditionEditor.Visibility = Visibility.Collapsed;
                return;
            }

            WizNoConditionSelected.Visibility = Visibility.Collapsed;
            WizConditionEditor.Visibility = Visibility.Visible;
            PopulateConditionEditor();
        }

        private void PopulateConditionEditor()
        {
            var condition = _selectedCondition;
            if (condition == null) return;

            WizEdCaption.Text = condition.TrackingCaption;
            WizEdSequence.Text = condition.SequenceIndex.ToString();
            WizEdAutoComplete.IsChecked = condition.CanBeAutoCompleted;
            WizEdRemoveMapLocations.IsChecked = condition.RemoveMapLocationsAsSoonAsCompleted;

            string type = condition.Type.ToLowerInvariant();

            WizPnlElimination.Visibility = type == "elimination" ? Visibility.Visible : Visibility.Collapsed;
            WizPnlFetch.Visibility = type == "fetch" ? Visibility.Visible : Visibility.Collapsed;
            WizPnlInteraction.Visibility = type == "interaction" ? Visibility.Visible : Visibility.Collapsed;
            WizPnlCatchFish.Visibility = type == "catchfish" ? Visibility.Visible : Visibility.Collapsed;

            if (condition is CatchFishCondition catchFish)
            {
                SetWizFishType(catchFish.FishType);
                WizEdFishHourStart.Text = catchFish.HourOfTheDayStart?.ToString() ?? "";
                WizEdFishHourEnd.Text = catchFish.HourOfTheDayEnd?.ToString() ?? "";
                WizEdFishMinWeight.Text = catchFish.MinWeight?.ToString() ?? "";
                WizLstFishClass.ItemsSource = null;
                WizLstFishClass.ItemsSource = catchFish.FishClass;
                WizLstFishRods.ItemsSource = null;
                WizLstFishRods.ItemsSource = catchFish.FishingRod;
                WizLstFishBaits.ItemsSource = null;
                WizLstFishBaits.ItemsSource = catchFish.FishingBait;
                UpdateCatchFishCounts();
            }

            if (condition is EliminationCondition elimination)
            {
                WizEdKillAmount.Text = elimination.Amount.ToString();
                WizLstTargets.ItemsSource = null;
                WizLstTargets.ItemsSource = elimination.TargetCharacters;
                WizLstWeapons.ItemsSource = null;
                WizLstWeapons.ItemsSource = elimination.AllowedWeapons;
                UpdateEliminationCounts();
            }

            if (condition is FetchCondition fetch)
            {
                ChkWizPlayerKeepsItems.IsChecked = fetch.PlayerKeepsItems;
                ChkWizDisablePurchase.IsChecked = fetch.DisablePurchaseOfRequiredItems;
                LvWizRequiredItems.ItemsSource = null;
                LvWizRequiredItems.ItemsSource = fetch.RequiredItems;
                WizLblRequiredCount.Text = $"{fetch.RequiredItems.Count} items";
            }

            if (condition is InteractionCondition interaction)
            {
                ChkWizSpawnOnlyNeeded.IsChecked = interaction.SpawnOnlyNeeded;
                WizEdMinNeeded.Text = interaction.MinNeeded.ToString();
                WizEdMaxNeeded.Text = interaction.MaxNeeded.ToString();
                WizEdMarkerDistance.Text = interaction.WorldMarkerShowDistance.ToString();
                WizLblInteractionLocationCount.Text = $"{interaction.Locations.Count} locations";
            }

            var mapLocations = condition.LocationsShownOnMap ?? new List<MapLocation>();
            LvWizMapLocations.ItemsSource = null;
            LvWizMapLocations.ItemsSource = mapLocations;
            WizLblMapLocationCount.Text = $"{mapLocations.Count} locations";
        }

        private void WizEdCaption_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition != null)
                _selectedCondition.TrackingCaption = WizEdCaption.Text;
        }

        private void WizEdSequence_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition == null) return;
            if (int.TryParse(WizEdSequence.Text, out int sequence))
            {
                if (sequence < 0) sequence = 0;
                else if (sequence > 10) sequence = 10;
                _selectedCondition.SequenceIndex = sequence;
            }
        }

        private void WizEdAutoComplete_Changed(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition != null)
                _selectedCondition.CanBeAutoCompleted = WizEdAutoComplete.IsChecked == true;
        }

        private void WizEdRemoveMapLocations_Changed(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition != null)
                _selectedCondition.RemoveMapLocationsAsSoonAsCompleted = WizEdRemoveMapLocations.IsChecked == true;
        }

        private void WizEdKillAmount_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition is not EliminationCondition elimination) return;

            if (long.TryParse(WizEdKillAmount.Text, out long value))
            {
                if (value > MainWindow.MaxKillAmount) value = MainWindow.MaxKillAmount;
                if (value < 0) value = 0;
                elimination.Amount = (int)value;
            }
            else
            {
                elimination.Amount = 0;
            }
        }

        private void ChkWizFetch_Changed(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not FetchCondition fetch) return;
            fetch.PlayerKeepsItems = ChkWizPlayerKeepsItems.IsChecked == true;
            fetch.DisablePurchaseOfRequiredItems = ChkWizDisablePurchase.IsChecked == true;
        }

        private void ChkWizInteraction_Changed(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not InteractionCondition interaction) return;
            interaction.SpawnOnlyNeeded = ChkWizSpawnOnlyNeeded.IsChecked == true;
        }

        private void WizEdMinNeeded_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition is not InteractionCondition interaction) return;
            if (int.TryParse(WizEdMinNeeded.Text, out int value))
                interaction.MinNeeded = value;
        }

        private void WizEdMaxNeeded_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition is not InteractionCondition interaction) return;
            if (int.TryParse(WizEdMaxNeeded.Text, out int value))
                interaction.MaxNeeded = value;
        }

        private void WizEdMarkerDistance_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_selectedCondition is not InteractionCondition interaction) return;
            if (double.TryParse(WizEdMarkerDistance.Text, out double value) && value >= 0)
                interaction.WorldMarkerShowDistance = (int)value;
        }

        private void BtnWizEditTargets_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not EliminationCondition elimination) return;

            var dialog = new EditTargetCharactersDialog(_owner, elimination.TargetCharacters) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                elimination.TargetCharacters = dialog.SelectedItems;
                WizLstTargets.ItemsSource = null;
                WizLstTargets.ItemsSource = elimination.TargetCharacters;
                UpdateEliminationCounts();
                UpdateNextButtonState();
            }
        }

        private void BtnWizEditWeapons_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not EliminationCondition elimination) return;

            var dialog = new EditWeaponDialog(_owner, elimination.AllowedWeapons) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                elimination.AllowedWeapons = dialog.SelectedItems;
                WizLstWeapons.ItemsSource = null;
                WizLstWeapons.ItemsSource = elimination.AllowedWeapons;
                UpdateEliminationCounts();
            }
        }

        private void UpdateEliminationCounts()
        {
            if (_selectedCondition is not EliminationCondition elimination) return;
            WizLblTargetCount.Text = $"{elimination.TargetCharacters?.Count ?? 0} selected";
            WizLblWeaponCount.Text = $"{elimination.AllowedWeapons?.Count ?? 0} selected";
        }

        private void BtnWizEditRequiredItems_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not FetchCondition fetch) return;

            var dialog = new EditRequiredItemsDialog(fetch.RequiredItems, _owner.FetchItems) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                fetch.RequiredItems = dialog.RequiredItems.ToList();
                LvWizRequiredItems.ItemsSource = null;
                LvWizRequiredItems.ItemsSource = fetch.RequiredItems;
                WizLblRequiredCount.Text = $"{fetch.RequiredItems.Count} items";
                UpdateNextButtonState();
            }
        }

        private void BtnWizEditInteractionLocations_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition is not InteractionCondition interaction) return;

            var dialog = new EditInteractionLocationsDialog(interaction.Locations, _owner.Settings.ErrorHighlightColor) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                interaction.Locations = dialog.Locations.ToList();
                WizLblInteractionLocationCount.Text = $"{interaction.Locations.Count} locations";
                UpdateNextButtonState();
            }
        }

        private void BtnWizEditMapLocations_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCondition == null) return;

            var locations = _selectedCondition.LocationsShownOnMap ?? new List<MapLocation>();
            var dialog = new EditMapLocationsDialog(locations) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                _selectedCondition.LocationsShownOnMap = dialog.MapLocations.ToList();
                LvWizMapLocations.ItemsSource = null;
                LvWizMapLocations.ItemsSource = _selectedCondition.LocationsShownOnMap;
                WizLblMapLocationCount.Text = $"{_selectedCondition.LocationsShownOnMap.Count} locations";
            }
        }

        // ------------------------------------------------------------------
        // Page 3: Rewards
        // ------------------------------------------------------------------

        private void WizRewardCurrency_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateTotalRewards();
        }

        private int CalculateTotalRewards()
        {
            int total = 0;

            bool hasCurrency = false;
            // Null-conditional: these handlers can fire while the XAML is still being parsed.
            if (int.TryParse(WizTxtNormalReward?.Text ?? "0", out int normal) && normal > 0) hasCurrency = true;
            if (int.TryParse(WizTxtGoldReward?.Text ?? "0", out int gold) && gold > 0) hasCurrency = true;
            if (int.TryParse(WizTxtFameReward?.Text ?? "0", out int fame) && fame > 0) hasCurrency = true;
            if (hasCurrency) total += 1;

            total += _skills.Count;

            if (_tradeDeals.Count > 0)
            {
                total += 2;
                if (_tradeDeals.Count > 1) total += (_tradeDeals.Count - 1);
            }

            total += _rewardItems.Count;

            return total;
        }

        private void UpdateTotalRewards()
        {
            int total = CalculateTotalRewards();
            if (WizTxtTotalRewards != null)
                WizTxtTotalRewards.Text = $"Total Rewards: {total}/5";
            UpdateFinishButtonState();
        }

        private void BtnWizAddSkill_Click(object sender, RoutedEventArgs e)
        {
            if (CalculateTotalRewards() >= 5)
            {
                MessageBox.Show("Maximum 5 total reward points allowed.");
                return;
            }

            var dialog = new AddSkillRewardDialog { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                _skills.Add(new SkillReward { Skill = dialog.SelectedSkill, Experience = dialog.Experience });
                UpdateTotalRewards();
            }
        }

        private void BtnWizRemoveSkill_Click(object sender, RoutedEventArgs e)
        {
            if (LvWizSkills.SelectedItem is SkillReward selectedSkill)
            {
                _skills.Remove(selectedSkill);
                UpdateTotalRewards();
            }
            else
            {
                MessageBox.Show("Please select a skill reward to remove.");
            }
        }

        private void BtnWizAddTradeDeal_Click(object sender, RoutedEventArgs e)
        {
            int currentTotal = CalculateTotalRewards();
            int pointsToAdd = (_tradeDeals.Count == 0) ? 2 : 1;

            if (currentTotal + pointsToAdd > 5)
            {
                MessageBox.Show("Maximum 5 total reward points allowed.\n(Reminder: The first trade deal = 2 reward points.)");
                return;
            }

            var traderName = GetSelectedNpcTag();
            var dialog = new AddTradeDealDialog(_owner, null, traderName) { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                _tradeDeals.Add(new TradeDealReward
                {
                    Item = dialog.SelectedItemName,
                    Price = dialog.Price,
                    Amount = dialog.Amount,
                    Fame = dialog.Fame,
                    AllowExcluded = dialog.AllowExcluded
                });
                UpdateTotalRewards();
            }
        }

        private void BtnWizRemoveTradeDeal_Click(object sender, RoutedEventArgs e)
        {
            if (LvWizTradeDeals.SelectedItem is TradeDealReward selectedDeal)
            {
                _tradeDeals.Remove(selectedDeal);
                UpdateTotalRewards();
            }
            else
            {
                MessageBox.Show("Please select a trade deal to remove.");
            }
        }

        private void BtnWizAddRewardItem_Click(object sender, RoutedEventArgs e)
        {
            int currentTotal = CalculateTotalRewards();

            if (currentTotal + 1 > 5)
            {
                MessageBox.Show("Maximum 5 total reward points allowed.\n(Reminder: Each reward item counts as 1 point.)");
                return;
            }

            var dialog = new AddRewardItemDialog { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                _rewardItems.Add(dialog.SelectedItemName);
                UpdateTotalRewards();
            }
        }

        private void BtnWizRemoveRewardItem_Click(object sender, RoutedEventArgs e)
        {
            if (LvWizRewardItems.SelectedItem is string selectedRewardItem)
            {
                _rewardItems.Remove(selectedRewardItem);
                UpdateTotalRewards();
            }
            else
            {
                MessageBox.Show("Please select a reward item to remove.");
            }
        }

        // ------------------------------------------------------------------
        // Finish / validation
        // ------------------------------------------------------------------

        /// <summary>
        /// Returns true when the reward pool contains no rewards at all (no currency, skills,
        /// trade deals or items).
        /// </summary>
        private bool IsRewardPoolEmpty()
        {
            bool hasCurrency = false;
            // Null-conditional: these can be queried while the XAML is still being parsed.
            if (int.TryParse(WizTxtNormalReward?.Text ?? "0", out int normal) && normal > 0) hasCurrency = true;
            if (int.TryParse(WizTxtGoldReward?.Text ?? "0", out int gold) && gold > 0) hasCurrency = true;
            if (int.TryParse(WizTxtFameReward?.Text ?? "0", out int fame) && fame > 0) hasCurrency = true;
            return !hasCurrency && _skills.Count == 0 && _tradeDeals.Count == 0 && _rewardItems.Count == 0;
        }

        /// <summary>
        /// Returns null when the rewards are valid (at least one reward exists), otherwise a
        /// message describing what is missing.
        /// </summary>
        private string? GetRewardsValidationMessage()
        {
            return IsRewardPoolEmpty() ? "Add at least one reward to complete the quest." : null;
        }

        /// <summary>
        /// Enables the Finish button only when the rewards page is not active or the reward pool
        /// is non-empty. Shows an inline hint explaining why Finish is disabled.
        /// </summary>
        private void UpdateFinishButtonState()
        {
            if (_currentPage != 2)
            {
                if (WizBtnFinish != null) WizBtnFinish.IsEnabled = true;
                if (WizTxtRewardsHint != null) WizTxtRewardsHint.Visibility = Visibility.Collapsed;
                return;
            }

            string? message = GetRewardsValidationMessage();

            if (WizBtnFinish != null)
                WizBtnFinish.IsEnabled = message == null;

            if (WizTxtRewardsHint == null) return;

            if (message != null)
            {
                WizTxtRewardsHint.Text = message;
                WizTxtRewardsHint.Visibility = Visibility.Visible;
            }
            else
            {
                WizTxtRewardsHint.Visibility = Visibility.Collapsed;
            }
        }

        private void WizBtnFinish_Click(object sender, RoutedEventArgs e)
        {
            // Defensive guard: never finish while the reward pool is empty (the Finish button is
            // already disabled in that case).
            if (GetRewardsValidationMessage() != null)
                return;

            var errors = ValidateQuest();
            if (errors.Count > 0)
            {
                var dialog = new SaveValidationDialog(string.Join("\n", errors), "Quest Is Not Complete Yet") { Owner = this };
                dialog.ShowDialog();
                return;
            }

            int tier = WizCbTier.SelectedIndex >= 0 ? WizCbTier.SelectedIndex + 1 : 1;

            double timeLimit = 24;
            if (!double.TryParse(WizTxtTimeLimit.Text, out timeLimit)) timeLimit = 24;

            bool datetimeMode = WizCbTimerMode?.SelectedItem is ComboBoxItem timerItem && timerItem.Tag?.ToString() == "datetime";
            QuestTimerConversion.EnsureTimeCombos(WizCbStartHour, WizCbStartMinute);
            QuestTimerConversion.EnsureTimeCombos(WizCbEndHour, WizCbEndMinute);
            DateTime? wizStart = QuestTimerConversion.ReadLocalPickerTime(WizDpStart?.SelectedDate, WizCbStartHour, WizCbStartMinute);
            DateTime? wizEnd = QuestTimerConversion.ReadLocalPickerTime(WizDpEnd?.SelectedDate, WizCbEndHour, WizCbEndMinute);

            var rewardPool = new RewardPool();
            if (int.TryParse(WizTxtNormalReward.Text, out int currencyNormal)) rewardPool.CurrencyNormal = currencyNormal;
            if (int.TryParse(WizTxtGoldReward.Text, out int currencyGold)) rewardPool.CurrencyGold = currencyGold;
            if (int.TryParse(WizTxtFameReward.Text, out int fame)) rewardPool.Fame = fame;
            if (_skills.Count > 0) rewardPool.Skills = _skills.ToList();
            if (_tradeDeals.Count > 0) rewardPool.TradeDeals = _tradeDeals.ToList();
            if (_rewardItems.Count > 0) rewardPool.RewardItems = _rewardItems.ToList();

            ResultQuest = new TradeDeal
            {
                AssociatedNpc = GetSelectedNpcTag(),
                Tier = tier,
                Title = WizTxtTitle.Text,
                Description = WizTxtDescription.Text,
                UseDateTimeInsteadOfTimeLimit = datetimeMode,
                StartDateTimeUtc = wizStart.HasValue ? QuestTimerConversion.ToQuestUtcString(wizStart.Value) : null,
                EndDateTimeUtc = wizEnd.HasValue ? QuestTimerConversion.ToQuestUtcString(wizEnd.Value) : null,
                TimeLimitHours = datetimeMode ? 0 : timeLimit,
                ParticipatesInQuestPools = ChkWizDontShowInQuestBooks?.IsChecked == true ? (bool?)false : null,
                CountsTowardsNPCProgression = ChkWizDontCountProgression?.IsChecked == true ? (bool?)false : null,
                RewardPool = new List<RewardPool> { rewardPool },
                Conditions = _conditions.ToList()
            };

            DialogResult = true;
            Close();
        }

        // ----- Advanced quest flags (ParticipatesInQuestPools / CountsTowardsNPCProgression) -----
        // Both keys are written ONLY when the user checks the negative option (JSON value false).
        // Unchecked = null = key omitted = game defaults. The model is built in WizBtnFinish_Click,
        // so no change handlers are needed here.

        private void WizBtnAdvancedToggle_Click(object sender, RoutedEventArgs e)
        {
            if (WizPnlAdvanced == null || WizBtnAdvancedToggle == null) return;
            bool show = WizPnlAdvanced.Visibility != Visibility.Visible;
            WizPnlAdvanced.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            WizBtnAdvancedToggle.Content = show ? "\u25BC  Advanced" : "\u25B6  Advanced";
        }

        // ----- Quest timer: TimeLimitHours vs fixed UTC window -----

        private void WizCbTimerMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            QuestTimerConversion.EnsureTimeCombos(WizCbStartHour, WizCbStartMinute);
            QuestTimerConversion.EnsureTimeCombos(WizCbEndHour, WizCbEndMinute);

            bool datetimeMode = WizCbTimerMode?.SelectedItem is ComboBoxItem item && item.Tag?.ToString() == "datetime";
            if (WizPnlTimeLimitHours != null) WizPnlTimeLimitHours.Visibility = datetimeMode ? Visibility.Collapsed : Visibility.Visible;
            if (WizPnlDateTimeWindow != null) WizPnlDateTimeWindow.Visibility = datetimeMode ? Visibility.Visible : Visibility.Collapsed;
            UpdateWizTimerHelperTexts();
        }

        private void WizTimerWindowField_Changed(object sender, RoutedEventArgs e)
        {
            UpdateWizTimerHelperTexts();
        }

        private void UpdateWizTimerHelperTexts()
        {
            if (WizLblStartUtc == null || WizLblEndUtc == null) return;

            DateTime? start = QuestTimerConversion.ReadLocalPickerTime(WizDpStart?.SelectedDate, WizCbStartHour, WizCbStartMinute);
            DateTime? end = QuestTimerConversion.ReadLocalPickerTime(WizDpEnd?.SelectedDate, WizCbEndHour, WizCbEndMinute);

            WizLblStartUtc.Text = start.HasValue ? $"\u2192 {QuestTimerConversion.ToQuestUtcString(start.Value)} UTC" : "\u2192 incomplete";
            WizLblEndUtc.Text = end.HasValue ? $"\u2192 {QuestTimerConversion.ToQuestUtcString(end.Value)} UTC" : "\u2192 incomplete";
        }

        private List<string> ValidateQuest()
        {
            // Note: the empty-reward-pool case is prevented up front (the Finish button is disabled
            // and an inline hint explains why), so it no longer needs a warning here.
            var errors = new List<string>();

            if (_conditions.Count == 0)
                errors.Add("No conditions have been added. Add at least one condition on the Conditions page.");

            bool wizDatetimeMode = WizCbTimerMode?.SelectedItem is ComboBoxItem wizTimerItem && wizTimerItem.Tag?.ToString() == "datetime";
            if (wizDatetimeMode)
            {
                QuestTimerConversion.EnsureTimeCombos(WizCbStartHour, WizCbStartMinute);
                QuestTimerConversion.EnsureTimeCombos(WizCbEndHour, WizCbEndMinute);
                DateTime? wizStart = QuestTimerConversion.ReadLocalPickerTime(WizDpStart?.SelectedDate, WizCbStartHour, WizCbStartMinute);
                DateTime? wizEnd = QuestTimerConversion.ReadLocalPickerTime(WizDpEnd?.SelectedDate, WizCbEndHour, WizCbEndMinute);

                if (wizStart == null || wizEnd == null)
                    errors.Add("Quest timer: fixed start/end mode needs both a start and an end date on the Basic Info page.");
                else if (wizStart.Value >= wizEnd.Value)
                    errors.Add("Quest timer: start must be before end.");
            }

            for (int i = 0; i < _conditions.Count; i++)
            {
                var condition = _conditions[i];
                string caption = string.IsNullOrEmpty(condition.TrackingCaption) ? $"Condition {i + 1}" : condition.TrackingCaption;

                if (condition is EliminationCondition elimination)
                {
                    if (elimination.TargetCharacters == null || elimination.TargetCharacters.Count == 0)
                        errors.Add($"'{caption}' (Elimination) is missing target characters.");
                }
                else if (condition is FetchCondition fetch)
                {
                    if (fetch.RequiredItems == null || fetch.RequiredItems.Count == 0)
                        errors.Add($"'{caption}' (Fetch) is missing required items.");
                }
                else if (condition is InteractionCondition interaction)
                {
                    if (interaction.Locations == null || interaction.Locations.Count == 0)
                        errors.Add($"'{caption}' (Interaction) is missing interaction locations.");
                }
            }

            return errors;
        }

        // ------------------------------------------------------------------
        // Input filtering (same behaviour as the main window)
        // ------------------------------------------------------------------

        private void NumericPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !s_digitsRegex.IsMatch(e.Text);
        }

        private void NumericPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));
                e.Handled = !s_digitsRegex.IsMatch(text);
            }
            else
            {
                e.Handled = true;
            }
        }

        private void FloatPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            string currentText = ((TextBox)sender).Text;
            if (currentText.Contains(".") && e.Text == ".") { e.Handled = true; return; }
            e.Handled = !s_floatRegex.IsMatch(e.Text);
        }

        private void FloatPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (e.DataObject.GetDataPresent(typeof(string)))
            {
                string text = (string)e.DataObject.GetData(typeof(string));
                if (s_floatRegex.IsMatch(text))
                {
                    string currentText = ((TextBox)sender).Text;
                    if (text.Contains(".") && currentText.Contains(".")) { e.Handled = true; }
                    else { e.Handled = false; }
                }
                else { e.Handled = true; }
            }
            else { e.Handled = true; }
        }
    }
}
