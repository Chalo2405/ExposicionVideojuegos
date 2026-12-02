using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// HUD de la demo: controles, datos de la fuente observada (distancia, Spatial Blend, Rolloff,
/// Doppler, Spread), gráfico de la curva de atenuación con la posición actual,
/// mezcla de la Reverb Zone y Snapshot activo.
/// F = cambiar de fuente observada, H = ocultar/mostrar HUD.
/// </summary>
public class HUDAudio : MonoBehaviour
{
    public List<AudioSource> fuentesObservables = new List<AudioSource>();
    public KeyCode teclaCambiarFuente = KeyCode.F;
    public KeyCode teclaOcultar = KeyCode.H;

    int indice;
    bool visible = true;
    Transform listener;
    AudioReverbZone[] zonas;
    Texture2D pixel;
    GUIStyle estilo, estiloTitulo, estiloGrande;

    void Start()
    {
        var l = FindFirstObjectByType<AudioListener>();
        if (l != null) listener = l.transform;
        zonas = FindObjectsByType<AudioReverbZone>(FindObjectsSortMode.None);
        pixel = new Texture2D(1, 1);
        pixel.SetPixel(0, 0, Color.white);
        pixel.Apply();
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaOcultar)) visible = !visible;
        if (Input.GetKeyDown(teclaCambiarFuente) && fuentesObservables.Count > 0)
            indice = (indice + 1) % fuentesObservables.Count;
    }

    /// Ganancia aproximada (0..1) que aplica la curva de Rolloff de Unity a una distancia dada.
    public static float Atenuacion(AudioSource s, float d)
    {
        float min = Mathf.Max(0.01f, s.minDistance);
        float max = Mathf.Max(min + 0.01f, s.maxDistance);
        switch (s.rolloffMode)
        {
            case AudioRolloffMode.Linear:
                return Mathf.Clamp01(1f - (d - min) / (max - min));
            case AudioRolloffMode.Custom:
                return Mathf.Clamp01(s.GetCustomCurve(AudioSourceCurveType.CustomRolloff).Evaluate(Mathf.Clamp01(d / max)));
            default: // Logarithmic (inversa: Min/d), deja de atenuar después de Max Distance
                return d <= min ? 1f : min / Mathf.Min(d, max);
        }
    }

    void Estilos()
    {
        if (estilo != null) return;
        estilo = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
        estilo.normal.textColor = Color.white;
        estiloTitulo = new GUIStyle(estilo) { fontSize = 16, fontStyle = FontStyle.Bold };
        estiloGrande = new GUIStyle(estilo) { fontSize = 48, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
    }

    void Caja(Rect r, Color c)
    {
        var prev = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, pixel);
        GUI.color = prev;
    }

    void OnGUI()
    {
        Estilos();
        var gm = GestorMezcla.Instancia;

        if (gm != null && gm.Pausado)
        {
            Caja(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.35f));
            GUI.Label(new Rect(0, Screen.height * 0.4f, Screen.width, 80), "PAUSA  (Snapshot \"Pausa\")", estiloGrande);
        }

        if (!visible)
        {
            GUI.Label(new Rect(10, 10, 300, 24), "H = mostrar HUD", estilo);
            return;
        }

        // ---------------- Controles ----------------
        Caja(new Rect(8, 8, 330, 370), new Color(0, 0, 0, 0.6f));
        GUILayout.BeginArea(new Rect(16, 12, 320, 370));
        GUILayout.Label("Controles", estiloTitulo);
        GUILayout.Label("WASD mover · Shift correr · Clic mirar · Tab soltar ratón", estilo);
        GUILayout.Label("<b><color=#ffd54f>P2 · Audio 3D</color></b>", estilo);
        GUILayout.Label("1  Fuente que orbita al Listener", estilo);
        GUILayout.Label("R  Rolloff: Log → Lineal → Custom", estilo);
        GUILayout.Label("4  Spread 0° / 180°", estilo);
        GUILayout.Label("2  Auto que pasa · 3  Doppler on/off", estilo);
        GUILayout.Label("E  El NPC habla (Rolloff lineal)", estilo);
        GUILayout.Label("<b><color=#4fc3f7>P3 · Reverb y Mixer</color></b>", estilo);
        GUILayout.Label("Camina hacia la cueva (detrás de ti)", estilo);
        GUILayout.Label("P  Snapshot Pausa · K  modo de Ducking", estilo);
        GUILayout.Label("+ / -  VolumenMaster (parámetro expuesto)", estilo);
        GUILayout.Label("<b><color=#ef9a9a>P4 · Mezcla avanzada</color></b>", estilo);
        GUILayout.Label("Pasillo a la derecha-atrás (x = 25)", estilo);
        GUILayout.Label("5  Alarma del pasillo · O  oclusión on/off", estilo);
        GUILayout.Label("F  cambiar fuente observada · H  ocultar", estilo);
        GUILayout.EndArea();

        // ---------------- Fuente observada ----------------
        if (listener == null || fuentesObservables.Count == 0) return;
        var s = fuentesObservables[Mathf.Clamp(indice, 0, fuentesObservables.Count - 1)];
        if (s == null) return;

        float d = Vector3.Distance(s.transform.position, listener.position);
        float att = Atenuacion(s, d);
        float efectiva = Mathf.Lerp(1f, att, s.spatialBlend);

        float x = Screen.width - 348, y = 8, w = 340;
        Caja(new Rect(x, y, w, 390), new Color(0, 0, 0, 0.6f));
        GUILayout.BeginArea(new Rect(x + 8, y + 4, w - 16, 200));
        GUILayout.Label("Fuente: " + s.gameObject.name + (s.isPlaying ? "  <color=#81c784>▶</color>" : "  <color=#e57373>■</color>"), estiloTitulo);
        GUILayout.Label($"Distancia al Listener: <b>{d:0.0} m</b>", estilo);
        GUILayout.Label($"Spatial Blend: {s.spatialBlend:0.00} ({(s.spatialBlend >= 0.99f ? "3D" : s.spatialBlend <= 0.01f ? "2D" : "mixto")})", estilo);
        GUILayout.Label($"Rolloff: <b>{s.rolloffMode}</b>  Min {s.minDistance:0.#} m · Max {s.maxDistance:0.#} m", estilo);
        GUILayout.Label($"Doppler: {s.dopplerLevel:0.0} · Spread: {s.spread:0}°", estilo);
        GUILayout.Label($"Ganancia por distancia: <b>{efectiva * 100f:0}%</b> ({20f * Mathf.Log10(Mathf.Max(efectiva, 0.0001f)):0.0} dB)", estilo);
        GUILayout.EndArea();

        // Gráfico de la curva de rolloff (eje X: 0..Max Distance)
        Rect g = new Rect(x + 16, y + 190, w - 32, 140);
        Caja(g, new Color(1, 1, 1, 0.08f));
        float maxD = Mathf.Max(1f, s.maxDistance);
        int n = 120;
        for (int i = 0; i < n; i++)
        {
            float di = maxD * i / (n - 1);
            float a = Atenuacion(s, di);
            Caja(new Rect(g.x + g.width * i / (n - 1), g.yMax - a * g.height - 1, 2, 2), new Color(1f, 0.84f, 0.3f));
        }
        float minX = g.x + g.width * Mathf.Clamp01(s.minDistance / maxD);
        Caja(new Rect(minX, g.y, 1, g.height), new Color(0.5f, 0.8f, 1f, 0.6f));
        float px = g.x + g.width * Mathf.Clamp01(d / maxD);
        Caja(new Rect(px - 1, g.y, 3, g.height), new Color(1f, 0.3f, 0.3f, 0.9f));
        GUI.Label(new Rect(g.x, g.yMax + 2, 200, 20), "0 m", estilo);
        GUI.Label(new Rect(g.xMax - 70, g.yMax + 2, 80, 20), $"{maxD:0} m", estilo);
        GUI.Label(new Rect(g.x + 4, g.y + 2, 300, 20), "<color=#ffd54f>curva</color> · <color=#80cbff>Min</color> · <color=#ff6b6b>tú</color>", estilo);

        // ---------------- Reverb + Mixer ----------------
        string reverb = "fuera de zonas";
        float mejor = 0f;
        if (zonas != null)
        {
            foreach (var z in zonas)
            {
                if (z == null || !z.isActiveAndEnabled) continue;
                float dz = Vector3.Distance(z.transform.position, listener.position);
                float m = dz <= z.minDistance ? 1f : dz >= z.maxDistance ? 0f : 1f - (dz - z.minDistance) / (z.maxDistance - z.minDistance);
                if (m > mejor) { mejor = m; reverb = $"{z.reverbPreset} {m * 100f:0}%"; }
            }
        }
        GUI.Label(new Rect(x + 8, y + 352, w, 20), $"Reverb Zone: <b>{reverb}</b>", estilo);
        if (gm != null)
            GUI.Label(new Rect(x + 8, y + 370, w, 20),
                $"Snapshot: <b>{gm.SnapshotActual}</b> · Master {gm.VolumenMasterDb:0} dB · Ducking: {(gm.DuckingPorScript ? "script" : "Mixer")}", estilo);
    }
}
