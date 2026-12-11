using System;
using System.Collections.Generic;
using System.IO;
using GlowFlow.Core;
using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>Analitik olaylarının gideceği yer. Gerçek SDK için bunu uygulayan bir sınıf yazıp Analytics.AddSink ile ekle.</summary>
    public interface IAnalyticsSink
    {
        void Send(AnalyticsEvent e, string json);
    }

    /// <summary>
    /// Oyunun tek analitik giriş noktası. Olaylar (bkz. AnalyticsEvent) şu an iki yere gider:
    ///  - Editor ve development build'de Console'a ([Analytics] ...)
    ///  - Cihazda persistentDataPath/analytics.jsonl dosyasına (satır başına bir JSON; 1 MB'ı geçince .old'a döner)
    /// Faz 2'de Firebase/GameAnalytics gibi bir SDK, IAnalyticsSink olarak eklenir; oyun kodu değişmez.
    /// </summary>
    public static class Analytics
    {
        private static readonly List<IAnalyticsSink> Sinks = new List<IAnalyticsSink>();
        private static bool _initialized;

        public static string SessionId { get; private set; }

        public static void AddSink(IAnalyticsSink sink)
        {
            EnsureInit();
            if (sink != null && !Sinks.Contains(sink)) Sinks.Add(sink);
        }

        public static void Track(AnalyticsEvent e)
        {
            EnsureInit();
            long ts = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            string json = e.ToJson(SessionId, ts);
            foreach (var s in Sinks)
            {
                try { s.Send(e, json); }
                catch (Exception ex) { Debug.LogWarning("Analytics sink hatası: " + ex.Message); }
            }
        }

        private static void EnsureInit()
        {
            if (_initialized) return;
            _initialized = true;
            SessionId = Guid.NewGuid().ToString("N").Substring(0, 12);
            if (Debug.isDebugBuild) Sinks.Add(new ConsoleSink());
            Sinks.Add(new JsonlFileSink(Path.Combine(Application.persistentDataPath, "analytics.jsonl")));
        }

        private class ConsoleSink : IAnalyticsSink
        {
            public void Send(AnalyticsEvent e, string json) { Debug.Log("[Analytics] " + json); }
        }

        private class JsonlFileSink : IAnalyticsSink
        {
            private const long MaxBytes = 1024 * 1024;
            private readonly string _path;

            public JsonlFileSink(string path) { _path = path; }

            public void Send(AnalyticsEvent e, string json)
            {
                var info = new FileInfo(_path);
                if (info.Exists && info.Length > MaxBytes)
                {
                    string old = _path + ".old";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(_path, old);
                }
                File.AppendAllText(_path, json + "\n");
            }
        }
    }
}
