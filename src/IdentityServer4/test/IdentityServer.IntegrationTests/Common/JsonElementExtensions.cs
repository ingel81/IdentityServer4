// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System.Collections.Generic;
using System.Text.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace IdentityServer.IntegrationTests.Common
{
    /// <summary>
    /// Extension methods for JsonElement to provide compatibility with older IdentityModel API
    /// </summary>
    public static class JsonElementExtensions
    {
        /// <summary>
        /// Converts a JsonElement? to the specified type using Newtonsoft.Json for full compatibility
        /// </summary>
        public static T ToObject<T>(this JsonElement? element)
        {
            if (!element.HasValue)
            {
                return default;
            }

            var json = element.Value.GetRawText();
            return JsonConvert.DeserializeObject<T>(json);
        }

        /// <summary>
        /// Converts a JsonElement to the specified type using Newtonsoft.Json for full compatibility
        /// </summary>
        public static T ToObject<T>(this JsonElement element)
        {
            var json = element.GetRawText();
            return JsonConvert.DeserializeObject<T>(json);
        }

        /// <summary>
        /// Gets a property from a JsonElement? by name and returns it as a JArray for compatibility
        /// </summary>
        public static JArray GetPropertyAsJArray(this JsonElement? element, string propertyName)
        {
            if (!element.HasValue)
            {
                return null;
            }

            if (element.Value.TryGetProperty(propertyName, out var property))
            {
                var json = property.GetRawText();
                return JArray.Parse(json);
            }

            return null;
        }
    }
}
