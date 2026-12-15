using UnityEngine;

namespace CeyoRush
{
    // Her arac modelinin surus ozellikleri ve govde bicimi.
    [System.Serializable]
    public class CarModel
    {
        public string name;
        public string asset;     // Resources/Cars altindaki model (Kenney Car Kit, CC0)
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
            new CarModel("KUZGUN R",   290, 16.5f, 7.8f, 2.15f, 110, 1.0f)  { asset = "sedan-sports",     length = 4.6f },
            new CarModel("FIRTINA S",  318, 14.5f, 6.8f, 2.0f,  90,  0.95f) { asset = "race-future",      length = 4.8f },
            new CarModel("GOLGE X",    284, 15.5f, 9.2f, 2.35f, 95,  0.9f)  { asset = "race",             length = 4.5f },
            new CarModel("TANK V8",    272, 13.5f, 7.0f, 1.95f, 150, 1.4f)  { asset = "suv-luxury",       length = 4.9f },
            new CarModel("NEON Z",     280, 19.5f, 7.6f, 2.2f,  85,  0.9f)  { asset = "hatchback-sports", length = 4.3f },
            new CarModel("KASIRGA RS", 300, 17f,   8.2f, 2.15f, 105, 1.05f) { asset = "sedan",            length = 4.7f },
        };
    }

    public enum Personality { Agresif, Dengeli, Savunmaci }
}
