using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace CakeTools;

[JsonSourceGenerationOptions(PropertyNameCaseInsensitive = true, PropertyNamingPolicy = JsonKnownNamingPolicy.Unspecified, WriteIndented = false)]
[JsonSerializable(typeof(SessionTokenVault))]
[GeneratedCode("System.Text.Json.SourceGeneration", "8.0.14.42015")]
internal class SessionTokenJson : JsonSerializerContext, IJsonTypeInfoResolver
{
	private JsonTypeInfo<CachedSession>? _CachedSession;

	private JsonTypeInfo<SessionTokenVault>? _SessionTokenVault;

	private JsonTypeInfo<Dictionary<string, CachedSession>>? _DictionaryStringCachedSession;

	private JsonTypeInfo<DateTimeOffset>? _DateTimeOffset;

	private JsonTypeInfo<int>? _Int32;

	private JsonTypeInfo<string>? _String;

	private static readonly JsonSerializerOptions s_defaultOptions = new JsonSerializerOptions
	{
		PropertyNameCaseInsensitive = true,
		PropertyNamingPolicy = null,
		WriteIndented = false
	};

	private static readonly JsonEncodedText PropName_UserId = JsonEncodedText.Encode("UserId");

	private static readonly JsonEncodedText PropName_Token = JsonEncodedText.Encode("Token");

	private static readonly JsonEncodedText PropName_Aid = JsonEncodedText.Encode("Aid");

	private static readonly JsonEncodedText PropName_SdkUserId = JsonEncodedText.Encode("SdkUserId");

	private static readonly JsonEncodedText PropName_ChannelSauth = JsonEncodedText.Encode("ChannelSauth");

	private static readonly JsonEncodedText PropName_SavedAt = JsonEncodedText.Encode("SavedAt");

	private static readonly JsonEncodedText PropName_Version = JsonEncodedText.Encode("Version");

	private static readonly JsonEncodedText PropName_Entries = JsonEncodedText.Encode("Entries");

	public JsonTypeInfo<CachedSession> CachedSession => _CachedSession ?? (_CachedSession = (JsonTypeInfo<CachedSession>)base.Options.GetTypeInfo(typeof(CachedSession)));

	public JsonTypeInfo<SessionTokenVault> SessionTokenVault => _SessionTokenVault ?? (_SessionTokenVault = (JsonTypeInfo<SessionTokenVault>)base.Options.GetTypeInfo(typeof(SessionTokenVault)));

	public JsonTypeInfo<Dictionary<string, CachedSession>> DictionaryStringCachedSession => _DictionaryStringCachedSession ?? (_DictionaryStringCachedSession = (JsonTypeInfo<Dictionary<string, CachedSession>>)base.Options.GetTypeInfo(typeof(Dictionary<string, CachedSession>)));

	public JsonTypeInfo<DateTimeOffset> DateTimeOffset => _DateTimeOffset ?? (_DateTimeOffset = (JsonTypeInfo<DateTimeOffset>)base.Options.GetTypeInfo(typeof(DateTimeOffset)));

	public JsonTypeInfo<int> Int32 => _Int32 ?? (_Int32 = (JsonTypeInfo<int>)base.Options.GetTypeInfo(typeof(int)));

	public JsonTypeInfo<string> String => _String ?? (_String = (JsonTypeInfo<string>)base.Options.GetTypeInfo(typeof(string)));

	public static SessionTokenJson Default { get; } = new SessionTokenJson(new JsonSerializerOptions(s_defaultOptions));

	protected override JsonSerializerOptions? GeneratedSerializerOptions { get; } = s_defaultOptions;

	private JsonTypeInfo<CachedSession> Create_CachedSession(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<CachedSession> jsonTypeInfo))
		{
			JsonObjectInfoValues<CachedSession> objectInfo = new JsonObjectInfoValues<CachedSession>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new CachedSession((string)args[0], (string)args[1], (string)args[2], (string)args[3], (string)args[4], (DateTimeOffset)args[5]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => CachedSessionPropInit(options),
				ConstructorParameterMetadataInitializer = CachedSessionCtorParamInit,
				SerializeHandler = CachedSessionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] CachedSessionPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[6];
		JsonPropertyInfoValues<string> propertyInfo = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CachedSession),
			Converter = null,
			Getter = (object obj) => ((CachedSession)obj).UserId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "UserId",
			JsonPropertyName = null
		};
		array[0] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo);
		JsonPropertyInfoValues<string> propertyInfo2 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CachedSession),
			Converter = null,
			Getter = (object obj) => ((CachedSession)obj).Token,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Token",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		JsonPropertyInfoValues<string> propertyInfo3 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CachedSession),
			Converter = null,
			Getter = (object obj) => ((CachedSession)obj).Aid,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Aid",
			JsonPropertyName = null
		};
		array[2] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo3);
		JsonPropertyInfoValues<string> propertyInfo4 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CachedSession),
			Converter = null,
			Getter = (object obj) => ((CachedSession)obj).SdkUserId,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SdkUserId",
			JsonPropertyName = null
		};
		array[3] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo4);
		JsonPropertyInfoValues<string> propertyInfo5 = new JsonPropertyInfoValues<string>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CachedSession),
			Converter = null,
			Getter = (object obj) => ((CachedSession)obj).ChannelSauth,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "ChannelSauth",
			JsonPropertyName = null
		};
		array[4] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo5);
		JsonPropertyInfoValues<DateTimeOffset> propertyInfo6 = new JsonPropertyInfoValues<DateTimeOffset>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(CachedSession),
			Converter = null,
			Getter = (object obj) => ((CachedSession)obj).SavedAt,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "SavedAt",
			JsonPropertyName = null
		};
		array[5] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo6);
		return array;
	}

	private void CachedSessionSerializeHandler(Utf8JsonWriter writer, CachedSession? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteString(PropName_UserId, value.UserId);
		writer.WriteString(PropName_Token, value.Token);
		writer.WriteString(PropName_Aid, value.Aid);
		writer.WriteString(PropName_SdkUserId, value.SdkUserId);
		writer.WriteString(PropName_ChannelSauth, value.ChannelSauth);
		writer.WriteString(PropName_SavedAt, value.SavedAt);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] CachedSessionCtorParamInit()
	{
		return new JsonParameterInfoValues[6]
		{
			new JsonParameterInfoValues
			{
				Name = "UserId",
				ParameterType = typeof(string),
				Position = 0,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Token",
				ParameterType = typeof(string),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "Aid",
				ParameterType = typeof(string),
				Position = 2,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "SdkUserId",
				ParameterType = typeof(string),
				Position = 3,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "ChannelSauth",
				ParameterType = typeof(string),
				Position = 4,
				HasDefaultValue = false,
				DefaultValue = null
			},
			new JsonParameterInfoValues
			{
				Name = "SavedAt",
				ParameterType = typeof(DateTimeOffset),
				Position = 5,
				HasDefaultValue = false,
				DefaultValue = default(DateTimeOffset)
			}
		};
	}

	private JsonTypeInfo<SessionTokenVault> Create_SessionTokenVault(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<SessionTokenVault> jsonTypeInfo))
		{
			JsonObjectInfoValues<SessionTokenVault> objectInfo = new JsonObjectInfoValues<SessionTokenVault>
			{
				ObjectCreator = null,
				ObjectWithParameterizedConstructorCreator = (object[] args) => new SessionTokenVault((int)args[0], (Dictionary<string, CachedSession>)args[1]),
				PropertyMetadataInitializer = (JsonSerializerContext _) => SessionTokenVaultPropInit(options),
				ConstructorParameterMetadataInitializer = SessionTokenVaultCtorParamInit,
				SerializeHandler = SessionTokenVaultSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateObjectInfo(options, objectInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private static JsonPropertyInfo[] SessionTokenVaultPropInit(JsonSerializerOptions options)
	{
		JsonPropertyInfo[] array = new JsonPropertyInfo[2];
		JsonPropertyInfoValues<int> propertyInfo = new JsonPropertyInfoValues<int>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SessionTokenVault),
			Converter = null,
			Getter = (object obj) => ((SessionTokenVault)obj).Version,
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
		JsonPropertyInfoValues<Dictionary<string, CachedSession>> propertyInfo2 = new JsonPropertyInfoValues<Dictionary<string, CachedSession>>
		{
			IsProperty = true,
			IsPublic = true,
			IsVirtual = false,
			DeclaringType = typeof(SessionTokenVault),
			Converter = null,
			Getter = (object obj) => ((SessionTokenVault)obj).Entries,
			Setter = delegate
			{
				throw new InvalidOperationException("Setting init-only properties is not supported in source generation mode.");
			},
			IgnoreCondition = null,
			HasJsonInclude = false,
			IsExtensionData = false,
			NumberHandling = null,
			PropertyName = "Entries",
			JsonPropertyName = null
		};
		array[1] = JsonMetadataServices.CreatePropertyInfo(options, propertyInfo2);
		return array;
	}

	private void SessionTokenVaultSerializeHandler(Utf8JsonWriter writer, SessionTokenVault? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		writer.WriteNumber(PropName_Version, value.Version);
		writer.WritePropertyName(PropName_Entries);
		DictionaryStringCachedSessionSerializeHandler(writer, value.Entries);
		writer.WriteEndObject();
	}

	private static JsonParameterInfoValues[] SessionTokenVaultCtorParamInit()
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
				Name = "Entries",
				ParameterType = typeof(Dictionary<string, CachedSession>),
				Position = 1,
				HasDefaultValue = false,
				DefaultValue = null
			}
		};
	}

	private JsonTypeInfo<Dictionary<string, CachedSession>> Create_DictionaryStringCachedSession(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<Dictionary<string, CachedSession>> jsonTypeInfo))
		{
			JsonCollectionInfoValues<Dictionary<string, CachedSession>> collectionInfo = new JsonCollectionInfoValues<Dictionary<string, CachedSession>>
			{
				ObjectCreator = () => new Dictionary<string, CachedSession>(),
				SerializeHandler = DictionaryStringCachedSessionSerializeHandler
			};
			jsonTypeInfo = JsonMetadataServices.CreateDictionaryInfo<Dictionary<string, CachedSession>, string, CachedSession>(options, collectionInfo);
			jsonTypeInfo.NumberHandling = null;
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
	}

	private void DictionaryStringCachedSessionSerializeHandler(Utf8JsonWriter writer, Dictionary<string, CachedSession>? value)
	{
		if (value == null)
		{
			writer.WriteNullValue();
			return;
		}
		writer.WriteStartObject();
		foreach (KeyValuePair<string, CachedSession> item in value)
		{
			writer.WritePropertyName(item.Key);
			CachedSessionSerializeHandler(writer, item.Value);
		}
		writer.WriteEndObject();
	}

	private JsonTypeInfo<DateTimeOffset> Create_DateTimeOffset(JsonSerializerOptions options)
	{
		if (!TryGetTypeInfoForRuntimeCustomConverter(options, out JsonTypeInfo<DateTimeOffset> jsonTypeInfo))
		{
			jsonTypeInfo = JsonMetadataServices.CreateValueInfo<DateTimeOffset>(options, JsonMetadataServices.DateTimeOffsetConverter);
		}
		jsonTypeInfo.OriginatingResolver = this;
		return jsonTypeInfo;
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

	public SessionTokenJson()
		: base(null)
	{
	}

	public SessionTokenJson(JsonSerializerOptions options)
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
		if (type == typeof(CachedSession))
		{
			return Create_CachedSession(options);
		}
		if (type == typeof(SessionTokenVault))
		{
			return Create_SessionTokenVault(options);
		}
		if (type == typeof(Dictionary<string, CachedSession>))
		{
			return Create_DictionaryStringCachedSession(options);
		}
		if (type == typeof(DateTimeOffset))
		{
			return Create_DateTimeOffset(options);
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
