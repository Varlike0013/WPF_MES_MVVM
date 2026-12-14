using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CodeMaker.Core;
using CodeMaker.Core.Models;
using Microsoft.Win32;

namespace CodeMaker.Feature.ViewModels;

public sealed class PreviewViewModel : ViewModelBase
{
    private readonly MainViewModel _main;
    private readonly BarcodeGenerator _generator = new();
    private readonly BarcodeImageSaver _saver = new();
    private readonly BarcodeBatchService _batch = new();
    private string _widthText;
    private string _heightText;
    private string _marginText;
    private string _fontSizeText;
    private string _maxCharsText;
    private string _outputDirectory;
    private string _fileNameTemplate;
    private BitmapSource? _previewImage;
    private string _previewText = "请选择一条数据";
    private double _progress;
    private bool _isBusy;

    public PreviewViewModel(MainViewModel main)
    {
        _main = main;
        var options = main.Options;
        _widthText = options.Width.ToString();
        _heightText = options.Height.ToString();
        _marginText = options.Margin.ToString();
        _fontSizeText = options.FontSize.ToString();
        _maxCharsText = options.MaxCharsPerLine.ToString();
        _outputDirectory = main.Settings.OutputDirectory;
        _fileNameTemplate = main.Settings.FileNameTemplate;

        SaveCurrentCommand = new RelayCommand(_ => SaveCurrent());
        SaveAllCommand = new AsyncRelayCommand(SaveAllAsync, () => !IsBusy && _main.Items.Count > 0);
        BrowseOutputCommand = new RelayCommand(_ => BrowseOutput());

        _main.PropertyChanged += MainOnPropertyChanged;
        _main.ItemsChanged += (_, _) => { RefreshPreview(); SaveAllCommand.RaiseCanExecuteChanged(); };
        RefreshPreview();
    }

    public Array Kinds => Enum.GetValues<BarcodeKind>();

    public Array ErrorCorrections => Enum.GetValues<QrErrorCorrection>();

    public Array OutputFormats => Enum.GetValues<BarcodeOutputFormat>();

    public ObservableCollection<BarcodeItem> Items => _main.Items;

    public BarcodeItem? SelectedItem
    {
        get => _main.SelectedItem;
        set
        {
            if (ReferenceEquals(_main.SelectedItem, value)) return;
            _main.SelectedItem = value;
            OnPropertyChanged();
            RefreshPreview();
        }
    }

    public BarcodeKind Kind
    {
        get => _main.Options.Kind;
        set { _main.Options.Kind = value; OnPropertyChanged(); OptionsChanged(); }
    }

    public QrErrorCorrection ErrorCorrection
    {
        get => _main.Options.ErrorCorrection;
        set { _main.Options.ErrorCorrection = value; OnPropertyChanged(); OptionsChanged(); }
    }

    public bool ShowText
    {
        get => _main.Options.ShowText;
        set { _main.Options.ShowText = value; OnPropertyChanged(); OptionsChanged(); }
    }

    public string ForeColor
    {
        get => _main.Options.ForeColor;
        set { _main.Options.ForeColor = value; OnPropertyChanged(); OptionsChanged(); }
    }

    public string BackColor
    {
        get => _main.Options.BackColor;
        set { _main.Options.BackColor = value; OnPropertyChanged(); OptionsChanged(); }
    }

    public string WidthText { get => _widthText; set { if (SetProperty(ref _widthText, value)) ApplyNumbers(); } }

    public string HeightText { get => _heightText; set { if (SetProperty(ref _heightText, value)) ApplyNumbers(); } }

    public string MarginText { get => _marginText; set { if (SetProperty(ref _marginText, value)) ApplyNumbers(); } }

    public string FontSizeText { get => _fontSizeText; set { if (SetProperty(ref _fontSizeText, value)) ApplyNumbers(); } }

    public string MaxCharsText { get => _maxCharsText; set { if (SetProperty(ref _maxCharsText, value)) ApplyNumbers(); } }

    public string OutputDirectory
    {
        get => _outputDirectory;
        set { if (SetProperty(ref _outputDirectory, value)) _main.Settings.OutputDirectory = value; }
    }

    public string FileNameTemplate
    {
        get => _fileNameTemplate;
        set { if (SetProperty(ref _fileNameTemplate, value)) _main.Settings.FileNameTemplate = value; }
    }

    public BarcodeOutputFormat OutputFormat
    {
        get => _main.Settings.OutputFormat;
        set { _main.Settings.OutputFormat = value; OnPropertyChanged(); }
    }

    public BitmapSource? PreviewImage
    {
        get => _previewImage;
        private set => SetProperty(ref _previewImage, value);
    }

    public string PreviewText
    {
        get => _previewText;
        private set => SetProperty(ref _previewText, value);
    }

    public double Progress
    {
        get => _progress;
        private set => SetProperty(ref _progress, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) SaveAllCommand.RaiseCanExecuteChanged(); }
    }

    public RelayCommand SaveCurrentCommand { get; }

    public AsyncRelayCommand SaveAllCommand { get; }

    public RelayCommand BrowseOutputCommand { get; }

    private void MainOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.SelectedItem))
        {
            OnPropertyChanged(nameof(SelectedItem));
            RefreshPreview();
        }
    }

    private void OptionsChanged()
    {
        ApplyNumbers();
        _main.NotifyOptionsChanged();
    }

    private void ApplyNumbers()
    {
        var options = _main.Options;
        ApplyInt(WidthText, v => options.Width = Math.Clamp(v, 64, 2000));
        ApplyInt(HeightText, v => options.Height = Math.Clamp(v, 32, 2000));
        ApplyInt(MarginText, v => options.Margin = Math.Clamp(v, 0, 100));
        ApplyInt(FontSizeText, v => options.FontSize = Math.Clamp(v, 8, 80));
        ApplyInt(MaxCharsText, v => options.MaxCharsPerLine = Math.Clamp(v, 4, 200));
        RefreshPreview();
    }

    private static void ApplyInt(string text, Action<int> apply)
    {
        if (int.TryParse(text, out var value)) apply(value);
    }

    private void RefreshPreview()
    {
        var item = _main.SelectedItem;
        if (item is null)
        {
            PreviewImage = null;
            PreviewText = "请先从 CSV 或数据库加载数据";
            return;
        }

        try
        {
            var raster = _generator.Generate(item.Value, _main.Options);
            PreviewImage = BitmapSource.Create(raster.Width, raster.Height, 96, 96, PixelFormats.Bgra32, null,
                raster.Pixels, raster.Width * 4);
            PreviewText = item.DisplayText;
        }
        catch (Exception ex)
        {
            PreviewImage = null;
            PreviewText = ex.Message;
            _main.StatusMessage = "预览生成失败：" + ex.Message;
        }
    }

    private void BrowseOutput()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "选择条码图片输出目录",
            SelectedPath = Directory.Exists(OutputDirectory) ? OutputDirectory : Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
        };
        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK) OutputDirectory = dialog.SelectedPath;
    }

    private void SaveCurrent()
    {
        var item = _main.SelectedItem;
        if (item is null) return;

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "保存条码图片",
            Filter = "PNG 图片 (*.png)|*.png|JPEG 图片 (*.jpg)|*.jpg|BMP 图片 (*.bmp)|*.bmp",
            FileName = MakeFileName(item.DisplayText, OutputFormat)
        };
        if (dialog.ShowDialog() != true) return;

        var format = dialog.FilterIndex switch { 2 => BarcodeOutputFormat.Jpeg, 3 => BarcodeOutputFormat.Bmp, _ => BarcodeOutputFormat.Png };
        OutputFormat = format;
        try
        {
            var composed = _batch.CreatePreview(item, _main.Options);
            _saver.Save(composed, dialog.FileName, format);
            _main.StatusMessage = $"已保存：{dialog.FileName}";
        }
        catch (Exception ex)
        {
            _main.StatusMessage = "保存失败：" + ex.Message;
        }
    }

    private async Task SaveAllAsync()
    {
        var items = _main.Items.ToList();
        if (items.Count == 0) return;
        if (string.IsNullOrWhiteSpace(OutputDirectory))
        {
            _main.StatusMessage = "请先选择输出目录。";
            return;
        }

        IsBusy = true;
        Progress = 0;
        var progress = new Progress<(int Done, int Total, string Current)>(p =>
            Progress = p.Total == 0 ? 0 : (double)p.Done / p.Total * 100);

        try
        {
            var results = await Task.Run(() => _batch.SaveAll(items, _main.Options, OutputDirectory,
                FileNameTemplate, OutputFormat, progress)).ConfigureAwait(true);
            var failed = results.Count(r => !r.Success);
            _main.StatusMessage = failed == 0
                ? $"批量保存完成：{results.Count} 张图片已写入 {OutputDirectory}"
                : $"批量保存完成：成功 {results.Count - failed} 张，失败 {failed} 张（第一处错误：{results.First(r => !r.Success).Error}）";
        }
        catch (Exception ex)
        {
            _main.StatusMessage = "批量保存失败：" + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string MakeFileName(string text, BarcodeOutputFormat format)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var name = new string(text.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        if (string.IsNullOrWhiteSpace(name)) name = "barcode";
        if (name.Length > 60) name = name[..60];
        return name + (format switch
        {
            BarcodeOutputFormat.Jpeg => ".jpg",
            BarcodeOutputFormat.Bmp => ".bmp",
            _ => ".png"
        });
    }
}
