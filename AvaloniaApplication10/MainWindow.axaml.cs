using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
namespace AvaloniaApplication10;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private string path = "";
    private IAsyncEnumerable<IStorageItem>? GlFolder;
    string GetFileHash(string path)
    {
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(path);

        byte[] hash = sha.ComputeHash(stream);
        return Convert.ToHexString(hash);
    }
    private async void Button_OnClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);

        var folder = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions()
        {
            Title = "Choose Folder",
            AllowMultiple = false
        });
         path = folder[0].Path.LocalPath;
         GlFolder = folder[0].GetItemsAsync();
        
        await Dispatcher.InvokeAsync(() =>
        {
            TextBoxInputDir.Text = path;    
        });
       

    }

    private async void Button_OnClick2(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);

        var folder = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions()
        {
            Title = "Choose Folder",
            AllowMultiple = false
        });
        string path = folder[0].Path.LocalPath;
        
        await Dispatcher.InvokeAsync(() =>
        {
            TextBoxOutputDir.Text = path;    
        });
        
    }

    private async void Button_OnClick3(object? sender, RoutedEventArgs e)
    {
      
        var filesList = new List<IStorageFile>();

        await foreach (var item in GlFolder)
        {
            if (item is IStorageFile file)
                filesList.Add(file);
        }

        var hashes = new ConcurrentDictionary<string, IStorageFile>();

        Parallel.ForEach(filesList, file =>
        {
            using var stream = File.OpenRead(file.Path.LocalPath);
            using var sha = SHA256.Create();

            string hash = Convert.ToHexString(sha.ComputeHash(stream));

            hashes.AddOrUpdate(hash, file, (key, existing) =>
            {
                var currentTime = File.GetCreationTime(file.Path.LocalPath);
                var existingTime = File.GetCreationTime(existing.Path.LocalPath);

                return currentTime < existingTime ? file : existing;
            });
        });


        foreach (var file in hashes.Values)
        {
            string sourcePath = file.Path.LocalPath;

            string dest = Path.Combine(
                TextBoxOutputDir.Text!,
                Path.GetFileName(sourcePath)
            );

            File.Copy(sourcePath, dest, true);
        }

        await Dispatcher.InvokeAsync(() =>
        {
            TextBlockDone.Text = "Done!";
        });
    }
}