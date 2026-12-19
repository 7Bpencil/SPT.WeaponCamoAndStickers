// Copyright (c) 2026 7Bpencil
// SPDX-License-Identifier: Apache-2.0

using Newtonsoft.Json;
using System;

namespace SevenBoldPencil.Common
{
	public static class SafeJson
	{
		public static Result<T> ReadString<T>(string json)
		{
			if (string.IsNullOrWhiteSpace(json))
			{
				return new(new ArgumentException("json string is null or whitespace"));
			}
			try
			{
                var jsonValue = JsonConvert.DeserializeObject<T>(json);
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
            var json = JsonConvert.SerializeObject(jsonValue, Formatting.Indented);
            SafeIO.WriteAllTextAsync(filePath, json);
		}
	}
}
