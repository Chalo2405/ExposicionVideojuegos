# Demo de Audio Espacial en Unity (P2 + P3)

Proyecto de Unity **6000.3.26f1** (Built-in Render Pipeline, Input clásico).
Escena: `Assets/AudioEspacial/Escenas/DemoAudioEspacial.unity`

## 1. Cómo abrirlo

1. Unity Hub → **Add → Add project from disk** → elige la carpeta `AudioEspacial`.
2. Abre la escena `Assets/AudioEspacial/Escenas/DemoAudioEspacial.unity`.
3. Pulsa **Play**, haz **clic** en la vista Game para mirar con el ratón (Tab suelta el ratón).
4. Usa **audífonos**: así se nota mejor el paneo izquierda/derecha.

> Si alguna vez se rompe algo: menú **Audio Espacial → Construir todo (P2 + P3)** regenera la escena.
> El Mixer y los clips no se sobrescriben si ya existen (borra `Mixer/MezclaPrincipal.mixer` para recrearlo).

## 2. Qué hay en la escena

| Objeto | Qué demuestra | Ajustes clave |
|---|---|---|
| `Jugador / Camara (AudioListener)` | El “oído” de la escena (solo puede haber 1) | — |
| `P2_FuenteOrbital` (esfera amarilla) | Localización (ITD/ILD) y curva de Rolloff | 3D, Logarithmic, Min 1 m / Max 25 m |
| `P2_Auto` (cubo rojo) | Efecto **Doppler** | 3D, Doppler 1, Spread 30°, 90 km/h |
| `P2_NPC` (cápsula azul) | Voz 3D con **Rolloff lineal** | Linear, Min 1 m / Max 15 m → grupo *Voces* |
| `P3_Cueva` + `P3_ReverbZone_Cueva` | **Audio Reverb Zone** (preset Cave) | Min 5 m / Max 12 m |
| `P3_Goteo` | Sonido seco dentro de la cueva: la reverb le agrega la cola | 3D |
| `P3_Musica (2D)` / `P3_Viento exterior (2D)` | Fuentes 2D | Reverb Zone Mix = 0 (no reciben reverb) |
| `P3_ZonaSnapshot_Cueva` | Cambia al Snapshot *Cueva* al entrar | — |
| `Sistema de Audio` | `GestorMezcla` (Snapshots, parámetros, ducking) + `HUDAudio` | — |

### Audio Mixer (`Assets/AudioEspacial/Mixer/MezclaPrincipal.mixer`)

```
Master            (expuesto: VolumenMaster)
├── Musica        Attenuation → Lowpass Simple → Duck Volume   (expuestos: VolumenMusica, CorteMusica)
├── Voces         Attenuation → Send ──────────► Duck Volume de Musica   (expuesto: NivelEnvioDucking)
├── SFX           Attenuation                                  (expuesto: VolumenSFX)
└── Ambiente      Attenuation → Lowpass Simple
```

| Snapshot | Musica | Corte (Lowpass) Musica | Voces / SFX | Ambiente |
|---|---|---|---|---|
| **Normal** | −6 dB | 22000 Hz (sin filtro) | 0 dB | −8 dB |
| **Pausa** | −14 dB | **600 Hz** (sin agudos) | −25 dB | −20 dB, 600 Hz |
| **Cueva** | −12 dB | 22000 Hz | 0 dB | −22 dB, 900 Hz |

Duck Volume: Threshold −35 dB · Ratio 400 % · Attack 80 ms · Release 400 ms.
Ábrelo con **Window → Audio → Audio Mixer** para verlo (y hacer captura para las diapositivas).

## 3. Controles

| Tecla | Acción |
|---|---|
| WASD / Shift / Ratón | Moverse / correr / mirar |
| **1** | Fuente que orbita alrededor del Listener (se acerca y se aleja) |
| **R** | Cambia el Rolloff de la fuente orbital: Logarithmic → Linear → Custom |
| **4** | Spread 0° ↔ 180° de la fuente orbital |
| **2** | Auto que pasa por la carretera |
| **3** | Doppler encendido/apagado (para comparar) |
| **E** | El NPC empieza/deja de hablar |
| **P** | Snapshot **Pausa** (baja la música y filtra los agudos) |
| **K** | Ducking por Mixer ↔ ducking por script |
| **+ / −** | Cambia `VolumenMaster` (parámetro expuesto) en pasos de 3 dB |
| **F** | Cambia la fuente que muestra el HUD (Orbital / Auto / NPC / Goteo) |
| **H** | Oculta el HUD |

El panel derecho del HUD dibuja **la curva de Rolloff** de la fuente observada con una línea roja en tu
distancia actual, la ganancia en % y dB, la mezcla de la Reverb Zone y el Snapshot activo.

## 4. Guion sugerido de la demo

### P2 · Audio 3D (mini demo ≈ 2 min)
1. Selecciona `P2_FuenteOrbital` en la Hierarchy para que el **Inspector** muestre su curva *3D Sound Settings*.
2. Play → tecla **1**. La fuente gira: con audífonos se oye pasar de un oído a otro (**ITD/ILD**).
   El radio va de 1.5 m a 22 m: en el HUD la línea roja recorre la curva y el volumen baja.
3. Tecla **R** para cambiar a *Linear* y luego *Custom*: se ve el cambio de curva en el HUD y en el Inspector.
4. Tecla **4** (Spread 180°): el sonido deja de estar “en un punto” y se ensancha.
5. Apaga con **1**. Pulsa **E** (NPC habla) y **2** (auto). El auto pasa frente al NPC:
   - al acercarse sube el tono, al alejarse baja (**Doppler**). Pulsa **3** en la siguiente pasada para oírlo sin Doppler.
   - aléjate del NPC: al pasar los 15 m su voz desaparece por completo (**rolloff lineal**, llega a 0 en Max Distance).

### P3 · Reverb y Mixer (≈ 2–3 min)
1. Date la vuelta: la cueva está detrás del punto de inicio (≈ 30 m). Camina hacia ella:
   tus **pasos** y el **goteo** ganan cola de reverberación progresivamente (transición entre Max 12 m y Min 5 m).
   Al cruzar la entrada el Snapshot pasa a *Cueva*: el viento exterior baja y se apaga en agudos.
2. Sal de la cueva: todo vuelve a *Normal* con transición suave.
3. Pulsa **P**: Snapshot *Pausa* → música más baja y “apagada” (Lowpass 600 Hz). Pulsa **P** otra vez.
4. Abre el Audio Mixer en el editor mientras juegas y pulsa **E**: la música baja sola cuando habla el NPC
   (**Ducking**: Send de *Voces* → Duck Volume en *Musica*). Con **K** se muestra la alternativa por script.
5. Pulsa **+ / −**: cambia `VolumenMaster` vía `AudioMixer.SetFloat()` (parámetro expuesto).

> Tip: en la ventana del Audio Mixer activa **Edit in Play Mode** para mover faders en vivo.

## 5. Capturas recomendadas para tus diapositivas

- Inspector de `P2_NPC` → *3D Sound Settings* (curva lineal, Min 1 / Max 15).
- Inspector de `P2_FuenteOrbital` en Logarithmic vs. Custom.
- Inspector de `P2_Auto` mostrando Doppler Level y Spread.
- Vista Scene con `P3_ReverbZone_Cueva` seleccionado (se ven las esferas Min/Max).
- Ventana Audio Mixer: grupos, Snapshots, efectos (Lowpass, Duck Volume, Send) y la lista **Exposed Parameters**.
- El HUD con la curva de rolloff en pantalla.

## 6. Código (por si te preguntan)

| Script | Tema |
|---|---|
| `Scripts/OrbitaFuente.cs` | Mini demo de rolloff / localización, `SetCustomCurve()` |
| `Scripts/AutoDoppler.cs` | Movimiento del auto, `dopplerLevel` |
| `Scripts/NPCHablante.cs` | Voz del NPC |
| `Scripts/GestorMezcla.cs` | `snapshot.TransitionTo()`, `mixer.SetFloat()/ClearFloat()`, ducking por script |
| `Scripts/ZonaSnapshot.cs` | Cambio de Snapshot al entrar a la cueva |
| `Scripts/HUDAudio.cs` | Fórmula de atenuación de cada modo de Rolloff y HUD |
| `Editor/*.cs` | Generan clips, Mixer y escena (no hace falta mostrarlos) |

Frase útil sobre **parámetros expuestos**: cuando un script hace `SetFloat()` sobre un parámetro, ese parámetro deja
de obedecer a los Snapshots hasta que se llama `ClearFloat()`. Por eso el script usa `ClearFloat` al volver al ducking del Mixer.

## 7. Clips de audio

Los clips de `Assets/AudioEspacial/Audio` son **sintéticos** (generados por código) para no depender de descargas.
Puedes reemplazar cualquiera con un archivo del **mismo nombre** (mejor en mono). Recomendado:
- `voz.wav`: graba tu propia voz unos 5–10 s (queda mucho más natural que la voz sintética).
- `motor.wav`: un loop de motor de freesound.org (revisa la licencia).

## 8. Para el compañero de P4

- Trabajen sobre esta **misma escena**. Pásenle la carpeta del proyecto **sin** `Library/`, `Temp/`, `Logs/` ni `UserSettings/` (Unity las regenera).
- Puede enrutar sus fuentes a los grupos existentes (*SFX*, *Voces*, *Ambiente*) y agregar su pasillo con otra Reverb Zone.
- Para la **oclusión** puede añadir un `AudioLowPassFilter` a la fuente y bajar `cutoffFrequency`/volumen cuando un
  `Physics.Linecast` entre fuente y Listener choque con una pared (las paredes de la cueva tienen colliders).
- Si añade un spatializer (Resonance Audio / Steam Audio) se configura en *Project Settings → Audio → Spatializer Plugin*.
- **No ejecuten “Construir todo”** después de que P4 haya añadido cosas: regenera la escena desde cero.

## 9. Plan B (video)

Graba la demo con **Win + Alt + R** (Xbox Game Bar, captura audio del sistema) o con el paquete *Unity Recorder*.

## 10. Si el Mixer no se crea en otra versión de Unity

El Mixer se crea con API interna del editor (probado en 6000.3.26f1). Si fallara, créalo a mano:
*Project → Create → Audio Mixer* llamado `MezclaPrincipal` en `Assets/AudioEspacial/Mixer/`, con los grupos,
efectos, snapshots y parámetros expuestos de la sección 2 (clic derecho sobre un parámetro en el Inspector →
*Expose to script*, y renómbralo en la lista *Exposed Parameters*). Luego vuelve a ejecutar *Construir todo*.

## 11. P4 · Oclusión y pasillo (demo integradora)

| Objeto | Qué demuestra |
|---|---|
| `P3_Goteo` + `OclusionAudio` | Oclusión: rayo (`Physics.Linecast`) de la fuente al Listener; si choca con la capa **ParedAudio**, Low Pass a 800 Hz y volumen al 30 % |
| `=== P4 · Pasillo ===` (x = 25, detrás a la derecha del inicio) | Pasillo de 3 × 4 × 30 m con paredes en la capa **ParedAudio** |
| `P4_ReverbZone_Pasillo` | Reverb Zone con preset **Hallway** (Min 7 / Max 15): suena distinto a la cueva |
| `P4_Alarma` | Fuente 3D al fondo del pasillo con oclusión: clara dentro, tapada desde afuera |
| `P4_ZonaSnapshot_Pasillo` | Al entrar al pasillo pasa al Snapshot de interior (baja el viento exterior) |

Teclas: **5** alarma encendida/apagada · **O** oclusión activada/desactivada (para comparar).

Recorrido sugerido de la demo integradora: exterior → camina junto a la pared del pasillo (alarma tapada) →
entra al pasillo (alarma clara + reverb Hallway) → sal y entra a la cueva (reverb Cave) → **P** (Snapshot Pausa).

El menú **Audio Espacial → P4: Agregar pasillo** vuelve a crear solo el pasillo sin tocar el resto de la escena.
El HRTF (Steam Audio / Resonance Audio) no está instalado: se explica con diapositivas.

## 12. Prueba completa

Menú **Audio Espacial → Prueba completa (P2 + P3 + P4)**: revisa la escena, el Mixer y la oclusión con rayos,
y luego entra en Play moviendo al jugador a la cueva y al pasillo para comprobar Snapshots, reverb y oclusión.
El resultado se guarda en `PruebaCompleta_resultado.txt`.
