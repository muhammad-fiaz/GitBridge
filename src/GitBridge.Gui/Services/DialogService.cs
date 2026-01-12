using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace GitBridge.Gui.Services;

/// <summary>
/// Service for displaying dialog messages.
/// </summary>
public interface IDialogService
{
    Task<bool> ShowConfirmationAsync(string title, string message, string confirmText = "Confirm", string cancelText = "Cancel");
    Task<bool> ShowDestructiveConfirmationAsync(string title, string message, string confirmText = "Delete", string cancelText = "Cancel");
    Task ShowWarningAsync(string title, string message);
    Task ShowErrorAsync(string title, string message);
    Task ShowInfoAsync(string title, string message);
}

public class DialogService : IDialogService
{
    public async Task<bool> ShowConfirmationAsync(string title, string message, string confirmText = "Confirm", string cancelText = "Cancel")
    {
        var dialog = new Window
        {
            Title = title,
            Width = 400,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            ShowInTaskbar = false
        };

        var result = false;

        var panel = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 16
        };

        panel.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            FontSize = 14
        });

        var buttonPanel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 8
        };

        var cancelButton = new Button
        {
            Content = cancelText,
            MinWidth = 80
        };
        cancelButton.Click += (_, _) =>
        {
            result = false;
            dialog.Close();
        };

        var confirmButton = new Button
        {
            Content = confirmText,
            MinWidth = 80,
            Classes = { "Primary" }
        };
        confirmButton.Click += (_, _) =>
        {
            result = true;
            dialog.Close();
        };

        buttonPanel.Children.Add(cancelButton);
        buttonPanel.Children.Add(confirmButton);
        panel.Children.Add(buttonPanel);

        dialog.Content = panel;

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            await dialog.ShowDialog(desktop.MainWindow!);
        }

        return result;
    }

    public async Task<bool> ShowDestructiveConfirmationAsync(string title, string message, string confirmText = "Delete", string cancelText = "Cancel")
    {
        var dialog = new Window
        {
            Title = title,
            Width = 450,
            Height = 220,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            ShowInTaskbar = false
        };

        var result = false;

        var panel = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 16
        };

        var warningPanel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 12
        };

        warningPanel.Children.Add(new TextBlock
        {
            Text = "[!]",
            FontSize = 24,
            FontWeight = Avalonia.Media.FontWeight.Bold,
            Foreground = Avalonia.Media.Brushes.OrangeRed,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top
        });

        warningPanel.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            FontSize = 14
        });

        panel.Children.Add(warningPanel);

        panel.Children.Add(new TextBlock
        {
            Text = "This action cannot be undone.",
            FontSize = 12,
            Foreground = Avalonia.Media.Brushes.Gray,
            FontStyle = Avalonia.Media.FontStyle.Italic
        });

        var buttonPanel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Spacing = 8
        };

        var cancelButton = new Button
        {
            Content = cancelText,
            MinWidth = 80
        };
        cancelButton.Click += (_, _) =>
        {
            result = false;
            dialog.Close();
        };

        var confirmButton = new Button
        {
            Content = confirmText,
            MinWidth = 80,
            Background = Avalonia.Media.Brushes.OrangeRed,
            Foreground = Avalonia.Media.Brushes.White
        };
        confirmButton.Click += (_, _) =>
        {
            result = true;
            dialog.Close();
        };

        buttonPanel.Children.Add(cancelButton);
        buttonPanel.Children.Add(confirmButton);
        panel.Children.Add(buttonPanel);

        dialog.Content = panel;

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            await dialog.ShowDialog(desktop.MainWindow!);
        }

        return result;
    }

    public async Task ShowWarningAsync(string title, string message)
    {
        await ShowMessageAsync(title, message, "[!]", Avalonia.Media.Brushes.Orange);
    }

    public async Task ShowErrorAsync(string title, string message)
    {
        await ShowMessageAsync(title, message, "[X]", Avalonia.Media.Brushes.Red);
    }

    public async Task ShowInfoAsync(string title, string message)
    {
        await ShowMessageAsync(title, message, "[i]", Avalonia.Media.Brushes.DodgerBlue);
    }

    private static async Task ShowMessageAsync(string title, string message, string icon, Avalonia.Media.IBrush iconColor)
    {
        var dialog = new Window
        {
            Title = title,
            Width = 400,
            Height = 180,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            CanResize = false,
            ShowInTaskbar = false
        };

        var panel = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 16
        };

        var contentPanel = new StackPanel
        {
            Orientation = Avalonia.Layout.Orientation.Horizontal,
            Spacing = 12
        };

        contentPanel.Children.Add(new TextBlock
        {
            Text = icon,
            FontSize = 24,
            FontWeight = Avalonia.Media.FontWeight.Bold,
            Foreground = iconColor,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top
        });

        contentPanel.Children.Add(new TextBlock
        {
            Text = message,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            FontSize = 14
        });

        panel.Children.Add(contentPanel);

        var okButton = new Button
        {
            Content = "OK",
            MinWidth = 80,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right,
            Classes = { "Primary" }
        };
        okButton.Click += (_, _) => dialog.Close();

        panel.Children.Add(okButton);

        dialog.Content = panel;

        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            await dialog.ShowDialog(desktop.MainWindow!);
        }
    }
}
