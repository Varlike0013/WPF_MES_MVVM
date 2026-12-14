using System.Collections.ObjectModel;
using CodeMaker.Core.Models;
using CodeMaker.Data.Configuration;

namespace CodeMaker.Feature.ViewModels;

/// <summary>
/// 页面之间共享的数据与条码参数。
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private BarcodeItem? _selectedItem;
    private string _statusMessage = "就绪";
    private string _currentSource = "尚未加载数据";

    public MainViewModel(AppSettings settings)
    {
        Settings = settings;
    }

    public AppSettings Settings { get; }

    public BarcodeOptions Options => Settings.Barcode;

    public ObservableCollection<BarcodeItem> Items { get; } = new();

    public BarcodeItem? SelectedItem
    {
        get => _selectedItem;
        set => SetProperty(ref _selectedItem, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string CurrentSource
    {
        get => _currentSource;
        set => SetProperty(ref _currentSource, value);
    }

    public event EventHandler? ItemsChanged;

    public event EventHandler? OptionsChanged;

    public void SetItems(IEnumerable<BarcodeItem> items, string sourceName)
    {
        Items.Clear();
        foreach (var item in items) Items.Add(item);
        SelectedItem = Items.FirstOrDefault();
        CurrentSource = $"{sourceName} · {Items.Count} 条";
        StatusMessage = $"已从{sourceName}加载 {Items.Count} 条数据。";
        ItemsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void NotifyOptionsChanged()
    {
        StatusMessage = "条码参数已更新。";
        OptionsChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SaveSettings()
    {
        SettingsStore.Save(Settings);
        StatusMessage = "配置已保存到本机。";
    }
}
