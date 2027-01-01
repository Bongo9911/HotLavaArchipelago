using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.MessageLog.Parts;
using Archipelago.MultiClient.Net.Models;
using BepInEx;
using HotLavaArchipelagoPlugin.Archipelago.Data;
using HotLavaArchipelagoPlugin.Archipelago.Models.Items;
using HotLavaArchipelagoPlugin.Archipelago.Models.Locations;
using HotLavaArchipelagoPlugin.Archipelago.Models.Options;
using HotLavaArchipelagoPlugin.Enums;
using HotLavaArchipelagoPlugin.Extensions;
using HotLavaArchipelagoPlugin.Helpers;
using HotLavaArchipelagoPlugin.UI;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace HotLavaArchipelagoPlugin.Archipelago
{
    internal class Multiworld
    {
        private static Multiworld? _instance = null;

        public static Multiworld Instance
        {
            get
            {
                if (_instance == null)
                {
                    throw new NullReferenceException("Multiworld has not been initialized");
                }
                return _instance;
            }
        }
        /// <summary>
        /// Whether there is an active archipelago connection
        /// </summary>
        public static bool Connected
        {
            get
            {
                // Read once: the socket thread may clear _instance at any time
                Multiworld? instance = _instance;
                return instance != null && instance.ArchipelagoSession.Socket.Connected;
            }
        }

        public string PlayerName = "Unknown";

        internal ArchipelagoSession ArchipelagoSession;
        internal SlotData SlotData = new SlotData();

        private DeathLinkService? DeathLinkService = null;
        private Dictionary<long, ScoutedItemInfo> ScoutedItems = new Dictionary<long, ScoutedItemInfo>();

        private Queue<ScoutedItemInfo> QueuedAwardItems = new Queue<ScoutedItemInfo>();

        private int _deathCount = 0;

        public Multiworld(ArchipelagoSession archipelagoSession)
        {
            ArchipelagoSession = archipelagoSession;
        }

        public static async Task Connect(string message)
        {
            string host = Plugin.ConfigArchipelagoHost.Value;
            int port = Plugin.ConfigArchipelagoPort.Value;
            string playerName = Plugin.ConfigArchipelagoPlayerName.Value;
            string? password = Plugin.ConfigArchipelagoPassword.Value;

            string[] split = message.Trim().Split(" ");

            if (split.Length > 1)
            {
                //UIHelper.ShowPopup("Command format: /apconnect [<roomUrl>] [<playerName>] [<password>]");

                string roomUrl = split[1];

                if (!roomUrl.Contains("://"))
                {
                    roomUrl = "http://" + roomUrl;
                }

                Uri roomUri;
                try
                {
                    roomUri = new Uri(roomUrl);
                }
                catch (Exception)
                {
                    UIHelper.ShowPopup("Failed to parse provided URL for room");
                    return;
                }

                host = roomUri.Host;
                port = roomUri.Port;

                if (split.Length > 2)
                {
                    playerName = split[2];
                }

                password = split.Length > 3 ? split[3] : null;
            }

            string? error = await ConnectDirect(host, port, playerName, password);

            UIHelper.ShowPopup(error ?? "Successfully connected to Archipelago");
        }

        /// <summary>
        /// Connects to Archipelago using explicit connection details, bypassing chat-command parsing.
        /// Used by the in-game Mods menu.
        /// </summary>
        /// <returns>null on success, otherwise a message describing why the connection failed</returns>
        public static async Task<string?> ConnectDirect(string host, int port, string playerName, string? password)
        {
            // Drop any existing session so its socket and event handlers don't linger
            await Disconnect();

            Multiworld? multiworld = null;
            try
            {
                ArchipelagoSession archipelagoSession = ArchipelagoSessionFactory.CreateSession(host, port);

                multiworld = new Multiworld(archipelagoSession);

                string? error = await multiworld.ConnectAsync(playerName, password);

                if (error == null)
                {
                    _instance = multiworld;

                    ThreadingHelper.Instance.StartSyncInvoke(() =>
                    {
                        try
                        {
                            ModifierHelper.EquipArchipelagoModifier();
                        }
                        catch (Exception ex)
                        {
                            Plugin.Logger.LogError("Failed to equip the Archipelago modifier: " + ex.ToString());
                        }
                    });
                }

                return error;
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError("Error connecting to Archipelago: " + ex.ToString());

                // The socket may have opened before the failure; don't leave it running in the background
                if (multiworld != null && multiworld.ArchipelagoSession.Socket.Connected)
                {
                    try
                    {
                        await multiworld.ArchipelagoSession.Socket.DisconnectAsync();
                    }
                    catch (Exception disconnectEx)
                    {
                        Plugin.Logger.LogError("Error closing failed Archipelago connection: " + disconnectEx.ToString());
                    }
                }

                return "Failed to connect to Archipelago due to an unknown error";
            }
        }

        /// <summary>
        /// Disconnects from Archipelago, if currently connected. Used by the in-game Mods menu.
        /// </summary>
        public static async Task Disconnect()
        {
            if (_instance == null)
            {
                return;
            }

            try
            {
                await _instance.ArchipelagoSession.Socket.DisconnectAsync();
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError("Error disconnecting from Archipelago: " + ex.ToString());
            }
            finally
            {
                _instance = null;
            }
        }

        /// <returns>null on success, otherwise a message describing why the login failed</returns>
        private async Task<string?> ConnectAsync(string playerName, string? password)
        {
            PlayerName = playerName;

            ArchipelagoSession.MessageLog.OnMessageReceived += OnMessageReceived;
            ArchipelagoSession.Items.ItemReceived += OnItemReceived;
            ArchipelagoSession.Locations.CheckedLocationsUpdated += OnLocationsChecked;
            ArchipelagoSession.Socket.SocketClosed += OnSocketClosed;

            await ArchipelagoSession.ConnectAsync();

            Plugin.Logger.LogInfo("Connected to Archipelago");

            //https://github.com/ArchipelagoMW/Archipelago/blob/main/docs/network%20protocol.md
            const string gameName = "Hot Lava";
            const ItemsHandlingFlags itemsHandlingFlags = ItemsHandlingFlags.AllItems;
            Version minArchipelagoVersion = new Version(0, 6, 5);
            //string[] tags = ["DeathLink"];
            string[] tags = [];
            const string? uuid = null;
            const bool requestSlotData = true;

            LoginResult loginResult = await ArchipelagoSession.LoginAsync(
                gameName, // Name of the game implemented by this client, SHOULD match what is used in the world implementation
                PlayerName, // Name of the slot to connect as (a.k.a player name)
                itemsHandlingFlags,
                minArchipelagoVersion, // Minimum Archipelago API specification version which this client can successfuly interface with
                tags,
                uuid, // Unique identifier for this player/client, if null randomly generated
                password, // Password that was set when the room was created
                requestSlotData // If the LoginResult should contain the slot data
            );

            if (loginResult is LoginFailure loginFailure)
            {
                string errors = "";

                foreach (string error in loginFailure.Errors)
                {
                    errors += "\r\n" + error;
                }

                if (string.IsNullOrEmpty(errors))
                {
                    errors = "\r\n" + "An unknown error";
                }

                await ArchipelagoSession.Socket.DisconnectAsync();
                return "Failed to login to Archipelago due to:" + errors;
            }

            await InitializeAsync();

            Plugin.Logger.LogInfo("Successfully logged in to Archipelago");
            Plugin.Logger.LogInfo("Archipelago Seed: " + ArchipelagoSession.RoomState.Seed);
            return null;
        }

        private void OnSocketClosed(string reason)
        {
            Plugin.Logger.LogInfo("Archipelago connection closed: " + reason);

            // Only clear the active instance if it is this one (an older session closing shouldn't clear a newer one)
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private async Task InitializeAsync()
        {
            SlotData = await ArchipelagoSession.DataStorage.GetSlotDataAsync<SlotData>();

            if (SlotData.DeathLink == DeathLinkOption.Enabled)
            {
                await InitializeDeathLink();
            }
            await ScoutAllLocations();

            Plugin.Logger.LogInfo("Data: " + JsonConvert.SerializeObject(SlotData));
        }

        private async Task InitializeDeathLink()
        {
            DeathLinkService = ArchipelagoSession.CreateDeathLinkService();
            DeathLinkService.EnableDeathLink();
            DeathLinkService.OnDeathLinkReceived += OnDeathLinkReceived;
        }

        private async Task ScoutAllLocations()
        {
            ScoutedItems = await ArchipelagoSession.Locations
                .ScoutLocationsAsync(HintCreationPolicy.None, Locations.AllLocations.Keys.ToArray());
        }

        private void OnDeathLinkReceived(DeathLink deathLink)
        {
            try
            {
                Plugin.Logger.LogInfo("Received death: " + deathLink.Cause);
                ThreadingHelper.Instance.StartSyncInvoke(() =>
                {
                    HotLavaPlayerHelper.KillLocalPlayer();
                    if (!string.IsNullOrEmpty(deathLink.Cause))
                    {
                        UIHelper.SendNotificationMessage(deathLink.Cause);
                    }
                    else if (!string.IsNullOrEmpty(deathLink.Source))
                    {
                        UIHelper.SendNotificationMessage(deathLink.Source + " died");
                    }
                    else
                    {
                        UIHelper.SendNotificationMessage("Someone died");
                    }
                });
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogError("Failed to kill local player for death link: " + ex.ToString());
            }
        }

        private void OnLocationsChecked(ReadOnlyCollection<long> newCheckedLocations)
        {
            foreach (long locationId in newCheckedLocations)
            {
                Location? location = Locations.GetLocation(locationId);
                if (location != null)
                {
                    //TODO: This may crash the game if called when not in profile, need to add preventative measures
                    ThreadingHelper.Instance.StartSyncInvoke(() =>
                    {
                        location.CheckLocation();
                        CheckGoalCompleted();
                    });
                }
            }
        }

        private void OnItemReceived(ReceivedItemsHelper helper)
        {
            ItemInfo receivedItem = helper.DequeueItem();

            Plugin.Logger.LogInfo("Received Item: " + receivedItem.ItemName);

            string message = "Received <color=";

            if (receivedItem.Flags.HasFlag(ItemFlags.Advancement))
            {
                message += Color.Plum.ToHexColorCode();
            }
            else if (receivedItem.Flags.HasFlag(ItemFlags.NeverExclude))
            {
                message += Color.SlateBlue.ToHexColorCode();
            }
            else if (receivedItem.Flags.HasFlag(ItemFlags.Trap))
            {
                message += Color.Salmon.ToHexColorCode();
            }
            else
            {
                message += Color.Cyan.ToHexColorCode();
            }

            message += ">" + receivedItem.ItemDisplayName + "</color> from <color=";

            if (receivedItem.Player.Slot == ArchipelagoSession.Players.ActivePlayer.Slot)
            {
                message += Color.Magenta.ToHexColorCode();
            }
            else
            {
                message += Color.Yellow.ToHexColorCode();
            }

            message += ">" + receivedItem.Player.Name + "</color> (<color=" + Color.Green.ToHexColorCode() + ">" + receivedItem.LocationDisplayName + "</color>)";

            UIHelper.SendNotificationMessage(message);

            Item? item = Items.GetItem(receivedItem.ItemId);

            if (item != null)
            {
                ThreadingHelper.Instance.StartSyncInvoke(() =>
                {
                    try
                    {
                        item.GrantItem();
                    }
                    catch (Exception ex)
                    {
                        Plugin.Logger.LogError("Failed to grant item: " + item.Name + ": " + ex.ToString());
                    }
                });
            }
        }

        /// <summary>
        /// Called when a message is received from the Archipelago Server
        /// https://archipelagomw.github.io/Archipelago.MultiClient.Net/docs/helpers/events.html#messageloghelper
        /// </summary>
        /// <param name="logMessage">The message received from the server</param>
        public void OnMessageReceived(LogMessage logMessage)
        {
            string message = string.Empty;

            foreach (MessagePart messagePart in logMessage.Parts)
            {
                if (messagePart.PaletteColor != null)
                {
                    message += "<color=" + messagePart.Color.ToHexColorCode() + ">";
                }

                message += messagePart.Text;

                if (messagePart.PaletteColor != null)
                {
                    message += "</color>";
                }
            }

            Plugin.Logger.LogInfo("Message received: " + logMessage.ToString());
            Plugin.Logger.LogInfo("Message formatted: " + message);

            UIHelper.SendChatMessage(message);
        }

        public void SendLocationCheck(long locationId)
        {
            ArchipelagoSession.Locations.CompleteLocationChecks(locationId);
            CheckGoalCompleted();
        }

        /// <summary>
        /// Checks if the player has collected all "Complete the Course" stars
        /// </summary>
        public void CheckGoalCompleted()
        {
            bool shouldRelease = Locations.AllLocations
                .Values
                .Where(l => l is StarLocation)
                .Select(l => (StarLocation)l)
                .Where(l => StarLocationCountsForGoal(l))
                .All(l => ArchipelagoSession.Locations.AllLocationsChecked.Contains(l.LocationID));

            if (shouldRelease)
            {
                ArchipelagoSession.SetGoalAchieved();
            }
        }

        private bool StarLocationCountsForGoal(StarLocation location)
        {
            if (location.Course.World.Name != SlotData.GoalWorld) return false;

            //Filter out disabled location checks
            if (!ArchipelagoSession.Locations.AllLocations.Contains(location.LocationID)) return false;

            if (location.StarType == StarType.CourseComplete) return true;

            if (location.StarType == StarType.TrialComplete && location.Course.CourseType != CourseType.AllCourseMarathon) return true;

            return false;
        }

        public void SendDeath(string deathReason)
        {
            if (DeathLinkService == null) return;

            _deathCount++;

            if (SlotData.DeathLinkAmnesty > 1)
            {
                try
                {
                    DeathCounterPanel.Show(_deathCount, SlotData.DeathLinkAmnesty);
                }
                catch (Exception ex)
                {
                    Plugin.Logger.LogError("Failed to show death counter: " + ex.ToString());
                }
            }

            if (_deathCount >= SlotData.DeathLinkAmnesty)
            {
                DeathLinkService.SendDeathLink(new DeathLink(PlayerName, deathReason));
                _deathCount = 0;
            }
        }

        /// <summary>
        /// Gets the scouted item info for the specified location
        /// </summary>
        /// <param name="locationId">The ID of the location</param>
        /// <returns>The item info</returns>
        public ScoutedItemInfo? GetItemForLocation(long locationId)
        {
            return ScoutedItems.GetValueOrDefault(locationId);
        }

        public void QueueAwardItem(ScoutedItemInfo scoutedItemInfo)
        {
            if (!QueuedAwardItems.Contains(scoutedItemInfo))
            {
                QueuedAwardItems.Enqueue(scoutedItemInfo);
            }
        }

        public ScoutedItemInfo? PopAwardsQueue()
        {
            if (QueuedAwardItems.TryDequeue(out ScoutedItemInfo dequeuedItem))
                return dequeuedItem;
            else
                return null;
        }

        /// <summary>
        /// Checks whether the player has received the requested item
        /// </summary>
        /// <param name="itemId">The ID of the item</param>
        /// <returns></returns>
        public static bool HasReceivedItem(long itemId)
        {
            return Instance.ArchipelagoSession.Items.AllItemsReceived.Any(m => m.ItemId == itemId);
        }

        /// <summary>
        /// Checks whether the player has received the requested item
        /// </summary>
        /// <param name="item">The item</param>
        /// <returns></returns>
        public static bool HasReceivedItem(Item item)
        {
            return HasReceivedItem(item.Id);
        }

        /// <summary>
        /// Checks whether the player has checked a location
        /// </summary>
        /// <param name="location">The location</param>
        /// <returns></returns>
        public static bool HasCheckedLocation(Location location)
        {
            return Instance.ArchipelagoSession.Locations.AllLocationsChecked.Contains(location.LocationID);
        }

        public static SlotData GetSlotData()
        {
            return Instance.SlotData;
        }
    }
}
