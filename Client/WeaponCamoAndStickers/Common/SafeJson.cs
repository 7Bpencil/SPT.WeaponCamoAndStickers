// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SevenBoldPencil.Common
{
	public static class SafeJson
	{
		private static JsonSerializerOptions SerializerOptions = new()
        {
            IncludeFields = true,
            IgnoreReadOnlyProperties = true,
			WriteIndented = true,
            Converters =
            {
                new JsonStringEnumConverter()
            }
        };

		public static Result<T> ReadString<T>(string json)
		{
			if (string.IsNullOrWhiteSpace(json))
			{
				return new(new ArgumentException("json string is null or whitespace"));
			}
			try
			{
                var jsonValue = JsonSerializer.Deserialize<T>(json, SerializerOptions);
				return new(jsonValue);
			}
			catch (Exception e)
			{
				return new(e);
			}
		}

		public static Result<T> ReadFile<T>(string filePath)
		{
            if (SafeIO.ReadAllText(filePath).Ok(out var json, out var e))
			{
				return ReadString<T>(json);
			}
            else
			{
				return new(e);
			}
		}

		public static void WriteFileAsync<T>(string filePath, T jsonValue)
		{
            var json = JsonSerializer.Serialize(jsonValue, SerializerOptions);
            SafeIO.WriteAllTextAsync(filePath, json);
		}
	}
}
