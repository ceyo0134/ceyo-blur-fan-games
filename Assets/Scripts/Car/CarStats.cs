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

        // Sinif: 0=A (super), 1=B (spor), 2=C (sehir), 3=D (agir)
        public int Class { get { float k = maxSpeed * 3.6f; if (durability >= 145) return 3; if (k >= 228) return 0; if (k >= 215) return 1; return 2; } }
        public static readonly string[] ClassNames = { "A", "B", "C", "D" };
        public static readonly string[] ClassDesc = { "SÜPER", "SPOR", "ŞEHİR", "AĞIR" };

        // HUD icin 0..1 olcekler
        public float SpeedStat { get { return Mathf.InverseLerp(190f, 242f, maxSpeed * 3.6f); } }
        public float AccelStat { get { return Mathf.InverseLerp(9.5f, 14f, accel); } }
        public float GripStat { get { return Mathf.InverseLerp(6f, 9.5f, grip); } }
        public float DurStat { get { return Mathf.InverseLerp(80f, 170f, durability); } }

        // grip: yanal tutus (7.6 ~ 1.75g), steer: direksiyon carpani, mass: agirlik carpani (1 = 1250 kg)
        // 14 Ceyo City araci + 1 GitHub araci (Sketchfab CC-BY), 4 sinif (A-D)
        public static readonly CarModel[] All =
        {
            // super / spor
            new CarModel("ARROW STRALE",   240, 12.6f,   8.2f, 2.15f, 95,  0.95f) { kcar = "arrow_strale",   asset = "race-future",      length = 4.6f },
            new CarModel("CORVALLO ROSSO", 235, 12.4f, 8.0f, 2.2f,  100, 1.0f)  { kcar = "corvallo_rosso", asset = "race",             length = 4.5f },
            new CarModel("NISORA KAZE GT", 229, 12.1f,   8.6f, 2.15f, 115, 1.1f)  { kcar = "nisora_kaze",    asset = "sedan-sports",     length = 4.7f },
            new CarModel("BAVARO M-SPOR",  222, 11.8f, 7.8f, 2.1f,  125, 1.1f)  { kcar = "bavaro_m",       asset = "sedan",            length = 4.8f },
            new CarModel("RUZGAR GT",      226, 13.4f, 7.4f, 2.25f, 90,  0.9f)  { kcar = "t_spor",         asset = "hatchback-sports", length = 4.4f },
            new CarModel("LODOS COUPE",    218, 11.6f,   7.6f, 2.1f,  110, 1.0f)  { kcar = "t_coupe",        asset = "race",             length = 4.3f },
            // sehir araclari (yaris ayarli)
            new CarModel("SERCE HATCH",    205, 13.0f,   7.9f, 2.35f, 95,  0.85f) { kcar = "t_hatch",        asset = "hatchback-sports", length = 4.1f },
            new CarModel("PIKOLO",         200, 13.5f,   7.7f, 2.4f,  85,  0.8f)  { kcar = "t_kompakt",      asset = "hatchback-sports", length = 3.9f },
            new CarModel("SEDAN KLASIK",   210, 11.2f,   6.9f, 2.0f,  130, 1.15f) { kcar = "t_sedan",        asset = "sedan",            length = 5.0f },
            new CarModel("YOLCU STEYSIN",  206, 10.9f, 6.8f, 2.0f,  135, 1.2f)  { kcar = "t_steyson",      asset = "sedan",            length = 5.0f },
            new CarModel("PATRON SUV",     203, 10.6f,   6.6f, 1.95f, 150, 1.35f) { kcar = "t_suv",          asset = "suv-luxury",       length = 4.6f },
            new CarModel("DAGCI 4X4",      198, 10.8f, 6.4f, 1.95f, 155, 1.35f) { kcar = "t_arazi",        asset = "suv-luxury",       length = 4.3f },
            new CarModel("BOZKIR PIKAP",   199, 10.5f,   6.5f, 1.9f,  160, 1.4f)  { kcar = "t_pikap",        asset = "suv-luxury",       length = 5.2f },
            new CarModel("AILE VAN",       195, 10.2f, 6.2f, 1.85f, 170, 1.5f)  { kcar = "t_minivan",      asset = "suv-luxury",       length = 5.3f },
            // GitHub'tan: Astra G Caravan modeli (Saintsrider CC BY 3.0, proomer34 MIT); logolar ve plaka cikarildi
            new CarModel("ESTATE G",       201, 11.0f,   7.0f, 2.05f, 135, 1.2f)  { kcar = "estate_g",       asset = "sedan",            length = 4.1f },
            // arkadas yapimi ek araclar (sinif sirasi: sehir, agir, spor, super)
            new CarModel("AODI Q2", 204, 10.8f, 7.2f, 2.13f, 135, 1.16f) { kcar = "aodi_q2", asset = "sedan", length = 4.6f },
            new CarModel("AODI B3", 203, 11.2f, 6.8f, 2.14f, 119, 0.90f) { kcar = "aodi_b3", asset = "sedan", length = 4.6f },
            new CarModel("VOLKSGAN GOFE 6", 195, 12.8f, 7.9f, 2.37f, 121, 1.18f) { kcar = "volksgan_gofe_6", asset = "sedan", length = 4.6f },
            new CarModel("VOLKSGAN POLA", 202, 10.7f, 7.0f, 2.15f, 106, 1.09f) { kcar = "volksgan_pola", asset = "sedan", length = 4.6f },
            new CarModel("LORD FIYESTA", 211, 12.7f, 6.7f, 2.12f, 110, 0.95f) { kcar = "lord_fiyesta", asset = "sedan", length = 4.6f },
            new CarModel("YOTAYA COROLLA", 208, 11.7f, 7.6f, 2.11f, 113, 1.05f) { kcar = "yotaya_corolla", asset = "sedan", length = 4.6f },
            new CarModel("NINI COPER", 206, 11.0f, 7.4f, 2.19f, 90, 1.09f) { kcar = "nini_coper", asset = "sedan", length = 4.6f },
            new CarModel("RENOLT KILIO", 203, 11.0f, 7.8f, 2.10f, 111, 0.98f) { kcar = "renolt_kilio", asset = "sedan", length = 4.6f },
            new CarModel("LONDRA TAKS", 207, 13.1f, 6.9f, 2.22f, 129, 1.08f) { kcar = "londra_taks", asset = "sedan", length = 4.6f },
            new CarModel("LANDE RUVER DEFENDER", 196, 10.2f, 6.3f, 1.86f, 168, 1.38f) { kcar = "lande_ruver_defender", asset = "sedan", length = 4.6f },
            new CarModel("LANDE RUVER SPORT", 190, 10.3f, 6.3f, 1.96f, 155, 1.33f) { kcar = "lande_ruver_sport", asset = "sedan", length = 4.6f },
            new CarModel("CHEVLET SILVERADE", 204, 10.3f, 6.7f, 1.99f, 167, 1.36f) { kcar = "chevlet_silverade", asset = "sedan", length = 4.6f },
            new CarModel("LORD RAPKOR", 197, 10.0f, 6.5f, 1.92f, 152, 1.41f) { kcar = "lord_rapkor", asset = "sedan", length = 4.6f },
            new CarModel("LORD EVEREST", 192, 10.7f, 6.5f, 1.93f, 151, 1.49f) { kcar = "lord_everest", asset = "sedan", length = 4.6f },
            new CarModel("LALA NUVA 4X4", 189, 10.9f, 6.8f, 1.98f, 168, 1.36f) { kcar = "lala_nuva_4x4", asset = "sedan", length = 4.6f },
            new CarModel("NERCEDES SPRINT", 201, 9.9f, 6.6f, 1.91f, 152, 1.37f) { kcar = "nercedes_sprint", asset = "sedan", length = 4.6f },
            new CarModel("CALIDDAC ESCADE", 198, 10.9f, 6.8f, 1.90f, 171, 1.48f) { kcar = "caliddac_escade", asset = "sedan", length = 4.6f },
            new CarModel("LORD TRANSER", 200, 10.8f, 6.7f, 1.86f, 160, 1.48f) { kcar = "lord_transer", asset = "sedan", length = 4.6f },
            new CarModel("BMM Z4", 227, 12.3f, 7.6f, 2.15f, 103, 1.10f) { kcar = "bmm_z4", asset = "sedan", length = 4.6f },
            new CarModel("BMM E30", 224, 11.6f, 7.9f, 2.09f, 113, 1.04f) { kcar = "bmm_e30", asset = "sedan", length = 4.6f },
            new CarModel("LORD MUSTARAG", 224, 11.9f, 7.8f, 2.16f, 113, 1.07f) { kcar = "lord_mustarag", asset = "sedan", length = 4.6f },
            new CarModel("LORD SHEL MUSTARAG", 221, 11.4f, 7.5f, 2.19f, 108, 1.11f) { kcar = "lord_shel_mustarag", asset = "sedan", length = 4.6f },
            new CarModel("RISSAN 350S", 227, 12.3f, 7.3f, 2.17f, 123, 1.06f) { kcar = "rissan_350s", asset = "sedan", length = 4.6f },
            new CarModel("YOTAYA GT86", 218, 11.4f, 7.7f, 2.18f, 104, 1.07f) { kcar = "yotaya_gt86", asset = "sedan", length = 4.6f },
            new CarModel("SABURU IMPRES TRX ST", 223, 12.1f, 7.3f, 2.15f, 114, 1.13f) { kcar = "saburu_impres_trx_st", asset = "sedan", length = 4.6f },
            new CarModel("MUTSIBISI EVOL", 218, 12.1f, 7.6f, 2.17f, 118, 1.06f) { kcar = "mutsibisi_evol", asset = "sedan", length = 4.6f },
            new CarModel("HUNDA CRX", 219, 11.9f, 7.9f, 2.21f, 110, 1.07f) { kcar = "hunda_crx", asset = "sedan", length = 4.6f },
            new CarModel("AODI RS6", 220, 12.5f, 7.5f, 2.15f, 129, 1.10f) { kcar = "aodi_rs6", asset = "sedan", length = 4.6f },
            new CarModel("CALIDDAC BTS V", 218, 11.5f, 7.6f, 2.16f, 123, 1.15f) { kcar = "caliddac_bts_v", asset = "sedan", length = 4.6f },
            new CarModel("BMM N3 GT", 217, 11.9f, 7.9f, 2.18f, 104, 1.09f) { kcar = "bmm_n3_gt", asset = "sedan", length = 4.6f },
            new CarModel("PG86 DRIFT", 221, 11.5f, 7.5f, 2.12f, 103, 1.14f) { kcar = "pg86_drift", asset = "sedan", length = 4.6f },
            new CarModel("LAMRGONI AVANTOKAR", 241, 12.8f, 8.0f, 2.19f, 111, 1.04f) { kcar = "lamrgoni_avantokar", asset = "sedan", length = 4.6f },
            new CarModel("LAMRGONI GOLLARD", 246, 13.1f, 8.4f, 2.21f, 89, 1.07f) { kcar = "lamrgoni_gollard", asset = "sedan", length = 4.6f },
            new CarModel("LAMRGONI MURCELA", 231, 13.2f, 8.1f, 2.24f, 104, 1.01f) { kcar = "lamrgoni_murcela", asset = "sedan", length = 4.6f },
            new CarModel("LAMRGONI USUR", 240, 13.0f, 8.6f, 2.23f, 112, 1.01f) { kcar = "lamrgoni_usur", asset = "sedan", length = 4.6f },
            new CarModel("BURGATI CHORIN", 238, 12.7f, 8.0f, 2.19f, 96, 1.04f) { kcar = "burgati_chorin", asset = "sedan", length = 4.6f },
            new CarModel("PORCH 911", 234, 12.3f, 8.3f, 2.14f, 90, 1.10f) { kcar = "porch_911", asset = "sedan", length = 4.6f },
            new CarModel("PORCH 930", 241, 12.4f, 8.2f, 2.12f, 98, 1.04f) { kcar = "porch_930", asset = "sedan", length = 4.6f },
            new CarModel("MATZERATI GRANDTURIS", 247, 12.9f, 8.1f, 2.17f, 92, 1.03f) { kcar = "matzerati_grandturis", asset = "sedan", length = 4.6f },
            new CarModel("NERCEDES SRL", 245, 12.4f, 8.2f, 2.20f, 106, 1.08f) { kcar = "nercedes_srl", asset = "sedan", length = 4.6f },
            new CarModel("TESRA M3", 231, 13.1f, 8.3f, 2.22f, 100, 0.96f) { kcar = "tesra_m3", asset = "sedan", length = 4.6f },
            new CarModel("DOGE CHALLANGAR", 230, 13.0f, 8.6f, 2.17f, 96, 1.05f) { kcar = "doge_challangar", asset = "sedan", length = 4.6f },
            new CarModel("DOGE CHARGAR 69", 244, 12.8f, 8.2f, 2.20f, 90, 0.92f) { kcar = "doge_chargar_69", asset = "sedan", length = 4.6f },
            new CarModel("RISSAN GR35", 240, 12.7f, 8.4f, 2.19f, 102, 1.06f) { kcar = "rissan_gr35", asset = "sedan", length = 4.6f },
            new CarModel("YOTAYA SUPPRRR", 241, 13.1f, 8.2f, 2.20f, 88, 0.98f) { kcar = "yotaya_supprrr", asset = "sedan", length = 4.6f },
            // Ceyo City arac paketi: ek modeller ve govde kitli surumler
            new CarModel("TAURINO FURIA", 244, 12.9f, 8.2f, 2.2f, 100, 1.02f) { kcar = "taurino_furia", asset = "sedan", length = 5.1f },
            new CarModel("MERK KURIER", 186, 10.0f, 6.3f, 1.8f, 175, 1.6f) { kcar = "merk_kurier", asset = "sedan", length = 6.0f },
            new CarModel("ARROW STRALE RS", 244, 12.9f, 8.2f, 2.15f, 95, 0.95f) { kcar = "arrow_strale_kit", asset = "sedan", length = 4.8f },
            new CarModel("BAVARO M-SPOR RS", 226, 12.1f, 7.8f, 2.10f, 125, 1.10f) { kcar = "bavaro_m_kit", asset = "sedan", length = 4.9f },
            new CarModel("CORVALLO ROSSO RS", 239, 12.7f, 8.0f, 2.20f, 100, 1.00f) { kcar = "corvallo_rosso_kit", asset = "sedan", length = 4.7f },
            new CarModel("NISORA KAZE GT RS", 233, 12.4f, 8.6f, 2.15f, 115, 1.10f) { kcar = "nisora_kaze_kit", asset = "sedan", length = 5.0f },
            new CarModel("RUZGAR GT RS", 230, 13.7f, 7.4f, 2.25f, 90, 0.90f) { kcar = "t_spor_kit", asset = "sedan", length = 4.7f },
            new CarModel("LODOS COUPE RS", 222, 11.9f, 7.6f, 2.10f, 110, 1.00f) { kcar = "t_coupe_kit", asset = "sedan", length = 4.5f },
            new CarModel("TAURINO FURIA RS", 248, 13.1f, 8.3f, 2.2f, 100, 1.02f) { kcar = "taurino_furia_kit", asset = "sedan", length = 5.1f },
        };
    }

    public enum Personality { Agresif, Dengeli, Savunmaci }
}
