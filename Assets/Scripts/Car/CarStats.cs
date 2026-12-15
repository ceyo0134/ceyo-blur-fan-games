using UnityEngine;

namespace CeyoRush
{
    // Her arac modelinin surus ozellikleri ve govde bicimi.
    [System.Serializable]
    public class CarModel
    {
        public string name;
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
        public float SpeedStat { get { return Mathf.InverseLerp(215f, 260f, maxSpeed * 3.6f); } }
        public float AccelStat { get { return Mathf.InverseLerp(15f, 24f, accel); } }
        public float GripStat { get { return Mathf.InverseLerp(5.5f, 9.5f, grip); } }
        public float DurStat { get { return Mathf.InverseLerp(80f, 150f, durability); } }

        public static readonly CarModel[] All =
        {
            new CarModel("KUZGUN R",   238, 19f, 7.6f, 2.15f, 110, 1.0f) { length = 4.5f, roof = 1.3f, spoiler = 1f },
            new CarModel("FIRTINA S",  258, 17f, 6.2f, 2.0f,  90,  0.95f) { length = 4.7f, roof = 1.2f, spoiler = 0.6f, nose = 0.65f },
            new CarModel("GOLGE X",    232, 18.5f, 9.2f, 2.35f, 95, 0.9f) { length = 4.2f, roof = 1.22f, spoiler = 1.2f },
            new CarModel("TANK V8",    226, 16f, 6.8f, 1.95f, 150, 1.35f) { length = 4.8f, width = 2.05f, roof = 1.42f, spoiler = 0f, nose = 0.3f },
            new CarModel("NEON Z",     235, 23.5f, 7.2f, 2.2f, 85, 0.9f) { length = 4.3f, roof = 1.25f, spoiler = 0.8f },
            new CarModel("KASIRGA RS", 248, 20f, 7.9f, 2.15f, 105, 1.05f) { length = 4.6f, roof = 1.27f, spoiler = 1.4f, nose = 0.55f },
        };
    }

    public enum Personality { Agresif, Dengeli, Savunmaci }
}
