using UnityEngine;

namespace AILabSim
{
    /// <summary>存档：GameState 序列化为 JSON 存 PlayerPrefs（Android 上即 SharedPreferences）。</summary>
    public static class SaveSystem
    {
        const string Key = "kurisu_ailabsim_save_v1";

        public static bool HasSave => PlayerPrefs.HasKey(Key);

        public static void Save(GameState state)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(state));
            PlayerPrefs.Save();
        }

        public static GameState Load()
        {
            if (!HasSave) return null;
            try
            {
                var s = JsonUtility.FromJson<GameState>(PlayerPrefs.GetString(Key));
                if (s == null || s.Tiers == null || s.Tiers.Count < 3) return null;
                // 补齐目录长度，兼容旧存档
                while (s.GpuCounts.Count < Catalog.Gpus.Length) s.GpuCounts.Add(0);
                while (s.StaffCounts.Count < Catalog.Staff.Length) s.StaffCounts.Add(0);
                return s;
            }
            catch
            {
                return null; // 损坏存档安全回退到新游戏
            }
        }

        public static void Delete()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }
}
