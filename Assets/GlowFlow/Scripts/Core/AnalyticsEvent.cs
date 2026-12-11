using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GlowFlow.Core
{
    /// <summary>
    /// Analitik olayı: ad + düz anahtar/değer parametreleri. Unity'den bağımsızdır;
    /// gerçek SDK (Firebase, GameAnalytics vb.) bağlanınca sadece "sink" değişir, olaylar aynı kalır.
    ///
    /// Olay sözlüğü (README'de de var):
    ///   level_start   level, attempt
    ///   level_win     level, moves, par, stars, hints, continues, seconds
    ///   level_lose    level, moves, progress, seconds
    ///   level_restart level, moves, progress
    ///   continue_used level
    ///   hint_used     level, hints_left
    ///   salon_step    customer, step, cost
    /// </summary>
    public class AnalyticsEvent
    {
        public readonly string Name;
        public readonly List<KeyValuePair<string, object>> Params = new List<KeyValuePair<string, object>>();

        public AnalyticsEvent(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("Olay adı boş olamaz");
            Name = name;
        }

        public AnalyticsEvent With(string key, object value)
        {
            Params.Add(new KeyValuePair<string, object>(key, value));
            return this;
        }

        public object Get(string key)
        {
            foreach (var kv in Params) if (kv.Key == key) return kv.Value;
            return null;
        }

        /// <summary>Tek satırlık JSON (JSON Lines dosyası ve log için). Ek kütüphane gerektirmez.</summary>
        public string ToJson(string sessionId, long unixMillis)
        {
            var sb = new StringBuilder();
            sb.Append("{\"event\":").Append(Quote(Name));
            sb.Append(",\"session\":").Append(Quote(sessionId ?? ""));
            sb.Append(",\"ts\":").Append(unixMillis.ToString(CultureInfo.InvariantCulture));
            foreach (var kv in Params)
            {
                sb.Append(',').Append(Quote(kv.Key)).Append(':');
                AppendValue(sb, kv.Value);
            }
            sb.Append('}');
            return sb.ToString();
        }

        private static void AppendValue(StringBuilder sb, object v)
        {
            if (v == null) { sb.Append("null"); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            if (v is int || v is long || v is short) { sb.Append(Convert.ToInt64(v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is float || v is double)
            {
                double d = Convert.ToDouble(v);
                sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("0.###", CultureInfo.InvariantCulture));
                return;
            }
            sb.Append(Quote(v.ToString()));
        }

        private static string Quote(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
