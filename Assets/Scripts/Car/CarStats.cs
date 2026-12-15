using UnityEngine;

namespace CeyoRush
{
    // Her arac modelinin surus ozellikleri ve govde bicimi.
    [System.Serializable]
    public class CarModel
    {
        public string name;
        public string asset;     // Resources/Cars altindaki model (Kenney Car Kit, CC0) - yedek
        public string kcar;      // Resources/KCars altindaki Ceyo City araci (varsa bu kullanilir)
        public float maxSpeed;   // m/s
        public float accel;      // m/s^2
        public float grip;       // yanal tutus
        public float steer;      // donus hizi (rad/s)
        public float durability; // can
        public float mass;
        // gorunum
        public float length = 4.4f, width = 1.9f, roof = 1.3f, spoiler = 1f, nose = 0.5f;

        public CarModel(string n, float kmh, float acc, float grip, float steer, float dur, float mass)
        {
            name = n; maxSpeed = kmh / 3.6f; accel = acc; this.grip = grip; this.steer = steer; durability = dur; this.mass = mass;
        }

        // HUD icin 0..1 olcekler
        public float SpeedStat { get { return Mathf.InverseLerp(235f, 320f, maxSpeed * 3.6f); } }
        public float AccelStat { get { return Mathf.InverseLerp(12f, 20f, accel); } }
        public float GripStat { get { return Mathf.InverseLerp(6f, 9.5f, grip); } }
        public float DurStat { get { return Mathf.InverseLerp(80f, 170f, durability); } }

        // grip: yanal tutus (7.6 ~ 1.75g), steer: direksiyon carpani, mass: agirlik carpani (1 = 1250 kg)
        // 14 Ceyo City araci (Sketchfab CC-BY) + 6 Kenney Car Kit araci (CC0)
        public static readonly CarModel[] All =
        {
            // super / spor
            new CarModel("ARROW STRALE",   318, 17f,   8.2f, 2.15f, 95,  0.95f) { kcar = "arrow_strale",   asset = "race-future",      length = 4.6f },
            new CarModel("CORVALLO ROSSO", 305, 16.5f, 8.0f, 2.2f,  100, 1.0f)  { kcar = "corvallo_rosso", asset = "race",             length = 4.5f },
            new CarModel("NISORA KAZE GT", 296, 16f,   8.6f, 2.15f, 115, 1.1f)  { kcar = "nisora_kaze",    asset = "sedan-sports",     length = 4.7f },
            new CarModel("BAVARO M-SPOR",  284, 15.5f, 7.8f, 2.1f,  125, 1.1f)  { kcar = "bavaro_m",       asset = "sedan",            length = 4.8f },
            new CarModel("RUZGAR GT",      290, 18.5f, 7.4f, 2.25f, 90,  0.9f)  { kcar = "t_spor",         asset = "hatchback-sports", length = 4.4f },
            new CarModel("LODOS COUPE",    276, 15f,   7.6f, 2.1f,  110, 1.0f)  { kcar = "t_coupe",        asset = "race",             length = 4.3f },
            // sehir araclari (yaris ayarli)
            new CarModel("SERCE HATCH",    262, 18f,   7.9f, 2.35f, 95,  0.85f) { kcar = "t_hatch",        asset = "hatchback-sports", length = 4.1f },
            new CarModel("PIKOLO",         255, 19f,   7.7f, 2.4f,  85,  0.8f)  { kcar = "t_kompakt",      asset = "hatchback-sports", length = 3.9f },
            new CarModel("SEDAN KLASIK",   268, 15f,   6.9f, 2.0f,  130, 1.15f) { kcar = "t_sedan",        asset = "sedan",            length = 5.0f },
            new CarModel("YOLCU STEYSIN",  262, 14.5f, 6.8f, 2.0f,  135, 1.2f)  { kcar = "t_steyson",      asset = "sedan",            length = 5.0f },
            new CarModel("PATRON SUV",     258, 14f,   6.6f, 1.95f, 150, 1.35f) { kcar = "t_suv",          asset = "suv-luxury",       length = 4.6f },
            new CarModel("DAGCI 4X4",      250, 14.5f, 6.4f, 1.95f, 155, 1.35f) { kcar = "t_arazi",        asset = "suv-luxury",       length = 4.3f },
            new CarModel("BOZKIR PIKAP",   252, 14f,   6.5f, 1.9f,  160, 1.4f)  { kcar = "t_pikap",        asset = "suv-luxury",       length = 5.2f },
            new CarModel("AILE VAN",       245, 13.5f, 6.2f, 1.85f, 170, 1.5f)  { kcar = "t_minivan",      asset = "suv-luxury",       length = 5.3f },
            // Kenney Car Kit
            new CarModel("KUZGUN R",       290, 16.5f, 7.8f, 2.15f, 110, 1.0f)  { asset = "sedan-sports",     length = 4.6f },
            new CarModel("FIRTINA S",      312, 14.5f, 6.8f, 2.0f,  90,  0.95f) { asset = "race-future",      length = 4.8f },
            new CarModel("GOLGE X",        284, 15.5f, 9.2f, 2.35f, 95,  0.9f)  { asset = "race",             length = 4.5f },
            new CarModel("TANK V8",        272, 13.5f, 7.0f, 1.95f, 150, 1.4f)  { asset = "suv-luxury",       length = 4.9f },
            new CarModel("NEON Z",         280, 19.5f, 7.6f, 2.2f,  85,  0.9f)  { asset = "hatchback-sports", length = 4.3f },
            new CarModel("KASIRGA RS",     300, 17f,   8.2f, 2.15f, 105, 1.05f) { asset = "sedan",            length = 4.7f },
        };
    }

    public enum Personality { Agresif, Dengeli, Savunmaci }
}
