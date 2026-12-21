using System;
using System.Linq;
using Alta.Console;

namespace ATTCustomMod.Server
{
    [Module("attbuild", "Named prefab houses")]
    [ServerOnly]
    [WithPermissionOnly("server_owner")]
    public static class HouseCommands
    {
        [Command("paste", "Paste a building: attbuild paste <player> <design> <name>; omit design for cottage")]
        public static string Paste(string player, string designAndName)
        {
            // ATT's last string parameter consumes the remaining console arguments.
            string[] words = (designAndName ?? "").Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 1) return HouseBuilder.Paste(player, "cottage", words[0]);
            if (words.Length == 2) return HouseBuilder.Paste(player, words[0], words[1]);
            return "Usage: attbuild paste <player> <design> <name>";
        }

        [Command("pasteboat", "Paste a boat using the regular building placement command")]
        public static string PasteBoat(string player, string designAndName) => Paste(player, designAndName);

        [Command("delete", "Delete a house by name")]
        public static string Delete(string name) => HouseBuilder.Delete(name);

        [Command("list", "List named houses and construction progress")]
        public static string List() => HouseBuilder.List();

        [Command("designs", "List all building designs by category")]
        public static string Designs() => string.Join("\n", BuildingBlueprints.Designs.GroupBy(design => design.Category)
            .Select(group => group.Key + ":\n" + string.Join("\n", group.Select(design =>
                $"  {design.Id}: {design.Description} ({design.ActivePieceCount} prefabs)"))));
    }
}
