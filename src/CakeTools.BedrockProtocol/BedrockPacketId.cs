namespace CakeTools.BedrockProtocol;

internal static class BedrockPacketId
{
	internal const int Login = 1;

	internal const int PlayStatus = 2;

	internal const int ServerToClientHandshake = 3;

	internal const int ClientToServerHandshake = 4;

	internal const int Disconnect = 5;

	internal const int ResourcePacksInfo = 6;

	internal const int ResourcePackStack = 7;

	internal const int ResourcePackClientResponse = 8;

	internal const int Text = 9;

	internal const int SetTime = 10;

	internal const int StartGame = 11;

	internal const int BlockPalette = 84;

	internal const int ClientCacheStatus = 129;

	internal const int AddPlayer = 12;

	internal const int AddEntity = 13;

	internal const int RemoveEntity = 14;

	internal const int AddItemEntity = 15;

	internal const int MoveEntity = 18;

	internal const int MovePlayer = 19;

	internal const int UpdateBlock = 21;

	internal const int LevelEvent = 25;

	internal const int EntityEvent = 27;

	internal const int MobEffect = 28;

	internal const int UpdateAttributes = 29;

	internal const int InventoryTransaction = 30;

	internal const int MobEquipment = 31;

	internal const int MobArmorEquipment = 32;

	internal const int Interact = 33;

	internal const int PlayerAction = 36;

	internal const int SetEntityData = 39;

	internal const int SetEntityMotion = 40;

	internal const int Animate = 44;

	internal const int Respawn = 45;

	internal const int ContainerOpen = 46;

	internal const int ContainerClose = 47;

	internal const int PlayerHotbar = 48;

	internal const int InventoryContent = 49;

	internal const int InventorySlot = 50;

	internal const int CraftingData = 52;

	internal const int AdventureSettings = 55;

	internal const int BlockEntityData = 56;

	internal const int LevelChunk = 58;

	internal const int SetCommandsEnabled = 59;

	internal const int ChangeDimension = 61;

	internal const int SetPlayerGameType = 62;

	internal const int PlayerList = 63;

	internal const int RequestChunkRadius = 69;

	internal const int ChunkRadiusUpdated = 70;

	internal const int BossEvent = 74;

	internal const int AvailableCommands = 76;

	internal const int CommandRequest = 77;

	internal const int CommandOutput = 79;

	internal const int Transfer = 85;

	internal const int SetTitle = 88;

	internal const int ModalFormRequest = 100;

	internal const int ModalFormResponse = 101;

	internal const int ServerSettingsRequest = 102;

	internal const int ServerSettingsResponse = 103;

	internal const int SetScore = 108;

	internal const int SetDisplayObjective = 107;

	internal const int RemoveObjective = 106;

	internal const int NetworkSettings = 143;

	internal const int RequestNetworkSettings = 193;

	internal const int PlayerAuthInput = 144;

	internal const int CreativeContent = 145;

	internal const int ItemComponent = 162;

	internal const int CompressedBiomeDefinitionList = 195;

	internal const int TrimData = 196;

	internal const int EmoteList = 152;

	internal static string Name(int id)
	{
		return id switch
		{
			1 => "Login", 
			2 => "PlayStatus", 
			3 => "ServerToClientHandshake", 
			4 => "ClientToServerHandshake", 
			5 => "Disconnect", 
			6 => "ResourcePacksInfo", 
			7 => "ResourcePackStack", 
			8 => "ResourcePackClientResponse", 
			9 => "Text", 
			11 => "StartGame", 
			84 => "BlockPalette", 
			129 => "ClientCacheStatus", 
			58 => "LevelChunk", 
			143 => "NetworkSettings", 
			193 => "RequestNetworkSettings", 
			144 => "PlayerAuthInput", 
			19 => "MovePlayer", 
			39 => "SetEntityData", 
			85 => "Transfer", 
			88 => "SetTitle", 
			_ => $"Unknown_0x{id:x2}", 
		};
	}
}
