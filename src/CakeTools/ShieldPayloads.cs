using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace CakeTools;

internal sealed class ShieldPayloads : IDisposable
{
	private readonly object gate = new object();

	private ShieldDllSet? dlls;

	private readonly Func<string, ShieldDll>? embeddedLoader;

	private string? hwid;

	private string? session;

	private int disposed;

	internal bool UsingEmbedded { get; private set; }

	internal ShieldDllClient Client { get; }

	internal string Version { get; }

	internal Uri BaseAddress { get; }

	internal string Hwid
	{
		get
		{
			lock (gate)
			{
				return hwid ?? (hwid = HardwareIdentity.GetHwid());
			}
		}
	}

	internal string Session
	{
		get
		{
			lock (gate)
			{
				return session ?? (session = ShieldProtocol.NewSessionToken());
			}
		}
	}

	internal bool IsLoaded
	{
		get
		{
			lock (gate)
			{
				return dlls != null;
			}
		}
	}

	internal string HwidDllSha256
	{
		get
		{
			lock (gate)
			{
				return (dlls ?? throw new ShieldFailure("HWID 组件尚未下载，请重试。"))["hwid"].Sha256;
			}
		}
	}

	internal ShieldPayloads(ShieldDllClient client, string version, string? session = null)
		: this(client, version, session, null)
	{
	}

	internal ShieldPayloads(ShieldDllClient client, string version, string? session, string? baseAddressOverride, bool preferEmbedded = true, Func<string, ShieldDll>? embeddedLoader = null)
	{
		this.embeddedLoader = (preferEmbedded ? (embeddedLoader ?? new Func<string, ShieldDll>(EmbeddedNativePayloads.Read)) : null);
		Version = version;
		this.session = session;
		Client = client;
		BaseAddress = ShieldProtocol.ResolveBaseAddress(string.IsNullOrWhiteSpace(baseAddressOverride) ? null : ((Func<string, string>)((string _) => baseAddressOverride)));
	}

	internal Task LoadFullDetachAsync(string version = "1.21.11", CancellationToken ct = default(CancellationToken), bool forceCloud = false)
	{
		ct.ThrowIfCancellationRequested();
		if (!forceCloud && embeddedLoader != null)
		{
			return LoadProxyAsync(version, ct, includeHwid: true);
		}
		ShieldDllSet shieldDllSet = LoadLocalSet(ProxyDllName(version), "hwid");
		lock (gate)
		{
			if (disposed != 0)
			{
				shieldDllSet.Dispose();
				throw new ShieldFailure("组件已释放，请重启 Cake Tools。");
			}
			if (ct.IsCancellationRequested)
			{
				shieldDllSet.Dispose();
				ct.ThrowIfCancellationRequested();
			}
			dlls?.Dispose();
			dlls = shieldDllSet;
			UsingEmbedded = false;
			hwid = Hwid;
		}
		return Task.CompletedTask;
	}

	private static ShieldDll LoadLocal(string name)
	{
		string baseDirectory = AppContext.BaseDirectory;
		string[] array = new string[2]
		{
			Path.Combine(baseDirectory, "native", name + ".dll"),
			Path.Combine(baseDirectory, name + ".dll")
		};
		foreach (string text in array)
		{
			if (File.Exists(text))
			{
				byte[] array2 = File.ReadAllBytes(text);
				if (array2.Length < 2 || array2[0] != 77 || array2[1] != 90)
				{
					throw new ShieldFailure("本地组件格式无效：" + text);
				}
				return new ShieldDll(name, array2);
			}
		}
		throw new ShieldFailure($"缺少本地组件 {name}.dll（应位于 {Path.Combine(baseDirectory, "native")}）。");
	}

	private static ShieldDllSet LoadLocalSet(params string[] names)
	{
		List<ShieldDll> list = new List<ShieldDll>(names.Length);
		try
		{
			foreach (string name in names)
			{
				list.Add(LoadLocal(name));
			}
			return new ShieldDllSet(names, list.ToArray());
		}
		catch
		{
			foreach (ShieldDll item in list)
			{
				item.Dispose();
			}
			throw;
		}
	}

	internal async Task StartFullDetachWithFallbackAsync(string keyword, int listenPort, Func<ForwardingRequest, CancellationToken, Task> inject, Func<CancellationToken, Task<string>> restartTarget, Action<string> progress, CancellationToken ct, string version = "1.21.11")
	{
		progress("正在读取内嵌布吉岛组件（包转发 + HWID）…");
		await LoadFullDetachAsync(version, ct);
		progress(UsingEmbedded ? "正在使用内嵌组件启动…" : "正在使用本地组件启动…");
		try
		{
			await Inject(keyword);
		}
		catch (Exception ex) when (((Func<bool>)delegate
		{
			// Could not convert BlockContainer to single expression
			bool flag = UsingEmbedded && !ct.IsCancellationRequested;
			if (flag)
			{
				flag = ((ex is WebGuiFailure || ex is ShieldFailure || ex is IOException) ? true : false);
			}
			return flag;
		}).Invoke())
		{
			progress("内嵌组件启动未完成，正在改用本地组件，将重启本次影子端后重试一次…");
			await LoadFullDetachAsync(version, ct, forceCloud: true);
			ct.ThrowIfCancellationRequested();
			string target = await restartTarget(ct);
			ct.ThrowIfCancellationRequested();
			progress("正在使用本地组件重试…");
			await Inject(target);
		}
		async Task Inject(string keyword2)
		{
			ct.ThrowIfCancellationRequested();
			ForwardingRequest request = BuildFullDetachRequest(version, keyword2, listenPort);
			try
			{
				await inject(request, ct);
			}
			finally
			{
				request.Scrub();
			}
		}
	}

	internal static string ProxyDllName(string version)
	{
		return version switch
		{
			"1.20.1" => "proxy1201", 
			"1.21.8" => "proxy1218", 
			"1.21.11" => "proxy12111", 
			_ => throw new ShieldFailure("包转发仅支持 A 端 1.20.1、1.21.8 或 1.21.11。"), 
		};
	}

	internal async Task LoadProxyAsync(string version, CancellationToken ct = default(CancellationToken), bool includeHwid = false)
	{
		string text = ProxyDllName(version);
		bool flag = includeHwid || version == "1.20.1";
		ShieldDllSet shieldDllSet = null;
		bool usingEmbedded = false;
		if (embeddedLoader != null)
		{
			ShieldDll shieldDll = null;
			ShieldDll shieldDll2 = null;
			try
			{
				shieldDll = embeddedLoader(text);
				if (flag)
				{
					try
					{
						shieldDll2 = embeddedLoader("hwid");
					}
					catch (ShieldFailure)
					{
						shieldDll2 = null;
					}
				}
				shieldDllSet = ((shieldDll2 != null) ? new ShieldDllSet(new string[2] { text, "hwid" }, new ShieldDll[2] { shieldDll, shieldDll2 }) : new ShieldDllSet(new string[1] { text }, new ShieldDll[1] { shieldDll }));
				usingEmbedded = true;
			}
			catch (Exception ex) when (((ex is ShieldFailure || ex is IOException) ? 1 : 0) != 0)
			{
				shieldDll?.Dispose();
				shieldDll2?.Dispose();
				shieldDllSet = null;
			}
		}
		if (shieldDllSet == null)
		{
			ShieldDll shieldDll3 = null;
			if (flag)
			{
				try
				{
					shieldDll3 = LoadLocal("hwid");
				}
				catch (ShieldFailure)
				{
				}
			}
			shieldDllSet = ((shieldDll3 != null) ? new ShieldDllSet(new string[2] { text, "hwid" }, new ShieldDll[2]
			{
				LoadLocal(text),
				shieldDll3
			}) : new ShieldDllSet(new string[1] { text }, new ShieldDll[1] { LoadLocal(text) }));
		}
		lock (gate)
		{
			if (disposed != 0)
			{
				shieldDllSet.Dispose();
				throw new ShieldFailure("组件已释放，请重启 Cake Tools。");
			}
			if (ct.IsCancellationRequested)
			{
				shieldDllSet.Dispose();
				ct.ThrowIfCancellationRequested();
			}
			dlls?.Dispose();
			dlls = shieldDllSet;
			UsingEmbedded = usingEmbedded;
			hwid = Hwid;
		}
	}

	internal ForwardingRequest BuildProxyRequest(string keyword, int listenPort, bool forwardResourcePacks, bool waitForJoin = false, Action<string>? progress = null)
	{
		lock (gate)
		{
			ShieldDllSet shieldDllSet = dlls ?? throw new ShieldFailure("包转发组件尚未下载，请重试。");
			string version = Version;
			string text = ((version == "1.20.1") ? "proxy1201" : ((!(version == "1.21.11")) ? "proxy1218" : "proxy12111"));
			string name = text;
			byte[] array = ShieldProtocol.BuildConfig(ShieldConfig.ForProxy(Hwid, Session, listenPort, forwardResourcePacks, heartbeatEnabled: true));
			byte[] hwidDll = null;
			byte[] hwidConfig = null;
			if (shieldDllSet.TryGet("hwid", out ShieldDll _))
			{
				hwidDll = Copy(shieldDllSet, "hwid");
				hwidConfig = ShieldProtocol.BuildConfig(ShieldConfig.ForHwid(Hwid, Session));
			}
			string version2 = Version;
			byte[] proxyDll = Copy(shieldDllSet, name);
			byte[] proxyConfig = array;
			return new ForwardingRequest(version2, keyword, forwardResourcePacks, listenPort, proxyDll, hwidDll, proxyConfig, hwidConfig, waitForJoin, progress);
		}
	}

	internal ForwardingRequest BuildFullDetachRequest(string version, string keyword, int listenPort)
	{
		lock (gate)
		{
			ShieldDllSet shieldDllSet = dlls ?? throw new ShieldFailure("布吉岛组件尚未下载，请重试。");
			string name = ProxyDllName(version);
			byte[] proxyConfig = ShieldProtocol.BuildConfig(ShieldConfig.ForProxy(Hwid, Session, listenPort, forwardResourcePacks: false, heartbeatEnabled: true));
			byte[] array = ShieldProtocol.BuildConfig(ShieldConfig.ForHwid(Hwid, Session));
			ShieldDll dll;
			byte[] array2 = (shieldDllSet.TryGet("hwid", out dll) ? Copy(shieldDllSet, "hwid") : null);
			return new ForwardingRequest(version, keyword, ForwardResourcePacks: false, listenPort, Copy(shieldDllSet, name), array2, proxyConfig, (array2 == null) ? null : array);
		}
	}

	private static byte[] Copy(ShieldDllSet set, string name)
	{
		return set[name].Bytes.ToArray();
	}

	internal byte[] HwidDllBytes()
	{
		lock (gate)
		{
			return Copy(dlls ?? throw new ShieldFailure("HWID 组件尚未下载，请重试。"), "hwid");
		}
	}

	internal void Invalidate()
	{
		lock (gate)
		{
			dlls?.Dispose();
			dlls = null;
		}
	}

	public void Dispose()
	{
		if (Interlocked.Exchange(ref disposed, 1) != 0)
		{
			return;
		}
		lock (gate)
		{
			dlls?.Dispose();
			dlls = null;
		}
	}
}
