using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using VisualSupportTool.ViewModels;

namespace VisualSupportTool.Views;

public partial class MainWindow : Window
{
    private bool _isPickingFile;
    private bool _isClosed;

    public MainWindow()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    protected override void OnClosed(EventArgs e)
    {
        _isClosed = true;
        RemoveHandler(DragDrop.DragOverEvent, OnDragOver);
        RemoveHandler(DragDrop.DropEvent, OnDrop);
        base.OnClosed(e);
    }

    private static void OnDragOver(object? sender, DragEventArgs e)
    {
        var files = e.DataTransfer.TryGetFiles();
        bool hasPeFile = files is not null && files.Any(f =>
        {
            var path = f.TryGetLocalPath();
            return !string.IsNullOrEmpty(path) &&
                   (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase));
        });

        e.DragEffects = hasPeFile ? DragDropEffects.Copy : DragDropEffects.None;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        if (_isClosed || DataContext is not MainViewModel vm || vm.IsBusy)
        {
            return;
        }

        try
        {
            var files = e.DataTransfer.TryGetFiles();
            var target = files?
                .Select(f => f.TryGetLocalPath())
                .FirstOrDefault(p =>
                    !string.IsNullOrEmpty(p) &&
                    File.Exists(p) &&
                    (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                     p.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)));

            if (!string.IsNullOrEmpty(target) && !_isClosed)
            {
                await vm.AnalyzePeFileAsync(target);
            }
        }
        catch (Exception ex)
        {
            if (!_isClosed) vm.StatusText = $"드롭 파일 처리 오류: {ex.Message}";
        }
    }

    private async void PickPeFile_Click(object? sender, RoutedEventArgs e)
    {
        if (_isClosed || _isPickingFile || DataContext is not MainViewModel vm || vm.IsBusy)
        {
            return;
        }

        _isPickingFile = true;
        try
        {
            var topLevel = GetTopLevel(this);
            if (topLevel is null)
            {
                return;
            }

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "의존성을 진단할 .exe 또는 .dll 파일 선택",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("Windows 실행/라이브러리 파일")
                    {
                        Patterns = ["*.exe", "*.dll"]
                    }
                ]
            });

            if (_isClosed) return;
            if (files.Count > 0)
            {
                var localPath = files[0].TryGetLocalPath();
                if (!string.IsNullOrEmpty(localPath))
                {
                    await vm.AnalyzePeFileAsync(localPath);
                }
            }
        }
        catch (Exception ex)
        {
            if (!_isClosed) vm.StatusText = $"파일 선택 오류: {ex.Message}";
        }
        finally
        {
            _isPickingFile = false;
        }
    }
}
