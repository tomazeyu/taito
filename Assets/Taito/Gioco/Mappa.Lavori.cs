using System.Collections.Generic;
using Taito.Simulazione;
using UnityEngine;

namespace Taito.Gioco
{
    /// <summary>
    /// Fermento 2b, 2c: i lampioni accesi agli angoli del marciapiede dell'isolato illuminato; le bandierine colorate
    /// lungo il fondo dell'isolato dove c'e' stata una festa questa settimana. Senza collider; mai sopra le persone
    /// (i lampioni stanno sugli angoli, le bandierine in fondo, dietro gli edifici). [inventata per il gioco]
    /// </summary>
    public sealed partial class Mappa
    {
        private const int GialloLuce = 0xFFE08A, GrigioPalo = 0x3A3D42;
        private static readonly int[] ColoriBandierine = { 0xD23B3B, 0xE3B23C, 0x2E9E4F, 0xF4F2EA };

        private sealed class Lampioni
        {
            public readonly List<Renderer> Pezzi = new List<Renderer>();
        }

        private readonly Dictionary<int, Lampioni> _lampioni = new Dictionary<int, Lampioni>();
        private readonly Dictionary<int, List<Renderer>> _bandierine = new Dictionary<int, List<Renderer>>();

        private void AggiornaLavori()
        {
            if (_partita == null || _materialeParchi == null) return;
            ParametriSimulazione p = _partita.Parametri;
            var feste = new HashSet<int>();
            if (p.FestaPossibile)
                foreach (FattoLavori f in _partita.FattiLavori)
                    if (f.Tipo == TipoFattoLavori.Festa && f.Settimana == _partita.SettimanaInCorso) feste.Add(f.Isolato);

            FesteInLegno(feste); // T70: col legno il festone intagliato al posto dei cubetti
            foreach (Isolato isolato in _partita.Quartiere.Isolati)
            {
                bool luci = p.IlluminarePossibile && _partita.Illuminato(isolato.Id);
                if (luci && !_lampioni.ContainsKey(isolato.Id)) _lampioni[isolato.Id] = CreaLampioni(isolato.Id);
                if (_lampioni.TryGetValue(isolato.Id, out Lampioni l))
                    foreach (Renderer r in l.Pezzi) r.gameObject.SetActive(luci);

                bool festa = feste.Contains(isolato.Id) && !VuoleLegno;
                if (festa && !_bandierine.ContainsKey(isolato.Id)) _bandierine[isolato.Id] = CreaBandierine(isolato.Id);
                if (_bandierine.TryGetValue(isolato.Id, out List<Renderer> b))
                    foreach (Renderer r in b) r.gameObject.SetActive(festa);
            }
        }

        /// <summary>Quattro lampioni agli angoli del marciapiede: palo scuro, braccio, luce gialla.</summary>
        private Lampioni CreaLampioni(int isolato)
        {
            var l = new Lampioni();
            Vector3 centro = CentroIsolato(isolato) + Vector3.up * AltezzaMarciapiede;
            float angolo = LatoBlocco / 2f - 0.12f;
            foreach ((float sx, float sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
            {
                Vector3 piede = centro + new Vector3(sx * angolo, 0f, sz * angolo);
                l.Pezzi.Add(PezzoDeiLavori($"Lampione {isolato}", piede + Vector3.up * 0.35f, new Vector3(0.04f, 0.7f, 0.04f), GrigioPalo));
                Vector3 testa = piede + new Vector3(-sx * 0.08f, 0.7f, -sz * 0.08f);
                l.Pezzi.Add(PezzoDeiLavori($"Lampione {isolato}: braccio", (piede + testa) / 2f + Vector3.up * 0.35f,
                    new Vector3(0.14f, 0.03f, 0.03f), GrigioPalo));
                l.Pezzi.Add(PezzoDeiLavori($"Lampione {isolato}: luce", testa - Vector3.up * 0.03f, new Vector3(0.11f, 0.07f, 0.11f), GialloLuce));
            }

            return l;
        }

        /// <summary>Un filo di bandierine lungo il fondo dell'isolato, alto sopra gli edifici bassi.</summary>
        private List<Renderer> CreaBandierine(int isolato)
        {
            var pezzi = new List<Renderer>();
            Vector3 centro = CentroIsolato(isolato) + Vector3.up * AltezzaMarciapiede;
            float fondo = LatoBlocco / 2f - 0.12f, mezzo = LatoBlocco / 2f - 0.2f;
            const float quota = 0.85f;
            pezzi.Add(PezzoDeiLavori($"Festa {isolato}: filo", centro + new Vector3(0f, quota, fondo), new Vector3(2f * mezzo, 0.012f, 0.012f), GrigioPalo));
            foreach (float x in new[] { -mezzo, mezzo })
                pezzi.Add(PezzoDeiLavori($"Festa {isolato}: palo", centro + new Vector3(x, quota / 2f, fondo), new Vector3(0.03f, quota, 0.03f), GrigioPalo));
            const int quante = 11;
            for (int i = 0; i < quante; i++)
            {
                float x = -mezzo + 2f * mezzo * (i + 0.5f) / quante;
                pezzi.Add(PezzoDeiLavori($"Festa {isolato}: bandierina {i}", centro + new Vector3(x, quota - 0.07f, fondo),
                    new Vector3(0.14f, 0.13f, 0.01f), ColoriBandierine[i % ColoriBandierine.Length]));
            }

            return pezzi;
        }

        private Renderer PezzoDeiLavori(string nome, Vector3 posto, Vector3 misure, int colore)
        {
            Renderer r = Crea(PrimitiveType.Cube, nome, _materialeParchi, transform, false);
            r.transform.localPosition = posto;
            r.transform.localScale = misure;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Colora(r, Esadecimale(colore));
            return r;
        }
    }
}
