using UnityEngine;

// Baslangic oyunu: sahneyi koddan kurar, ekran dugmeleriyle kontrol edilir.
// Yeni oyun yaparken bu dosyayi degistirin ya da yeni scriptler ekleyin.
public class Boot : MonoBehaviour
{
    Rigidbody player;
    Transform cam;
    bool sol, sag, ziplaIstegi;
    int puan;
    Vector3 baslangic = new Vector3(0, 1.5f, 0);

    void Start()
    {
        Application.targetFrameRate = 60;

        var camObj = new GameObject("Kamera");
        camObj.tag = "MainCamera";
        var c = camObj.AddComponent<Camera>();
        c.backgroundColor = new Color(0.45f, 0.7f, 0.95f);
        c.clearFlags = CameraClearFlags.SolidColor;
        cam = camObj.transform;

        var isik = new GameObject("Isik").AddComponent<Light>();
        isik.type = LightType.Directional;
        isik.transform.rotation = Quaternion.Euler(50, -30, 0);

        Kutu("Zemin", new Vector3(0, -0.5f, 0), new Vector3(80, 1, 6), new Color(0.3f, 0.65f, 0.3f));
        for (int i = 1; i <= 6; i++)
            Kutu("Engel" + i, new Vector3(i * 10 - 2, 0.5f, 0), new Vector3(1.5f, 1 + (i % 3), 2), new Color(0.6f, 0.4f, 0.25f));

        for (int i = 0; i < 12; i++)
        {
            var coin = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coin.name = "Coin";
            coin.transform.position = new Vector3(4 + i * 5, 1.5f + (i % 2) * 1.5f, 0);
            coin.transform.localScale = Vector3.one * 0.6f;
            coin.GetComponent<Renderer>().material.color = new Color(1f, 0.85f, 0.1f);
            coin.GetComponent<Collider>().isTrigger = true;
        }

        var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
        p.name = "Oyuncu";
        p.transform.position = baslangic;
        p.GetComponent<Renderer>().material.color = new Color(0.9f, 0.2f, 0.25f);
        player = p.AddComponent<Rigidbody>();
        player.constraints = RigidbodyConstraints.FreezeRotation | RigidbodyConstraints.FreezePositionZ;
        p.AddComponent<CoinToplayici>().sahip = this;
    }

    static void Kutu(string ad, Vector3 pos, Vector3 olcek, Color renk)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = ad;
        g.transform.position = pos;
        g.transform.localScale = olcek;
        g.GetComponent<Renderer>().material.color = renk;
    }

    public void PuanEkle() { puan++; }

    void FixedUpdate()
    {
        if (player == null) return;
        float yon = (sag ? 1 : 0) - (sol ? 1 : 0);
        var v = player.linearVelocity;
        v.x = yon * 7f;
        if (ziplaIstegi && Physics.Raycast(player.position, Vector3.down, 0.7f))
            v.y = 8f;
        ziplaIstegi = false;
        player.linearVelocity = v;
        if (player.position.y < -10) { player.position = baslangic; player.linearVelocity = Vector3.zero; }
    }

    void LateUpdate()
    {
        if (player == null) return;
        var hedef = new Vector3(player.position.x, player.position.y + 2.5f, -12f);
        cam.position = Vector3.Lerp(cam.position, hedef, 8f * Time.deltaTime);
        cam.rotation = Quaternion.Euler(8, 0, 0);
    }

    void OnGUI()
    {
        float h = Screen.height * 0.22f;
        float m = h * 0.2f;
        var stil = new GUIStyle(GUI.skin.button) { fontSize = (int)(h * 0.4f) };
        var yazi = new GUIStyle(GUI.skin.label) { fontSize = (int)(h * 0.35f) };
        GUI.Label(new Rect(m, m, Screen.width, h), "Puan: " + puan, yazi);

        sol = GUI.RepeatButton(new Rect(m, Screen.height - h - m, h, h), "<", stil);
        sag = GUI.RepeatButton(new Rect(m * 2 + h, Screen.height - h - m, h, h), ">", stil);
        if (GUI.RepeatButton(new Rect(Screen.width - h * 1.6f - m, Screen.height - h - m, h * 1.6f, h), "ZIPLA", stil))
            ziplaIstegi = true;
    }
}

public class CoinToplayici : MonoBehaviour
{
    public Boot sahip;
    void OnTriggerEnter(Collider o)
    {
        if (o.name == "Coin") { sahip.PuanEkle(); Destroy(o.gameObject); }
    }
}
