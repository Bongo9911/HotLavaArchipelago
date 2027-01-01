using HotLavaArchipelagoPlugin.GameData;
using Newtonsoft.Json;
using System.Collections.Generic;

namespace HotLavaArchipelagoPlugin.Archipelago.Models.Options
{
    internal class SlotData
    {
        [JsonProperty("enabled_worlds")]
        public IEnumerable<string> EnabledWorlds { get; set; } = [];
        [JsonProperty("start_world")]
        public string StartWorld { get; set; } = Worlds.GymClass.Name;
        [JsonProperty("goal_world")]
        public string GoalWorld { get; set; } = Worlds.MasterClass.Name;
        [JsonProperty("death_link")]
        public DeathLinkOption DeathLink { get; set; } = 0;
        /// <summary>
        /// Number of deaths it takes to send a DeathLink
        /// </summary>
        [JsonProperty("death_link_amnesty")]
        public int DeathLinkAmnesty { get; set; } = 5;
    }
}
