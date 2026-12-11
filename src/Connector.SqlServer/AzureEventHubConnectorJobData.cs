using System;
using System.Collections.Generic;
using CluedIn.Core.Crawling;

namespace CluedIn.Connector.AzureEventHub
{
    public class AzureEventHubConnectorJobData : CrawlJobData
    {
        public AzureEventHubConnectorJobData(IDictionary<string, object> configuration)
        {
            if (configuration == null)
            {
                return;
            }

            ConnectionString = GetValue<string>(configuration, AzureEventHubConstants.KeyName.ConnectionString);
            // Name is optional (see AzureEventHubConstants): when it is absent the connector falls
            // back to the stream's container name, so this must tolerate a missing key rather than
            // relying on the base GetValue<T>.
            Name = GetString(configuration, AzureEventHubConstants.KeyName.Name);
            RoutingKey = GetString(configuration, AzureEventHubConstants.KeyName.RoutingKey);
            CombineMessages = GetBool(configuration, AzureEventHubConstants.KeyName.CombineMessages, false);

            // Clamped to DefaultFlushSize, the buffer's ceiling (a single flush can never exceed it, though it
            // may be less - see AzureEventHubConnector's constructor comment and Buffer.AutoAdjustMaxSize), so
            // batching can only make combined messages smaller than the buffer would otherwise send, never larger.
            BatchSize = Math.Clamp(
                GetPositiveInt(configuration, AzureEventHubConstants.KeyName.BatchSize, AzureEventHubConstants.DefaultBatchSize),
                AzureEventHubConstants.MinBatchSize,
                AzureEventHubConstants.DefaultFlushSize);
        }

        public string ConnectionString { get; set; }

        public string Name { get; set; }

        /// <summary>
        /// Optional per-stream value stamped on every outgoing message as "RoutingKey", so a consumer
        /// reading an event hub shared by several streams can tell which stream a message came from.
        /// Deletes carry no EntityType, so without this they cannot be routed.
        /// </summary>
        public string RoutingKey { get; set; }

        public bool CombineMessages { get; set; }

        public int BatchSize { get; set; }

        // Deliberately not the base class's GetValue<T>: that helper throws on a value it can't convert (e.g. an
        // empty or non-numeric string), whereas these two need to fall back to defaultValue on anything they
        // can't parse - the exact format the UI posts these two fields in wasn't confirmed when they were added.
        private static bool TryGetRawConfigValue(IDictionary<string, object> configuration, string key, out object raw)
        {
            return configuration.TryGetValue(key, out raw) && raw != null;
        }

        // Null for a missing, null or blank value, so an optional field left empty in the UI behaves
        // the same as one that was never posted at all.
        private static string GetString(IDictionary<string, object> configuration, string key)
        {
            if (!TryGetRawConfigValue(configuration, key, out var raw))
            {
                return null;
            }

            var value = raw.ToString();
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        private static bool GetBool(IDictionary<string, object> configuration, string key, bool defaultValue)
        {
            if (!TryGetRawConfigValue(configuration, key, out var raw))
            {
                return defaultValue;
            }

            if (raw is bool b)
            {
                return b;
            }

            return bool.TryParse(raw.ToString(), out var parsed) ? parsed : defaultValue;
        }

        private static int GetPositiveInt(IDictionary<string, object> configuration, string key, int defaultValue)
        {
            if (!TryGetRawConfigValue(configuration, key, out var raw))
            {
                return defaultValue;
            }

            if (raw is int i && i > 0)
            {
                return i;
            }

            return int.TryParse(raw.ToString(), out var parsed) && parsed > 0 ? parsed : defaultValue;
        }

        protected bool Equals(AzureEventHubConnectorJobData other)
        {
            return ConnectionString == other.ConnectionString
                && Name == other.Name
                && RoutingKey == other.RoutingKey
                && CombineMessages == other.CombineMessages
                && BatchSize == other.BatchSize;
        }

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(null, obj))
            {
                return false;
            }

            if (ReferenceEquals(this, obj))
            {
                return true;
            }

            if (obj.GetType() != this.GetType())
            {
                return false;
            }

            return Equals((AzureEventHubConnectorJobData)obj);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(ConnectionString, Name, RoutingKey, CombineMessages, BatchSize);
        }

        public IDictionary<string, object> ToDictionary()
        {
            return new Dictionary<string, object> {
                { AzureEventHubConstants.KeyName.ConnectionString, ConnectionString },
                { AzureEventHubConstants.KeyName.Name, Name },
                { AzureEventHubConstants.KeyName.RoutingKey, RoutingKey },
                { AzureEventHubConstants.KeyName.CombineMessages, CombineMessages },
                { AzureEventHubConstants.KeyName.BatchSize, BatchSize }
            };
        }
    }
}
