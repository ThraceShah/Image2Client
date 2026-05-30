using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Markup.Declarative;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Image2Client.App.ViewModels;
using System.ComponentModel;

namespace Image2Client.App.Views;

public sealed class MainWindowView(MainWindowViewModel viewModel) : ViewBase<MainWindowViewModel>(viewModel)
{
    protected override object Build(MainWindowViewModel vm)
    {
        var content = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("330,*"),
            RowDefinitions = RowDefinitions.Parse("*,Auto"),
            ColumnSpacing = 10,
            Margin = new Thickness(10),
            Background = Ui.PageBackground
        };

        content.Children.Add(BuildSettingsPane().Col(0).Row(0));

        var workspaceWithHistory = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto") };
        workspaceWithHistory.Children.Add(BuildWorkspace().Col(0));
        workspaceWithHistory.Children.Add(BuildHistoryPanel().Col(1));
        content.Children.Add(workspaceWithHistory.Col(1).Row(0));

        content.Children.Add(BuildStatusBar().Col(0).ColSpan(2).Row(1));

        var root = new Grid { Background = Ui.PageBackground };
        root.Children.Add(content);
        root.Children.Add(BuildBusyOverlay());
        return root;
    }

    private Control BuildSettingsPane()
    {
        var stack = new StackPanel { Spacing = 8 };
        stack.Children.Add(new StackPanel
        {
            Spacing = 0,
            Margin = new Thickness(2, 0, 2, 2),
            Children =
            {
                new TextBlock
                {
                    Text = "Image2Client",
                    FontSize = 19,
                    FontWeight = FontWeight.Bold,
                    Foreground = Ui.Text
                },
                Ui.Hint("OpenAI-compatible image workspace")
            }
        });
        stack.Children.Add(BuildConnectionSection());
        stack.Children.Add(BuildModelSection());
        stack.Children.Add(BuildAppSettingsSection());

        return new Border
        {
            Background = Ui.SidebarBackground,
            CornerRadius = new CornerRadius(11),
            BorderBrush = Ui.Border,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12),
            Child = stack
        };
    }

    private Control BuildConnectionSection()
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(Ui.SidebarTitle("Connection"));

        var groupRow = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto,Auto"), ColumnSpacing = 6 };
        groupRow.Children.Add(Ui.BoundComboBox<MainWindowViewModel, object, ConnectionGroupViewModel?>(x => x.Groups, x => x.SelectedGroup, true).Col(0));
        groupRow.Children.Add(Ui.CommandButton<MainWindowViewModel>("+", x => x.AddGroupCommand, sidebar: true).Col(1));
        groupRow.Children.Add(Ui.CommandButton<MainWindowViewModel>("Del", x => x.DeleteGroupCommand, sidebar: true).Col(2));
        panel.Children.Add(groupRow);

        panel.Children.Add(Ui.SidebarLabel("Name"));
        panel.Children.Add(Ui.BoundTextBox<MainWindowViewModel>(x => x.GroupName, sidebar: true));
        panel.Children.Add(Ui.SidebarLabel("Base URL"));
        panel.Children.Add(Ui.BoundTextBox<MainWindowViewModel>(x => x.BaseUrl, "https://api.openai.com", sidebar: true));
        panel.Children.Add(Ui.SidebarLabel("API Key"));
        panel.Children.Add(Ui.BoundTextBox<MainWindowViewModel>(x => x.ApiKey, "sk-...", '*', true));

        var buttons = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("Auto,*"), ColumnSpacing = 8 };
        buttons.Children.Add(Ui.CommandButton<MainWindowViewModel>("Save", x => x.SaveSettingsCommand, primary: true).Col(0));
        buttons.Children.Add(Ui.CommandButton<MainWindowViewModel>("Refresh Models", x => x.RefreshModelsCommand).Col(1));
        panel.Children.Add(buttons);

        return Ui.SidebarPanel(panel, new Thickness(9));
    }

    private Control BuildModelSection()
    {
        var panel = new StackPanel { Spacing = 4 };
        panel.Children.Add(Ui.SidebarTitle("Model"));
        var modeRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };
        modeRow.Children.Add(Ui.BoundCompactToggle<MainWindowViewModel>(
            "All",
            "Show all models returned by the current base URL.",
            x => x.ShowAllModels,
            true));
        modeRow.Children.Add(Ui.BoundCompactToggle<MainWindowViewModel>(
            "Edit",
            "Use true Images Edit API for gpt-image-1 / gpt-image-1.5 when reference images are attached.",
            x => x.UseEditMode,
            true));
        panel.Children.Add(modeRow);
        panel.Children.Add(Ui.BoundComboBox<MainWindowViewModel, object, ModelOption?>(x => x.Models, x => x.SelectedModel, true));

        var options = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,*"), ColumnSpacing = 8 };
        var sizeColumn = new StackPanel { Spacing = 4 };
        sizeColumn.Children.Add(Ui.SidebarLabel("Resolution"));
        var resolution = Ui.BoundComboBox<MainWindowViewModel, object, ResolutionOption?>(x => x.ResolutionOptions, x => x.SelectedResolutionOption, true);
        resolution.ItemTemplate = new FuncDataTemplate<ResolutionOption>((item, _) => new TextBlock
        {
            Text = item?.ToString() ?? "",
            FontSize = item?.IsHeader == true ? 11 : 13,
            FontWeight = item?.IsHeader == true ? FontWeight.SemiBold : FontWeight.Normal,
            Foreground = item?.IsHeader == true ? Ui.MutedText : Ui.Text,
            Margin = item?.IsHeader == true ? new Thickness(0, 6, 0, 2) : new Thickness(0, 1),
            IsHitTestVisible = item?.IsHeader != true
        }, false);
        sizeColumn.Children.Add(resolution);
        var qualityColumn = new StackPanel { Spacing = 4 };
        qualityColumn.Children.Add(Ui.SidebarLabel("Quality"));
        qualityColumn.Children.Add(Ui.BoundComboBox<MainWindowViewModel, object, QualityOption?>(x => x.QualityOptions, x => x.SelectedQualityOption, true));
        options.Children.Add(sizeColumn.Col(0));
        options.Children.Add(qualityColumn.Col(1));
        panel.Children.Add(options);

        var custom = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"), ColumnSpacing = 6 };
        custom.Children.Add(Ui.BoundTextBox<MainWindowViewModel>(x => x.CustomResolution, "custom: 2048x2048", sidebar: true).Col(0));
        custom.Children.Add(Ui.CommandButton<MainWindowViewModel>("Add", x => x.AddCustomResolutionCommand, sidebar: true).Col(1));
        panel.Children.Add(custom);

        return Ui.SidebarPanel(panel, new Thickness(9));
    }

    private Control BuildAppSettingsSection()
    {
        var panel = new StackPanel { Spacing = 3 };
        panel.Children.Add(Ui.SidebarTitle("App"));
        var toggles = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("*,*"),
            ColumnSpacing = 6
        };
        toggles.Children.Add(Ui.BoundCheckBox<MainWindowViewModel>("Dock on close", x => x.MinimizeToTrayOnClose, true).Col(0));
        toggles.Children.Add(Ui.BoundCheckBox<MainWindowViewModel>("Multi-window", x => x.AllowMultipleInstances, true).Col(1));
        panel.Children.Add(toggles);
        panel.Children.Add(Ui.SidebarHint("Plaintext keys. References up to 16."));
        return Ui.SidebarPanel(panel, new Thickness(9, 7));
    }

    private Control BuildWorkspace()
    {
        var grid = new Grid
        {
            RowDefinitions = RowDefinitions.Parse("Auto,*,112"),
            RowSpacing = 10
        };

        grid.Children.Add(BuildPromptBar().Row(0));
        grid.Children.Add(BuildPreviewStage().Row(1));
        grid.Children.Add(BuildReferenceStrip().Row(2));
        return grid;
    }

    private Control BuildPromptBar()
    {
        var panel = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"),
            RowDefinitions = RowDefinitions.Parse("Auto,Auto"),
            ColumnSpacing = 10,
            RowSpacing = 8
        };

        panel.Children.Add(Ui.SectionTitle("Prompt").Col(0).Row(0));
        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        actions.Children.Add(Ui.CommandButton<MainWindowViewModel>("Cancel", x => x.CancelCommand));
        actions.Children.Add(Ui.CommandButton<MainWindowViewModel>("History", x => x.ToggleHistoryCommand));
        actions.Children.Add(Ui.CommandButton<MainWindowViewModel>("Generate", x => x.GenerateCommand, primary: true));
        panel.Children.Add(actions.Col(1).Row(0));

        var prompt = Ui.BoundTextBox<MainWindowViewModel>(x => x.Prompt, "Describe the image you want...");
        prompt.AcceptsReturn = true;
        prompt.TextWrapping = TextWrapping.Wrap;
        prompt.MinHeight = 78;
        panel.Children.Add(prompt.Col(0).ColSpan(2).Row(1));

        return Ui.Panel(panel);
    }

    private Control BuildPreviewStage()
    {
        var header = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"),
            Margin = new Thickness(0, 0, 0, 10)
        };
        header.Children.Add(Ui.SectionTitle("Output").Col(0));
        header.Children.Add(Ui.CommandButton<MainWindowViewModel>("Save Image", x => x.SaveImageCommand).Col(1));

        var image = new Image
        {
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };
        image._setCompiledBinding(Image.SourceProperty, (MainWindowViewModel x) => x.GeneratedPreview);

        var empty = new TextBlock
        {
            Text = "Generated image preview",
            Foreground = new SolidColorBrush(Color.FromRgb(116, 126, 139)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            FontSize = 15,
            Margin = new Thickness(16)
        };

        var stage = new Grid
        {
            MinHeight = 380,
            Background = new SolidColorBrush(Color.FromRgb(228, 236, 243))
        };
        stage.Children.Add(empty);
        stage.Children.Add(image);
        stage.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(stage).Properties.IsLeftButtonPressed)
            {
                OpenGeneratedPreview();
            }
        };

        var ratioBox = new AspectRatioBox
        {
            Child = new Border
            {
                Child = stage,
                BorderBrush = new SolidColorBrush(Color.FromRgb(202, 211, 222)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                Background = Brushes.White,
                BoxShadow = new BoxShadows(new BoxShadow
                {
                    Blur = 18,
                    Spread = -10,
                    OffsetY = 10,
                    Color = Color.FromArgb(45, 20, 40, 60)
                })
            }
        };
        ratioBox._setCompiledBinding(AspectRatioBox.AspectRatioProperty, (MainWindowViewModel x) => x.ResultAspectRatio);

        var panel = new Grid
        {
            RowDefinitions = RowDefinitions.Parse("Auto,*")
        };
        panel.Children.Add(header.Row(0));
        panel.Children.Add(new Border
        {
            Child = ratioBox,
            Padding = new Thickness(28, 16),
            CornerRadius = new CornerRadius(8),
            Background = new SolidColorBrush(Color.FromRgb(249, 250, 252))
        }.Row(1));

        return Ui.Surface(panel);
    }

    private Control BuildReferenceStrip()
    {
        var panel = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("130,*,Auto"),
            ColumnSpacing = 10
        };

        panel.Children.Add(new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Ui.SectionTitle("References"),
                Ui.Hint("Optional image guidance")
            }
        }.Col(0));

        var list = new ListBox
        {
            MinHeight = 78,
            MaxHeight = 78,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0)
        };
        list._setCompiledBinding(ItemsControl.ItemsSourceProperty, (MainWindowViewModel x) => x.ReferenceImages);
        list.ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        });
        list.ItemTemplate = new FuncDataTemplate<ReferenceImageItem>((item, _) => BuildReferenceThumb(item), false);

        panel.Children.Add(new ScrollViewer
        {
            Content = list,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled
        }.Col(1));

        var addImages = Ui.CommandButton<MainWindowViewModel>("Add Images", x => x.AddReferenceImagesCommand);
        panel.Children.Add(addImages.Col(2));

        return Ui.Panel(panel, new Thickness(12));
    }

    private Control BuildReferenceThumb(ReferenceImageItem? item)
    {
        var thumb = new Grid { Width = 92, Height = 64 };
        var preview = new Border
        {
            Child = new Image
            {
                Source = item?.Thumbnail,
                Stretch = Stretch.UniformToFill
            },
            ClipToBounds = true,
            CornerRadius = new CornerRadius(6),
            Background = new SolidColorBrush(Color.FromRgb(229, 234, 240)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(207, 216, 226)),
            BorderThickness = new Thickness(1)
        };
        preview.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(preview).Properties.IsLeftButtonPressed && item is not null)
            {
                OpenReferencePreview(item);
                e.Handled = true;
            }
        };
        thumb.Children.Add(preview);

        var remove = Ui.SmallButton("x");
        remove.HorizontalAlignment = HorizontalAlignment.Right;
        remove.VerticalAlignment = VerticalAlignment.Top;
        remove.Command = new RelayCommand(_ =>
        {
            if (DataContext is MainWindowViewModel owner && item is not null)
            {
                owner.RemoveReferenceImage(item);
            }
        });
        thumb.Children.Add(remove);
        return thumb;
    }

    private Control BuildHistoryPanel()
    {
        var header = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"),
            Margin = new Thickness(0, 0, 0, 8)
        };
        header.Children.Add(Ui.SidebarTitle("History").Col(0));
        header.Children.Add(Ui.CommandButton<MainWindowViewModel>("Clear All", x => x.ClearHistoryCommand, sidebar: true).Col(1));

        var itemsControl = new ItemsControl();
        itemsControl._setCompiledBinding(ItemsControl.ItemsSourceProperty, (MainWindowViewModel x) => x.HistoryEntries);
        itemsControl.ItemTemplate = new FuncDataTemplate<HistoryEntryViewModel>(
            (item, _) => BuildHistoryEntryCard(item), false);

        var scroll = new ScrollViewer
        {
            Content = itemsControl,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };

        var toolbar = new Grid
        {
            ColumnDefinitions = ColumnDefinitions.Parse("*,Auto"),
            Margin = new Thickness(0, 6, 0, 0)
        };
        toolbar._setCompiledBinding(Visual.IsVisibleProperty, (MainWindowViewModel x) => x.HasSelectedHistoryEntries);
        toolbar.Children.Add(Ui.CommandButton<MainWindowViewModel>(
            "Delete Selected", x => x.DeleteSelectedHistoryEntriesCommand, sidebar: true).Col(1));

        var inner = new Grid { RowDefinitions = RowDefinitions.Parse("Auto,*,Auto") };
        inner.Children.Add(header.Row(0));
        inner.Children.Add(scroll.Row(1));
        inner.Children.Add(toolbar.Row(2));

        var panel = new Border
        {
            Width = 284,
            BorderBrush = Ui.Border,
            BorderThickness = new Thickness(1, 0, 0, 0),
            Padding = new Thickness(10, 0, 0, 0),
            Background = Ui.SidebarBackground,
            Child = inner
        };
        panel._setCompiledBinding(Visual.IsVisibleProperty, (MainWindowViewModel x) => x.IsHistoryOpen);
        return panel;
    }

    private Control BuildHistoryEntryCard(HistoryEntryViewModel? item)
    {
        if (item is null) return new Border();

        var thumb = new Border
        {
            Width = 64,
            Height = 48,
            CornerRadius = new CornerRadius(5),
            ClipToBounds = true,
            Background = new SolidColorBrush(Color.FromRgb(229, 234, 240)),
            BorderBrush = Ui.Border,
            BorderThickness = new Thickness(1),
            Child = new Image
            {
                Source = item.Thumbnail,
                Stretch = Stretch.UniformToFill,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            }
        };

        var check = new CheckBox
        {
            IsChecked = item.IsSelected,
            VerticalAlignment = VerticalAlignment.Center,
            MinHeight = 0,
            Padding = new Thickness(4, 0, 0, 0)
        };
        check.IsCheckedChanged += (_, _) => item.IsSelected = check.IsChecked == true;
        item.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(HistoryEntryViewModel.IsSelected) && check.IsChecked != item.IsSelected)
                check.IsChecked = item.IsSelected;
        };

        var regenBtn = Ui.SmallButton("\u21ba");
        regenBtn.Command = new RelayCommand(_ =>
        {
            if (DataContext is MainWindowViewModel vm)
                vm.RegenerateFromHistoryCommand.Execute(item);
        });

        var deleteBtn = Ui.SmallButton("\u00d7");
        deleteBtn.Command = new RelayCommand(_ =>
        {
            if (DataContext is MainWindowViewModel vm)
                vm.DeleteHistoryEntryCommand.Execute(item);
        });

        var topRow = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto,Auto"), ColumnSpacing = 3 };
        topRow.Children.Add(check.Col(0));
        topRow.Children.Add(regenBtn.Col(1));
        topRow.Children.Add(deleteBtn.Col(2));

        var promptText = new TextBlock
        {
            Text = item.PromptPreview,
            FontSize = 12,
            Foreground = Ui.Text,
            TextWrapping = TextWrapping.Wrap,
            MaxLines = 2,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 2, 0, 1)
        };

        var modelText = new TextBlock
        {
            Text = item.ModelLabel,
            FontSize = 11,
            Foreground = Ui.MutedText,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

        var bottomRow = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("*,Auto") };
        bottomRow.Children.Add(new TextBlock
        {
            Text = item.ParamsLabel,
            FontSize = 11,
            Foreground = Ui.MutedText
        }.Col(0));
        bottomRow.Children.Add(new TextBlock
        {
            Text = item.TimeLabel,
            FontSize = 11,
            Foreground = Ui.MutedText,
            HorizontalAlignment = HorizontalAlignment.Right
        }.Col(1));

        var meta = new StackPanel { Spacing = 1, Margin = new Thickness(6, 0, 0, 0) };
        meta.Children.Add(topRow);
        meta.Children.Add(promptText);
        meta.Children.Add(modelText);
        meta.Children.Add(bottomRow);

        var cardContent = new Grid { ColumnDefinitions = ColumnDefinitions.Parse("Auto,*") };
        cardContent.Children.Add(thumb.Col(0));
        cardContent.Children.Add(meta.Col(1));

        return new Border
        {
            BorderBrush = Ui.Border,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(7, 6),
            Margin = new Thickness(0, 0, 0, 6),
            Background = Ui.PanelBackground,
            Child = cardContent
        };
    }

    private Control BuildBusyOverlay()
    {
        var overlay = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(168, 246, 247, 249)),
            Child = new Border
            {
                Width = 360,
                Padding = new Thickness(22, 18),
                CornerRadius = new CornerRadius(12),
                Background = Brushes.White,
                BorderBrush = Ui.Border,
                BorderThickness = new Thickness(1),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                BoxShadow = new BoxShadows(new BoxShadow
                {
                    Blur = 26,
                    Spread = -8,
                    OffsetY = 14,
                    Color = Color.FromArgb(64, 20, 36, 58)
                }),
                Child = new StackPanel
                {
                    Spacing = 9,
                    Children =
                    {
                        new ProgressBar
                        {
                            IsIndeterminate = true,
                            Height = 5,
                            Foreground = Ui.Accent,
                            Background = new SolidColorBrush(Color.FromRgb(228, 235, 244))
                        },
                        new TextBlock
                        {
                            Text = "Generating image",
                            FontSize = 18,
                            FontWeight = FontWeight.SemiBold,
                            Foreground = Ui.Text,
                            HorizontalAlignment = HorizontalAlignment.Center
                        },
                        new TextBlock
                        {
                            Text = "Please wait and avoid repeated clicks or parameter changes until generation finishes.",
                            FontSize = 13,
                            Foreground = Ui.MutedText,
                            TextWrapping = TextWrapping.Wrap,
                            TextAlignment = TextAlignment.Center
                        }
                    }
                }
            }
        };
        overlay._setCompiledBinding(Visual.IsVisibleProperty, (MainWindowViewModel x) => x.IsBusy);
        return overlay;
    }

    private void OpenGeneratedPreview()
    {
        if (DataContext is not MainWindowViewModel { GeneratedBytes: { } bytes })
        {
            return;
        }

        using var stream = new MemoryStream(bytes);
        OpenImagePreview(new Bitmap(stream), "Generated Image");
    }

    private void OpenReferencePreview(ReferenceImageItem item)
    {
        try
        {
            using var stream = File.OpenRead(item.Path);
            OpenImagePreview(new Bitmap(stream), item.FileName);
        }
        catch (Exception ex)
        {
            if (DataContext is MainWindowViewModel vm)
            {
                vm.Status = $"Unable to preview image: {ex.Message}";
            }
        }
    }

    private void OpenImagePreview(Bitmap bitmap, string title)
    {
        var window = new Window
        {
            Title = title,
            Width = 980,
            Height = 760,
            MinWidth = 520,
            MinHeight = 420,
            Background = new SolidColorBrush(Color.FromRgb(16, 20, 26)),
            Content = new Grid
            {
                Margin = new Thickness(18),
                Children =
                {
                    new Image
                    {
                        Source = bitmap,
                        Stretch = Stretch.Uniform,
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        VerticalAlignment = VerticalAlignment.Stretch
                    }
                }
            }
        };
        window.Closed += (_, _) => bitmap.Dispose();
        window.Show();
    }

    private Control BuildStatusBar()
    {
        var text = new TextBlock
        {
            Margin = new Thickness(2, 8, 2, 0),
            TextWrapping = TextWrapping.Wrap,
            Foreground = new SolidColorBrush(Color.FromRgb(70, 78, 88)),
            FontSize = 12
        };
        text._setCompiledBinding(TextBlock.TextProperty, (MainWindowViewModel x) => x.Status);
        return text;
    }
}
