using UnityEngine;

// Giris noktasi: sahnede tek bir "Boot" nesnesi bulunur, oyunun tamamini koddan kurar.
public class Boot : MonoBehaviour
{
    void Awake()
    {
        if (CeyoRush.Game.I != null) return;
        var go = new GameObject("CeyoRush");
        go.AddComponent<CeyoRush.Game>();
    }
}
