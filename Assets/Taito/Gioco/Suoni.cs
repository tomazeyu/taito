using System.Collections.Generic;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 6e: suona i suoni per nome e il sottofondo, con il volume di effetti e musica e il muto del menu, ricordati
    /// tra le sessioni. Crea da se' le sue sorgenti (e l'ascoltatore, se la scena non ne ha): la scena non cambia. Le clip
    /// si fanno una volta sola, la prima volta che servono, da una <see cref="IFonteSuoni"/>.
    /// </summary>
    public sealed class Suoni
    {
        public const string ChiaveEffetti = "Taito.VolumeEffetti", ChiaveMusica = "Taito.VolumeMusica", ChiaveMuto = "Taito.Muto";

        /// <summary>Lo stesso suono non si ripete prima di questi secondi (tante reazioni nello stesso fotogramma).</summary>
        private const float Pausa = 0.08f;

        private readonly IFonteSuoni _fonte;
        private readonly AudioSource _effetti, _musica;
        private readonly Dictionary<Suono, AudioClip> _clip = new Dictionary<Suono, AudioClip>();
        private readonly Dictionary<Suono, float> _ultimaVolta = new Dictionary<Suono, float>();

        public Suoni(GameObject dove, IFonteSuoni fonte)
        {
            _fonte = fonte;
            if (Object.FindFirstObjectByType<AudioListener>() == null) dove.AddComponent<AudioListener>();
            _effetti = dove.AddComponent<AudioSource>();
            _effetti.playOnAwake = false;
            _musica = dove.AddComponent<AudioSource>();
            _musica.playOnAwake = false;
            _musica.loop = true;
            Applica();
        }

        public static float VolumeEffetti
        {
            get => PlayerPrefs.GetFloat(ChiaveEffetti, 0.7f);
            set => Salva(ChiaveEffetti, value);
        }

        public static float VolumeMusica
        {
            get => PlayerPrefs.GetFloat(ChiaveMusica, 0.4f);
            set => Salva(ChiaveMusica, value);
        }

        public static bool Muto
        {
            get => PlayerPrefs.GetInt(ChiaveMuto, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(ChiaveMuto, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private static void Salva(string chiave, float valore)
        {
            PlayerPrefs.SetFloat(chiave, Mathf.Clamp01(valore));
            PlayerPrefs.Save();
        }

        /// <summary>Dopo un cambio nel menu: volumi e muto valgono subito; la musica parte se non suonava.</summary>
        public void Applica()
        {
            _effetti.volume = Muto ? 0f : VolumeEffetti;
            _musica.volume = Muto ? 0f : VolumeMusica;
            bool musica = !Muto && VolumeMusica > 0f;
            if (musica && !_musica.isPlaying)
            {
                if (_musica.clip == null) _musica.clip = Clip("musica", _fonte.Musica());
                _musica.Play();
            }
            else if (!musica && _musica.isPlaying)
            {
                _musica.Stop();
            }
        }

        public void Suona(Suono suono)
        {
            if (Muto || VolumeEffetti <= 0f) return;
            float adesso = Time.unscaledTime;
            if (_ultimaVolta.TryGetValue(suono, out float prima) && adesso - prima < Pausa) return;
            _ultimaVolta[suono] = adesso;
            if (!_clip.TryGetValue(suono, out AudioClip clip)) _clip[suono] = clip = Clip(suono.ToString(), _fonte.Campioni(suono));
            _effetti.PlayOneShot(clip);
        }

        private AudioClip Clip(string nome, float[] campioni)
        {
            AudioClip clip = AudioClip.Create(nome, Mathf.Max(1, campioni.Length), 1, _fonte.Frequenza, false);
            clip.SetData(campioni, 0);
            return clip;
        }
    }
}
