using System;
using System.Collections.Generic;
using System.Windows;
using Playnite.SDK;
using Playnite.SDK.Plugins;

namespace MultiRandomGameSelector
{
    public class MultiRandomGameSelectorPlugin : GenericPlugin
    {
        private readonly ILogger logger;

        public override Guid Id { get; } = Guid.Parse("52c9d679-2f65-4b34-9577-22a59fb4dd91");

        public MultiRandomGameSelectorPlugin(IPlayniteAPI api) : base(api)
        {
            logger = LogManager.GetLogger();
        }

        public override IEnumerable<MainMenuItem> GetMainMenuItems(GetMainMenuItemsArgs args)
        {
            yield return new MainMenuItem
            {
                Description = "Open Random Game Booster...",
                MenuSection = "@Multi Random Game Selector",
                Action = _ => OpenBoosterWindow()
            };
        }

        private void OpenBoosterWindow()
        {
            try
            {
                var window = PlayniteApi.Dialogs.CreateWindow(new WindowCreationOptions
                {
                    ShowCloseButton = true,
                    ShowMaximizeButton = true,
                    ShowMinimizeButton = false
                });

                window.Title = "Random Game Booster";
                window.Width = 980;
                window.Height = 720;
                window.MinWidth = 560;
                window.MinHeight = 420;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                window.Owner = PlayniteApi.Dialogs.GetCurrentAppWindow();
                window.Content = new BoosterPackControl(PlayniteApi);
                window.ShowDialog();
            }
            catch (Exception ex)
            {
                logger.Error($"Failed to open Random Game Booster: {ex}");
                PlayniteApi.Dialogs.ShowMessage(
                    "Random Game Booster could not be opened. Check Playnite's extension log for details.",
                    "Random Game Booster",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
