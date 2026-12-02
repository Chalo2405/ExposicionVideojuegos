using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera clips de audio sintéticos (WAV) para que la demo funcione sin descargar nada.
/// Se pueden reemplazar por grabaciones reales con el mismo nombre de archivo.
/// </summary>
public static class GeneradorAudio
{
    public const string Carpeta = "Assets/AudioEspacial/Audio";
    const int SR = 44100;

    [MenuItem("Audio Espacial/Pasos sueltos/Generar clips de audio")]
    public static void GenerarTodos()
    {
        Directory.CreateDirectory(Carpeta);
        Generar("motor.wav", Motor());
        Generar("pulso.wav", Pulso());
        Generar("voz.wav", Voz());
        Generar("musica.wav", Musica());
        Generar("viento.wav", Viento());
        Generar("goteo.wav", Goteo());
        Generar("paso.wav", Paso());
        Generar("alarma.wav", Alarma());
        AssetDatabase.Refresh();
    }

    /// Alarma: pitidos de dos tonos, muy brillantes (se nota mucho cuando la oclusión quita los agudos). 2 s en bucle.
    static float[] Alarma()
    {
        int n = SR * 2;
        var s = new float[n];
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / SR;
            int pit = (int)(t / 0.25);
            double tp = t - pit * 0.25;
            if (tp > 0.17) continue;                       // silencio entre pitidos
            double f = pit % 2 == 0 ? 960 : 720;
            double env = Math.Min(1, tp / 0.005) * Math.Min(1, (0.17 - tp) / 0.01);
            double v = Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(2 * Math.PI * 3 * f * t) + 0.15 * Math.Sin(2 * Math.PI * 5 * f * t);
            s[i] = (float)(v * env);
        }
        return s;
    }

    static void Generar(string nombre, float[] muestras)
    {
        string ruta = Path.Combine(Carpeta, nombre);
        if (File.Exists(ruta)) return; // no pisar clips que el usuario haya reemplazado
        Normalizar(muestras, 0.89f);
        EscribirWav(ruta, muestras);
    }

    // ------------------------------------------------------------------ clips

    /// Motor: armónicos de 55 Hz con modulación de encendido. 2 s, en bucle perfecto.
    static float[] Motor()
    {
        int n = SR * 2;
        var s = new float[n];
        var rnd = new System.Random(1);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / SR;
            double v = 0;
            for (int h = 1; h <= 10; h++) v += Math.Sin(2 * Math.PI * 55 * h * t + h * 0.7) / h;
            v *= 0.7 + 0.3 * Math.Sin(2 * Math.PI * 27.5 * t);
            lp += 0.05f * ((float)rnd.NextDouble() * 2f - 1f - lp);
            s[i] = (float)v + lp * 0.8f;
        }
        return s;
    }

    /// Pulso: ráfagas de ruido + tono, muy fáciles de localizar (mucho contenido en agudos). 1 s.
    static float[] Pulso()
    {
        var s = new float[SR];
        var rnd = new System.Random(2);
        for (int k = 0; k < 2; k++)
        {
            int ini = k * SR / 2;
            for (int i = 0; i < SR / 4; i++)
            {
                double t = (double)i / SR;
                double env = Math.Exp(-t * 18);
                s[ini + i] += (float)(env * (0.5 * (rnd.NextDouble() * 2 - 1) + 0.8 * Math.Sin(2 * Math.PI * 880 * t)));
            }
        }
        return s;
    }

    /// "Voz": balbuceo sintético con formantes de vocales. Reemplazar por una grabación real si se desea.
    static float[] Voz()
    {
        int n = SR * 6;
        var s = new float[n];
        var rnd = new System.Random(3);
        float[,] vocales = { { 730, 1090 }, { 530, 1840 }, { 270, 2290 }, { 570, 840 }, { 300, 870 } };
        int pos = SR / 5;
        int silabas = 0;
        double fase = 0;
        while (pos < n - SR / 2)
        {
            int dur = (int)(SR * (0.12 + rnd.NextDouble() * 0.16));
            int v = rnd.Next(5);
            var f1 = new Biquad(vocales[v, 0], 6);
            var f2 = new Biquad(vocales[v, 1], 8);
            var f3 = new Biquad(2600, 10);
            double f0 = 125 + 25 * Math.Sin(silabas * 0.9) + rnd.NextDouble() * 15;

            // consonante: pequeña ráfaga de ruido
            if (rnd.NextDouble() < 0.5)
            {
                var hp = new Biquad(4000, 2);
                int c = SR / 30;
                for (int i = 0; i < c && pos + i < n; i++)
                    s[pos + i] += 0.25f * hp.Proc((float)(rnd.NextDouble() * 2 - 1)) * (1f - (float)i / c);
                pos += c;
            }

            for (int i = 0; i < dur && pos + i < n; i++)
            {
                double t = (double)i / dur;
                double f = f0 * (1.0 + 0.08 * (0.5 - t));
                fase += f / SR;
                float glot = (float)(2 * (fase - Math.Floor(fase)) - 1); // diente de sierra
                float env = (float)(Math.Min(1, i / (0.015 * SR)) * Math.Min(1, (dur - i) / (0.04 * SR)));
                s[pos + i] += env * (f1.Proc(glot) + 0.6f * f2.Proc(glot) + 0.2f * f3.Proc(glot));
            }
            pos += dur + (int)(SR * rnd.NextDouble() * 0.05);
            silabas++;
            if (silabas % 7 == 0) pos += (int)(SR * 0.35);
        }
        return s;
    }

    /// Música: 8 s en bucle (Am - F - C - G a 120 bpm) con arpegio brillante para que se note el filtro paso bajo.
    static float[] Musica()
    {
        int n = SR * 8;
        var s = new float[n];
        float[][] acordes =
        {
            new[] { 220f, 261.63f, 329.63f },
            new[] { 174.61f, 220f, 261.63f },
            new[] { 196f, 261.63f, 329.63f },
            new[] { 196f, 246.94f, 293.66f },
        };
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / SR;
            int a = (int)(t / 2) % 4;
            double tc = t - a * 2;
            double envPad = Math.Min(1, tc / 0.05) * Math.Min(1, (2 - tc) / 0.05);
            double v = 0;
            foreach (var f in acordes[a])
                v += 0.18 * (Math.Sin(2 * Math.PI * f * t) + 0.3 * Math.Sin(2 * Math.PI * 2 * f * t));
            v *= envPad;

            // bajo en negras
            double tb = t % 0.5;
            v += 0.35 * Math.Sin(2 * Math.PI * acordes[a][0] / 2 * t) * Math.Exp(-tb * 4) * Math.Min(1, tb / 0.005);

            // arpegio en corcheas (diente de sierra, muchos agudos)
            int paso = (int)(t / 0.25);
            double ta = t - paso * 0.25;
            double fa = acordes[a][paso % 3] * 2;
            double saw = 2 * ((fa * ta) - Math.Floor(fa * ta + 0.5));
            v += 0.22 * saw * Math.Exp(-ta * 9) * Math.Min(1, ta / 0.003);

            s[i] = (float)v;
        }
        return s;
    }

    /// Viento: ruido filtrado con resonancia variable. 6 s con fundido para bucle.
    static float[] Viento()
    {
        int n = SR * 6, xf = SR / 2;
        var tmp = new float[n + xf];
        var rnd = new System.Random(4);
        var bp = new Biquad(500, 1.5f);
        for (int i = 0; i < tmp.Length; i++)
        {
            double t = (double)i / SR;
            bp.SetBandpass((float)(450 + 250 * Math.Sin(2 * Math.PI * t / 6.5) + 120 * Math.Sin(2 * Math.PI * t / 1.7)), 1.5f);
            tmp[i] = bp.Proc((float)(rnd.NextDouble() * 2 - 1)) * (float)(0.7 + 0.3 * Math.Sin(2 * Math.PI * t / 3));
        }
        var s = new float[n];
        Array.Copy(tmp, s, n);
        for (int i = 0; i < xf; i++)
        {
            float k = (float)i / xf;
            s[i] = s[i] * k + tmp[n + i] * (1 - k);
        }
        return s;
    }

    /// Goteo: gotas secas y cortas; dentro de la cueva la reverb les agrega la cola.
    static float[] Goteo()
    {
        int n = SR * 3;
        var s = new float[n];
        double[] tiempos = { 0.25, 1.35, 1.9, 2.55 };
        double[] tonos = { 1.0, 1.25, 0.9, 1.1 };
        for (int g = 0; g < tiempos.Length; g++)
        {
            int ini = (int)(tiempos[g] * SR);
            double fase = 0;
            for (int i = 0; i < SR / 8 && ini + i < n; i++)
            {
                double t = (double)i / SR;
                double f = (700 + 1600 * Math.Min(1, t / 0.03)) * tonos[g];
                fase += f / SR;
                s[ini + i] += (float)(Math.Sin(2 * Math.PI * fase) * Math.Exp(-t * 60));
            }
        }
        return s;
    }

    /// Paso: golpe grave + ruido corto.
    static float[] Paso()
    {
        int n = (int)(SR * 0.18);
        var s = new float[n];
        var rnd = new System.Random(5);
        float lp = 0;
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / SR;
            lp += 0.25f * ((float)(rnd.NextDouble() * 2 - 1) - lp);
            s[i] = (float)(lp * Math.Exp(-t * 45) + 0.8 * Math.Sin(2 * Math.PI * 85 * t) * Math.Exp(-t * 30));
        }
        return s;
    }

    // ------------------------------------------------------------------ utilidades

    class Biquad
    {
        float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        public Biquad(float f, float q) { SetBandpass(f, q); }
        public void SetBandpass(float f, float q)
        {
            double w = 2 * Math.PI * f / SR, al = Math.Sin(w) / (2 * q), a0 = 1 + al;
            b0 = (float)(al / a0); b1 = 0; b2 = (float)(-al / a0);
            a1 = (float)(-2 * Math.Cos(w) / a0); a2 = (float)((1 - al) / a0);
        }
        public float Proc(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    static void Normalizar(float[] s, float pico)
    {
        float m = 0;
        foreach (var v in s) m = Mathf.Max(m, Mathf.Abs(v));
        if (m <= 0) return;
        for (int i = 0; i < s.Length; i++) s[i] *= pico / m;
    }

    static void EscribirWav(string ruta, float[] s)
    {
        using var bw = new BinaryWriter(File.Create(ruta));
        int datos = s.Length * 2;
        bw.Write(Encoding.ASCII.GetBytes("RIFF"));
        bw.Write(36 + datos);
        bw.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
        bw.Write(16);
        bw.Write((short)1);        // PCM
        bw.Write((short)1);        // mono (recomendado para fuentes 3D)
        bw.Write(SR);
        bw.Write(SR * 2);
        bw.Write((short)2);
        bw.Write((short)16);
        bw.Write(Encoding.ASCII.GetBytes("data"));
        bw.Write(datos);
        foreach (var v in s) bw.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
    }
}
