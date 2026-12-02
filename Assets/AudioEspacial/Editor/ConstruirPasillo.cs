using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// P4 - Agrega a la escena EXISTENTE (sin borrar nada) el pasillo de la demo integradora:
///   - Pasillo de 3 m × 4 m × 30 m con paredes en la capa "ParedAudio" (oclusión).
///   - Audio Reverb Zone con preset Hallway (distinto a la cueva).
///   - Alarma 3D al fondo, con OclusionAudio: dentro del pasillo se oye clara; afuera, tapada.
///   - Zona de Snapshot (interior) reutilizando ZonaSnapshot.
/// Si ya existe "=== P4 · Pasillo ===" lo reemplaza.
/// </summary>
public static class ConstruirPasillo
{
    public const string NombreRaiz = "=== P4 · Pasillo ===";
    public static readonly Vector3 CentroPasillo = new Vector3(25f, 2f, -20f);   // interior: x 23.5..26.5, z -5..-35
    public static readonly Vector3 PosAlarma = new Vector3(25f, 1.8f, -33f);

    [MenuItem("Audio Espacial/P4: Agregar pasillo (demo integradora)", priority = 10)]
    public static void Agregar()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Detén el Play primero."); return; }
        var escena = EditorSceneManager.GetActiveScene();
        if (escena.path != ConstruirEscena.RutaEscena)
            escena = EditorSceneManager.OpenScene(ConstruirEscena.RutaEscena);

        GeneradorAudio.GenerarTodos();   // crea alarma.wav si falta (no pisa los demás clips)

        var viejo = GameObject.Find(NombreRaiz);
        if (viejo != null) Object.DestroyImmediate(viejo);

        int capa = LayerMask.NameToLayer("ParedAudio");
        if (capa < 0) { capa = 0; Debug.LogWarning("No existe la capa ParedAudio: se usará Default."); }

        var raiz = new GameObject(NombreRaiz);

        // ---------------- Geometría ----------------
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/AudioEspacial/Materiales/Pasillo.mat");
        if (mat == null)
        {
            mat = new Material(Shader.Find("Standard")) { color = new Color(0.55f, 0.55f, 0.6f) };
            AssetDatabase.CreateAsset(mat, "Assets/AudioEspacial/Materiales/Pasillo.mat");
        }
        void Pared(string n, Vector3 p, Vector3 s)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.layer = capa;
            go.isStatic = true;
            go.transform.SetParent(raiz.transform, false);
            go.transform.position = p;
            go.transform.localScale = s;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }
        Pared("Pasillo pared izquierda", new Vector3(23f, 2f, -20f), new Vector3(1f, 4f, 30f));
        Pared("Pasillo pared derecha", new Vector3(27f, 2f, -20f), new Vector3(1f, 4f, 30f));
        Pared("Pasillo techo", new Vector3(25f, 4.5f, -20f), new Vector3(5f, 1f, 31f));
        Pared("Pasillo fondo", new Vector3(25f, 2f, -35.5f), new Vector3(5f, 4f, 1f));

        for (int i = 0; i < 3; i++)
        {
            var luz = new GameObject("Luz pasillo " + (i + 1)).AddComponent<Light>();
            luz.type = LightType.Point;
            luz.color = new Color(0.75f, 0.85f, 1f);
            luz.range = 9f;
            luz.intensity = 1.2f;
            luz.transform.SetParent(raiz.transform, false);
            luz.transform.position = new Vector3(25f, 3.6f, -10f - i * 10f);
        }

        // ---------------- Reverb Zone (Hallway) ----------------
        var zona = new GameObject("P4_ReverbZone_Pasillo");
        zona.transform.SetParent(raiz.transform, false);
        zona.transform.position = CentroPasillo;
        var rz = zona.AddComponent<AudioReverbZone>();
        rz.reverbPreset = AudioReverbPreset.Hallway;
        rz.minDistance = 7f;     // casi todo el pasillo con reverb completa
        rz.maxDistance = 15f;    // la transición empieza en la entrada (z ≈ -5)

        // ---------------- Snapshot de interior ----------------
        var zs = new GameObject("P4_ZonaSnapshot_Pasillo").AddComponent<ZonaSnapshot>();
        zs.transform.SetParent(raiz.transform, false);
        zs.transform.position = CentroPasillo;
        zs.tamano = new Vector3(3f, 4f, 30f);

        // ---------------- Alarma 3D con oclusión ----------------
        var alarma = GameObject.CreatePrimitive(PrimitiveType.Cube);
        alarma.name = "P4_Alarma";
        Object.DestroyImmediate(alarma.GetComponent<Collider>());
        alarma.transform.SetParent(raiz.transform, false);
        alarma.transform.position = PosAlarma;
        alarma.transform.localScale = new Vector3(0.6f, 0.4f, 0.3f);
        var matAlarma = AssetDatabase.LoadAssetAtPath<Material>("Assets/AudioEspacial/Materiales/Rojo.mat");
        if (matAlarma != null) alarma.GetComponent<Renderer>().sharedMaterial = matAlarma;

        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(CreadorMixer.Ruta);
        var src = alarma.AddComponent<AudioSource>();
        src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{GeneradorAudio.Carpeta}/alarma.wav");
        src.loop = true;
        src.playOnAwake = true;
        src.volume = 0.45f;
        src.spatialBlend = 1f;
        src.rolloffMode = AudioRolloffMode.Logarithmic;
        src.minDistance = 1.5f;
        src.maxDistance = 35f;
        src.dopplerLevel = 0f;
        src.outputAudioMixerGroup = mixer != null ? mixer.FindMatchingGroups("SFX").FirstOrDefault() : null;

        var oc = alarma.AddComponent<OclusionAudio>();   // añade también el AudioLowPassFilter
        oc.paredes = 1 << capa;
        var alt = alarma.AddComponent<AlternarFuente>();
        alt.tecla = KeyCode.Alpha5;

        // ---------------- HUD ----------------
        var hud = Object.FindFirstObjectByType<HUDAudio>();
        if (hud != null)
        {
            hud.fuentesObservables.RemoveAll(a => a == null);
            hud.fuentesObservables.Add(src);
            EditorUtility.SetDirty(hud);
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("[AudioEspacial] Pasillo de P4 agregado a la escena.");
    }

    /// Para modo batch
    public static void AgregarBatch()
    {
        EditorSceneManager.OpenScene(ConstruirEscena.RutaEscena);
        Agregar();
    }
}
