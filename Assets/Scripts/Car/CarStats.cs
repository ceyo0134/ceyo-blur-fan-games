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
        public float SpeedStat { get { return Mathf.InverseLerp(240f, 320f, maxSpeed * 3.6f); } }
        public float AccelStat { get { return Mathf.InverseLerp(12f, 20f, accel); } }
        public float GripStat { get { return Mathf.InverseLerp(6f, 9.5f, grip); } }
        public float DurStat { get { return Mathf.InverseLerp(80f, 150f, durability); } }

        // grip: yanal tutus (7.6 ~ 1.75g), steer: direksiyon carpani, mass: agirlik carpani (1 = 1250 kg)
        public static readonly CarModel[] All =
        {
            new CarModel("ARROW STRALE",   318, 17f,   8.2f, 2.15f, 95,  0.95f) { kcar = "arrow_strale",   asset = "race-future",      length = 4.6f },
            new CarModel("CORVALLO ROSSO", 305, 16.5f, 8.0f, 2.2f,  100, 1.0f)  { kcar = "corvallo_rosso", asset = "race",             length = 4.5f },
            new CarModel("NISORA KAZE",    296, 16f,   8.6f, 2.15f, 115, 1.1f)  { kcar = "nisora_kaze",    asset = "sedan-sports",     length = 4.7f },
            new CarModel("BAVARO M",       284, 15.5f, 7.8f, 2.1f,  125, 1.1f)  { kcar = "bavaro_m",       asset = "sedan",            length = 4.8f },
            new CarModel("SPOR GT",        290, 18.5f, 7.4f, 2.25f, 90,  0.9f)  { kcar = "t_spor",         asset = "hatchback-sports", length = 4.4f },
            new CarModel("COUPE S",        276, 15f,   7.2f, 2.0f,  145, 1.2f)  { kcar = "t_coupe",        asset = "suv-luxury",       length = 4.4f },
        };
    }

    public enum Personality { Agresif, Dengeli, Savunmaci }
}
