using System.Collections.Generic;

namespace FIY.Models
{
    public class Guide
    {
        public string FirebaseKey { get; set; }
        public string OwnerId { get; set; }
        public string Author { get; set; }
        public string Title { get; set; }
        public string Desc { get; set; }
        public string SafetyTools { get; set; }

        // Legacy plain-text steps — kept so existing guides don't break
        public string Steps { get; set; }

        // New structured steps with per-step images
        public List<GuideStep> StepsList { get; set; } = new List<GuideStep>();

        public string Budget { get; set; }

        // Category — must be one of: Laptop, Desktop, Console, Peripherals, Accessories
        public string Category { get; set; }

        // Always stored as total minutes (int string) — e.g. "90"
        public string Etc { get; set; }

        // Human-readable time — "1h 30m", "45 mins", etc.
        public string EtcDisplay
        {
            get
            {
                if (!int.TryParse(Etc, out int total) || total <= 0)
                    return Etc ?? "-";
                if (total < 60)
                    return $"{total} mins";
                int h = total / 60;
                int m = total % 60;
                return m == 0 ? $"{h}h" : $"{h}h {m}m";
            }
        }

        public int Views { get; set; }
    }
}