using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using TermLock.Core;

namespace TermLock.UI;

public partial class BehaviorWindow : Window
{
    private readonly AppConfig _config;

    public BehaviorWindow(AppConfig config)
    {
        InitializeComponent();
        _config = config;

        MuteSoundBox.IsChecked = config.MuteSoundOnLock;
        MuteMicBox.IsChecked = config.MuteMicOnLock;
        KeepAwakeBox.IsChecked = config.KeepAwakeWhileLocked;
        AllowCancelBox.IsChecked = config.AllowCountdownCancel;
        SelectCaps(config.CapsTrigger);
    }

    private void OnDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void SelectCaps(string mode)
    {
        CapsBox.SelectedIndex = mode?.Trim().ToLowerInvariant() switch
        {
            "double" => 1,
            "triple" => 2,
            _ => 0
        };
    }

    private static string CapsMode(int index) => index switch
    {
        1 => "double",
        2 => "triple",
        _ => "off"
    };

    private void SaveConfig()
    {
        _config.MuteSoundOnLock = MuteSoundBox.IsChecked == true;
        _config.MuteMicOnLock = MuteMicBox.IsChecked == true;
        _config.KeepAwakeWhileLocked = KeepAwakeBox.IsChecked == true;
        _config.AllowCountdownCancel = AllowCancelBox.IsChecked == true;
        _config.CapsTrigger = CapsMode(CapsBox.SelectedIndex);
        _config.Save();
    }

    private void OnSave(object sender, RoutedEventArgs e)
    {
        SaveConfig();
        StatusText.Text = "saved — applies on the next lock";
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
