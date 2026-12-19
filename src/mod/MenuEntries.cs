namespace MenuFramework
{
    /// <summary>
    /// The ids of the menu entries that aren't from mods, for <see cref="Menus.SetPriority"/> and <see cref="Menus.Hide"/>.
    /// </summary>
    public static class MenuEntries
    {
        /// <summary>The game's "Resume", at 10. Hidden, because the Esc key and Back do the same.</summary>
        public const string Resume = "game.resume";

        /// <summary>The game's "Invite friends", at 20. While you host, it's greyed out when the game greys it out, once the first mission has started.</summary>
        public const string InviteFriends = "game.invite_friends";

        /// <summary>The game's "Settings", at 60.</summary>
        public const string Settings = "game.settings";

        /// <summary>The framework's "Mod List", at 70.</summary>
        public const string ModList = "zacharyacoon.menuframework.mod_list";

        /// <summary>The game's "Quit", at 80.</summary>
        public const string Quit = "game.quit";

        /// <summary>A button that another mod put in the game's Esc menu by itself: this and then the button's text. At <see cref="Menus.DefaultPriority"/>.</summary>
        public const string OtherButton = "game.button.";
    }
}
