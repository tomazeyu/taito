using System.Collections.Generic;

namespace Taito.Gioco
{
    /// <summary>
    /// T66: chi e' scelto sulla mappa: persone (una o un gruppo), un isolato o niente; come e' stato scelto il gruppo; il
    /// gruppo a cui tornare dalla scheda di una persona. C# puro (lo usa <see cref="Selezione"/>, che ci aggiunge mouse e
    /// tasti), cosi' Maiusc, lazo e «Torna al gruppo» si provano senza Unity.
    /// </summary>
    public sealed class Scelta
    {
        private readonly List<int> _persone = new List<int>();
        private readonly List<int> _gruppoDiPrima = new List<int>();
        private ComeScelto _comeDiPrima;

        /// <summary>Le persone scelte, nell'ordine in cui sono state scelte.</summary>
        public IReadOnlyList<int> Persone => _persone;

        public int? Isolato { get; private set; }

        public int? Persona => _persone.Count == 1 ? _persone[0] : (int?)null;

        public bool ConGruppo => _persone.Count > 1;

        public ComeScelto Come { get; private set; }

        /// <summary>Il gruppo e' stato richiamato tra i ricordati.</summary>
        public bool Richiamato { get; private set; }

        public IReadOnlyList<int> GruppoDiPrima => _gruppoDiPrima;

        /// <summary>Cresce a ogni cambio.</summary>
        public int Versione { get; private set; }

        public void SoloPersona(int id) => Imposta(new[] { id }, null, ComeScelto.UnoPerUno);

        public void SoloIsolato(int id) => Imposta(System.Array.Empty<int>(), id, Come);

        public void Niente() => Imposta(System.Array.Empty<int>(), null, Come);

        public void Gruppo(IEnumerable<int> ids, ComeScelto come, bool richiamato = false)
        {
            Imposta(ids, null, come);
            if (Richiamato == richiamato) return;
            Richiamato = richiamato;
            Versione++;
        }

        /// <summary>Maiusc con il lazo o con la targa: aggiunge.</summary>
        public void Aggiungi(IEnumerable<int> ids, ComeScelto come)
        {
            var tutte = new List<int>(_persone);
            foreach (int id in ids)
                if (!tutte.Contains(id))
                    tutte.Add(id);
            Imposta(tutte, null, Insieme(come));
        }

        /// <summary>Maiusc con il clic su una persona: aggiunge o toglie.</summary>
        public void AggiungiOTogli(int id)
        {
            var tutte = new List<int>(_persone);
            if (!tutte.Remove(id)) tutte.Add(id);
            Imposta(tutte, null, Insieme(ComeScelto.UnoPerUno));
        }

        private ComeScelto Insieme(ComeScelto nuovo) => _persone.Count == 0 || Come == nuovo ? nuovo : ComeScelto.Misto;

        /// <summary>Dal pannello del gruppo, la scheda di una persona: il gruppo resta per «Torna al gruppo».</summary>
        public void ApriDalGruppo(int id)
        {
            if (_persone.Count < 2) return;
            var gruppo = new List<int>(_persone);
            ComeScelto come = Come;
            SoloPersona(id);
            _gruppoDiPrima.AddRange(gruppo);
            _comeDiPrima = come;
        }

        public void TornaAlGruppo()
        {
            if (_gruppoDiPrima.Count == 0) return;
            Gruppo(new List<int>(_gruppoDiPrima), _comeDiPrima);
        }

        private void Imposta(IEnumerable<int> persone, int? isolato, ComeScelto come)
        {
            var nuove = new List<int>();
            foreach (int id in persone)
                if (!nuove.Contains(id))
                    nuove.Add(id);
            _gruppoDiPrima.Clear();
            Richiamato = false;
            bool uguale = Isolato == isolato && nuove.Count == _persone.Count && Come == come;
            for (int i = 0; uguale && i < nuove.Count; i++) uguale = nuove[i] == _persone[i];
            if (uguale) return;
            _persone.Clear();
            _persone.AddRange(nuove);
            Isolato = isolato;
            Come = come;
            Versione++;
        }

        /// <summary>Il punto e' dentro il contorno (regola pari-dispari), in coordinate dello schermo.</summary>
        public static bool Dentro(IReadOnlyList<(float X, float Y)> contorno, float x, float y)
        {
            bool dentro = false;
            for (int i = 0, j = contorno.Count - 1; i < contorno.Count; j = i++)
            {
                (float ax, float ay) = contorno[i];
                (float bx, float by) = contorno[j];
                if ((ay > y) != (by > y) && x < (bx - ax) * (y - ay) / (by - ay) + ax) dentro = !dentro;
            }

            return dentro;
        }
    }
}
