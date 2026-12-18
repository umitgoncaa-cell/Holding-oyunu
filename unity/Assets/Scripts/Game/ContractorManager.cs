using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HoldingSim.Game
{
    /// <summary>
    /// Müteahhidin para, itibar ve oyun takvimi durumu — sunucuya bağlı sürüm.
    ///
    /// Değerler telefonda tutulmaz: hepsi App.Profile'dan (Supabase) okunur ve yalnızca sunucudaki
    /// işlemlerle değişir. Bu sınıf ekranlara tek bir yerden haber verir (OnStatsUpdated, OnDayChanged)
    /// ve harcama yapan işlemleri sunucuya yollar. Para eklemek ya da düşmek için istemci tarafında
    /// hiçbir yöntem yoktur; bu bilinçli bir güvenlik kuralıdır.
    /// </summary>
    public class ContractorManager : MonoBehaviour
    {
        public static ContractorManager Instance { get; private set; }

        /// <summary>Bir gerçek saat = bir oyun günü</summary>
        public const float RealSecondsPerGameDay = 3600f;

        public double CurrentMoney { get; private set; }
        public double Reputation { get; private set; }
        public double Diamonds { get; private set; }
        public int Level { get; private set; } = 1;
        /// <summary>Personel maaşlarının günlük toplamı (maaşlar gelir toplanırken sunucuda düşülür)</summary>
        public double DailyExpense { get; private set; }

        /// <summary>Oyuncunun hesabı açıldığından beri geçen oyun günü, 1'den başlar</summary>
        public int CurrentDay { get; private set; } = 1;
        /// <summary>Bir sonraki oyun gününe kalan gerçek süre</summary>
        public TimeSpan UntilNextDay { get; private set; }

        public event Action OnStatsUpdated;
        public event Action<int> OnDayChanged;

        DateTime origin = DateTime.UtcNow;
        float tick;

        static readonly string[] Months = { "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };

        void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(this);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Sunucudan gelen son profil ve personel verisiyle durumu günceller</summary>
        public void Sync(JObject profile, JArray staff)
        {
            if (profile == null) return;
            CurrentMoney = Num(profile, "cash");
            Reputation = Num(profile, "reputation");
            Diamonds = Num(profile, "diamonds");
            Level = (int)Num(profile, "level", 1);
            double salaries = 0;
            if (staff != null) foreach (var s in staff) salaries += Num(s, "salary_monthly");
            DailyExpense = salaries / 30.0;
            var created = profile["created_at"];
            if (created != null && created.Type != JTokenType.Null) origin = ((DateTime)created).ToUniversalTime();
            UpdateDay(true);
            OnStatsUpdated?.Invoke();
        }

        void Update()
        {
            tick += Time.unscaledDeltaTime;
            if (tick < 1f) return;
            tick = 0;
            UpdateDay(false);
        }

        void UpdateDay(bool silent)
        {
            double secs = Math.Max(0, (DateTime.UtcNow - origin).TotalSeconds);
            int day = (int)(secs / RealSecondsPerGameDay) + 1;
            UntilNextDay = TimeSpan.FromSeconds(RealSecondsPerGameDay - secs % RealSecondsPerGameDay);
            if (day == CurrentDay) return;
            CurrentDay = day;
            if (!silent) OnDayChanged?.Invoke(day);
        }

        /// <summary>Oyun saati (SS:DD): 1 oyun dakikası = 2,5 gerçek saniye</summary>
        public string GameTime
        {
            get
            {
                int m = (int)((RealSecondsPerGameDay - UntilNextDay.TotalSeconds) / (RealSecondsPerGameDay / 1440f));
                m = Math.Max(0, Math.Min(1439, m));
                return $"{m / 60:00}:{m % 60:00}";
            }
        }

        /// <summary>Oyun takvimi: 1. gün 1 Ocak'tır, her ay 30 gün sayılır</summary>
        public string GameDate
        {
            get
            {
                int d = CurrentDay - 1;
                int month = (d / 30) % 12, dayOfMonth = d % 30 + 1, year = 1 + d / 360;
                return $"{dayOfMonth} {Months[month]}" + (year > 1 ? $" · {year}. yıl" : "");
            }
        }

        /// <summary>Yalnızca arayüz içindir (düğmeyi soluklaştırmak gibi); asıl denetimi sunucu yapar</summary>
        public bool CanAfford(double amount) => CurrentMoney >= amount;

        /// <summary>
        /// Para harcayan bir işlemi sunucuya gönderir. Kasa yetmiyorsa hiç göndermeden uyarır;
        /// başarılı olursa tüm veriyi yeniler (OnStatsUpdated tetiklenir).
        /// </summary>
        public void Spend(string rpc, JObject args, double expectedCost, Action<JToken> onOk = null)
        {
            if (!CanAfford(expectedCost))
            {
                App.I.Toast("Kasada yeterli para yok: " + HoldingSim.UI.UIKit.Full(expectedCost) + " gerekli", true);
                return;
            }
            App.I.Call(rpc, args, r => { onOk?.Invoke(r); App.I.Refresh(); });
        }

        static double Num(JToken t, string key, double d = 0)
        {
            var v = t?[key];
            if (v == null || v.Type == JTokenType.Null) return d;
            try { return (double)v; } catch { return d; }
        }
    }
}
