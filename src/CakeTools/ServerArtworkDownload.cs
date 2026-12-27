using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal static class ServerArtworkDownload
{
	internal static bool IsPublic(IPAddress address)
	{
		if (address.IsIPv4MappedToIPv6)
		{
			address = address.MapToIPv4();
		}
		byte[] addressBytes = address.GetAddressBytes();
		if (addressBytes.Length == 16)
		{
			if ((addressBytes[0] & 0xE0) == 32 && (addressBytes[0] != 32 || addressBytes[1] != 1 || (addressBytes[2] >= 2 && (addressBytes[2] != 13 || addressBytes[3] != 184))))
			{
				if (addressBytes[0] == 32)
				{
					return addressBytes[1] != 2;
				}
				return true;
			}
			return false;
		}
		byte b = addressBytes[0];
		bool flag = b > 0 && b < 224;
		if (flag)
		{
			b = addressBytes[0];
			bool flag2 = ((b == 10 || b == 127) ? true : false);
			flag = !flag2;
		}
		int num;
		if (flag)
		{
			if (addressBytes[0] == 100)
			{
				b = addressBytes[1];
				if (b >= 64 && b <= 127)
				{
					goto IL_00f5;
				}
			}
			if (addressBytes[0] != 169 || addressBytes[1] != 254)
			{
				if (addressBytes[0] == 172)
				{
					b = addressBytes[1];
					num = ((b < 16 || b > 31) ? 1 : 0);
				}
				else
				{
					num = 1;
				}
				goto IL_00f6;
			}
		}
		goto IL_00f5;
		IL_00f5:
		num = 0;
		goto IL_00f6;
		IL_00f6:
		bool flag3 = (byte)num != 0;
		if (flag3)
		{
			bool flag2 = addressBytes[0] == 192;
			if (flag2)
			{
				b = addressBytes[1];
				bool flag4 = ((b == 0 || b == 168) ? true : false);
				flag2 = flag4 || (addressBytes[1] == 88 && addressBytes[2] == 99);
			}
			flag3 = !flag2;
		}
		bool flag5 = flag3;
		if (flag5)
		{
			bool flag2 = addressBytes[0] == 198;
			if (flag2)
			{
				b = addressBytes[1];
				bool flag4 = (uint)(b - 18) <= 1u;
				flag2 = flag4 || (addressBytes[1] == 51 && addressBytes[2] == 100);
			}
			flag5 = !flag2;
		}
		if (flag5)
		{
			if (addressBytes[0] == 203 && addressBytes[1] == 0)
			{
				return addressBytes[2] != 113;
			}
			return true;
		}
		return false;
	}

	internal static async Task<ServerArtwork?> Download(Uri uri, CancellationToken token)
	{
		if (uri.Scheme != "https" || uri.Port != 443 || uri.UserInfo.Length != 0 || uri.HostNameType == UriHostNameType.Unknown)
		{
			return null;
		}
		using SocketsHttpHandler handler = new SocketsHttpHandler
		{
			AllowAutoRedirect = false,
			UseCookies = false,
			UseProxy = false,
			ConnectCallback = async delegate(SocketsHttpConnectionContext context, CancellationToken ct)
			{
				IPAddress[] array = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, ct);
				if (array.Length == 0 || array.Any((IPAddress x) => !IsPublic(x)))
				{
					throw new IOException("Non-public artwork destination.");
				}
				IPAddress[] array2 = array;
				foreach (IPAddress iPAddress in array2)
				{
					Socket socket = new Socket(iPAddress.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
					try
					{
						await socket.ConnectAsync(new IPEndPoint(iPAddress, context.DnsEndPoint.Port), ct);
						return new NetworkStream(socket, ownsSocket: true);
					}
					catch
					{
						socket.Dispose();
						if (ct.IsCancellationRequested)
						{
							throw;
						}
					}
				}
				throw new IOException("Artwork unavailable.");
			}
		};
		using HttpClient client = new HttpClient(new NetworkLoggingHandler(handler))
		{
			Timeout = TimeSpan.FromSeconds(8.0)
		};
		using HttpResponseMessage response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, token);
		if (!response.IsSuccessStatusCode || response.Content.Headers.ContentLength > 2097152)
		{
			return null;
		}
		ServerArtwork result;
		await using (Stream stream = await response.Content.ReadAsStreamAsync(token))
		{
			result = Validate(await ChannelAuth.ReadBounded(stream, 2097152, token));
		}
		return result;
	}

	internal static ServerArtwork? Validate(byte[] data)
	{
		Span<byte> span = data.AsSpan();
		int num = 0;
		int num2 = 0;
		string text = null;
		bool flag3;
		if (span.Length >= 33 && span.Slice(0, 8).SequenceEqual(new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 }) && span.Slice(12, 4).SequenceEqual("IHDR"u8))
		{
			if (BinaryPrimitives.ReadUInt32BigEndian(span.Slice(8, 4)) != 13)
			{
				return null;
			}
			int num3 = 8;
			bool flag = false;
			bool flag2 = false;
			while (num3 + 12 <= span.Length)
			{
				uint num4 = BinaryPrimitives.ReadUInt32BigEndian(span.Slice(num3, 4));
				if (num4 > (uint)(span.Length - num3 - 12))
				{
					return null;
				}
				Span<byte> span2 = span.Slice(num3 + 4, 4);
				if (span2.SequenceEqual("acTL"u8))
				{
					return null;
				}
				if (span2.SequenceEqual("IDAT"u8))
				{
					flag2 = true;
				}
				num3 += checked((int)num4 + 12);
				if (span2.SequenceEqual("IEND"u8))
				{
					flag = num4 == 0 && num3 == span.Length;
					break;
				}
			}
			if (!flag || !flag2)
			{
				return null;
			}
			num = BinaryPrimitives.ReadInt32BigEndian(span.Slice(16, 4));
			num2 = BinaryPrimitives.ReadInt32BigEndian(span.Slice(20, 4));
			text = "image/png";
		}
		else
		{
			if (span.Length >= 10 && (span.Slice(0, 6).SequenceEqual("GIF87a"u8) || span.Slice(0, 6).SequenceEqual("GIF89a"u8)))
			{
				num = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(6, 2));
				num2 = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(8, 2));
				text = "image/gif";
				return null;
			}
			if (span.Length > 4 && span[0] == byte.MaxValue && span[1] == 216)
			{
				int i = 2;
				while (i + 4 <= span.Length)
				{
					if (span[i++] != byte.MaxValue)
					{
						return null;
					}
					for (; i < span.Length && span[i] == byte.MaxValue; i++)
					{
					}
					if (i >= span.Length)
					{
						return null;
					}
					byte b = span[i++];
					if ((uint)(b - 217) <= 1u)
					{
						break;
					}
					if ((b < 208 || b > 215) && b != 1)
					{
						if (i + 2 > span.Length)
						{
							return null;
						}
						int num5 = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(i, 2));
						if (num5 < 2 || i + num5 > span.Length)
						{
							return null;
						}
						flag3 = (uint)(b - 192) <= 2u;
						if (flag3 && num5 >= 8)
						{
							num2 = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(i + 3, 2));
							num = BinaryPrimitives.ReadUInt16BigEndian(span.Slice(i + 5, 2));
							text = "image/jpeg";
							break;
						}
						i += num5;
					}
				}
			}
		}
		flag3 = text == null;
		if (!flag3)
		{
			bool flag4 = ((num < 1 || num > 4096) ? true : false);
			flag3 = flag4;
		}
		bool flag5 = flag3;
		if (!flag5)
		{
			bool flag4 = ((num2 < 1 || num2 > 4096) ? true : false);
			flag5 = flag4;
		}
		if (flag5 || (long)num * (long)num2 > 8000000)
		{
			return null;
		}
		return new ServerArtwork(data, text);
	}
}
