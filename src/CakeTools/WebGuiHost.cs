using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CakeTools;

internal sealed class WebGuiHost : IAsyncDisposable
{
	private static readonly JsonSerializerOptions Json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		PropertyNameCaseInsensitive = false,
		MaxDepth = 8
	};

	private const string StyleNoncePlaceholder = "__CAKE_CSP_NONCE__";

	private readonly WebApplication web;

	private readonly WebGuiApplication application;

	private readonly string launchKey = RandomKey();

	private readonly string cookieKey = RandomKey();

	private readonly string csrf = RandomKey();

	private readonly string cookieName = "CakeSession_" + RandomKey().Substring(0, 12);

	private readonly Dictionary<string, (string Resource, string Mime)> assets = new Dictionary<string, (string, string)>(StringComparer.Ordinal);

	private Task? initialize;

	internal string Address { get; private set; } = "";

	internal string BrowserUrl => Address + "/#key=" + launchKey;

	internal Task WaitForShutdown()
	{
		return web.WaitForShutdownAsync();
	}

	private static string RandomKey()
	{
		return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
	}

	private static string ContentSecurityPolicy(string? styleNonce = null)
	{
		return "default-src 'none'; script-src 'self'; style-src 'self'" + ((styleNonce == null) ? "" : (" 'nonce-" + styleNonce + "'")) + "; img-src 'self' data:; font-src 'self'; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'; object-src 'none'";
	}

	private static bool Equal(string? left, string right)
	{
		if (left != null && left.Length == right.Length)
		{
			return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(left), Encoding.ASCII.GetBytes(right));
		}
		return false;
	}

	internal WebGuiHost(WebGuiApplication application)
	{
		this.application = application;
		WebApplicationBuilder webApplicationBuilder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
		{
			Args = Array.Empty<string>(),
			ContentRootPath = AppContext.BaseDirectory
		});
		webApplicationBuilder.Configuration.Sources.Clear();
		webApplicationBuilder.Logging.ClearProviders();
		webApplicationBuilder.WebHost.ConfigureKestrel(delegate(KestrelServerOptions server)
		{
			server.Listen(IPAddress.Loopback, 0);
			server.Limits.MaxRequestBodySize = 16384L;
			server.Limits.MaxRequestLineSize = 2048;
			server.Limits.MaxRequestHeadersTotalSize = 8192;
			server.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(10.0);
			server.Limits.KeepAliveTimeout = TimeSpan.FromSeconds(30.0);
			server.Limits.MaxConcurrentConnections = 64L;
		});
		web = webApplicationBuilder.Build();
		foreach (string item in from x in Assembly.GetExecutingAssembly().GetManifestResourceNames()
			where x.StartsWith("CakeTools.WebGui.", StringComparison.Ordinal)
			select x)
		{
			string text = item.Substring("CakeTools.WebGui.".Length).Replace('\\', '/');
			string extension = Path.GetExtension(text);
			assets.Add("/" + text, (item, extension switch
			{
				".html" => "text/html; charset=utf-8", 
				".js" => "text/javascript; charset=utf-8", 
				".css" => "text/css; charset=utf-8", 
				".svg" => "image/svg+xml", 
				".png" => "image/png", 
				".woff2" => "font/woff2", 
				".ico" => "image/x-icon", 
				_ => "application/octet-stream", 
			}));
		}
		web.Run(Handle);
	}

	internal async Task Start(bool initializeApplication = true)
	{
		if (!assets.ContainsKey("/index.html"))
		{
			throw new InvalidOperationException("WebGUI assets were not embedded. Build the frontend before publishing.");
		}
		await web.StartAsync();
		IServer requiredService = web.Services.GetRequiredService<IServer>();
		Address = requiredService.Features.Get<IServerAddressesFeature>().Addresses.Single().TrimEnd('/');
		if (initializeApplication)
		{
			initialize = application.Initialize();
		}
	}

	private bool Authenticated(HttpContext context)
	{
		if (context.Request.Cookies.TryGetValue(cookieName, out string value))
		{
			return Equal(value, cookieKey);
		}
		return false;
	}

	private static async Task Reply(HttpContext context, int status, object value)
	{
		context.Response.StatusCode = status;
		if (status == 413)
		{
			context.Response.Headers.Connection = "close";
		}
		context.Response.ContentType = "application/json; charset=utf-8";
		JsonTypeInfo jsonTypeInfo;
		if (!(value is WebState))
		{
			if (!(value is ErrorResponse))
			{
				if (!(value is CsrfResponse))
				{
					if (!(value is PeServersResponse))
					{
						if (!(value is PeServerDetailResponse))
						{
							if (!(value is PeRolesResponse))
							{
								if (!(value is PeLaunchResponse))
								{
									if (!(value is PeProxiesResponse))
									{
										if (!(value is PeCapturesResponse))
										{
											if (!(value is PeSettings))
											{
												throw new InvalidOperationException("未登记的 Web JSON 响应类型。");
											}
											jsonTypeInfo = CakeJsonContext.Default.PeSettings;
										}
										else
										{
											jsonTypeInfo = CakeJsonContext.Default.PeCapturesResponse;
										}
									}
									else
									{
										jsonTypeInfo = CakeJsonContext.Default.PeProxiesResponse;
									}
								}
								else
								{
									jsonTypeInfo = CakeJsonContext.Default.PeLaunchResponse;
								}
							}
							else
							{
								jsonTypeInfo = CakeJsonContext.Default.PeRolesResponse;
							}
						}
						else
						{
							jsonTypeInfo = CakeJsonContext.Default.PeServerDetailResponse;
						}
					}
					else
					{
						jsonTypeInfo = CakeJsonContext.Default.PeServersResponse;
					}
				}
				else
				{
					jsonTypeInfo = CakeJsonContext.Default.CsrfResponse;
				}
			}
			else
			{
				jsonTypeInfo = CakeJsonContext.Default.ErrorResponse;
			}
		}
		else
		{
			jsonTypeInfo = CakeJsonContext.Default.WebState;
		}
		JsonTypeInfo jsonTypeInfo2 = jsonTypeInfo;
		await JsonSerializer.SerializeAsync(context.Response.Body, value, jsonTypeInfo2, context.RequestAborted);
	}

	private static async Task<T> Read<T>(HttpContext context) where T : class
	{
		string? contentType = context.Request.ContentType;
		if (((contentType != null) ? contentType.Split(';')[0].Trim() : null) != "application/json")
		{
			throw new WebGuiFailure("请求必须使用 JSON。", 415);
		}
		if (context.Request.ContentLength > 16384)
		{
			throw new WebGuiFailure("请求内容过长。", 413);
		}
		try
		{
			Type typeFromHandle = typeof(T);
			JsonTypeInfo jsonTypeInfo = ((typeFromHandle == typeof(BootstrapRequest)) ? CakeJsonContext.Default.BootstrapRequest : ((typeFromHandle == typeof(LoginRequest)) ? CakeJsonContext.Default.LoginRequest : ((typeFromHandle == typeof(SelectionRequest)) ? CakeJsonContext.Default.SelectionRequest : ((typeFromHandle == typeof(ProxyOptionsRequest)) ? CakeJsonContext.Default.ProxyOptionsRequest : ((typeFromHandle == typeof(ProxyModeRequest)) ? CakeJsonContext.Default.ProxyModeRequest : ((typeFromHandle == typeof(NetworkLoggingRequest)) ? CakeJsonContext.Default.NetworkLoggingRequest : ((typeFromHandle == typeof(AuthBeginRequest)) ? CakeJsonContext.Default.AuthBeginRequest : ((typeFromHandle == typeof(AuthContinueRequest)) ? CakeJsonContext.Default.AuthContinueRequest : ((typeFromHandle == typeof(AccountLoginRequest)) ? CakeJsonContext.Default.AccountLoginRequest : ((typeFromHandle == typeof(AccountRenameRequest)) ? CakeJsonContext.Default.AccountRenameRequest : ((typeFromHandle == typeof(CreateRoleRequest)) ? CakeJsonContext.Default.CreateRoleRequest : ((typeFromHandle == typeof(EmptyRequest)) ? CakeJsonContext.Default.EmptyRequest : ((typeFromHandle == typeof(PeServersRequest)) ? CakeJsonContext.Default.PeServersRequest : ((typeFromHandle == typeof(PeServerDetailRequest)) ? CakeJsonContext.Default.PeServerDetailRequest : ((typeFromHandle == typeof(PeRolesRequest)) ? CakeJsonContext.Default.PeRolesRequest : ((typeFromHandle == typeof(PeCreateRoleRequest)) ? CakeJsonContext.Default.PeCreateRoleRequest : ((typeFromHandle == typeof(PeLaunchRequest)) ? ((JsonTypeInfo)CakeJsonContext.Default.PeLaunchRequest) : ((JsonTypeInfo)((!(typeFromHandle == typeof(EditionModeRequest))) ? null : CakeJsonContext.Default.EditionModeRequest)))))))))))))))))));
			JsonTypeInfo jsonTypeInfo2 = jsonTypeInfo;
			if (jsonTypeInfo2 == null)
			{
				throw new WebGuiFailure("请求类型未登记。", 500);
			}
			return (T)((await JsonSerializer.DeserializeAsync(context.Request.Body, jsonTypeInfo2, context.RequestAborted)) ?? throw new WebGuiFailure("请求内容无效。"));
		}
		catch (JsonException)
		{
			throw new WebGuiFailure("请求包含无效内容或不允许修改的字段。");
		}
	}

	private async Task Handle(HttpContext context)
	{
		context.Response.Headers.CacheControl = "no-store";
		context.Response.Headers["X-Content-Type-Options"] = "nosniff";
		context.Response.Headers["X-Frame-Options"] = "DENY";
		context.Response.Headers["Referrer-Policy"] = "no-referrer";
		context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
		context.Response.Headers.ContentSecurityPolicy = ContentSecurityPolicy();
		try
		{
			string authority = new Uri(Address).Authority;
			if (context.Request.Host.Value != authority)
			{
				await Reply(context, 403, new ErrorResponse("不允许的访问地址。"));
				return;
			}
			string text = context.Request.Headers.Origin.ToString();
			string text2 = context.Request.Headers["Sec-Fetch-Site"].ToString();
			if ((text.Length > 0 && text != Address) || (text2.Length > 0 && text2 != "same-origin" && text2 != "none"))
			{
				await Reply(context, 403, new ErrorResponse("不允许的请求来源。"));
				return;
			}
			string path = context.Request.Path.Value ?? "/";
			if (!path.StartsWith("/api/", StringComparison.Ordinal))
			{
				string method = context.Request.Method;
				if ((!(method == "GET") && !(method == "HEAD")) || 1 == 0)
				{
					await Reply(context, 405, new ErrorResponse("不支持的请求方式。"));
				}
				else
				{
					await ServeAsset(context, (path == "/") ? "/index.html" : path);
				}
				return;
			}
			if (path == "/api/session/bootstrap" && context.Request.Method == "POST")
			{
				if (text != Address)
				{
					await Reply(context, 403, new ErrorResponse("请从工具打开的页面进入。"));
					return;
				}
				if (!Equal((await Read<BootstrapRequest>(context)).Key, launchKey))
				{
					throw new WebGuiFailure("打开链接已失效，请重新启动工具。", 401);
				}
				context.Response.Cookies.Append(cookieName, cookieKey, new CookieOptions
				{
					HttpOnly = true,
					SameSite = SameSiteMode.Strict,
					Path = "/api",
					IsEssential = true
				});
				await Reply(context, 200, new CsrfResponse(csrf));
				return;
			}
			if (!Authenticated(context))
			{
				await Reply(context, 401, new ErrorResponse("页面授权已失效，请从 CakeTools.exe 重新打开。"));
				return;
			}
			if (path == "/api/session" && context.Request.Method == "GET")
			{
				await Reply(context, 200, new CsrfResponse(csrf));
				return;
			}
			if (path == "/api/state" && context.Request.Method == "GET")
			{
				await Reply(context, 200, application.Snapshot());
				return;
			}
			if (context.Request.Method == "GET" && path.StartsWith("/api/servers/", StringComparison.Ordinal) && path.EndsWith("/image", StringComparison.Ordinal))
			{
				string method = path;
				string text3 = method.Substring(13, method.Length - 6 - 13);
				ServerArtwork serverArtwork = ((text3.Length != 32) ? null : (await application.Artwork(text3, context.RequestAborted)));
				ServerArtwork serverArtwork2 = serverArtwork;
				if (serverArtwork2 == null)
				{
					context.Response.StatusCode = 404;
					return;
				}
				context.Response.ContentType = serverArtwork2.Mime;
				context.Response.ContentLength = serverArtwork2.Bytes.Length;
				await context.Response.Body.WriteAsync(serverArtwork2.Bytes, context.RequestAborted);
				return;
			}
			if (context.Request.Method != "POST")
			{
				await Reply(context, 405, new ErrorResponse("不支持的请求方式。"));
				return;
			}
			if (text != Address || !Equal(context.Request.Headers["X-Cake-CSRF"].ToString(), csrf))
			{
				await Reply(context, 403, new ErrorResponse("请求验证失败，请刷新页面。"));
				return;
			}
			if (path == "/api/native/dependencies/cloud")
			{
				await Read<EmptyRequest>(context);
				await application.InstallNativeDependenciesFromCloud();
				await Reply(context, 200, application.Snapshot());
				return;
			}
			switch (path)
			{
			case "/api/native/dependencies/choose-directory":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.ChooseNativeDependenciesDirectory((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/forwarding/refresh":
				await application.RefreshForwarding();
				break;
			case "/api/proxy/options":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.SetProxyOptions(await Read<ProxyOptionsRequest>(context));
				break;
			}
			case "/api/proxy/mode":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.SetProxyMode(await Read<ProxyModeRequest>(context));
				break;
			}
			case "/api/instances/stop":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.StopInstance((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/process/kill":
				await application.KillLaunched();
				break;
			case "/api/native/mods/remove":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.RemoveNativeMod((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/diagnostics/network-logging":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.SetNetworkLogging(await Read<NetworkLoggingRequest>(context));
				break;
			}
			case "/api/login":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.Login(await Read<LoginRequest>(context));
				break;
			}
			case "/api/auth/begin":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.BeginAuth(await Read<AuthBeginRequest>(context));
				break;
			}
			case "/api/auth/continue":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.ContinueAuth(await Read<AuthContinueRequest>(context));
				break;
			}
			case "/api/auth/refresh":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.RefreshAuth((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/accounts/login":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.LoginAccount(await Read<AccountLoginRequest>(context));
				break;
			}
			case "/api/accounts/rename":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.RenameAccount(await Read<AccountRenameRequest>(context));
				break;
			}
			case "/api/accounts/delete":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.DeleteAccount((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/accounts/forget":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.ForgetAccount((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/servers/select":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.SelectServer((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/roles/select":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.SelectRole((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/roles/create":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.CreateRole((await Read<CreateRoleRequest>(context)).Name);
				break;
			}
			case "/api/launchers/prepare":
			{
				WebGuiApplication webGuiApplication = application;
				await webGuiApplication.PrepareLauncher((await Read<SelectionRequest>(context)).Key);
				break;
			}
			case "/api/edition/mode":
			{
				EditionModeRequest editionModeRequest = await Read<EditionModeRequest>(context);
				application.SetEditionMode(editionModeRequest.Edition);
				break;
			}
			case "/api/pe/servers":
			{
				PeServersRequest request5 = await Read<PeServersRequest>(context);
				HttpContext context2 = context;
				await Reply(context2, 200, await application.ListPeServers(request5, context.RequestAborted));
				return;
			}
			case "/api/pe/servers/detail":
			{
				PeServerDetailRequest request4 = await Read<PeServerDetailRequest>(context);
				HttpContext context2 = context;
				await Reply(context2, 200, await application.GetPeServerDetail(request4, context.RequestAborted));
				return;
			}
			case "/api/pe/roles":
			{
				PeRolesRequest request3 = await Read<PeRolesRequest>(context);
				HttpContext context2 = context;
				await Reply(context2, 200, await application.ListPeRoles(request3, context.RequestAborted));
				return;
			}
			case "/api/pe/roles/create":
			{
				PeCreateRoleRequest request2 = await Read<PeCreateRoleRequest>(context);
				HttpContext context2 = context;
				await Reply(context2, 200, await application.CreatePeRole(request2, context.RequestAborted));
				return;
			}
			case "/api/pe/launch":
			{
				PeLaunchRequest request = await Read<PeLaunchRequest>(context);
				HttpContext context2 = context;
				await Reply(context2, 200, await application.LaunchPeProxy(request, context.RequestAborted));
				return;
			}
			case "/api/pe/proxies":
				await Read<EmptyRequest>(context);
				await Reply(context, 200, application.ListPeProxies());
				return;
			case "/api/pe/proxies/stop":
			{
				SelectionRequest selectionRequest = await Read<SelectionRequest>(context);
				await application.StopPeProxy(selectionRequest.Key);
				await Reply(context, 200, application.ListPeProxies());
				return;
			}
			case "/api/pe/proxies/stop-all":
				await Read<EmptyRequest>(context);
				await application.StopAllPeProxies();
				await Reply(context, 200, application.ListPeProxies());
				return;
			case "/api/pe/captures":
				await Read<EmptyRequest>(context);
				await Reply(context, 200, application.ListPeCaptures());
				return;
			default:
				await Read<EmptyRequest>(context);
				switch (path)
				{
				case "/api/logout":
					await application.Logout();
					break;
				case "/api/auth/cancel":
					await application.CancelAuth();
					break;
				case "/api/saved-login/delete":
					await application.ForgetSaved();
					break;
				case "/api/servers/refresh":
					await application.RefreshGames();
					break;
				case "/api/roles/refresh":
					await application.RefreshRoles();
					break;
				case "/api/proxy/start":
					await application.StartProxy();
					break;
				case "/api/proxy/stop":
					await application.StopProxy();
					break;
				case "/api/native/mods/add":
					await application.AddNativeMods();
					break;
				case "/api/native/dependencies/reset-directory":
					await application.ResetNativeDependenciesDirectory();
					break;
				case "/api/operation/cancel":
					application.Cancel();
					break;
				case "/api/launchers/refresh":
					await application.RefreshLaunchers();
					break;
				case "/api/launchers/disarm":
					await application.DisarmLauncher();
					break;
				case "/api/update/install":
					await application.InstallUpdate();
					await Reply(context, 200, application.Snapshot());
					web.Lifetime.StopApplication();
					return;
				case "/api/app/exit":
					await application.Exit();
					context.Response.Cookies.Delete(cookieName, new CookieOptions
					{
						Path = "/api"
					});
					await Reply(context, 200, application.Snapshot());
					web.Lifetime.StopApplication();
					return;
				default:
					await Reply(context, 404, new ErrorResponse("未找到此操作。"));
					return;
				}
				break;
			}
			await Reply(context, 200, application.Snapshot());
		}
		catch (WebGuiFailure webGuiFailure)
		{
			await Reply(context, webGuiFailure.StatusCode, new ErrorResponse(webGuiFailure.Message));
		}
		catch (Microsoft.AspNetCore.Http.BadHttpRequestException ex)
		{
			await Reply(context, ex.StatusCode, new ErrorResponse("请求内容无效或超过大小限制。"));
		}
		catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
		{
		}
		catch
		{
			if (!context.Response.HasStarted)
			{
				await Reply(context, 500, new ErrorResponse("操作暂时无法完成，请稍后重试。"));
			}
		}
	}

	private async Task ServeAsset(HttpContext context, string path)
	{
		if (!assets.TryGetValue(path, out (string, string) value))
		{
			context.Response.StatusCode = 404;
			return;
		}
		using Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(value.Item1);
		context.Response.ContentType = value.Item2;
		if (path == "/index.html")
		{
			string nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18));
			using StreamReader reader = new StreamReader(resource, Encoding.UTF8);
			Encoding uTF = Encoding.UTF8;
			byte[] bytes = uTF.GetBytes((await reader.ReadToEndAsync(context.RequestAborted)).Replace("__CAKE_CSP_NONCE__", nonce, StringComparison.Ordinal));
			context.Response.Headers.ContentSecurityPolicy = ContentSecurityPolicy(nonce);
			context.Response.ContentLength = bytes.Length;
			if (context.Request.Method != "HEAD")
			{
				await context.Response.Body.WriteAsync(bytes, context.RequestAborted);
			}
			return;
		}
		context.Response.ContentLength = resource.Length;
		if (context.Request.Method != "HEAD")
		{
			await resource.CopyToAsync(context.Response.Body, context.RequestAborted);
		}
	}

	internal static async Task Run(WebGuiLaunchOptions options)
	{
		await using WebGuiApplication application = new WebGuiApplication(options);
		await using WebGuiHost host = new WebGuiHost(application);
		await host.Start();
		Console.WriteLine($"Cake Tools {UpdateInstaller.CurrentVersion}  {host.Address}/");
		Console.WriteLine(host.BrowserUrl);
		Console.WriteLine("浏览器将自动打开；若未打开，请复制上面的首次访问链接。");
		Console.WriteLine("关闭此窗口后 CakeTools 将自动关闭。");
		Console.WriteLine();
		try
		{
			Process.Start(new ProcessStartInfo(host.BrowserUrl)
			{
				UseShellExecute = true
			});
		}
		catch
		{
			string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CakeTools", "open-webgui.url");
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllText(path, "[InternetShortcut]\r\nURL=" + host.BrowserUrl + "\r\n");
		}
		await host.web.WaitForShutdownAsync();
	}

	public async ValueTask DisposeAsync()
	{
		try
		{
			await application.Shutdown();
			if (initialize != null)
			{
				await initialize;
			}
			await web.StopAsync();
		}
		finally
		{
			await web.DisposeAsync();
		}
	}
}
