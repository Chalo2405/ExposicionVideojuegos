using UnityEngine;

/// <summary>
/// Enciende/apaga un AudioSource con una tecla (usado por la alarma del pasillo, tecla 5).
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AlternarFuente : MonoBehaviour
{
    public KeyCode tecla = KeyCode.Alpha5;
    AudioSource src;

    void Awake() => src = GetComponent<AudioSource>();

    void Update()
    {
        if (Input.GetKeyDown(tecla))
        {
            if (src.isPlaying) src.Stop(); else src.Play();
        }
    }
}
