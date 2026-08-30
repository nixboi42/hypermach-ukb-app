using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Ukb.App.ViewModels;

namespace Ukb.App.Services;

public interface IDialogService
{
    Task<string?> OpenFileAsync(string title, params string[] patterns);
    Task<string?> SaveFileAsync(string title, string suggestedName, string extension);
    Task<string?> SelectFolderAsync(string title);
    Task<DialogChoice> ConfirmAsync(string title, string message, bool allowCancel = true);
    Task ShowPyroAsync(PyroTable table);
}

public enum DialogChoice { Yes, No, Cancel }

public sealed class DialogService(Func<TopLevel?> topLevel) : IDialogService
{
    private IStorageProvider Storage => topLevel()?.StorageProvider ?? throw new InvalidOperationException("No active application window.");
    public async Task<string?> OpenFileAsync(string title, params string[] patterns)
    {
        var files = await Storage.OpenFilePickerAsync(new() { Title = title, AllowMultiple = false,
            FileTypeFilter = [new(title) { Patterns = patterns }] });
        return files.FirstOrDefault()?.TryGetLocalPath();
    }
    public async Task<string?> SaveFileAsync(string title, string suggestedName, string extension)
    {
        var file = await Storage.SaveFilePickerAsync(new() { Title = title, SuggestedFileName = suggestedName,
            DefaultExtension = extension, FileTypeChoices = [new(title) { Patterns = [$"*.{extension}"] }] });
        return file?.TryGetLocalPath();
    }
    public async Task<string?> SelectFolderAsync(string title) => (await Storage.OpenFolderPickerAsync(new() { Title = title, AllowMultiple = false })).FirstOrDefault()?.TryGetLocalPath();
    public async Task<DialogChoice> ConfirmAsync(string title, string message, bool allowCancel = true)
    {
        if (topLevel() is not Window owner) throw new InvalidOperationException("No active application window.");
        Window dialog = new() { Title = title, Width = 440, Height = 190, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        TaskCompletionSource<DialogChoice> answer = new();
        Button yes = new() { Content = LocalizationService.Get("Yes"), MinWidth = 90 }, no = new() { Content = LocalizationService.Get("No"), MinWidth = 90 }, cancel = new() { Content = LocalizationService.Get("Cancel"), MinWidth = 90, IsVisible = allowCancel };
        void Finish(DialogChoice choice) { answer.TrySetResult(choice); dialog.Close(); }
        yes.Click += (_, _) => Finish(DialogChoice.Yes); no.Click += (_, _) => Finish(DialogChoice.No); cancel.Click += (_, _) => Finish(DialogChoice.Cancel);
        dialog.Closed += (_, _) => answer.TrySetResult(DialogChoice.Cancel);
        dialog.Content = new StackPanel { Margin = new(20), Spacing = 20, Children = { new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right, Children = { yes, no, cancel } } } };
        _ = dialog.ShowDialog(owner); return await answer.Task;
    }
    public async Task ShowPyroAsync(PyroTable table)
    {
        if (topLevel() is not Window owner) throw new InvalidOperationException("No active application window.");
        Window dialog=new(){Title=table.Title,Width=760,Height=520,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        Button close=new(){Content=LocalizationService.Get("Close"),HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Right}; close.Click+=(_,_)=>dialog.Close();
        dialog.Content=new Grid{Margin=new(16),RowDefinitions=new("Auto,*,Auto"),Children={new TextBlock{Text=table.ErrorRateText,FontSize=18},new DataGrid{ItemsSource=table.Rows,IsReadOnly=true,AutoGenerateColumns=true,[Grid.RowProperty]=1},close}};
        await dialog.ShowDialog(owner);
    }
}
