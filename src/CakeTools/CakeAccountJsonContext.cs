using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace CakeTools;

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonKnownNamingPolicy.Unspecified, WriteIndented = false)]
[JsonSerializable(typeof(Settings))]
[JsonSerializable(typeof(StoredAccount))]
[JsonSerializable(typeof(StoredAccount[]))]
[JsonSerializable(typeof(AccountVault))]
[JsonSerializable(typeof(LegacyStoredAccount))]
[JsonSerializable(typeof(LegacyStoredAccount[]))]
[JsonSerializable(typeof(LegacyAccountVault))]
[GeneratedCode("System.Text.Json.SourceGeneration", "8.0.14.42015")]
internal class CakeAccountJsonContext : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<bool>? _Boolean;

	private JsonTypeInfo<AccountCredential>? _AccountCredential;

	private JsonTypeInfo<AccountVault>? _AccountVault;

	private JsonTypeInfo<LegacyAccountVault>? _LegacyAccountVault;

	private JsonTypeInfo<LegacyStoredAccount>? _LegacyStoredAccount;

	private JsonTypeInfo<LegacyStoredAccount[]>? _LegacyStoredAccountArray;

	private JsonTypeInfo<Settings>? _Settings;

	private JsonTypeInfo<StoredAccount>? _StoredAccount;

	private JsonTypeInfo<StoredAccount[]>? _StoredAccountArray;

	private JsonTypeInfo<Dictionary<string, string>>? _DictionaryStringString;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		PropertyNamingPolicy = null,
		WriteIndented = false
	};

	private static readonly JsonEncodedText PropName_Password = JsonEncodedText.Encode("Password");

	private static readonly JsonEncodedText PropName_Version = JsonEncodedText.Encode("Version");

	private static readonly JsonEncodedText PropName_Accounts = JsonEncodedText.Encode("Accounts");

	private static readonly JsonEncodedText PropName_Id = JsonEncodedText.Encode("Id");

	private static readonly JsonEncodedText PropName_Name = JsonEncodedText.Encode("Name");

	private static readonly JsonEncodedText PropName_Provider = JsonEncodedText.Encode("Provider");

	private static readonly JsonEncodedText PropName_Identifier = JsonEncodedText.Encode("Identifier");

	private static readonly JsonEncodedText PropName_Login = JsonEncodedText.Encode("Login");

	private static readonly JsonEncodedText PropName_RolePreferences = JsonEncodedText.Encode("RolePreferences");

	private static readonly JsonEncodedText PropName_Mode = JsonEncodedText.Encode("Mode");

	private static readonly JsonEncodedText PropName_Email = JsonEncodedText.Encode("Email");

	private static readonly JsonEncodedText PropName_Sauth = JsonEncodedText.Encode("Sauth");

	private static readonly JsonEncodedText PropName_Target = JsonEncodedText.Encode("Target");

	private static readonly JsonEncodedText PropName_EnableProxy = JsonEncodedText.Encode("EnableProxy");

	private static readonly JsonEncodedText PropName_GameId = JsonEncodedText.Encode("GameId");

	public JsonTypeInfo<bool> Boolean => _Boolean ?? (_Boolean = (JsonTypeInfo<bool>)base.Options.GetTypeInfo(typeof(bool)));

	public JsonTypeInfo<AccountCredential> AccountCredential => _AccountCredential ?? (_AccountCredential = (JsonTypeInfo<AccountCredential>)base.Options.GetTypeInfo(typeof(AccountCredential)));

	public JsonTypeInfo<AccountVault> AccountVault => _AccountVault ?? (_AccountVault = (JsonTypeInfo<AccountVault>)base.Options.GetTypeInfo(typeof(AccountVault)));

	public JsonTypeInfo<LegacyAccountVault> LegacyAccountVault => _LegacyAccountVault ?? (_LegacyAccountVault = (JsonTypeInfo<LegacyAccountVault>)base.Options.GetTypeInfo(typeof(LegacyAccountVault)));

	public JsonTypeInfo<LegacyStoredAccount> LegacyStoredAccount => _LegacyStoredAccount ?? (_LegacyStoredAccount = (JsonTypeInfo<LegacyStoredAccount>)base.Options.GetTypeInfo(typeof(LegacyStoredAccount)));

	public JsonTypeInfo<LegacyStoredAccount[]> LegacyStoredAccountArray => _LegacyStoredAccountArray ?? (_LegacyStoredAccountArray = (JsonTypeInfo<LegacyStoredAccount[]>)base.Options.GetTypeInfo(typeof(LegacyStoredAccount[])));

	public JsonTypeInfo<Settings> Settings => _Settings ?? (_Settings = (JsonTypeInfo<Settings>)base.Options.GetTypeInfo(typeof(Settings)));

	public JsonTypeInfo<StoredAccount> StoredAccount => _StoredAccount ?? (_StoredAccount = (JsonTypeInfo<StoredAccount>)base.Options.GetTypeInfo(typeof(StoredAccount)));

	public JsonTypeInfo<StoredAccount[]> StoredAccountArray => _StoredAccountArray ?? (_StoredAccountArray = (JsonTypeInfo<StoredAccount[]>)base.Options.GetTypeInfo(typeof(StoredAccount[])));

	public JsonTypeInfo<Dictionary<string, string>> DictionaryStringString => _DictionaryStringString ?? (_DictionaryStringString = (JsonTypeInfo<Dictionary<string, string>>)base.Options.GetTypeInfo(typeof(Dictionary<string, string>)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)base.Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static CakeAccountJsonContext Default { get; } = new CakeAccountJsonContext(new JsonSerializerOptions(s_defaultOptions));

	protected override JsonSerializerOptions? GeneratedSerializerOptions { get; } = s_defaultOptions;

	private JsonTypeInfo<bool> Create_Boolean(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<bool> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<bool>(options, JsonMetadataServices.BooleanConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<AccountCredential> Create_AccountCredential(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountCredential> jsonTypeInfo))
		{
			JsonObjectInfoValues<AccountCredential> objectInfo = new JsonObjectInfoValues<AccountCredential>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AccountCredential((string)args[0]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AccountCredentialPropInit(options),
				ConstructorParameterMetadataInitializer = AccountCredentialCtorParamInit,
				SerializeHandler = AccountCredentialSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AccountCredentialPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[1];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountCredential),
			Converter = null,
			Getter = (object obj) => ((AccountCredential)obj).Password,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Password",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		return array;
	}

	private void AccountCredentialSerializeHandler(Utf8JsonWriter writer, AccountCredential? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_Password, value.Password);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AccountCredentialCtorParamInit()
	{
		return new JsonParameterInfoValues[1]
		{
			new JsonParameterInfoValues
			{
				Name = "Password",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<AccountVault> Create_AccountVault(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<AccountVault> jsonTypeInfo))
		{
			JsonObjectInfoValues<AccountVault> objectInfo = new JsonObjectInfoValues<AccountVault>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new AccountVault((int)args[0], (StoredAccount[])args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => AccountVaultPropInit(options),
				ConstructorParameterMetadataInitializer = AccountVaultCtorParamInit,
				SerializeHandler = AccountVaultSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] AccountVaultPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountVault),
			Converter = null,
			Getter = (object obj) => ((AccountVault)obj).Version,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<StoredAccount[]> propertyInfo2 = new JsonPropertyInfoValues<StoredAccount[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(AccountVault),
			Converter = null,
			Getter = (object obj) => ((AccountVault)obj).Accounts,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Accounts",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void AccountVaultSerializeHandler(Utf8JsonWriter writer, AccountVault? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_Version, value.Version);
		writer.WritePropertyName(PropName_Accounts);
		StoredAccountArraySerializeHandler(writer, value.Accounts);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] AccountVaultCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Version",
				ParameterType = typeof(int),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "Accounts",
				ParameterType = typeof(StoredAccount[]),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<LegacyAccountVault> Create_LegacyAccountVault(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LegacyAccountVault> jsonTypeInfo))
		{
			JsonObjectInfoValues<LegacyAccountVault> objectInfo = new JsonObjectInfoValues<LegacyAccountVault>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new LegacyAccountVault((int)args[0], (LegacyStoredAccount[])args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => LegacyAccountVaultPropInit(options),
				ConstructorParameterMetadataInitializer = LegacyAccountVaultCtorParamInit,
				SerializeHandler = LegacyAccountVaultSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LegacyAccountVaultPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyAccountVault),
			Converter = null,
			Getter = (object obj) => ((LegacyAccountVault)obj).Version,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Version",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<LegacyStoredAccount[]> propertyInfo2 = new JsonPropertyInfoValues<LegacyStoredAccount[]>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyAccountVault),
			Converter = null,
			Getter = (object obj) => ((LegacyAccountVault)obj).Accounts,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Accounts",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void LegacyAccountVaultSerializeHandler(Utf8JsonWriter writer, LegacyAccountVault? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_Version, value.Version);
		writer.WritePropertyName(PropName_Accounts);
		LegacyStoredAccountArraySerializeHandler(writer, value.Accounts);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] LegacyAccountVaultCtorParamInit()
	{
		return new JsonParameterInfoValues[2]
		{
			new JsonParameterInfoValues
			{
				Name = "Version",
				ParameterType = typeof(int),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "Accounts",
				ParameterType = typeof(LegacyStoredAccount[]),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<LegacyStoredAccount> Create_LegacyStoredAccount(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LegacyStoredAccount> jsonTypeInfo))
		{
			JsonObjectInfoValues<LegacyStoredAccount> objectInfo = new JsonObjectInfoValues<LegacyStoredAccount>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new LegacyStoredAccount((string)args[0], (string)args[1], (string)args[2], (string)args[3], (Settings)args[4], (Dictionary<string, string>)args[5]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => LegacyStoredAccountPropInit(options),
				ConstructorParameterMetadataInitializer = LegacyStoredAccountCtorParamInit,
				SerializeHandler = LegacyStoredAccountSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] LegacyStoredAccountPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Provider,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Provider",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Identifier,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Identifier",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<Settings> propertyInfo5 = new JsonPropertyInfoValues<Settings>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).Login,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Login",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<Dictionary<string, string>> propertyInfo6 = new JsonPropertyInfoValues<Dictionary<string, string>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(LegacyStoredAccount),
			Converter = null,
			Getter = (object obj) => ((LegacyStoredAccount)obj).RolePreferences,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RolePreferences",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void LegacyStoredAccountSerializeHandler(Utf8JsonWriter writer, LegacyStoredAccount? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_Id, value.Id);
		writer.WriteString(PropName_Name, value.Name);
		writer.WriteString(PropName_Provider, value.Provider);
		writer.WriteString(PropName_Identifier, value.Identifier);
		writer.WritePropertyName(PropName_Login);
		SettingsSerializeHandler(writer, value.Login);
		writer.WritePropertyName(PropName_RolePreferences);
		DictionaryStringStringSerializeHandler(writer, value.RolePreferences);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] LegacyStoredAccountCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Provider",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Identifier",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Login",
				ParameterType = typeof(Settings),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "RolePreferences",
				ParameterType = typeof(Dictionary<string, string>),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<LegacyStoredAccount[]> Create_LegacyStoredAccountArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<LegacyStoredAccount[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<LegacyStoredAccount[]> collectionInfo = new JsonCollectionInfoValues<LegacyStoredAccount[]>
			{
				ObjectCreator = null,
				SerializeHandler = LegacyStoredAccountArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void LegacyStoredAccountArraySerializeHandler(Utf8JsonWriter writer, LegacyStoredAccount[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			LegacyStoredAccountSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<Settings> Create_Settings(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Settings> jsonTypeInfo))
		{
			JsonObjectInfoValues<Settings> objectInfo = new JsonObjectInfoValues<Settings>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new Settings((int)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4], (bool)args[5], (string)args[6]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => SettingsPropInit(options),
				ConstructorParameterMetadataInitializer = SettingsCtorParamInit,
				SerializeHandler = SettingsSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] SettingsPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[7];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Mode,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Mode",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Email,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Email",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Password,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Password",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Sauth,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Sauth",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).Target,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Target",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<bool> propertyInfo6 = new JsonPropertyInfoValues<bool>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).EnableProxy,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "EnableProxy",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		JsonPropertyInfoValues<string> propertyInfo7 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(Settings),
			Converter = null,
			Getter = (object obj) => ((Settings)obj).GameId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "GameId",
			JsonPropertyName = null
		};
		array[6] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo7);
		return array;
	}

	private void SettingsSerializeHandler(Utf8JsonWriter writer, Settings? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_Mode, value.Mode);
		writer.WriteString(PropName_Email, value.Email);
		writer.WriteString(PropName_Password, value.Password);
		writer.WriteString(PropName_Sauth, value.Sauth);
		writer.WriteString(PropName_Target, value.Target);
		writer.WriteBoolean(PropName_EnableProxy, value.EnableProxy);
		writer.WriteString(PropName_GameId, value.GameId);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] SettingsCtorParamInit()
	{
		return new JsonParameterInfoValues[7]
		{
			new JsonParameterInfoValues
			{
				Name = "Mode",
				ParameterType = typeof(int),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = 0
			},
			new JsonParameterInfoValues
			{
				Name = "Email",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Password",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Sauth",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Target",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = true,
				DefaultValue = ""
			},
			new JsonParameterInfoValues
			{
				Name = "EnableProxy",
				ParameterType = typeof(bool),
				Position = 5,
				HasDefaultValue = true,
				DefaultValue = false
			},
			new JsonParameterInfoValues
			{
				Name = "GameId",
				ParameterType = typeof(string),
				Position = 6,
				HasDefaultValue = true,
				DefaultValue = "4672720965640489723"
			}
		};
	}

	private JsonTypeInfo<StoredAccount> Create_StoredAccount(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<StoredAccount> jsonTypeInfo))
		{
			JsonObjectInfoValues<StoredAccount> objectInfo = new JsonObjectInfoValues<StoredAccount>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new StoredAccount((string)args[0], (string)args[1], (string)args[2], (string)args[3], (AccountCredential)args[4], (Dictionary<string, string>)args[5]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => StoredAccountPropInit(options),
				ConstructorParameterMetadataInitializer = StoredAccountCtorParamInit,
				SerializeHandler = StoredAccountSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] StoredAccountPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Id,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Id",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Name,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Name",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Provider,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Provider",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Identifier,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Identifier",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<AccountCredential> propertyInfo5 = new JsonPropertyInfoValues<AccountCredential>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).Login,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Login",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<Dictionary<string, string>> propertyInfo6 = new JsonPropertyInfoValues<Dictionary<string, string>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(StoredAccount),
			Converter = null,
			Getter = (object obj) => ((StoredAccount)obj).RolePreferences,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "RolePreferences",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void StoredAccountSerializeHandler(Utf8JsonWriter writer, StoredAccount? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_Id, value.Id);
		writer.WriteString(PropName_Name, value.Name);
		writer.WriteString(PropName_Provider, value.Provider);
		writer.WriteString(PropName_Identifier, value.Identifier);
		writer.WritePropertyName(PropName_Login);
		AccountCredentialSerializeHandler(writer, value.Login);
		writer.WritePropertyName(PropName_RolePreferences);
		DictionaryStringStringSerializeHandler(writer, value.RolePreferences);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] StoredAccountCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "Id",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Name",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Provider",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Identifier",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Login",
				ParameterType = typeof(AccountCredential),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "RolePreferences",
				ParameterType = typeof(Dictionary<string, string>),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<StoredAccount[]> Create_StoredAccountArray(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<StoredAccount[]> jsonTypeInfo))
		{
			JsonCollectionInfoValues<StoredAccount[]> collectionInfo = new JsonCollectionInfoValues<StoredAccount[]>
			{
				ObjectCreator = null,
				SerializeHandler = StoredAccountArraySerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateArrayInfo(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void StoredAccountArraySerializeHandler(Utf8JsonWriter writer, StoredAccount[]? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartArray();
		for (int i = 0; i < value.Length; i++)
		{
			StoredAccountSerializeHandler(writer, value[i]);
		}
		writer.WriteEndArray();
	}

	private JsonTypeInfo<Dictionary<string, string>> Create_DictionaryStringString(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<string, string>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<string, string>> collectionInfo = new JsonCollectionInfoValues<Dictionary<string, string>>
			{
				ObjectCreator = () => new Dictionary<string, string>(),
				SerializeHandler = DictionaryStringStringSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, string>, string, string>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void DictionaryStringStringSerializeHandler(Utf8JsonWriter writer, Dictionary<string, string>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		foreach (KeyValuePair<string, string> item in value)
		{
			writer.WriteString(item.Key, item.Value);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<int> Create_Int32(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<int> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<int>(options, JsonMetadataServices.Int32Converter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private JsonTypeInfo<string> Create_String(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<string> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<string>(options, JsonMetadataServices.StringConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	public CakeAccountJsonContext()
		: base(null)
	{
	}

	public CakeAccountJsonContext(JsonSerializerOptions options)
		: base(options)
	{
	}

	private static bool TryGetTypeInfoForRuntimeCustomConverter<TJsonMetadataType>(JsonSerializerOptions options, out JsonTypeInfo<TJsonMetadataType> jsonTypeInfo)
	{
		JsonConverter runtimeConverterForType = GetRuntimeConverterForType(typeof(TJsonMetadataType), options);
		if (runtimeConverterForType != null)
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<TJsonMetadataType>(options, runtimeConverterForType);
			return true;
		}
		jsonTypeInfo = null;
		return false;
	}

	private static JsonConverter? GetRuntimeConverterForType(Type type, JsonSerializerOptions options)
	{
		for (int i = 0; i < options.Converters.Count; i++)
		{
			JsonConverter jsonConverter = options.Converters[i];
			if (jsonConverter != null && jsonConverter.CanConvert(type))
			{
				return ExpandConverter(type, jsonConverter, options, validateCanConvert: false);
			}
		}
		return null;
	}

	private static JsonConverter ExpandConverter(Type type, JsonConverter converter, JsonSerializerOptions options, bool validateCanConvert = true)
	{
		if (validateCanConvert && !converter.CanConvert(type))
		{
			throw new InvalidOperationException($"The converter '{converter.GetType()}' is not compatible with the type '{type}'.");
		}
		if (converter is JsonConverterFactory jsonConverterFactory)
		{
			converter = jsonConverterFactory.CreateConverter(type, options);
			if (converter == null || converter is JsonConverterFactory)
			{
				throw new InvalidOperationException($"The converter '{jsonConverterFactory.GetType()}' cannot return null or a JsonConverterFactory instance.");
			}
		}
		return converter;
	}

	public override JsonTypeInfo? GetTypeInfo(Type type)
	{
		base.Options.TryGetTypeInfo(type, out JsonTypeInfo typeInfo);
		return typeInfo;
	}

	JsonTypeInfo? IJsonTypeInfoResolver.GetTypeInfo(Type type, JsonSerializerOptions options)
	{
		if (type == typeof(bool))
		{
			return Create_Boolean(options);
		}
		if (type == typeof(AccountCredential))
		{
			return Create_AccountCredential(options);
		}
		if (type == typeof(AccountVault))
		{
			return Create_AccountVault(options);
		}
		if (type == typeof(LegacyAccountVault))
		{
			return Create_LegacyAccountVault(options);
		}
		if (type == typeof(LegacyStoredAccount))
		{
			return Create_LegacyStoredAccount(options);
		}
		if (type == typeof(LegacyStoredAccount[]))
		{
			return Create_LegacyStoredAccountArray(options);
		}
		if (type == typeof(Settings))
		{
			return Create_Settings(options);
		}
		if (type == typeof(StoredAccount))
		{
			return Create_StoredAccount(options);
		}
		if (type == typeof(StoredAccount[]))
		{
			return Create_StoredAccountArray(options);
		}
		if (type == typeof(Dictionary<string, string>))
		{
			return Create_DictionaryStringString(options);
		}
		if (type == typeof(int))
		{
			return Create_Int32(options);
		}
		if (type == typeof(string))
		{
			return Create_String(options);
		}
		return null;
	}
}
