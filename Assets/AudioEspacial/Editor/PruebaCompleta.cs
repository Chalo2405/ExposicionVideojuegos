using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Menú "Audio Espacial → Prueba completa (P2 + P3 + P4)".
/// Revisa la escena contra el temario de la exposición en tres fases:
///   1) Estática: objetos, AudioSources, Mixer, scripts, archivos sin conflictos de Git.
///   2) Física: rayos de oclusión contra las paredes reales de la cueva.
///   3) En Play: Snapshots, entrada a la cueva y oclusión funcionando en tiempo real.
/// El resultado se muestra en la consola y se guarda en PruebaCompleta_resultado.txt (raíz del proyecto).
/// </summary>
[InitializeOnLoad]
public static class PruebaCompleta
{
    const string K_ACTIVA = "PruebaAudio.Activa";
    const string K_BATCH = "PruebaAudio.Batch";
    const string K_RES = "PruebaAudio.Resultados";
    const string ARCHIVO = "PruebaCompleta_resultado.txt";

    static PruebaCompleta()
    {
        EditorApplication.playModeStateChanged += CambioPlay;
    }

    [MenuItem("Audio Espacial/Prueba completa (P2 + P3 + P4)", priority = 20)]
    public static void Ejecutar() => Iniciar(false);

    public static void EjecutarBatch() => Iniciar(true);

    // ------------------------------------------------------------------ registro

    static void R(string estado, string seccion, string texto) =>
        SessionState.SetString(K_RES, SessionState.GetString(K_RES, "") + $"{estado}|{seccion}|{texto}\n");
    static void Ok(string s, string t) => R("OK", s, t);
    static void Falla(string s, string t) => R("FALLA", s, t);
    static void Aviso(string s, string t) => R("AVISO", s, t);
    static void Check(bool c, string s, string ok, string falla) { if (c) Ok(s, ok); else Falla(s, falla); }

    // ------------------------------------------------------------------ fase 1 y 2

    static void Iniciar(bool batch)
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("Detén el Play antes de ejecutar la prueba."); return; }
        if (!batch && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        SessionState.SetString(K_RES, "");
        SessionState.SetBool(K_BATCH, batch);

        if (!File.Exists(ConstruirEscena.RutaEscena))
        {
            Falla("General", "No existe la escena " + ConstruirEscena.RutaEscena);
            Terminar();
            return;
        }
        EditorSceneManager.OpenScene(ConstruirEscena.RutaEscena);

        PruebaGeneral();
        PruebaP2();
        PruebaP3();
        PruebaP4();

        SessionState.SetBool(K_ACTIVA, true);
        EditorApplication.EnterPlaymode();
    }

    static void PruebaGeneral()
    {
        const string S = "General";

        // Conflictos de Git sin resolver
        var archivos = Directory.GetFiles("Assets", "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".unity") || f.EndsWith(".mixer") || f.EndsWith(".cs") || f.EndsWith(".meta") || f.EndsWith(".asset") || f.EndsWith(".mat"))
            .Concat(Directory.GetFiles("ProjectSettings", "*.asset"));
        var conConflicto = archivos.Where(f => File.ReadLines(f).Any(l => l.StartsWith("<<<<<<< ") || l.StartsWith(">>>>>>> "))).ToList();
        Check(conConflicto.Count == 0, S, "Sin marcas de conflicto de Git en el proyecto",
            "Marcas de conflicto de Git en: " + string.Join(", ", conConflicto));

        Check(EditorBuildSettings.scenes.Any(s => s.path == ConstruirEscena.RutaEscena && s.enabled), S,
            "La escena está en Build Settings", "La escena no está en Build Settings");

        int faltantes = 0;
        foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                faltantes += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
        Check(faltantes == 0, S, "Ningún componente con script faltante", $"{faltantes} componente(s) con script faltante (Missing Script)");

        var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(listeners.Length == 1, S, "Hay exactamente 1 AudioListener", $"Hay {listeners.Length} AudioListener (debe haber 1)");
        if (listeners.Length == 1)
            Check(listeners[0].GetComponent<Camera>() != null, S, "El AudioListener está en la cámara del jugador", "El AudioListener no está en la cámara");

        var sinClip = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(a => a.clip == null && a.GetComponent<JugadorPrimeraPersona>() == null).Select(a => a.name).ToList();
        Check(sinClip.Count == 0, S, "Todos los AudioSource tienen clip asignado", "AudioSource sin clip: " + string.Join(", ", sinClip));

        var sinGrupo = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(a => a.outputAudioMixerGroup == null).Select(a => a.name).ToList();
        Check(sinGrupo.Count == 0, S, "Todos los AudioSource salen por un grupo del Mixer", "AudioSource sin grupo de Mixer: " + string.Join(", ", sinGrupo));
    }

    static AudioSource Fuente(string nombre, string seccion)
    {
        var go = GameObject.Find(nombre);
        var a = go != null ? go.GetComponent<AudioSource>() : null;
        if (a == null) Falla(seccion, $"No se encontró '{nombre}' con AudioSource");
        return a;
    }

    static void PruebaP2()
    {
        const string S = "P2 Audio 3D";

        var orb = Fuente("P2_FuenteOrbital", S);
        if (orb != null)
        {
            Check(orb.spatialBlend >= 0.99f, S, "Fuente orbital 100 % 3D (Spatial Blend = 1)", "La fuente orbital no es 3D");
            Check(orb.GetComponent<OrbitaFuente>() != null, S, "Mini demo: fuente que orbita al Listener (tecla 1)", "Falta OrbitaFuente en la fuente orbital");
            Check(orb.maxDistance > orb.minDistance, S, $"Curva de Rolloff válida (Min {orb.minDistance} / Max {orb.maxDistance})", "Min Distance >= Max Distance en la fuente orbital");
        }

        var auto = Fuente("P2_Auto", S);
        if (auto != null)
        {
            Check(auto.dopplerLevel > 0f, S, $"Auto con Doppler (Doppler Level {auto.dopplerLevel})", "El auto tiene Doppler Level 0");
            Check(auto.spatialBlend >= 0.99f, S, "Auto 3D", "El auto no es 3D");
            Check(auto.GetComponent<AutoDoppler>() != null, S, "Auto que pasa (teclas 2 y 3)", "Falta AutoDoppler");
            Check(auto.spread >= 0f, S, $"Spread configurado ({auto.spread}°)", "Spread inválido");
        }

        var npc = Fuente("P2_NPC", S);
        if (npc != null)
        {
            Check(npc.rolloffMode == AudioRolloffMode.Linear, S, "NPC con Rolloff LINEAL", $"El NPC usa {npc.rolloffMode} (el temario pide lineal)");
            Check(npc.spatialBlend >= 0.99f, S, "NPC 3D", "El NPC no es 3D");
            Check(npc.GetComponent<NPCHablante>() != null, S, "NPC habla con la tecla E", "Falta NPCHablante");
            Check(npc.outputAudioMixerGroup != null && npc.outputAudioMixerGroup.name == "Voces", S, "Voz del NPC enrutada al grupo Voces", "La voz del NPC no va al grupo Voces (el ducking no funcionaría)");
        }

        var hud = Object.FindFirstObjectByType<HUDAudio>();
        Check(hud != null && hud.fuentesObservables.Count > 0, S, "HUD con curva de Rolloff en pantalla", "Falta el HUD o no tiene fuentes observables");
    }

    static void PruebaP3()
    {
        const string S = "P3 Reverb y Mixer";

        var zonaCueva = GameObject.Find("P3_ReverbZone_Cueva")?.GetComponent<AudioReverbZone>();
        Check(zonaCueva != null, S, "Audio Reverb Zone de la cueva", "Falta la Reverb Zone de la cueva");
        if (zonaCueva != null)
            Check(zonaCueva.maxDistance > zonaCueva.minDistance, S,
                $"Reverb Zone con transición (preset {zonaCueva.reverbPreset}, Min {zonaCueva.minDistance} / Max {zonaCueva.maxDistance})",
                "La Reverb Zone no tiene zona de transición (Min >= Max)");

        foreach (var n in new[] { "P3_Musica (2D)", "P3_Viento exterior (2D)" })
        {
            var a = Fuente(n, S);
            if (a != null)
                Check(a.spatialBlend <= 0.01f && a.reverbZoneMix <= 0.01f, S, $"{n}: 2D y sin reverb", $"{n}: debería ser 2D y con Reverb Zone Mix 0");
        }

        var gm = Object.FindFirstObjectByType<GestorMezcla>();
        Check(gm != null, S, "GestorMezcla presente", "Falta GestorMezcla");
        if (gm == null) return;
        AudioMixer m = gm.mixer;
        Check(m != null, S, "Audio Mixer asignado", "GestorMezcla no tiene Mixer asignado");
        if (m == null) return;

        foreach (var g in new[] { "Master", "Musica", "Voces", "SFX", "Ambiente" })
            Check(m.FindMatchingGroups(g).Any(x => x.name == g), S, $"Grupo del Mixer: {g}", $"Falta el grupo {g}");

        Check(gm.snapshotNormal != null && gm.snapshotPausa != null && gm.snapshotCueva != null, S,
            "Snapshots Normal / Pausa / Cueva asignados", "Faltan Snapshots en GestorMezcla");

        foreach (var p in new[] { "VolumenMaster", "VolumenMusica", "VolumenSFX", "CorteMusica", "NivelEnvioDucking" })
            Check(m.GetFloat(p, out _), S, $"Parámetro expuesto: {p}", $"Falta el parámetro expuesto {p}");

        string ruta = AssetDatabase.GetAssetPath(m);
        string texto = File.ReadAllText(ruta);
        bool duck = texto.Contains("m_EffectName: Duck Volume");
        var send = Regex.Match(texto, @"m_EffectName: Send[\s\S]*?m_SendTarget: \{fileID: (-?\d+)\}");
        bool sendOk = send.Success && send.Groups[1].Value != "0";
        Check(duck && sendOk, S, "Ducking: Send de Voces → Duck Volume de Musica", "El ducking no está conectado (falta Duck Volume o el Send no tiene destino)");
        Check(texto.Contains("m_EffectName: Lowpass Simple"), S, "Efecto Lowpass en el Mixer (Snapshot Pausa)", "Falta el efecto Lowpass");
    }

    static void PruebaP4()
    {
        const string S = "P4 Mezcla avanzada";

        var oclusiones = Object.FindObjectsByType<OclusionAudio>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Check(oclusiones.Length > 0, S, $"Oclusión implementada en {oclusiones.Length} fuente(s): " + string.Join(", ", oclusiones.Select(o => o.name)),
            "No hay ninguna fuente con oclusión (OclusionAudio)");

        foreach (var o in oclusiones)
        {
            Check(o.GetComponent<AudioLowPassFilter>() != null, S, $"{o.name}: tiene Audio Low Pass Filter", $"{o.name}: falta Audio Low Pass Filter");
            int mask = o.paredes.value;
            if (mask == 0) { Falla(S, $"{o.name}: la máscara de paredes está vacía (el rayo nunca chocará)"); continue; }

            int paredes = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
                .Count(c => ((1 << c.gameObject.layer) & mask) != 0 && !c.isTrigger);
            Check(paredes >= 3, S, $"{o.name}: {paredes} paredes con collider en la capa de oclusión", $"{o.name}: solo {paredes} collider(s) en la capa de oclusión");

            // Rayos reales contra la geometría de la escena
            if (!PuntosPrueba(o.name, out Vector3 dentro, out Vector3 fuera1, out Vector3 fuera2, out string lugar))
            {
                Aviso(S, $"{o.name}: no hay puntos de prueba definidos para comprobar su oclusión con rayos");
                continue;
            }
            Physics.SyncTransforms();
            Vector3 f = o.transform.position;
            bool bDentro = Physics.Linecast(f, dentro, mask, QueryTriggerInteraction.Ignore);
            bool bFuera = Physics.Linecast(f, fuera1, mask, QueryTriggerInteraction.Ignore) && Physics.Linecast(f, fuera2, mask, QueryTriggerInteraction.Ignore);
            Check(!bDentro, S, $"{o.name}: sin oclusión dentro {De(lugar)} (rayo libre)", $"{o.name}: el rayo choca aunque el jugador esté dentro {De(lugar)}");
            Check(bFuera, S, $"{o.name}: con oclusión detrás de las paredes {De(lugar)} (rayo bloqueado)", $"{o.name}: el rayo NO choca detrás de las paredes {De(lugar)}");
        }

        var zonas = Object.FindObjectsByType<AudioReverbZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var otras = zonas.Where(z => z.name != "P3_ReverbZone_Cueva").ToList();
        Check(otras.Count > 0, S,
            "Demo integradora: Reverb Zone adicional (pasillo): " + string.Join(", ", otras.Select(z => $"{z.name} [{z.reverbPreset}]")),
            "Demo integradora: falta el PASILLO con su propia Audio Reverb Zone (solo existe la de la cueva)");

        string spat = AudioSettings.GetSpatializerPluginName();
        bool algunaSpat = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(a => a.spatialize);
        if (!string.IsNullOrEmpty(spat) && algunaSpat) Ok(S, $"Spatializer HRTF activo: {spat}");
        else Aviso(S, "No hay spatializer HRTF (Resonance/Steam Audio) configurado. Es válido si se explica solo con diapositivas.");
    }

    /// Puntos del jugador (altura de oído) para probar la oclusión de cada fuente conocida.
    static bool PuntosPrueba(string fuente, out Vector3 dentro, out Vector3 fuera1, out Vector3 fuera2, out string lugar)
    {
        switch (fuente)
        {
            case "P3_Goteo":
                dentro = new Vector3(0f, 1.6f, -40f);    // interior de la cueva
                fuera1 = new Vector3(0f, 1.6f, -56f);    // detrás de la pared del fondo
                fuera2 = new Vector3(15f, 1.6f, -40f);   // al costado, detrás de la pared derecha
                lugar = "la cueva";
                return true;
            case "P4_Alarma":
                dentro = new Vector3(25f, 1.6f, -18f);   // dentro del pasillo
                fuera1 = new Vector3(18f, 1.6f, -30f);   // fuera, junto a la pared izquierda
                fuera2 = new Vector3(32f, 1.6f, -30f);   // fuera, junto a la pared derecha
                lugar = "el pasillo";
                return true;
        }
        dentro = fuera1 = fuera2 = Vector3.zero;
        lugar = "";
        return false;
    }

    static void ComprobarOclusionEnPlay(string seccion, bool dentro)
    {
        foreach (var o in Object.FindObjectsByType<OclusionAudio>(FindObjectsSortMode.None))
        {
            if (!PuntosPrueba(o.name, out _, out _, out _, out string lugar)) continue;
            if (lugarActual != lugar) continue;
            float c = o.GetComponent<AudioLowPassFilter>().cutoffFrequency;
            if (dentro)
                Check(c > 15000f, seccion, $"{o.name}: dentro {De(lugar)} suena claro (corte {c:0} Hz)", $"{o.name}: dentro {De(lugar)} suena tapado (corte {c:0} Hz)");
            else
                Check(c < 3000f, seccion, $"{o.name}: fuera {De(lugar)}, tras la pared, suena tapado (corte {c:0} Hz, volumen reducido)", $"{o.name}: fuera {De(lugar)} NO se aplica oclusión (corte {c:0} Hz)");
        }
    }

    static string lugarActual = "";
    static string De(string lugar) => lugar.StartsWith("el ") ? "del " + lugar.Substring(3) : "de " + lugar;

    // ------------------------------------------------------------------ fase 3 (Play)

    static int paso;
    static double tPaso;
    static float musicaNormal, corteNormal;

    static void CambioPlay(PlayModeStateChange s)
    {
        if (!SessionState.GetBool(K_ACTIVA, false)) return;
        if (s == PlayModeStateChange.EnteredPlayMode)
        {
            paso = 0;
            tPaso = EditorApplication.timeSinceStartup;
            EditorApplication.update += PasoPlay;
        }
        else if (s == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(K_ACTIVA, false);
            Terminar();
        }
    }

    static bool Espera(double seg) => EditorApplication.timeSinceStartup - tPaso >= seg;
    static void Siguiente() { paso++; tPaso = EditorApplication.timeSinceStartup; }

    static void MoverJugador(Vector3 p)
    {
        var j = Object.FindFirstObjectByType<JugadorPrimeraPersona>();
        if (j == null) return;
        var cc = j.GetComponent<CharacterController>();
        cc.enabled = false;
        j.transform.position = p;
        cc.enabled = true;
    }

    static void PasoPlay()
    {
        const string S = "En Play";
        var gm = GestorMezcla.Instancia;
        // Al lanzar Unity por línea de comandos el editor no tiene foco y el bucle de juego puede no avanzar:
        // se fuerza un fotograma en cada tick para que la prueba sea fiable.
        if (EditorApplication.isPaused) EditorApplication.isPaused = false;
        EditorApplication.QueuePlayerLoopUpdate();
        try
        {
            switch (paso)
            {
                case 0:
                    if (!Espera(1.5)) return;
                    Check(gm != null, S, "El juego arranca y GestorMezcla se inicializa", "GestorMezcla no se inicializó en Play");
                    if (gm == null) { paso = 99; return; }
                    R("INFO", S, $"Diagnóstico: frame {Time.frameCount}, t={Time.time:0.0}s, audio {AudioSettings.outputSampleRate} Hz, driver '{AudioSettings.driverCapabilities}'");
                    Check(gm.SnapshotActual == "Normal", S, "Arranca en el Snapshot Normal", $"Arranca en el Snapshot {gm.SnapshotActual}");
                    var musica = GameObject.Find("P3_Musica (2D)")?.GetComponent<AudioSource>();
                    if (AudioSettings.outputSampleRate > 0 && musica != null)
                        Check(musica.isPlaying, S, "La música se reproduce al iniciar", "La música no se está reproduciendo");
                    gm.mixer.GetFloat("VolumenMusica", out musicaNormal);
                    gm.mixer.GetFloat("CorteMusica", out corteNormal);
                    gm.snapshotPausa.TransitionTo(0f);
                    Siguiente();
                    break;

                case 1:
                    if (!Espera(0.5)) return;
                    gm.mixer.GetFloat("VolumenMusica", out float mp);
                    gm.mixer.GetFloat("CorteMusica", out float cp);
                    Check(mp < musicaNormal - 3f && cp < corteNormal * 0.5f, S,
                        $"Snapshot Pausa: música {musicaNormal:0} → {mp:0} dB y Lowpass {corteNormal:0} → {cp:0} Hz",
                        $"Snapshot Pausa no cambia el Mixer (música {musicaNormal:0}→{mp:0} dB, corte {corteNormal:0}→{cp:0} Hz)");
                    gm.snapshotNormal.TransitionTo(0f);
                    MoverJugador(new Vector3(0f, 1f, -40f)); // dentro de la cueva
                    Siguiente();
                    break;

                case 2:
                    if (!Espera(2.0)) return;
                    Check(gm.EnCueva && gm.SnapshotActual == "Cueva", S, "Al entrar a la cueva cambia al Snapshot Cueva", $"Dentro de la cueva el Snapshot es {gm.SnapshotActual}");
                    lugarActual = "la cueva";
                    ComprobarOclusionEnPlay(S, true);
                    MoverJugador(new Vector3(0f, 1f, -56f)); // detrás de la pared del fondo
                    Siguiente();
                    break;

                case 3:
                    if (!Espera(2.0)) return;
                    Check(!gm.EnCueva, S, "Al salir de la cueva vuelve al Snapshot Normal", "Fuera de la cueva sigue en Snapshot Cueva");
                    ComprobarOclusionEnPlay(S, false);
                    if (GameObject.Find("P4_Alarma") == null) { paso = 99; return; }
                    MoverJugador(new Vector3(25f, 1f, -18f)); // dentro del pasillo
                    Siguiente();
                    break;

                case 4:
                    if (!Espera(2.0)) return;
                    {
                        var alarma = GameObject.Find("P4_Alarma").GetComponent<AudioSource>();
                        Check(alarma.isPlaying, S, "La alarma del pasillo se reproduce", "La alarma del pasillo no suena");
                        var l = Object.FindFirstObjectByType<AudioListener>().transform.position;
                        var zona = GameObject.Find("P4_ReverbZone_Pasillo")?.GetComponent<AudioReverbZone>();
                        Check(zona != null && Vector3.Distance(zona.transform.position, l) <= zona.minDistance, S,
                            $"Dentro del pasillo la Reverb Zone ({(zona ? zona.reverbPreset.ToString() : "?")}) está al 100 %",
                            "Dentro del pasillo no se está dentro del radio Min de su Reverb Zone");
                    }
                    Check(gm.EnCueva, S, $"Al entrar al pasillo cambia al Snapshot de interior ({gm.SnapshotActual})", "El pasillo no activa el Snapshot de interior");
                    lugarActual = "el pasillo";
                    ComprobarOclusionEnPlay(S, true);
                    MoverJugador(new Vector3(18f, 1f, -30f)); // fuera, al lado de la pared izquierda
                    Siguiente();
                    break;

                case 5:
                    if (!Espera(2.0)) return;
                    ComprobarOclusionEnPlay(S, false);
                    MoverJugador(new Vector3(0f, 1f, 0f));
                    Siguiente();
                    break;

                default:
                    EditorApplication.update -= PasoPlay;
                    EditorApplication.ExitPlaymode();
                    break;
            }
        }
        catch (System.Exception e)
        {
            Falla(S, "Excepción durante la prueba en Play: " + e.Message);
            EditorApplication.update -= PasoPlay;
            EditorApplication.ExitPlaymode();
        }
    }

    // ------------------------------------------------------------------ informe

    static void Terminar()
    {
        var lineas = SessionState.GetString(K_RES, "").Split('\n').Where(l => l.Length > 0).Select(l => l.Split('|')).ToList();
        int ok = lineas.Count(l => l[0] == "OK"), fallas = lineas.Count(l => l[0] == "FALLA"), avisos = lineas.Count(l => l[0] == "AVISO");

        var sb = new StringBuilder();
        sb.AppendLine("PRUEBA COMPLETA – Audio espacial (P2 + P3 + P4)");
        sb.AppendLine($"Fecha: {System.DateTime.Now:yyyy-MM-dd HH:mm}   Unity {Application.unityVersion}");
        sb.AppendLine($"Resultado: {ok} OK · {fallas} FALLA · {avisos} AVISO  →  {(fallas == 0 ? "TODO CORRECTO" : "HAY COSAS POR CORREGIR")}");
        foreach (var grupo in lineas.GroupBy(l => l[1]))
        {
            sb.AppendLine();
            sb.AppendLine("== " + grupo.Key + " ==");
            foreach (var l in grupo) sb.AppendLine($"  [{l[0]}] {l[2]}");
        }
        File.WriteAllText(ARCHIVO, sb.ToString(), new UTF8Encoding(true));
        if (fallas > 0) Debug.LogError(sb.ToString()); else Debug.Log(sb.ToString());

        if (SessionState.GetBool(K_BATCH, false))
            EditorApplication.Exit(fallas > 0 ? 1 : 0);
        else
            EditorUtility.DisplayDialog("Prueba completa", $"{ok} OK · {fallas} FALLA · {avisos} AVISO\n\nDetalle en la consola y en {ARCHIVO}", "OK");
    }
}
