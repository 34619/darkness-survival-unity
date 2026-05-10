// ============================================================
// FloatingText — World-space floating damage numbers
// ============================================================
using System.Collections.Generic;
using UnityEngine;

public class FloatingText : MonoBehaviour
{
    public static FloatingText Instance;

    class FloatEntry
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float timer;
        public float duration = 1.2f;
    }

    List<FloatEntry> entries = new List<FloatEntry>();
    GUIStyle style;

    void Awake()
    {
        Instance = this;
    }

    public static void Show(Vector3 worldPos, string text, Color color)
    {
        if (Instance == null) return;
        Instance.entries.Add(new FloatEntry
        {
            worldPos = worldPos + new Vector3(Random.Range(-0.3f, 0.3f), 0, 0),
            text = text,
            color = color,
            timer = 0
        });
    }

    void Update()
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            entries[i].timer += Time.deltaTime;
            entries[i].worldPos += new Vector3(0, Time.deltaTime * 1.5f, 0);
            if (entries[i].timer >= entries[i].duration)
                entries.RemoveAt(i);
        }
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        foreach (var e in entries)
        {
            float alpha = 1f - (e.timer / e.duration);
            Vector3 screenPos = cam.WorldToScreenPoint(e.worldPos);
            screenPos.y = Screen.height - screenPos.y; // flip Y

            style.normal.textColor = new Color(e.color.r, e.color.g, e.color.b, alpha);
            GUI.Label(new Rect(screenPos.x - 30, screenPos.y - 10, 60, 24), e.text, style);
        }
    }
}
