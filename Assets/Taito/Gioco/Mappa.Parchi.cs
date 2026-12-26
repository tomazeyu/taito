using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Il parco e il suo cantiere (T35), con le forme di <see cref="ParcoSullaMappa"/>: nel terzo in fondo del lotto,
    /// a sinistra visto dal davanti. Forme semplici fatte dal codice, senza collider: i clic vanno alle persone e al
    /// blocco sotto. Si creano la prima volta che servono. La vista Qualita' colora i blocchi per qualita'.
    /// [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private sealed class Parco
        {
            public GameObject Pronto, Cantiere;
        }

        private readonly Dictionary<int, Parco> _parchi = new Dictionary<int, Parco>();
        private Material _materialeParchi;

        /// <summary>La vista Qualita' (T35): i blocchi per qualita' della vita invece che per fazione.</summary>
        public bool InVistaQualita { get; private set; }

        public void MostraQualita(bool qualita)
        {
            if (InVistaQualita == qualita) return;
            InVistaQualita = qualita;
            Aggiorna(0.25f);
        }

        /// <summary>Il colore del blocco: della fazione, o della qualita' nella vista Qualita'.</summary>
        private Color ColoreBlocco(Isolato isolato) =>
            InVistaQualita && _partita.Parametri.QualitaEMerito
                ? Esadecimale(VistaQualita.Gradini[VistaQualita.Gradino(isolato.Qualita)])
                : Colori.DellIsolato(_partita, isolato);

        /// <summary>Il punto sopra il centro del parco, nel mondo: per il cartellino del cantiere e il segno della voce.</summary>
        public static Vector3 CentroParco(int isolato, float sopra = 0f) =>
            CentroIsolato(isolato) + new Vector3(ParcoSullaMappa.CentroX, AltezzaBlocco + sopra, ParcoSullaMappa.CentroZ);

        /// <summary>
        /// Il cartellino del cantiere si aggancia al bordo in fondo del parco: guardando dal davanti sta sopra quel punto,
        /// guardando dal fondo sotto. Cosi' resta dalla parte opposta alle persone in tutte e 4 le viste.
        /// </summary>
        public static Vector3 PostoCartellino(int isolato) =>
            CentroIsolato(isolato) + new Vector3(ParcoSullaMappa.CentroX, AltezzaBlocco, ParcoSullaMappa.Dietro);

        private void AggiornaParchi()
        {
            if (_partita == null) return;
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                StatoParco stato = isolato.Parco(_partita.SettimanaInCorso);
                if (stato == StatoParco.Nessuno && !_parchi.ContainsKey(isolato.Id)) continue;
                if (!_parchi.TryGetValue(isolato.Id, out Parco parco))
                {
                    parco = new Parco
                    {
                        Pronto = CreaParco(isolato.Id, "pronto", ParcoSullaMappa.Pronto),
                        Cantiere = CreaParco(isolato.Id, "cantiere", ParcoSullaMappa.Cantiere)
                    };
                    _parchi[isolato.Id] = parco;
                }

                Attiva(parco.Pronto, stato == StatoParco.Pronto);
                Attiva(parco.Cantiere, stato == StatoParco.Cantiere);
            }
        }

        private static void Attiva(GameObject oggetto, bool attivo)
        {
            if (oggetto.activeSelf != attivo) oggetto.SetActive(attivo);
        }

        private GameObject CreaParco(int isolato, string nome, ParcoSullaMappa.Pezzo[] pezzi)
        {
            var radice = new GameObject($"Isolato {isolato}: parco {nome}").transform;
            radice.SetParent(transform, false);
            radice.localPosition = CentroIsolato(isolato) + Vector3.up * AltezzaBlocco;
            foreach (ParcoSullaMappa.Pezzo pezzo in pezzi)
            {
                PrimitiveType tipo = !pezzo.Tondo ? PrimitiveType.Cube
                    : pezzo.Forma == ParcoSullaMappa.Forma.Chioma ? PrimitiveType.Sphere : PrimitiveType.Cylinder;
                Renderer r = Crea(tipo, pezzo.Forma.ToString(), _materialeParchi, radice, false);
                float alto = pezzo.Cima - pezzo.Base;
                r.transform.localPosition = new Vector3(pezzo.X, (pezzo.Base + pezzo.Cima) / 2f, pezzo.Z);
                // Il cilindro di Unity e' alto 2.
                r.transform.localScale = new Vector3(pezzo.Largo, tipo == PrimitiveType.Cylinder ? alto / 2f : alto, pezzo.Profondo);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Colora(r, Esadecimale(ParcoSullaMappa.Colore(pezzo.Forma)));
            }

            radice.gameObject.SetActive(false);
            return radice.gameObject;
        }

        private static Color Esadecimale(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }
}
