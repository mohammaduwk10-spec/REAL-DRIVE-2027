using UnityEngine;
using UnityEngine.UI;

namespace RealDrive
{
    /// <summary>Persistent single-player career wallet, race records and vehicle upgrade data.</summary>
    public sealed class CareerProgression : MonoBehaviour
    {
        const string CreditsKey = "RD_Career_Credits";
        const string WinsKey = "RD_Career_Wins";
        const string BestTimeKey = "RD_Career_BestTime";
        const string EngineKey = "RD_Upgrade_Engine";
        const string GripKey = "RD_Upgrade_Grip";
        const string NitroKey = "RD_Upgrade_Nitro";
        const string TotalRacesKey = "RD_Career_TotalRaces";
        const string PodiumsKey = "RD_Career_Podiums";
        const string SecondPlacesKey = "RD_Career_SecondPlaces";
        const string LastPlaceKey = "RD_Career_LastPlace";
        const string LastTimeKey = "RD_Career_LastTime";
        const string SaveVersionKey = "RD_Career_SaveVersion";
        const int CurrentSaveVersion = 2;

        public Text careerText;
        public Text resultText;

        public static int Credits => Mathf.Max(0, PlayerPrefs.GetInt(CreditsKey, 0));
        public static int Wins => Mathf.Max(0, PlayerPrefs.GetInt(WinsKey, 0));
        public static float BestTime => SafeTime(PlayerPrefs.GetFloat(BestTimeKey, 0f));
        public static int EngineLevel => Mathf.Clamp(PlayerPrefs.GetInt(EngineKey, 0), 0, 5);
        public static int GripLevel => Mathf.Clamp(PlayerPrefs.GetInt(GripKey, 0), 0, 5);
        public static int NitroLevel => Mathf.Clamp(PlayerPrefs.GetInt(NitroKey, 0), 0, 5);
        public static int TotalRaces => Mathf.Max(0, PlayerPrefs.GetInt(TotalRacesKey, 0));
        public static int Podiums => Mathf.Max(0, PlayerPrefs.GetInt(PodiumsKey, 0));
        public static int SecondPlaces => Mathf.Max(0, PlayerPrefs.GetInt(SecondPlacesKey, 0));
        public static int LastPlace => Mathf.Max(0, PlayerPrefs.GetInt(LastPlaceKey, 0));
        public static float LastTime => SafeTime(PlayerPrefs.GetFloat(LastTimeKey, 0f));

        void Awake()
        {
            // Versioned, non-destructive migration: existing career data is retained.
            int savedVersion = PlayerPrefs.GetInt(SaveVersionKey, 0);
            if (savedVersion < CurrentSaveVersion)
            {
                PlayerPrefs.SetInt(SaveVersionKey, CurrentSaveVersion);
                PlayerPrefs.Save();
            }
        }

        void Start() => RefreshLabels();

        static float SafeTime(float value)
        {
            return float.IsNaN(value) || float.IsInfinity(value) || value < 0f ? 0f : value;
        }

        public static void ApplyUpgrades(CarController car)
        {
            if (car == null) return;
            car.motorTorque *= 1f + EngineLevel * .075f;
            car.maxSpeedKmh *= 1f + EngineLevel * .025f;
            car.lateralGripAssist = Mathf.Clamp01(car.lateralGripAssist + GripLevel * .055f);
            car.tractionControl = Mathf.Clamp01(car.tractionControl + GripLevel * .045f);
            car.nitroForce *= 1f + NitroLevel * .12f;
            car.nitroDrainPerSecond *= 1f - NitroLevel * .055f;
        }

        public static int UpgradeCost(int currentLevel) => 180 + currentLevel * 140;

        public static void AddCredits(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(CreditsKey, Credits + amount);
            PlayerPrefs.Save();
            CareerProgression[] profiles = FindObjectsOfType<CareerProgression>();
            for (int i = 0; i < profiles.Length; i++) if (profiles[i] != null) profiles[i].RefreshLabels();
        }

        public static bool TrySpendCredits(int amount)
        {
            if (amount < 0 || Credits < amount) return false;
            PlayerPrefs.SetInt(CreditsKey, Credits - amount);
            PlayerPrefs.Save();
            return true;
        }

        public bool BuyEngineUpgrade() => BuyUpgrade(EngineKey, "ENGINE");
        public bool BuyGripUpgrade() => BuyUpgrade(GripKey, "GRIP");
        public bool BuyNitroUpgrade() => BuyUpgrade(NitroKey, "NITRO");

        bool BuyUpgrade(string key, string label)
        {
            int level = Mathf.Clamp(PlayerPrefs.GetInt(key, 0), 0, 5);
            PlayerPrefs.SetInt(key, level);
            if (level >= 5 || Credits < UpgradeCost(level)) return false;
            PlayerPrefs.SetInt(CreditsKey, Credits - UpgradeCost(level));
            PlayerPrefs.SetInt(key, level + 1);
            PlayerPrefs.Save();
            CarController[] cars = FindObjectsOfType<CarController>();
            for (int i = 0; i < cars.Length; i++) if (cars[i] != null && cars[i].usePlayerInput) cars[i].RefreshCareerUpgrades();
            RefreshLabels();
            if (resultText != null) resultText.text = label + " UPGRADED  •  LEVEL " + (level + 1) + "\nUPGRADE ACTIVE";
            return true;
        }

        public void CompleteRace(float raceTime, int finishingPlace, int challengeBonus = 0)
        {
            // Reject invalid result data instead of corrupting the persistent profile.
            if (finishingPlace < 1) finishingPlace = 1;
            raceTime = SafeTime(raceTime);
            int baseReward = finishingPlace == 1 ? 300 : finishingPlace == 2 ? 180 : 100;
            int safeBonus = Mathf.Clamp(challengeBonus, 0, 1000);
            int reward = baseReward + safeBonus;
            PlayerPrefs.SetInt(CreditsKey, Credits + reward);
            PlayerPrefs.SetInt(TotalRacesKey, TotalRaces + 1);
            if (finishingPlace == 1)
            {
                PlayerPrefs.SetInt(WinsKey, Wins + 1);
                PlayerPrefs.SetInt(PodiumsKey, Podiums + 1);
            }
            else if (finishingPlace == 2)
            {
                PlayerPrefs.SetInt(PodiumsKey, Podiums + 1);
                PlayerPrefs.SetInt(SecondPlacesKey, SecondPlaces + 1);
            }
            PlayerPrefs.SetInt(LastPlaceKey, finishingPlace);
            PlayerPrefs.SetFloat(LastTimeKey, raceTime);
            if (raceTime > 0f && (BestTime <= 0f || raceTime < BestTime)) PlayerPrefs.SetFloat(BestTimeKey, raceTime);
            PlayerPrefs.Save();
            CarController[] cars = FindObjectsOfType<CarController>();
            for (int i = 0; i < cars.Length; i++) if (cars[i] != null && cars[i].usePlayerInput) cars[i].RefreshCareerUpgrades();
            RefreshLabels();
            if (resultText != null)
                resultText.text = "RACE COMPLETE  •  P" + finishingPlace + "\n+" + baseReward + " RACE  +" + safeBonus + " BONUS";
        }

        public void RefreshLabels()
        {
            if (careerText == null) return;
            string best = BestTime <= 0f ? "--:--.-" : FormatTime(BestTime);
            careerText.text = "CREDITS  " + Credits + "     WINS  " + Wins + "     BEST  " + best +
                "\nRACES  " + TotalRaces + "     PODIUMS  " + Podiums + "     2ND PLACES  " + SecondPlaces;
        }

        static string FormatTime(float seconds)
        {
            int minutes = Mathf.FloorToInt(seconds / 60f);
            return minutes.ToString("00") + ":" + (seconds % 60f).ToString("00.0");
        }
    }
}
