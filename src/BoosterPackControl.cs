using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using Playnite.SDK;
using Playnite.SDK.Models;

namespace MultiRandomGameSelector
{
    internal class BoosterPackControl : UserControl
    {
        private const int MinimumPickCount = 1;
        private const int MaximumPickCount = 20;
        private const string DealtGamesTagName = "Random Booster Picks";

        private readonly IPlayniteAPI playniteApi;
        private readonly Random random = new Random();
        private readonly List<Button> currentCardButtons = new List<Button>();
        private readonly List<Game> currentDealtGames = new List<Game>();
        private readonly TextBox countTextBox;
        private readonly CheckBox installedOnlyCheckBox;
        private readonly CheckBox includeHiddenCheckBox;
        private readonly TextBlock statusTextBlock;
        private readonly WrapPanel cardPanel;
        private readonly Button revealAllButton;
        private readonly Button filterToDealtButton;
        private bool isRevealAllInProgress;

        public BoosterPackControl(IPlayniteAPI playniteApi)
        {
            this.playniteApi = playniteApi;

            var root = new DockPanel
            {
                LastChildFill = true,
                Background = new SolidColorBrush(Color.FromRgb(22, 24, 29))
            };

            var header = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Margin = new Thickness(18, 16, 18, 10)
            };

            var title = new TextBlock
            {
                Text = "Random Game Booster",
                Foreground = Brushes.White,
                FontSize = 24,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 12)
            };
            header.Children.Add(title);

            var controlPanel = new WrapPanel
            {
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };

            var minusButton = CreateToolbarButton("-");
            minusButton.Click += (_, __) => SetPickCount(GetPickCount() - 1);
            controlPanel.Children.Add(minusButton);

            countTextBox = new TextBox
            {
                Text = "5",
                Width = 52,
                Height = 32,
                TextAlignment = TextAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                Margin = new Thickness(4, 0, 4, 0)
            };
            countTextBox.PreviewTextInput += CountTextBoxPreviewTextInput;
            countTextBox.LostFocus += (_, __) => SetPickCount(GetPickCount());
            controlPanel.Children.Add(countTextBox);

            var plusButton = CreateToolbarButton("+");
            plusButton.Click += (_, __) => SetPickCount(GetPickCount() + 1);
            controlPanel.Children.Add(plusButton);

            installedOnlyCheckBox = CreateHeaderCheckBox("Installed only");
            controlPanel.Children.Add(installedOnlyCheckBox);

            includeHiddenCheckBox = CreateHeaderCheckBox("Include hidden");
            controlPanel.Children.Add(includeHiddenCheckBox);
            header.Children.Add(controlPanel);

            DockPanel.SetDock(header, Dock.Top);
            root.Children.Add(header);

            statusTextBlock = new TextBlock
            {
                Text = "Choose how many games to draw, then deal the pack.",
                Foreground = new SolidColorBrush(Color.FromRgb(196, 202, 213)),
                FontSize = 13,
                Margin = new Thickness(20, 0, 20, 12)
            };
            DockPanel.SetDock(statusTextBlock, Dock.Top);
            root.Children.Add(statusTextBlock);

            var footer = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(18, 20, 25)),
                Padding = new Thickness(16, 12, 16, 14)
            };

            var actionPanel = new WrapPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var dealButton = CreatePrimaryButton("Deal");
            dealButton.Click += (_, __) => DealCards();
            actionPanel.Children.Add(dealButton);

            revealAllButton = CreatePrimaryButton("Reveal all");
            revealAllButton.IsEnabled = false;
            revealAllButton.Click += async (_, __) => await RevealAllCards();
            actionPanel.Children.Add(revealAllButton);

            filterToDealtButton = CreatePrimaryButton("Filter to dealt");
            filterToDealtButton.Width = 134;
            filterToDealtButton.IsEnabled = false;
            filterToDealtButton.Click += (_, __) => SetFilterToDealtGames();
            filterToDealtButton.ToolTip = "Filter Playnite to only the currently dealt games.";
            actionPanel.Children.Add(filterToDealtButton);

            footer.Child = actionPanel;
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            cardPanel = new WrapPanel
            {
                Margin = new Thickness(14),
                HorizontalAlignment = HorizontalAlignment.Center
            };

            var scroller = new ScrollViewer
            {
                Content = cardPanel,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            root.Children.Add(scroller);

            Content = root;
            statusTextBlock.Text = "Choose how many games to draw, then click Deal.";
        }

        private static Button CreateToolbarButton(string text)
        {
            return new Button
            {
                Content = text,
                Width = 32,
                Height = 32,
                FontSize = 18,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0),
                Padding = new Thickness(0)
            };
        }

        private static Button CreatePrimaryButton(string text)
        {
            return new Button
            {
                Content = text,
                Width = 118,
                Height = 34,
                HorizontalAlignment = HorizontalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(6, 4, 6, 4)
            };
        }

        private static CheckBox CreateHeaderCheckBox(string text)
        {
            return new CheckBox
            {
                Content = text,
                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(16, 4, 0, 4)
            };
        }

        private void CountTextBoxPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = e.Text.Any(character => !char.IsDigit(character));
        }

        private int GetPickCount()
        {
            if (!int.TryParse(countTextBox.Text, out var count))
            {
                count = 5;
            }

            return Math.Max(MinimumPickCount, Math.Min(MaximumPickCount, count));
        }

        private void SetPickCount(int count)
        {
            countTextBox.Text = Math.Max(MinimumPickCount, Math.Min(MaximumPickCount, count)).ToString();
        }

        private void DealCards()
        {
            SetPickCount(GetPickCount());
            cardPanel.Children.Clear();
            currentCardButtons.Clear();
            currentDealtGames.Clear();
            isRevealAllInProgress = false;
            UpdateActionButtons();

            var eligibleGames = GetEligibleGames();
            if (eligibleGames.Count == 0)
            {
                statusTextBlock.Text = "No games match the current filters.";
                return;
            }

            var requestedCount = Math.Min(GetPickCount(), eligibleGames.Count);
            var selectedGames = eligibleGames
                .OrderBy(_ => random.Next())
                .Take(requestedCount)
                .ToList();
            currentDealtGames.AddRange(selectedGames);

            for (var i = 0; i < selectedGames.Count; i++)
            {
                var card = CreateFaceDownCard(selectedGames[i]);
                currentCardButtons.Add(card);
                cardPanel.Children.Add(card);
                AnimateCardDeal(card, i);
            }

            statusTextBlock.Text = $"Dealt {selectedGames.Count} of {eligibleGames.Count} eligible games. Click each card to reveal it.";
            UpdateActionButtons();
        }

        private List<Game> GetEligibleGames()
        {
            var installedOnly = installedOnlyCheckBox.IsChecked == true;
            var includeHidden = includeHiddenCheckBox.IsChecked == true;

            return playniteApi.Database.Games
                .Where(game => includeHidden || !game.Hidden)
                .Where(game => !installedOnly || game.IsInstalled)
                .OrderBy(game => game.Name)
                .ToList();
        }

        private Button CreateFaceDownCard(Game game)
        {
            var scale = new ScaleTransform(1, 1);
            var translate = new TranslateTransform(0, -180);
            var transforms = new TransformGroup();
            transforms.Children.Add(scale);
            transforms.Children.Add(translate);

            var button = new Button
            {
                Width = 150,
                Height = 220,
                Margin = new Thickness(8),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Opacity = 0,
                RenderTransform = transforms,
                RenderTransformOrigin = new Point(0.5, 0.5),
                Tag = new CardState(game, scale, translate)
            };

            button.Content = CreateCardBack();
            button.Click += async (_, __) =>
            {
                if (button.Tag is CardState state && state.IsRevealed && !state.IsFlipping)
                {
                    OpenGameInPlaynite(state.Game);
                    return;
                }

                await RevealCard(button);
            };

            return button;
        }

        private UIElement CreateCardBack()
        {
            var border = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderBrush = new SolidColorBrush(Color.FromRgb(112, 120, 138)),
                BorderThickness = new Thickness(2),
                Background = new LinearGradientBrush(
                    Color.FromRgb(34, 39, 54),
                    Color.FromRgb(12, 14, 20),
                    45)
            };

            var mark = new TextBlock
            {
                Text = "?",
                Foreground = new SolidColorBrush(Color.FromRgb(245, 247, 255)),
                FontSize = 108,
                FontWeight = FontWeights.Black,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Effect = new DropShadowEffect
                {
                    Color = Color.FromRgb(55, 184, 255),
                    BlurRadius = 18,
                    ShadowDepth = 0,
                    Opacity = 0.75
                }
            };

            border.Child = mark;
            return border;
        }

        private void AnimateCardDeal(Button card, int index)
        {
            if (!(card.Tag is CardState state))
            {
                return;
            }

            var beginTime = TimeSpan.FromMilliseconds(index * 80);
            var duration = TimeSpan.FromMilliseconds(430);
            var bounce = new BounceEase
            {
                Bounces = 2,
                Bounciness = 2.8,
                EasingMode = EasingMode.EaseOut
            };

            var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160))
            {
                BeginTime = beginTime
            };
            card.BeginAnimation(OpacityProperty, fade);

            var slide = new DoubleAnimation(-180, 0, duration)
            {
                BeginTime = beginTime,
                EasingFunction = bounce
            };
            state.Translate.BeginAnimation(TranslateTransform.YProperty, slide);

            var scale = new DoubleAnimation(0.92, 1, duration)
            {
                BeginTime = beginTime,
                EasingFunction = new BackEase
                {
                    Amplitude = 0.25,
                    EasingMode = EasingMode.EaseOut
                }
            };
            state.Scale.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
            state.Scale.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
        }

        private async Task RevealAllCards()
        {
            isRevealAllInProgress = true;
            UpdateActionButtons();
            var revealTasks = new List<Task>();

            foreach (var card in currentCardButtons)
            {
                if (card.Tag is CardState state && !state.IsRevealed && !state.IsFlipping)
                {
                    revealTasks.Add(RevealCard(card));
                    await Task.Delay(110);
                }
            }

            await Task.WhenAll(revealTasks);
            isRevealAllInProgress = false;
            UpdateActionButtons();
        }

        private async Task RevealCard(Button card)
        {
            if (!(card.Tag is CardState state) || state.IsRevealed || state.IsFlipping)
            {
                return;
            }

            state.IsFlipping = true;
            card.IsEnabled = false;
            UpdateActionButtons();

            await AnimateFlipHalf(state.Scale, 1, 0);
            card.Content = CreateRevealedCard(state.Game);
            state.IsRevealed = true;
            await AnimateFlipHalf(state.Scale, 0, 1);

            card.ToolTip = "Click again to open this game in Playnite.";
            card.IsEnabled = true;
            state.IsFlipping = false;
            UpdateActionButtons();
        }

        private void UpdateActionButtons()
        {
            var hasCards = currentCardButtons.Count > 0;
            var hasUnrevealedCards = currentCardButtons.Any(button =>
                button.Tag is CardState state && !state.IsRevealed);
            var hasActiveFlip = currentCardButtons.Any(button =>
                button.Tag is CardState state && state.IsFlipping);
            var allCardsRevealed = hasCards && !hasUnrevealedCards && !hasActiveFlip;

            revealAllButton.IsEnabled = hasCards && hasUnrevealedCards && !isRevealAllInProgress;
            filterToDealtButton.IsEnabled = currentDealtGames.Count > 0 && allCardsRevealed;
        }

        private void OpenGameInPlaynite(Game game)
        {
            playniteApi.MainView.SwitchToLibraryView();
            playniteApi.MainView.SelectGame(game.Id);
            Window.GetWindow(this)?.Close();
        }

        private void SetFilterToDealtGames()
        {
            if (currentDealtGames.Count == 0)
            {
                return;
            }

            var tag = GetOrCreateDealtGamesTag();
            var tagId = tag.Id;
            var dealtIds = new HashSet<Guid>(currentDealtGames.Select(game => game.Id));
            var gamesToUpdate = new List<Game>();

            foreach (var game in playniteApi.Database.Games)
            {
                var hasTag = game.TagIds != null && game.TagIds.Contains(tagId);
                var shouldHaveTag = dealtIds.Contains(game.Id);

                if (hasTag && !shouldHaveTag)
                {
                    game.TagIds.Remove(tagId);
                    gamesToUpdate.Add(game);
                }
                else if (!hasTag && shouldHaveTag)
                {
                    if (game.TagIds == null)
                    {
                        game.TagIds = new List<Guid>();
                    }

                    game.TagIds.Add(tagId);
                    gamesToUpdate.Add(game);
                }
            }

            if (gamesToUpdate.Count > 0)
            {
                playniteApi.Database.Games.Update(gamesToUpdate);
            }

            var preset = new FilterPreset
            {
                Name = DealtGamesTagName,
                Settings = new FilterPresetSettings
                {
                    Tag = new IdItemFilterItemProperties(tagId)
                }
            };

            playniteApi.MainView.SwitchToLibraryView();
            playniteApi.MainView.ApplyFilterPreset(preset);
            playniteApi.MainView.SelectGames(currentDealtGames.Select(game => game.Id));
            Window.GetWindow(this)?.Close();
        }

        private Tag GetOrCreateDealtGamesTag()
        {
            var existingTag = playniteApi.Database.Tags
                .FirstOrDefault(tag => string.Equals(tag.Name, DealtGamesTagName, StringComparison.OrdinalIgnoreCase));

            if (existingTag != null)
            {
                return existingTag;
            }

            return playniteApi.Database.Tags.Add(DealtGamesTagName);
        }

        private static Task AnimateFlipHalf(ScaleTransform scale, double from, double to)
        {
            var completion = new TaskCompletionSource<bool>();
            var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(130))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            animation.Completed += (_, __) => completion.SetResult(true);
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
            return completion.Task;
        }

        private UIElement CreateRevealedCard(Game game)
        {
            var border = new Border
            {
                CornerRadius = new CornerRadius(8),
                BorderBrush = new SolidColorBrush(Color.FromRgb(215, 188, 96)),
                BorderThickness = new Thickness(2),
                Background = new SolidColorBrush(Color.FromRgb(245, 247, 250))
            };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var cover = LoadCover(game);
            if (cover != null)
            {
                grid.Children.Add(new Image
                {
                    Source = cover,
                    Stretch = Stretch.UniformToFill,
                    ClipToBounds = true
                });
            }
            else
            {
                grid.Children.Add(new Border
                {
                    Background = new SolidColorBrush(Color.FromRgb(48, 53, 63)),
                    Child = new TextBlock
                    {
                        Text = "No Cover",
                        Foreground = Brushes.White,
                        FontWeight = FontWeights.SemiBold,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                });
            }

            var titleBlock = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(236, 12, 14, 18)),
                Padding = new Thickness(8, 7, 8, 8),
                Child = new TextBlock
                {
                    Text = game.Name,
                    Foreground = Brushes.White,
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    MaxHeight = 52
                }
            };
            Grid.SetRow(titleBlock, 1);
            grid.Children.Add(titleBlock);

            border.Child = grid;
            return border;
        }

        private ImageSource LoadCover(Game game)
        {
            if (string.IsNullOrWhiteSpace(game.CoverImage))
            {
                return null;
            }

            try
            {
                var coverPath = ResolveGameImagePath(game.CoverImage);
                if (string.IsNullOrWhiteSpace(coverPath))
                {
                    return null;
                }

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(coverPath, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private string ResolveGameImagePath(string imageReference)
        {
            if (imageReference.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                imageReference.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return imageReference;
            }

            if (Path.IsPathRooted(imageReference))
            {
                return imageReference;
            }

            return playniteApi.Database.GetFullFilePath(imageReference);
        }

        private sealed class CardState
        {
            public CardState(Game game, ScaleTransform scale, TranslateTransform translate)
            {
                Game = game;
                Scale = scale;
                Translate = translate;
            }

            public Game Game { get; }

            public ScaleTransform Scale { get; }

            public TranslateTransform Translate { get; }

            public bool IsRevealed { get; set; }

            public bool IsFlipping { get; set; }
        }
    }
}
