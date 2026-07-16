using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using FirewallManager.Helpers;

namespace FirewallManager.Views
{
    public partial class FirewallSettingsView : UserControl, INotifyPropertyChanged
    {
        // Data Collections
        public ObservableCollection<FirewallRule> InboundEnabledRules { get; set; } = new ObservableCollection<FirewallRule>();
        public ObservableCollection<FirewallRule> InboundDisabledRules { get; set; } = new ObservableCollection<FirewallRule>();
        
        public ObservableCollection<FirewallRule> OutboundEnabledRules { get; set; } = new ObservableCollection<FirewallRule>();
        public ObservableCollection<FirewallRule> OutboundDisabledRules { get; set; } = new ObservableCollection<FirewallRule>();

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private bool _isInitialized = false;
        private bool _inboundLoaded = false;
        private bool _outboundLoaded = false;
        private bool _isLoading = false;
        private string _currentDirection = "Inbound";
        private System.Windows.Threading.DispatcherTimer _refreshTimer;

        public FirewallSettingsView()
        {
            InitializeComponent();
        }

        public async void InitializeAndLoad()
        {
            if (_isInitialized) return;

            // Load Settings
            var settings = SettingsManager.Instance.Settings;
            LaunchOnStartupCheck.IsChecked = StartupManager.IsStartupEnabled();
            EnableAutoRefreshCheck.IsChecked = settings.EnableAutoRefresh;
            
            foreach (ComboBoxItem item in RefreshIntervalSelector.Items)
            {
                if (item.Tag?.ToString() == settings.RefreshIntervalSeconds.ToString())
                {
                    RefreshIntervalSelector.SelectedItem = item;
                    break;
                }
            }

            _isInitialized = true;

            // Initialize Timer
            _refreshTimer = new System.Windows.Threading.DispatcherTimer();
            _refreshTimer.Tick += RefreshTimer_Tick;
            UpdateTimerState();
            
            // Only load Inbound initially (lazy: Outbound loads on tab switch)
            await LoadRules("Inbound");
        }

        private void UpdateTimerState()
        {
            if (_refreshTimer == null) return;

            var settings = SettingsManager.Instance.Settings;
            if (settings.EnableAutoRefresh && _currentDirection != "Settings")
            {
                _refreshTimer.Interval = TimeSpan.FromSeconds(settings.RefreshIntervalSeconds);
                if (!_refreshTimer.IsEnabled)
                {
                    _refreshTimer.Start();
                }
            }
            else
            {
                _refreshTimer.Stop();
            }
        }

        private async void RefreshTimer_Tick(object sender, EventArgs e)
        {
            if (_isLoading || _currentDirection == "Settings") return;
            await LoadRules(_currentDirection);
        }

        private async void MainTab_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.Source is TabControl tc && tc.SelectedItem is TabItem selectedTab)
            {
                string tag = selectedTab.Tag?.ToString();
                if (tag == "Inbound")
                {
                    _currentDirection = "Inbound";
                    UpdateTimerState();
                    if (!_inboundLoaded) await LoadRules("Inbound");
                }
                else if (tag == "Outbound")
                {
                    _currentDirection = "Outbound";
                    UpdateTimerState();
                    if (!_outboundLoaded) await LoadRules("Outbound");
                }
                else if (tag == "Settings")
                {
                    _currentDirection = "Settings";
                    UpdateTimerState();
                }
            }
        }

        private async void RefreshBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentDirection == "Settings") return;
            
            if (_currentDirection == "Inbound") _inboundLoaded = false;
            else if (_currentDirection == "Outbound") _outboundLoaded = false;
            
            await LoadRules(_currentDirection);
        }

        private void LaunchOnStartup_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = LaunchOnStartupCheck.IsChecked == true;
            StartupManager.SetStartup(isChecked);
            SettingsManager.Instance.Settings.LaunchOnStartup = isChecked;
            SettingsManager.Instance.Save();
        }

        private void EnableAutoRefresh_Click(object sender, RoutedEventArgs e)
        {
            bool isChecked = EnableAutoRefreshCheck.IsChecked == true;
            SettingsManager.Instance.Settings.EnableAutoRefresh = isChecked;
            SettingsManager.Instance.Save();
            UpdateTimerState();
        }

        private void RefreshIntervalSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized || RefreshIntervalSelector.SelectedItem is not ComboBoxItem item) return;
            if (int.TryParse(item.Tag?.ToString(), out int seconds))
            {
                SettingsManager.Instance.Settings.RefreshIntervalSeconds = seconds;
                SettingsManager.Instance.Save();
                UpdateTimerState();
            }
        }


        private async Task LoadRules(string direction)
        {
            if (_isLoading) return;
            _isLoading = true;
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                
                if (direction == "Inbound")
                {
                    InboundEnabledRules.Clear();
                    InboundDisabledRules.Clear();
                    _inboundLoaded = true;
                }
                else
                {
                    OutboundEnabledRules.Clear();
                    OutboundDisabledRules.Clear();
                    _outboundLoaded = true;
                }

                string script = $@"
$rules = Get-NetFirewallRule -Direction {direction}
$appFilters = Get-NetFirewallApplicationFilter
$portFilters = Get-NetFirewallPortFilter
$addrFilters = Get-NetFirewallAddressFilter

# Create hashtables for fast lookup by InstanceID
$appHash = @{{}}; $appFilters | ForEach-Object {{ $appHash[$_.InstanceID] = $_ }}
$portHash = @{{}}; $portFilters | ForEach-Object {{ $portHash[$_.InstanceID] = $_ }}
$addrHash = @{{}}; $addrFilters | ForEach-Object {{ $addrHash[$_.InstanceID] = $_ }}

$rules | ForEach-Object {{
    $r = $_
    $app = $appHash[$r.Name]
    $port = $portHash[$r.Name]
    $addr = $addrHash[$r.Name]
    
    [PSCustomObject]@{{
        Name = $r.Name
        DisplayName = $r.DisplayName
        DisplayGroup = $r.DisplayGroup
        Direction = $r.Direction.ToString()
        Enabled = if ($r.Enabled -eq 1 -or $r.Enabled -eq 'True') {{'Yes'}} else {{'No'}}
        Action = $r.Action.ToString()
        Profile = $r.Profile.ToString()
        Program = if ($app) {{ $app.Program }} else {{ '' }}
        Protocol = if ($port) {{ $port.Protocol }} else {{ '' }}
        LocalPort = if ($port -and $port.LocalPort) {{ ($port.LocalPort -join ',') }} else {{ '' }}
        RemotePort = if ($port -and $port.RemotePort) {{ ($port.RemotePort -join ',') }} else {{ '' }}
        RemoteAddress = if ($addr -and $addr.RemoteAddress) {{ ($addr.RemoteAddress -join ',') }} else {{ '' }}
    }}
}} | ConvertTo-Json -Depth 2
";
                string json = await RunPowershellAsync(script);

                if (string.IsNullOrWhiteSpace(json)) return;

                if (!json.TrimStart().StartsWith("[")) json = $"[{json}]";

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var rules = JsonSerializer.Deserialize<FirewallRule[]>(json, options);
                
                if (rules == null) return;

                // Group by DisplayGroup
                var groupedRules = rules.GroupBy(r => string.IsNullOrEmpty(r.DisplayGroup) ? "(Ungrouped)" : r.DisplayGroup).ToList();

                // Split into Enabled and Disabled groups
                var enabledGroups = groupedRules.Where(g => g.Any(r => r.IsEnabledBool)).ToList();
                var disabledGroups = groupedRules.Where(g => g.All(r => !r.IsEnabledBool)).ToList();

                // Sort enabled groups by rule count ascending
                var sortedEnabledGroups = enabledGroups.OrderBy(g => g.Count()).ToList();

                foreach (var group in sortedEnabledGroups)
                {
                    foreach (var rule in group)
                    {
                        if (string.IsNullOrEmpty(rule.DisplayGroup)) rule.DisplayGroup = "(Ungrouped)";
                        
                        if (direction == "Inbound") InboundEnabledRules.Add(rule);
                        else OutboundEnabledRules.Add(rule);
                    }
                }

                foreach (var group in disabledGroups)
                {
                    foreach (var rule in group)
                    {
                        if (string.IsNullOrEmpty(rule.DisplayGroup)) rule.DisplayGroup = "(Ungrouped)";

                        if (direction == "Inbound") InboundDisabledRules.Add(rule);
                        else OutboundDisabledRules.Add(rule);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading rules: {ex.Message}");
            }
            finally
            {
                Mouse.OverrideCursor = null;
                _isLoading = false;
            }
        }

        private async void ToggleRule_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is FirewallRule rule)
            {
                await ToggleRule(rule);
            }
        }

        private async void ToggleRuleCtx_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.Parent is ContextMenu cm && cm.PlacementTarget is DataGrid grid && grid.SelectedItem is FirewallRule rule)
            {
                await ToggleRule(rule);
            }
        }

        private async void GroupToggle_Click(object sender, RoutedEventArgs e)
        {
             if (sender is CheckBox cb && cb.Tag is string groupName)
             {
                 bool? isChecked = cb.IsChecked;
                 string targetState = isChecked == true ? "True" : "False";

                 Mouse.OverrideCursor = Cursors.Wait;
                 try
                 {
                     await RunPowershellAsync($"Set-NetFirewallRule -DisplayGroup '{groupName}' -Enabled {targetState}");

                     if (_inboundLoaded) await LoadRules("Inbound");
                     if (_outboundLoaded) await LoadRules("Outbound");
                 }
                 catch (Exception ex)
                 {
                     MessageBox.Show($"Error toggling group: {ex.Message}");
                 }
                 finally
                 {
                     Mouse.OverrideCursor = null;
                 }
             }
        }

        private async Task ToggleRule(FirewallRule rule)
        {
            try
            {
                Mouse.OverrideCursor = Cursors.Wait;
                bool isEnabled = rule.Enabled != null && rule.Enabled.Equals("Yes", StringComparison.OrdinalIgnoreCase);
                string newState = isEnabled ? "False" : "True";

                await RunPowershellAsync($"Set-NetFirewallRule -Name '{rule.Name}' -Enabled {newState}");
                
                rule.Enabled = isEnabled ? "No" : "Yes";
                
                // Persist state
                FirewallConfigManager.Instance.SetOverride(rule.Name, rule.Enabled);

                // Reload to re-partition groups correctly
                string dir = rule.Direction;
                await LoadRules(dir);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating rule: {ex.Message}");
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
        }

        private void AskAiRule_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem mi && mi.Parent is ContextMenu cm && cm.PlacementTarget is DataGrid grid && grid.SelectedItem is FirewallRule rule)
            {
                var win = Window.GetWindow(this);
                var aiWin = new AskAiWindow(rule);
                if (win != null) aiWin.Owner = win;
                aiWin.ShowDialog();
            }
        }

        private void AskAiGroup_Click(object sender, RoutedEventArgs e)
        {
             string groupName = null;
             if (sender is MenuItem mi && mi.Tag is string t) groupName = t;

             if (!string.IsNullOrEmpty(groupName))
             {
                 var rules = new List<FirewallRule>();
                 rules.AddRange(InboundEnabledRules.Where(r => r.DisplayGroup == groupName));
                 rules.AddRange(InboundDisabledRules.Where(r => r.DisplayGroup == groupName));
                 rules.AddRange(OutboundEnabledRules.Where(r => r.DisplayGroup == groupName));
                 rules.AddRange(OutboundDisabledRules.Where(r => r.DisplayGroup == groupName));

                 var context = new 
                 {
                     Group = groupName,
                     TotalRules = rules.Count,
                     EnabledCount = rules.Count(r => r.IsEnabledBool),
                     RulesSample = rules.Take(20).Select(r => new { r.Name, r.DisplayName, r.Enabled, r.Action, r.Direction }).ToList()
                 };

                 var win = Window.GetWindow(this);
                 var aiWin = new AskAiWindow(context);
                 if (win != null) aiWin.Owner = win;
                 aiWin.ShowDialog();
             }
        }

        private void GroupExpander_Expanded(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe)
            {
                Dispatcher.BeginInvoke(new Action(() =>
                {
                    var groupItem = FindVisualParent<GroupItem>(fe);
                    if (groupItem != null)
                    {
                        var parent = ItemsControl.ItemsControlFromItemContainer(groupItem);
                        if (parent is DataGrid dataGrid)
                        {
                            dataGrid.InvalidateMeasure();
                            dataGrid.UpdateLayout();

                            if (dataGrid.Columns.Count > 0)
                            {
                                var col = dataGrid.Columns[0];
                                var w = col.Width;
                                col.Width = DataGridLength.Auto;
                                dataGrid.UpdateLayout();
                                col.Width = w;
                            }
                        }
                    }
                }), System.Windows.Threading.DispatcherPriority.ContextIdle);
            }
        }

        private static T FindVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject parentObject = System.Windows.Media.VisualTreeHelper.GetParent(child);
            if (parentObject == null) return null;
            if (parentObject is T parent) return parent;
            return FindVisualParent<T>(parentObject);
        }

        private async void ResetBtn_Click(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show("Are you sure you want to reset Windows Firewall configuration to defaults? This may affect network connectivity.", "Confirm Reset", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res == MessageBoxResult.Yes)
            {
                try
                {
                    Mouse.OverrideCursor = Cursors.Wait;
                    var psi = new ProcessStartInfo
                    {
                        FileName = "netsh",
                        Arguments = "advfirewall reset",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true
                    };
                    var p = Process.Start(psi);
                    await p.WaitForExitAsync();
                    
                    MessageBox.Show("Firewall reset command executed. Reloading rules...", "Success");
                    
                    if (_inboundLoaded) await LoadRules("Inbound");
                    if (_outboundLoaded) await LoadRules("Outbound");
                }
                catch (Exception ex)
                {
                     MessageBox.Show($"Error resetting firewall: {ex.Message}");
                }
                finally
                {
                    Mouse.OverrideCursor = null;
                }
            }
        }

        private async void ProfileSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            
            if (ProfileSelector.SelectedItem is ComboBoxItem item && item.Tag is string tag)
            {
                if (tag == "Custom") return; // No action

                Mouse.OverrideCursor = Cursors.Wait;
                try
                {
                    if (Enum.TryParse(tag, out Services.FirewallProfileService.ProfileType profile))
                    {
                        await Services.FirewallProfileService.Instance.ApplyProfile(profile);
                        MessageBox.Show($"Profile '{item.Content}' applied successfully.", "Profile Updated");
                        
                        if (_inboundLoaded) await LoadRules("Inbound");
                        if (_outboundLoaded) await LoadRules("Outbound");
                    }
                }
                catch (Exception ex)
                {
                     MessageBox.Show($"Error applying profile: {ex.Message}");
                }
                finally
                {
                    Mouse.OverrideCursor = null;
                }
            }
        }

        private Task<string> RunPowershellAsync(string script)
        {
            return Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-Command \"{script}\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    };
                    using var p = Process.Start(psi);
                    if (p == null) return "";
                    
                    var output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    return output;
                }
                catch { return ""; }
            });
        }
    }

    public class FirewallRule : INotifyPropertyChanged
    {
        public string Name { get; set; }
        public string DisplayName { get; set; }
        public string DisplayGroup { get; set; }
        public string Direction { get; set; }
        public string Action { get; set; }
        public string Profile { get; set; }
        public string Program { get; set; }
        public string Protocol { get; set; }
        public string LocalPort { get; set; }
        public string RemotePort { get; set; }
        public string RemoteAddress { get; set; }

        private string _enabled;
        public string Enabled 
        { 
            get => _enabled; 
            set 
            {
                if (_enabled != value)
                {
                    _enabled = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsEnabledBool));
                }
            } 
        }

        public bool IsEnabledBool => Enabled != null && Enabled.Equals("Yes", StringComparison.OrdinalIgnoreCase);

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    public class GroupToEnabledStateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IList<object> items)
            {
                var rules = items.OfType<FirewallRule>().ToList();
                if (rules.Count == 0) return false;

                bool allEnabled = rules.All(r => r.IsEnabledBool);
                bool allDisabled = rules.All(r => !r.IsEnabledBool);

                if (allEnabled) return true;
                if (allDisabled) return false;
                return null; // Indeterminate
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class GroupCountToExpansionStateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                // Expand groups with 5 or fewer rules
                return count <= 5;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
