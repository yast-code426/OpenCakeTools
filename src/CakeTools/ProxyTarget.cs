using System;
using System.Linq;

namespace CakeTools;

internal sealed record ProxyTarget(string Host, ushort Port)
{
	internal static ProxyTarget Parse(string value)
	{
		if (value.Length == 0 || value.Any(delegate(char c)
		{
			bool flag = char.IsWhiteSpace(c);
			if (!flag)
			{
				bool flag2;
				switch (c)
				{
				case '\0':
				case '#':
				case '/':
				case '?':
				case '\\':
					flag2 = true;
					break;
				default:
					flag2 = false;
					break;
				}
				flag = flag2;
			}
			return flag;
		}))
		{
			throw new AuthFailure("请填写目标服务器 host:port。");
		}
		if (!Uri.TryCreate("tcp://" + value, UriKind.Absolute, out Uri result) || result.UserInfo.Length != 0 || result.Host.Length == 0)
		{
			throw new AuthFailure("目标服务器地址无效。");
		}
		int num = ((result.Port == -1) ? 25565 : result.Port);
		if (num < 1 || num > 65535)
		{
			throw new AuthFailure("目标服务器端口必须为 1–65535。");
		}
		return new ProxyTarget(result.Host.Trim('[', ']'), (ushort)num);
	}
}
