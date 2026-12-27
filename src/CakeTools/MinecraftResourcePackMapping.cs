namespace CakeTools;

internal sealed record MinecraftResourcePackMapping(int ConfigurationPush, int ConfigurationPop, int ConfigurationResponse, int PlayPush, int PlayPop, int PlayResponse, int StartConfiguration, int ConfigurationAck)
{
	internal static MinecraftResourcePackMapping For(int protocol)
	{
		return protocol switch
		{
			772 => new MinecraftResourcePackMapping(9, 8, 6, 74, 73, 48, 111, 15), 
			774 => new MinecraftResourcePackMapping(9, 8, 6, 79, 78, 48, 116, 15), 
			_ => throw new AuthFailure($"资源包过滤尚未验证此协议。请启用服务器资源包后重试（协议 {protocol}）。"), 
		};
	}
}
