using ClickerClass.Items.Accessories;
using ClickerClass.Items.Weapons.Clickers;
using ClickerClass.Prefixes.ClickerPrefixes;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using ClickerClass.Utilities;
using System.Linq;

namespace ClickerClass
{
	public class ClickerWorld : ModSystem
	{
		private static int[] goodClickerWeaponPrefixes;

		public override void OnModLoad()
		{
			goodClickerWeaponPrefixes = new[]
			{
				ModContent.PrefixType<Elite>(),
				ModContent.PrefixType<Pro>(),
			};

			//Celebrationmk10 support
			On_WorldGen.GiveItemGoodPrefixes += On_WorldGenOnGiveItemGoodPrefixes;
		}

		private static void On_WorldGenOnGiveItemGoodPrefixes(On_WorldGen.orig_GiveItemGoodPrefixes orig, Item item)
		{
			orig(item);

			if (ClickerPrefix.DoConditionsApply(item))
			{
				PrefixItemFromOptions(item, goodClickerWeaponPrefixes);
			}
		}

		//Copied from vanilla
		private static void PrefixItemFromOptions(Item item, IEnumerable<int> options)
		{
			int prefix = item.prefix;
			if (!item.Prefix(-3))
			{
				return;
			}

			List<int> list = new List<int>(options);
			while (list.Count > 0)
			{
				int index = WorldGen.genRand.Next(list.Count);
				int num = list[index];
				item.Prefix(num);
				if (item.prefix == num)
				{
					return;
				}

				list.RemoveAt(index);
			}

			item.Prefix(prefix);
		}

		public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
		{
			//Biome Chest
			int genIndex = tasks.FindIndex(genpass => genpass.Name.Equals("Dungeon"));
			int indexToInsert = genIndex + 1;
			if (genIndex != -1)
			{
				tasks.Insert(indexToInsert, new PassLegacy($"Clicker Class: Biome Chests", GenerateBiomeChests));
			}
			
			genIndex = tasks.FindIndex(genpass => genpass.Name.Equals("Micro Biomes"));
			indexToInsert = genIndex + 1;
			if (genIndex != -1)
			{
				// Extra Chest Loot
				tasks.Insert(indexToInsert, new PassLegacy("Clicker Class: Extra Loot", GenerateExtraLoot));
			}
		}
		
		#region Chest Generation
		private static void GenerateBiomeChests(GenerationProgress progress, GameConfiguration configuration)
		{
			// Get dungeon size
			int MinX = GenVars.dMinX + 25;
			int MaxX = GenVars.dMaxX - 25;
			int MaxY = GenVars.dMaxY - 25;
			int[] ChestTypes = new int[] { ModContent.TileType<Tiles.DungeonChest>() };
			int[] ItemTypes = new int[] { ModContent.ItemType<MouseClicker>() };

			//progress.Message = $"{ClickerClass.mod.DisplayName}: " + BiomeChestsText.ToString();

			int rounds = 1;

			for (int i = 0; i < ChestTypes.Length * rounds; i++)
			{
				Chest chest = null;
				int attempts = 0;
				while (chest == null && attempts < 1000)
				{
					attempts++;
					int x = WorldGen.genRand.Next(MinX, MaxX);
					int y = WorldGen.genRand.Next((int)Main.worldSurface, MaxY);
					if (Main.wallDungeon[Main.tile[x, y].WallType] && !Main.tile[x, y].HasTile)
					{
						chest = AddChestWithDefaultLoot(x, y, (ushort)ChestTypes[i % ChestTypes.Length], 1, 2);
					}
				}
				if (chest != null)
				{
					chest.item[0].SetDefaults(ItemTypes[i % ChestTypes.Length]);
					chest.item[0].Prefix(-1);
				}
			}
		}
		
		public static Chest AddChestWithDefaultLoot(int i, int j, ushort type = TileID.Containers, uint emptySlots = 1, int Style = 0, bool notNearOtherChests = false)
		{
			//TODO 1.4 revisit for new chests (i.e. dead mans, see clicker class)
			Chest chest = null;
			while (j < Main.maxTilesY - 210)
			{
				if (!WorldGen.SolidTile(i, j))
				{
					j++;
					continue;
				}
				int chestIndex = WorldGen.PlaceChest(i - 1, j - 1, type, notNearOtherChests, Style);
				if (chestIndex < 0)
				{
					break;
				}

				chest = Main.chest[chestIndex];
				uint itemIndex = emptySlots;
				while (itemIndex == emptySlots)
				{
					Mod mod = ClickerClass.mod;
					bool AquaticChest = type == ModContent.TileType<Tiles.DungeonChest>();
					bool DesertChest = type == ModContent.TileType<Tiles.DungeonChest>();
					bool UnderworldChest = type == ModContent.TileType<Tiles.DungeonChest>();
					bool ScarletChest = type == ModContent.TileType<Tiles.DungeonChest>();
					bool VanillaChest = type == TileID.Containers;

					if (VanillaChest && j < Main.rockLayer) // default vanilla surface - cavern loot. Nothing changed here.
					{
						if (WorldGen.genRand.NextBool(3))
						{
							chest.item[itemIndex++].SetDefaults(ItemID.Bomb, WorldGen.genRand.Next(10, 20));
						}

						if (WorldGen.genRand.NextBool(5))
						{
							chest.item[itemIndex++].SetDefaults(ItemID.AngelStatue);
						}

						if (WorldGen.genRand.NextBool(3))
						{
							chest.item[itemIndex++].SetDefaults(ItemID.Rope, WorldGen.genRand.Next(50, 101));
						}

						if (WorldGen.genRand.NextBool())
						{
							chest.item[itemIndex++].SetDefaults(WorldGen.genRand.NextBool() ? GenVars.ironBar : GenVars.silverBar, WorldGen.genRand.Next(5, 15));
						}

						if (WorldGen.genRand.NextBool())
						{
							chest.item[itemIndex++].SetDefaults(WorldGen.genRand.NextBool() ? ItemID.WoodenArrow : ItemID.Shuriken, WorldGen.genRand.Next(25, 50));
						}

						if (WorldGen.genRand.NextBool())
						{
							chest.item[itemIndex++].SetDefaults(ItemID.LesserHealingPotion, WorldGen.genRand.Next(3, 6));
						}

						if (!WorldGen.genRand.NextBool(3))
						{
							int[] items = new int[] {
								ItemID.RegenerationPotion, ItemID.ShinePotion, ItemID.NightOwlPotion,
								ItemID.SwiftnessPotion, ItemID.ArcheryPotion, ItemID.GillsPotion,
								ItemID.HunterPotion, ItemID.MiningPotion, ItemID.TrapsightPotion
							};
							chest.item[itemIndex++].SetDefaults(WorldGen.genRand.Next(items), WorldGen.genRand.Next(1, 3));
						}
						if (!WorldGen.genRand.NextBool(3))
						{
							chest.item[itemIndex++].SetDefaults(ItemID.RecallPotion, WorldGen.genRand.Next(1, 3));
						}

						if (WorldGen.genRand.NextBool())
						{
							chest.item[itemIndex++].SetDefaults(ItemID.Torch, WorldGen.genRand.Next(10, 21));
						}

						if (WorldGen.genRand.NextBool())
						{
							chest.item[itemIndex++].SetDefaults(ItemID.SilverCoin, WorldGen.genRand.Next(50, 90));
						}

						continue;
					}
					// default cavern - underworld top loot + our loot					
					int cItem;
					bool HellChest = j > Main.maxTilesY - 205;
					if ((VanillaChest && !HellChest || ScarletChest) && WorldGen.genRand.NextBool(5))
					{
						cItem = ItemID.SuspiciousLookingEye;
						chest.item[itemIndex++].SetDefaults(cItem);
					}
					if (WorldGen.genRand.NextBool(3))
					{
						chest.item[itemIndex++].SetDefaults(ItemID.Dynamite);
					}

					if (!ScarletChest && !HellChest && WorldGen.genRand.NextBool(4))
					{
						chest.item[itemIndex++].SetDefaults(ItemID.JestersArrow, WorldGen.genRand.Next(25, 51));
					}

					if (WorldGen.genRand.NextBool())
					{
						cItem = WorldGen.genRand.NextBool() ? GenVars.goldBar : GenVars.silverBar;
						int addAmount = 0;
						
						chest.item[itemIndex++].SetDefaults(cItem, WorldGen.genRand.Next(3 + addAmount, 11 + addAmount * 2));
					}
					if (WorldGen.genRand.NextBool())
					{
						cItem = ItemID.FlamingArrow;
						int addAmount = 0;
						
						chest.item[itemIndex++].SetDefaults(cItem, WorldGen.genRand.Next(25 + addAmount, 51 + addAmount * 2));
					}
					if (!HellChest && WorldGen.genRand.NextBool())
					{
						chest.item[itemIndex++].SetDefaults(ItemID.HealingPotion, WorldGen.genRand.Next(3, 6));
					}
					if (!WorldGen.genRand.NextBool(HellChest ? 4 : 3))
					{
						int[] items = new int[] {
							ItemID.SpelunkerPotion, ItemID.FeatherfallPotion, ItemID.NightOwlPotion,
							ItemID.WaterWalkingPotion, ItemID.ArcheryPotion, ItemID.GravitationPotion
						};
						
						chest.item[itemIndex++].SetDefaults(WorldGen.genRand.Next(items), WorldGen.genRand.Next(1, 3));
					}
					if (WorldGen.genRand.NextBool(3) ^ HellChest)
					{
						int[] items = new int[] {
							ItemID.ThornsPotion, ItemID.WaterWalkingPotion, ItemID.InvisibilityPotion,
							ItemID.HunterPotion, ItemID.TeleportationPotion, ItemID.TrapsightPotion, ItemID.TrapsightPotion // yes, dangersense potions have double the chance as other potions in vanilla for some reason
						};
						
						chest.item[itemIndex++].SetDefaults(WorldGen.genRand.Next(items), WorldGen.genRand.Next(1, 3));
					}
					if (WorldGen.genRand.NextBool(HellChest ? 3 : 2))
					{
						cItem = ItemID.RecallPotion;
						int addAmount = 0;
						
						chest.item[itemIndex++].SetDefaults(cItem, WorldGen.genRand.Next(1, 3) * addAmount);
					}
					if (WorldGen.genRand.NextBool())
					{
						cItem = WorldGen.genRand.NextBool() ? ItemID.Torch : ItemID.Glowstick;

						chest.item[itemIndex++].SetDefaults(cItem, WorldGen.genRand.Next(15, 30));
					}
					if (WorldGen.genRand.NextBool())
					{
						int addAmount = ScarletChest ? 3 : HellChest ? 2 : 1;
						chest.item[itemIndex++].SetDefaults(ItemID.GoldCoin, WorldGen.genRand.Next(1, 3) * addAmount);
					}
				}
			}
			return chest;
		}
		#endregion

		private void GenerateExtraLoot(GenerationProgress progress, GameConfiguration configuration)
		{
			progress.Message = "Clicker Class: Generating Extra Loot";

			HashSet<ChestStyle> chestStyles = new HashSet<ChestStyle>
			{
				ChestStyle.Wooden, ChestStyle.Gold, ChestStyle.LockedGold, ChestStyle.RichMahogany,
				ChestStyle.Ivy, ChestStyle.LivingWood, ChestStyle.WebCovered, ChestStyle.Water,
				ChestStyle.Mushroom, ChestStyle.Granite, ChestStyle.Marble, ChestStyle.Lihzahrd,
				ChestStyle.LockedShadow, ChestStyle.Skyware, ChestStyle.Ice, ChestStyle.DeadMans
			};

			Dictionary<ChestStyle, List<Chest>> chestLists = new Dictionary<ChestStyle, List<Chest>>();

			for (int chestIndex = 0; chestIndex < Main.maxChests; chestIndex++)
			{
				Chest chest = Main.chest[chestIndex];
				if (chest == null || !WorldGen.InWorld(chest.x, chest.y, 42)) // don't include chests generated outside the playable area of the map
				{
					continue;
				}

				Tile tile = Main.tile[chest.x, chest.y];
				if (chest.item == null || (tile.TileType != TileID.Containers && tile.TileType != TileID.Containers2))
				{
					continue;
				}

				int styleNum = tile.TileFrameX / 36;
				if (tile.TileType == TileID.Containers2)
				{
					styleNum += (int)ChestStyle.Containers2Offset;
				}

				ChestStyle style = (ChestStyle)styleNum;
				if (chestStyles.Contains(style))
				{
					if (style == ChestStyle.LockedGold && !Main.wallDungeon[tile.WallType]) // not actually a dungeon chest, maybe some mod added this
					{
						continue;
					}

					if (style == ChestStyle.Wooden && Main.wallDungeon[tile.WallType]) // wooden chests generated inside the dungeon always have golden keys
					{
						continue;
					}

					style = GetMainChestStyleForLoot(style);

					if (!chestLists.ContainsKey(style))
					{
						chestLists[style] = new List<Chest>();
						ChestsWithNewItems[style] = new();
					}

					chestLists[style].Add(chest);
				}
			}

			if (chestLists.ContainsKey(ChestStyle.Gold))
			{
				ReplaceRareItemsInChests(chestLists[ChestStyle.Gold], new int[] { ModContent.ItemType<EnchantedLED>() }, extraItemCountFillPercent: 0.4f);

				var pyramidChests = new List<Chest>();
				foreach (var chest in chestLists[ChestStyle.Gold])
				{
					if (Main.tile[chest.x, chest.y].WallType == WallID.SandstoneBrick)
					{
						pyramidChests.Add(chest);
					}
				}

				if (pyramidChests.Count > 0)
				{
					ReplaceRareItemsInChests(pyramidChests, new int[] { ModContent.ItemType<PharaohsClicker>() });
				}
			}

			if (chestLists.ContainsKey(ChestStyle.DeadMans))
			{
				ReplaceRareItemsInChests(chestLists[ChestStyle.DeadMans], new int[] { ModContent.ItemType<FaultyClicker>() });
			}

			if (chestLists.ContainsKey(ChestStyle.Skyware))
			{
				ReplaceRareItemsInChests(chestLists[ChestStyle.Skyware], new int[] { ModContent.ItemType<StarryClicker>() });
			}

			if (chestLists.ContainsKey(ChestStyle.Ice))
			{
				ReplaceRareItemsInChests(chestLists[ChestStyle.Ice], new int[] { ModContent.ItemType<IcePack>() });
			}

			if (chestLists.ContainsKey(ChestStyle.Mushroom))
			{
				ReplaceRareItemsInChests(chestLists[ChestStyle.Mushroom], new int[] { ModContent.ItemType<MyceliumClicker>() });
			}

			if (chestLists.ContainsKey(ChestStyle.LockedGold))
			{
				ReplaceRareItemsInChests(chestLists[ChestStyle.LockedGold], new int[] { ModContent.ItemType<SlickClicker>() });
			}

			if (chestLists.ContainsKey(ChestStyle.LockedShadow))
			{
				ReplaceRareItemsInChests(chestLists[ChestStyle.LockedShadow], new int[] { ModContent.ItemType<UmbralClicker>() });
			}

			if (ChestDebugging)
			{
				//report rates
				ChestLogging("####### RARE ITEM REPORT (some chest entries will be empty since not all chest types are populated)");
				foreach (var pair in ChestsWithNewItems)
				{
					int total = chestLists[pair.Key].Count;
					int news = pair.Value.Count;
					ChestLogging($"{pair.Key}: {news}/{total}");
				}

				ChestsWithNewItems.Clear();
			}
		}

		public static Dictionary<ChestStyle, HashSet<Chest>> ChestsWithNewItems = new Dictionary<ChestStyle, HashSet<Chest>>();

		/// <summary>
		/// Set to true to get some basic logging for chest loot placement and statistics
		/// </summary>
		private static bool ChestDebugging => false;

		private static void ChestLogging(string message)
		{
			if (ChestDebugging)
			{
				ClickerClass.mod.Logger.Info(message);
			}
		}

		// Only places in empty slots. Places items at the end
		public static void AddItemToChests(IList<Chest> chestList, int newItem, float chance, int min = 1, int max = 1, bool oneGuaranteed = false, Func<Chest, bool> chestCondition = null)
		{
			if (oneGuaranteed)
			{
				// Place a guaranteed item into a single random chest
				// Recursion resistant as parameter is set to false
				AddItemToChests(new List<Chest> { WorldGen.genRand.Next(chestList) }, newItem, 1f, min, max, false, chestCondition);
			}

			List<Chest> availableChests = new List<Chest>(); // A list of chests we can place our items into
			foreach (Chest chest in chestList)
			{
				// Only add chests that either don't have special conditions, or the conditions match
				if (chestCondition == null || chestCondition.Invoke(chest))
				{
					availableChests.Add(chest);
				}
			}

			for (int i = 0; i < availableChests.Count; i++)
			{
				Chest chest = availableChests[i];
				for (int k = 0; k < chest.item.Length; k++)
				{
					Item item = chest.item[k];
					if (item == null || !item.IsAir || WorldGen.genRand.NextFloat() > chance)
					{
						continue;
					}

					int stack = 1;
					int maxExclusive = max + 1;
					if (min > 0 && maxExclusive > min)
					{
						stack = max > min ? WorldGen.genRand.Next(min, maxExclusive) : min;
					}
					item.SetDefaults(newItem);
					item.stack = stack;
					item.Prefix(-1);
					return;
				}
			}
		}

		//TODO 1.4.5 rename method, it no longer replaces, just shifts everything up a slot to insert the items in the given slot
		public static void ReplaceRareItemsInChests(IList<Chest> chestList, IList<int> itemsToPlaceInChests, Func<Chest, bool> chestCondition = null, float extraItemCountFillPercent = 0.25f, Func<int, IList<Chest>> generateChestFunc = null)
		{
			//All chests in chestList are of the same style so just accessing first is fine
			Tile dummyTile = Main.tile[chestList[0].x, chestList[0].y];
			int styleNum = dummyTile.TileFrameX / 36;
			if (dummyTile.TileType == TileID.Containers2)
			{
				styleNum += (int)ChestStyle.Containers2Offset;
			}
			ChestStyle style = GetMainChestStyleForLoot((ChestStyle)styleNum);
			string methodCall = $"{nameof(ReplaceRareItemsInChests)} for {style}";

			ChestLogging($"{methodCall} #######");
			ChestLogging($"{methodCall}, placing items: {string.Join(", ", itemsToPlaceInChests.Select(Lang.GetItemNameValue))}");

			List<Chest> availableChests = new List<Chest>(); // A list of chests we can place our items into
			foreach (Chest chest in chestList)
			{
				// Only add chests that either don't have special conditions, or the conditions match
				if (chestCondition == null || chestCondition.Invoke(chest))
				{
					availableChests.Add(chest);
				}
			}

			int itemCount = itemsToPlaceInChests.Count;
			int itemChoice = 0;
			int slot = 0;
			int itemsInChestsCount = availableChests.Count;

			if (availableChests.Count < itemCount) // If we got bad luck and didn't get enough chests to place our items into
			{
				int neededChests = itemCount - availableChests.Count;
				if (generateChestFunc != null) // we see if we provided a method to generate more chests
				{
					// if we did, we just generate enough to add our items
					IList<Chest> chests = generateChestFunc(neededChests);
					foreach (Chest chest in chests)
					{
						// Only add chests that either don't have special conditions or the conditions match
						if (chestCondition == null || chestCondition.Invoke(chest))
						{
							availableChests.Add(chest); // then we add the chests to our list
							chestList.Add(chest); // and also add them to the list provided as a parameter
						}
					}
				}
			}

			while (availableChests.Count > 0) // now we generate our items
			{
				int index = WorldGen.genRand.Next(availableChests.Count);
				Chest chest = availableChests[index]; // we chose a random chest on the list

				// we check if we already added at least one of each item we wanted to add
				// if all items added atleast once, then add new items in extraItemCountFillPercent of all remaining chests
				int extraItemCount = Math.Max(0, itemsInChestsCount - itemCount);
				extraItemCount = (int)(extraItemCount * extraItemCountFillPercent);
				if (itemChoice < itemCount || itemChoice - itemCount < extraItemCount)
				{
					if (!chest.item[slot].IsAir)
					{
						//Find first free slot at the end, and then shift all items before it up 1 slot (covers adge cases where chest is full or an item is in the last slot)
						int lastEmptySlot = -1;
						for (int i = chest.item.Length - 1; i >= slot + 1; i--) //Find last empty slot
						{
							if (!chest.item[i].IsAir || chest.item[i - 1].IsAir) continue;

							lastEmptySlot = i;
							break;
						}

						if (lastEmptySlot == -1)
						{
							//If there are no free slots, pick a random slot (that item in the slot will be gone)
							lastEmptySlot = WorldGen.genRand.Next(1, chest.item.Length - 1);
						}

						for (int i = lastEmptySlot; i >= slot + 1; i--) //Shift all items up to lastEmptySlot by 1
						{
							chest.item[i] = chest.item[i - 1];
						}

						ChestLogging($"{methodCall}, item in slot before shifting: {Lang.GetItemNameValue(chest.item[slot].type)}");
					}
					else
					{
						ChestLogging($"{methodCall}, slot empty");
					}
					chest.item[slot] = new Item(); //detach item reference from next slot
					chest.item[slot].SetDefaults(itemChoice < itemCount ? itemsToPlaceInChests[itemChoice] : WorldGen.genRand.Next(itemsToPlaceInChests)); // we replace the item in the slot with ours
					chest.item[slot].Prefix(-1); // and prefix it for good measure

					ChestLogging($"{methodCall}, placing item: {Lang.GetItemNameValue(chest.item[slot].type)}");

					ChestsWithNewItems[style].Add(chest);
					itemChoice++;
				}
				availableChests.RemoveAt(index); // then we remove the current chest from the list
			}
		}

		/// <summary>
		/// Returns the representative chest style for loot generation
		/// </summary>
		public static ChestStyle GetMainChestStyleForLoot(ChestStyle style)
		{
			// Mushroom is not recongized as gold here for the sake of the 'Mycelium Clicker'
			// consider all these as gold chests, since that's what vanilla does
			if (style == ChestStyle.Granite || style == ChestStyle.Marble)
			{
				return ChestStyle.Gold;
			}

			return style;
		}
	}
}
