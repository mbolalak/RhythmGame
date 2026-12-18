using System.Collections.Generic;
using UnityEngine;

namespace OsuLowBudget.Gameplay
{
    /// <summary>
    /// Melacak note aktif untuk menerapkan Note Lock (hanya note paling awal yang bisa dipukul).
    /// </summary>
    public static class NoteLockTracker
    {
        private static readonly Dictionary<MonoBehaviour, float> ActiveNoteTimes = new Dictionary<MonoBehaviour, float>();

        /// <summary>
        /// Mendaftarkan note aktif beserta timestamp targetnya.
        /// </summary>
        public static void Register(MonoBehaviour note, float targetTimeMs)
        {
            if (note != null)
            {
                ActiveNoteTimes[note] = targetTimeMs;
            }
        }

        /// <summary>
        /// Menghapus note dari daftar aktif setelah selesai atau dihancurkan.
        /// </summary>
        public static void Unregister(MonoBehaviour note)
        {
            if (note != null)
            {
                ActiveNoteTimes.Remove(note);
            }
        }

        /// <summary>
        /// Mengembalikan true jika tidak ada note aktif lain yang waktunya lebih awal.
        /// </summary>
        public static bool IsEarliestNote(MonoBehaviour note, float targetTimeMs)
        {
            foreach (KeyValuePair<MonoBehaviour, float> entry in ActiveNoteTimes)
            {
                if (entry.Key != null && entry.Key != note && entry.Value < targetTimeMs - 1f)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Membersihkan seluruh catatan note aktif saat beatmap diulang.
        /// </summary>
        public static void ClearAll()
        {
            ActiveNoteTimes.Clear();
        }
    }
}
